using System;
using System.IO;
using UnityEngine;

namespace ClutchLuxury3D.Customization
{
    public enum PaintFinishType { Gloss, Metallic, Pearlescent, Satin, Matte, Chrome, Chameleon }
    public enum PlateRegionType { NationalIran, ArvandFreeZone, KishFreeZone, TemporaryPass }

    [Serializable]
    public class TuningProfile
    {
        public string carId = "hypercar_v12";
        public string bodyColorHex = "#0E2D6E";
        public PaintFinishType paintFinish = PaintFinishType.Metallic;
        [Range(0f, 1f)] public float clearcoatSmoothness = 0.94f;
        [Range(0f, 1f)] public float windowTint = 0.65f;

        // Pneumatic & Stance
        public float frontHeight = 0.16f;
        public float rearHeight = 0.16f;
        public float camberDeg = 3f;
        public float wheelOffset = 0.02f;

        // Rims & Body Kit
        public int rimModelIndex = 0;
        public float rimScale = 1.0f;
        public string rimColorHex = "#CFD8E3";
        public string caliperColorHex = "#EF4444";
        public int bodyKitIndex = 0;
        public bool spoilerEnabled = true;

        // Lights & Underglow
        public string headlightColorHex = "#E0F2FE";
        public bool underglowEnabled = true;
        public string underglowColorHex = "#38BDF8";

        // Iranian License Plate
        public PlateRegionType plateType = PlateRegionType.NationalIran;
        public string platePart1 = "64";
        public string plateLetter = "ب";
        public string platePart2 = "824";
        public string plateCityCode = "97";

        // Engine & Audio
        public int turboStage = 2; // 0..3
        public bool backfireEnabled = true;
        public int hornPresetIndex = 1; // 0=Benz, 1=10-11, 2=Air
    }

    public static class TuningPersistenceJSON
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "clutch_luxury_tuning.json");

        public static void SaveActiveProfile(TuningProfile profile)
        {
            if (profile == null) return;
            try
            {
                string json = JsonUtility.ToJson(profile, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuningPersistenceJSON] Failed to save profile: {ex.Message}");
            }
        }

        public static TuningProfile LoadActiveProfile()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    TuningProfile loaded = JsonUtility.FromJson<TuningProfile>(json);
                    if (loaded != null) return loaded;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuningPersistenceJSON] Failed to load profile: {ex.Message}");
            }
            return new TuningProfile();
        }
    }
}
