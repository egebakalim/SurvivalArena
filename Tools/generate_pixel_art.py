"""Build Survival Arena's original 32 px sprite sheets. Run with Python 3, no dependencies."""
from pathlib import Path
import math
import random
import struct
import zlib

ART = Path(__file__).resolve().parents[1] / "Assets/Art/Survival"
SIZE = 32
CLEAR = (0, 0, 0, 0)


def color(hexcode):
    return (*bytes.fromhex(hexcode), 255)


def canvas(fill=CLEAR):
    return [[fill] * SIZE for _ in range(SIZE)]


def stamp(image, x, y, drawing, palette):
    for dy, row in enumerate(drawing.strip("\n").splitlines()):
        for dx, char in enumerate(row):
            if char != "." and 0 <= x + dx < SIZE and 0 <= y + dy < SIZE:
                image[y + dy][x + dx] = palette[char]


def outlined(image):
    result = [row[:] for row in image]
    for y in range(SIZE):
        for x in range(SIZE):
            if image[y][x] != CLEAR:
                for nx, ny in ((x-1,y), (x+1,y), (x,y-1), (x,y+1)):
                    if 0 <= nx < SIZE and 0 <= ny < SIZE and image[ny][nx] == CLEAR:
                        result[ny][nx] = color("191422")
    return result


def png(name, frames):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
    height = len(frames[0])
    width = sum(len(frame[0]) for frame in frames)
    rows = b"".join(b"\0" + bytes(c for frame in frames for px in frame[y] for c in px) for y in range(height))
    header = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    (ART / (name + ".png")).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
        + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


# Heads, torsos and held objects are drawn separately so motion can offset each part.
# Palette keys: S shadow, M midtone, L light, H highlight, D dark detail, G gold, E eye.
CHARACTERS = {
"Mage": (
    "312147 694085 a766d1 dda5ec 241d35 deaa69 75f6ec",
    (5, 2, """
.........GG....
.......LLMMG...
.....LLLMMMM...
....LLMMMMMSS..
...LMMMMMMLLLS.
..LMMMMMLSSDDDS
..MMMMLSSDDDEED
...MMLSDSDDDDDD
....SSMMSSSDSS.
.....SLLMMSS...
"""),
    (5, 12, """
......LLMMM....
....LLMMMLLMS..
...LMMMMLLMMLS.
..LMMSSMMMMSMMS
..MMSSMMGGMSSGG
...SSMGGHHGGSS.
....SMMLGSMMS..
...SMMMLGSMMS..
...SMLMLGSMMS..
..SMLMMLGSMMLS.
.SMLMMMLGSSMMLS
SMMSSMLGGGSSMMS
SSSGGSSSSSSGGSS
"""),
    (23, 3, """
...L..
..LHE.
.SEEH.
..MEL.
.GGMG.
..SG..
..DG..
..DG..
..DG..
..DG..
..DG..
..DG..
..HG..
..DG..
..DG..
..DG..
..DG..
..DG..
..DG..
..DG..
..SG..
""")),
"Grunt": (
    "284445 558552 91b75b c2d583 29282d a88a66 f9e98d",
    (7, 4, """
.....LLMMM.....
...LLHHLLMMM...
..LLLMMMMLLMS..
..LMMDMMMLHHLS.
.SMMDDMMMMMSSS.
.SMMMLMMSSDEDD.
..MMMLMMSMDDMM.
...MMLMMMMDSSS.
....SMMSSGDDHG.
.....SSMMMGGG..
"""),
    (4, 13, """
....LLMMMSSS.....
..LLLMGSMMLLMS...
..LMMGGMMHMLMMS..
.SMMSDGSSHHSMML..
.MMS.GGSMMS.SMM..
.LMS.SDGGSMM.MLL.
.LMS.SMMSGGM..MHL
.HMS.SGGGSSS..LL.
..M.SSSDDGGSS....
....SSSDGDSSS....
....SMMDDDMMS....
....SMM..SMMS....
"""),
    (0, 0, "")),
"Runner": (
    "772636 c94931 f58b36 ffd373 37243c d79864 fff39b",
    (8, 5, """
.GG........HG..
..HG......HG...
..GHG..LLHH....
...SMLLLMLMM...
..LLLMMMMMMLS..
..LMMMSSMLLMLS.
...MMSDDSSSEED.
...MMMSMMDSLLL.
....SMSSDDDDHH.
.....SSMMLHGG..
"""),
    (5, 14, """
......LMMMS.....
.....LMLLMMS....
....LMMMLLMMMS..
..SMMMSLLMM.MLS.
..MLS..MMSS..LL.
..HS..MMGGS...H.
.....SMMDDM.....
...SSMMLSSMS....
..SMMMS..MMLS...
..MSM.....MLS...
..MS.......MH...
"""),
    (1, 14, """
..L...
.LHL..
.LM...
..MS..
..MS..
...MS.
....MS
""")),
"Brute": (
    "343447 5c6573 92a2aa d2c6ac 242333 ba8958 ffad43",
    (7, 2, """
..G..........H..
..GG..LLL...HG..
...GMHHLLLMHG...
....LLLGLMMM....
...LMLLGLMMMS...
...MLLLGLMMMM...
...SSDDDGDDEES..
....MSSGGDSSM...
.....LLGLMMMS...
.....SMLMSSS....
"""),
    (2, 11, """
....GHLLLGGGGLLLGG....
..HHLLLGMMLLLMMLHLHG..
.GLLMMGSLLGMLMMLMLMGG.
GLLMMGSSMLGMMMSMLMMMG.
GMMMGS.MLGMMMSS.GGMMG.
.SSSS..SGGGGGGS..SSSS.
.LLM...MLGLLGMS...LMLS
.LMMS..MGMLMGMS..GMMMS
.GSSG..GGGHHGGG..GSSGS
.LMLS.SSMGGGSSMS.LLMMS
..SSS.MMLGSGMLMS..SSS.
.....SMLMGSGMMLS......
.....SMMMS.SMMLS......
.....SSSS...SSSS......
"""),
    (24, 11, """
...G...
..GLHG.
.GMLLHG
.SMMDMG
.SMMDMG
..GGGG.
...GM..
...GM..
...GM..
...GM..
...GM..
...GM..
"""))
}


