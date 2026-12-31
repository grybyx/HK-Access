using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace HKAccess
{
    /// <summary>
    /// Zwischensequenzen kurz beschreiben. Alle 16 Videos des Spiels wurden Bild für Bild angesehen; die Zeiten gehören zur Uhr des Videos.
    /// Gesprochen wird in Sprechpausen: Redet noch jemand, wartet die Zeile bis zu 5 Sekunden und verfällt dann.
    /// Dazu kommt eine Szene ohne Video (die Masken an der Tempeltür). Unbekannte Videos stehen mit Namen im Protokoll.
    /// </summary>
    public class Cutscenes : GameModule
    {
        public class Line
        {
            public float At;
            public string De, En;
            public Line(float at, string de, string en) { At = at; De = de; En = en; }
        }

        const float Patience = 5f;

        static Line L1(float at, string de, string en) { return new Line(at, de, en); }

        public static readonly Dictionary<string, Line[]> Videos = new Dictionary<string, Line[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Prologue", new Line[] {
                L1(2.5f, "Dunkelheit. Ketten spannen sich durch eine düstere Halle.", "Darkness. Chains stretch through a gloomy hall."),
                L1(6f, "Sie fesseln eine riesige Gestalt in Rüstung.", "They bind a huge figure in armor."),
                L1(10f, "Ihr Gesicht: ein Helm mit leeren, schwarzen Augen.", "Its face: a helmet with empty, black eyes."),
                L1(13.5f, "Tief in einem Auge glimmt ein Funke und wird zu orangem Licht.", "Deep in one eye a spark glows and turns into orange light."),
                L1(18f, "Beide Augen lodern. Der Helm reißt, Licht bricht heraus.", "Both eyes blaze. The helmet cracks, light bursts out."),
                L1(22.5f, "Außen: eine eiförmige Tür. Drei Siegel darauf leuchten blass auf, das orange Licht verschwindet.", "Outside: an egg-shaped door. Three seals on it glow pale, and the orange light vanishes.") } },
            { "Intro", new Line[] {
                L1(3f, "Nebel, darin verschwommene Lichter.", "Fog with blurred lights in it."),
                L1(7.5f, "Zwischen verlassenen Häusern aus Panzern und Schalen läuft eine winzige Gestalt mit weißem, gehörntem Kopf.", "Between abandoned houses made of shells walks a tiny figure with a white, horned head."),
                L1(17.8f, "Eine verschnörkelte Laterne, umschwirrt von Leuchtkäfern.", "An ornate lantern with glowing bugs around it."),
                L1(23f, "Kleine dunkle Füße unter einem blauen Umhang.", "Small dark feet under a blue cloak."),
                L1(26.5f, "Das Gesicht: eine glatte weiße Maske mit großen schwarzen Augen. Das ist der Ritter, deine Figur.", "The face: a smooth white mask with large black eyes. This is the Knight, your character."),
                L1(33f, "Mit einem rissigen Nagel als Schwert steht er an einer Klippe, tief unten ferne Lichter. Er springt.", "With a cracked nail as a sword he stands on a cliff, distant lights far below. He jumps.") } },
            { "Fountain", new Line[] {
                L1(1.5f, "Regen fällt auf eine nächtliche Stadt.", "Rain falls on a city at night."),
                L1(4.5f, "Ein Platz mit einem Brunnen. Darauf das Denkmal eines gehörnten Ritters.", "A square with a fountain. On it, a memorial to a horned knight."),
                L1(9f, "Um ihn herum verhüllte Figuren aus Stein.", "Around him, veiled figures of stone."),
                L1(12.5f, "Regen rinnt über seinen steinernen Helm.", "Rain runs down his stone helmet."),
                L1(16.3f, "Ein Faden blitzt auf. Hornet landet: weiße Maske mit spitzen Hörnern, roter Umhang, eine lange Nadel als Waffe.", "A thread flashes. Hornet lands: white mask with pointed horns, red cloak, a long needle as a weapon.") } },
            { "Telescope", new Line[] {
                L1(0.3f, "Blick durch ein Fernrohr: Regen läuft über das Glas, dahinter die dunklen Türme der Stadt. Geflügelte Schatten fliegen vorbei.", "View through a telescope: rain runs down the glass, behind it the dark towers of the city. Winged shadows fly past.") } },
            { "MaskShatter", new Line[] {
                L1(0.8f, "Gleißendes, goldweißes Licht. Darin schwebt eine dunkle Maske.", "Blazing golden white light. A dark mask floats in it."),
                L1(5.8f, "Sie zerspringt in viele Splitter. Nur das Licht bleibt.", "It shatters into many splinters. Only the light remains.") } },
            { "StagTunnelRun", new Line[] {
                L1(0f, "Du sitzt auf dem Rücken des Hirschkäfers, er rennt durch dunkle Tunnel.", "You sit on the back of the stag as he runs through dark tunnels.") } },
            { "Blacksmith", new Line[] {
                L1(0.4f, "Ein glühender Nagel auf dem Amboss. Funken sprühen, der Nagelschmied beugt sich darüber.", "A glowing nail on the anvil. Sparks fly, the nailsmith leans over it.") } },
            { "CharmSlugKiss", new Line[] {
                L1(0.4f, "Salubra kommt ganz nah und gibt dir einen dicken Kuss.", "Salubra comes very close and gives you a big kiss.") } },
            { "Nailsmith", new Line[] {
                L1(0.8f, "Ein greller Blitz: Du und der Nagelmeister kreuzt die Klingen.", "A bright flash: you and the nailmaster cross blades.") } },
            { "NailsmithPaint", new Line[] {
                L1(0.6f, "Töpfe, von denen Farbe tropft.", "Pots dripping with paint."),
                L1(2.8f, "Der Nagelmeister hebt in der Malerschürze den Pinsel und holt aus.", "The nailmaster in a painter's apron raises his brush and swings."),
                L1(6.8f, "Sein Bild: der kleine Ritter in einem großen Bogen aus leuchtender Farbe.", "His picture: the little Knight in a sweeping arc of bright paint.") } },
            { "MrMushroom", new Line[] {
                L1(0.5f, "Nacht über einem stillen Dorf mit erleuchteten Häusern. Am Himmel zieht ein heller Streifen vorbei.", "Night over a quiet village with lit houses. A bright streak crosses the sky."),
                L1(10.2f, "Es ist ein Pilz mit blauer Kappe, der durch die Nacht fliegt.", "It is a mushroom with a blue cap, flying through the night."),
                L1(14.6f, "Sein Gesicht: schwarze Knopfaugen und eine große, runde Nase.", "His face: black button eyes and a big round nose.") } },
            { "FinalA", new Line[] {
                L1(1.2f, "Von oben: Der kleine Ritter steht allein in einer dunklen, runden Halle.", "From above: the little Knight stands alone in a dark, round hall."),
                L1(6.5f, "Oranges Licht flackert in ihm.", "Orange light flickers inside him."),
                L1(10.3f, "Ketten schießen herab und fesseln ihn. Licht lodert aus seinen Augen.", "Chains shoot down and bind him. Light blazes from his eyes."),
                L1(15f, "Weiße Zeichen erstrahlen auf den Ketten. Das Licht in den Augen erlischt.", "White symbols shine on the chains. The light in his eyes goes out."),
                L1(22.3f, "Draußen der Tempel: Ein leuchtendes Siegel verschließt die Tür.", "Outside, the temple: a glowing seal closes the door."),
                L1(27.5f, "Es wird dunkel. Der Ritter bleibt darin zurück.", "It grows dark. The Knight stays behind inside.") } },
            { "FinalB", new Line[] {
                L1(1.2f, "Hornet liegt reglos am Boden, neben ihr die Nadel.", "Hornet lies motionless on the floor, her needle beside her."),
                L1(5f, "Von oben: In der Mitte der runden Halle steht der kleine Ritter.", "From above: the little Knight stands in the middle of the round hall."),
                L1(10.3f, "Oranges Licht flackert in ihm.", "Orange light flickers inside him."),
                L1(13.3f, "Ketten schießen herab und fesseln ihn. Licht lodert aus seinen Augen.", "Chains shoot down and bind him. Light blazes from his eyes."),
                L1(18.3f, "Weiße Zeichen erstrahlen auf den Ketten. Das Licht in den Augen erlischt.", "White symbols shine on the chains. The light in his eyes goes out."),
                L1(25.6f, "Draußen der Tempel: In der offenen Tür erscheint ein leuchtendes Siegel.", "Outside, the temple: a glowing seal appears in the open door."),
                L1(30f, "Auf der geschlossenen Tür prangt nun Hornets Maske.", "The closed door now bears Hornet's mask.") } },
            { "FinalC", new Line[] {
                L1(1.5f, "Die offene Tür des Tempels, ringsum Laternen.", "The open door of the temple, lanterns all around."),
                L1(5f, "Schwarze Schatten quellen heraus. Sie verschlucken die Tür und eine Laterne nach der anderen.", "Black shadows pour out. They swallow the door and one lantern after another."),
                L1(17.5f, "Die Dunkelheit zieht sich von den Laternen zurück.", "The darkness withdraws from the lanterns."),
                L1(22f, "Wo der Tempel stand, ist nur noch ein tiefer Krater.", "Where the temple stood, only a deep crater remains."),
                L1(27f, "In seiner Mitte liegt Hornet, still auf den Steinen.", "In its middle lies Hornet, still on the stones."),
                L1(39.5f, "Sie steht auf.", "She gets up."),
                L1(42f, "Sie wendet den Kopf und blickt nach unten.", "She turns her head and looks down."),
                L1(45.6f, "Dort liegt die Maske des kleinen Ritters, in zwei Hälften zerbrochen.", "There lies the little Knight's mask, broken in two."),
                L1(57f, "Tief unten: Der Boden ist mit gehörnten Masken bedeckt. Schatten mit weiß leuchtenden Augen stehen dort.", "Far below: the ground is covered with horned masks. Shadows with glowing white eyes stand there."),
                L1(67f, "Einer nach dem anderen löst sich auf.", "One after another they fade away."),
                L1(72f, "Nur die leeren Masken bleiben zurück.", "Only the empty masks remain.") } },
            { "FinalD", new Line[] {
                L1(1.5f, "Goldene Wolken und hohe Säulen. Von oben dringt Schwärze herein.", "Golden clouds and tall pillars. Blackness seeps in from above."),
                L1(7.8f, "Auf einem hohen Thron sitzt eine Gestalt in goldener Maske.", "On a high throne sits a figure in a golden mask."),
                L1(13.3f, "Ein riesiger Schatten mit Klauen erhebt sich vor ihr.", "A huge shadow with claws rises before her."),
                L1(16.3f, "Schwarze Arme greifen nach ihr und umschlingen sie.", "Black arms reach for her and wrap around her."),
                L1(21.5f, "Ein anderer Ort. Aus den Augen der Maske rinnt Schwärze.", "Another place. Blackness runs from the eyes of the mask."),
                L1(25f, "Sie sitzt zwischen Bergen leerer Panzer am Wasser und wird immer dunkler.", "She sits among heaps of empty shells by the water, growing darker and darker."),
                L1(31.5f, "Sie zerbirst in schwarze Ranken.", "She bursts into black tendrils."),
                L1(35.8f, "Orangerote Ranken an einer Wand verlieren ihre Farbe.", "Orange red vines on a wall lose their color."),
                L1(40.6f, "Hornet steht mit gesenkter Nadel an einem Durchgang.", "Hornet stands at a passage, her needle lowered."),
                L1(45.3f, "Etwas Großes mit langer Klinge tritt vor sie. Sie fährt herum, zum Kampf bereit.", "Something big with a long blade steps in front of her. She spins around, ready to fight.") } },
            { "FinalE", new Line[] {
                L1(1.5f, "Goldene Wolken und hohe Säulen. Von oben dringt Schwärze herein.", "Golden clouds and tall pillars. Blackness seeps in from above."),
                L1(7.8f, "Auf einem hohen Thron sitzt eine Gestalt in goldener Maske.", "On a high throne sits a figure in a golden mask."),
                L1(13.6f, "Ein riesiger Schatten mit weißen Augen erhebt sich vor ihr.", "A huge shadow with white eyes rises before her."),
                L1(17f, "Schwarze Arme umschlingen sie.", "Black arms wrap around her."),
                L1(21.5f, "Ein anderer Ort. Aus den Augen der Maske rinnt Schwärze.", "Another place. Blackness runs from the eyes of the mask."),
                L1(25.8f, "In ihrer Hand leuchtet eine zarte weiße Blume.", "In her hand glows a delicate white flower."),
                L1(30f, "Sie sitzt zwischen Bergen leerer Panzer am Wasser und wird immer dunkler.", "She sits among heaps of empty shells by the water, growing darker and darker."),
                L1(37.6f, "Schwärze bricht hervor.", "Blackness bursts forth."),
                L1(39.8f, "Dann zerstiebt alles in funkelndes weißes Licht.", "Then everything scatters into sparkling white light."),
                L1(45.5f, "Nur die Blume liegt noch da. Langsam löst auch sie sich auf.", "Only the flower is left. Slowly it dissolves, too."),
                L1(51.8f, "Orangerote Ranken an einer Wand verlieren ihre Farbe.", "Orange red vines on a wall lose their color."),
                L1(55.8f, "Hornet steht mit gesenkter Nadel an einem Durchgang.", "Hornet stands at a passage, her needle lowered."),
                L1(61f, "Etwas Großes mit langer Klinge tritt vor sie. Sie fährt herum, zum Kampf bereit.", "Something big with a long blade steps in front of her. She spins around, ready to fight.") } }
        };

        public override bool DuringSceneChange { get { return true; } }

        VideoPlayer video;
        string clip = "";
        Line[] lines;
        int next;
        double lastTime, length;
        float nextScan, lastSpoken = -100f, stillSince = -1f;
        bool stagTold;
        float doorAt = -1f;

        public override void OnScene(string scene)
        {
            doorAt = scene == "Cutscene_Boss_Door" ? G.Now + 1.2f : -1f;
        }

        public override void Update()
        {
            float now = G.Now;
            if (doorAt > 0f && now > doorAt)
            {
                doorAt = -1f;
                if (Settings.On(Settings.Cutscenes))
                    Speech.Queue(Loc.T("Die große Tür im Tempel. Eine der drei Masken, die sie versiegeln, zerbricht.", "The great door in the temple. One of the three masks that seal it breaks."));
            }
            if (video == null)
            {
                if (clip.Length > 0) Ended();
                if (now < nextScan) return;
                nextScan = now + 0.25f;
                Find();
                if (video == null) return;
            }
            if (!video.isPlaying)
            {
                // Videos im Raum werden nur angehalten, nicht gelöscht
                if (stillSince < 0f) stillSince = now;
                else if (now - stillSince > 1f) Ended();
                return;
            }
            stillSince = -1f;
            double t = video.time;
            if (t > lastTime) lastTime = t; // Endlosschleifen (Fernrohr) nur einmal beschreiben
            Speak((float)t, now);
        }

        void Find()
        {
            foreach (VideoPlayer v in UnityEngine.Object.FindObjectsByType<VideoPlayer>(FindObjectsSortMode.None))
            {
                if (v == null || !v.isActiveAndEnabled || !v.isPlaying) continue;
                video = v;
                clip = v.clip != null ? v.clip.name : Path.GetFileNameWithoutExtension(v.url ?? "");
                if (string.IsNullOrEmpty(clip)) clip = "?";
                length = v.length;
                lastTime = 0;
                stillSince = -1f;
                next = 0;
                if (!Videos.TryGetValue(clip, out lines)) lines = null;
                // Hirschkäfer-Reisen kommen ständig: nur beim ersten Mal je Sitzung
                if (lines != null && clip == "StagTunnelRun") { if (stagTold) lines = null; stagTold = true; }
                Log.Info("Video " + clip + ", " + length.ToString("0.0") + " s, Beschreibungen: " + (lines != null ? lines.Length : 0));
                return;
            }
        }

        void Speak(float t, float now)
        {
            if (lines == null || next >= lines.Length || !Settings.On(Settings.Cutscenes)) return;
            if (t < lines[next].At) return;
            // zu spät: verfallen lassen
            if (t - lines[next].At > Patience) { next++; return; }
            if (Speech.IsSpeaking) return;
            Say(lines[next++], now);
        }

        void Say(Line l, float now)
        {
            lastSpoken = now;
            Speech.Queue(Loc.T(l.De, l.En));
        }

        /// <summary>Video zu Ende oder übersprungen: Beim Überspringen verstummt auch die Beschreibung.</summary>
        void Ended()
        {
            bool skipped = length > 0 && lastTime < length - 1.5 && G.Now - Keys.LastInput < 4f;
            Log.Info("Video " + clip + " beendet bei " + lastTime.ToString("0.0") + " s" + (skipped ? ", übersprungen" : ""));
            if (skipped && lines != null && Speech.IsSpeaking && G.Now - lastSpoken < 10f) Speech.Stop();
            clip = "";
            lines = null;
            video = null;
        }
    }
}
