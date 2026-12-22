using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Sound;

namespace ArmorIntegrity
{
    internal sealed class ArmorSoundAttackContext
    {
        [ThreadStatic]
        private static ArmorSoundAttackContext current;

        private readonly ArmorSoundAttackContext parent;
        private readonly Pawn target;
        private readonly Map map;
        private readonly IntVec3 position;
        private readonly ArmorImpactSoundKind kind;
        private readonly Verb_MeleeAttack meleeVerb;
        private readonly ArmorSoundAccumulator result = new ArmorSoundAccumulator();
        private readonly List<DeferredImpactSound> deferred = new List<DeferredImpactSound>();
        private SoundDef selectedMeleeHit;
        private bool completed;

        private ArmorSoundAttackContext(Pawn target, ArmorImpactSoundKind kind, Verb_MeleeAttack meleeVerb)
        {
            parent = current;
            this.target = target;
            this.kind = kind;
            this.meleeVerb = meleeVerb;
            map = target != null && target.Spawned ? target.Map : null;
            position = target != null ? target.Position : IntVec3.Invalid;
        }

        internal static ArmorSoundAttackContext Begin(Pawn target, ArmorImpactSoundKind kind, Verb_MeleeAttack meleeVerb = null)
        {
            // Always isolate nested attack scopes, even for an attack on a building.
            ArmorSoundAttackContext scope = new ArmorSoundAttackContext(target, kind, meleeVerb);
            current = scope;
            return scope;
        }

        internal static ArmorSoundAttackContext Match(Pawn target, ArmorImpactSoundKind kind)
        {
            ArmorSoundAttackContext scope = current;
            return scope != null && !scope.completed && scope.target == target &&
                scope.kind == kind && kind != ArmorImpactSoundKind.None ? scope : null;
        }

        internal static void RememberMeleeHit(Verb_MeleeAttack verb, SoundDef sound)
        {
            if (current != null && !current.completed && current.meleeVerb == verb)
                current.selectedMeleeHit = sound;
        }

        internal bool AddEvent(ArmorSoundAccumulator damage, List<DeferredImpactSound> pending)
        {
            if (completed)
                return false;
            result.MergeFrom(damage);
            if (pending != null && pending.Count > 0)
            {
                deferred.AddRange(pending);
                pending.Clear();
            }
            return true;
        }

        internal static bool TryDeferVanilla(SoundDef sound, SoundInfo info)
        {
            ArmorSoundAttackContext scope = current;
            if (scope == null || scope.completed ||
                !ArmorSoundPlayback.CanPlay(scope.kind, scope.map, scope.result) ||
                !ArmorSoundPlayback.MatchesTarget(info, scope.target, scope.map, scope.position))
                return false;

            bool selectedMelee = scope.kind == ArmorImpactSoundKind.Melee &&
                ReferenceEquals(sound, scope.selectedMeleeHit);
            if (!ArmorSoundMath.ShouldReplaceVanilla(sound.defName, selectedMelee, scope.result.BlockFraction))
                return false;

            scope.deferred.Add(new DeferredImpactSound(sound, info));
            return true;
        }

        internal static void End(ArmorSoundAttackContext scope, bool play)
        {
            if (scope == null || scope.completed)
                return;
            scope.completed = true;
            if (ReferenceEquals(current, scope))
                current = scope.parent;

            // One clip for all eligible damage events of this strike/projectile.
            // If custom audio cannot be played, preserve buffered vanilla sounds.
            bool played = play && ArmorSoundPlayback.TryPlay(scope.kind, scope.map, scope.position,
                scope.result, scope.deferred.Count);
            if (!played)
                ArmorSoundPlayback.Replay(scope.deferred);
            else
                scope.deferred.Clear();
        }
    }

    // The local RW1.7 DLL plays SoundHitPawn after ApplyMeleeDamageToTarget,
    // so the scope must cover the whole TryCastShot, not just TakeDamage.
    [HarmonyPatch(typeof(Verb_MeleeAttack), "TryCastShot")]
    internal static class ArmorSoundMeleeAttackScopePatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
        {
            return AccessTools.DeclaredMethod(typeof(Verb_MeleeAttack), "TryCastShot", Type.EmptyTypes) != null;
        }

        [HarmonyPrefix]
        private static void Prefix(Verb_MeleeAttack __instance, out ArmorSoundAttackContext __state)
        {
            __state = ArmorSoundAttackContext.Begin(__instance.CurrentTarget.Thing as Pawn,
                ArmorImpactSoundKind.Melee, __instance);
        }

        [HarmonyPostfix]
        private static void Postfix(ArmorSoundAttackContext __state)
        {
            ArmorSoundAttackContext.End(__state, true);
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, ArmorSoundAttackContext __state)
        {
            ArmorSoundAttackContext.End(__state, false);
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Verb_MeleeAttack), "SoundHitPawn")]
    internal static class ArmorSoundMeleeHitSelectionPatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
        {
            var method = AccessTools.DeclaredMethod(typeof(Verb_MeleeAttack), "SoundHitPawn", Type.EmptyTypes);
            return method != null && method.ReturnType == typeof(SoundDef);
        }

        [HarmonyPostfix]
        private static void Postfix(Verb_MeleeAttack __instance, SoundDef __result)
        {
            ArmorSoundAttackContext.RememberMeleeHit(__instance, __result);
        }
    }

    // A standard bullet can apply primary and ExtraDamages via separate
    // TakeDamage calls. Group the eligible portions of one bullet impact.
    [HarmonyPatch(typeof(Bullet), "Impact", new Type[] { typeof(Thing), typeof(bool) })]
    internal static class ArmorSoundBulletScopePatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
        {
            return AccessTools.DeclaredMethod(typeof(Bullet), "Impact",
                new Type[] { typeof(Thing), typeof(bool) }) != null;
        }

        [HarmonyPrefix]
        private static void Prefix(Thing __0, out ArmorSoundAttackContext __state)
        {
            __state = ArmorSoundAttackContext.Begin(__0 as Pawn, ArmorImpactSoundKind.Ranged);
        }

        [HarmonyPostfix]
        private static void Postfix(ArmorSoundAttackContext __state)
        {
            ArmorSoundAttackContext.End(__state, true);
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, ArmorSoundAttackContext __state)
        {
            ArmorSoundAttackContext.End(__state, false);
            return __exception;
        }
    }
}
