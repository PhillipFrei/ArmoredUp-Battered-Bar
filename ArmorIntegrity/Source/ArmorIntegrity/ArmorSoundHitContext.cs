using System;
using System.Collections.Generic;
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

        private readonly ArmorSoundHitContext parent;
        private readonly Pawn pawn;
        private readonly Map map;
        private readonly IntVec3 position;
        private readonly ArmorImpactSoundKind kind;
        private readonly ArmorSoundAccumulator result;
        private readonly ArmorSoundAttackContext attack;
        private List<DeferredImpactSound> deferred;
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
            {
                result = new ArmorSoundAccumulator();
                attack = ArmorSoundAttackContext.Match(pawn, kind);
            }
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

        internal static bool TryDeferVanilla(SoundDef sound, SoundInfo info)
        {
            ArmorSoundHitContext frame = current;
            if (frame == null)
                return ArmorSoundAttackContext.TryDeferVanilla(sound, info);

            // Never fall back to an outer attack while processing an unrelated
            // or ineligible nested pawn damage event.
            if (frame.completed || !ArmorSoundPlayback.CanPlay(frame.kind, frame.map, frame.result) ||
                !ArmorSoundPlayback.MatchesTarget(info, frame.pawn, frame.map, frame.position) ||
                !ArmorSoundMath.ShouldReplaceVanilla(sound.defName, false, frame.result.BlockFraction))
                return false;

            if (frame.deferred == null)
                frame.deferred = new List<DeferredImpactSound>();
            frame.deferred.Add(new DeferredImpactSound(sound, info));
            return true;
        }

        internal static void End(ArmorSoundHitContext frame, bool play)
        {
            if (frame == null || frame.completed)
                return;

            frame.completed = true;
            if (ReferenceEquals(current, frame))
                current = frame.parent;

            if (play && frame.attack != null && frame.attack.AddEvent(frame.result, frame.deferred))
                return;

            bool played = play && ArmorSoundPlayback.TryPlay(frame.kind, frame.map, frame.position,
                frame.result, frame.deferred != null ? frame.deferred.Count : 0);
            if (!played)
                ArmorSoundPlayback.Replay(frame.deferred);
            else if (frame.deferred != null)
                frame.deferred.Clear();
        }
    }

    // Observe normal damage events without reading or mutating the actual injury
    // result. Aggregate into a known outer attack, or fall back to one clip per damage event.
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
