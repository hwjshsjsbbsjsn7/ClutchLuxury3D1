using UnityEngine;

namespace RallyZhiyan.Vehicles
{
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralEngineAudio : MonoBehaviour
    {
        private EngineSoundProfile _profile = EngineSoundProfile.HighRevInline4;
        private float _rpmNorm = 0.1f;
        private bool _nitroActive = false;
        private double _phase;
        private double _sampleRate = 44100.0;
        private System.Random _rng = new System.Random(131);

        private void Awake()
        {
            _sampleRate = AudioSettings.outputSampleRate;
            var src = GetComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 0f;
            src.volume = 0.35f;
        }

        public void SetProfile(EngineSoundProfile profile) => _profile = profile;

        public void UpdateEngine(float rpmNormalized, bool nitro)
        {
            _rpmNorm = Mathf.Clamp01(rpmNormalized);
            _nitroActive = nitro;
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            double baseFreq = 55.0;
            float grit = 0.3f;
            switch (_profile)
            {
                case EngineSoundProfile.TwoCylinderPuttPutt: baseFreq = 26.0 + _rpmNorm * 65.0; grit = 0.65f; break;
                case EngineSoundProfile.ClassicDeepRumble:   baseFreq = 42.0 + _rpmNorm * 110.0; grit = 0.45f; break;
                case EngineSoundProfile.HighRevInline4:      baseFreq = 62.0 + _rpmNorm * 220.0; grit = 0.35f; break;
                case EngineSoundProfile.HeavyPickupRumble:   baseFreq = 36.0 + _rpmNorm * 95.0; grit = 0.55f; break;
                case EngineSoundProfile.SmoothSedanInline4:  baseFreq = 56.0 + _rpmNorm * 185.0; grit = 0.22f; break;
                case EngineSoundProfile.V12SupercarRoar:     baseFreq = 95.0 + _rpmNorm * 380.0; grit = 0.50f; break;
            }

            double phaseInc = (2.0 * System.Math.PI * baseFreq) / _sampleRate;
            for (int i = 0; i < data.Length; i += channels)
            {
                _phase += phaseInc;
                if (_phase > 2.0 * System.Math.PI) _phase -= 2.0 * System.Math.PI;

                float fundamental = (float)System.Math.Sin(_phase);
                float h2 = (float)System.Math.Sin(_phase * 2.0) * 0.45f;
                float h3 = (float)System.Math.Sin(_phase * 3.0) * grit;
                float sample = (fundamental + h2 + h3) * 0.28f;

                if (_nitroActive)
                {
                    // High-pressure nitro hiss noise
                    float hiss = (float)(_rng.NextDouble() * 2.0 - 1.0) * 0.18f;
                    sample += hiss;
                }

                for (int c = 0; c < channels; c++)
                    data[i + c] = Mathf.Clamp(sample, -0.9f, 0.9f);
            }
        }
    }
}
