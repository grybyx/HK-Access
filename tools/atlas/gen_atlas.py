#!/usr/bin/env python3
"""Erzeugt dist/HKAccess_Raumkarte.txt aus den Daten von RandomizerMod (LGPL-2.1, homothetyhk/HollowKnight.RandomizerMod).
Aufruf: python3 gen_atlas.py <RandomizerMod/Resources> <Ausgabe.txt>
Lizenz: LGPL-2.1 (wie die Quelldaten). Vereinfachung: Spiel ohne Randomizer, keine Tricks (Skips aus), nur zu Fuß (keine Hirschkäfer/Bankwarps)."""
import json, re, sys, collections

def lj(p):
    out = []
    for line in open(p, encoding='utf-8-sig'):
        s = ''; q = False; i = 0
        while i < len(line):
            c = line[i]
            if c == '"' and (i == 0 or line[i-1] != '\\'): q = not q
            if not q and line[i:i+2] == '//': break
            s += c; i += 1
        out.append(s)
    t = '\n'.join(out)
    t = re.sub(r',(\s*[}\]])', r'\1', t)
    return json.loads(t)

RES = sys.argv[1]; OUT = sys.argv[2]
L = lj(RES + '/Logic/transitions.json')
W = {w['name']: w['logic'] for w in lj(RES + '/Logic/waypoints.json')}
M = lj(RES + '/Logic/macros.json')
D = lj(RES + '/Data/transitions.json')
R = lj(RES + '/Data/rooms.json')
scenes = set(v['SceneName'] for v in D.values())

TOK = re.compile(r"\s*(\(|\)|\+|\||[\$\*]?[A-Za-z0-9_'\-]+(?:\[[^\]]*\])?/?(?:[<>=]\d+)?)")
def parse(s):
    toks = []; i = 0
    while i < len(s):
        m = TOK.match(s, i)
        if not m:
            if s[i:].strip() == '': break
            raise Exception('Parse: ' + s[i:])
        toks.append(m.group(1)); i = m.end()
    pos = [0]
    def peek(): return toks[pos[0]] if pos[0] < len(toks) else None
    def eat(): pos[0] += 1; return toks[pos[0]-1]
    def p_or():
        a = [p_and()]
        while peek() == '|': eat(); a.append(p_and())
        return a[0] if len(a) == 1 else ('or', a)
    def p_and():
        a = [p_atom()]
        while peek() == '+': eat(); a.append(p_atom())
        return a[0] if len(a) == 1 else ('and', a)
    def p_atom():
        t = eat()
        if t == '(':
            e = p_or(); assert eat() == ')'; return e
        return ('t', t)
    e = p_or(); assert pos[0] == len(toks), s
    return e

