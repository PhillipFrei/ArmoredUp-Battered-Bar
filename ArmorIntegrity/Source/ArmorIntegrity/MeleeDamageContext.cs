using System;
using HarmonyLib;
using RimWorld;

namespace ArmorIntegrity
{
    internal static class MeleeDamageContext
    {
        [ThreadStatic]
        private static int depth;

        public static bool Active
        {
            get { return depth > 0; }
        }

        public static void Enter()
        {
            depth++;
        }

        public static void Exit()
        {
            if (depth > 0)
                depth--;
        }
    }

    // GetPostArmorDamage itself does not receive the originating Verb/DamageInfo.
    // Mark the synchronous melee damage call instead of guessing from DamageDef names.
    [HarmonyPatch(typeof(Verb_MeleeAttackDamage), "ApplyMeleeDamageToTarget")]
    internal static class Verb_MeleeAttackDamage_ApplyMeleeDamageToTarget_Patch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            MeleeDamageContext.Enter();
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception)
        {
            MeleeDamageContext.Exit();
            return __exception;
        }
    }
}
