HKAccess - Hollow Knight Access

English first. Deutsche Anleitung: nach "DEUTSCHE ANLEITUNG" suchen.
Game on Steam: https://store.steampowered.com/app/367520/Hollow_Knight/
Mod: https://github.com/grybyx/HK-Access


Version 1.0, 2026-12-31

An accessibility mod for blind players of Hollow Knight.
Speech through SAPI voices, OneCore voices or your screen reader, orientation through sound.
A screen reader is not needed, but may run.
The mod speaks the game's language: German if the game is in German, otherwise English.
Game texts are always read in the game's language with a matching voice.


PLEASE NOTE: EXPERIMENTAL MOD

This mod is experimental. Action platform adventures like Hollow Knight often contain difficult jumping passages and tasks.
A mod can make many things easier, but not all areas of the game may be fully accessible yet. Versions up to 0.5.0 were
played from the King's Pass through Dirtmouth into the Forgotten Crossroads. The new path finder, guiding, the whole-jump help
and the cutscene descriptions were checked against the game files, but not yet in the running game.


NEW IN VERSION 1.0 (2026-12-31)

- Cutscenes are described: short sentences in the pauses of speech for all 16 videos of the game (opening, cutscenes, the stag
  ride, all endings) and for the masks at the temple door. If you skip a video, the description stops, too.
  Switch: mod menu, "Reading", "Describe cutscenes". Scenes that the game plays inside a room are not described;
  for these there is On Demand Scene Description.
- The verbose log is off for new installations.
- License: GPL-3.0.


NEW IN VERSION 0.6.0 (2026-12-30)

For the first time this is based on the real rooms from the game files. This version has not been tested in the game yet.

- Path finder rewritten with the game's own movement values and for the whole room instead of 90 meters. On a test bench
  with 134 rooms the old one found 195 of 510 possible paths, the new one 448 of 552. It also knows detours around an
  edge, breakable obstacles, gates and platforms hanging from a vine.
- Guiding: the mod walks and jumps the path to the navigator target itself. Control+F7, or hold the right stick sideways
  for almost a second. It breaks breakable things on the way. Any input of yours ends it at once. It stops before
  enemies unless the assist "enemies deal no damage" is on. It cannot do wall jumps, gates and vines; there it stops
  and tells you what to do.
- Jump help in levels: off, steers in the air, or does the whole jump (you only tap jump at the take-off spot).
- Missing doors: doors that the game operates itself were missing from the navigator, among them the entrance to the
  shaman with the first spell, the temple, the shop and the stag station.
- Gates on the way are announced, with the nearest lever within reach.
- Teleport: finds a landing spot at 367 of 371 tested exits. For shafts it puts you straight into the exit.
- Announcement of the controls when you can control the character for the first time; also in the mod menu.
- On Demand Scene Description (mod menu, main level, off by default): Shift+F11, or press both sticks and then add LB
  and RB. The game pauses and an AI on your PC describes the picture. The model is downloaded only after you agree and
  accept its license; all mods share it.
- Volume per tone group, 0 to 200 percent.
- Alt+F4 always quits the game, even with the mod menu open.


REQUIREMENTS

- Hollow Knight on Steam, current version (1.5.12620 or newer, Unity 6).
- Windows 10 or 11.
- A SAPI voice (for example Microsoft Zira Desktop) or a OneCore voice for your language. With the setting
  "screen reader" your screen reader speaks.
- .NET Framework 4 (included in Windows).
- The mod loader BepInEx 5 is included.


INSTALLATION

1. Open the game folder. On Steam: right-click the game, "Manage", "Browse local files".
   The folder contains hollow_knight.exe.
2. Extract this whole ZIP into the game folder and overwrite existing files.
   The folder BepInEx and winhttp.dll must then be next to hollow_knight.exe.
3. Start the game. The mod says "Hollow Knight Access, version 1 point 0".
4. On the very first start the mod menu opens before the game. "Save and close" takes you into the game.

Uninstall: delete winhttp.dll from the game folder.


KEYS IN GAME

