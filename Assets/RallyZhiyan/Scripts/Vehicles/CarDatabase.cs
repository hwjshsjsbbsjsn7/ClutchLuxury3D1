using System;
using UnityEngine;

namespace RallyZhiyan.Vehicles
{
    public enum EngineSoundProfile
    {
        TwoCylinderPuttPutt,
        ClassicDeepRumble,
        HighRevInline4,
        HeavyPickupRumble,
        SmoothSedanInline4,
        V12SupercarRoar
    }

    [Serializable]
    public class CarSpec
    {
        public string id;
        public string displayNameEn;
        public string displayNameFa;
        public long priceTomans;
        public float topSpeedKmh;
        public float acceleration;
        public float handling;
        public Color defaultColor;
        public Color alternateColor;
        public Color bumperColor;
        public EngineSoundProfile engineProfile;
        public float wheelRadius = 0.28f;
        public bool hasRoofRackAndSuitcase;
        public bool hasPickupCanopy;
        public bool hasFullWidthTaillight;
        public string glbResourceName;
    }

    public static class CarDatabase
    {
        public static readonly CarSpec[] Cars = new CarSpec[]
        {
            new CarSpec {
                id = "zhiyan", displayNameEn = "Zhiyan Classic", displayNameFa = "ژیان کلاسیک",
                priceTomans = 20000000L, topSpeedKmh = 145f, acceleration = 11f, handling = 1.15f,
                defaultColor = new Color(0.85f, 0.72f, 0.18f), alternateColor = new Color(0.18f, 0.55f, 0.75f),
                bumperColor = new Color(0.75f, 0.75f, 0.77f), engineProfile = EngineSoundProfile.TwoCylinderPuttPutt,
                wheelRadius = 0.26f, hasRoofRackAndSuitcase = true
            },
            new CarSpec {
                id = "paykan", displayNameEn = "Paykan Classic", displayNameFa = "پیکان کلاسیک",
                priceTomans = 30000000L, topSpeedKmh = 165f, acceleration = 13f, handling = 1.05f,
                defaultColor = new Color(0.95f, 0.95f, 0.93f), alternateColor = new Color(0.78f, 0.14f, 0.16f),
                bumperColor = new Color(0.86f, 0.88f, 0.90f), engineProfile = EngineSoundProfile.ClassicDeepRumble,
                wheelRadius = 0.27f
            },
            new CarSpec {
                id = "pride131", displayNameEn = "Pride 131", displayNameFa = "پراید ۱۳۱",
                priceTomans = 42000000L, topSpeedKmh = 185f, acceleration = 15.5f, handling = 1.25f,
                defaultColor = new Color(0.36f, 0.045f, 0.085f), alternateColor = new Color(0.92f, 0.92f, 0.94f),
                bumperColor = new Color(0.28f, 0.29f, 0.31f), engineProfile = EngineSoundProfile.HighRevInline4,
                wheelRadius = 0.275f, glbResourceName = "Pride131_MidPoly"
            },
            new CarSpec {
                id = "zamyad", displayNameEn = "Zamyad Blue Pickup", displayNameFa = "نیسان زامیاد آبی",
                priceTomans = 55000000L, topSpeedKmh = 175f, acceleration = 16f, handling = 0.95f,
                defaultColor = new Color(0.08f, 0.28f, 0.68f), alternateColor = new Color(0.12f, 0.36f, 0.78f),
                bumperColor = new Color(0.20f, 0.22f, 0.25f), engineProfile = EngineSoundProfile.HeavyPickupRumble,
                wheelRadius = 0.32f, hasPickupCanopy = true
            },
            new CarSpec {
                id = "samand", displayNameEn = "Samand", displayNameFa = "سمند",
                priceTomans = 70000000L, topSpeedKmh = 205f, acceleration = 17.5f, handling = 1.20f,
                defaultColor = new Color(0.07f, 0.12f, 0.26f), alternateColor = new Color(0.76f, 0.69f, 0.56f),
                bumperColor = new Color(0.07f, 0.12f, 0.26f), engineProfile = EngineSoundProfile.SmoothSedanInline4,
                wheelRadius = 0.29f
            },
            new CarSpec {
                id = "pars", displayNameEn = "Persia / Pars", displayNameFa = "پژو پارس (پرشیا)",
                priceTomans = 88000000L, topSpeedKmh = 225f, acceleration = 19.5f, handling = 1.30f,
                defaultColor = new Color(0.95f, 0.96f, 0.97f), alternateColor = new Color(0.74f, 0.08f, 0.10f),
                bumperColor = new Color(0.95f, 0.96f, 0.97f), engineProfile = EngineSoundProfile.HighRevInline4,
                wheelRadius = 0.29f, hasFullWidthTaillight = true
            },
            new CarSpec {
                id = "soren", displayNameEn = "Samand Soren", displayNameFa = "سمند سورن",
                priceTomans = 102000000L, topSpeedKmh = 235f, acceleration = 20.5f, handling = 1.32f,
                defaultColor = new Color(0.96f, 0.96f, 0.98f), alternateColor = new Color(0.12f, 0.13f, 0.16f),
                bumperColor = new Color(0.96f, 0.96f, 0.98f), engineProfile = EngineSoundProfile.SmoothSedanInline4,
                wheelRadius = 0.295f
            },
            new CarSpec {
                id = "peugeot405", displayNameEn = "405 Silver", displayNameFa = "پژو ۴۰۵ نقره‌ای",
                priceTomans = 115000000L, topSpeedKmh = 240f, acceleration = 21f, handling = 1.35f,
                defaultColor = new Color(0.75f, 0.77f, 0.80f), alternateColor = new Color(0.45f, 0.48f, 0.52f),
                bumperColor = new Color(0.08f, 0.14f, 0.28f), engineProfile = EngineSoundProfile.HighRevInline4,
                wheelRadius = 0.285f
            },
            new CarSpec {
                id = "supercar_v12", displayNameEn = "V12 Orange Supercar", displayNameFa = "سوپرکار V12 نارنجی",
                priceTomans = 150000000L, topSpeedKmh = 350f, acceleration = 32f, handling = 1.55f,
                defaultColor = new Color(0.94f, 0.34f, 0.03f), alternateColor = new Color(0.95f, 0.75f, 0.05f),
                bumperColor = new Color(0.06f, 0.06f, 0.07f), engineProfile = EngineSoundProfile.V12SupercarRoar,
                wheelRadius = 0.34f, glbResourceName = "SupercarV12_MidPoly"
            }
        };
    }
}
