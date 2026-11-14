using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ArmorIntegrity
{
    public sealed class BatteredBarMapComponent : MapComponent
    {
        private const float BarWidth = 36f;
        private const float BarHeight = 4f;
        private const float VerticalOffset = 31f;

        public BatteredBarMapComponent(Map map) : base(map)
        {
        }

        public override void MapComponentOnGUI()
        {
            if (ArmorIntegrityMod.Settings == null || !ArmorIntegrityMod.Settings.showBatteredBar)
                return;
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;
            if (Find.CurrentMap != map || map == null || map.mapPawns == null)
                return;

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            if (pawns == null || pawns.Count == 0)
                return;

            CellRect viewRect = Find.CameraDriver.CurrentViewRect.ExpandedBy(2);

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || pawn.Dead || !pawn.Spawned || !viewRect.Contains(pawn.Position))
                    continue;
                if (pawn.Position.Fogged(map))
                    continue;

                float battered;
                if (!ArmorIntegrityUtility.TryGetDisplayedBatteredSeverity(pawn, out battered))
                    continue;

                DrawBar(pawn, battered);
            }
        }

        private static void DrawBar(Pawn pawn, float battered)
        {
            float remaining = Mathf.Clamp01(1f - battered);
            Vector2 uiPos = pawn.DrawPos.MapToUIPosition();
            Rect barRect = new Rect(
                uiPos.x - BarWidth * 0.5f,
                uiPos.y - VerticalOffset,
                BarWidth,
                BarHeight);

            Rect fillRect = barRect;
            fillRect.x += 0.75f;
            fillRect.y += 0.75f;
            fillRect.height = Mathf.Max(1f, fillRect.height - 1.5f);
            fillRect.width = Mathf.Max(0f, (barRect.width - 1.5f) * remaining);

            Color oldColor = GUI.color;

            // Intentionally understated: the bar should read as part of RimWorld's
            // world UI instead of a bright HUD element.
            GUI.color = new Color(0f, 0f, 0f, 0.34f);
            GUI.DrawTexture(barRect, BaseContent.WhiteTex);

            GUI.color = EffectColor(remaining);
            if (fillRect.width > 0.5f)
                GUI.DrawTexture(fillRect, BaseContent.WhiteTex);

            GUI.color = oldColor;
        }

        private static Color EffectColor(float remaining)
        {
            if (remaining >= 0.70f)
                return new Color(0.38f, 0.68f, 0.42f, 0.62f);
            if (remaining >= 0.40f)
                return new Color(0.78f, 0.61f, 0.26f, 0.62f);
            return new Color(0.76f, 0.30f, 0.26f, 0.62f);
        }
    }
}
