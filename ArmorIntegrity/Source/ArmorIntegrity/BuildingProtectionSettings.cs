using UnityEngine;
using Verse;

namespace ArmorIntegrity
{
    public sealed partial class ArmorIntegritySettings
    {
        public bool buildingProtectionEnabled = false;
        public bool naturalRockRangedImmune = false;
        public bool excludeSpecialBuildings = true;
        public float buildingSharpReduction = 0.60f;
        public float buildingBluntReduction = 0.50f;
        public float buildingRangedReduction = 0.80f;
        public float buildingExplosionReduction = 0.20f;
        public float wallSharpReduction = 0.90f;
        public float wallBluntReduction = 0.70f;
        public float wallRangedReduction = 0.80f;
        public float wallExplosionReduction = 0f;

        private void ExposeBuildingProtection()
        {
            Scribe_Values.Look(ref buildingProtectionEnabled, "buildingProtectionEnabled", false);
            Scribe_Values.Look(ref naturalRockRangedImmune, "naturalRockRangedImmune", false);
            Scribe_Values.Look(ref excludeSpecialBuildings, "excludeSpecialBuildings", true);
            Scribe_Values.Look(ref buildingSharpReduction, "buildingSharpReduction", 0.60f);
            Scribe_Values.Look(ref buildingBluntReduction, "buildingBluntReduction", 0.50f);
            Scribe_Values.Look(ref buildingRangedReduction, "buildingRangedReduction", 0.80f);
            Scribe_Values.Look(ref buildingExplosionReduction, "buildingExplosionReduction", 0.20f);
            Scribe_Values.Look(ref wallSharpReduction, "wallSharpReduction", 0.90f);
            Scribe_Values.Look(ref wallBluntReduction, "wallBluntReduction", 0.70f);
            Scribe_Values.Look(ref wallRangedReduction, "wallRangedReduction", 0.80f);
            Scribe_Values.Look(ref wallExplosionReduction, "wallExplosionReduction", 0f);
        }

        public void ResetBuildingProtection()
        {
            buildingProtectionEnabled = false;
            naturalRockRangedImmune = false;
            excludeSpecialBuildings = true;
            buildingSharpReduction = 0.60f;
            buildingBluntReduction = 0.50f;
            buildingRangedReduction = 0.80f;
            buildingExplosionReduction = 0.20f;
            wallSharpReduction = 0.90f;
            wallBluntReduction = 0.70f;
            wallRangedReduction = 0.80f;
            wallExplosionReduction = 0f;
        }
    }
}
