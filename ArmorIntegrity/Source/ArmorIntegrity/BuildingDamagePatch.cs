using HarmonyLib;
using Verse;

namespace ArmorIntegrity
{
    // One entry point per normal damage event. Leave vanilla and modded damage
    // multipliers intact; never change shared DamageDefs or ThingDefs.
    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    internal static class BuildingDamagePatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Low)]
        private static bool Prefix(Thing __instance, ref DamageInfo dinfo, ref DamageWorker.DamageResult __result)
        {
            if (__instance == null || __instance.def == null ||
                __instance.def.category != ThingCategory.Building ||
                dinfo.Amount <= 0f || float.IsNaN(dinfo.Amount) || float.IsInfinity(dinfo.Amount))
                return true;

            ArmorIntegritySettings settings = ArmorIntegrityMod.Settings;
            float reduction = BuildingProtectionUtility.GetReduction(__instance, dinfo, settings);
            if (reduction <= 0f)
                return true;

            float before = dinfo.Amount;
            float after = before * (1f - reduction);
            if (settings.debugCombatLogging)
                Log.Message("[Armor Integrity] building " + __instance.LabelCap +
                    " | " + BuildingProtectionUtility.Classify(dinfo) +
                    " | " + dinfo.Def.defName + " | reduction=" + (reduction * 100f).ToString("0.#") +
                    "% | D " + before.ToString("0.###") + "->" + after.ToString("0.###"));

            if (reduction >= 1f)
            {
                __result = new DamageWorker.DamageResult();
                return false;
            }

            dinfo.SetAmount(after);
            return true;
        }
    }
}
