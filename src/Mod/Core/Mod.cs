using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HKAccess
{
    [BepInPlugin("de.hkaccess.mod", "HKAccess", Mod.Version)]
    public class Plugin : BaseUnityPlugin
    {
        void Awake()
        {
            Mod.Init(Logger, Path.GetDirectoryName(Info.Location), Paths.ConfigPath);
        }
    }

    /// <summary>Läuft auf einem eigenen, unsichtbaren Objekt, das Szenenwechsel übersteht.</summary>
    public class Runner : MonoBehaviour
    {
        void Update() { Mod.Update(); }
        void LateUpdate() { Mod.LateUpdate(); }
        void OnGUI() { if (ModMenu.IsOpen) ModMenu.Draw(); }
        void OnApplicationQuit() { Mod.Quit(); }
    }

    public static class Mod
    {
        public const string Version = "1.0.0";
        public const string VersionSpoken = "1 Punkt 0";
        public const string VersionSpokenEn = "1 point 0";
        static readonly List<GameModule> modules = new List<GameModule>();
        static readonly Dictionary<string, float> errorTimes = new Dictionary<string, float>();
        static bool firstMenuDone;
        static float startTime;
        static Runner runner;
        public static void Run(System.Collections.IEnumerator co) { runner.StartCoroutine(co); }

        public static string CurrentScene = "";
        /// <summary>Ordner des Mods (BepInEx/plugins/HKAccess).</summary>
        public static string Dir = "";

        public static TextReader Texts;
        public static MenuReader Menus;
        public static StatusModule Status;
        public static ObstacleHints Obstacles;
        public static Navigator Nav;
        public static EnemyRadar Radar;
        public static Hazards Haz;
        public static Diagnostics Diag;
        public static Teleport Tele;
        public static Pilot Guide;

        public static void Init(BepInEx.Logging.ManualLogSource logger, string dir, string configDir)
        {
            Dir = dir;
            Log.Init(dir, logger);
            Log.Info("HKAccess " + Version + " startet. Ordner: " + dir + ", Unity " + Application.unityVersion + ", Spiel " + Application.version);
            Settings.Init(configDir);
            Speech.Init(dir);
            SceneAI.Init(dir);

            GameObject go = new GameObject("HKAccess");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            ToneMixer.Create(go);
            runner = go.AddComponent<Runner>();

            G.Init();
            Texts = Add(new TextReader(), "Texte");
            Menus = Add(new MenuReader(), "Menüs");
            Add(new Cutscenes(), "Zwischensequenzen");
            Status = Add(new StatusModule(), "Status");
            Haz = Add(new Hazards(), "Gefahren");
            Radar = Add(new EnemyRadar(), "Gegner");
            Obstacles = Add(new ObstacleHints(), "Hindernisse");
            Nav = Add(new Navigator(), "Navigator");
            Guide = Add(new Pilot(), "Hinführen");
            Tele = Add(new Teleport(), "Teleport");
            Diag = Add(new Diagnostics(), "Diagnose");
            foreach (GameModule m in modules)
            {
                try { m.Init(); }
                catch (Exception e) { Log.Err("Init " + m.Name + ": " + e); }
            }
            Assists.Init();
            startTime = Time.realtimeSinceStartup;
            Lang.Init();
            Speech.ApplySettings();
            Speech.Say(Loc.T("Hollow Knight Zugang, Version " + VersionSpoken + ". F11 öffnet das Mod-Menü.",
                "Hollow Knight Access, version " + VersionSpokenEn + ". F11 opens the mod menu."));
        }

        static T Add<T>(T m, string name) where T : GameModule
        {
            m.Name = name;
            modules.Add(m);
            return m;
        }

        /// <summary>Szenenwechsel durch Abfrage der aktiven Szene (robuster als das Unity-Ereignis).</summary>
        static void CheckScene()
        {
            string name = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (name == CurrentScene) return;
            CurrentScene = name;
            SceneChangedAt = Time.realtimeSinceStartup;
            Log.Info("Szene: " + name + (G.GM != null ? ", Zustand " + G.GM.gameState : ""));
            Ducking.Forget();
            foreach (GameModule m in modules)
            {
                try { m.OnScene(name); }
                catch (Exception e) { Error(m.Name + ".OnScene", e); }
            }
        }

        static float pausedUntil, errorWindowStart;
        static int errorCount;
        public static float SceneChangedAt = -100f;

        /// <summary>Kurz nach einem Szenenwechsel sind Objekte der alten Szene ungültig: nur das Nötigste tun.</summary>
        public static bool SceneSettling { get { return Time.realtimeSinceStartup - SceneChangedAt < 1f; } }

        public static void Error(string where, Exception e)
        {
            float now = Time.realtimeSinceStartup, last;
            // Ausnahmen begrenzen: mehr als 40 pro Minute -> 10 Sekunden Pause
            if (now - errorWindowStart > 60f) { errorWindowStart = now; errorCount = 0; }
            if (++errorCount > 40)
            {
                pausedUntil = now + 10f;
                errorCount = 0;
                errorWindowStart = now;
                Log.Err("Zu viele Fehler, Mod pausiert 10 Sekunden.");
            }
            if (errorTimes.TryGetValue(where, out last) && now - last < 30f) return;
            errorTimes[where] = now;
            Log.Err(where + ": " + e);
        }

        public static void Update()
        {
            Keys.Update();
            Speech.Update();
            try { Lang.Update(); } catch (Exception e) { Error("Sprache", e); }
            try { SceneAI.Pump(); } catch (Exception e) { Error("Szenenbeschreibung", e); }
            if (Keys.Alt && Keys.Pressed(Keys.F4)) { Log.Info("Alt+F4"); Application.Quit(); return; } // beendet immer, auch bei offenem Mod-Menü
            if (SceneAI.Active || Controls.Active)
            {
                if (Keys.CtrlAloneReleased) Speech.Stop();
                try { if (SceneAI.Active) SceneAI.Update(); else Controls.Update(); }
                catch (Exception e) { Error("Angehaltenes Spiel", e); SceneAI.Abort(); Controls.Abort(); Freeze.End(); } // nie im Stillstand hängen bleiben
                Ducking.Update();
                return;
            }
            GlobalKeys();
            if (Time.realtimeSinceStartup < pausedUntil) { Ducking.Update(); return; }

            if (ModMenu.IsOpen)
            {
                ModMenu.Update();
                Ducking.Update();
                return;
            }

            try { CheckScene(); }
            catch (Exception e) { Error("Szene", e); }
            try { G.Update(); }
            catch (Exception e) { Error("G.Update", e); }

            bool settling = SceneSettling;
            foreach (GameModule m in modules)
            {
                if (settling && !m.DuringSceneChange) continue;
                try { m.Update(); }
                catch (Exception e) { Error(m.Name, e); }
            }
            ToneTest.Update();
            try { Controls.Update(); if (!Controls.Active) SceneAI.Update(); } catch (Exception e) { Error("Steuerung", e); }
            try { ApplySpeed(); } catch (Exception e) { Error("Geschwindigkeit", e); }
            try { CheckBindings(); } catch (Exception e) { Error("Belegung", e); }
            try { PauseHint(); } catch (Exception e) { Error("Pause", e); }
            Ducking.Update();

            // Beim allerersten Start (oder mit neuen Einträgen) das Mod-Menü vor das Spiel schalten,
            // aber erst, wenn das Titelmenü wirklich bedienbar ist (nicht schon während des Ladens)
            bool titleReady = G.GM != null && G.GM.gameState == GlobalEnums.GameState.MAIN_MENU && TitleMenuReady();
            if (!titleReady) titleReadySince = -1f;
            else if (titleReadySince < 0) titleReadySince = Time.realtimeSinceStartup;
            if (!firstMenuDone && titleReady && Time.realtimeSinceStartup - titleReadySince > 1.5f)
            {
                firstMenuDone = true;
                if (Settings.On(Settings.FirstRun) || Settings.On(Settings.ShowMenuOnStart) || Settings.MenuIsNew) ModMenu.Open();
            }
        }

        static float nextBindingCheck;

        /// <summary>
        /// Belegung des Spiels zur Laufzeit prüfen (Leitfaden, Eingabe): Belegt Hollow Knight eine Stick-Taste oder den
        /// rechten Stick selbst (eigene Tastenbelegung), schaltet der Mod seine Funktion dort ab und sagt es einmal.
        /// </summary>
        static void CheckBindings()
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextBindingCheck) return;
            nextBindingCheck = now + 5f;
            InputHandler ih = InputHandler.Instance;
            if (ih == null || ih.inputActions == null) return;
            int bound = 0;
            List<string> what = new List<string>();
            foreach (InControl.PlayerAction a in ih.inputActions.Actions)
            {
                if (a == null) continue;
                foreach (InControl.BindingSource b in a.Bindings)
                {
                    InControl.DeviceBindingSource d = b as InControl.DeviceBindingSource;
                    if (d == null) continue;
                    int bit = 0; string name = "";
                    switch ((int)d.Control)
                    {
                        case 5: bit = Keys.PAD_LS; name = Loc.T("linken Stick drücken (L3)", "left stick press (L3)"); break;
                        case 10: bit = Keys.PAD_RS; name = Loc.T("rechten Stick drücken (R3)", "right stick press (R3)"); break;
                        case 6: bit = Keys.RS_UP; name = Loc.T("rechter Stick hoch", "right stick up"); break;
                        case 7: bit = Keys.RS_DOWN; name = Loc.T("rechter Stick runter", "right stick down"); break;
                        case 8: bit = Keys.RS_LEFT; name = Loc.T("rechter Stick links", "right stick left"); break;
                        case 9: bit = Keys.RS_RIGHT; name = Loc.T("rechter Stick rechts", "right stick right"); break;
                    }
                    if (bit == 0) continue;
                    if ((bound & bit) == 0) what.Add(name + Loc.T(" für ", " for ") + a.Name);
                    bound |= bit;
                }
            }
            if (bound == Keys.GameBound) return;
            int added = bound & ~Keys.GameBound;
            Keys.GameBound = bound;
            Log.Info("Spielbelegung auf Stick-Tasten: " + (what.Count > 0 ? string.Join(", ", what.ToArray()) : "keine"));
            if (added != 0)
                Speech.Queue(Loc.T("Das Spiel benutzt jetzt " + string.Join(", ", what.ToArray()) + ". Der Mod lässt diese Tasten frei; seine Funktion dort ist aus. Andere Tasten wählst du im Mod-Menü unter Controller.",
                    "The game now uses " + string.Join(", ", what.ToArray()) + ". The mod leaves these buttons alone; its function there is off. Choose other buttons in the mod menu under Controller."));
        }

        static bool wasPaused;

        /// <summary>Einmaliger Hinweis beim ersten Pausenmenü: wann Hollow Knight speichert (Leitfaden Regel 22).</summary>
        static void PauseHint()
        {
            GameManager gm = G.GM;
            bool paused = gm != null && gm.isPaused;
            if (paused && !wasPaused && Settings.ExplainedPause.Value == 0)
            {
                Settings.ExplainedPause.Value = 1;
                Settings.Save();
                Speech.Queue(Loc.T("Das Spiel ist pausiert. Hinweis: Hollow Knight setzt dich nach dem Beenden und nach dem Tod an die letzte Bank, auf der du gesessen hast. Gesammeltes wie Geo und Gegenstände bleibt beim Beenden erhalten.",
                    "The game is paused. Note: after quitting or dying, Hollow Knight puts you back at the last bench you sat on. Collected geo and items are kept when you quit."));
            }
            wasPaused = paused;
        }

        static float appliedSpeed = 1f;
        static float titleReadySince = -1f;

        static bool TitleMenuReady()
        {
            try
            {
                UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
                InputHandler ih = InputHandler.Instance;
                return es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.activeInHierarchy
                    && ih != null && ih.acceptingInput;
            }
            catch { return false; }
        }

        /// <summary>Erleichterung Spielgeschwindigkeit: nur wenn das Spiel normal läuft (Zeitfaktor 1), sonst nicht eingreifen.</summary>
        static void ApplySpeed()
        {
            float f = Settings.GameSpeed.Value / 100f;
            GameManager gm = G.GM;
            bool playing = gm != null && gm.gameState == GlobalEnums.GameState.PLAYING && !gm.isPaused && !ModMenu.IsOpen;
            if (playing && f < 0.99f)
            {
                if (Mathf.Abs(Time.timeScale - 1f) < 0.01f || (appliedSpeed < 0.99f && Mathf.Abs(Time.timeScale - appliedSpeed) < 0.01f && Mathf.Abs(appliedSpeed - f) > 0.01f))
                {
                    Time.timeScale = f;
                    appliedSpeed = f;
                }
            }
            else if (appliedSpeed < 0.99f && Mathf.Abs(Time.timeScale - appliedSpeed) < 0.01f && f >= 0.99f)
            {
                Time.timeScale = 1f;
                appliedSpeed = 1f;
            }
        }

        public static void LateUpdate()
        {
            ToneTest.LateUpdate();
            try { if (Texts != null) Texts.LateUpdate(); }
            catch (Exception e) { Error("Texte.Late", e); }
        }

        static void GlobalKeys()
        {
            if (Keys.CtrlAloneReleased || Keys.Plain(Keys.F10)) Speech.Stop(); // Strg stoppt immer
            if (Settings.StopButton.Value == 1 && Keys.PadPressed(Keys.PAD_LS) && !Keys.PadDown(Keys.PAD_RS)) Speech.Stop();
            if (Keys.Plain(Keys.F9)) Speech.Repeat();
            if (Keys.Plain(Keys.F7) || Keys.WithShift(Keys.F7))
            {
                int d = Keys.Shift ? -1 : 1;
                Settings.SpeechRate.Value = Mathf.Clamp(Settings.SpeechRate.Value + d, -10, 10);
                Settings.Save();
                Speech.ApplySettings();
                Speech.Say(Loc.T("Tempo ", "Rate ") + Settings.SpeechRate.Value);
            }
            if (Keys.Plain(Keys.F11) && !ModMenu.IsOpen) { ModMenu.Open(); return; }
            if (ModMenu.IsOpen) return;
            if (Keys.WithShift(Keys.F6)) ToneTest.Start();
        }

        public static void Quit()
        {
            Log.Info("Spiel wird beendet.");
            Ducking.Reset();
            SceneAI.Shutdown();
            Speech.Shutdown();
        }
    }
}