# Fähigkeiten und Gegenstände -> PlayerData (b: bool, i: int > n)
ABIL = {
    'LEFTCLAW': 'b:hasWalljump', 'RIGHTCLAW': 'b:hasWalljump', 'WINGS': 'b:hasDoubleJump',
    'LEFTDASH': 'b:hasDash', 'RIGHTDASH': 'b:hasDash', 'LEFTDASH>1': 'b:hasShadowDash', 'RIGHTDASH>1': 'b:hasShadowDash',
    'ANYSHADOWDASH': 'b:hasShadowDash',
    'LEFTSUPERDASH': 'b:hasSuperDash', 'RIGHTSUPERDASH': 'b:hasSuperDash',
    'ACID': 'b:hasAcidArmour', 'SWIM': '1', 'LANTERN': 'b:hasLantern',
    'DREAMNAIL': 'b:hasDreamNail', 'DREAMNAIL>1': 'b:dreamNailUpgraded',
    'FIREBALL': 'i:fireballLevel>0', 'SCREAM': 'i:screamLevel>0', 'QUAKE': 'i:quakeLevel>0',
    'FIREBALL>1': 'i:fireballLevel>1', 'SCREAM>1': 'i:screamLevel>1',
    'LEFTSLASH': '1', 'RIGHTSLASH': '1', 'UPSLASH': '1', 'DOWNSLASH': '1', 'FOCUS': '1',
    'Cyclone_Slash': 'b:hasCyclone', 'DASHSLASH': 'b:hasUpwardSlash', 'Great_Slash': 'b:hasDashSlash',
    'TRAM': 'b:hasTramPass', 'CREST': 'b:hasCityKey', 'ELEGANT': 'b:hasWhiteKey', 'Love_Key': 'b:hasLoveKey',
    "King's_Brand": 'b:hasKingsBrand', 'SIMPLE>2': 'i:simpleKeys>2', 'SIMPLE>3': 'i:simpleKeys>3',
    'DREAMER': 'D1', 'DREAMER>2': 'D3', 'ANY': '1', 'TRUE': '1', 'FALSE': '0', 'NONE': '0',
    'RANDOMELEVATORS=0': '1', 'NONRANDOMELEVATORS': '1', 'Elevator_Pass': '1',
    'WHITEFRAGMENT>1': 'b:gotQueenFragment', 'WHITEFRAGMENT>2': 'b:gotKingFragment',
}
SPECIAL_MACRO = {  # Makros, die im normalen Spiel anders aufgelöst werden
    'WATERWAYSUNLOCK': 'b:openedWaterwaysManhole', 'JIJIUNLOCK': 'b:jijiDoorUnlocked',
    'PLEASUREHOUSEUNLOCK': 'b:bathHouseOpened', 'INFECTED': '0',
}
# Zustände (Wegpunkte) -> PlayerData; fehlt einer, wird er nur im selben Raum aufgelöst ("unterwegs erledigen")
STATE = {
    'Defeated_False_Knight': 'b:falseKnightDefeated', 'Defeated_Brooding_Mawlek': 'b:killedMawlek',
    'Defeated_Gruz_Mother': 'b:killedBigFly', 'Defeated_Hornet_1': 'b:hornet1Defeated',
    'Defeated_Mantis_Lords': 'b:defeatedMantisLords', 'Defeated_Soul_Master': 'b:killedMageLord',
    'Defeated_Dung_Defender': 'b:killedDungDefender', 'Defeated_Broken_Vessel': 'b:killedInfectedKnight',
    'Defeated_Hornet_2': 'b:hornetOutskirtsDefeated', 'Defeated_Watcher_Knights': 'b:killedBlackKnight',
    'Defeated_Traitor_Lord': 'b:killedTraitorLord',
    'Opened_Shaman_Pillar': 'b:shamanPillar', 'Opened_Mawlek_Wall': 'b:crossroadsMawlekWall',
    'Opened_Waterways_Manhole': 'b:openedWaterwaysManhole', 'Opened_Dung_Defender_Wall': 'b:dungDefenderWallBroken',
    'Lit_Abyss_Lighthouse': 'b:abyssLighthouse', 'Rescued_Sly': 'b:slyRescued', 'Rescued_Bretta': 'b:brettaRescued',
    'Opened_Glade_Door': 'b:gladeDoorOpened', 'Nightmare_Lantern_Lit': 'b:nightmareLanternLit',
    'Opened_Gardens_Stag_Exit': 'b:openedGardensStagStation', 'Opened_Resting_Grounds_Floor': 'b:openedRestingGrounds02',
    'Opened_Black_Egg_Temple': 'b:openedBlackEggDoor', 'Can_Replenish_Geo': '1',
    'Lower_Tram': 'b:hasTramPass', 'Upper_Tram': 'b:hasTramPass', 'Left_Elevator': '1', 'Right_Elevator': '1',
}
ZERO_PREFIX = ('Bench-', 'Warp-', 'Can_Stag', '$')
unknown = collections.Counter()

def sceneof(tok):
    m = re.match(r"^(.*)\[(.*)\]$", tok)
    return (m.group(1), m.group(2)) if m else (None, None)

def conv(e, scene, depth=0):
    if e[0] in ('or', 'and'):
        return (e[0], [conv(x, scene, depth) for x in e[1]])
    t = e[1].rstrip('/').lstrip('*')
    if t in D:  # Tür
        s, d = sceneof(t)
        return ('t', '@' + d) if s == scene else ('t', '0')
    if t in scenes:
        return ('t', '@*') if t == scene else ('t', '0')
    if t.startswith('$TAKEDAMAGE') or t.startswith('COMBAT['):
        return ('t', '1')
    if t.startswith('$CASTSPELL'):
        return ('t', 'SP')
    if t in SPECIAL_MACRO: return ('t', SPECIAL_MACRO[t])
    if t in ABIL: return ('t', ABIL[t])
    if t in M and M[t] is not None:
        return conv(parse(M[t]), scene, depth + 1)
    if t in W:
        flag = STATE.get(t)
        if depth < 4 and re.search(re.escape(scene) + r"(\[|\b)", W[t]):
            inner = conv(parse(W[t]), scene, depth + 1)
            return ('or', [('t', flag), inner]) if flag else inner
        if flag: return ('t', flag)
        if not t.startswith(ZERO_PREFIX) and not t.endswith('_Stag') and 'Hot_Spring' not in t: unknown['W:' + t] += 1
        return ('t', '0')
    if t.startswith(ZERO_PREFIX) or t.endswith('SKIPS') or t in ('PRECISEMOVEMENT', 'ENEMYPOGOS', 'BACKGROUNDPOGOS', 'DARKROOMS', 'SPIKETUNNELS', 'DAMAGEBOOSTS'):
        return ('t', '0')
    unknown[t] += 1
    return ('t', '0')

