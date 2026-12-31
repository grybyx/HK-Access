using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Gegner-Radar: sichtbare Gegner (HealthManager, lebend, freie Sichtlinie) ansagen und klopfen lassen,
    /// besiegte Gegner melden, Kampf erkennen.
    /// </summary>
    public class EnemyRadar : GameModule
    {
        class Enemy
        {
            public HealthManager H;
            public int Id;
            public Vector2 Pos;
            public bool Visible, DeadReported, Boss;
            public float LastSeen, Dist, PrevDist = -1f, AlarmAt = -100f;
            public string Name;
        }

        readonly Dictionary<int, Enemy> known = new Dictionary<int, Enemy>();
        readonly Dictionary<int, float> announced = new Dictionary<int, float>();
        static readonly Dictionary<string, string> nameCache = new Dictionary<string, string>();
        float nextScan, nextKnock, lastAnnounce;
        Enemy nearest;
        public int VisibleCount;
        public bool InCombat;
        bool anyWithin20;

        public override void OnScene(string scene)
        {
            known.Clear();
            announced.Clear();
            nearest = null;
            VisibleCount = 0;
        }

        public override void Update()
        {
            float now = G.Now;
            if (Keys.Plain(Keys.F6)) Speech.Say(ListText());
            if (G.Quiet) { nearest = null; InCombat = false; return; }
            if (now >= nextScan) { nextScan = now + 0.2f; Scan(now); }

            bool closeSameLevel = nearest != null && nearest.Dist <= 12f && Mathf.Abs(nearest.Pos.y - G.Center.y) < 3f;
            bool recentHit = Mod.Status != null && now - Mod.Status.LastDamageTime < 6f && anyWithin20 && now - Hazards.LastDamageTime < 6.5f;
            bool attacking = now - G.LastAttackPress < 3f;
            InCombat = closeSameLevel || recentHit || attacking;

            if (Settings.On(Settings.EnemyKnock) && nearest != null && nearest.Dist <= 10f && now >= nextKnock)
            {
                float dx = nearest.Pos.x - G.Center.x, dy = nearest.Pos.y - G.Center.y;
                Sfx.Knock(Fmt.Pan(dx, 8f), dy);
                nextKnock = now + Mathf.Lerp(0.15f, 0.9f, nearest.Dist / 10f);
            }
        }

        /// <summary>Sichtbarer Gegner in diesem Umkreis, etwa auf deiner Höhe (für Hinführen), sonst null.</summary>
        public string Ahead(float radius)
        {
            if (nearest == null || nearest.H == null || nearest.H.isDead || nearest.Dist > radius || Mathf.Abs(nearest.Pos.y - G.Center.y) > 4f) return null;
            return (nearest.Name.Length > 0 ? nearest.Name : Loc.T("unbekannt", "unknown")) + " " + Fmt.Direction(G.Center, nearest.Pos);
        }

        void Scan(float now)
        {
            HashSet<int> seen = new HashSet<int>();
            VisibleCount = 0;
            nearest = null;
            anyWithin20 = false;
            float best = float.MaxValue;
            foreach (HealthManager hm in G.Find<HealthManager>())
            {
                if (hm == null || !hm.isActiveAndEnabled) continue;
                int id = hm.GetInstanceID();
                seen.Add(id);
                Enemy e;
                if (!known.TryGetValue(id, out e))
                {
                    e = new Enemy();
                    e.H = hm; e.Id = id;
                    e.Name = NameOf(hm.gameObject);
                    string path = G.Path(hm.transform);
                    e.Boss = hm.hp >= 200 || path.IndexOf("Boss", StringComparison.OrdinalIgnoreCase) >= 0;
                    known[id] = e;
                    Log.V("Gegner neu: " + path + " hp " + hm.hp + " Name '" + e.Name + "'" + (e.Boss ? " Boss" : ""));
                }
                bool dead = hm.isDead || hm.hp <= 0;
                if (dead)
                {
                    if (!e.DeadReported && e.LastSeen > 0 && now - e.LastSeen < 2f) Defeated(e);
                    e.DeadReported = true;
                    e.Visible = false;
                    continue;
                }
                e.DeadReported = false;
                e.Pos = G.PosOf(hm.gameObject);
                e.Dist = Vector2.Distance(e.Pos, G.Center);
                if (e.Dist < 0.3f) { e.Visible = false; continue; } // an der Figur hängende Objekte
                if (e.Dist <= 20f) anyWithin20 = true;
                e.Visible = e.Dist <= 15f && G.LineOfSight(G.Center, e.Pos);
                if (!e.Visible) continue;
                e.LastSeen = now;
                VisibleCount++;
                Alarm(e, now);
                if (e.Dist < best) { best = e.Dist; nearest = e; }
                Announce(e, now);
            }
            // Verschwundene Gegner aufräumen
            List<int> gone = null;
            foreach (KeyValuePair<int, Enemy> kv in known)
            {
                if (seen.Contains(kv.Key)) continue;
                Enemy e = kv.Value;
                // Gegner beim Tod abgeschaltet oder zerstört, kurz vorher noch sichtbar
                if (!e.DeadReported && e.LastSeen > 0 && now - e.LastSeen < 0.6f && (e.H == null || e.H.isDead))
                {
                    Defeated(e);
                    e.DeadReported = true;
                    e.Visible = false;
                }
                if (now - e.LastSeen > 30f) { if (gone == null) gone = new List<int>(); gone.Add(kv.Key); }
            }
            if (gone != null) foreach (int g in gone) known.Remove(g);
        }

        /// <summary>
        /// Gegner-Alarm (Leitfaden Jump'n'Run): nah, etwa auf Fußhöhe, Abstand wird kleiner. Ton vor Sprache,
        /// Kurzform; beim ersten Mal der Tipp, wie man Gegner besiegt. Im Kampf nur der Ton.
        /// </summary>
        void Alarm(Enemy e, float now)
        {
            float prev = e.PrevDist;
            e.PrevDist = e.Dist;
            if (!Settings.On(Settings.EnemyAlarm) || prev < 0) return;
            if (e.Dist > 4.5f || Mathf.Abs(e.Pos.y - G.Center.y) > 1.6f) return;
            if (prev - e.Dist < 0.15f) return; // kommt nicht näher
            if (now - e.AlarmAt < 4f) return;
            e.AlarmAt = now;
            float dx = e.Pos.x - G.Center.x;
            Sfx.EnemyAlarm(Fmt.Pan(dx, 4f));
            if (InCombat && Settings.ExplainedEnemy.Value != 0) return;
            string side = Fmt.Side(dx);
            if (Settings.ExplainedEnemy.Value == 0)
            {
                string atk = ButtonNames.Attack;
                Speech.Say(Loc.T("Gegner kommt von " + side + " näher. Schlag ihn" + (atk.Length > 0 ? " mit " + atk : "") + ", bevor er dich berührt. Dieser harte Doppelton warnt künftig vor nahen Gegnern.",
                    "Enemy approaching from the " + side + ". Hit it" + (atk.Length > 0 ? " with " + atk : "") + " before it touches you. This sharp double tone will warn you about close enemies from now on."));
                Settings.ExplainedEnemy.Value = 1;
                Settings.Save();
            }
            else Speech.Say(Loc.T("Gegner ", "Enemy ") + side);
        }

        void Announce(Enemy e, float now)
        {
            if (!Settings.On(Settings.EnemyRadar) || e.Dist > 12f) return;
            float last;
            float gap = e.Boss ? 45f : 20f;
            if (announced.TryGetValue(e.Id, out last) && now - last < gap) return;
            if (now - lastAnnounce < 1.5f) return;
            announced[e.Id] = now;
            lastAnnounce = now;
            string what = e.Boss ? "Boss" : Loc.T("Gegner", "Enemy");
            if (e.Name.Length > 0) what += " " + e.Name;
            // Richtung erst beim Sprechen berechnen; wartet die Ansage länger als 4 Sekunden, verfällt sie
            // (Leitfaden Regel 4: sonst kommen Gegner "seitenverkehrt" an)
            Enemy en = e;
            string w = what;
            Speech.QueueFresh(delegate
            {
                if (en.H == null || !en.H.gameObject.activeInHierarchy || en.H.isDead) return null;
                return w + " " + Fmt.Direction(G.Center, (Vector2)en.H.transform.position);
            });
        }

        void Defeated(Enemy e)
        {
            if (!Settings.On(Settings.AnnounceDefeated)) return;
            float dx = e.Pos.x - G.Center.x;
            Sfx.EnemyDefeated(Fmt.Pan(dx, 8f));
            Log.Info("Besiegt: " + (e.Name.Length > 0 ? e.Name : e.H != null ? e.H.name : "?"));
            if (e.Boss) Speech.Say((e.Name.Length > 0 ? e.Name : "Boss") + Loc.T(" besiegt.", " defeated."));
        }

        /// <summary>F6: alle sichtbaren Gegner, nächster zuerst.</summary>
        public string ListText()
        {
            if (!G.HasHero) return Loc.T("Kein Spiel geladen.", "No game loaded.");
            List<Enemy> vis = new List<Enemy>();
            foreach (Enemy e in known.Values) if (e.Visible && e.H != null && !e.H.isDead) vis.Add(e);
            if (vis.Count == 0) return Loc.T("Keine Gegner sichtbar.", "No enemies visible.");
            vis.Sort(delegate (Enemy a, Enemy b) { return a.Dist.CompareTo(b.Dist); });
            List<string> p = new List<string>();
            for (int i = 0; i < vis.Count && i < 5; i++)
            {
                Enemy e = vis[i];
                p.Add((e.Name.Length > 0 ? e.Name : (e.Boss ? "Boss" : Loc.T("Gegner", "Enemy"))) + " " + Fmt.Direction(G.Center, e.Pos));
            }
            return string.Join(". ", p.ToArray()) + ".";
        }

        static Dictionary<string, string> journal;

        /// <summary>Schlüssel des Namens im Jägertagebuch (JournalEntryStats.nameConvo) zum playerDataName, oder "".</summary>
        static string JournalKey(string pdn)
        {
            if (journal == null || journal.Count == 0)
            {
                journal = new Dictionary<string, string>();
                try
                {
                    foreach (JournalEntryStats j in Resources.FindObjectsOfTypeAll<JournalEntryStats>())
                    {
                        if (j == null || string.IsNullOrEmpty(j.playerDataName)) continue;
                        string k = !string.IsNullOrEmpty(j.nameConvo) ? j.nameConvo : (!string.IsNullOrEmpty(j.convoName) ? "NAME_" + j.convoName : "");
                        if (k != "" && !journal.ContainsKey(j.playerDataName)) journal[j.playerDataName] = k;
                    }
                    Log.Info("Jägertagebuch: " + journal.Count + " Einträge gefunden");
                }
                catch (Exception e) { Log.Err("Jägertagebuch: " + e.Message); }
            }
            string r;
            return journal.TryGetValue(pdn, out r) ? r : "";
        }

        static string Snake(string n)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < n.Length; i++)
            {
                char c = n[i];
                if (i > 0 && char.IsUpper(c) && (char.IsLower(n[i - 1]) || char.IsDigit(n[i - 1]))) sb.Append('_');
                else if (i > 0 && char.IsDigit(c) && char.IsLetter(n[i - 1])) sb.Append('_');
                sb.Append(char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>Deutscher Name aus dem Jägertagebuch, sonst leer (lieber kein Name als ein falscher).</summary>
        public static string NameOf(GameObject go)
        {
            if (go == null) return "";
            try
            {
                HealthManager hm = go.GetComponentInParent<HealthManager>();
                GameObject root = hm != null ? hm.gameObject : go;
                EnemyDeathEffects ede = root.GetComponent<EnemyDeathEffects>();
                string pdn = ede != null ? G.GetField(ede, "playerDataName") as string : null;
                if (string.IsNullOrEmpty(pdn)) return "";
                string cached;
                string ck = pdn + "|" + Lang.Game;
                if (nameCache.TryGetValue(ck, out cached)) return cached;
                string result = "";
                // Schlüssel im Jägertagebuch: meist NAME_ + Großbuchstaben, bei zusammengesetzten Namen mit Unterstrich
                // (ZombieRunner -> NAME_ZOMBIE_RUNNER; in 0.4.1 blieb der Wandernde Hülsenträger namenlos)
                string snake = Snake(pdn);
                // Zuerst die Einträge des Jägertagebuchs selbst (playerDataName -> nameConvo); die Schlüssel folgen
                // keinem festen Schema (ZombieRunner hatte weder NAME_ZOMBIERUNNER noch NAME_ZOMBIE_RUNNER)
                string jk = JournalKey(pdn);
                string[] keys = { jk, "NAME_" + snake, "NAME_" + pdn.ToUpperInvariant(), "NAME_" + pdn, snake, pdn.ToUpperInvariant() };
                foreach (string k in keys)
                {
                    if (string.IsNullOrEmpty(k)) continue;
                    string s = null;
                    try { s = TeamCherry.Localization.Language.Get(k, "Journal"); } catch { }
                    if (!string.IsNullOrEmpty(s) && !s.StartsWith("#") && !s.StartsWith("!") && s != k) { result = TextUtil.Clean(s); break; }
                }
                nameCache[ck] = result;
                Log.Info("Gegnername: " + pdn + " -> '" + result + "'");
                return result;
            }
            catch { return ""; }
        }
    }
}
