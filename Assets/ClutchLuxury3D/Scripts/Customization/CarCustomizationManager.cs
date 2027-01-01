using UnityEngine;
using ClutchLuxury3D.Physics;

namespace ClutchLuxury3D.Customization
{
    /// <summary>
    /// Applies Dual-Layer PBR Clear-Coat shader parameters, pneumatic stance,
    /// underglow neon, window tint, spoiler, turbo ECU stage, and Iranian plates.
    /// </summary>
    public class CarCustomizationManager : MonoBehaviour
    {
        [Header("Material & Component Bindings")]
        [SerializeField] private Renderer[] bodyPaintRenderers;
        [SerializeField] private Renderer[] windowGlassRenderers;
        [SerializeField] private GameObject spoilerObject;
        [SerializeField] private Light underglowLight;
        [SerializeField] private PneumaticSuspensionController pneumaticController;
        [SerializeField] private ClutchCarController carController;
        [SerializeField] private IranianLicensePlateGenerator plateGenerator;

        public TuningProfile CurrentProfile { get; private set; } = new TuningProfile();

        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int MetallicProp = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessProp = Shader.PropertyToID("_Smoothness");
        private static readonly int ClearCoatProp = Shader.PropertyToID("_ClearCoatStrength");
        private static readonly int ChameleonProp = Shader.PropertyToID("_ChameleonStrength");

        public void SelectVehicleById(string carId)
        {
            CurrentProfile.carId = carId;
            ApplyFullProfile(CurrentProfile);
        }

        public void ApplyFullProfile(TuningProfile profile)
        {
            if (profile == null) return;
            CurrentProfile = profile;

            ApplyPaint(profile);
            ApplyWindowTint(profile.windowTint);

            if (spoilerObject != null) spoilerObject.SetActive(profile.spoilerEnabled);

            if (underglowLight != null)
            {
                underglowLight.enabled = profile.underglowEnabled;
                if (ColorUtility.TryParseHtmlString(profile.underglowColorHex, out Color neon))
                    underglowLight.color = neon;
            }

            if (pneumaticController != null)
            {
                pneumaticController.frontTargetDistance = profile.frontHeight;
                pneumaticController.rearTargetDistance = profile.rearHeight;
                pneumaticController.camberAngleDeg = profile.camberDeg;
                pneumaticController.wheelOffsetMeters = profile.wheelOffset;
            }

            if (carController != null)
            {
                carController.ecuTurboMultiplier = 1f + profile.turboStage * 0.16f;
            }

            plateGenerator?.ApplyPlate(profile);
        }

        private void ApplyPaint(TuningProfile profile)
        {
            if (bodyPaintRenderers == null) return;
            ColorUtility.TryParseHtmlString(profile.bodyColorHex, out Color col);

            float metallic = 0.7f;
            float smoothness = profile.clearcoatSmoothness;
            float clearcoat = 1.0f;
            float chameleon = 0f;

            switch (profile.paintFinish)
            {
                case PaintFinishType.Gloss: metallic = 0.2f; smoothness = 0.92f; clearcoat = 1.0f; break;
                case PaintFinishType.Metallic: metallic = 0.75f; smoothness = 0.88f; clearcoat = 1.0f; break;
                case PaintFinishType.Pearlescent: metallic = 0.55f; smoothness = 0.94f; clearcoat = 1.0f; chameleon = 0.35f; break;
                case PaintFinishType.Satin: metallic = 0.55f; smoothness = 0.55f; clearcoat = 0.3f; break;
                case PaintFinishType.Matte: metallic = 0.1f; smoothness = 0.2f; clearcoat = 0.0f; break;
                case PaintFinishType.Chrome: metallic = 1.0f; smoothness = 0.98f; clearcoat = 1.0f; break;
                case PaintFinishType.Chameleon: metallic = 0.85f; smoothness = 0.95f; clearcoat = 1.0f; chameleon = 1.0f; break;
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in bodyPaintRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorProp, col);
                mpb.SetFloat(MetallicProp, metallic);
                mpb.SetFloat(SmoothnessProp, smoothness);
                mpb.SetFloat(ClearCoatProp, clearcoat);
                mpb.SetFloat(ChameleonProp, chameleon);
                r.SetPropertyBlock(mpb);
            }
        }

        private void ApplyWindowTint(float tint01)
        {
            if (windowGlassRenderers == null) return;
            Color glassColor = new Color(0.03f, 0.05f, 0.08f, Mathf.Lerp(0.25f, 0.96f, tint01));
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in windowGlassRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorProp, glassColor);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