def character(name):
    colors, head, body, prop = CHARACTERS[name]
    palette = dict(zip("SMLHDGE", map(color, colors.split())))
    frames = []
    for i in range(8):
        phase = i % 4
        walk = i >= 4
        lift = (0, -1, 0, 1)[phase] if walk else (0, 0, -1, -1)[phase]
        stride = (0, 2, 0, -2)[phase] if walk else 0
        img = canvas()
        for x, step in ((9, -stride), (17, stride)):
            # The passing poses alternate which near boot lifts; both strides read at 1x.
            raised = int(step > 0 or (walk and phase == 2 and x == 17))
            stamp(img, x + step, 24 - raised, "SSMS\nSMML\nSDDD\nSDGGG", palette)
        x, y, shape = body
        stamp(img, x, y + lift, shape, palette)
        x, y, shape = head
        stamp(img, x + (1 if walk and phase == 1 else 0), y + lift, shape, palette)
        x, y, shape = prop
        stamp(img, x, y + (0, -1, 0, 1)[phase], shape, palette)
        # A blink or a glint separates the two resting poses with the same body height.
        if not walk and phase in (1, 3):
            for row in img:
                for j, px in enumerate(row):
                    if px == palette["E"]:
                        row[j] = palette["G"] if phase == 3 else palette["H"]
        frames.append(outlined(img))
    return frames


