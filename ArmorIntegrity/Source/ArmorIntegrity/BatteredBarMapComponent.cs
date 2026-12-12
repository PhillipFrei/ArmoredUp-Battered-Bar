using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ArmorIntegrity
{
    public sealed class BatteredBarMapComponent : MapComponent
    {
        private const float BarWidthCells = 1.10f;
        private const float MinBarWidth = 34f;
        private const float MaxBarWidth = 64f;
        private const float MinBarHeight = 3f;
        private const float MaxBarHeight = 5.5f;
        private const float MinVerticalOffset = 28f;
        private const float MaxVerticalOffset = 46f;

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
            Vector3 drawPos = pawn.DrawPos;
            Vector2 uiPos = drawPos.MapToUIPosition();

            // Measure one real map cell in current screen pixels. This follows the
            // actual camera projection, including non-vanilla zoom levels such as
            // Camera+, instead of relying on fixed zoom enum values.
            Vector2 oneCellRight = (drawPos + new Vector3(1f, 0f, 0f)).MapToUIPosition();
            float pixelsPerCell = Mathf.Abs(oneCellRight.x - uiPos.x);
            if (pixelsPerCell < 1f || float.IsNaN(pixelsPerCell) || float.IsInfinity(pixelsPerCell))
                pixelsPerCell = 36f / BarWidthCells;

            float barWidth = Mathf.Clamp(pixelsPerCell * BarWidthCells, MinBarWidth, MaxBarWidth);
            float barHeight = Mathf.Clamp(pixelsPerCell * 0.10f, MinBarHeight, MaxBarHeight);
            float verticalOffset = Mathf.Clamp(pixelsPerCell * 0.72f, MinVerticalOffset, MaxVerticalOffset);

            Rect barRect = new Rect(
                uiPos.x - barWidth * 0.5f,
                uiPos.y - verticalOffset,
                barWidth,
                barHeight);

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
