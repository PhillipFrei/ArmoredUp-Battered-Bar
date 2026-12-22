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
        Console.WriteLine("Passed " + checks + " damage-tuning regression checks.");
    }
}
