// Übernommen aus RCGAccess 0.6.0 (gleicher Autor), angepasst an HKAccess.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace HKAccess
{
    /// <summary>Szenenbeschreibung im Mod-Menue: Schalter, Einrichtung und die Abfragen vor dem Download.</summary>
    public static partial class ModMenu
    {
        /// <summary>Ebene, auf der die Abfragen begannen; dorthin geht es am Ende zurueck.</summary>
        private static int _flowDepth;

        /// <summary>Vom Hilfsprozess gemeldeter Zustand gilt auch, wenn das Menue danach verworfen wird.</summary>
        public static void SetSceneEnabled(bool on)
        {
            Settings.SceneEnabled = on;
            if (IsOpen && snapshot != null) { snapshot["SceneEnabled"] = on ? "1" : "0"; Settings.Save(); }
            else Settings.Save();
        }

        static Entry sceneState;

        private static void BuildScene()
        {
            sceneState = St(L.T("Szenenbeschreibung auf Abruf", "On Demand Scene Description"),
                L.T("Auf Tastendruck hält das Spiel an, und eine KI auf deinem PC beschreibt das Bild. Mit einer beliebigen Taste geht es weiter. Es geht kein Bild ins Internet, und es kostet nichts. Beim ersten Einschalten wählst du ein KI-Modell, das einmal heruntergeladen wird; alle Mods benutzen es gemeinsam.",
                    "At the press of a key the game pauses and an AI on your PC describes the picture. Any key continues. No picture is sent to the internet, and it costs nothing. When you first turn it on, you choose an AI model that is downloaded once; all mods share it."),
                SceneState, SceneToggle);
            main.Add(sceneState);
            Entry m = Sub("Szenenbeschreibung einrichten", "Set up scene description", "KI-Modell, Tasten, Testbild, Updates, Lizenz, Speicherort und Löschen.", "AI model, keys, test picture, updates, license, storage location and deleting.");
            m.Children.Add(St(L.T("KI-Modell", "AI model"),
                L.T("Wechselt das Modell. Fehlt das andere noch, folgen Abfrage, Lizenz und Download; bis dahin bleibt das bisherige aktiv. Die Wahl gilt für alle Mods.",
                    "Changes the model. If the other one is not there yet, a question, the license and the download follow; until then the previous one stays active. The choice applies to all mods."),
                delegate { SceneAI.Model x = SceneAI.Find(SceneAI.Selected); return x == null || !SceneAI.Ready ? L.T("keins installiert", "none installed") : x.Name; },
                delegate { if (SceneAI.Installing) AskCancel(); else FromHere(delegate { ChooseModel(); }); }));
            m.Children.Add(Act(L.T("Testbild beschreiben", "Describe the test picture"),
                L.T("Lässt die KI ein einfaches Testbild beschreiben: links ein roter Kreis, rechts ein blaues Quadrat, weißer Hintergrund. So hörst du, ob sie funktioniert und wie lange sie braucht.",
                    "Lets the AI describe a simple test picture: a red circle on the left, a blue square on the right, white background. That way you hear whether it works and how long it takes."),
                delegate { Speech.Say(L.T("Einen Moment.", "One moment."), true); SceneAI.TestImage(); }));
            m.Children.Add(Settings.ScenePadEntry);
            m.Children.Add(Settings.SceneKeyEntry);
            m.Children.Add(Act(L.T("Nach neuer Modellfassung suchen", "Check for a new model version"),
                L.T("Sieht sofort im Modell-Katalog auf GitHub nach: github.com/grybyx/SceneAI. Geladen wird nichts, ohne dich zu fragen.", "Looks in the model catalog on GitHub right away: github.com/grybyx/SceneAI. Nothing is downloaded without asking you."),
                delegate { Speech.Say(L.T("Ich sehe nach.", "Checking."), true); SceneAI.CheckNow(); }));
            m.Children.Add(Settings.SceneAutoUpdateEntry);
            m.Children.Add(Act(L.T("Lizenz lesen", "Read the license"),
                L.T("Lizenz des gewählten Modells vorlesen oder im Browser öffnen.", "Have the license of the selected model read aloud or open it in the browser."),
                delegate { FromHere(ShowLicense); }));
            m.Children.Add(Act(L.T("Speicherort und Größe ansagen", "Announce storage location and size"),
                L.T("Sagt, wo die KI-Dateien liegen und wie viel Platz sie brauchen.", "Tells where the AI files are and how much space they take."),
                delegate
                {
                    SceneAI.Refresh(delegate
                    {
                        Speech.Say(L.F("Ordner: {0}. Belegt: {1}. Frei auf dem Laufwerk: {2}.", "Folder: {0}. Used: {1}. Free on the drive: {2}.", SceneAI.Root, SceneAI.Size(SceneAI.Used), SceneAI.Size(SceneAI.Free)), true);
                    });
                }));
            m.Children.Add(Act(L.T("Alte Modellfassungen löschen", "Delete old model versions"),
                L.T("Löscht Fassungen, die durch eine neuere ersetzt sind. Das aktive Modell bleibt.", "Deletes versions that have been replaced by a newer one. The active model stays."),
                delegate { FromHere(AskDeleteOld); }));
            m.Children.Add(Act(L.T("KI-Dateien löschen", "Delete the AI files"),
                L.T("Löscht das KI-Programm und alle Modelle nach einer Rückfrage. Das betrifft alle Mods.", "Deletes the AI program and all models after asking. This affects all mods."),
                delegate { FromHere(AskDeleteAll); }));
            main.Add(m);
        }

        private static string SceneState()
        {
            if (SceneAI.Installing) return L.F("Download läuft, {0} Prozent", "downloading, {0} percent", SceneAI.Percent);
            return Settings.SceneEnabled ? L.T("an", "on") : L.T("aus", "off");
        }

        // ------------------------------------------------------------------ Abfragen

        /// <summary>Stand vom Hilfsprozess holen und dann von der aktuellen Ebene aus weitermachen.</summary>
        private static void FromHere(System.Action next)
        {
            SceneAI.Refresh(delegate
            {
                if (!IsOpen) return;
                _flowDepth = dialogs.Count;
                next();
            });
        }

        /// <summary>Abfragen liegen als eigene Ebenen über dem Menü; Rücktaste geht eine Ebene zurück.</summary>
        class Level { public List<Entry> Items; public int Index; public Entry Sub; public string Title; }
        static readonly List<Level> dialogs = new List<Level>();
        static string dialogTitle;

        private static void Dialog(string title, string intro, bool interrupt, List<Entry> list)
        {
            Level l = new Level(); l.Items = items; l.Index = index; l.Sub = currentSub; l.Title = dialogTitle;
            dialogs.Add(l);
            items = list;
            index = 0;
            dialogTitle = title;
            pendingTone = null;
            Speech.Say(intro, interrupt);
            Speech.Queue(Describe(items[0]));
        }

        static void PopDialog()
        {
            Level l = dialogs[dialogs.Count - 1];
            dialogs.RemoveAt(dialogs.Count - 1);
            items = l.Items; index = l.Index; currentSub = l.Sub; dialogTitle = l.Title;
        }

        private static void EndFlow(string text)
        {
            while (dialogs.Count > _flowDepth && dialogs.Count > 0) PopDialog();
            if (!string.IsNullOrEmpty(text)) Speech.Say(text, true);
            Speech.Say(Describe(items[index]), string.IsNullOrEmpty(text));
        }

        private static Entry St(string name, string help, System.Func<string> value, System.Action act)
        {
            Entry e = Action(name, help ?? "", act);
            e.State = value;
            return e;
        }

        static Entry BackEntry() { return Act(L.T("Zurück", "Back"), null, delegate { EndFlow(string.Empty); }); }

        private static Entry Act(string name, string help, System.Action a) { return Action(name, help ?? "", a); }

        private static string Yes { get { return L.T("Ja", "Yes"); } }
        private static string No { get { return L.T("Nein", "No"); } }

        private static void SceneToggle()
        {
            if (SceneAI.Installing) { AskCancel(); return; }
            if (Settings.SceneEnabled)
            {
                Settings.SceneEnabled = false;
                Speech.Say(L.T("Szenenbeschreibung auf Abruf: aus", "On Demand Scene Description: off"), true);
                return;
            }
            FromHere(delegate
            {
                if (SceneAI.Ready)
                {
                    Settings.SceneEnabled = true;
                    Speech.Say(L.T("An. Die KI ist schon installiert und wird mitbenutzt. ", "On. The AI is already installed and will be shared. ") + SceneAI.KeyText(), true);
                }
                else ChooseModel();
            });
        }

        private static void AskCancel()
        {
            _flowDepth = dialogs.Count;
            List<Entry> l = new List<Entry>();
            l.Add(Act(L.T("Weiter laden", "Keep downloading"), null, delegate { EndFlow(L.T("Der Download läuft weiter.", "The download continues.")); }));
            l.Add(Act(L.T("Download abbrechen", "Cancel the download"), L.T("Schon geladene Teile bleiben liegen, beim nächsten Mal geht es dort weiter.", "Parts already downloaded are kept; next time it continues from there."),
                delegate { SceneAI.Send("cancel"); EndFlow(string.Empty); }));
            Dialog(L.T("Download", "Download"), L.F("Der Download läuft, {0} Prozent. Abbrechen?", "The download is running, {0} percent. Cancel it?", SceneAI.Percent), true, l);
        }

        private static void ChooseModel()
        {
            List<Entry> l = new List<Entry>();
            foreach (SceneAI.Model model in SceneAI.Models)
            {
                SceneAI.Model m = model;
                string name = m.Desc.TrimEnd('.');
                if (m.Installed) name += SceneAI.Ready && m.Id == SceneAI.Selected ? L.T(", schon installiert, aktiv", ", already installed, active") : L.T(", schon installiert", ", already installed");
                l.Add(Act(name, L.F("Quelle: {0}. Braucht beim Beschreiben etwa {1} Arbeitsspeicher. Lizenz: {2}.", "Source: {0}. Needs about {1} of memory while describing. License: {2}.",
                    m.Source, SceneAI.Size(m.MemoryMb * 1000000L), m.License), delegate { Pick(m); }));
            }
            l.Add(Act(L.T("Abbrechen", "Cancel"), null, delegate { EndFlow(L.T("Abgebrochen.", "Cancelled.")); }));
            Dialog(L.T("KI-Modell wählen", "Choose the AI model"), L.T("Welches KI-Modell soll das Bild beschreiben?", "Which AI model should describe the picture?"), true, l);
        }

        private static void Pick(SceneAI.Model m)
        {
            if (m.Installed && m.Accepted) { UseInstalled(m); return; }
            if (m.Installed) { AskLicense(m); return; }
            long need = m.Missing + 400000000L;
            if (SceneAI.Empty && SceneAI.Free >= 0 && SceneAI.Free < Math.Max(need, 5000000000L))
            {
                SceneAI.RequestDrives(Math.Max(need, 5000000000L), delegate(string[] drives) { if (IsOpen) ChooseDrive(m, need, drives); });
                return;
            }
            if (SceneAI.Free >= 0 && SceneAI.Free < need)
            {
                EndFlow(L.F("Nicht genug Platz. Gebraucht werden {0}, frei sind {1}.", "Not enough space. {0} are needed, {1} are free.", SceneAI.Size(need), SceneAI.Size(SceneAI.Free)));
                return;
            }
            Confirm(m);
        }

        private static void UseInstalled(SceneAI.Model m)
        {
            SceneAI.Send("select|" + m.Id);
            SceneAI.Refresh(delegate
            {
                if (!IsOpen) return;
                if (!SceneAI.Ready || SceneAI.Selected != m.Id) { EndFlow(L.T("Das Modell ließ sich nicht wählen.", "The model could not be selected.")); return; }
                Settings.SceneEnabled = true;
                EndFlow(L.F("{0} ist aktiv. Die KI ist schon installiert und wird mitbenutzt.", "{0} is active. The AI is already installed and will be shared.", m.Name));
            });
        }

        private static void ChooseDrive(SceneAI.Model m, long need, string[] drives)
        {
            List<Entry> l = new List<Entry>();
            foreach (string entry in drives)
            {
                int semi = entry.LastIndexOf(';');
                if (semi <= 0) continue;
                string name = entry.Substring(0, semi);
                long mb;
                long.TryParse(entry.Substring(semi + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out mb);
                if (SceneAI.Root.StartsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
                l.Add(Act(L.F("Laufwerk {0}, {1} frei", "Drive {0}, {1} free", name.TrimEnd('\\'), SceneAI.Size(mb * 1048576L)),
                    L.T("Legt die KI-Dateien für alle Mods auf diesem Laufwerk ab, im Ordner Grybyx, SceneAI.", "Stores the AI files for all mods on this drive, in the folder Grybyx, SceneAI."),
                    delegate
                    {
                        SceneAI.Send("drive|" + name);
                        SceneAI.Refresh(delegate { if (IsOpen) Confirm(SceneAI.Find(m.Id) ?? m); });
                    }));
            }
            bool fits = SceneAI.Free >= need;
            if (l.Count == 0 && !fits)
            {
                EndFlow(L.F("Nicht genug Platz. Gebraucht werden {0}, frei sind {1}, und kein anderes Laufwerk hat genug.", "Not enough space. {0} are needed, {1} are free, and no other drive has enough.", SceneAI.Size(need), SceneAI.Size(SceneAI.Free)));
                return;
            }
            if (l.Count == 0) { Confirm(m); return; }
            if (fits) l.Add(Act(L.F("Trotzdem den üblichen Ort nehmen, {0} frei", "Use the usual place anyway, {0} free", SceneAI.Size(SceneAI.Free)), SceneAI.Root, delegate { Confirm(m); }));
            l.Add(Act(L.T("Abbrechen", "Cancel"), null, delegate { EndFlow(L.T("Abgebrochen.", "Cancelled.")); }));
            Dialog(L.T("Laufwerk wählen", "Choose a drive"), L.F("Am üblichen Ort sind nur {0} frei. Wohin sollen die KI-Dateien?", "Only {0} are free in the usual place. Where should the AI files go?", SceneAI.Size(SceneAI.Free)), true, l);
        }

        private static void Confirm(SceneAI.Model m)
        {
            List<Entry> l = new List<Entry>();
            l.Add(Act(Yes, null, delegate { if (m.Accepted) StartInstall(m); else AskLicense(m); }));
            l.Add(Act(No, null, delegate { EndFlow(L.T("Nichts geladen.", "Nothing downloaded.")); }));
            Dialog(L.T("Herunterladen", "Download"), L.F("{0} mit dem KI-Programm llama.cpp herunterladen? Noch zu laden: {1}, von huggingface.co und github.com, in den Ordner {2}. Dort sind {3} frei.",
                "Download {0} with the AI program llama.cpp? Still to download: {1}, from huggingface.co and github.com, into the folder {2}. {3} are free there.",
                m.Name, SceneAI.Size(m.Missing), SceneAI.Root, SceneAI.Size(SceneAI.Free)), true, l);
        }

        private static void AddLicenseReaders(List<Entry> l, SceneAI.Model m)
        {
            l.Add(Act(L.T("Lizenz vorlesen", "Read the license aloud"), L.T("Liest den vollständigen englischen Lizenztext vor. Strg stoppt.", "Reads the full license text. Control stops."), delegate
            {
                Speech.Say(L.T("Ich hole den Lizenztext.", "Getting the license text."), true);
                SceneAI.RequestLicense(m.Id, delegate(string text) { if (IsOpen) Speech.ReadEnglish(text); });
            }));
            l.Add(Act(L.T("Lizenz im Browser öffnen", "Open the license in the browser"), null, delegate { OpenUrl(m.LicenseUrl, L.T("die Lizenz", "the license")); }));
        }

        private static void AskLicense(SceneAI.Model m)
        {
            List<Entry> l = new List<Entry>();
            AddLicenseReaders(l, m);
            l.Add(Act(L.T("Annehmen", "Accept"), L.T("Nimmt die Lizenz für alle Mods an und macht weiter.", "Accepts the license for all mods and continues."), delegate
            {
                SceneAI.Send("accept|" + m.Id);
                m.Accepted = true;
                if (m.Installed && SceneAI.UpdateId != m.Id) UseInstalled(m);
                else StartInstall(m);
            }));
            l.Add(Act(L.T("Ablehnen", "Decline"), null, delegate { EndFlow(L.T("Lizenz abgelehnt, nichts geladen.", "License declined, nothing downloaded.")); }));
            Dialog(L.T("Lizenz", "License"), L.F("Lizenz von {0}: {1}. {2}", "License of {0}: {1}. {2}", m.Name, m.License, m.LicenseSummary), true, l);
        }

        private static void StartInstall(SceneAI.Model m)
        {
            SceneAI.Install(m.Id);
            EndFlow(L.T("Der Download läuft. Du kannst das Menü schließen und spielen; der Mod meldet sich alle 25 Prozent und wenn alles bereit ist.",
                "The download is running. You can close the menu and play; the mod reports every 25 percent and when everything is ready."));
        }

        private static void ShowLicense()
        {
            SceneAI.Model m = SceneAI.Find(SceneAI.Selected);
            List<Entry> l = new List<Entry>();
            if (m != null) AddLicenseReaders(l, m);
            else
                foreach (SceneAI.Model x in SceneAI.Models)
                {
                    SceneAI.Model y = x;
                    l.Add(Act(L.F("Lizenz von {0} im Browser öffnen", "Open the license of {0} in the browser", y.Name), y.LicenseSummary, delegate { OpenUrl(y.LicenseUrl, L.T("die Lizenz", "the license")); }));
                }
            l.Add(BackEntry());
            Dialog(L.T("Lizenz", "License"), m == null ? L.T("Es ist noch kein Modell gewählt.", "No model has been selected yet.") : L.F("Lizenz von {0}: {1}. {2}", "License of {0}: {1}. {2}", m.Name, m.License, m.LicenseSummary), true, l);
        }

        private static void AskDeleteOld()
        {
            if (SceneAI.OldSize <= 0) { Speech.Say(L.T("Es gibt keine alten Fassungen.", "There are no old versions."), true); return; }
            List<Entry> l = new List<Entry>();
            l.Add(Act(No, null, delegate { EndFlow(L.T("Nichts gelöscht.", "Nothing deleted.")); }));
            l.Add(Act(Yes, null, delegate { SceneAI.Send("deleteold"); EndFlow(string.Empty); }));
            Dialog(L.T("Löschen", "Delete"), L.F("Alte Modellfassungen löschen, {0}? Das betrifft alle Mods und lässt sich nicht rückgängig machen.", "Delete old model versions, {0}? This affects all mods and cannot be undone.", SceneAI.Size(SceneAI.OldSize)), true, l);
        }

        private static void AskDeleteAll()
        {
            if (SceneAI.Installing) { Speech.Say(L.T("Es läuft gerade ein Download. Bitte erst abbrechen.", "A download is running. Please cancel it first."), true); return; }
            if (SceneAI.Used <= 0) { Speech.Say(L.T("Es sind keine KI-Dateien da.", "There are no AI files."), true); return; }
            List<Entry> l = new List<Entry>();
            l.Add(Act(No, null, delegate { EndFlow(L.T("Nichts gelöscht.", "Nothing deleted.")); }));
            l.Add(Act(Yes, null, delegate { SceneAI.Send("deleteall"); EndFlow(string.Empty); }));
            Dialog(L.T("Löschen", "Delete"), L.F("KI-Programm und alle Modelle löschen, {0}? Das betrifft alle Mods und lässt sich nicht rückgängig machen.", "Delete the AI program and all models, {0}? This affects all mods and cannot be undone.", SceneAI.Size(SceneAI.Used)), true, l);
        }

        /// <summary>Neue Modellfassung anbieten. "Nein" gilt fuer diese Fassung dauerhaft.</summary>
        public static void OfferSceneUpdate(bool interrupt)
        {
            SceneAI.Model m = SceneAI.UpdateId == null ? null : SceneAI.Find(SceneAI.UpdateId);
            if (!IsOpen || m == null || SceneAI.Installing) return;
            _flowDepth = dialogs.Count;
            List<Entry> l = new List<Entry>();
            l.Add(Act(Yes, null, delegate { if (m.Accepted) StartInstall(m); else AskLicense(m); }));
            l.Add(Act(No, L.T("Der Mod fragt nach dieser Fassung nicht wieder.", "The mod will not ask about this version again."), delegate
            {
                SceneAI.Send("decline|" + m.Id);
                SceneAI.UpdateId = null;
                EndFlow(L.T("Die bisherige Fassung bleibt.", "The current version stays."));
            }));
            Dialog(L.T("Neue Modellfassung", "New model version"), L.F("Für {0} gibt es eine neue, geprüfte Fassung, {1}. Herunterladen? Die bisherige bleibt, bis die neue getestet ist.",
                "There is a new, tested version of {0}, {1}. Download it? The current one stays until the new one has been tested.", m.Name, SceneAI.Size(SceneAI.UpdateBytes)), interrupt, l);
        }
    }
}