def items():
    entries = [
        ("MagicBolt", "46255e 864bb4 c881ef fbe7ff", 1, 11, """
.S......M....................
..SM...MLM....SSSMMM.........
....ML..MM.SSMMLLLLLMS.......
.S....MSSMMLLLLHHHHHLLMM.....
..MMSSMMLLLLLHHHHHHHHLLLMMS..
.SSSMMLLLLLHHHHHHHHHHHLLLLLMS
...SSMMMLLLLLHHHHHHHHLLLMMS..
..MM...SSSMMLLLHHHLLLMMS.....
.S....MM...SSMMLLLMMS........
.....M......SSSSSS...........
"""),
        ("EnchantedSword", "503756 8495ad d3edf0 fff6d7", 1, 12, """
........H.....................
.......LH.....................
.......LM....LLLLLLLLLLLLLL...
.HM....LMLLLLLHHHHHHHHHHHHHLL.
.HLMLMLHHHHHHHHHHHHHHHHHHHHHHL
.HMSSSMLMMLLLLLLLLLLLLLLLLLM..
.......MS.....................
.......ML.....................
........L.....................
"""),
        ("ExperienceCrystal", "0b566d 098fa5 3ee5ea c4ffff", 6, 7, """
..........H..........
........LHHL.........
......MLHHHLL........
.....MLLHHHLLM.......
...MMLLLHHHLLLM......
..MMLLLLHHHLLLLM.....
.MMLLLLLHHHLLLLMM....
SMMMMMLLHHHLLMMMMM...
.SSSMMMLHHLLMMMMMS...
..SSSSMMLHLLMMMMS....
...SSSSMMLLMMMMS.....
....SSSSMLLMMMS......
.....SSSMLLMMS.......
......SSMLMMS........
.......SMLMS.........
........MLS..........
.........L...........
""")]
    for name, colors, x, y, drawing in entries:
        img = canvas()
        stamp(img, x, y, drawing, dict(zip("SMLH", map(color, colors.split()))))
        png(name, [outlined(img)])


def arcane_seal():
    # A transparent seal with eight spearhead runes. Its outer edge is the damage circle.
    side = 128
    img = [[CLEAR] * side for _ in range(side)]
    for y, row in enumerate(img):
        for x in range(side):
            dx, dy = x + .5 - side / 2, y + .5 - side / 2
            radius = math.hypot(dx, dy)
            angle = math.atan2(dy, dx)
            sector = (angle + math.pi / 8) % (math.pi / 4) - math.pi / 8
            tangent = abs(math.sin(sector) * radius)
            if 61.5 <= radius < 63 and abs(sector) < .31:
                row[x] = color("ffda7c")
            elif 55 <= radius < 56.5 and .12 < abs(sector) < .29:
                row[x] = color("c48948")
            elif 49 < radius < 63 and tangent + abs(radius - 57) * .55 < 3.8:
                row[x] = color("ffefb1") if tangent < 1.2 else color("e5ac56")
    png("ArcaneSeal", [img])


