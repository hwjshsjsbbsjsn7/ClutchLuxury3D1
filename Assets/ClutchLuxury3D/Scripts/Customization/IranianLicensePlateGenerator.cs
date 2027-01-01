using UnityEngine;

namespace ClutchLuxury3D.Customization
{
    /// <summary>
    /// Generates crisp runtime Iranian National, Arvand, Kish, and Temporary license plate
    /// colors and applies them to front/rear plate renderers (pair with TextMeshPro for Persian glyphs).
    /// </summary>
    public class IranianLicensePlateGenerator : MonoBehaviour
    {
        [SerializeField] private Renderer frontPlateRenderer;
        [SerializeField] private Renderer rearPlateRenderer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public void ApplyPlate(TuningProfile profile)
        {
            if (profile == null) return;

            Texture2D tex = BuildPlateBackgroundTexture(profile.plateType);
            ApplyToRenderer(frontPlateRenderer, tex);
            ApplyToRenderer(rearPlateRenderer, tex);
        }

        private Texture2D BuildPlateBackgroundTexture(PlateRegionType type)
        {
            const int w = 512;
            const int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color bg = type == PlateRegionType.ArvandFreeZone ? new Color(0.99f, 0.98f, 0.91f) : Color.white;
            Color strip = type switch
            {
                PlateRegionType.ArvandFreeZone => new Color(0.02f, 0.47f, 0.34f),
                PlateRegionType.KishFreeZone => new Color(0.01f, 0.41f, 0.63f),
                PlateRegionType.TemporaryPass => new Color(0.73f, 0.11f, 0.11f),
                _ => new Color(0.11f, 0.31f, 0.85f)
            };

            Color border = new Color(0.06f, 0.09f, 0.16f);
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isBorder = x < 5 || x >= w - 5 || y < 5 || y >= h - 5;
                    bool isDivider = x >= 402 && x <= 406;
                    bool isStrip = x >= 5 && x < 62;

                    pixels[y * w + x] = (isBorder || isDivider) ? border : (isStrip ? strip : bg);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static void ApplyToRenderer(Renderer rend, Texture2D tex)
        {
            if (rend == null) return;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(mpb);
            mpb.SetTexture("_BaseMap", tex);
            mpb.SetColor(BaseColorId, Color.white);
            rend.SetPropertyBlock(mpb);
        }
    }
}
