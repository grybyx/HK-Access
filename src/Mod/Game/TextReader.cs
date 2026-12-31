using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace HKAccess
{
    public static class TextUtil
    {
        static readonly Regex tags = new Regex("<[^>]*>", RegexOptions.Compiled);
        static readonly Regex spaces = new Regex("\\s+", RegexOptions.Compiled);

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = tags.Replace(s, " ");
            s = spaces.Replace(s, " ");
            return s.Trim();
        }

        /// <summary>Nur Zahlen, Satzzeichen oder ein einzelnes Zeichen: nicht vorlesen.</summary>
        public static bool IsNoise(string s)
        {
            if (s.Length < 2) return true;
            foreach (char c in s) if (char.IsLetter(c)) return false;
            return true;
        }

        public static string Join(List<string> parts)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string p in parts)
            {
                if (p.Length == 0) continue;
                if (sb.Length > 0)
                {
                    char last = sb[sb.Length - 1];
                    sb.Append(last == '.' || last == '!' || last == '?' || last == ':' ? " " : ". ");
                }
                sb.Append(p);
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Sammelt alle sichtbaren Bildschirmtexte (TextMeshPro alt und neu, Unity-UI-Text) und liest neue oder geänderte vor.
    /// Gespräche (DialogueBox) werden seitenweise gelesen. Menüeinträge übernimmt der MenuReader.
    /// </summary>
    public class TextReader : GameModule
    {
        public override bool DuringSceneChange { get { return true; } }
        class Item
        {
            public int Id;
            public string Text, Path;
            public float Y;
            public bool InSelectable, IsPrompt;
        }

        Dictionary<int, string> visible = new Dictionary<int, string>();
        readonly Dictionary<string, float> recent = new Dictionary<string, float>();
        readonly HashSet<int> dialogIds = new HashSet<int>();
        readonly Dictionary<int, string> dialogKeys = new Dictionary<int, string>();
        float nextScan, nextDialog;
        string protoFile;
        float sceneStart;

        public override void Init()
        {
            protoFile = "texte_" + Log.DateTag() + ".txt";
        }

        public override void OnScene(string scene)
        {
            sceneStart = G.Now;
            dialogKeys.Clear();
        }

        public override void Update()
        {
            float now = G.Now;
            if (Keys.Plain(Keys.F2)) ReadScreen();
            if (now >= nextDialog)
            {
                nextDialog = now + 0.1f;
                Dialogs();
            }
            if (now < nextScan) return;
            nextScan = now + 0.2f;
            Scan();
        }

        public void LateUpdate() { }

        // ---------- Sichtbarkeit ----------

        static float GroupAlpha(Transform t)
        {
            float a = 1f;
            int guard = 0;
            while (t != null && guard++ < 40)
            {
                CanvasGroup g = t.GetComponent<CanvasGroup>();
                if (g != null && g.enabled)
                {
                    a *= g.alpha;
                    if (g.ignoreParentGroups) break;
                }
                t = t.parent;
            }
            return a;
        }

        static bool CanvasOn(Component c)
        {
            Canvas cv = c.GetComponentInParent<Canvas>();
            return cv == null || cv.enabled;
        }

        /// <summary>Sichtbar für Sehende: aktiv, nicht durchsichtig, Renderer an.</summary>
        public static bool IsVisible(Component c, Color color, float threshold)
        {
            Behaviour b = c as Behaviour;
            if (b == null || !b.isActiveAndEnabled) return false;
            if (color.a < threshold) return false;
            CanvasRenderer cr = c.GetComponent<CanvasRenderer>();
            if (cr != null)
            {
                if (cr.GetAlpha() < threshold) return false;
                if (!CanvasOn(c)) return false;
            }
            else
            {
                Renderer r = c.GetComponent<Renderer>();
                if (r != null && !r.enabled) return false;
            }
            if (GroupAlpha(c.transform) < threshold) return false;
            return true;
        }

        void Collect(List<Item> list, Component c, string raw, Color color, bool includeSelectables)
        {
            if (c == null || dialogIds.Contains(c.GetInstanceID())) return;
            if (!IsVisible(c, color, 0.35f)) return;
            string t = TextUtil.Clean(raw);
            if (TextUtil.IsNoise(t)) return;
            bool inSel = c.GetComponentInParent<Selectable>() != null;
            if (inSel && !includeSelectables) return;
            Item it = new Item();
            it.Id = c.GetInstanceID();
            it.Text = t;
            it.Y = c.transform.position.y;
            it.InSelectable = inSel;
            it.Path = G.Path(c.transform);
            it.IsPrompt = it.Path.IndexOf("Arrow Prompt", StringComparison.OrdinalIgnoreCase) >= 0
                || (it.Path.IndexOf("Prompt", StringComparison.OrdinalIgnoreCase) >= 0 && it.Path.IndexOf("HudCamera/Prompts", StringComparison.OrdinalIgnoreCase) < 0);
            list.Add(it);
        }

        List<Item> Gather(bool includeSelectables)
        {
            List<Item> list = new List<Item>();
            foreach (TMProOld.TMP_Text t in G.Find<TMProOld.TMP_Text>())
                if (t != null) Collect(list, t, t.text, t.color, includeSelectables);
            foreach (TMPro.TMP_Text t in G.Find<TMPro.TMP_Text>())
                if (t != null) Collect(list, t, t.text, t.color, includeSelectables);
            foreach (Text t in G.Find<Text>())
                if (t != null) Collect(list, t, t.text, t.color, includeSelectables);
            return list;
        }

        static bool Excluded(Item it)
        {
            string p = it.Path, t = it.Text;
            // Platzhalter ohne Übersetzung ("!You've acquired a MAP"), blitzen beim Laden eines Spielstands kurz auf
            if (t.StartsWith("!")) return true;
            if (p.IndexOf("Geo Counter", StringComparison.OrdinalIgnoreCase) >= 0
                || p.EndsWith("/PRESS")
                || p.IndexOf("Version", StringComparison.OrdinalIgnoreCase) >= 0 && p.IndexOf("Menu", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            // Rauschen: Rechts- und Copyright-Texte
            if (t.IndexOf("©") >= 0 || t.IndexOf("Copyright", StringComparison.OrdinalIgnoreCase) >= 0
                || t.IndexOf("All rights reserved", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("Alle Rechte", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        // Zähler erkennen: mehr als 4 Änderungen in 3 Sekunden -> 10 Sekunden stumm
        readonly Dictionary<int, List<float>> changes = new Dictionary<int, List<float>>();
        readonly Dictionary<int, float> mutedUntil = new Dictionary<int, float>();

        bool IsCounter(int id, float now)
        {
            float until;
            if (mutedUntil.TryGetValue(id, out until) && now < until) return true;
            List<float> l;
            if (!changes.TryGetValue(id, out l)) { l = new List<float>(); changes[id] = l; }
            l.Add(now);
            l.RemoveAll(delegate (float x) { return now - x > 3f; });
            if (l.Count > 4)
            {
                mutedUntil[id] = now + 10f;
                Log.V("Zähler erkannt, stumm: " + id);
                return true;
            }
            return false;
        }

        /// <summary>Vom MenuReader: eben angesagte Auswahl, damit neue Texte sie nicht wiederholen (2,5 Sekunden).</summary>
        public static string LastSelLabel = "";
        public static float LastSelTime = -100f;

        /// <summary>Vom MenuReader: Fenstertitel schon gesagt.</summary>
        public void MarkSpoken(string text)
        {
            if (!string.IsNullOrEmpty(text)) recent[text] = G.Now;
        }

        void Scan()
        {
            if (!Settings.On(Settings.ReadTexts) && !Settings.On(Settings.PromptHints)) { visible.Clear(); return; }
            List<Item> items = Gather(false);
            Dictionary<int, string> next = new Dictionary<int, string>();
            List<Item> fresh = new List<Item>();
            float now = G.Now;
            foreach (Item it in items)
            {
                next[it.Id] = it.Text;
                string old;
                if (visible.TryGetValue(it.Id, out old) && old == it.Text) continue;
                if (Excluded(it)) continue;
                if (old != null && IsCounter(it.Id, now)) continue;
                float last;
                if (recent.TryGetValue(it.Text, out last) && now - last < 4f) continue;
                if (now - LastSelTime < 2.5f && LastSelLabel.Length > 0 && (LastSelLabel.StartsWith(it.Text) || it.Text.StartsWith(LastSelLabel))) continue;
                fresh.Add(it);
            }
            visible = next;
            if (fresh.Count == 0) return;
            fresh.Sort(delegate (Item a, Item b) { return b.Y.CompareTo(a.Y); });

            List<string> gameParts = new List<string>();
            List<string> modParts = new List<string>();
            List<string> reminder = new List<string>();
            HashSet<string> batch = new HashSet<string>();
            bool prompt = false;
            // Gebietstitel besteht aus Teilen (Super, Main, Sub): als ein Satz sagen ("Vergessene Wegkreuzung", "Mistmund: Die schwindende Stadt")
            string titleSuper = "", titleMain = "", titleSub = "";
            bool tapAndHold = false, hasTap = false, hasHold = false;
            foreach (Item it in fresh)
            {
                if (it.Path.IndexOf("Control Reminder", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (it.Path.EndsWith("Txt Tap")) hasTap = true;
                if (it.Path.EndsWith("Txt Hold")) hasHold = true;
            }
            tapAndHold = hasTap && hasHold;
            bool justLoaded = now - Mod.SceneChangedAt < 2.5f;
            foreach (Item it in fresh)
            {
                recent[it.Text] = now;
                if (!batch.Add(it.Text)) continue; // z. B. Text und sein Schatten
                Log.Proto(protoFile, it.Text + "    [" + it.Path + "]");
                if (it.Path.IndexOf("Control Reminder", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // beim Laden blitzen alle Tipp-Teile gleichzeitig auf (Tap, Hold, Focus): kein echter Tipp
                    if (justLoaded || tapAndHold) continue;
                    if (Settings.On(Settings.PromptHints)) reminder.Add(it.Text);
                    continue;
                }
                if (it.Path.IndexOf("Area Title", StringComparison.OrdinalIgnoreCase) >= 0 && Settings.On(Settings.ReadTexts))
                {
                    if (it.Path.EndsWith("Super")) titleSuper = it.Text;
                    else if (it.Path.EndsWith("Sub")) titleSub = it.Text;
                    else if (titleMain == "") titleMain = it.Text;
                    else titleMain += " " + it.Text;
                    continue;
                }
                if (it.IsPrompt)
                {
                    if (!Settings.On(Settings.PromptHints)) continue;
                    gameParts.Add(it.Text);
                    modParts.Add(Loc.T("nach oben drücken", "press up"));
                    prompt = true;
                }
                else if (Settings.On(Settings.ReadTexts)) gameParts.Add(it.Text);
            }
            string title = (titleSuper + " " + titleMain).Trim();
            if (titleSub != "") title = title.Length > 0 ? title + ": " + titleSub : titleSub;
            if (title.Length > 0) gameParts.Insert(0, title);
            if (prompt) Sfx.Prompt(0);
            if (gameParts.Count > 0 || modParts.Count > 0)
            {
                if (modParts.Count > 0 && (Lang.Game & 0x3FF) != (Lang.Mod & 0x3FF))
                {
                    Speech.SayGame(TextUtil.Join(gameParts), false);
                    Speech.Queue(TextUtil.Join(modParts));
                }
                else
                {
                    // deutsches Spiel: Hinweis direkt hinter den Text ("Zuhören: nach oben drücken")
                    string t = TextUtil.Join(gameParts);
                    if (modParts.Count > 0) t += ": " + modParts[0];
                    Speech.SayGame(t, false);
                }
            }
            if (reminder.Count > 0)
            {
                string r = string.Join(" ", reminder.ToArray());
                string key = ButtonNames.ForWords(r);
                Speech.SayMixed(r, Loc.T("Tipp", "Tip") + (key.Length > 0 ? Loc.T(", Taste ", ", button ") + key : ""), false);
            }
            if (recent.Count > 400) recent.Clear();
        }

        /// <summary>F2: alle sichtbaren Texte vorlesen, von oben nach unten.</summary>
        public void ReadScreen()
        {
            List<Item> items = Gather(true);
            items.Sort(delegate (Item a, Item b) { return b.Y.CompareTo(a.Y); });
            List<string> parts = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            foreach (Item it in items)
                if (seen.Add(it.Text)) parts.Add(it.Text);
            string d = DialogText();
            if (d.Length > 0) parts.Insert(0, d);
            if (parts.Count > 0) Speech.SayGame(TextUtil.Join(parts), true);
            else Speech.Say(Loc.T("Kein Text sichtbar.", "No text visible."));
        }

        // ---------- Gespräche ----------

        string lastDialogText = "";
        float lastDialogTime = -100f;

        void Dialogs()
        {
            dialogIds.Clear();
            DialogueBox[] boxes = G.Find<DialogueBox>();
            foreach (DialogueBox box in boxes)
            {
                if (box == null) continue;
                TMProOld.TMP_Text tm = G.GetField(box, "textMesh") as TMProOld.TMP_Text;
                if (tm == null) continue;
                dialogIds.Add(tm.GetInstanceID());
                object hid = G.GetField(box, "hidden");
                bool hidden = hid is bool && (bool)hid;
                int id = box.GetInstanceID();
                if (hidden || !box.isActiveAndEnabled || !tm.isActiveAndEnabled)
                {
                    dialogKeys.Remove(id);
                    continue;
                }
                string key = box.currentConversation + "#" + tm.pageToDisplay;
                string old;
                if (dialogKeys.TryGetValue(id, out old) && old == key) continue;
                string page = PageText(tm);
                if (page.Length == 0) continue; // Seite noch nicht aufgebaut, beim nächsten Mal
                dialogKeys[id] = key;
                // gleiche Seite in einem zweiten Gesprächsfenster im selben Moment: nicht doppelt sagen.
                // Später dasselbe noch einmal betrachten soll aber wieder vorgelesen werden (0.4.3: nur beim ersten Mal)
                if (page == lastDialogText && old == null && Time.realtimeSinceStartup - lastDialogTime < 1.5f) continue;
                lastDialogText = page;
                lastDialogTime = Time.realtimeSinceStartup;
                Log.Proto(protoFile, "Gespräch " + box.currentConversation + " Seite " + tm.pageToDisplay + ": " + page);
                if (Settings.On(Settings.ReadDialogs)) Speech.SayGame(page, true);
            }
        }

        /// <summary>Text der gerade sichtbaren Seite aus den Zeichendaten von TextMeshPro.</summary>
        public static string PageText(TMProOld.TMP_Text tm)
        {
            try
            {
                TMProOld.TMP_TextInfo info = tm.textInfo;
                if (info == null || info.characterInfo == null || info.characterCount == 0) return "";
                int first = 0, last = info.characterCount - 1;
                int p = tm.pageToDisplay - 1;
                if (info.pageCount > 1 && info.pageInfo != null && p >= 0 && p < info.pageInfo.Length)
                {
                    first = info.pageInfo[p].firstCharacterIndex;
                    last = info.pageInfo[p].lastCharacterIndex;
                }
                if (first < 0 || last < first) return "";
                last = Math.Min(last, Math.Min(info.characterCount, info.characterInfo.Length) - 1);
                StringBuilder sb = new StringBuilder();
                for (int i = first; i <= last; i++) sb.Append(info.characterInfo[i].character);
                return TextUtil.Clean(sb.ToString());
            }
            catch { return ""; }
        }

        string DialogText()
        {
            foreach (DialogueBox box in G.Find<DialogueBox>())
            {
                if (box == null || !box.isActiveAndEnabled) continue;
                object hid = G.GetField(box, "hidden");
                if (hid is bool && (bool)hid) continue;
                TMProOld.TMP_Text tm = G.GetField(box, "textMesh") as TMProOld.TMP_Text;
                if (tm != null) { string s = PageText(tm); if (s.Length > 0) return s; }
            }
            return "";
        }
    }

    /// <summary>Liest die Auswahl in den Menüs des Spiels mit Wert und Position.</summary>
    public class MenuReader : GameModule
    {
        public override bool DuringSceneChange { get { return true; } }
        GameObject lastSel;
        string lastValue = "";

        public override void Update()
        {
            if (Keys.Plain(Keys.F3)) { if (lastSel != null) SpeakSel(lastSel); else Speech.Say(Loc.T("Keine Auswahl.", "Nothing selected.")); }
            if (Keys.Plain(Keys.F4)) { Speech.Say(ButtonNames.Overview()); }
            if (!Settings.On(Settings.ReadMenus)) { lastSel = null; return; }
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            GameObject sel = es != null ? es.currentSelectedGameObject : null;
            if (sel == null || !sel.activeInHierarchy || !SelVisible(sel))
            {
                lastSel = null;
                return;
            }
            if (sel != lastSel)
            {
                lastSel = sel;
                lastValue = Value(sel);
                SpeakSel(sel);
                return;
            }
            string v = Value(sel);
            if (v != lastValue)
            {
                lastValue = v;
                if (v.Length > 0) Speech.SayGame(v, true);
            }
        }

        static bool SelVisible(GameObject sel)
        {
            Transform t = sel.transform;
            float a = 1f;
            int guard = 0;
            while (t != null && guard++ < 40)
            {
                CanvasGroup g = t.GetComponent<CanvasGroup>();
                if (g != null && g.enabled) { a *= g.alpha; if (g.ignoreParentGroups) break; }
                t = t.parent;
            }
            return a > 0.2f;
        }

        static List<string> Texts(GameObject sel)
        {
            List<string> r = new List<string>();
            foreach (Component c in sel.GetComponentsInChildren<Component>(false))
            {
                string raw = null;
                Color col = Color.white;
                TMProOld.TMP_Text a = c as TMProOld.TMP_Text;
                TMPro.TMP_Text b = c as TMPro.TMP_Text;
                Text u = c as Text;
                if (a != null) { raw = a.text; col = a.color; }
                else if (b != null) { raw = b.text; col = b.color; }
                else if (u != null) { raw = u.text; col = u.color; }
                else continue;
                Behaviour bh = c as Behaviour;
                if (bh == null || !bh.isActiveAndEnabled || col.a < 0.05f) continue;
                // ausgeblendete Teile (z. B. "Neues Spiel" bei belegtem Spielstand) überspringen
                float ga = 1f;
                Transform t = c.transform;
                while (t != null)
                {
                    CanvasGroup g = t.GetComponent<CanvasGroup>();
                    if (g != null && g.enabled) ga *= g.alpha;
                    if (t == sel.transform) break;
                    t = t.parent;
                }
                if (ga < 0.2f) continue;
                string s = TextUtil.Clean(raw);
                if (s.Length == 0 || r.Contains(s)) continue;
                r.Add(s);
            }
            return r;
        }

        static string Value(GameObject sel)
        {
            MenuOptionHorizontal opt = sel.GetComponent<MenuOptionHorizontal>();
            if (opt != null && opt.optionText != null) return TextUtil.Clean(opt.optionText.text);
            Slider sl = sel.GetComponent<Slider>();
            if (sl == null) sl = sel.GetComponentInChildren<Slider>();
            if (sl != null) return ((int)Math.Round(sl.value)).ToString();
            Toggle tg = sel.GetComponent<Toggle>();
            if (tg != null) return tg.isOn ? Loc.T("an", "on") : Loc.T("aus", "off");
            return "";
        }

        static MenuScreen lastScreen;

        /// <summary>Titel des Menü-Fensters (Kind "Title" mit Text), wenn das Fenster neu ist.</summary>
        static string ScreenTitle(GameObject sel)
        {
            MenuScreen ms = sel.GetComponentInParent<MenuScreen>();
            if (ms == null || ms == lastScreen) { lastScreen = ms; return ""; }
            lastScreen = ms;
            foreach (Component c in ms.GetComponentsInChildren<Component>(false))
            {
                if (c == null || c.gameObject.name != "Title") continue;
                string raw = null;
                TMProOld.TMP_Text a = c as TMProOld.TMP_Text;
                TMPro.TMP_Text b = c as TMPro.TMP_Text;
                Text u = c as Text;
                if (a != null) raw = a.text; else if (b != null) raw = b.text; else if (u != null) raw = u.text;
                if (raw == null) continue;
                string t = TextUtil.Clean(raw);
                if (t.Length > 0) return t;
            }
            return "";
        }

        static void SpeakSel(GameObject sel)
        {
            string pos = Position(sel);
            Selectable s = sel.GetComponent<Selectable>();
            if (s != null && !s.interactable) pos = pos.Length > 0 ? Loc.T("nicht verfügbar, ", "unavailable, ") + pos : Loc.T("nicht verfügbar", "unavailable");
            string label = Label(sel);
            string title = "";
            try { title = ScreenTitle(sel); } catch { }
            if (title.Length > 0 && Mod.Texts != null) Mod.Texts.MarkSpoken(title);
            TextReader.LastSelLabel = label;
            TextReader.LastSelTime = G.Now;
            Speech.SayMixed(title.Length > 0 ? title + ". " + label : label, pos, true);
        }

        public static string Describe(GameObject sel)
        {
            string pos = Position(sel);
            string d = Label(sel);
            return pos.Length > 0 ? d + ". " + pos : d;
        }

        /// <summary>Beschriftung und Wert der Auswahl, so wie das Spiel sie zeigt.</summary>
        static string Label(GameObject sel)
        {
            List<string> parts = Texts(sel);
            string v = Value(sel);
            Slider sl = sel.GetComponent<Slider>();
            if (sl == null) sl = sel.GetComponentInChildren<Slider>();
            if (sl != null && !parts.Contains(v)) parts.Add(v);
            Toggle tg = sel.GetComponent<Toggle>();
            if (tg != null) parts.Add(v);
            if (parts.Count == 0) parts.Add(Fmt.CleanName(sel.name));
            return string.Join(", ", parts.ToArray());
        }

        static string Position(GameObject sel)
        {
            Transform parent = sel.transform.parent;
            if (parent == null) return "";
            int n = 0, idx = -1;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (!c.gameObject.activeInHierarchy) continue;
                Selectable s = c.GetComponent<Selectable>();
                if (s == null) continue;
                if (c.gameObject == sel) idx = n;
                n++;
            }
            if (n < 2 || idx < 0) return "";
            return (idx + 1) + Loc.T(" von ", " of ") + n;
        }
    }
}