def simp(e):
    if e[0] == 't': return e
    k = e[0]; xs = [simp(x) for x in e[1]]
    out = []
    for x in xs:
        if x[0] == k: out.extend(x[1]); continue
        out.append(x)
    if k == 'and':
        if any(x == ('t', '0') for x in out): return ('t', '0')
        out = [x for x in out if x != ('t', '1')]
        if not out: return ('t', '1')
    else:
        if any(x == ('t', '1') for x in out): return ('t', '1')
        out = [x for x in out if x != ('t', '0')]
        if not out: return ('t', '0')
    uniq = []
    for x in out:
        if x not in uniq: uniq.append(x)
    return uniq[0] if len(uniq) == 1 else (k, uniq)

def ser(e, parent='or'):
    if e[0] == 't': return e[1]
    sep = '|' if e[0] == 'or' else '+'
    s = sep.join(ser(x, e[0]) for x in e[1])
    return '(' + s + ')' if (e[0] == 'or' and parent == 'and') else s

lines = []
for t in L:
    name = t['Name']; d = D[name]
    s, door = sceneof(name)
    tgt = d.get('VanillaTarget') or ''
    ts, td = sceneof(tgt) if tgt else ('', '')
    ex = ser(simp(conv(parse(t['logic']), s)))
    lines.append('|'.join([s, door, ts or '', td or '', {'Both': 'B', 'OneWayIn': 'I', 'OneWayOut': 'O'}[d['Sides']], ex]))

zone = {'Forgotten Crossroads': 'CROSSROADS', 'City of Tears': 'CITY', 'Greenpath': 'GREEN_PATH', "Kingdom's Edge": 'OUTSKIRTS',
        'Deepnest': 'DEEPNEST', 'Fungal Wastes': 'WASTES', 'Crystal Peak': 'MINES', "Queen's Gardens": 'ROYAL_GARDENS',
        'Royal Waterways': 'WATERWAYS', 'White Palace': 'WHITE_PALACE', 'Ancient Basin': 'ABYSS', 'Fog Canyon': 'FOG_CANYON',
        'Resting Grounds': 'RESTING_GROUNDS', 'Dirtmouth': 'TOWN', 'Howling Cliffs': 'CLIFFS'}
rooms = []
for k, v in R.items():
    if v['MapArea'] in zone and k != 'Tutorial_01': rooms.append(k + '=' + zone[v['MapArea']] + '=' + v['MapArea'])
rooms.append('Tutorial_01=KINGS_PASS=King\'s Pass')

with open(OUT, 'w', encoding='utf-8', newline='\r\n') as f:
    f.write('# HKAccess Raumkarte. Erzeugt von tools/atlas/gen_atlas.py aus den Daten von RandomizerMod\n')
    f.write('# (https://github.com/homothetyhk/RandomizerMod, LGPL-2.1, Copyright homothetyhk und Mitwirkende).\n')
    f.write('# Diese Datei steht unter der LGPL-2.1 (licenses/lgpl/LGPL-2.1.txt). Format:\n')
    f.write('# D|Raum|Tuer|Zielraum|Zieltuer|Seiten (B beide, I nur hinein, O nur hinaus)|Bedingung\n')
    f.write('# R|Raum=MapZone=Gebiet\n')
    for l in lines: f.write('D|' + l + '\n')
    for l in sorted(rooms): f.write('R|' + l + '\n')
print(len(lines), 'Türen,', len(rooms), 'Räume')
for k, v in unknown.most_common(): print('unbekannt', v, k)
