using System;

namespace ArmorIntegrity
{
    internal enum ArmorHitKind
    {
        Standard,
        Fire,
        Explosion
    }

    // No RimWorld/Unity dependency: this is also compiled in the formula regression tests.
    internal static class DamageTuningMath
    {
        internal const float DefaultFireWear = 1f;
        internal const float DefaultExplosionAp = 5f;

        internal static ArmorHitKind Classify(bool isExplosive, string defName, bool flameWorker)
        {
            // Explosive takes priority; do not also apply the fire wear multiplier.
            if (isExplosive)
                return ArmorHitKind.Explosion;
            if (defName == "Flame" || defName == "Burn" || flameWorker)
                return ArmorHitKind.Fire;
            return ArmorHitKind.Standard;
        }

        private static float Normalize(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallback;
            return Math.Max(min, Math.Min(max, value));
        }

        internal static float NormalizeFireWear(float value)
        {
            return Normalize(value, 0f, 10f, DefaultFireWear);
        }

        internal static float NormalizeExplosionAp(float value)
        {
            return Normalize(value, 0.5f, 25f, DefaultExplosionAp);
        }

        internal static float ScalePenetration(float ap, ArmorHitKind kind, float multiplier)
        {
            if (kind != ArmorHitKind.Explosion)
                return ap;
            return (float)Math.Min((double)float.MaxValue, (double)ap * NormalizeExplosionAp(multiplier));
        }

        internal static float ScaleWear(float wear, ArmorHitKind kind, float multiplier)
        {
            if (kind != ArmorHitKind.Fire)
                return wear;
            float normalized = NormalizeFireWear(multiplier);
            if (normalized == 0f)
                return 0f;
            return (float)Math.Min((double)float.MaxValue, (double)wear * normalized);
        }

        internal static float CalculateLayerPassthroughFactor(
            float standardFactor, bool isMelee, bool useLegacyMeleeDamping, float effectiveBlock)
        {
            // Non-melee attacks retain their original configurable factor.
            if (!isMelee)
                return standardFactor;

            // The original v1.5 formula remains available without reinstalling.
            if (useLegacyMeleeDamping)
                return 0.25f;

            // Adaptive melee damping: 75% extra reduction only at full effective
            // block; a layer that blocks nothing does not damp the residual damage.
            float block = Math.Max(0f, Math.Min(1f, effectiveBlock));
            return 1f - 0.75f * block;
        }

        internal static float CalculateExplosionBlock(float armor, float ap)
        {
            if (armor <= 0f)
                return 0f;
            if (ap <= 0f)
                return 1f;
            // A smooth ratio avoids the hard 100% threshold of the standard rule.
            // Use double intermediates to avoid overflow when adding very high stats.
            return (float)((double)armor / ((double)armor + ap));
        }
    }
}
