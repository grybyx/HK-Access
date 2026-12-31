using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HKAccess
{
    /// <summary>Strg+F12: Szenen-Protokoll für die Entwicklung (Objekte, Abläufe, Gegner, Fallen, Texte).</summary>
    public class Diagnostics : GameModule
    {
        public override bool DuringSceneChange { get { return true; } }
        public override void OnScene(string scene)
        {
            Log.Proto("szenen_" + Log.DateTag() + ".txt", "Szene " + scene);
        }

        public override void Update()
        {
            if (Keys.WithCtrl(Keys.F12)) Dump();
        }

        static string P(Vector2 v) { return "(" + v.x.ToString("0.0") + "|" + v.y.ToString("0.0") + ")"; }

        public void Dump()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("HKAccess ").Append(Mod.Version).Append(" Szenen-Protokoll ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("\r\n");
                sb.Append("Szene: ").Append(Mod.CurrentScene).Append("\r\n");
                GameManager gm = G.GM;
                if (gm != null) sb.Append("Zustand: ").Append(gm.gameState).Append(", Pause ").Append(gm.isPaused).Append("\r\n");
                sb.Append("Ruhe: ").Append(G.Quiet).Append(" ").Append(G.QuietReason).Append("\r\n");
                if (G.HasHero)
                {
                    HeroController h = G.Hero;
                    sb.Append("Figur: Mitte ").Append(P(G.Center)).Append(" Füße ").Append(P(G.Feet)).Append(" Halbbreite ").Append(G.HalfW.ToString("0.00"))
                      .Append(" Halbhöhe ").Append(G.HalfH.ToString("0.00")).Append(" Boden ").Append(h.cState.onGround).Append("\r\n");
                    sb.Append("Sprunghöhen (cm): einfach ").Append(Settings.JumpSingleCm.Value).Append(" doppelt ").Append(Settings.JumpDoubleCm.Value)
                      .Append(" gemessen ").Append(Settings.JumpMeasured.Value).Append("\r\n");
                }
                sb.Append("\r\n[Ausgänge]\r\n");
                foreach (TransitionPoint tp in G.Find<TransitionPoint>())
                    if (tp != null) sb.Append(G.Path(tp.transform)).Append(" ").Append(P(G.PosOf(tp.gameObject))).Append(" -> ").Append(tp.targetScene).Append(" / ").Append(tp.entryPoint).Append(tp.isADoor ? " Tür" : "").Append("\r\n");
                sb.Append("\r\n[Navigator-Ziele]\r\n");
                if (Mod.Nav != null) foreach (Navigator.Target t in Mod.Nav.All) if (t.Go != null) sb.Append(t.Name).Append(" ").Append(P(G.PosOf(t.Go))).Append(" [").Append(t.Raw).Append("]\r\n");
                sb.Append("\r\n[Gegner]\r\n");
                foreach (HealthManager hm in G.Find<HealthManager>())
                    if (hm != null) sb.Append(G.Path(hm.transform)).Append(" ").Append(P(G.PosOf(hm.gameObject))).Append(" hp ").Append(hm.hp).Append(hm.isDead ? " tot" : "").Append(" Name '").Append(EnemyRadar.NameOf(hm.gameObject)).Append("'\r\n");
                sb.Append("\r\n[Fallen]\r\n");
                foreach (DamageHero d in G.Find<DamageHero>())
                {
                    if (d == null || d.hazardType < 2) continue;
                    Collider2D c = d.GetComponent<Collider2D>();
                    sb.Append(G.Path(d.transform)).Append(" Typ ").Append(d.hazardType);
                    if (c != null) sb.Append(" von ").Append(P(c.bounds.min)).Append(" bis ").Append(P(c.bounds.max));
                    sb.Append("\r\n");
                }
                sb.Append("\r\n[PlayMaker-Abläufe]\r\n");
                foreach (PlayMakerFSM f in G.Find<PlayMakerFSM>())
                    if (f != null) sb.Append(G.Path(f.transform)).Append(" | ").Append(f.FsmName).Append(" | ").Append(f.ActiveStateName).Append(" ").Append(P(f.transform.position)).Append("\r\n");
                sb.Append("\r\n[Texte]\r\n");
                foreach (TMProOld.TMP_Text t in G.Find<TMProOld.TMP_Text>())
                    if (t != null) sb.Append(TextReader.IsVisible(t, t.color, 0.35f) ? "sichtbar " : "verdeckt ").Append(G.Path(t.transform)).Append(": ").Append(TextUtil.Clean(t.text)).Append("\r\n");
                foreach (TMPro.TMP_Text t in G.Find<TMPro.TMP_Text>())
                    if (t != null) sb.Append(TextReader.IsVisible(t, t.color, 0.35f) ? "sichtbar " : "verdeckt ").Append(G.Path(t.transform)).Append(": ").Append(TextUtil.Clean(t.text)).Append("\r\n");
                foreach (UnityEngine.UI.Text t in G.Find<UnityEngine.UI.Text>())
                    if (t != null) sb.Append(TextReader.IsVisible(t, t.color, 0.35f) ? "sichtbar " : "verdeckt ").Append(G.Path(t.transform)).Append(": ").Append(TextUtil.Clean(t.text)).Append("\r\n");

                string name = "szene_" + Mod.CurrentScene + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".txt";
                File.WriteAllText(Path.Combine(Log.ProtoDir, name), sb.ToString(), new UTF8Encoding(true));
                Log.Info("Szenen-Protokoll: " + name);
                Speech.Say(Loc.T("Szenen-Protokoll gespeichert.", "Scene log saved."));
            }
            catch (Exception e)
            {
                Log.Err("Szenen-Protokoll: " + e);
                Speech.Say(Loc.T("Szenen-Protokoll fehlgeschlagen.", "Scene log failed."));
            }
        }
    }
}
