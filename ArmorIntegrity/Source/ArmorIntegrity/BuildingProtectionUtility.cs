using RimWorld;
using UnityEngine;
using Verse;

namespace ArmorIntegrity
{
    internal enum BuildingDamageKind
    {
        Other,
        SharpMelee,
        Blunt,
        Ranged,
        Explosion
    }

    internal static class BuildingProtectionUtility
    {
        public static bool ConflictingModActive
        {
            get { return ModsConfig.IsActive("victor.wallsaresolid"); }
        }

        public static bool IsNaturalRock(ThingDef def)
        {
            return def.building != null &&
                (def.building.isNaturalRock || def.building.isResourceRock);
        }

        public static bool IsWall(ThingDef def)
        {
            return def.IsWall || IsNaturalRock(def);
        }

        public static bool IsSpecialBuilding(Thing thing)
        {
            return thing is Building_Turret || thing is Hive ||
                thing.def.isMechClusterThreat ||
                (thing.def.building != null &&
                    (thing.def.building.IsTurret || thing.def.building.minMechClusterPoints > 0));
        }

        public static BuildingDamageKind Classify(DamageInfo info)
        {
            DamageDef def = info.Def;
            if (def == null || !def.harmsHealth ||
                def.defName == "Mining" || def.defName == "BluntCrushing" ||
                info.Category == DamageInfo.SourceCategory.Collapse)
                return BuildingDamageKind.Other;

            // Explosive projectiles use the explosion slider, not the ranged slider.
            if (def.isExplosive)
                return BuildingDamageKind.Explosion;

            bool melee = MeleeDamageContext.Active || info.Tool != null;
            // Do not mistake rifle-stock melee attacks for shots.
            if (!melee && (def.isRanged ||
                def.defName == "Bullet" || def.defName == "Arrow" ||
                def.defName == "ArrowHighVelocity" || def.defName == "RangedStab" ||
                (info.Weapon != null && (info.Weapon.IsRangedWeapon || info.Weapon.projectile != null))))
                return BuildingDamageKind.Ranged;

            string armor = def.armorCategory != null ? def.armorCategory.defName : "";
            if (armor == "Blunt" || def.defName == "Blunt" || def.defName == "Crush")
                return BuildingDamageKind.Blunt;
            if (armor == "Sharp" || def.defName == "Cut" || def.defName == "Stab" ||
                def.defName == "Poke" || def.defName == "Bite" || def.defName == "Scratch")
                return BuildingDamageKind.SharpMelee;

            return BuildingDamageKind.Other;
        }

        public static float GetReduction(Thing victim, DamageInfo info, ArmorIntegritySettings s)
        {
            if (s == null || !s.buildingProtectionEnabled || victim == null ||
                victim.def == null || victim.def.category != ThingCategory.Building ||
                !victim.def.useHitPoints || victim.Destroyed || ConflictingModActive)
                return 0f;

            BuildingDamageKind kind = Classify(info);
            if (kind == BuildingDamageKind.Other)
                return 0f;
            if (s.naturalRockRangedImmune && kind == BuildingDamageKind.Ranged && IsNaturalRock(victim.def))
                return 1f;
            if (s.excludeSpecialBuildings && IsSpecialBuilding(victim))
                return 0f;

            bool wall = IsWall(victim.def);
            float reduction;
            switch (kind)
            {
                case BuildingDamageKind.SharpMelee:
                    reduction = wall ? s.wallSharpReduction : s.buildingSharpReduction;
                    break;
                case BuildingDamageKind.Blunt:
                    reduction = wall ? s.wallBluntReduction : s.buildingBluntReduction;
                    break;
                case BuildingDamageKind.Ranged:
                    reduction = wall ? s.wallRangedReduction : s.buildingRangedReduction;
                    break;
                case BuildingDamageKind.Explosion:
                    reduction = wall ? s.wallExplosionReduction : s.buildingExplosionReduction;
                    break;
                default:
                    return 0f;
            }
            return float.IsNaN(reduction) ? 0f : Mathf.Clamp01(reduction);
        }
    }
}