Control alone or F10   Stop speech (also in the mod menu)
F9                     Repeat last announcement
F7 / Shift+F7          Faster / slower speech
F2                     Read all visible texts
F3                     Repeat menu selection
F4                     Announce the game's key bindings
F5                     Status: masks, soul, geo, area, shade
Shift+F5               Describe surroundings: walls, ceiling, edges, traps, nearest targets
Control+F5             Path finder to the navigator target, beacon leads step by step
Control+F7             Guiding: the mod walks and jumps the path itself; any input of yours ends it
F6                     Announce visible enemies
Control+F6             Main path: where to go next?
Shift+F6               Tone test
F8                     Navigator on and off
Shift+F8               Next navigator target
Control+F8             Teleport to the chosen navigator target (navigator off: over the wall or nearest exit): once announces, twice executes
Control+Shift+F8       Back to the last safe spot
F11                    Mod menu
Shift+F11              Describe the scene (if turned on)
Control+F12            Scene log (for troubleshooting)

Controller:
Press right stick (R3)           Navigator on and off
Right stick up or down           Change navigator target
Right stick left or right        Path finder (like Control+F5); held for almost a second: guiding (like Control+F7)
Both sticks, then LB and RB      Describe the scene (if turned on)
Hold left stick + R3             Rescue teleport (R3 twice = execute)
Press left stick (L3)            Stop speech, if turned on in the mod menu
Hollow Knight uses neither stick button nor the right stick.
PlayStation: LB/RB = L1/R1, LT/RT = L2/R2, stick press = L3/R3.


MOD MENU (F11)

The game is paused while the menu is open.
Arrow up/down or d-pad      select entry
Enter, Space or A           open submenu, toggle or run
Arrow left/right            change value
F1 or Y                     explain entry
Backspace or B              back one level; on the main level discard and close
F11                         save and close
Control                     stop speech

Main level: Language and voice, Reading, Enemies and combat, Navigation and teleport, Tones and volume, Assists,
Controller, Advanced, On Demand Scene Description, Set up scene description, Announce controls, Donation, Accessibility Mods by Grybyx, Save and close, Discard and close.


SENDING DATA

After playing, run HKAccess_Daten_sammeln.bat in the game folder. A ZIP with date and time in its name
appears on the desktop. Send it with one sentence about what happened, ideally with the time.
If something is missing in a room, press Control+F12 there first.


MORE MODS AND DONATIONS

Donation: https://buymeacoffee.com/blindretrogamer/
Accessibility Mods by Grybyx: https://github.com/grybyx/
Both pages can also be opened from the mod menu.


======================================================================
DEUTSCHE ANLEITUNG
======================================================================

HKAccess – Hollow Knight Zugang
Version 1.0, Stand 31.12.2026

Ein Zugänglichkeits-Mod für blinde Spielerinnen und Spieler von Hollow Knight.
Sprache über SAPI-Stimmen, OneCore-Stimmen oder deinen Screenreader, Orientierung über Töne.
Ein Screenreader ist nicht nötig, darf aber laufen.


BITTE BEACHTEN: EXPERIMENTELLER MOD

Dieser Mod ist experimentell. Action- und Jump-and-Run-Adventures wie Hollow Knight enthalten oft schwierige Sprungpassagen
und Aufgaben. Vieles lässt sich durch einen Mod erleichtern, aber es kann sein, dass noch nicht alle Bereiche des Spiels
vollständig zugänglich sind. Gespielt wurden Fassungen bis 0.5.0, vom Königspass über Mistmund bis in die Vergessene
Wegkreuzung. Der neue Wegfinder, das Hinführen, die Sprunghilfe für ganze Sprünge und die Beschreibungen der
Zwischensequenzen sind an den Spieldateien geprüft, aber noch nicht im laufenden Spiel.


NEU IN VERSION 1.0 (31.12.2026)

- Zwischensequenzen werden beschrieben: kurze Sätze in den Sprechpausen zu allen 16 Videos des Spiels (Vorspann,
  Zwischensequenzen, Hirschkäfer-Reise, alle Enden) und zu den Masken an der Tempeltür. Überspringst du ein Video,
  verstummt auch die Beschreibung. Schalter: Mod-Menü, "Vorlesen", "Zwischensequenzen beschreiben".
  Szenen, die das Spiel direkt im Raum spielt, sind nicht beschrieben; dafür gibt es die Szenenbeschreibung auf Abruf.
- Das ausführliche Protokoll ist bei neuen Installationen aus.
- Lizenz: GPL-3.0.


