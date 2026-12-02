"""Rebuild Survival Arena's original synthesized mono WAVs and two UI borders."""
from array import array
import math
from pathlib import Path
import random
import struct
import sys
import wave
import zlib

OUT = Path(__file__).resolve().parents[1] / "Assets/Presentation"
RATE = 22050
TAU = 2 * math.pi


def wav(name, samples):
    data = array("h", (round(32767 * max(-1, min(1, x))) for x in samples))
    if sys.byteorder != "little":
        data.byteswap()
    with wave.open(str(OUT / (name + ".wav")), "wb") as f:
        f.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        f.writeframes(data.tobytes())


def cue(name, notes, slide, grit, length):
    rng = random.Random(name)
    audio = [0.] * int((length + .1 * (len(notes) - 1)) * RATE)
    for j, pitch in enumerate(notes):
        offset = int(j * .1 * RATE)
        phase = 0.
        for i in range(int(length * RATE)):
            t = i / RATE
            u = t / length
            phase += TAU * pitch * (1 + slide * u) / RATE
            env = min(1, t / .005) * (1-u)**2 * math.exp(-2*u)
            tone = .69 * math.sin(phase) + .20 * math.sin(2*phase) + .11 * math.sin(3.01*phase)
            audio[offset+i] += .48 * env * ((1-grit)*tone + grit*rng.uniform(-1,1))
    wav(name, audio)


def night_watch():
    """32 bars in D minor at 115 BPM. Tails and chamber reflections wrap into bar one."""
    from functools import lru_cache
    beat = 60 / 115
    length = round(128 * beat * RATE)
    mix = array("f", [0]) * length

    @lru_cache(maxsize=None)
    def voice(instrument, midi, beats):
        freq = 440 * 2 ** ((midi - 69) / 12)
        gate = beat * beats
        release = {"viol": .16, "harp": .19, "bass": .08, "choir": .28,
                   "drum": .09, "rim": .04}[instrument]
        attack = {"viol": .036, "harp": .005, "bass": .014, "choir": .19,
                  "drum": .003, "rim": .002}[instrument]
        samples = array("f")
        for i in range(round((gate + release) * RATE)):
            t = i / RATE
            phase = TAU * freq * t
            amp = min(1, t/attack) * max(0, 1-max(0,t-gate)/release)**2
            if instrument == "viol":
                phase += .095 * math.sin(TAU*5.1*t) * min(1,t*4)
                tone = (.67*math.sin(phase)+.2*math.sin(2*phase)+.13*math.sin(3*phase)) * (.7+.3*math.exp(-4*t))
            elif instrument == "harp":
                tone = math.exp(-5*t)*(math.sin(phase)+.28*math.exp(-8*t)*math.sin(2*phase))
            elif instrument == "bass":
                tone = math.exp(-1.8*t)*(.84*math.sin(phase)+.16*math.sin(2*phase))
            elif instrument == "choir":
                tone = .65*math.sin(phase)+.35*math.sin(phase*1.002)
            elif instrument == "drum":
                tone = math.exp(-12*t)*math.sin(TAU*(50*t+.95*(1-math.exp(-18*t))))
            else:
                tone = math.exp(-35*t)*(.7*math.sin(phase)+.3*math.sin(phase*2.57))
            samples.append(amp*tone)
        return samples

    def note(at, instrument, pitch, duration, gain):
        start = round(at * beat * RATE) % length
        sample = voice(instrument,pitch,duration)
        for i, value in enumerate(sample):
            mix[(start+i) % length] += gain*value

    # Dm, Bb, F, C, Gm, Dm/F, Bb, A. Each phrase answers the first two bars.
    harmony = [(38,53,57,62),(34,53,58,62),(41,53,57,60),(36,52,55,60),
               (43,55,58,62),(41,53,57,62),(34,53,58,62),(33,52,57,61)]
    melody = [(69,72,74,69),(70,69,65,62),(69,72,77,76),(74,72,67,64),
              (67,70,74,77),(76,74,69,65),(70,74,72,70),(69,64,67,73)]
    for bar in range(32):
        section, degree = divmod(bar,8)
        root, *chord = harmony[degree]
        start = 4*bar
        for pitch in chord:
            note(start,"choir",pitch,3.83,.026)
        for t, pitch in ((0,root),(1.5,root+12),(2,root+7),(3.5,root+12)):
            note(start+t,"bass",pitch,.43 if t%1 else 1.05,.16 if t==0 else .11)
        for k in range(8):
            pitch = chord[(0,1,2,1,0,2,1,2)[k]] + (12 if k in (3,7) else 0)
            note(start+k/2,"harp",pitch,.43,.082 if k%2==0 else .06)
        for t in (0,2,3.5) if section in (1,3) else (0,2):
            note(start+t,"drum",38,.28,.16 if t==0 else .10)
        for t in (1,3):
            note(start+t,"rim",62,.13,.065)
        line = list(melody[degree])
        if section == 2: line = [p-12 for p in line]
        if section in (1,3) and degree in (2,4,6): line[2] += 5
        for t, duration, pitch in zip((0,1.5,2,3), (1.33,.44,.82,.84),line):
            note(start+t,"viol",pitch,duration,.21)
            if section == 3: note(start+t,"harp",pitch+12,.37,.05)
    # Circular early reflections give each instrument a common acoustic space.
    delay = round(.157*RATE)
    return (.84*(value+.15*mix[(i-delay)%length]+.07*mix[(i-2*delay)%length])
            for i,value in enumerate(mix))


def border(name, size, pixel):
    def chunk(tag, data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    rows = b"".join(b"\0"+bytes(c for x in range(size) for c in pixel(x,y)) for y in range(size))
    (OUT/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",size,size,8,6,0,0,0))
        +chunk(b"IDAT",zlib.compress(rows,9))+chunk(b"IEND",b""))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for spec in [
        ("Bolt",[850],-.76,.05,.16), ("Blade",[1300],-.68,.48,.12),
        ("Pulse",[110,220],.45,.03,.45), ("Wound",[160],-.62,.58,.13),
        ("Death",[126,80],-.72,.38,.28), ("PlayerHurt",[185,138],-.35,.21,.27),
        ("Pickup",[880,1320],.08,.01,.12), ("Level",[330,440,554,660],.02,0,.45),
        ("Choose",[554,830],-.04,0,.28), ("Victory",[330,415,494,660,830],.01,0,.6),
        ("Defeat",[247,220,165,123],-.08,.02,.65), ("Click",[710],-.40,.03,.065)]:
        cue(*spec)
    wav("NightWatch", night_watch())

    def frame(x,y):
        d=min(x,y,23-x,23-y)
        if d==0: return (63,51,48,255)
        if d==1: return (202,170,113,255)
        if min(x,23-x)+min(y,23-y)<8: return (226,196,134,255)
        if d==2: return (102,88,77,255)
        return (44,43,54,255)
    border("BronzeFrame",24,frame)
    border("HitEdge",64,lambda x,y:(170,26,48,round(184*max(0,1-min(x,y,63-x,63-y)/26)**2)))
