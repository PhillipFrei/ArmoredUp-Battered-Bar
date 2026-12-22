using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;
using Verse.Sound;

namespace ArmorIntegrity
{
    internal struct DeferredImpactSound
    {
        internal readonly SoundDef Def;
        internal readonly SoundInfo Info;

        internal DeferredImpactSound(SoundDef def, SoundInfo info)
        {
            Def = def;
            Info = info;
        }
    }

    internal static class ArmorSoundPlayback
    {
        [ThreadStatic]
        private static int bypassDepth;

        private static bool warningLogged;

        internal static bool Bypassing { get { return bypassDepth > 0; } }

        internal static void WarnOnce(Exception ex)
        {
            if (warningLogged)
                return;
            warningLogged = true;
            Log.Warning("[Armor Integrity] Optional armor sound operation failed: " + ex);
        }

        internal static SoundDef GetSound(ArmorImpactSoundKind kind)
        {
            if (kind == ArmorImpactSoundKind.Melee)
                return ArmorIntegrityDefOf.AI_ArmorMeleeBlocked;
            if (kind == ArmorImpactSoundKind.Ranged)
                return ArmorIntegrityDefOf.AI_ArmorRangedBlocked;
            return null;
        }

        private static float GetFinalVolume(ArmorImpactSoundKind kind, ArmorSoundAccumulator result)
        {
            if (result == null)
                return 0f;
            ArmorIntegritySettings settings = ArmorIntegrityMod.Settings;
            return ArmorSoundMath.FinalVolume(kind, result.VolumeFactor,
                settings != null ? settings.meleeArmorSoundVolume : 1f,
                settings != null ? settings.rangedArmorSoundVolume : 1f);
        }

        internal static bool CanPlay(ArmorImpactSoundKind kind, Map map, ArmorSoundAccumulator result)
        {
            // At 0% leave vanilla audio untouched, rather than buffering it.
            return map != null && GetFinalVolume(kind, result) > 0f && GetSound(kind) != null;
        }

        internal static bool MatchesTarget(SoundInfo info, Pawn target, Map map, IntVec3 position)
        {
            if (target == null || map == null || info.IsOnCamera)
                return false;
            TargetInfo maker = info.Maker;
            if (maker.Map != map)
                return false;
            // Do not match an unrelated thing at the same cell. Vanilla's
            // positional effecters use a cell-only TargetInfo.
            if (maker.Thing != null)
                return ReferenceEquals(maker.Thing, target);
            return maker.Cell == position;
        }

        internal static bool TryPlay(ArmorImpactSoundKind kind, Map map, IntVec3 position,
            ArmorSoundAccumulator result, int pendingCount)
        {
            float volume = GetFinalVolume(kind, result);
            if (map == null || volume <= 0f || GetSound(kind) == null)
                return false;

            bypassDepth++;
            try
            {
                SoundDef sound = GetSound(kind);
                SoundInfo info = SoundInfo.InMap(new TargetInfo(position, map));
                info.volumeFactor = volume;
                sound.PlayOneShot(info);

                ArmorIntegritySettings settings = ArmorIntegrityMod.Settings;
                if (settings != null && settings.debugCombatLogging)
                    Log.Message("[Armor Integrity] armor sound | " + kind +
                        " | blocked=" + result.BlockFraction.ToString("P1") +
                        " | autoVolume=" + result.VolumeFactor.ToString("0.###") +
                        " | volumeFactor=" + info.volumeFactor.ToString("0.###") +
                        " | replacedVanilla=" + pendingCount);
                return true;
            }
            catch (Exception ex)
            {
                WarnOnce(ex);
                return false;
            }
            finally
            {
                bypassDepth--;
            }
        }

        internal static void Replay(List<DeferredImpactSound> deferred)
        {
            if (deferred == null || deferred.Count == 0)
                return;
            bypassDepth++;
            try
            {
                foreach (DeferredImpactSound item in deferred)
                {
                    try
                    {
                        if (item.Def != null)
                            item.Def.PlayOneShot(item.Info);
                    }
                    catch (Exception ex)
                    {
                        WarnOnce(ex);
                    }
                }
            }
            finally
            {
                deferred.Clear();
                bypassDepth--;
            }
        }
    }

    // Only intercept one-shot playback, never the damage effecter itself:
    // sparks, particles and damage flags are left intact.
    [HarmonyPatch(typeof(SoundStarter), nameof(SoundStarter.PlayOneShot))]
    internal static class ArmorSoundOverlapPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(SoundDef __0, SoundInfo __1)
        {
            if (ArmorSoundPlayback.Bypassing || __0 == null)
                return true;
            try
            {
                return !ArmorSoundHitContext.TryDeferVanilla(__0, __1);
            }
            catch (Exception ex)
            {
                // In doubt, allow the original sound to play.
                ArmorSoundPlayback.WarnOnce(ex);
                return true;
            }
        }
    }
}