NEU IN VERSION 0.6.0 (30.12.2026)

Grundlage sind zum ersten Mal die echten Räume aus den Spieldateien. Im Spiel selbst ist diese Version noch nicht getestet.

- Wegfinder neu gerechnet, mit den Bewegungswerten des Spiels (Lauf, Sprung, Fall, Sprint, Doppelsprung, Wandsprung)
  und über den ganzen Raum statt nur 90 Meter. Am Prüfstand mit 134 Räumen fand der alte Wegfinder 195 von 510
  möglichen Wegen, der neue 448 von 552. Er kennt jetzt auch Umwege um eine Kante ("erst nach links, dann zurück nach
  rechts"), zerbrechliche Hindernisse, Tore und Plattformen, die an einer Ranke hängen (Grünpfad).
- Hinführen: Der Mod läuft und springt den Weg zum Navigator-Ziel selbst. Strg+F7, oder rechten Stick knapp eine
  Sekunde zur Seite halten. Zerbrechliches zerschlägt er unterwegs. Jede eigene Eingabe beendet es sofort. Vor
  Gegnern hält er an, außer die Erleichterung "Gegner verursachen keinen Schaden" ist an. Wandsprünge, Tore und Ranken
  kann er nicht, dort hält er an und sagt, was zu tun ist. Abschaltbar unter "Navigation und Teleport".
- Sprunghilfe in Stufen (Mod-Menü, Erleichterungen): aus, "lenkt in der Luft" (wie bisher) oder "übernimmt den ganzen
  Sprung". Bei der letzten tippst du an der Absprungstelle nur die Sprungtaste, Höhe und Richtung rechnet der Mod aus.
- Fehlende Türen: Türen, die das Spiel selbst schaltet, fehlten im Navigator ganz, darunter der Eingang zum
  Schamanen mit dem ersten Zauber, der Tempel, der Laden und die Hirschkäfer-Station.
- Tore auf dem Weg werden angesagt, mit dem nächsten erreichbaren Hebel.
- Teleport: findet jetzt an 367 von 371 geprüften Ausgängen einen Landeplatz. Bei Schächten nach oben oder unten
  setzt er dich direkt in den Ausgang.
- Steuerungsansage: Sobald du die Figur zum ersten Mal steuern kannst, hält das Spiel an und der Mod sagt die Tasten.
  Eine beliebige Taste geht weiter, R3 oder F9 wiederholt. Im Mod-Menü auch jederzeit: "Steuerung ansagen".
  Unter "Erweitert": aus, nur beim ersten Mal, bei jedem Spielstart.
- Szenenbeschreibung auf Abruf (Mod-Menü, Hauptebene, standardmäßig aus): Umschalt+F11, oder beide Sticks drücken und
  dann LB und RB dazu. Das Spiel hält an, und eine KI auf deinem PC beschreibt das Bild. Beim ersten Einschalten wählst
  du ein Modell; es wird erst nach deiner Zustimmung und der Lizenz geladen und von allen Mods gemeinsam benutzt.
  Hast du es schon aus einem anderen Mod, wird nichts neu geladen.
- Lautstärke je Tongruppe von 0 bis 200 Prozent (Mod-Menü, "Töne und Lautstärke").
- Alt+F4 beendet das Spiel immer, auch bei offenem Mod-Menü.
- Meldet der Sprachserver das Ende einer Ansage nicht, wird das Spiel trotzdem wieder laut.
- Das ausführliche Protokoll ist in Testfassungen bei neuen Installationen eingeschaltet.


WAS DU BRAUCHST

- Hollow Knight auf Steam, aktuelle Version (1.5.12620 oder neuer, Unity 6).
- Windows 10 oder 11.
- Eine deutsche SAPI-Stimme (zum Beispiel Microsoft Hedda Desktop) oder eine OneCore-Stimme (zum Beispiel Katja).
  Bei deutschem Windows ist meist beides schon da. Mit der Einstellung "Screenreader" spricht dein Screenreader.
- .NET Framework 4 (in Windows enthalten).
- Der Mod-Lader BepInEx 5 ist in diesem Paket enthalten.


INSTALLATION

1. Den Spielordner öffnen. In Steam: Rechtsklick auf das Spiel, "Verwalten", "Lokale Dateien durchsuchen".
   In diesem Ordner liegt hollow_knight.exe.
2. Diese ZIP vollständig in den Spielordner entpacken und vorhandene Dateien überschreiben.
   Der Ordner BepInEx und winhttp.dll liegen danach neben hollow_knight.exe.
3. Spiel starten. Beim ersten Start legt BepInEx einige Ordner an, das dauert ein paar Sekunden länger.
   Der Mod sagt: "Hollow Knight Zugang, Version 1 Punkt 0."
4. Beim allerersten Start öffnet sich das Mod-Menü vor dem Spiel. Mit "Speichern und schließen" geht es ins Spiel.

Deinstallieren: winhttp.dll aus dem Spielordner löschen. Dann lädt das Spiel keine Mods mehr.


TASTEN IM SPIEL

F-Tasten benutzt Hollow Knight nicht, deshalb liegen dort alle Mod-Funktionen.

Strg allein oder F10   Sprache stoppen (auch im Mod-Menü)
F9                     Letzte Ansage wiederholen
F7 / Umschalt+F7       Schneller / langsamer sprechen
F2                     Alle sichtbaren Texte vorlesen
F3                     Menüauswahl wiederholen
F4                     Tastenbelegung des Spiels ansagen
F5                     Status: Masken, Seele, Geo, Gebiet, Schatten
Umschalt+F5            Umgebung beschreiben: Wände, Decke, Kanten, Fallen, nächste Ziele
Strg+F5                Wegfinder: Weg zum Navigator-Ziel ansagen, Peilton führt Schritt für Schritt
Strg+F7                Hinführen: Der Mod läuft und springt den Weg selbst; eigene Eingabe beendet es
F6                     Sichtbare Gegner ansagen
Strg+F6                Hauptweg: wohin geht es weiter?
Umschalt+F6            Tontest: alle Töne mit Bedeutung
F8                     Navigator ein und aus
Umschalt+F8            Nächstes Navigator-Ziel
Strg+F8                Teleport zum gewählten Navigator-Ziel (ohne Navigator: über die Wand oder zum nächsten Ausgang): einmal ansagen, zweimal ausführen
Strg+Umschalt+F8       Zurück zur letzten sicheren Stelle
F11                    Mod-Menü
Umschalt+F11           Szene beschreiben (wenn eingeschaltet)
Strg+F12               Szenen-Protokoll (für die Fehlersuche)

Am Controller:
Rechten Stick drücken (R3)       Navigator ein und aus
Rechter Stick hoch oder runter   Navigator-Ziel wechseln
Rechter Stick links oder rechts  Wegfinder (wie Strg+F5); knapp eine Sekunde halten: Hinführen (wie Strg+F7)
Beide Sticks, dann LB und RB     Szene beschreiben (wenn eingeschaltet)
Linken Stick halten + R3         Rettungs-Teleport (zweimal R3 = ausführen)
Linken Stick drücken (L3)        Sprache stoppen, wenn im Mod-Menü eingeschaltet
Hollow Knight belegt beide Stick-Tasten und den rechten Stick nicht. Belegst du sie im Spiel selbst,
lässt der Mod sie frei und sagt es an.
PlayStation: LB/RB = L1/R1, LT/RT = L2/R2, Stick drücken = L3/R3.


DAS MOD-MENÜ (F11)

Solange das Menü offen ist, steht das Spiel still.
Pfeil hoch und runter (oder Steuerkreuz)   Eintrag wählen
Eingabe oder Leertaste (oder A)            Untermenü öffnen, umschalten oder auslösen
Pfeil links und rechts                     Wert ändern
F1 (oder Y)                                Eintrag erklären
Rücktaste (oder B)                         Eine Ebene zurück, auf der Hauptebene verwerfen und schließen
F11                                        Speichern und schließen
Strg                                       Sprache stoppen

Hauptebene und Untermenüs:
- Sprache und Stimme: Sprache des Mods, Sprachausgabe (SAPI, OneCore, Screenreader), Stimme für die aktuelle
  Sprache, Sprechtempo, Spiel leiser bei Sprache und bei Tönen, wie leise, Stimmen anzeigen.
- Vorlesen: Menüs, Bildschirmtexte, Gespräche, Zwischensequenzen, Interaktionshinweise, Statusabfrage, aufgesammeltes Geo.
- Gegner und Kampf: Gegner-Radar, Gegner-Klopfen, Gegner-Alarm, besiegte Gegner, Gefahrenwarnungen,
  Kampf- und Gesundheitshinweise, Ton wenn Heilen möglich.
- Navigation und Teleport: Navigator, Hauptweg, nur erreichbare Ziele, Wand-Hinweise, Kanten und Abgründe, Hinführen,
  Rettungs-Teleport.
- Töne und Lautstärke: Lautstärke aller Töne, dazu je Gruppe (Navigator, Wände und Kanten, Gefahren, Gegner-Klopfen,
  Gegner-Alarm, Gesundheit und Hinweise; bis 200 Prozent), Töne im Menü vorspielen,
  Alle Töne vorspielen.
- Erleichterungen: Fallen kosten keine Maske, Gegner verursachen keinen Schaden, Schaden an Gegnern, Sprunghilfe in Stufen,
  nach einer Falle am Absprung weiter, Spielgeschwindigkeit. Alle standardmäßig aus.
- Controller: Navigator-Taste, Ziel und Wegfinder mit dem rechten Stick, Teleport, Sprache stoppen.
- Erweitert: Steuerung zu Beginn ansagen, ausführliches Protokoll, Mod-Menü bei jedem Start.
- Szenenbeschreibung auf Abruf (an und aus) und Szenenbeschreibung einrichten, Steuerung ansagen.
- Donation, Accessibility Mods by Grybyx, Speichern und schließen, Verwerfen und schließen.


DIE TÖNE

Grundregeln: Stereo zeigt die Seite. Höher heißt oberhalb. Schneller heißt näher.
Steigend heißt gut oder geschafft, fallend heißt vorbei oder Gefahr.
Rauschen und harte Rechtecktöne sind für Hindernisse und Warnungen, weiche Töne für Freundliches.

Dauerhafte Peiltöne:
- Navigator: 330 Hz, eine Oktave höher, wenn das Ziel oben liegt, eine tiefer, wenn es unten liegt.
  Weicher Dreieckston bei Ausgängen, Sinuston bei Bank, Figur, Gegenstand. Je schneller, desto näher.
- Gegner-Klopfen: weiches Tock um 240 Hz für den nächsten sichtbaren Gegner bis 10 Meter.
  Höher, wenn er oberhalb ist, tiefer, wenn er unterhalb ist. Je schneller, desto näher.

Einzelne Signale:
- Wand-Stopp: tiefes Rauschen von der Seite. Du läufst gegen eine Wand, die Ansage folgt.
- Kanten-Klick: sehr kurzer heller Klick. Kante voraus in Laufrichtung.
- Wand-Klick: sehr kurz und hell von der Wandseite. Du hängst an einer Wand, jetzt springen für den Wandsprung.
- Sturz: langer Gleitton nach unten. Du fällst, ohne gesprungen zu sein.
- Oben angekommen: Gleitton nach oben. Du bist über die angesagte Wand gekommen.
- Ziel erreicht: Gleitton nach oben. Navigator-Ziel erreicht.
- Gefahr voraus: zwei harte, hohe Töne von der Seite. Stacheln, Säure, Dornen oder Säge in Laufrichtung.
- Abgrund: tiefer fallender Ton von der Seite. Kante mit mehr als 6 Meter Tiefe.
- Schaden: tiefer, quietschender Ton. Du wurdest getroffen.
- Heilung: steigender Ton.
- Letzte Maske: tiefer Puls alle zweieinhalb Sekunden.
- Heilen möglich: zwei helle Töne. Genug Seele zum Heilen.
- Gegner besiegt: fallender Zweiklang von der Seite des Gegners.
- Erfolg: steigender Zweiklang, zum Beispiel auf der Bank.
- Interaktion möglich: zwei weiche Töne, wenn ein Hinweis wie "Zuhören" oder "Ausruhen" erscheint.
- Gegner-Alarm: zwei harte, schnelle Töne von der Seite. Ein Gegner kommt auf deiner Höhe näher.
- Teleport möglich: zwei helle, schimmernde Gleittöne.
- Teleportiert: Gleitton nach oben.
- Über dem Landepunkt: hoher Doppelton während eines geführten Sprungs. Jetzt die Richtung loslassen.

Umschalt+F6 oder im Mod-Menü "Alle Töne vorspielen" spielt alle Töne mit Erklärung vor.


WAS DER MOD ANSAGT (BEISPIELE)

- "Wand rechts, 2,5 Meter hoch, Sprung reicht."
- "Wand links, 6 Meter hoch, Doppelsprung nötig."
- "Abgrund rechts, 12 Meter tief."
- "Kante links, Stacheln darunter, 3 Meter tief."
- "Stacheln rechts, 2 Meter, am Boden: darüber springen mit Z."
- "Gegner links und oben, 7 Meter."
- "Schaden durch Stacheln." / "Wieder zurückgesetzt nach Stacheln."
- "Zuhören: nach oben drücken."
- "Navigator an: Ausgang rechts, rechts, 15 Meter, 3 Meter höher. 1 von 4."
- "Gestorben." und danach "Dein Schatten wartet in Vergessene Kreuzung und hält 120 Geo."

Ob ein Sprung reicht, lernt der Mod aus deinen eigenen vollen Sprüngen (Sprungtaste gedrückt halten).
Bis dahin rechnet er mit geschätzten Werten.

Der Mod schweigt bei Ortung und Hindernissen, wenn das Spiel pausiert ist, in Zwischensequenzen,
Gesprächen, beim Laden und auf der Bank. Texte und Menüs liest er trotzdem.
Im Kampf schweigen die Wand-Hinweise, damit sie nicht stören.


DATEN SCHICKEN

Nach dem Spielen im Spielordner HKAccess_Daten_sammeln.bat starten.
Auf dem Desktop liegt dann eine ZIP mit Datum und Uhrzeit im Namen, zum Beispiel
HKAccess_Daten_2026-10-28_19-30.zip. Diese ZIP schicken, dazu ein Satz, was auffällig war,
am besten mit Uhrzeit, zum Beispiel: "19:12 Navigator zeigte nach links, der Ausgang war rechts."

Wenn dir in einem Raum etwas fehlt (ein Ziel, eine Falle, ein Text), vorher Strg+F12 drücken.
Das schreibt ein Szenen-Protokoll, mit dem sich der Raum genau auswerten lässt.


NOCH UNSICHER (BITTE BEIM TESTEN DARAUF ACHTEN)

- Ob alle Menüs des Spiels die Auswahl richtig ansagen, besonders Inventar, Karte, Laden und Ja-Nein-Fragen.
- Ob die Navigator-Ziele Bank, Figur, Gegenstand und Schrifttafel in allen Räumen erkannt werden.
- Gegnernamen: Der Mod sagt einen Namen nur, wenn er ihn sicher aus dem Jägertagebuch kennt, sonst nur "Gegner".
- Ob das Spiel beim Sprechen leiser wird (dafür braucht der Mod den Lautstärkeregler des Spiels).
- Die Grenzen für "Sprung reicht" und "Doppelsprung nötig".


WEITERE MODS UND SPENDEN

Donation: https://buymeacoffee.com/blindretrogamer/
Accessibility Mods by Grybyx: https://github.com/grybyx/
Beide Seiten öffnen sich auch aus dem Mod-Menü.


DATEIEN

winhttp.dll, doorstop_config.ini, BepInEx\          Mod-Lader BepInEx 5.4.23.3
BepInEx\plugins\HKAccess\HKAccess.dll               der Mod
BepInEx\plugins\HKAccess\HKAccessSpeech.exe         Sprachserver (32 Bit, SAPI)
BepInEx\plugins\HKAccess\HKAccessSpeech64.exe       Sprachserver (64 Bit, OneCore und Screenreader)
BepInEx\plugins\HKAccess\HKAccessScene.exe, catalog.json   Hilfsprogramm der Szenenbeschreibung
BepInEx\plugins\HKAccess\prism.dll                  Bibliothek Prism 0.18.3 (MPL-2.0)
BepInEx\plugins\HKAccess\LICENSE.txt, THIRD_PARTY_NOTICES.txt, licenses\   Lizenzen
BepInEx\plugins\HKAccess\HKAccess.log               Protokoll jeder Ansage
BepInEx\plugins\HKAccess\Protokolle\                Texte, Szenen-Protokolle
BepInEx\config\HKAccess.cfg                         Einstellungen
HKAccess_Daten_sammeln.bat                          Daten für die Auswertung einpacken
