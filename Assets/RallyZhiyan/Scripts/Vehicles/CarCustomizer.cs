using UnityEngine;
using RallyZhiyan.Core;

namespace RallyZhiyan.Vehicles
{
    public enum SideDecalType
    {
        None = -1,
        OffRoad4x4Mountain = 0,
        SamuraiSkullSwords = 1,
        GoldenWingedLionKing = 2,
        HeartbeatRally = 3
    }

    public class CarCustomizer : MonoBehaviour
    {
        [Header("Customizable Car Parts")]
        public Renderer bodyRenderer;
        public Renderer[] rimRenderers;
        public GameObject sportSpoilerObject;
        public Light underglowNeonLight;
        public Renderer leftDecalQuad;
        public Renderer rightDecalQuad;

        public static readonly Color[] PaintPalette = new Color[]
        {
            new Color(0.36f, 0.045f, 0.085f), // Dark Burgundy
            new Color(0.94f, 0.34f, 0.03f),   // Metallic Orange
            new Color(0.07f, 0.14f, 0.32f),   // Midnight Navy
            new Color(0.94f, 0.95f, 0.97f)    // Pearl White
        };

        public static readonly string[] DecalNames = new string[]
        {
            "Off Road 4x4 Mountain (15M T)",
            "Samurai Skull & Swords (15M T)",
            "Golden Crowned Winged Lion 'KING' (15M T)",
            "Heartbeat Line 'RALLY' (15M T)"
        };

        public void SetPaintColor(int paletteIndex)
        {
            if (bodyRenderer == null) return;
            Color col = PaintPalette[Mathf.Clamp(paletteIndex, 0, PaintPalette.Length - 1)];
            bodyRenderer.material.SetColor("_BaseColor", col);
            bodyRenderer.material.SetFloat("_Smoothness", 0.92f); // Clear Coat gloss
        }

        public void SetSpoilerActive(bool active)
        {
            if (sportSpoilerObject != null) sportSpoilerObject.SetActive(active);
        }

        public void SetUnderglowNeon(bool active, Color neonColor)
        {
            if (underglowNeonLight == null) return;
            underglowNeonLight.enabled = active;
            underglowNeonLight.color = neonColor;
            underglowNeonLight.intensity = 4.5f;
        }

        public void SetGoldRims(bool gold)
        {
            if (rimRenderers == null) return;
            Color c = gold ? new Color(0.88f, 0.70f, 0.22f) : new Color(0.76f, 0.78f, 0.82f);
            foreach (var r in rimRenderers)
            {
                if (r != null)
                {
                    r.material.SetColor("_BaseColor", c);
                    r.material.SetFloat("_Metallic", 0.88f);
                }
            }
        }

        public bool TryBuyAndApplyDecal(SideDecalType decal)
        {
            int idx = (int)decal;
            if (idx < 0) return false;
            var gm = GameManager.Instance;
            if (gm != null && !gm.SaveData.ownedDecalIndices.Contains(idx))
            {
                if (!gm.TrySpendTomans(GameManager.DECAL_PRICE_TOMANS)) return false;
                gm.SaveData.ownedDecalIndices.Add(idx);
                gm.SaveProgress();
            }
            ApplyDecalVisual(decal);
            return true;
        }

        public void ApplyDecalVisual(SideDecalType decal)
        {
            bool show = decal != SideDecalType.None;
            if (leftDecalQuad) leftDecalQuad.gameObject.SetActive(show);
            if (rightDecalQuad) rightDecalQuad.gameObject.SetActive(show);
            if (!show) return;

            Color accent = decal switch
            {
                SideDecalType.OffRoad4x4Mountain => new Color(0.18f, 0.75f, 0.42f),
                SideDecalType.SamuraiSkullSwords => new Color(0.88f, 0.14f, 0.18f),
                SideDecalType.GoldenWingedLionKing => new Color(0.95f, 0.76f, 0.16f),
                SideDecalType.HeartbeatRally => new Color(0.98f, 0.35f, 0.08f),
                _ => Color.white
            };
            if (leftDecalQuad) leftDecalQuad.material.SetColor("_BaseColor", accent);
            if (rightDecalQuad) rightDecalQuad.material.SetColor("_BaseColor", accent);
        }
    }
}
