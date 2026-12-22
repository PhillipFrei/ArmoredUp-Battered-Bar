using System;
using ArmorIntegrity;

internal static class Program
{
    private static int checks;
    private static void Equal(ArmorHitKind actual, ArmorHitKind expected, string label)
    {
        if (actual != expected)
            throw new Exception(label + ": " + actual + " != " + expected);
        checks++;
    }

    private static void Near(float actual, float expected, string label)
    {
        if (float.IsNaN(actual) || Math.Abs(actual - expected) > 0.0001f)
            throw new Exception(label + ": " + actual + " != " + expected);
        checks++;
    }

    private static void CheckMeleeChain(bool legacy, float[] expectedResiduals, float expectedLastWear)
    {
        float damage = 64000f;
        float ap = 0.1f;
        float[] armor = { 1f, 0.8f, 2.6f };
        for (int i = 0; i < armor.Length; i++)
        {
            // Same standard wear/block and capacity equations used by ArmorUtilityPatch.
            float wear = damage * ap / armor[i] * 0.1f;
            float nominalBlock = Math.Min(1f, armor[i] / Math.Max(0.001f, ap));
            float capacity = wear <= 0.0001f ? 1f : Math.Min(1f, 100f / wear);
            float block = Math.Min(1f, nominalBlock * capacity);
            float passthrough = DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, legacy, block);
            damage = damage * (1f - block) * passthrough;
            ap = ap * (1f - block);
            // Accept small float rounding differences at the 64k damage scale.
            if (float.IsNaN(damage) || Math.Abs(damage - expectedResiduals[i]) > 0.05f)
                throw new Exception("melee chain residual " + legacy + " layer " + i + " = " + damage);
            checks++;
            if (i < armor.Length - 1)
                Near(Math.Min(100f, wear), 100f, "destroyed outer layer");
            else
                Near(wear, expectedLastWear, "last layer wear " + legacy);
        }
    }

    private static void Main()
    {
        Equal(DamageTuningMath.Classify(true, "Bomb", false), ArmorHitKind.Explosion, "bomb");
        Equal(DamageTuningMath.Classify(true, "BombSuper", false), ArmorHitKind.Explosion, "super bomb");
        Equal(DamageTuningMath.Classify(true, "Thump", false), ArmorHitKind.Explosion, "thump");
        Equal(DamageTuningMath.Classify(true, "ModFlameBlast", true), ArmorHitKind.Explosion, "explosion priority");
        Equal(DamageTuningMath.Classify(false, "Flame", true), ArmorHitKind.Fire, "flame");
        Equal(DamageTuningMath.Classify(false, "Burn", false), ArmorHitKind.Fire, "burn");
        Equal(DamageTuningMath.Classify(false, "ModFire", true), ArmorHitKind.Fire, "mod flame worker");
        Equal(DamageTuningMath.Classify(false, "AcidBurn", false), ArmorHitKind.Standard, "acid");
        Equal(DamageTuningMath.Classify(false, "Beam", false), ArmorHitKind.Standard, "beam");
        Equal(DamageTuningMath.Classify(false, "Bullet", false), ArmorHitKind.Standard, "bullet");
        Equal(DamageTuningMath.Classify(false, "Vaporize", false), ArmorHitKind.Standard, "unflagged special");

        Near(DamageTuningMath.NormalizeFireWear(-1f), 0f, "fire min");
        Near(DamageTuningMath.NormalizeFireWear(50f), 10f, "fire max");
        Near(DamageTuningMath.NormalizeFireWear(float.NaN), 1f, "fire invalid");
        Near(DamageTuningMath.NormalizeExplosionAp(0f), 0.5f, "blast min");
        Near(DamageTuningMath.NormalizeExplosionAp(50f), 25f, "blast max");
        Near(DamageTuningMath.NormalizeExplosionAp(float.PositiveInfinity), 5f, "blast invalid");
        Near(DamageTuningMath.ScaleWear(2f, ArmorHitKind.Fire, 0f), 0f, "fire disabled");
        Near(DamageTuningMath.ScaleWear(2f, ArmorHitKind.Fire, 1f), 2f, "fire default");
        Near(DamageTuningMath.ScaleWear(2f, ArmorHitKind.Fire, 10f), 20f, "fire max wear");
        Near(DamageTuningMath.ScaleWear(2f, ArmorHitKind.Explosion, 10f), 2f, "no double fire scale");
        Near(DamageTuningMath.ScaleWear(2f, ArmorHitKind.Standard, 0f), 2f, "ordinary wear unchanged");
        Near(DamageTuningMath.ScalePenetration(0.1f, ArmorHitKind.Standard, 25f), 0.1f, "ordinary AP unchanged");
        Near(DamageTuningMath.ScalePenetration(0.1f, ArmorHitKind.Fire, 25f), 0.1f, "fire AP unchanged");

        float[] multipliers = { 0.5f, 1f, 5f, 25f };
        float[] expectedDamage = { 0.9146341f, 1.7857143f, 7.5f, 20.833333f };
        float previous = -1f;
        for (int i = 0; i < multipliers.Length; i++)
        {
            float ap = DamageTuningMath.ScalePenetration(0.1f, ArmorHitKind.Explosion, multipliers[i]);
            Near(ap, 0.1f * multipliers[i], "blast AP " + multipliers[i]);
            float pass = 1f - DamageTuningMath.CalculateExplosionBlock(2f, ap);
            float damage = 50f * pass * 0.75f;
            Near(damage, expectedDamage[i], "blast residual " + multipliers[i]);
            if (damage <= previous)
                throw new Exception("increasing AP must increase residual damage");
            checks++;
            previous = damage;
            // A second layer receives reduced AP, without another multiplication.
            float remainingAp = ap * pass;
            float secondBlock = DamageTuningMath.CalculateExplosionBlock(1f, remainingAp);
            if (secondBlock < 0f || secondBlock > 1f || damage * (1f - secondBlock) * 0.75f > damage)
                throw new Exception("invalid layer transfer");
            checks++;
        }
        Near(DamageTuningMath.CalculateExplosionBlock(0f, 0.5f), 0f, "no armor");
        Near(DamageTuningMath.CalculateExplosionBlock(2f, 0f), 1f, "zero AP");
        Near(DamageTuningMath.CalculateExplosionBlock(float.MaxValue, float.MaxValue), 0.5f, "overflow safe");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 0f), 1f, "weak layer no extra damping");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 0.1f), 0.925f, "10% effective block");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 0.25f), 0.8125f, "25% effective block");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 0.5f), 0.625f, "50% effective block");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 0.75f), 0.4375f, "75% effective block");
        Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, false, 1f), 0.25f, "full block");
        foreach (float block in new[] { 0f, 0.25f, 0.5f, 1f })
        {
            Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, true, true, block), 0.25f, "legacy constant");
            Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.75f, false, true, block), 0.75f, "non-melee unchanged legacy");
            Near(DamageTuningMath.CalculateLayerPassthroughFactor(0.9f, false, false, block), 0.9f, "non-melee unchanged adaptive");
        }
        CheckMeleeChain(true, new[] { 13500f, 1004.6296f, 0f }, 0.9704622f);
        CheckMeleeChain(false, new[] { 47671.875f, 32493.615f, 0f }, 84.47542f);
        // AP03: dynamic armor-impact volume and event aggregation.
        float[] blocked = { 0f, 20f, 40f, 60f, 80f, 100f };
        float[] soundVolumes = { 0f, 0.25f, 0.5f, 0.75f, 1f, 1f };
        for (int i = 0; i < blocked.Length; i++)
            Near(ArmorSoundMath.VolumeFactor(100, 100 - blocked[i]), soundVolumes[i], "sound volume " + blocked[i]);
        Near(ArmorSoundMath.VolumeFactor(0, 0), 0f, "empty armor calculation is silent");
        Near(ArmorSoundMath.VolumeFactor(100, 150), 0f, "damage amplification is silent");
        Near(ArmorSoundMath.VolumeFactor(100, -1), 1f, "overblock clamps");
        Near(ArmorSoundMath.VolumeFactor(double.NaN, 0), 0f, "invalid damage");
        Near(ArmorSoundMath.VolumeFactor(100, double.PositiveInfinity), 0f, "invalid residual");
        ArmorSoundAccumulator accumulator = new ArmorSoundAccumulator();
        Near(accumulator.VolumeFactor, 0f, "empty event is silent");
        accumulator.Add(80f, 0f);
        accumulator.Add(20f, 20f);
        Near(accumulator.BlockFraction, 0.8f, "mixed body parts weighted by incoming damage");
        Near(accumulator.VolumeFactor, 1f, "mixed body parts combined volume");
        ArmorSoundAccumulator partial = new ArmorSoundAccumulator();
        partial.Add(100f, 10f);
        partial.Add(100f, 90f);
        partial.Add(float.NaN, 0f);
        partial.Add(0f, 0f);
        Near(partial.BlockFraction, 0.5f, "multiple armor calculations weighted");
        Near(partial.VolumeFactor, 0.625f, "one combined volume");
        if (ArmorSoundMath.Classify(ArmorHitKind.Standard, true, true, true) != ArmorImpactSoundKind.Melee)
            throw new Exception("melee context must override weapon ranged flag");
        checks++;
        if (ArmorSoundMath.Classify(ArmorHitKind.Standard, true, false, true) != ArmorImpactSoundKind.Ranged)
            throw new Exception("ranged classification");
        checks++;
        foreach (ArmorHitKind kind in new[] { ArmorHitKind.Fire, ArmorHitKind.Explosion })
        {
            if (ArmorSoundMath.Classify(kind, true, true, true) != ArmorImpactSoundKind.None)
                throw new Exception("fire/explosion should be silent");
            checks++;
        }
        if (ArmorSoundMath.Classify(ArmorHitKind.Standard, false, true, true) != ArmorImpactSoundKind.None ||
            ArmorSoundMath.Classify(ArmorHitKind.Standard, true, false, false) != ArmorImpactSoundKind.None)
            throw new Exception("non-health/not melee or ranged should be silent");
        checks++;
        // AP04: group a primary hit and its additional damage into one clip.
        ArmorSoundAccumulator strike = new ArmorSoundAccumulator();
        ArmorSoundAccumulator primary = new ArmorSoundAccumulator();
        primary.Add(80f, 0f);
        ArmorSoundAccumulator extra = new ArmorSoundAccumulator();
        extra.Add(20f, 20f);
        strike.MergeFrom(primary);
        strike.MergeFrom(extra);
        Near(strike.BlockFraction, 0.8f, "whole attack block");
        Near(strike.VolumeFactor, 1f, "one whole attack volume");
        strike.MergeFrom(null);
        strike.MergeFrom(strike);
        Near(strike.BlockFraction, 0.8f, "invalid merges ignored");
        foreach (string sound in new[] { "Deflect_Metal", "Deflect_General", "MeleeHit_Metal_Sharp",
            "MeleeHit_Metal_Blunt", "BulletImpact_Metal" })
        {
            if (!ArmorSoundMath.ShouldReplaceVanilla(sound, false, 0.5f))
                throw new Exception("native armor overlap not replaceable: " + sound);
            checks++;
            if (ArmorSoundMath.ShouldReplaceVanilla(sound, false, 0f))
                throw new Exception("unprotected native impact must remain: " + sound);
            checks++;
        }
        foreach (string sound in new[] { "BulletImpact_Flesh", "BulletImpact_Ground",
            "Pawn_Melee_Miss", "Shot_AssaultRifle", "EnergyShield_AbsorbDamage", "AI_ArmorMeleeBlocked" })
        {
            if (ArmorSoundMath.ShouldReplaceVanilla(sound, false, 1f))
                throw new Exception("unrelated sound must remain: " + sound);
            checks++;
        }
        if (ArmorSoundMath.ShouldReplaceVanilla("ChosenMeleeHitPawn", true, 0.8f))
            throw new Exception("partially penetrating melee retains native hit sound");
        checks++;
        if (!ArmorSoundMath.ShouldReplaceVanilla("ChosenMeleeHitPawn", true, 1f))
            throw new Exception("fully blocked melee replaces selected native hit sound");
        checks++;
        if (ArmorSoundMath.ShouldReplaceVanilla("Deflect_Metal", false, float.NaN))
            throw new Exception("invalid block must not suppress original audio");
        checks++;
        // AP05: independently scale each calibrated sound, never combat damage.
        Near(ArmorSoundMath.NormalizeUserVolume(-0.2f), 0f, "user min");
        Near(ArmorSoundMath.NormalizeUserVolume(1.5f), 1f, "user max");
        Near(ArmorSoundMath.NormalizeUserVolume(float.NaN), 1f, "user invalid default");
        Near(ArmorSoundMath.NormalizeUserVolume(float.PositiveInfinity), 1f, "user infinity default");
        Near(ArmorSoundMath.NormalizeUserVolume(float.NegativeInfinity), 1f, "user negative infinity default");
        foreach (float volume in new[] { 0f, 0.01f, 0.25f, 0.5f, 1f })
        {
            for (int i = 0; i < blocked.Length; i++)
            {
                float automatic = ArmorSoundMath.VolumeFactor(100, 100 - blocked[i]);
                Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, automatic, volume, 0.73f),
                    soundVolumes[i] * volume, "melee volume " + volume + " " + blocked[i]);
                Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, automatic, 0.27f, volume),
                    soundVolumes[i] * volume, "ranged volume " + volume + " " + blocked[i]);
            }
        }
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, 1f, 0f, 1f), 0f, "muted melee allows native sound");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, 1f, 0f, 1f), 1f, "ranged still audible");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, 1f, 1f, 0f), 1f, "melee still audible");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, 1f, 1f, 0f), 0f, "muted ranged allows native sound");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.None, 1f, 1f, 1f), 0f, "ineligible attack silent");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, float.NaN, 1f, 1f), 0f, "invalid auto silent");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, float.PositiveInfinity, 1f, 1f), 0f, "infinite auto silent");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, -0.5f, 1f, 1f), 0f, "negative auto silent");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, 1.5f, 1f, 0.5f), 0.5f, "auto max");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Melee, 0.5f, float.NaN, 0f), 0.5f, "corrupt melee defaults");
        Near(ArmorSoundMath.FinalVolume(ArmorImpactSoundKind.Ranged, 0.5f, 0f, float.NaN), 0.5f, "corrupt ranged defaults");
        Console.WriteLine("Passed " + checks + " damage-tuning regression checks.");
    }
}
