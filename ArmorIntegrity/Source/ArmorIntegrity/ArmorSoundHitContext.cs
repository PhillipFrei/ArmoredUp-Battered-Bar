using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Sound;

namespace ArmorIntegrity
{
    internal sealed class ArmorSoundHitContext
    {
        [ThreadStatic]
        private static ArmorSoundHitContext current;

        private static bool playbackWarningLogged;
        private readonly ArmorSoundHitContext parent;
        private readonly Pawn pawn;
        private readonly Map map;
        private readonly IntVec3 position;
        private readonly ArmorImpactSoundKind kind;
        private readonly ArmorSoundAccumulator result;
        private bool completed;

        private ArmorSoundHitContext(Pawn pawn, DamageInfo info)
        {
            parent = current;
            this.pawn = pawn;
            // Capture before the hit can kill or despawn the pawn.
            map = pawn.Spawned ? pawn.Map : null;
            position = pawn.Position;
            kind = Classify(info);
            if (kind != ArmorImpactSoundKind.None)
                result = new ArmorSoundAccumulator();
        }

        private static ArmorImpactSoundKind Classify(DamageInfo info)
        {
            DamageDef def = info.Def;
            if (def == null || def.armorCategory == null || !def.harmsHealth ||
                def.defName == "Mining" || def.defName == "BluntCrushing" ||
                def.defName == "Vaporize" || def.defName == "AcidBurn" ||
                info.Category == DamageInfo.SourceCategory.Collapse)
                return ArmorImpactSoundKind.None;

            ArmorHitKind damageKind = DamageTuningMath.Classify(
                def.isExplosive, def.defName,
                def.workerClass != null && typeof(DamageWorker_Flame).IsAssignableFrom(def.workerClass));

            // Match actual melee attacks rather than mistaking a rifle-stock blow
            // for a shot. The Tool fallback also covers direct modded melee damage.
            bool melee = MeleeDamageContext.Active || info.Tool != null;
            bool ranged = def.isRanged ||
                def.defName == "Bullet" || def.defName == "Arrow" ||
                def.defName == "ArrowHighVelocity" || def.defName == "RangedStab" ||
                (info.Weapon != null && (info.Weapon.IsRangedWeapon || info.Weapon.projectile != null));
            return ArmorSoundMath.Classify(damageKind, def.harmsHealth, melee, ranged);
        }

        internal static ArmorSoundHitContext Begin(Thing victim, DamageInfo info)
        {
            Pawn pawn = victim as Pawn;
            if (pawn == null)
                return null;

            // Push a frame even for an ineligible pawn damage event, so nested
            // fire/other damage can never contaminate the outer melee/ranged frame.
            ArmorSoundHitContext frame = new ArmorSoundHitContext(pawn, info);
            current = frame;
            return frame;
        }

        internal static void RecordArmorResult(Pawn pawn, DamageDef def, float before, float after)
        {
            ArmorSoundHitContext frame = current;
            if (frame == null || frame.pawn != pawn || frame.result == null || frame.completed)
                return;

            // A DamageDef may have been replaced by another patch since TakeDamage.
            // If it changed to fire/explosive, don't count it as an armor impact.
            if (def != null && DamageTuningMath.Classify(def.isExplosive, def.defName,
                    def.workerClass != null && typeof(DamageWorker_Flame).IsAssignableFrom(def.workerClass))
                != ArmorHitKind.Standard)
                return;

            frame.result.Add(before, after);
        }

        internal static void End(ArmorSoundHitContext frame, bool play)
        {
            if (frame == null || frame.completed)
                return;

            frame.completed = true;
            if (ReferenceEquals(current, frame))
                current = frame.parent;

            if (!play || frame.map == null || frame.result == null || frame.result.VolumeFactor <= 0f)
                return;

            try
            {
                SoundDef sound = frame.kind == ArmorImpactSoundKind.Melee
                    ? ArmorIntegrityDefOf.AI_ArmorMeleeBlocked
                    : ArmorIntegrityDefOf.AI_ArmorRangedBlocked;
                if (sound == null)
                    return;

                SoundInfo info = SoundInfo.InMap(new TargetInfo(frame.position, frame.map));
                info.volumeFactor = frame.result.VolumeFactor;
                sound.PlayOneShot(info);

                ArmorIntegritySettings settings = ArmorIntegrityMod.Settings;
                if (settings != null && settings.debugCombatLogging)
                    Log.Message("[Armor Integrity] armor sound | " + frame.kind +
                        " | blocked=" + frame.result.BlockFraction.ToString("P1") +
                        " | volumeFactor=" + info.volumeFactor.ToString("0.###"));
            }
            catch (Exception ex)
            {
                // Optional audio must never break the combat event.
                if (!playbackWarningLogged)
                {
                    playbackWarningLogged = true;
                    Log.Warning("[Armor Integrity] Unable to play armor impact sound: " + ex);
                }
            }
        }
    }

    // Observe normal damage events without reading or mutating the actual injury
    // result. One frame and at most one custom clip per Thing.TakeDamage on a pawn.
    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    internal static class ArmorSoundDamagePatch
    {
        [HarmonyPrefix]
        private static void Prefix(Thing __instance, DamageInfo dinfo, out ArmorSoundHitContext __state)
        {
            __state = ArmorSoundHitContext.Begin(__instance, dinfo);
        }

        [HarmonyPostfix]
        private static void Postfix(ArmorSoundHitContext __state)
        {
            ArmorSoundHitContext.End(__state, true);
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, ArmorSoundHitContext __state)
        {
            // The finalizer also executes on success; End is idempotent.
            ArmorSoundHitContext.End(__state, false);
            return __exception;
        }
    }
}
