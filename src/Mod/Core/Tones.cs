using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    public enum Wave { Sine, Triangle, Square, Noise }

    /// <summary>
    /// Ton-Mixer im Spiel: mischt beliebig viele kurze Töne in OnAudioFilterRead.
    /// Wellenformen Sinus, Dreieck, Rechteck, Rauschen; gleitende Tonhöhe und Verzögerung für Zweiklänge.
    /// Läuft an der Lautstärke-Regelung des Spiels vorbei, darum stört das Ducking die Töne nicht.
    /// </summary>
    public class ToneMixer : MonoBehaviour
    {
        class Tone
        {
            public double F0, F1, Phase;
            public int Delay, Len, Pos;
            public float L, R, Vol;
            public Wave W;
        }

        static readonly List<Tone> pending = new List<Tone>();
        static readonly object lk = new object();
        static int sampleRate = 48000;
        static volatile int activeCount;
        readonly List<Tone> active = new List<Tone>();
        readonly System.Random rng = new System.Random(1234);
        public static ToneMixer Instance;
        AudioSource src;

        public static bool Busy { get { return activeCount > 0; } }

        public static void Create(GameObject host)
        {
            sampleRate = AudioSettings.outputSampleRate;
            if (sampleRate <= 0) sampleRate = 48000;
            AudioSource s = host.AddComponent<AudioSource>();
            s.clip = AudioClip.Create("HKAccessSilence", sampleRate, 2, sampleRate, false);
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 1f;
            s.priority = 0;
            s.ignoreListenerPause = true;
            s.bypassEffects = true;
            s.bypassListenerEffects = true;
            s.bypassReverbZones = true;
            Instance = host.AddComponent<ToneMixer>();
            Instance.src = s;
            s.Play();
            Log.Info("Ton-Mixer bereit, " + sampleRate + " Hz");
        }

        void Update()
        {
            // Falls das Spiel Audio neu startet oder die Quelle stoppt
            if (src != null && !src.isPlaying) src.Play();
        }

        /// <summary>
        /// Ton abspielen. pan -1 links bis 1 rechts, vol 0..1 (vor Gesamtlautstärke), f1 = Endfrequenz (0 = gleich), delayMs = Verzögerung.
        /// </summary>
        public static void Play(float f0, float durMs, float pan, float vol, Wave w, float f1, float delayMs)
        {
            if (Instance == null) return;
            float master = Settings.ToneVolume.Value / 100f;
            if (master <= 0f || vol <= 0f) return;
            Tone t = new Tone();
            t.F0 = f0;
            t.F1 = f1 > 0 ? f1 : f0;
            t.Len = Math.Max(1, (int)(durMs * sampleRate / 1000f));
            t.Delay = Math.Max(0, (int)(delayMs * sampleRate / 1000f));
            pan = Mathf.Clamp(pan, -1f, 1f);
            // Balance statt gleichlauter Mitte: die abgewandte Seite wird deutlich leiser (Leitfaden: Seite muss klar hörbar sein)
            t.L = pan <= 0f ? 1f : 1f - pan;
            t.R = pan >= 0f ? 1f : 1f + pan;
            t.Vol = vol * master * (w == Wave.Square ? 0.45f : (w == Wave.Noise ? 0.6f : 1f));
            t.W = w;
            lock (lk) pending.Add(t);
            if (Settings.On(Settings.DuckTones)) Ducking.PulseFromTone(durMs + delayMs);
        }

        public static void Play(float f, float durMs, float pan, float vol, Wave w)
        {
            Play(f, durMs, pan, vol, w, 0f, 0f);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            lock (lk)
            {
                if (pending.Count > 0) { active.AddRange(pending); pending.Clear(); }
            }
            if (active.Count == 0) { activeCount = 0; return; }
            int frames = data.Length / channels;
            int sr = sampleRate;
            int attack = sr / 250;   // 4 ms
            int release = sr / 100;  // 10 ms
            for (int ti = active.Count - 1; ti >= 0; ti--)
            {
                Tone t = active[ti];
                for (int i = 0; i < frames; i++)
                {
                    if (t.Delay > 0) { t.Delay--; continue; }
                    if (t.Pos >= t.Len) break;
                    double frac = (double)t.Pos / t.Len;
                    double f = t.F0 + (t.F1 - t.F0) * frac;
                    t.Phase += f / sr;
                    if (t.Phase >= 1.0) t.Phase -= Math.Floor(t.Phase);
                    double v;
                    switch (t.W)
                    {
                        case Wave.Triangle: v = 4.0 * Math.Abs(t.Phase - 0.5) - 1.0; break;
                        case Wave.Square: v = t.Phase < 0.5 ? 1.0 : -1.0; break;
                        case Wave.Noise: v = rng.NextDouble() * 2.0 - 1.0; break;
                        default: v = Math.Sin(t.Phase * 2.0 * Math.PI); break;
                    }
                    float env = 1f;
                    if (t.Pos < attack) env = (float)t.Pos / attack;
                    int left = t.Len - t.Pos;
                    if (left < release) env = Math.Min(env, (float)left / release);
                    float s = (float)v * env * t.Vol * 0.5f;
                    int o = i * channels;
                    if (channels >= 2)
                    {
                        data[o] += s * t.L;
                        data[o + 1] += s * t.R;
                    }
                    else data[o] += s;
                    t.Pos++;
                }
                if (t.Pos >= t.Len) active.RemoveAt(ti);
            }
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i];
                if (x > 1f) data[i] = 1f; else if (x < -1f) data[i] = -1f;
            }
            activeCount = active.Count;
        }
    }

    /// <summary>Alle Töne des Mods mit fester Bedeutung (siehe HKAccess_README.txt).</summary>
    public static class Sfx
    {
        /// <summary>Lautstärke der Tongruppe (0 bis 2).</summary>
        static float Lv(Entry e) { return e != null ? e.Value / 100f : 1f; }

        public static void WallStop(float pan) { ToneMixer.Play(90, 220, pan, 0.9f * Lv(Settings.VolObstacles), Wave.Noise); }
        public static void EdgeClick(float pan) { ToneMixer.Play(1600, 18, pan, 0.5f * Lv(Settings.VolObstacles), Wave.Sine); }
        public static void WallCling(float pan) { ToneMixer.Play(2200, 15, pan, 0.6f * Lv(Settings.VolObstacles), Wave.Sine); }
        public static void Fall() { ToneMixer.Play(700, 450, 0, 0.5f * Lv(Settings.VolObstacles), Wave.Sine, 300, 0); }
        public static void ArrivedTop() { ToneMixer.Play(523, 220, 0, 0.6f * Lv(Settings.VolObstacles), Wave.Sine, 1046, 0); }
        public static void TargetReached() { ToneMixer.Play(392, 300, 0, 0.6f * Lv(Settings.VolBeacon), Wave.Sine, 784, 0); }
        public static void Danger(float pan) { ToneMixer.Play(1400, 70, pan, 0.7f * Lv(Settings.VolDanger), Wave.Square); ToneMixer.Play(1400, 70, pan, 0.7f * Lv(Settings.VolDanger), Wave.Square, 0, 120); }
        public static void Abyss(float pan) { ToneMixer.Play(300, 400, pan, 0.8f * Lv(Settings.VolDanger), Wave.Triangle, 150, 0); }
        public static void Damage() { ToneMixer.Play(180, 260, 0, 0.9f * Lv(Settings.VolStatus), Wave.Square, 120, 0); }
        public static void Heal() { ToneMixer.Play(500, 250, 0, 0.6f * Lv(Settings.VolStatus), Wave.Sine, 900, 0); }
        public static void CriticalPulse() { ToneMixer.Play(110, 180, 0, 0.8f * Lv(Settings.VolStatus), Wave.Sine); }
        public static void EnemyDefeated(float pan) { ToneMixer.Play(784, 110, pan, 0.6f * Lv(Settings.VolAlarm), Wave.Sine); ToneMixer.Play(392, 160, pan, 0.6f * Lv(Settings.VolAlarm), Wave.Sine, 0, 120); }
        public static void Success() { ToneMixer.Play(523, 110, 0, 0.6f * Lv(Settings.VolStatus), Wave.Sine); ToneMixer.Play(784, 160, 0, 0.6f * Lv(Settings.VolStatus), Wave.Sine, 0, 120); }
        public static void SoulReady() { ToneMixer.Play(1046, 90, 0, 0.35f * Lv(Settings.VolStatus), Wave.Sine); ToneMixer.Play(1568, 120, 0, 0.3f * Lv(Settings.VolStatus), Wave.Sine, 0, 80); }
        /// <summary>Gegner-Alarm: zwei harte, schnelle Rechtecktöne von der Seite des Gegners.</summary>
        public static void EnemyAlarm(float pan) { ToneMixer.Play(950, 55, pan, 0.75f * Lv(Settings.VolAlarm), Wave.Square, 1250, 0); ToneMixer.Play(950, 55, pan, 0.75f * Lv(Settings.VolAlarm), Wave.Square, 1250, 90); }
        public static void TeleportPossible() { ToneMixer.Play(1200, 160, 0, 0.45f * Lv(Settings.VolBeacon), Wave.Sine, 2100, 0); ToneMixer.Play(1200, 160, 0, 0.45f * Lv(Settings.VolBeacon), Wave.Sine, 2100, 180); }
        public static void Teleported() { ToneMixer.Play(784, 300, 0, 0.6f * Lv(Settings.VolBeacon), Wave.Sine, 1568, 0); }
        /// <summary>Über dem Landepunkt: Richtung jetzt loslassen (hoher Doppelton).</summary>
        public static void LandNow() { ToneMixer.Play(1760, 60, 0, 0.7f * Lv(Settings.VolBeacon), Wave.Sine); ToneMixer.Play(2093, 80, 0, 0.7f * Lv(Settings.VolBeacon), Wave.Sine, 0, 80); }
        public static void MenuClick() { ToneMixer.Play(1000, 15, 0, 0.4f, Wave.Sine); }
        public static void Prompt(float pan) { ToneMixer.Play(660, 70, pan, 0.45f * Lv(Settings.VolStatus), Wave.Triangle); ToneMixer.Play(990, 90, pan, 0.45f * Lv(Settings.VolStatus), Wave.Triangle, 0, 80); }

        /// <summary>Gegner-Klopfen: weiches Tock um 240 Hz, gleitend nach unten.</summary>
        public static void Knock(float pan, float dy)
        {
            float f = dy > 1.5f ? 360f : (dy < -1.5f ? 160f : 240f);
            float vol = 0.7f * Settings.KnockVolume.Value / 100f;
            ToneMixer.Play(f, 60, pan, vol, Wave.Sine, f * 0.7f, 0);
        }

        /// <summary>Navigator-Peilton: 330 Hz, eine Oktave höher oder tiefer je nach Höhe.</summary>
        public static void Beacon(float pan, float dy, bool exit)
        {
            float f = dy > 2f ? 660f : (dy < -2f ? 165f : 330f);
            ToneMixer.Play(f, 90, pan, 0.55f * Lv(Settings.VolBeacon), exit ? Wave.Triangle : Wave.Sine);
        }

        public static void BeaconDelayed(float pan, float dy, bool exit, float delayMs)
        {
            float f = dy > 2f ? 660f : (dy < -2f ? 165f : 330f);
            ToneMixer.Play(f, 90, pan, 0.55f * Lv(Settings.VolBeacon), exit ? Wave.Triangle : Wave.Sine, 0, delayMs);
        }

        // ---------- Katalog: alle Töne an einer Stelle (Leitfaden "Samples"), für Tontest und Mod-Menü ----------

        public class Sample
        {
            public string Key, De, En;
            public Action Play;
            public string Name { get { return Loc.T(De, En); } }
        }

        static List<Sample> catalog;

        static void Add(string key, string de, string en, Action play)
        {
            Sample s = new Sample();
            s.Key = key; s.De = de; s.En = en; s.Play = play;
            catalog.Add(s);
        }

        public static List<Sample> Catalog
        {
            get
            {
                if (catalog != null) return catalog;
                catalog = new List<Sample>();
                Add("beacon", "Navigator-Peilton, Ziel rechts. Schneller heißt näher", "Navigator beacon, target right. Faster means closer",
                    delegate { Beacon(0.8f, 0, false); BeaconDelayed(0.8f, 0, false, 350); });
                Add("beaconUp", "Peilton höher: Ziel liegt oberhalb", "Higher beacon: target is above", delegate { Beacon(0, 5, false); BeaconDelayed(0, 5, false, 350); });
                Add("beaconDown", "Peilton tiefer: Ziel liegt unterhalb", "Lower beacon: target is below", delegate { Beacon(0, -5, false); BeaconDelayed(0, -5, false, 350); });
                Add("beaconExit", "Peilton zu einem Ausgang, etwas rauer", "Beacon to an exit, slightly rougher", delegate { Beacon(-0.8f, 0, true); BeaconDelayed(-0.8f, 0, true, 350); });
                Add("knock", "Gegner-Klopfen links: nächster sichtbarer Gegner", "Enemy knock left: nearest visible enemy", delegate { Knock(-0.8f, 0); });
                Add("alarm", "Gegner-Alarm: ein Gegner kommt von links schnell näher", "Enemy alarm: an enemy approaches fast from the left", delegate { EnemyAlarm(-0.9f); });
                Add("defeated", "Gegner besiegt", "Enemy defeated", delegate { EnemyDefeated(0.6f); });
                Add("wall", "Wand-Stopp rechts: du läufst gegen eine Wand, Ansage folgt", "Wall stop right: you walk into a wall, an announcement follows", delegate { WallStop(0.9f); });
                Add("edge", "Kante voraus in Laufrichtung", "Edge ahead", delegate { EdgeClick(0); });
                Add("cling", "Du hängst an einer Wand: jetzt springen", "You cling to a wall: jump now", delegate { WallCling(0.8f); });
                Add("danger", "Gefahr voraus, links: Stacheln, Säure oder Dornen", "Danger ahead, left: spikes, acid or thorns", delegate { Danger(-0.8f); });
                Add("abyss", "Abgrund rechts: tiefe Kante oder bekannte Absturzstelle", "Pit right: deep edge or known fall spot", delegate { Abyss(0.8f); });
                Add("fall", "Sturz ohne Sprung", "Falling without a jump", delegate { Fall(); });
                Add("top", "Oben angekommen: Sprung über ein Hindernis geschafft", "Made it up: jump over an obstacle done", delegate { ArrivedTop(); });
                Add("land", "Über dem Landepunkt: Richtung jetzt loslassen", "Above the landing spot: release the direction now", delegate { LandNow(); });
                Add("reached", "Navigator-Ziel erreicht", "Navigator target reached", delegate { TargetReached(); });
                Add("prompt", "Interaktion möglich: sprechen, setzen, lesen", "Interaction possible: talk, sit, read", delegate { Prompt(0); });
                Add("success", "Erfolg, zum Beispiel auf der Bank", "Success, for example on a bench", delegate { Success(); });
                Add("damage", "Schaden: du wurdest getroffen", "Damage: you were hit", delegate { Damage(); });
                Add("heal", "Heilung", "Healing", delegate { Heal(); });
                Add("critical", "Letzte Maske: Warnpuls", "Last mask: warning pulse", delegate { CriticalPulse(); });
                Add("soul", "Genug Seele zum Heilen", "Enough soul to heal", delegate { SoulReady(); });
                Add("tpPossible", "Teleport möglich", "Teleport possible", delegate { TeleportPossible(); });
                Add("tpDone", "Teleportiert", "Teleported", delegate { Teleported(); });
                Add("menu", "Blättern im Mod-Menü", "Moving in the mod menu", delegate { MenuClick(); });
                return catalog;
            }
        }

        public static Sample Find(string key)
        {
            foreach (Sample s in Catalog) if (s.Key == key) return s;
            return null;
        }
    }
}
