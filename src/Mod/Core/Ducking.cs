using System;
using UnityEngine;
using UnityEngine.Audio;

namespace HKAccess
{
    /// <summary>
    /// Macht nur das Spiel leiser, solange der Mod spricht: über den Regler "MasterVolume" im Audio-Mixer des Spiels.
    /// Die Töne des Mods laufen am Mixer vorbei und bleiben laut.
    /// </summary>
    public static class Ducking
    {
        const string Param = "MasterVolume";
        static AudioMixer mixer;
        static float baseDb;
        static float gain = 1f;
        static bool ducked;
        static float toneUntil;
        static float nextSearch;

        public static void PulseFromTone(float ms)
        {
            toneUntil = Math.Max(toneUntil, Time.realtimeSinceStartup + ms / 1000f + 0.1f);
        }

        static void FindMixer()
        {
            mixer = null;
            try
            {
                AudioMixer[] all = Resources.FindObjectsOfTypeAll<AudioMixer>();
                foreach (AudioMixer m in all)
                {
                    float v;
                    if (m != null && m.GetFloat(Param, out v))
                    {
                        mixer = m;
                        Log.Info("Ducking: Mixer '" + m.name + "' mit " + Param + " = " + v + " dB gefunden.");
                        break;
                    }
                }
                if (mixer == null) Log.V("Ducking: kein Mixer mit " + Param + " gefunden (" + all.Length + " Mixer).");
            }
            catch (Exception e) { Log.Err("Ducking: " + e.Message); }
        }

        public static void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (mixer == null)
            {
                if (now < nextSearch) return;
                nextSearch = now + 5f;
                FindMixer();
                if (mixer == null) return;
            }
            bool want = (Settings.On(Settings.DuckSpeech) && Speech.IsSpeaking) || (Settings.On(Settings.DuckTones) && now < toneUntil);
            float target = want ? Mathf.Clamp01(Settings.DuckLevel.Value / 100f) : 1f;
            try
            {
                if (!ducked)
                {
                    if (target >= 0.999f) return;
                    float cur;
                    if (!mixer.GetFloat(Param, out cur)) { mixer = null; return; }
                    baseDb = cur;
                    ducked = true;
                    gain = 1f;
                }
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                // schnell leiser (0,1 s), sanft lauter (0,5 s)
                if (gain > target) gain = Mathf.Max(target, gain - dt / 0.1f);
                else gain = Mathf.Min(target, gain + dt / 0.5f);
                if (gain >= 0.999f && target >= 0.999f)
                {
                    mixer.SetFloat(Param, baseDb);
                    ducked = false;
                    return;
                }
                mixer.SetFloat(Param, Mathf.Max(-80f, baseDb + 20f * Mathf.Log10(Mathf.Max(gain, 0.0001f))));
            }
            catch (Exception e)
            {
                Log.Err("Ducking: " + e.Message);
                mixer = null;
                ducked = false;
            }
        }

        /// <summary>Beim Beenden oder Szenenwechsel Lautstärke sicher zurückstellen.</summary>
        public static void Reset()
        {
            try { if (ducked && mixer != null) mixer.SetFloat(Param, baseDb); } catch { }
            ducked = false;
            gain = 1f;
        }

        public static void Forget()
        {
            Reset();
            mixer = null;
            nextSearch = 0;
        }
    }
}
