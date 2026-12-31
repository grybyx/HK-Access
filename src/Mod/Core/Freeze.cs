using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HKAccess
{
    /// <summary>
    /// Hält das Spiel an und nimmt ihm die Eingabe: für Mod-Menü, Steuerungsansage und Szenenbeschreibung (immer nur eines davon aktiv).
    /// Zurückgesetzt wird nur, was der Mod selbst gesperrt hat. In 0.3.0 wurde beim Schließen "Eingabe gesperrt"
    /// zurückgeschrieben, wenn das Menü während des Ladens geöffnet worden war -> Spiel nahm keine Eingaben mehr an.
    /// </summary>
    public static class Freeze
    {
        public static bool On;
        static float savedTimeScale = 1f;
        static bool changedNav, changedIh, changedHero;
        static readonly List<BaseInputModule> disabledModules = new List<BaseInputModule>();

        public static void Begin()
        {
            if (On) return;
            On = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            disabledModules.Clear();
            try
            {
                EventSystem es = EventSystem.current;
                changedNav = false;
                if (es != null)
                {
                    if (es.sendNavigationEvents) { es.sendNavigationEvents = false; changedNav = true; }
                    foreach (BaseInputModule m in es.GetComponents<BaseInputModule>())
                        if (m.enabled) { m.enabled = false; disabledModules.Add(m); }
                }
            }
            catch (Exception e) { Log.Err("Anhalten: EventSystem: " + e.Message); }
            try
            {
                changedIh = changedHero = false;
                InputHandler ih = InputHandler.Instance;
                if (ih != null && ih.acceptingInput) { ih.acceptingInput = false; changedIh = true; }
                HeroController h = G.Hero;
                if (h != null && h.acceptingInput) { h.acceptingInput = false; changedHero = true; }
            }
            catch (Exception e) { Log.Err("Anhalten: Eingabe sperren: " + e.Message); }
        }

        /// <summary>Jedes Bild: Spiel bleibt stehen, auch wenn es selbst den Zeitfaktor zurücksetzen will.</summary>
        public static void Hold()
        {
            if (On && Time.timeScale != 0f) Time.timeScale = 0f;
        }

        public static void End()
        {
            if (!On) return;
            On = false;
            Time.timeScale = savedTimeScale <= 0f && G.GM != null && !G.GM.isPaused ? 1f : savedTimeScale;
            try
            {
                EventSystem es = EventSystem.current;
                if (es != null && changedNav) es.sendNavigationEvents = true;
                foreach (BaseInputModule m in disabledModules) if (m != null) m.enabled = true;
            }
            catch { }
            disabledModules.Clear();
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih != null && changedIh) ih.acceptingInput = true;
                HeroController h = G.Hero;
                if (h != null && changedHero) h.acceptingInput = true;
                Log.Info("Eingabe freigegeben (Spiel " + changedIh + ", Figur " + changedHero + ", Navigation " + changedNav + ")");
            }
            catch { }
        }
    }

    /// <summary>Kurze Texte direkt an der Stelle, an der sie gesprochen werden.</summary>
    internal static class L
    {
        public static bool En { get { return Loc.En; } }
        public static string T(string de, string en) { return Loc.T(de, en); }
        public static string F(string de, string en, params object[] args) { return string.Format(Loc.T(de, en), args); }
    }
}