def ground():
    frames = []
    for i in range(8):
        rng = random.Random(1904 + i)
        base, dark, light = ("252b30", "24282c", "33373a") if i in (3, 4) else ("20302e", "1d2b2a", "2b3c34")
        img = canvas(color(base))
        for _ in range(60):
            x, y = rng.randrange(32), rng.randrange(32)
            tone = color(rng.choice((dark, light)))
            for j in range(rng.randrange(1, 5)):
                img[y][(x+j) % 32] = tone
        accents = [
            "...l\n..ld...l\n..ld..ld\n.dld.ld\n..ddddd",        # fern
            "....lll\n..llmmlld\n.lmmmmmmd\n..dddddd",          # slate
            "...llmmddd\n.llmmdmllmd\n.mmmddmmmm\n..ddddddd",  # fallen masonry
        ]
        if i >= 5:
            stamp(img, 9, 13, accents[i-5], dict(zip("lmd", map(color, ("49624b", "3d4948", "293234")))))
        frames.append(img)
    # Mossy stone coping in the outside quarter of each perimeter cell.
    edge = [row[:] for row in frames[1]]
    for y in range(7):
        for x in range(32):
            seam = x in (0, 16, 17)
            tint = "1a2126" if seam or y == 6 else ("647065" if y == 1 else ("38494a" if y > 3 else "4e5b54"))
            edge[y][x] = color(tint)
    # Carved keystones interrupt the coping. Ivy spills inward over chipped faces.
    stone = dict(zip("shblf",map(color, ("20292b","85907b","56645c","4b674c","69815b"))))
    stamp(edge,3,0,"..hhhhh..\n.hbbhbbh.\n.bbhbhbb.\n..bbhbb..\n...bbb...\n....s....",stone)
    stamp(edge,18,2,"..lffll...\n.llfllfl..\nll.ll..ll.\n.l..ll..l.\n.l..fl....\n..l..l....\n.....ll...",stone)
    corner = [row[:] for row in edge]
    for y in range(32):
        for x in range(7):
            if y > x:
                corner[y][x] = edge[x][y]
    for tile in (edge, corner):
        for _ in range(4):
            frames.append(tile)
            tile = [list(row) for row in zip(*tile[::-1])]
    # Quiet silhouettes and a shared cool shadow keep combat sprites in the foreground.
    palette = dict(zip("smbhlfgcr", map(color, (
        "1c292c","394648","50605d","748076","4e6750","62815a","938493","625871","aa98ae"))))
    motifs = [
        # Lichen-covered flagstones in two broken courses.
        ".....lllllllllllll....hhhhhhhh..\n...lblllllllllllllb..bbbbbbbbbb.\n..bbbbbbbbbbbbbmbb..bbbbbbmbbb..\n..mmmmmbbbbbmmmmm..mmlllmmmmmm..\n...sssssssssssss....ssssssssss..",
        # A flower clump, fly agarics and broad-leaf bush.
        "....g..g......g....\n...glg..f....gcg...\n....l..fgf....l....\n..l.l...l..l..l.l..\n...lll..l.l..lll...",
        ".....ccc...........\n...cgccgc...ccc....\n..cccccccc.cgccc...\n....hh.....ccccc...\n....bm......hb.....\n...llml....llml....",
        "......llllf........\n...lllfflll..lll...\n..lffllllmmllffll..\n.lllmmlllffllllmml.\n..mmmmllmmllllmmm..\n....mmmmmsmmmms....\n......ssssssss.....",
        # Ruin fragments, fluted column stump, violet crystal and a split boulder.
        ".....hhhhh..bbb......\n..hhhbbbbb.bbmbbb....\n..bblbbmbb.bbmmbbhhh.\n..bbmmmmbm.mmmbbbbmb.\n..mmlmmmms.mmmmmmmbb.\n..ssssssss..ssssssss.",
        ".....hlhhh..hh.....\n...llbbbbb.hbbbh...\n...bbbbbbbmbbbbm...\n....bhmbbmbbhmm....\n....bhmbbmbbhmm....\n....blmbbmbbhmm....\n....blmbbmbbhmm....\n...hhbbbbbbbbbbh...\n..bbbllbbbbbmbbbb..\n..mmmlmmmmmmmmmmm..\n...sssssssssssss...",
        "........c..........\n.......grc.........\n.......rcm....c....\n....c..ccm...rc....\n...rcm.ccm..rcm....\n...ccm.ccm..ccm....\n....cm.ccm.cmm.....\n....bbbbmmmbbb.....\n.....ssssssss......",
        ".......hhhbbbb.....\n....hhhbbbbmmbbb...\n..llbbbbbbmmbbbbb..\n..bbllbbbbmbbbmmm..\n...bbmmmmmbbmmmm...\n....mmmmmmsmmm.....\n.....ssssssss......"
    ]
    for i, motif in enumerate(motifs):
        img = [row[:] for row in frames[i % 3]]
        if i == 0:
            for x, y in ((0,0),(-8,8),(22,9),(0,17),(-9,25),(23,25)):
                stamp(img,x,y,motif,palette)
        else:
            stamp(img, 5, 16 - len(motif.splitlines())//2, motif, palette)
        frames.append(img)
    # Distinct packed earth with roots and small stones; no hard rectangular outline.
    for i in (0, 1):
        rng = random.Random(440+i)
        img = canvas(color(("393832","383731")[i]))
        for _ in range(48):
            x,y = rng.randrange(32),rng.randrange(32)
            stamp(img,x,y,rng.choice(("mm","bbb","lm","s")),palette)
        frames.append(img)
    return frames


if __name__ == "__main__":
    ART.mkdir(parents=True, exist_ok=True)
    for name in CHARACTERS:
        png(name, character(name))
    items()
    arcane_seal()
    png("ForestFloor", ground())
