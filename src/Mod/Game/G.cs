using System;
using System.Collections.Generic;
using System.Reflection;
using GlobalEnums;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace HKAccess
{
    /// <summary>Zugriff auf Spielfigur, Spielzustand und Physik, einmal pro Bild berechnet.</summary>
    public static class G
    {
        public static float Now { get { return Time.realtimeSinceStartup; } }

        public static HeroController Hero
        {
            get { try { return HeroController.SilentInstance; } catch { return null; } }
        }

        public static GameManager GM { get { return GameManager._instance; } }

        public static PlayerData PD
        {
            get
            {
                GameManager gm = GM;
                return gm != null ? gm.playerData : null;
            }
        }

        public static int TerrainMask = 1 << 8;
        public static bool HasHero;
        public static Vector2 Center, Feet;
        public static float HalfW = 0.25f, HalfH = 0.64f;
        public static Vector2 LastCenter;
        public static float SpeedX;

        /// <summary>Ruhe: keine Ortungs- und Hindernishilfen (Pause, Zwischensequenz, Dialog, Laden, Menü).</summary>
        public static bool Quiet = true;
        public static string QuietReason = "Start";
        public static bool WasQuiet = true;

        // Eigene Eingaben des Spielers
        public static int MoveDir;
        public static bool InUp, InDown, InJump, InAttack;
        public static float LastAttackPress = -100f, LastJumpPress = -100f, LastMovePress = -100f;

        static Collider2D heroCol;
        static HeroController colOwner;

        public static void Init()
        {
            int m = LayerMask.GetMask("Terrain");
            if (m != 0) TerrainMask = m;
            Log.Info("Terrain-Maske: " + TerrainMask);
            string layers = "";
            for (int i = 0; i < 32; i++)
            {
                string n = LayerMask.LayerToName(i);
                if (!string.IsNullOrEmpty(n)) layers += i + "=" + n + " ";
            }
            Log.Info("Ebenen: " + layers);
        }

        /// <summary>Fußpunkt in diesem Moment (Physiktakt), nicht erst seit dem letzten Bild.</summary>
        public static Vector2 FeetNow
        {
            get { if (heroCol == null) return Feet; Bounds b = heroCol.bounds; return new Vector2(b.center.x, b.min.y); }
        }

        public static void Update()
        {
            HeroController h = Hero;
            HasHero = h != null && h.gameObject != null;
            if (HasHero)
            {
                if (colOwner != h) { colOwner = h; heroCol = h.GetComponent<Collider2D>(); }
                LastCenter = Center;
                if (heroCol != null)
                {
                    Bounds b = heroCol.bounds;
                    Center = b.center;
                    HalfW = b.extents.x;
                    HalfH = b.extents.y;
                    Feet = new Vector2(b.center.x, b.min.y);
                }
                else
                {
                    Center = h.transform.position;
                    Feet = Center - new Vector2(0, HalfH);
                }
                float dt = Time.unscaledDeltaTime;
                if (dt > 0.0001f) SpeedX = (Center.x - LastCenter.x) / dt;
            }
            ReadInput(h);
            ComputeQuiet(h);
        }

        static void ReadInput(HeroController h)
        {
            MoveDir = 0; InUp = InDown = InJump = InAttack = false;
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih == null || ih.inputActions == null) return;
                HeroActions a = ih.inputActions;
                bool l = a.left.IsPressed, r = a.right.IsPressed;
                if (l && !r) MoveDir = -1; else if (r && !l) MoveDir = 1;
                InUp = a.up.IsPressed;
                InDown = a.down.IsPressed;
                InJump = a.jump.IsPressed;
                InAttack = a.attack.IsPressed;
                if (a.attack.WasPressed) LastAttackPress = Now;
                if (a.jump.WasPressed) LastJumpPress = Now;
                if (a.left.WasPressed || a.right.WasPressed) LastMovePress = Now;
            }
            catch { }
        }

        static void ComputeQuiet(HeroController h)
        {
            WasQuiet = Quiet;
            string why = null;
            GameManager gm = GM;
            if (ModMenu.IsOpen) why = "Mod-Menü";
            else if (gm == null) why = "kein Spiel";
            else if (gm.gameState != GameState.PLAYING) why = "Zustand " + gm.gameState;
            else if (gm.isPaused) why = "Pause";
            else if (gm.IsInSceneTransition) why = "Szenenwechsel";
            else if (!HasHero) why = "keine Figur";
            else if (h.cState.transitioning) why = "Übergang";
            else if (h.cState.dead) why = "tot";
            else if (h.cState.hazardRespawning) why = "Zurücksetzen";
            else if (Teleport.Busy) why = "Teleport";
            else if (!h.acceptingInput) why = "Eingabe gesperrt";
            else if (h.controlReqlinquished) why = "Steuerung abgegeben";
            Quiet = why != null;
            if (Quiet && why != QuietReason) Log.V("Ruhe: " + why);
            QuietReason = why ?? "";
        }

        // ---------- Physik ----------

        /// <summary>Strahl gegen Gelände; überspringt Auslöser-Kollider.</summary>
        public static bool Ray(Vector2 origin, Vector2 dir, float len, out RaycastHit2D hit)
        {
            hit = Physics2D.Raycast(origin, dir, len, TerrainMask);
            if (hit.collider == null) return false;
            if (!hit.collider.isTrigger) return true;
            RaycastHit2D[] all = Physics2D.RaycastAll(origin, dir, len, TerrainMask);
            float best = float.MaxValue;
            bool found = false;
            foreach (RaycastHit2D x in all)
            {
                if (x.collider == null || x.collider.isTrigger) continue;
                if (x.distance < best) { best = x.distance; hit = x; found = true; }
            }
            return found;
        }

        public static bool Ray(Vector2 origin, Vector2 dir, float len)
        {
            RaycastHit2D h;
            return Ray(origin, dir, len, out h);
        }

        /// <summary>Freie Sichtlinie (kein Gelände dazwischen).</summary>
        public static bool LineOfSight(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            RaycastHit2D h;
            return !Ray(a, d / len, len, out h);
        }

        /// <summary>Abstand zum Boden unter einem Punkt (oder -1, wenn nichts bis maxDepth).</summary>
        public static float DepthBelow(Vector2 p, float maxDepth)
        {
            RaycastHit2D h;
            if (Ray(p, Vector2.down, maxDepth, out h)) return h.distance;
            return -1f;
        }

        // ---------- Objekte ----------

        public static T[] Find<T>() where T : UObject
        {
            UObject[] arr = UObject.FindObjectsByType(typeof(T), FindObjectsSortMode.None);
            T[] r = new T[arr.Length];
            for (int i = 0; i < arr.Length; i++) r[i] = arr[i] as T;
            return r;
        }

        public static string Path(Transform t)
        {
            if (t == null) return "";
            string p = t.name;
            int guard = 0;
            while (t.parent != null && guard++ < 30) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        /// <summary>Größe des Raums in Metern (Kachelkarte), 0 solange unbekannt.</summary>
        public static Vector2 SceneSize
        {
            get { try { GameManager gm = GM; return gm != null ? new Vector2(gm.sceneWidth, gm.sceneHeight) : Vector2.zero; } catch { return Vector2.zero; } }
        }

        /// <summary>Kasten eines Kolliders, auch wenn er ausgeschaltet ist (dann aus Lage und Größe gerechnet).</summary>
        public static Bounds AreaOf(Collider2D c)
        {
            if (c.enabled && c.gameObject.activeInHierarchy) return c.bounds;
            BoxCollider2D b = c as BoxCollider2D;
            if (b == null) return new Bounds(c.transform.position, new Vector3(1f, 1f, 1f));
            Vector3 m = b.transform.TransformPoint(b.offset), sc = b.transform.lossyScale;
            return new Bounds(new Vector3(m.x, m.y, 0), new Vector3(Mathf.Abs(b.size.x * sc.x), Mathf.Abs(b.size.y * sc.y), 1f));
        }

        public static string PathOf(Collider2D c) { return c != null ? Path(c.transform) : ""; }

        /// <summary>Rutschige Schräge (das Spiel lässt dich dort nicht stehen)?</summary>
        public static bool Slippery(Collider2D c)
        {
            return c != null && !c.name.StartsWith("Chunk") && c.GetComponent<SteepSlope>() != null;
        }

        /// <summary>Rankenplattformen, die noch hängen: Lage oben und Lage nach dem Kappen der Ranke.</summary>
        public static List<Bounds[]> VineSpots()
        {
            List<Bounds[]> r = new List<Bounds[]>();
            try
            {
                foreach (VinePlatform v in Find<VinePlatform>())
                {
                    if (v == null || !v.isActiveAndEnabled || v.activatedSprite == null || v.activatedSprite.activeInHierarchy) continue;
                    Collider2D up = v.collider != null ? v.collider : v.GetComponent<Collider2D>();
                    BoxCollider2D dn = v.activatedSprite.GetComponentInChildren<BoxCollider2D>(true);
                    if (up == null || !up.enabled || dn == null) continue;
                    // ausgeschaltete Kollider haben keine gültigen bounds: aus Lage und Größe rechnen
                    Vector3 c = dn.transform.TransformPoint(dn.offset), sc = dn.transform.lossyScale;
                    Bounds b = new Bounds(new Vector3(c.x, c.y, 0), new Vector3(Mathf.Abs(dn.size.x * sc.x), Mathf.Abs(dn.size.y * sc.y), 1f));
                    r.Add(new Bounds[] { up.bounds, b });
                }
            }
            catch (Exception e) { Log.Err("Ranken: " + e.Message); }
            return r;
        }

        public static Vector2 PosOf(GameObject go)
        {
            Collider2D c = go.GetComponent<Collider2D>();
            if (c != null && c.enabled) return c.bounds.center;
            return go.transform.position;
        }

        // ---------- Reflexion ----------

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly Dictionary<string, FieldInfo> fieldCache = new Dictionary<string, FieldInfo>();

        public static object GetField(object o, string name)
        {
            if (o == null) return null;
            Type t = o.GetType();
            string key = t.FullName + "." + name;
            FieldInfo f;
            if (!fieldCache.TryGetValue(key, out f))
            {
                Type cur = t;
                while (cur != null && f == null) { f = cur.GetField(name, All); cur = cur.BaseType; }
                fieldCache[key] = f;
            }
            return f != null ? f.GetValue(o) : null;
        }

        public static string MapZoneName(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return "";
            try
            {
                MapZone mz = (MapZone)Enum.Parse(typeof(MapZone), zone, true);
                string s = GM != null ? GM.GetFormattedMapZoneString(mz) : null;
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("#")) return Clean(s);
            }
            catch { }
            return Fmt.CleanName(zone.Replace("_", " ").ToLowerInvariant());
        }

        // sicher zerbrechlich; ein "?" vorne heißt: Spielobjekt, aber unsicher
        static readonly string[][] breakWords = {
            new[] { "tute door", "door" }, new[] { "plank", "board" }, new[] { "board", "board" },
            new[] { "collapse", "floor" },
            new[] { "breakable", "wall" }, new[] { "break", "wall" },
            new[] { "door", "?door" }, new[] { "gate", "?gate" },
        };

        /// <summary>Gesprochener Name eines Hindernis-Codes aus BreakableKind (ohne "?").</summary>
        public static string KindName(string code)
        {
            switch ((code ?? "").TrimStart('?'))
            {
                case "door": return Loc.T("Tür", "Door");
                case "board": return Loc.T("Brett", "Board");
                case "floor": return Loc.T("Boden, der einbricht", "Floor that collapses");
                case "wall": return Loc.T("Wand", "Wall");
                case "gate": return Loc.T("Tor", "Gate");
                default: return Loc.T("Hindernis", "Obstacle");
            }
        }

        /// <summary>
        /// Ist dieses Hindernis ein Spielobjekt statt normalem Gelände (Tür, Brett, zerbrechliche Wand)?
        /// Gibt die Art zurück oder null. Normales Gelände sind die Kacheln (Chunk/TileMap).
        /// </summary>
        public static string BreakableKind(Collider2D c)
        {
            if (c == null) return null;
            try
            {
                Transform t = c.transform;
                string own = t.name.ToLowerInvariant();
                if (own.Contains("chunk") || own.Contains("tilemap") || own.Contains("tile map")) return null;
                bool scripted = c.GetComponentInParent<Breakable>() != null || c.GetComponentInParent<BreakableObject>() != null;
                string names = "";
                int guard = 0;
                while (t != null && guard++ < 3)
                {
                    names += " " + t.name.ToLowerInvariant();
                    foreach (PlayMakerFSM f in t.GetComponents<PlayMakerFSM>())
                    {
                        scripted = true;
                        names += " " + (f.FsmName ?? "").ToLowerInvariant();
                    }
                    t = t.parent;
                }
                foreach (string[] w in breakWords)
                    if (names.Contains(w[0])) return w[1];
                if (scripted) return "?obstacle";
            }
            catch { }
            return null;
        }

        public static string Clean(string s)
        {
            return TextUtil.Clean(s);
        }
    }

    public abstract class GameModule
    {
        public string Name;
        /// <summary>Läuft auch in der ersten Sekunde nach einem Szenenwechsel (nur Texte, Menüs, Status).</summary>
        public virtual bool DuringSceneChange { get { return false; } }
        public virtual void Init() { }
        public virtual void Update() { }
        public virtual void OnScene(string scene) { }
    }
}
