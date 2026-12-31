# HK-Access – Accessibility mod for Hollow Knight

**English** · [Deutsch weiter unten](#deutsch)

HK-Access (HKAccess) helps blind and visually impaired players play the action platformer **[Hollow Knight](https://store.steampowered.com/app/367520/Hollow_Knight/)** (Steam, PC). The mod reads menus, dialogues, lore tablets and pop-ups in the language of the game, describes the cutscenes, and adds orientation sounds, a navigator with a path finder, jump help and a rescue teleport.

> **This is an experimental mod.** Action platform adventures like this one often contain difficult jumping passages and tasks. A mod can make many things easier, but not all areas of the game may be fully accessible yet.
>
> **State of testing:** versions up to 0.5.0 were played from the King's Pass through Dirtmouth into the Forgotten Crossroads. The new path finder, guiding, the whole-jump help and the cutscene descriptions in 1.0 were checked against the game files, but not yet in the running game. Reports are very welcome, see [Reporting bugs](#reporting-bugs).

## About the game

Hollow Knight by Team Cherry (2017) is a hand-drawn action adventure in the Metroidvania style. You play a small, silent knight who climbs down from the fading town of Dirtmouth into Hallownest, a vast ruined kingdom of insects. You fight with a nail and spells, heal with the soul you gain from enemies, rest on benches, buy maps and charms, and find abilities such as dash, wall jump and double jump that open new parts of a connected underground world full of bosses, secrets and quiet stories.

**Get the game on Steam:** <https://store.steampowered.com/app/367520/Hollow_Knight/>

The mod is only for **Hollow Knight**, current Steam version for Windows (1.5.12620, Unity 6). Hollow Knight: Silksong is not supported.

## Download

Ready-to-use build: **[Releases](../../releases)**, file `HKAccess_1.0.zip`. You do not need the source code in this repository to play.

## Features

- **Speech output, your choice:** SAPI (default), Windows OneCore voices, or your screen reader (JAWS, NVDA and others, also in braille). The mod follows the language of the game and picks a matching voice. The mod itself speaks German and English.
- **Reading:** menus with value and position, dialogues page by page, lore tablets, area names, interaction hints, tips and pop-ups.
- **Cutscene descriptions:** short sentences in the pauses of speech for all 16 videos of the game, from the opening to every ending. Scenes that the game plays inside a room are not described.
- **Orientation:** wall hints with height and whether your jump is enough, edge clicks, pit warnings, surroundings on a key.
- **Navigator and path finder:** beacon tones to exits, doors, benches, characters, items and breakable walls. The path finder calculates with the real movement values of the game and announces jumps, landing width and traps nearby.
- **Main path:** tells where the story goes on, based on a room map of the whole game and your current abilities.
- **Guiding:** the mod walks and jumps to the chosen target itself. Any input of yours ends it at once. Wall jumps, gates and vines are up to you.
- **Enemies and hazards:** knock tone for the direction and distance of visible enemies, names from the Hunter's Journal, warnings of spikes, acid and thorns, health hints.
- **Rescue:** teleport to the chosen target, or back to the last safe spot.
- **Assists, each optional and off by default:** traps cost no mask, enemies deal no damage, jump help in levels, continue at the take-off spot after a trap, slower game speed, more damage to enemies.
- **On Demand Scene Description (off by default):** the game pauses and an AI on your own PC describes the picture. The model is downloaded once, only after you agree. No picture leaves your PC.
- **Mod menu (F11):** spoken and shown on screen. Every feature can be switched on or off. It opens before the game on the first start.

## Installation

1. Open the game folder. On Steam: right-click the game, *Manage*, *Browse local files*. It contains `hollow_knight.exe`.
2. Extract `HKAccess_1.0.zip` completely into this folder and overwrite existing files. `BepInEx` and `winhttp.dll` must then be next to `hollow_knight.exe`.
3. Start the game. The mod says "Hollow Knight Access, version 1 point 0" and opens its menu. "Save and close" starts the game.

**Requirements:** Windows 10 or 11, .NET Framework 4 (included in Windows), and a SAPI or OneCore voice for your language or a screen reader. The mod loader BepInEx is included.

**Uninstall:** delete `winhttp.dll` from the game folder.

## Controls

| Keyboard | Controller (Xbox) | Function |
| --- | --- | --- |
| F11 | – | Mod menu |
| Ctrl | L3 (optional) | Stop speech |
| F9 | – | Repeat the last announcement |
| F8 | press right stick | Navigator on and off |
| Shift+F8 | right stick up or down | Next target |
| Ctrl+F5 | right stick left or right | Announce the path |
| Ctrl+F7 | hold right stick left or right | Guiding |
| Ctrl+F8 twice | hold L3, press R3 twice | Teleport to the target |
| Ctrl+F6 | – | Main path: where to go next |
| F5 / Shift+F5 | – | Status / surroundings |
| F6 | – | Visible enemies |
| Shift+F6 | – | Play all tones with explanations |
| Shift+F11 | both sticks, then LB and RB | Describe the scene (if turned on) |

All keys are listed in `HKAccess_README.txt` in the download.

## Known limitations

- Moving platforms, lifts, bouncing on enemies and mushrooms are unknown to the path finder. The teleport can help there.
- In a test with real room data the path finder found about 8 of 10 possible paths between exits.
- Boss fights have direction tones and assists, but no move-by-move announcements.

## Online play

Hollow Knight is a single-player game. The mod changes no game files. Steam achievements stay as the game handles them.

## Reporting bugs

Turn on "Verbose log" in the mod menu under "Advanced" and play. Then run `HKAccess_Daten_sammeln.bat` in the game folder. It puts a ZIP with date and time on the desktop. Send it with one sentence about what happened, ideally with the time. It contains logs with all spoken texts, the settings of the mod, and crash reports of the game.

## Building

`build.sh` (Linux: PowerShell 7 and Mono) or `build.bat` (Windows, C# compiler of the .NET Framework). Both need the game's `Managed` folder and BepInEx 5.4.23.3. The release also needs `prism.dll` 0.18.3 (Windows x64) from <https://github.com/ethindp/prism/releases> next to `HKAccessSpeech64.exe`. The room map is generated with `python3 tools/atlas/gen_atlas.py <RandomizerMod>/RandomizerMod/Resources dist/HKAccess_Raumkarte.txt`.

## License

[GPL-3.0](LICENSE), except `dist/HKAccess_Raumkarte.txt` and `tools/atlas/`, which are derived from [RandomizerMod](https://github.com/homothetyhk/RandomizerMod) and licensed under LGPL-2.1. Third-party components: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Hollow Knight is © Team Cherry. This is an unofficial fan mod, not connected with Team Cherry, and contains no game files.

More accessibility mods: <https://github.com/grybyx/> · Donation: <https://buymeacoffee.com/blindretrogamer/>

---

<a name="deutsch"></a>
# HK-Access – Zugänglichkeits-Mod für Hollow Knight

HK-Access (HKAccess) hilft blinden und sehbehinderten Spielerinnen und Spielern, das Action-Jump'n'Run **[Hollow Knight](https://store.steampowered.com/app/367520/Hollow_Knight/)** (Steam, PC) zu spielen. Der Mod liest Menüs, Gespräche, Schrifttafeln und Einblendungen in der Sprache des Spiels vor und beschreibt die Zwischensequenzen. Dazu kommen Orientierungstöne, ein Navigator mit Wegfinder, eine Sprunghilfe und ein Rettungs-Teleport.

> **Dies ist ein experimenteller Mod.** Action- und Jump-and-Run-Adventures wie dieses enthalten oft schwierige Sprungpassagen und Aufgaben. Vieles lässt sich durch einen Mod erleichtern, aber es kann durchaus sein, dass noch nicht alle Bereiche des Spiels vollständig zugänglich sind.
>
> **Teststand:** Fassungen bis 0.5.0 wurden vom Königspass über Mistmund bis in die Vergessene Wegkreuzung gespielt. Der neue Wegfinder, das Hinführen, die Sprunghilfe für ganze Sprünge und die Beschreibungen der Zwischensequenzen in 1.0 sind an den Spieldateien geprüft, aber noch nicht im laufenden Spiel. Rückmeldungen sind sehr willkommen, siehe [Fehler melden](#fehler-melden).

## Über das Spiel

Hollow Knight von Team Cherry (2017) ist ein handgezeichnetes Action-Adventure im Stil eines Metroidvania. Du spielst einen kleinen, stummen Ritter, der aus dem verblassenden Ort Mistmund hinabsteigt nach Hallownest, in ein riesiges, verfallenes Königreich der Insekten. Du kämpfst mit Nagel und Zaubern, heilst dich mit der Seele, die du Gegnern abnimmst, ruhst auf Bänken, kaufst Karten und Talismane und findest Fähigkeiten wie Sprint, Wandsprung und Doppelsprung. Sie öffnen nach und nach eine verbundene Unterwelt voller Bosse, Geheimnisse und leiser Geschichten.

**Das Spiel auf Steam:** <https://store.steampowered.com/app/367520/Hollow_Knight/>

Der Mod ist nur für **Hollow Knight** in der aktuellen Steam-Fassung für Windows (1.5.12620, Unity 6). Hollow Knight: Silksong wird nicht unterstützt.

## Herunterladen

Fertige Fassung: **[Releases](../../releases)**, Datei `HKAccess_1.0.zip`. Den Quellcode hier brauchst du zum Spielen nicht.

## Funktionen

- **Sprachausgabe nach Wahl:** SAPI (Vorgabe), OneCore-Stimmen von Windows oder dein Screenreader (JAWS, NVDA und andere, auch auf der Braillezeile). Der Mod folgt der Sprache des Spiels und wählt eine passende Stimme. Er selbst spricht Deutsch und Englisch.
- **Vorlesen:** Menüs mit Wert und Position, Gespräche Seite für Seite, Schrifttafeln, Gebietsnamen, Interaktionshinweise, Tipps und Einblendungen.
- **Beschreibung der Zwischensequenzen:** kurze Sätze in den Sprechpausen zu allen 16 Videos des Spiels, vom Vorspann bis zu jedem Ende. Szenen, die das Spiel direkt im Raum spielt, sind nicht beschrieben.
- **Orientierung:** Wand-Hinweise mit Höhe und ob dein Sprung reicht, Kanten-Klicks, Warnung vor Abgründen, Umgebung auf Tastendruck.
- **Navigator und Wegfinder:** Peiltöne zu Ausgängen, Türen, Bänken, Figuren, Gegenständen und zerbrechlichen Wänden. Der Wegfinder rechnet mit den echten Bewegungswerten des Spiels und nennt Sprünge, Breite der Landefläche und Fallen in der Nähe.
- **Hauptweg:** sagt, wo die Geschichte weitergeht, anhand einer Raumkarte des ganzen Spiels und deiner jetzigen Fähigkeiten.
- **Hinführen:** Der Mod läuft und springt selbst zum gewählten Ziel. Jede eigene Eingabe beendet es sofort. Wandsprünge, Tore und Ranken musst du selbst machen.
- **Gegner und Gefahren:** Klopfton für Richtung und Abstand sichtbarer Gegner, Namen aus dem Jägertagebuch, Warnung vor Stacheln, Säure und Dornen, Gesundheitshinweise.
- **Rettung:** Teleport zum gewählten Ziel oder zurück zur letzten sicheren Stelle.
- **Erleichterungen, einzeln wählbar und standardmäßig aus:** Fallen kosten keine Maske, Gegner verursachen keinen Schaden, Sprunghilfe in Stufen, nach einer Falle am Absprung weiter, langsameres Spiel, mehr Schaden an Gegnern.
- **Szenenbeschreibung auf Abruf (standardmäßig aus):** Das Spiel hält an, und eine KI auf deinem eigenen PC beschreibt das Bild. Das Modell wird einmal geladen, erst nach deiner Zustimmung. Kein Bild verlässt deinen PC.
- **Mod-Menü (F11):** gesprochen und auf dem Bildschirm. Jede Funktion lässt sich ein- und ausschalten. Beim ersten Start öffnet es sich vor dem Spiel.

## Installation

1. Den Spielordner öffnen. In Steam: Rechtsklick auf das Spiel, *Verwalten*, *Lokale Dateien durchsuchen*. Dort liegt `hollow_knight.exe`.
2. `HKAccess_1.0.zip` vollständig in diesen Ordner entpacken und vorhandene Dateien überschreiben. `BepInEx` und `winhttp.dll` liegen danach neben `hollow_knight.exe`.
3. Das Spiel starten. Der Mod sagt „Hollow Knight Zugang, Version 1 Punkt 0“ und öffnet sein Menü. „Speichern und schließen“ startet das Spiel.

**Voraussetzungen:** Windows 10 oder 11, .NET Framework 4 (in Windows enthalten) und eine SAPI- oder OneCore-Stimme für deine Sprache oder ein Screenreader. Der Mod-Lader BepInEx ist dabei.

**Deinstallieren:** `winhttp.dll` aus dem Spielordner löschen.

## Steuerung

| Tastatur | Controller (Xbox) | Funktion |
| --- | --- | --- |
| F11 | – | Mod-Menü |
| Strg | L3 (wählbar) | Sprache stoppen |
| F9 | – | Letzte Ansage wiederholen |
| F8 | rechten Stick drücken | Navigator ein und aus |
| Umschalt+F8 | rechter Stick hoch oder runter | Nächstes Ziel |
| Strg+F5 | rechter Stick links oder rechts | Weg ansagen |
| Strg+F7 | rechten Stick links oder rechts halten | Hinführen |
| zweimal Strg+F8 | L3 halten, zweimal R3 | Teleport zum Ziel |
| Strg+F6 | – | Hauptweg: wohin geht es weiter? |
| F5 / Umschalt+F5 | – | Status / Umgebung |
| F6 | – | Sichtbare Gegner |
| Umschalt+F6 | – | Alle Töne mit Erklärung |
| Umschalt+F11 | beide Sticks, dann LB und RB | Szene beschreiben (wenn eingeschaltet) |

Alle Tasten stehen in `HKAccess_README.txt` im Download.

## Bekannte Einschränkungen

- Bewegliche Plattformen, Aufzüge und das Abprallen von Gegnern und Pilzen kennt der Wegfinder nicht. Dort kann der Teleport helfen.
- In einer Prüfung mit echten Raumdaten fand der Wegfinder etwa 8 von 10 möglichen Wegen zwischen Ausgängen.
- Bei Bosskämpfen gibt es Richtungstöne und Erleichterungen, aber keine Ansage einzelner Angriffe.

## Online spielen

Hollow Knight ist ein Einzelspieler-Spiel. Der Mod ändert keine Spieldateien. Steam-Errungenschaften behandelt weiterhin das Spiel.

## Fehler melden

Im Mod-Menü unter „Erweitert“ das „Ausführliche Protokoll“ einschalten und spielen. Danach `HKAccess_Daten_sammeln.bat` im Spielordner starten. Auf dem Desktop liegt dann eine ZIP mit Datum und Uhrzeit. Schick sie mit einem Satz zum Problem, am besten mit Uhrzeit. Sie enthält Protokolle mit allen gesprochenen Texten, die Einstellungen des Mods und Absturzberichte des Spiels.

## Lizenz

[GPL-3.0](LICENSE), außer `dist/HKAccess_Raumkarte.txt` und `tools/atlas/`: Sie stammen von [RandomizerMod](https://github.com/homothetyhk/RandomizerMod) ab und stehen unter LGPL-2.1. Fremdteile: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Hollow Knight ist © Team Cherry. Dies ist ein inoffizieller Fan-Mod ohne Verbindung zu Team Cherry und enthält keine Spieldateien.

Weitere Zugänglichkeits-Mods: <https://github.com/grybyx/> · Donation: <https://buymeacoffee.com/blindretrogamer/>
