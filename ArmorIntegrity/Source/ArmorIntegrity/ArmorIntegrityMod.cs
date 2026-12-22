using UnityEngine;
using Verse;

namespace ArmorIntegrity
{
    public sealed partial class ArmorIntegritySettings : ModSettings
    {
        public float degradationFactor = 0.10f;
        public float fallbackApPerDamage = 0.015f;
        public float batteredRecoveryPerDay = 0.50f;
        public float passthroughDamageFactor = 0.75f;
        public bool useLegacyMeleeDamping = false;
        public float fireWearMultiplier = DamageTuningMath.DefaultFireWear;
        public float explosionApMultiplier = DamageTuningMath.DefaultExplosionAp;
        public float meleeArmorSoundVolume = 1f;
        public float rangedArmorSoundVolume = 1f;
        public bool showBatteredBar = true;
        public bool debugCombatLogging = false;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref degradationFactor, "degradationFactor", 0.10f);
            Scribe_Values.Look(ref fallbackApPerDamage, "fallbackApPerDamage", 0.015f);
            Scribe_Values.Look(ref batteredRecoveryPerDay, "batteredRecoveryPerDay", 0.50f);
            Scribe_Values.Look(ref passthroughDamageFactor, "passthroughDamageFactor", 0.75f);
            Scribe_Values.Look(ref useLegacyMeleeDamping, "useLegacyMeleeDamping", false);
            Scribe_Values.Look(ref fireWearMultiplier, "fireWearMultiplier", DamageTuningMath.DefaultFireWear);
            Scribe_Values.Look(ref explosionApMultiplier, "explosionApMultiplier", DamageTuningMath.DefaultExplosionAp);
            fireWearMultiplier = DamageTuningMath.NormalizeFireWear(fireWearMultiplier);
            explosionApMultiplier = DamageTuningMath.NormalizeExplosionAp(explosionApMultiplier);
            Scribe_Values.Look(ref meleeArmorSoundVolume, "meleeArmorSoundVolume", 1f);
            Scribe_Values.Look(ref rangedArmorSoundVolume, "rangedArmorSoundVolume", 1f);
            meleeArmorSoundVolume = ArmorSoundMath.NormalizeUserVolume(meleeArmorSoundVolume);
            rangedArmorSoundVolume = ArmorSoundMath.NormalizeUserVolume(rangedArmorSoundVolume);
            Scribe_Values.Look(ref showBatteredBar, "showBatteredBar", true);
            Scribe_Values.Look(ref debugCombatLogging, "debugCombatLogging", false);
            ExposeBuildingProtection();
            base.ExposeData();
        }

        public void ResetToDefaults()
        {
            degradationFactor = 0.10f;
            fallbackApPerDamage = 0.015f;
            batteredRecoveryPerDay = 0.50f;
            passthroughDamageFactor = 0.75f;
            useLegacyMeleeDamping = false;
            fireWearMultiplier = DamageTuningMath.DefaultFireWear;
            explosionApMultiplier = DamageTuningMath.DefaultExplosionAp;
            meleeArmorSoundVolume = 1f;
            rangedArmorSoundVolume = 1f;
            showBatteredBar = true;
            debugCombatLogging = false;
        }
    }

    public sealed class ArmorIntegrityMod : Mod
    {
        public static ArmorIntegritySettings Settings = new ArmorIntegritySettings();

        private bool buildingPage;
        private Vector2 settingsScroll;
        private float settingsContentHeight = 760f;

        public ArmorIntegrityMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ArmorIntegritySettings>();
        }

        public override string SettingsCategory()
        {
            return "Armor Integrity";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            float halfWidth = (inRect.width - 8f) * 0.5f;
            if (Widgets.ButtonText(new Rect(inRect.x, inRect.y, halfWidth, 32f), "Pawn-Rüstung"))
            {
                buildingPage = false;
                settingsScroll = Vector2.zero;
            }
            if (Widgets.ButtonText(new Rect(inRect.x + halfWidth + 8f, inRect.y, halfWidth, 32f), "Gebäudeschutz"))
            {
                buildingPage = true;
                settingsScroll = Vector2.zero;
            }
            Rect scrollRect = new Rect(inRect.x, inRect.y + 40f, inRect.width, Mathf.Max(0f, inRect.height - 40f));
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(1f, scrollRect.width - 20f),
                Mathf.Max(scrollRect.height, settingsContentHeight));
            Widgets.BeginScrollView(scrollRect, ref settingsScroll, viewRect);
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            if (buildingPage)
                DrawBuildingSettings(listing);
            else
                DrawArmorSettings(listing);

            settingsContentHeight = listing.CurHeight + 20f;
            listing.End();
            Widgets.EndScrollView();
            base.DoSettingsWindowContents(inRect);
        }

        private static void DrawArmorSettings(Listing_Standard listing)
        {

            listing.Label("Rüstungsverschleiß-Faktor: " + Settings.degradationFactor.ToString("0.000"));
            Settings.degradationFactor = listing.Slider(Settings.degradationFactor, 0f, 0.50f);
            listing.Label("Verschleiß pro Treffer = Damage × AP ÷ aktuelle Sharp-AR × Faktor. Standard: 0.100");
            listing.Gap();

            listing.Label("Fallback-AP pro Damage: " + Settings.fallbackApPerDamage.ToString("0.000"));
            Settings.fallbackApPerDamage = listing.Slider(Settings.fallbackApPerDamage, 0f, 0.05f);
            listing.Label("Nur wenn ein Treffer keine brauchbare AP liefert. AP = Damage × Wert. Standard: 0.015");
            listing.Gap();

            listing.Label("Weitergeleiteter Schaden: " + (Settings.passthroughDamageFactor * 100f).ToString("0") + "%");
            Settings.passthroughDamageFactor = listing.Slider(Settings.passthroughDamageFactor, 0.25f, 1.00f);
            listing.Label("Restschaden-Faktor außerhalb des Nahkampfs nach jeder Rüstungsschicht. AP wird davon nicht zusätzlich reduziert. Standard: 75%.");
            listing.Gap();

            listing.CheckboxLabeled("Alte Nahkampf-Restschadensdämpfung verwenden", ref Settings.useLegacyMeleeDamping,
                "Aktiv: alter fester 25%-Restschadensfaktor. Inaktiv: zusätzliche Dämpfung proportional zur tatsächlichen Blockleistung (Standard).");
            listing.Label(Settings.useLegacyMeleeDamping
                ? "Alte Berechnung aktiv: stets 75% zusätzliche Dämpfung je Rüstungsschicht."
                : "Neue Berechnung aktiv: zusätzliche Dämpfung = 75% × tatsächlicher Blockanteil.");
            listing.Gap();

            listing.Label("Rüstungsverschleiß durch Feuer: " + Settings.fireWearMultiplier.ToString("0.0") + "×");
            Settings.fireWearMultiplier = Mathf.Round(listing.Slider(Settings.fireWearMultiplier, 0f, 10f) * 10f) / 10f;
            listing.Label("0× = kein Armor-Integrity-Verschleiß durch Feuer. Standard: 1×. Kein direkter Körperschaden-Multiplikator.");
            listing.Gap();

            listing.Label("Explosionsdurchdringung: " + Settings.explosionApMultiplier.ToString("0.0") + "×");
            Settings.explosionApMultiplier = Mathf.Round(listing.Slider(Settings.explosionApMultiplier, 0.5f, 25f) * 10f) / 10f;
            listing.Label("AP-Multiplikator für als explosiv definierte Treffer (auch Verschleiß). Eigene Blockformel. Standard: 5×.");
            listing.Gap();

            listing.Label("Battered-Regeneration pro Tag: " + (Settings.batteredRecoveryPerDay * 100f).ToString("0") + "%");
            Settings.batteredRecoveryPerDay = listing.Slider(Settings.batteredRecoveryPerDay, 0f, 2f);
            listing.Label("Regeneration intrinsischer Rüstung aus Genen, Implantaten und natürlicher Rüstung. Standard: 50% pro Tag.");
            listing.Gap();

            listing.GapLine();
            listing.Label("Rüstungsgeräusche");
            DrawSoundVolume(listing, "Nahkampf", ref Settings.meleeArmorSoundVolume);
            DrawSoundVolume(listing, "Fernkampf", ref Settings.rangedArmorSoundVolume);
            listing.Label("100% = normale Grundlautstärke ab 80% abgefangenem Schaden. 0% = eigener Ton aus, Originalgeräusche bleiben erhalten.");
            listing.GapLine();

            listing.CheckboxLabeled("Battered-Balken über Pawns anzeigen", ref Settings.showBatteredBar);
            listing.CheckboxLabeled(
                "Debug-Kampflogging",
                ref Settings.debugCombatLogging,
                "Schreibt die Armor-Integrity-Berechnung jeder verarbeiteten Rüstungsschicht ins RimWorld-Log.");
            listing.GapLine();

            if (listing.ButtonText("Auf Standardwerte zurücksetzen"))
                Settings.ResetToDefaults();

        }

        private static void DrawSoundVolume(Listing_Standard listing, string label, ref float value)
        {
            value = ArmorSoundMath.NormalizeUserVolume(value);
            listing.Label(label + ": " + (value * 100f).ToString("0") + "%");
            value = Mathf.Round(listing.Slider(value, 0f, 1f) * 100f) / 100f;
        }

        private static void DrawBuildingSettings(Listing_Standard listing)
        {
            listing.CheckboxLabeled("Gebäudeschutz aktivieren", ref Settings.buildingProtectionEnabled);
            if (BuildingProtectionUtility.ConflictingModActive)
                listing.Label("Walls Are Solid ist aktiv. Der Armor-Integrity-Gebäudeschutz bleibt deshalb unwirksam.");
            listing.Label("0% = unveränderter Schaden; 100% = kein direkter Trefferschaden. Die Reduktion wirkt zusätzlich zu bestehenden Multiplikatoren.");
            listing.GapLine();

            listing.Label("Andere Gebäude");
            DrawReduction(listing, "Scharfer Nahkampf", ref Settings.buildingSharpReduction);
            DrawReduction(listing, "Stumpfer Schaden", ref Settings.buildingBluntReduction);
            DrawReduction(listing, "Fernkampf", ref Settings.buildingRangedReduction);
            DrawReduction(listing, "Explosionen", ref Settings.buildingExplosionReduction);

            listing.GapLine();
            listing.Label("Massive Wände und natürliche Felsen");
            DrawReduction(listing, "Scharfer Nahkampf", ref Settings.wallSharpReduction);
            DrawReduction(listing, "Stumpfer Schaden", ref Settings.wallBluntReduction);
            DrawReduction(listing, "Fernkampf", ref Settings.wallRangedReduction);
            DrawReduction(listing, "Explosionen", ref Settings.wallExplosionReduction);

            listing.GapLine();
            listing.CheckboxLabeled("Natürliche Felsen immun gegen Fernangriffe", ref Settings.naturalRockRangedImmune,
                "Gilt auch für Erzadern. Explosions- und Bergbauschaden werden durch diese Option nicht verhindert.");
            listing.CheckboxLabeled("Geschütze, Insektennester und Mechcluster ausnehmen", ref Settings.excludeSpecialBuildings);
            listing.Label("Regler und Optionen wirken nur bei aktiviertem Gebäudeschutz. Bergbau und nicht klassifizierte Spezialschäden bleiben unverändert.");
            listing.Gap();
            if (listing.ButtonText("Gebäudeschutz auf Standardwerte zurücksetzen"))
                Settings.ResetBuildingProtection();
        }

        private static void DrawReduction(Listing_Standard listing, string label, ref float value)
        {
            listing.Label(label + ": " + (value * 100f).ToString("0") + "% weniger Schaden");
            value = listing.Slider(value, 0f, 1f);
        }
    }
}
