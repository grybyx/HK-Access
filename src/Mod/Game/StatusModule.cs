using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>Gesundheit, Seele, Geo, Tod und Schatten, Bank. F5 sagt den Status.</summary>
    public class StatusModule : GameModule
    {
        public override bool DuringSceneChange { get { return true; } }
        int lastHealth = -1, lastMP = -1, lastGeo = -1;
        int geoGain;
        float geoTime, nextPulse;
        bool wasDead, wasAtBench, shadePending;
        public float LastDamageTime = -100f;

        public override void Update()
        {
            float now = G.Now;
            if (Keys.Plain(Keys.F5) && Settings.On(Settings.StatusQuery)) Speech.Say(StatusText());

            PlayerData pd = G.PD;
            HeroController h = G.Hero;
            if (pd == null || h == null || G.GM == null || G.GM.gameState == GlobalEnums.GameState.MAIN_MENU)
            {
                lastHealth = lastMP = lastGeo = -1;
                return;
            }
            bool health = Settings.On(Settings.HealthHints);

            int hp = pd.health + pd.healthBlue;
            if (lastHealth >= 0 && hp != lastHealth && !wasDead)
            {
                if (hp < lastHealth)
                {
                    LastDamageTime = now;
                    if (health) Sfx.Damage();
                    if (Mod.Haz != null) Mod.Haz.OnDamaged(lastHealth - hp);
                }
                else if (health) Sfx.Heal();
            }
            lastHealth = hp;

            if (health && !G.Quiet && pd.health == 1 && pd.maxHealth > 1 && pd.healthBlue == 0 && now > nextPulse)
            {
                Sfx.CriticalPulse();
                nextPulse = now + 2.5f;
            }

            int mp = pd.MPCharge;
            if (Settings.On(Settings.SoulTone) && lastMP >= 0 && lastMP < 33 && mp >= 33 && !G.Quiet) Sfx.SoulReady();
            lastMP = mp;

            int geo = pd.geo;
            if (lastGeo >= 0 && geo > lastGeo) { geoGain += geo - lastGeo; geoTime = now; }
            lastGeo = geo;
            if (geoGain > 0 && now - geoTime > 1.2f)
            {
                if (Settings.On(Settings.AnnounceGeo) && !G.Quiet) Speech.Queue(Loc.T("plus ", "plus ") + geoGain + " Geo");
                geoGain = 0;
            }

            bool dead = h.cState.dead;
            if (dead && !wasDead)
            {
                Log.Info("Tod in " + Mod.CurrentScene);
                Log.Proto("tode_" + Log.DateTag() + ".txt", "Tod in " + Mod.CurrentScene + " bei " + G.Center + ", Ursache: " + (Mod.Haz != null && Mod.Haz.LastCause().Length > 0 ? Mod.Haz.LastCause() : "unbekannt"));
                if (health) Speech.Say(Loc.T("Gestorben.", "You died."));
                shadePending = true;
            }
            wasDead = dead;
            if (shadePending && !dead && !G.Quiet)
            {
                shadePending = false;
                if (health && !string.IsNullOrEmpty(pd.shadeScene) && pd.shadeScene != "None")
                {
                    string s = Loc.T("Dein Schatten wartet in ", "Your shade waits in ") + G.MapZoneName(pd.shadeMapZone);
                    if (pd.geoPool > 0) s += Loc.T(" und hält ", " and holds ") + pd.geoPool + " Geo";
                    Speech.Queue(s + ".");
                }
            }

            bool atBench = pd.atBench;
            if (atBench && !wasAtBench)
            {
                Sfx.Success();
                if (health) Speech.Queue(Loc.T("Auf der Bank. Gespeichert.", "On the bench. Saved."));
            }
            wasAtBench = atBench;
        }

        public string StatusText()
        {
            PlayerData pd = G.PD;
            if (pd == null || !G.HasHero) return Loc.T("Kein Spiel geladen.", "No game loaded.");
            List<string> p = new List<string>();
            string masks = Loc.T("Masken ", "Masks ") + pd.health + Loc.T(" von ", " of ") + pd.maxHealth;
            if (pd.healthBlue > 0) masks += ", " + pd.healthBlue + Loc.T(" Lebensblut", " lifeblood");
            p.Add(masks);
            string soul = Loc.T("Seele ", "Soul ") + pd.MPCharge + Loc.T(" von ", " of ") + pd.maxMP;
            if (pd.MPReserveMax > 0) soul += Loc.T(", Vorrat ", ", reserve ") + pd.MPReserve + Loc.T(" von ", " of ") + pd.MPReserveMax;
            if (pd.MPCharge >= 33) soul += Loc.T(", Heilen möglich", ", healing possible");
            p.Add(soul);
            p.Add(pd.geo + " Geo");
            try
            {
                string zone = G.GM.GetFormattedMapZoneString(pd.mapZone);
                if (!string.IsNullOrEmpty(zone) && !zone.StartsWith("#")) p.Add(Loc.T("Gebiet ", "Area ") + TextUtil.Clean(zone));
            }
            catch { }
            if (!string.IsNullOrEmpty(pd.shadeScene) && pd.shadeScene != "None")
                p.Add(Loc.T("Schatten in ", "Shade in ") + G.MapZoneName(pd.shadeMapZone));
            if (Settings.On(Settings.MainPath))
            {
                string entry = "";
                try { if (G.Hero != null && G.Hero.sceneEntryGate != null) entry = G.Hero.sceneEntryGate.name; } catch { }
                Atlas.Plan plan = Atlas.Current(Mod.CurrentScene, entry);
                if (plan != null) p.Add(Loc.T("Nächstes Ziel ", "Next goal ") + Atlas.GoalText(plan) + (plan.Here ? Loc.T(", in diesem Raum", ", in this room") : ""));
            }
            if (Mod.Radar != null)
            {
                int n = Mod.Radar.VisibleCount;
                if (n > 0) p.Add(n == 1 ? Loc.T("1 Gegner sichtbar", "1 enemy visible") : n + Loc.T(" Gegner sichtbar", " enemies visible"));
            }
            return string.Join(". ", p.ToArray()) + ".";
        }
    }
}
