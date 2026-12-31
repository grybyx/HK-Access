# Changelog

[Deutsch weiter unten](#deutsch)

## English

```text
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


NEW IN VERSION 0.5.1 (2026-11-28)

- Main path: the mod now knows all rooms of the game and the usual order of story goals (the town on the
  surface, False Knight, Vengeful Spirit, Mothwing Cloak, Mantis Claw, Desolate Dive, lantern, Crystal Heart,
  Isma's Tear, Monarch Wings, Dream Nail, the three dreamers, Black Egg Temple). It looks for the first open
  goal you can reach on foot with your current abilities.
  - When you enter a room it says briefly: "Main path: exit right, 7 rooms to go". For a new goal it names it.
  - The navigator (F8) picks this exit first ("Exit left, main path to ..."), only then exits not visited yet.
    Without a chosen target, the teleport also takes the main path.
  - Control+F6 tells the main path at any time. F5 (status) names the next goal.
  - If the goal is in the room (an item or a boss), the mod says so with a tip; items are selected directly.
  - Exits into another area say so, for example "Exit up, leads to Howling Cliffs" (name as in the game).
  - Can be turned off in the mod menu, "Navigation and teleport", "Main path".
- Blocked exits: if a gate or sliding wall stands in front of an exit, it is called "blocked". Navigator and
  teleport no longer pick it on their own, and the teleport no longer puts you in front of it.
- New assist "Damage to enemies": normal, double, triple or quadruple. Fights, also boss fights, get shorter.
- The mod menu is now also shown on screen so sighted helpers can follow: selected entry in yellow, the
  explanation and the keys below.


NEW IN VERSION 0.5.0 (following the extended guide of 2026-11-13)

- Choice of speech output (mod menu, "Language and voice", "Speech output"): SAPI (as before), OneCore (the newer
  Windows voices such as Katja) or screen reader (JAWS, NVDA and others speak with their own voice and rate, also on
  braille). The change applies at once. Without a running screen reader OneCore speaks; if OneCore fails, SAPI speaks.
  The mod says what it uses. The library Prism (prism.dll) is new in the mod folder for this.
- One voice choice: "Voice for <current mod language>", saved per language and per speech output. Your previous SAPI
  voices are kept.
- The mod menu has submenus: Language and voice, Reading, Enemies and combat, Navigation and teleport, Tones and volume,
  Assists, Controller, Advanced; then Donation, Accessibility Mods by Grybyx, Save, Discard. Enter or A opens a submenu,
  Backspace or B goes back one level (on the main level: discard). Every submenu ends with "Back".
- Learning tones: entries with a tone play it after their announcement (can be turned off). "Play all tones" explains
  every tone.
- If you bind a stick button or the right stick in the game's own controls, the mod leaves that button alone and says so.
- Game language changes are taken over only once stable and are not announced at start.
- The same sentence is not spoken twice in a row. Enemy announcements that had to wait use the direction at the moment
  they are spoken and expire after 4 seconds.
- Locked door: "This door is locked. The game opens it later, take another exit."
- On the first pause menu a note on when Hollow Knight saves.
- When the path finder finds no path, it writes a grid map to the log (for troubleshooting).
- The data script also collects Unity and Windows crash reports.
- Licenses included (LICENSE.txt, THIRD_PARTY_NOTICES.txt, licenses folder). This readme is now HKAccess_README.txt.


NEW IN VERSION 0.4.5

- Teleport straight to the chosen target: with the navigator on, Control+F8 twice (controller: hold the left stick and
  press R3 twice) always takes you to the target the navigator currently names, also at high walls. "Over the wall"
  is used only with the navigator off. The first announcement says "to the chosen target" or "to the nearest exit".
- How: turn on the navigator (F8 or R3), choose the target (Shift+F8 or right stick up/down), then Control+F8 twice.
- If you miss a jump or fall into a trap during guidance, the mod offers the teleport once per target.
- Teleport to exits at the room edge no longer reports a pit there.


NEW IN VERSION 0.4.4

- Beacon and target: during path guidance the beacon always points to the next point of the path, not to the target.
  If the path first leads the other way, the navigator now says so: "The path first leads left, away from the target;
  the beacon follows the path."
- No more phantom doors: points without a target room (such as a dream return point in Dirtmouth) are no longer offered.
- Locked doors are called "door, locked"; the navigator and teleport no longer pick them by themselves.
- Inspecting something again now reads its text every time, not only the first time.
- "Not visited yet" is now correct from the start of a game: the mod keeps its own list of visited rooms per save slot.
- Enemy names now come straight from the game's Hunter's Journal.
- Duplicate edge announcements removed. After two failed jumps the mod mentions the jump help once.


NEW IN VERSION 0.4.3

- Jumps over acid and spikes: the path finder tells how narrow the landing is and which trap lies next to it,
  e.g. "Run 1.5 meters, then jump left, 3.5 meters across, 3 meters lower, landing only 2 meters wide, next to it acid".
  Short walks before a jump become the run-up, so you do not walk off a small platform. Risky landings are avoided
  when there is another way.
- Landing tone: during a guided jump a high double tone plays as soon as you are above the landing spot.
  Release the direction then; the Knight drops straight down.
- New assist "Jump help" (mod menu, off by default): during path guidance the mod steers you in the air exactly to the
  landing spot and stops there. You only press jump, best held long. Pressing the opposite direction cancels it for that jump.
- New assist "Continue at take-off after a trap" (off by default): after acid or spikes you are put back where you last stood safely.
- Teleport to a bottom exit without floor next to it: the mod places you above the exit and you fall in (only if no trap
  is on the way down). Side exits no longer count as pits.
- At a target the navigator says what to do: break the grub jar with your nail (a trapped grub inside calls for help),
  hit geo rocks several times, hit chests and levers, break breakable walls.
- Assist "traps cost no mask" sometimes still cost a mask; fixed.
- Log: hits are written only once per second.


NEW IN VERSION 0.4.2

- The navigator no longer leaves you without an exit. In the Temple of the Black Egg the entrance was 63 meters away,
  the path calculation reached only 60 meters, so only Quirrel was offered. It now reaches 90 meters sideways.
  If it still finds no path to any exit, it offers all exits with "no known path, teleport helps".
- Dead ends are announced: "This room is a dead end: the only exit is the one you came in through."
  Reaching a target there (like Quirrel) tells you where to go back afterwards.
- Exits into rooms you have never entered are called "not visited yet". The navigator picks them first,
  and so does the teleport without a chosen target.
- Fewer "off the path" recalculations: a jump counts as done once you stand at the target height, even if you jumped
  further. If you are already on a later part of the path, guidance continues there. Same step after a
  recalculation is not announced again as "New path".
- After a teleport to an exit the mod says what to do: "Teleported. Exit left, 4 meters: keep walking left."
- Cleaner announcements: area names as one phrase, untranslated placeholders at load time ("!You've acquired a MAP",
  "Tap Hold Focus") are skipped, more enemy names found, clearer teleport hint at high walls.


NEW IN VERSION 0.4.1 (bug fixes)

- Navigator and path finder: in 0.4.0 path calculation always failed in the game ("start point not found"), because
  Hollow Knight builds floors from thin lines that fell between the mod's grid cells. Fixed and tested with thin-line floors.
  If a path still cannot be calculated somewhere, the mod says so at once and shows all targets with a straight beacon.
- Teleport no longer lands inside an exit (which changed the room at once). In a dead end the entrance is the fallback target.
- Hang after the mod menu at game start fixed: the menu now opens only when the title menu is usable and only releases what it blocked.


NEW IN VERSION 0.4.0

- The navigator only offers targets you can reach from where you are (calculated in the background, up to 90 meters sideways and 60 meters up and down).
  "Only reachable targets" can be turned off in the mod menu.
- A chosen target now guides you along the path right away instead of straight through walls; the beacon points to the next point.
- At exits the mod tells you what to do (keep walking, jump up, drop down).
- Path finder jumps only as far as needed and knows wall jumps once you have the Mantis Claw.
- A wall reaching the ceiling announces the first step of the path to the next exit.
- Teleport without a chosen target uses the nearest exit you did not come in through; wider landing search.


NEW IN VERSION 0.3.0

- Rescue teleport: Control+F8, or on the controller hold the left stick and press the right stick.
  The first press announces where it goes, the second press within 5 seconds teleports.
  Target: over the wall in front of you, otherwise the navigator target. Every landing spot is checked
  (floor, room for the Knight, no trap within 1.8 meters, no pit within 4 meters).
- Control+Shift+F8: back to the last safe spot in this room.
- Navigator fixed: during step-by-step guidance (Control+F5) the guidance stopped after 1.5 seconds.
- Navigator target is the interaction area, not the object's center. "Target reached" is said once.
- Much stronger stereo panning.
- Mod language follows the game (German or English), with voice per language; changes are announced.
- Enemy approach alarm, known fall spots, assists (traps cost no mask, enemies deal no damage,
  game speed 50 to 100 percent; all off by default).
- Stop speech on the controller (left stick press), selectable in the mod menu.
- Menu window titles come first, counters and copyright texts are filtered.
- Mod menu: "Donation" and "Accessibility Mods by Grybyx".
```

<a name="deutsch"></a>
## Deutsch

```text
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


NEU IN VERSION 0.5.1 (28.11.2026)

- Hauptweg: Der Mod kennt jetzt alle Räume des Spiels und die übliche Reihenfolge der Story-Ziele
  (Stadt an der Oberfläche, erster großer Boss, erster Zauber, Umhang zum Sprinten, Klaue für Wandsprünge,
  Sturzangriff, Laterne, Kristallherz, Säureschutz, Flügel, Traumnagel, die drei Träumer, Tempel des Schwarzen Eis).
  Er sucht das erste noch offene Ziel, das du mit deinen jetzigen Fähigkeiten zu Fuß erreichen kannst.
  - Beim Betreten eines Raums sagt er kurz: "Hauptweg: Ausgang rechts, noch 7 Räume". Bei einem neuen Ziel
    nennt er es: "Neues Ziel. Hauptweg zu ...".
  - Der Navigator (F8) wählt zuerst diesen Ausgang ("Ausgang links, Hauptweg zu ..."), danach erst Ausgänge,
    die noch nicht besucht sind. Auch der Teleport nimmt ohne gewähltes Ziel den Hauptweg.
  - Strg+F6 sagt den Hauptweg jederzeit. F5 (Status) nennt das nächste Ziel.
  - Ist das Ziel im Raum (ein Gegenstand oder ein Boss), sagt der Mod das mit einem Tipp; Gegenstände wählt
    der Navigator dann direkt an.
  - Ausgänge in ein anderes Gebiet heißen jetzt zum Beispiel "Ausgang rechts, führt nach Mistmund"
    (Name wie im Spiel).
  - Abschaltbar im Mod-Menü, "Navigation und Teleport", "Hauptweg".
  Grund: Im letzten Spiel führte "noch nicht besucht" zuerst in Nebengebiete (die Klippen über dem Startgebiet,
  vorher die Nebelschlucht), und am Ende stand man vor einem Tor, das sich nur von der anderen Seite öffnet.
- Versperrte Ausgänge: Steht ein Tor oder eine Schiebewand vor einem Ausgang, heißt er "versperrt". Navigator
  und Teleport wählen ihn nicht mehr von selbst, und der Teleport bringt dich nicht mehr davor.
  (In der Vergessenen Wegkreuzung landetest du dreimal vor so einem Tor; es öffnet sich von der anderen Seite.)
- Neue Erleichterung "Schaden an Gegnern": normal, doppelt, dreifach oder vierfach. Kämpfe, auch gegen Bosse,
  werden kürzer. Standardmäßig normal. (Idee aus River City Girls Access.)
- Das Mod-Menü erscheint jetzt auch auf dem Bildschirm, damit sehende Helfer mitlesen können: gewählter Eintrag
  gelb, darunter die Erklärung und die Tasten.
- Hinweis: Im letzten Protokoll lief noch Version 0.4.5. Bitte den ganzen Inhalt des Ordners "Spielordner"
  in den Spielordner kopieren und alles überschreiben. Beim Start sagt der Mod seine Version.


NEU IN VERSION 0.5.0 (nach dem erweiterten Leitfaden vom 13.11.2026)

- Sprachausgabe wählbar (Mod-Menü, "Sprache und Stimme", "Sprachausgabe"):
  SAPI (wie bisher, Hedda, Zira), OneCore (die neueren Windows-Stimmen wie Katja) oder Screenreader
  (JAWS, NVDA und andere sprechen mit ihrer eigenen Stimme und ihrem Tempo, auch auf der Braillezeile).
  Der Wechsel gilt sofort. Läuft kein Screenreader, spricht OneCore; geht OneCore nicht, spricht SAPI.
  Der Mod sagt jeweils, was er nimmt. Dafür liegt neu die Bibliothek Prism (prism.dll) im Mod-Ordner.
- Eine einzige Stimmenwahl: "Stimme für Deutsch" (bzw. die aktuelle Mod-Sprache). Sie wird je Sprache und
  je Sprachausgabe gespeichert. Deine bisherigen SAPI-Stimmen werden übernommen.
- Das Mod-Menü hat jetzt Untermenüs: Sprache und Stimme, Vorlesen, Gegner und Kampf, Navigation und Teleport,
  Töne und Lautstärke, Erleichterungen, Controller, Erweitert. Danach Donation, Accessibility Mods by Grybyx,
  Speichern und Verwerfen. Eingabe oder A öffnet ein Untermenü, Rücktaste oder B geht eine Ebene zurück
  (auf der Hauptebene: verwerfen). Jedes Untermenü endet mit "Zurück".
- Töne lernen: Gehört zu einem Eintrag ein Ton (zum Beispiel Gegner-Klopfen oder Sprunghilfe), spielt das Menü
  ihn nach der Ansage vor. Abschaltbar ("Töne im Menü vorspielen"). "Alle Töne vorspielen" erklärt jeden Ton.
- Hollow Knight belegt bei eigener Tastenbelegung eine Stick-Taste oder den rechten Stick? Dann lässt der Mod
  diese Taste im Spiel frei und sagt das einmal an.
- Sprachwechsel des Spiels werden erst übernommen, wenn sie stabil sind, und beim Start nicht angesagt.
- Derselbe Satz kommt nicht mehr zweimal kurz hintereinander. Gegner-Ansagen, die warten mussten, nennen die
  Richtung von dem Moment, in dem sie gesprochen werden, und verfallen nach 4 Sekunden.
- Verschlossene Tür: "Diese Tür ist verschlossen. Das Spiel öffnet sie erst später, nimm einen anderen Ausgang."
- Beim ersten Pausenmenü ein Hinweis, wann Hollow Knight speichert.
- Findet der Wegfinder keinen Weg, schreibt er eine Rasterkarte ins Protokoll (für die Auswertung).
- Das Sammel-Skript nimmt jetzt auch Absturzberichte von Unity und Windows mit.
- Lizenzen liegen bei (LICENSE.txt, THIRD_PARTY_NOTICES.txt, Ordner licenses).
- Die englische Anleitung heißt jetzt HKAccess_README.txt.


NEU IN VERSION 0.4.5

- Teleport direkt zum gewählten Ziel: Ist der Navigator an, bringt dich zweimal Strg+F8 (am Controller linken
  Stick halten und zweimal R3) immer direkt zum Ziel, das der Navigator gerade nennt. Auch an hohen Wänden;
  "über die Wand" gibt es nur noch, wenn der Navigator aus ist. Die erste Ansage sagt "Teleport zum gewählten
  Ziel" oder, ohne Navigator, "Teleport zum nächsten Ausgang".
- So geht es: Navigator mit F8 oder R3 einschalten, mit Umschalt+F8 oder dem rechten Stick hoch/runter das Ziel
  wählen, dann zweimal Strg+F8.
- Verfehlst du während der Wegführung einen Sprung oder fällst in eine Falle, bietet der Mod einmal je Ziel den
  Teleport an: "Sprung verfehlt. Zweimal Strg plus F8 teleportiert dich direkt zum Ziel".
- An Wänden, die zu hoch sind, sagt der Mod bei eingeschaltetem Navigator, dass zweimal Strg+F8 zum Ziel teleportiert.
- Teleport an Ausgänge am Raumrand (zum Beispiel im Tempel des Schwarzen Eis) erkennt den Ausgang jetzt sicher
  und meldet dort keinen Abgrund mehr.


NEU IN VERSION 0.4.4

- Peilton und Ziel: Während der Wegführung zeigt der Peilton immer zum nächsten Punkt des Weges, nicht zum Ziel.
  Führt der Weg zuerst in die Gegenrichtung (etwa über Plattformen erst nach links, obwohl das Ziel rechts ist),
  sagt der Navigator das jetzt ausdrücklich: "Der Weg führt zuerst nach links, weg vom Ziel; der Peilton folgt dem Weg."
- Keine Schein-Türen mehr: Punkte ohne Zielraum (zum Beispiel ein Traum-Rückkehrpunkt in Mistmund, der als
  "Tür" über einer Wand auftauchte) werden nicht mehr als Ausgang angeboten.
- Verschlossene Türen heißen "Tür, verschlossen" (zum Beispiel die Steintür in Mistmund mit einem einfachen
  Schloss). Der Navigator und der Teleport wählen sie nicht mehr von selbst.
- Betrachten (nach oben drücken bei "BETRACHTEN"): Der Text wird jetzt jedes Mal vorgelesen, nicht nur beim ersten Mal.
- "Noch nicht besucht" stimmt jetzt auch am Spielanfang: Der Mod merkt sich die besuchten Räume je Spielstand selbst.
- Gegnernamen kommen jetzt direkt aus dem Jägertagebuch des Spiels (Hülsenwanderer und andere hatten keinen Namen).
- Doppelte Ansagen an Kanten entfernt. Wenn ein Sprung zweimal nicht klappt, weist der Mod einmal auf die Sprunghilfe hin.


NEU IN VERSION 0.4.3

- Sprünge über Säure und Stacheln: Der Wegfinder sagt jetzt, wie schmal die Landefläche ist und welche Falle
  daneben liegt, zum Beispiel "1,5 Meter Anlauf, dann spring nach links, 3,5 Meter weit, 3 Meter tiefer,
  Landefläche nur 2 Meter breit, daneben Säure". Kurze Laufstücke vor einem Sprung sind jetzt der Anlauf,
  damit du nicht über die Kante einer kleinen Plattform läufst. Wege mit riskanten Landungen werden gemieden,
  wenn es einen anderen gibt.
- Landeton: Während eines Sprungs der Wegführung kommt ein hoher Doppelton, sobald du über dem Landepunkt bist.
  Dann die Richtungstaste loslassen, die Figur fällt gerade nach unten. (In Hollow Knight bleibt die Figur
  in der Luft sofort stehen, wenn du die Richtung loslässt.)
- Neue Erleichterung "Sprunghilfe" (Mod-Menü, standardmäßig aus): Während der Wegführung lenkt der Mod dich in
  der Luft genau zum Landepunkt und bremst dort. Du drückst nur Springen, am besten lang. Drückst du gegen die
  Richtung, lenkt er bei diesem Sprung nicht.
- Neue Erleichterung "nach einer Falle am Absprung weiter" (standardmäßig aus): Nach Säure oder Stacheln stehst
  du wieder dort, wo du zuletzt sicher gestanden hast, statt am Raumanfang.
- Teleport zu einem Ausgang unten ohne Boden daneben: Der Mod setzt dich über den Ausgang, du fällst hinein
  (nur wenn auf dem Weg nach unten keine Falle ist). Seitliche Ausgänge gelten nicht mehr als Abgrund.
- Am Ziel sagt der Navigator, was zu tun ist: Larvenglas mit dem Nagel zerschlagen (darin ruft eine gefangene
  Larve um Hilfe), Geo-Felsen mehrmals schlagen, Truhe und Hebel schlagen, zerbrechliche Wände zerschlagen.
- Erleichterung Fallen: kostete trotzdem manchmal eine Maske ("Schaden durch Stacheln"), behoben.
- Protokoll: Treffer werden nur noch einmal pro Sekunde eingetragen (vorher 50 Zeilen pro Sekunde).


NEU IN VERSION 0.4.2

- Navigator lässt dich nicht mehr ohne Ausgang stehen. Im Tempel des Schwarzen Eis lag der Eingang 63 Meter
  entfernt, die Wegberechnung reichte nur 60 Meter weit, darum bot der Navigator nur noch Quirrel an.
  Jetzt rechnet der Mod 90 Meter zur Seite. Findet er trotzdem keinen Weg zu einem Ausgang, bietet er alle
  Ausgänge an, mit dem Zusatz "kein Weg bekannt, Teleport hilft".
- Sackgassen werden angesagt: "Dieser Raum ist eine Sackgasse: der einzige Ausgang ist der, durch den du
  gekommen bist." Erreichst du dort ein Ziel wie Quirrel, sagt der Mod, wo es danach zurückgeht.
- Ausgänge in Räume, die du noch nie betreten hast, heißen "noch nicht besucht". Der Navigator wählt sie
  zuerst, auch der Teleport ohne gewähltes Ziel. So kommst du voran statt im Kreis.
- Weniger "Vom Weg abgekommen": Ein Sprung gilt als geschafft, sobald du oben auf der Höhe des Ziels stehst,
  auch wenn du weiter gesprungen bist. Bist du schon auf einem späteren Abschnitt, macht der Mod dort weiter.
  Ergibt eine Neuberechnung denselben Schritt, sagt er nicht noch einmal "Neuer Weg".
- Nach einem Teleport zu einem Ausgang sagt der Mod, was zu tun ist: "Teleportiert. Ausgang links,
  4 Meter: Weiter nach links gehen."
- Ansagen aufgeräumt: Gebietsnamen kommen als ein Satz ("Vergessene Wegkreuzung", "Mistmund: Die schwindende
  Stadt"). Englische Platzhalter beim Laden ("!You've acquired a MAP", "Tap Hold Focus") werden nicht mehr
  vorgelesen. Gegner wie der Wandernde Hülsenträger bekommen ihren Namen. Der Teleport-Hinweis an hohen
  Wänden sagt klar, was zu drücken ist.


NEU IN VERSION 0.4.1 (Fehlerbehebung)

- Navigator und Wegfinder: In 0.4.0 schlug die Wegberechnung im Spiel immer fehl ("Startpunkt nicht gefunden").
  Hollow Knight baut den Boden aus dünnen Linien; das Raster des Mods lag so, dass die Bodenlinie unter den Füßen
  zwischen zwei Prüfkästchen fiel. Das ist behoben und mit nachgebauten Linien-Böden geprüft.
  Kann der Weg an einer Stelle trotzdem nicht berechnet werden, sagt der Mod das sofort und zeigt alle Ziele
  mit Peilton in Luftlinie, statt 15 Sekunden zu warten.
- Teleport: landet nicht mehr in einem Ausgang (vorher wechselte sofort der Raum, zum Beispiel 84 Meter weit).
  Der Landeplatz hält jetzt Abstand zu Ausgängen. In einer Sackgasse ist der Eingang das Notziel.
- Hänger nach dem Mod-Menü beim Spielstart behoben: Öffnete sich das Menü, während der Titelbildschirm noch lud,
  nahm das Spiel danach keine Eingaben mehr an. Das Menü erscheint jetzt erst, wenn das Titelmenü bedienbar ist,
  und gibt beim Schließen nur frei, was es selbst gesperrt hat.


NEU IN VERSION 0.4.0

- Navigator bietet nur noch erreichbare Ziele an. Der Mod rechnet im Hintergrund aus, wohin du von deinem
  Standort aus laufen und springen kannst (bis 90 Meter zur Seite und 60 Meter nach oben und unten). Ziele in anderen Abschnitten
  bleiben stumm. Ist gar nichts erreichbar, sagt er, wie viele Ziele woanders liegen.
  Abschaltbar im Mod-Menü: "Nur erreichbare Ziele".
- Ein gewähltes Ziel führt dich jetzt sofort über den Weg statt geradeaus durch Wände:
  "Truhe, rechts, 13 Meter, 10 Meter höher. Zuerst: Spring nach links, 3 Meter hinauf, 2 Meter weit."
  Der Peilton zeigt auf den nächsten Punkt; ist er erreicht, klickt es und der nächste Schritt kommt.
  Kommst du vom Weg ab, rechnet er neu ("Neuer Weg ..."). Strg+F5 oder rechter Stick zur Seite sagt alle Schritte.
- Am Ausgang sagt der Mod, was zu tun ist: "Weiter nach rechts gehen", "Nach oben springen", "Hinunterfallen lassen".
- Wegfinder verbessert: springt nur so weit wie nötig (vorher teils 6 Meter, wo 1 Meter reichte).
  Mit der Mantis-Klaue kennt er jetzt Wandsprünge an hohen Wänden.
- Wand bis zur Decke: Der Mod nennt gleich den ersten Schritt des Wegs zum nächsten Ausgang.
- Teleport ohne gewähltes Ziel nimmt den nächsten Ausgang, durch den du nicht hereingekommen bist.
  Er sucht Landeplätze breiter (bis 8 Meter neben dem Ziel). Gibt es auch einen Weg, sagt er den ersten Schritt dazu.
- Geprüft: Den Wegfinder habe ich unter Linux an Testkarten geprüft (Stufe, Lücke, Plattformen nach oben,
  geschlossener Abschnitt, hohe Wand mit und ohne Klaue). Im Spiel ist er noch ungetestet.


NEU IN VERSION 0.3.0

- Rettungs-Teleport (neu, gab es vorher nicht): Strg+F8 oder am Controller linken Stick halten und
  rechten Stick drücken. Der Mod sagt erst an, wohin es geht ("Teleport über die Wand nach rechts,
  4 Meter hinauf"); beim zweiten Drücken innerhalb von 5 Sekunden wird teleportiert.
  Ziel: die Wand vor dir, sonst das Navigator-Ziel. Jeder Landeplatz wird geprüft (Boden, Platz,
  keine Falle in 1,8 Metern, kein Abgrund in 4 Metern). Ist eine Wand zu hoch und ein Teleport möglich,
  sagt der Wand-Hinweis zuerst "Teleport möglich".
- Strg+Umschalt+F8: zurück zur letzten sicheren Stelle in diesem Raum.
- Achtung: Strg+F8 wechselt nicht mehr das Navigator-Ziel rückwärts. Rückwärts geht nur noch mit dem rechten Stick nach oben.
- Navigator repariert: Während der Wegführung (Strg+F5) brach der Mod nach spätestens 1,5 Sekunden
  die Schritt-für-Schritt-Führung ab und peilte wieder geradeaus. Das ist behoben.
- Navigator: Das Ziel ist jetzt der Bereich, in dem man mit dem Objekt etwas tun kann, nicht seine Mitte.
  "Ziel erreicht" kommt nur einmal; der Navigator bleibt an und piept wieder, wenn du dich entfernst.
- Stereo deutlich stärker: Schon ein Meter seitlich klingt klar von einer Seite.
- Der Mod spricht die Sprache des Spiels: Ist das Spiel auf Deutsch, deutsch, sonst englisch.
  Wechsel werden angesagt; fehlt für eine Sprache die Stimme, sagt der Mod das.
  Im Mod-Menü: "Sprache des Mods", "Deutsche Stimme", "Englische Stimme".
  Fehlt eine Stimme, bleibt die bisherige, statt auf die Windows-Standardstimme zu springen.
- Gegner-Alarm: harter Doppelton von der Seite, wenn ein Gegner auf deiner Höhe näher kommt (unter 4,5 Meter).
  Beim ersten Mal mit Tipp, danach nur "Gegner links". Im Kampf nur der Ton.
- Bekannte Absturzstellen: Wo du einmal in eine Falle gestürzt bist, warnt der Mod beim nächsten Mal an der Kante.
- Erleichterungen im Mod-Menü, standardmäßig aus: Fallen kosten keine Maske, Gegner verursachen keinen
  Schaden (auch kein Rückstoß), Spielgeschwindigkeit 50 bis 100 Prozent.
- Sprache stoppen am Controller: im Mod-Menü wählbar (linken Stick drücken), standardmäßig aus.
- Menüs: Beim Wechsel in ein neues Menü-Fenster kommt zuerst der Fenstertitel, dann die Auswahl.
  Zähler, Copyright-Texte und doppelte Ansagen werden gefiltert.
- Hindernis-Ansagen brechen ab, wenn du 2,5 Meter weitergelaufen bist.
- Mod-Menü: neue Einträge "Donation" und "Accessibility Mods by Grybyx" (öffnen den Browser).
  Nach diesem Update öffnet sich das Menü einmal beim Start, weil es neue Einträge gibt.
- Protokolle: Tode und Zurücksetzen (tode_Datum.txt), Teleports, gefundene Controller.


NEU IN VERSION 0.2.1

- Der rechte Stick ist jetzt ganz der Navigator:
  hoch und runter wechselt das Ziel, links oder rechts startet den Wegfinder (wie Strg+F5),
  Drücken (R3) schaltet den Navigator ein und aus.
- Schräg gehaltener rechter Stick zählt nur in der stärkeren Richtung, damit sich Zielwechsel und Wegfinder nicht mischen.
- Im Mod-Menü abschaltbar: "Wegfinder mit rechtem Stick links oder rechts".


NEU IN VERSION 0.2.0

- Sprachserver repariert. In 0.1.0 stürzte er nach einer Sekunde ab, deshalb sprach immer die
  Windows-Standardstimme als Notlösung. Stürzt er künftig ab, startet der Mod ihn neu und schreibt den Grund ins Protokoll.
- Stimme nach Sprache: Texte aus dem Spiel (Menüs, Gespräche, Inventar) liest der Mod in der Sprache,
  die im Spiel eingestellt ist, mit einer Stimme dieser Sprache. Ansagen des Mods bleiben deutsch.
  Welche Stimme: deine Wunschstimme aus dem Mod-Menü, sonst deine Windows-Standardstimme, wenn sie diese
  Sprache spricht, sonst die erste installierte Stimme dieser Sprache.
- Mod-Menü, neuer Eintrag "Stimmen anzeigen": sagt, welche Stimmen gefunden wurden und welche die Windows-Standardstimme ist.
- Zerbrechliche Türen und Wände: Läufst du gegen eine Tür, die man aufschlagen kann, sagt der Mod
  "Tür rechts, lässt sich vermutlich zerschlagen: mehrmals angreifen mit X". Bei Spielobjekten, bei denen er
  unsicher ist, sagt er "vielleicht". Zerbrechliche Türen stehen auch in der Liste des Navigators.
- Neu: Wegfinder mit Strg+F5. Er sucht einen Weg zum Navigator-Ziel (ohne Ziel: zum nächsten Ausgang, durch den
  du nicht hereingekommen bist) und sagt die Schritte an, zum Beispiel "Geh 3 Meter nach rechts.
  Spring nach rechts, 2 Meter hinauf, 1,5 Meter weit." Danach führt der Peilton zu jedem Punkt;
  ist ein Punkt erreicht, klickt es und der nächste Schritt wird angesagt. Kommst du vom Weg ab, rechnet er neu.
  Er kennt keine Wandsprünge und keine zerbrechlichen Wände.
- Navigator: F8 wählt jetzt zuerst den nächsten Ausgang, durch den du nicht hereingekommen bist,
  statt eines Geo-Gesteins direkt neben dir.
- Tipps des Spiels ("Angreifen", "Halte Springen") kommen jetzt als "Tipp, Taste X" statt fälschlich
  "nach oben drücken".
- Doppelte Texte (Text und Schatten) werden nur einmal gelesen.
- Gleiche Wand: die Ansage kommt höchstens alle 20 Sekunden, dazwischen nur der Ton.
- Sprunghöhe: Halbe Sprünge und Sprünge an die Decke zählen nicht mehr als Messung.


NEU IN VERSION 0.1.0

Erste Fassung. Alles ist neu und noch nicht im Spiel getestet.
Bitte nach dem ersten Spielen die Daten schicken (siehe "Daten schicken" unten).
Enthalten sind Stufe 1 bis 3 aus dem Leitfaden:
- Lesen: Menüs, Bildschirmtexte, Gespräche, Interaktionshinweise.
- Orientierung: Wand, Kante, Abgrund, Wandhängen, Sturz, Sprunghöhe, Navigator, Gesundheit.
- Gefahren und Gegner: Stacheln, Säure, Dornen, Gegner-Radar, Ursache von Schaden und Zurücksetzen.
Noch nicht enthalten: Rettungs-Teleport.
```
