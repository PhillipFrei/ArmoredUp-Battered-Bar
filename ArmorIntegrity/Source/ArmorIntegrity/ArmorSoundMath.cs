using System;

namespace ArmorIntegrity
{
    internal enum ArmorImpactSoundKind
    {
        None,
        Melee,
        Ranged
    }

    // No RimWorld/Unity dependency: used by both the mod and regression tests.
    internal static class ArmorSoundMath
    {
        internal static ArmorImpactSoundKind Classify(ArmorHitKind damageKind,
            bool harmsHealth, bool isMelee, bool isRanged)
        {
            if (!harmsHealth || damageKind != ArmorHitKind.Standard)
                return ArmorImpactSoundKind.None;
            if (isMelee)
                return ArmorImpactSoundKind.Melee;
            if (isRanged)
                return ArmorImpactSoundKind.Ranged;
            return ArmorImpactSoundKind.None;
        }

        internal static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        internal static float BlockFraction(double incoming, double outgoing)
        {
            if (!IsFinite(incoming) || !IsFinite(outgoing) || incoming <= 0.0)
                return 0f;
            return (float)Math.Max(0.0, Math.Min(1.0, 1.0 - outgoing / incoming));
        }

        internal static float VolumeFactor(double incoming, double outgoing)
        {
            // At 80% absorption the clip is played at its calibrated base volume.
            return Math.Min(1f, BlockFraction(incoming, outgoing) / 0.8f);
        }
    }

    internal sealed class ArmorSoundAccumulator
    {
        // Accumulate armor processing for the same actual damage event;
        // never count each armor layer as a separate sound.
        private double incoming;
        private double outgoing;

        internal void Add(float before, float after)
        {
            if (!ArmorSoundMath.IsFinite(before) || !ArmorSoundMath.IsFinite(after) || before <= 0f)
                return;
            incoming += before;
            outgoing += Math.Max(0f, Math.Min(before, after));
        }

        internal float BlockFraction
        {
            get { return ArmorSoundMath.BlockFraction(incoming, outgoing); }
        }

        internal float VolumeFactor
        {
            get { return ArmorSoundMath.VolumeFactor(incoming, outgoing); }
        }
    }
}
