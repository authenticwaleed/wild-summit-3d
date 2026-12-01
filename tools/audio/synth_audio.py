#!/usr/bin/env python3
"""
Wild Summit 3D — original procedural audio (D-52). Standard library only; deterministic (seeded).
Every sound is synthesised from scratch here, so the project owns it outright (no samples, no third-party audio).

Usage:  python3 -I tools/audio/synth_audio.py <output_dir> [--only-steps]
Writes 22.05 kHz 16-bit mono WAVs: island theme loop, ocean + jungle ambience loops, jump, land,
3 grab variants, 6×4 footstep variants (sand/grass/rock/wood; layered heel + toe + texture, D-77), pickup, checkpoint, level-complete jingle, UI click,
trap creak + surge rumble (D-64).
"""
import math, random, struct, sys, wave, os
from array import array

SR = 22050
TAU = 2 * math.pi


def write_wav(path, buf, peak=0.85):
    m = max(1e-9, max(abs(x) for x in buf))
    g = peak / m
    data = array('h', (int(max(-1.0, min(1.0, x * g)) * 32767) for x in buf))
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f"  {os.path.basename(path):28s} {len(buf) / SR:6.2f}s")


def table(harmonics, n=4096):
    """One-cycle wavetable from (multiple, amplitude) pairs."""
    t = array('f', [0.0]) * n
    for i in range(n):
        ph = TAU * i / n
        t[i] = sum(a * math.sin(h * ph) for h, a in harmonics)
    m = max(abs(x) for x in t) or 1.0
    for i in range(n): t[i] /= m
    return t


def note_hz(name_octave):
    names = {'C': -9, 'C#': -8, 'D': -7, 'D#': -6, 'E': -5, 'F': -4, 'F#': -3, 'G': -2, 'G#': -1, 'A': 0, 'A#': 1, 'B': 2}
    n, o = name_octave[:-1], int(name_octave[-1])
    return 440.0 * 2 ** ((names[n] + (o - 4) * 12) / 12)


def add_voice(buf, start_s, dur_s, hz, amp, tab, attack=0.005, decay=None, release=0.05, wrap=True, detune=0.0):
    """Adds a wavetable voice. decay: exponential decay rate (1/s) or None for sustain + release."""
    n = len(tab); L = len(buf)
    start = int(start_s * SR); count = int((dur_s + release) * SR)
    inc = hz * (1 + detune) * n / SR
    ph = random.random() * n
    a_n = max(1, int(attack * SR)); d_n = int(dur_s * SR); r_n = max(1, int(release * SR))
    for i in range(count):
        if i < a_n: env = i / a_n
        elif decay is not None: env = math.exp(-decay * (i - a_n) / SR)
        else: env = 1.0
        if i > d_n: env *= max(0.0, 1 - (i - d_n) / r_n)
        if env < 1e-4 and i > a_n: break
        j = start + i
        if j >= L:
            if not wrap: break
            j %= L
        buf[j] += amp * env * tab[int(ph) % n]
        ph += inc


def lowpass(buf, a):
    y = 0.0
    for i in range(len(buf)):
        y += a * (buf[i] - y); buf[i] = y
    return buf


def noise(n, seed):
    r = random.Random(seed)
    return array('f', (r.uniform(-1, 1) for _ in range(n)))


def env_apply(buf, attack_s, decay_rate):
    a = max(1, int(attack_s * SR))
    for i in range(len(buf)):
        buf[i] *= (i / a) if i < a else math.exp(-decay_rate * (i - a) / SR)
    return buf


def mix(dst, src, offset=0, gain=1.0):
    for i, x in enumerate(src):
        if offset + i < len(dst): dst[offset + i] += x * gain
    return dst


def crossfade_loop(buf, fade_s):
    """Make a seamless loop: fade the tail into the head and drop the tail."""
    f = int(fade_s * SR); L = len(buf) - f
    out = array('f', buf[:L])
    for i in range(f):
        t = i / f
        out[i] = buf[L + i] * (1 - t) + out[i] * t
    return out


# ---------------------------------------------------------------- music: "Island Morning" (original)
def island_theme():
    random.seed(7)
    bpm = 92; beat = 60 / bpm; bar = 4 * beat; bars = 16
    buf = array('f', [0.0]) * int(bars * bar * SR)
    pad_t = table([(1, 1), (2, 0.45), (3, 0.22), (4, 0.12), (5, 0.06)])
    bass_t = table([(1, 1), (2, 0.25), (3, 0.08)])
    mar_t = table([(1, 1), (2, 0.18), (4, 0.32), (10, 0.06)])
    kal_t = table([(1, 1), (3, 0.12), (5.4, 0.08)])
    chords = ['C', 'Am', 'F', 'G', 'C', 'Am', 'Dm', 'G', 'F', 'G', 'Em', 'Am', 'F', 'G', 'C', 'C']
    tones = {'C': ['C', 'E', 'G'], 'Am': ['A', 'C', 'E'], 'F': ['F', 'A', 'C'], 'G': ['G', 'B', 'D'], 'Dm': ['D', 'F', 'A'], 'Em': ['E', 'G', 'B']}
    root_oct = {'C': 3, 'Am': 2, 'F': 2, 'G': 2, 'Dm': 3, 'Em': 3}
    penta = ['C', 'D', 'E', 'G', 'A']
    rhythms = [[0, 1, 1.5, 2, 3], [0, 0.5, 1, 2, 2.5, 3], [0, 1.5, 2, 3, 3.5], [0, 1, 2, 2.5]]
    # motif A / A' / B / A (memorable repetition)
    motif = {}
    for b in range(4):
        rh = rhythms[b % len(rhythms)]
        notes = []
        for k, pos in enumerate(rh):
            ct = tones[chords[b]]
            n = ct[k % len(ct)] if pos in (0, 2) else random.choice(penta)
            notes.append((pos, n, 5 if n not in ('A',) else 4 + (1 if random.random() < 0.6 else 0)))
        motif[b] = notes
    for b in range(bars):
        t0 = b * bar
        ch = chords[b]
        # pad (two detuned layers, slow attack, release overlapping the next bar; wraps for a seamless loop)
        for nn in tones[ch]:
            hz = note_hz(nn + str(4 if nn in ('C', 'D', 'E') else 3))
            add_voice(buf, t0, bar, hz, 0.055, pad_t, attack=0.7, release=0.9, detune=0.003)
            add_voice(buf, t0, bar, hz, 0.045, pad_t, attack=0.9, release=0.9, detune=-0.003)
        # bass on 1 and 3, pickup on 4&
        rhz = note_hz(tones[ch][0] + str(root_oct[ch]))
        for pos, amp in ((0, 0.24), (2, 0.18), (3.5, 0.10)):
            add_voice(buf, t0 + pos * beat, beat * 0.9, rhz, amp, bass_t, attack=0.01, decay=2.2, release=0.08)
        # kalimba arpeggio on off-beats
        for k, pos in enumerate((0.5, 1.5, 2.5, 3.5)):
            nn = tones[ch][k % 3]
            add_voice(buf, t0 + pos * beat, 0.5, note_hz(nn + '5'), 0.05, kal_t, attack=0.004, decay=6.0, release=0.05)
        # marimba melody
        phrase = b % 16
        src = motif[phrase % 4]
        if 8 <= phrase < 12:   # B section: same rhythm a third higher in the pentatonic
            src = [(p, penta[(penta.index(n) + 2) % 5] if n in penta else n, o) for p, n, o in src]
        if phrase == 15:       # ending: resolve on C
            src = [(0, 'G', 5), (1, 'E', 5), (2, 'C', 5)]
        for pos, nn, octv in src:
            add_voice(buf, t0 + pos * beat, 0.9, note_hz(nn + str(octv)), 0.20, mar_t, attack=0.003, decay=4.5, release=0.05)
        # shaker on eighths (accent 2 & 4)
        for e in range(8):
            n = noise(int(0.05 * SR), b * 100 + e)
            prev = 0.0
            for i in range(len(n)):
                x = n[i]; n[i] = x - prev; prev = x          # crude high-pass
            env_apply(n, 0.002, 60)
            g = 0.035 if e in (2, 6) else 0.018
            mix(buf, n, int((t0 + e * beat / 2) * SR), g)
    lowpass(buf, 0.75)
    return buf


# ---------------------------------------------------------------- ambience
def ocean_loop():
    L = int(22 * SR); r = random.Random(11)
    buf = array('f', [0.0]) * L
    brown = 0.0; hiss_lp = 0.0
    for i in range(L):
        t = i / SR
        w = r.uniform(-1, 1)
        brown = 0.985 * brown + 0.06 * w
        swell = 0.55 + 0.45 * math.sin(TAU * t / 6.6) ** 2
        hiss_lp += 0.35 * (w - hiss_lp)
        foam = max(0.0, math.sin(TAU * t / 6.6 - 0.6)) ** 6
        buf[i] = brown * swell * 1.4 + (w - hiss_lp) * 0.18 * foam
    lowpass(buf, 0.5)
    return crossfade_loop(buf, 2.0)


def jungle_loop():
    L = int(26 * SR); r = random.Random(23)
    buf = array('f', [0.0]) * L
    lp = 0.0
    for i in range(L):
        t = i / SR
        lp += 0.02 * (r.uniform(-1, 1) - lp)
        buf[i] = lp * (0.6 + 0.4 * math.sin(TAU * t / 9.0)) * 2.5   # soft wind in the canopy
    sine = table([(1, 1)])
    for _ in range(26):  # birds: short chirp phrases
        t0 = r.uniform(0, 24); base = r.choice([1900, 2400, 3100, 3600]); kind = r.randint(0, 2)
        for k in range(r.randint(2, 5)):
            st = t0 + k * (0.12 if kind else 0.2)
            dur = 0.07 if kind else 0.14
            n = int(dur * SR); ph = 0.0
            for i in range(n):
                f = base * (1 + (0.35 if kind == 0 else -0.2) * i / n) * (1 + 0.04 * math.sin(TAU * 32 * i / SR))
                env = math.sin(math.pi * i / n) ** 2
                j = int(st * SR) + i
                if j < L: buf[j] += 0.07 * env * sine[int(ph) % len(sine)]
                ph += f * len(sine) / SR
    return crossfade_loop(buf, 2.0)


# ---------------------------------------------------------------- sound effects
def sfx_jump():
    n = int(0.28 * SR); b = noise(n, 1); y = 0.0
    for i in range(n):
        a = 0.04 + 0.4 * (i / n)                 # rising "whoosh"
        y += a * (b[i] - y); b[i] = y * math.sin(math.pi * i / n) ** 1.5
    tone = array('f', [0.0]) * n
    add_voice(tone, 0.0, 0.12, 180, 0.25, table([(1, 1)]), attack=0.004, decay=25, release=0.02, wrap=False)
    return mix(b, tone)


def sfx_land():
    n = int(0.3 * SR); out = array('f', [0.0]) * n
    add_voice(out, 0.0, 0.2, 62, 0.9, table([(1, 1), (2, 0.2)]), attack=0.002, decay=16, release=0.05, wrap=False)
    nb = lowpass(noise(int(0.1 * SR), 2), 0.12); env_apply(nb, 0.002, 40)
    return mix(out, nb, 0, 1.6)


def sfx_grab(seed):
    n = int(0.13 * SR); b = noise(n, 30 + seed)
    lo = 0.0; hi = 0.0
    for i in range(n):
        lo += 0.5 * (b[i] - lo); hi += 0.06 * (b[i] - hi); b[i] = lo - hi    # band-pass grit
    env_apply(b, 0.003, 38 + seed * 6)
    knock = array('f', [0.0]) * n
    add_voice(knock, 0.0, 0.04, 150 + seed * 25, 0.5, table([(1, 1), (2, 0.3)]), attack=0.001, decay=55, release=0.01, wrap=False)
    return mix(b, knock)


# ---------------------------------------------------------------- footsteps (D-77: layered heel + toe + surface texture)
def _onepole(buf, a):
    out = array('f', buf); y = 0.0
    for i in range(len(out)):
        y += a * (out[i] - y); out[i] = y
    return out


def bandnoise(n, seed, lo, hi):
    """Noise between two one-pole corners (lo < hi, 0..1): hi-passed by lo, low-passed by hi."""
    b = noise(n, seed)
    return array('f', (h - l for h, l in zip(_onepole(b, hi), _onepole(b, lo))))


def thump(n, hz0, hz1, amp, decay, start=0):
    """Pitch-dropping sine body (the weight of the foot)."""
    out = array('f', [0.0]) * n; ph = 0.0
    for i in range(start, n):
        k = (i - start) / SR
        hz = hz1 + (hz0 - hz1) * math.exp(-k * 60.0)
        ph += TAU * hz / SR
        out[i] = amp * math.sin(ph) * math.exp(-decay * k) * min(1.0, k / 0.002)
    return out


def crackles(n, seed, rate, dur, lo, hi, amp, start=0):
    """Sparse little grains (sand crunch, gravel grit)."""
    r = random.Random(seed); out = array('f', [0.0]) * n
    grains = int(rate * dur)
    for _ in range(grains):
        pos = start + int(r.uniform(0, dur) * SR * r.uniform(0.3, 1.0))
        g = bandnoise(int(0.004 * SR), r.randint(0, 1 << 30), lo, hi)
        a = amp * r.uniform(0.3, 1.0) * math.exp(-3.0 * (pos - start) / max(1, dur * SR))
        for i, x in enumerate(g):
            if pos + i < n: out[pos + i] += a * x * math.exp(-i / (0.0012 * SR))
    return out


def shaped(buf, attack_s, decay_rate, start=0):
    out = array('f', [0.0]) * len(buf); a = max(1, int(attack_s * SR))
    for i in range(start, len(buf)):
        j = i - start
        out[i] = buf[i] * ((j / a) if j < a else math.exp(-decay_rate * (j - a) / SR))
    return out


def sfx_step(surface, seed):
    r = random.Random(seed * 7919 + len(surface))
    toe = int(r.uniform(0.045, 0.07) * SR)            # heel, then the ball of the foot
    if surface == 'sand':
        n = int(0.26 * SR); out = array('f', [0.0]) * n
        mix(out, thump(n, 95 + r.uniform(-8, 8), 62, 0.45, 34))
        mix(out, shaped(bandnoise(n, seed, 0.02, 0.16), 0.006, 26), gain=0.5)            # soft squish
        mix(out, crackles(n, seed + 1, 900, 0.11, 0.35, 0.85, 0.55))                    # crunchy grains
        mix(out, crackles(n, seed + 2, 500, 0.08, 0.35, 0.85, 0.35, start=toe))
        mix(out, shaped(bandnoise(n, seed + 3, 0.02, 0.18), 0.004, 34, start=toe), gain=0.3)
        return out
    if surface == 'grass':
        n = int(0.28 * SR); out = array('f', [0.0]) * n
        mix(out, thump(n, 105 + r.uniform(-10, 10), 70, 0.32, 42))
        mix(out, shaped(bandnoise(n, seed, 0.12, 0.6), 0.009, 18), gain=0.55)             # swish of blades
        for k in range(3):                                                                # leaf rustles
            st = int(r.uniform(0.015, 0.14) * SR)
            mix(out, shaped(bandnoise(n, seed + 10 + k, 0.3, 0.9), 0.003, 60, start=st), gain=0.22 * r.uniform(0.6, 1.0))
        mix(out, thump(n, 90, 65, 0.16, 50, start=toe))
        return out
    if surface == 'wood':
        n = int(0.3 * SR); out = array('f', [0.0]) * n
        f = 205 + r.uniform(-20, 20)
        for mult, amp, dec in ((1.0, 0.42, 26), (2.31, 0.2, 40), (3.93, 0.1, 65)):   # hollow plank knock
            mix(out, thump(n, f * mult * 1.08, f * mult, amp, dec))
            mix(out, thump(n, f * mult * 1.05, f * mult, amp * 0.5, dec * 1.2, start=toe))
        mix(out, shaped(bandnoise(n, seed, 0.4, 0.95), 0.0005, 260), gain=0.35)          # contact click
        if seed % 3 == 0:                                                                 # an old board creaks now and then
            st = int(0.03 * SR); ph = 0.0
            for i in range(st, min(n, st + int(0.16 * SR))):
                k = (i - st) / SR; hz = 330 - 120 * k / 0.16 + 6 * math.sin(TAU * 38 * k)
                ph += TAU * hz / SR
                out[i] += 0.07 * (2 * ((ph / TAU) % 1.0) - 1) * math.sin(math.pi * k / 0.16)
        return out
    # rock / stone
    n = int(0.2 * SR); out = array('f', [0.0]) * n
    mix(out, shaped(bandnoise(n, seed, 0.45, 0.97), 0.0004, 320), gain=0.6)               # hard click
    f = 150 + r.uniform(-15, 15)
    mix(out, thump(n, f * 1.15, f, 0.42, 58)); mix(out, thump(n, f * 2.7, f * 2.6, 0.12, 80))
    mix(out, crackles(n, seed + 1, 350, 0.06, 0.5, 0.92, 0.3))                            # grit under the boot
    mix(out, shaped(bandnoise(n, seed + 2, 0.45, 0.97), 0.0004, 360, start=toe), gain=0.3)
    mix(out, thump(n, f * 1.1, f * 0.97, 0.2, 70, start=toe))
    return out


STEP_SURFACES = ('sand', 'grass', 'rock', 'wood')
STEP_VARIANTS = 6


def write_steps(W):
    for s in STEP_SURFACES:
        for k in range(STEP_VARIANTS): W(f'sfx_step_{s}_{k + 1}.wav', sfx_step(s, 100 * (k + 1) + len(s)), 0.7)


def bell(buf, start, hz, amp, decay=5.0):
    add_voice(buf, start, 0.8, hz, amp, table([(1, 1), (2.76, 0.45), (5.4, 0.18)]), attack=0.003, decay=decay, release=0.05, wrap=False)


def sfx_pickup():
    out = array('f', [0.0]) * int(0.6 * SR)
    bell(out, 0.0, note_hz('E6'), 0.5); bell(out, 0.07, note_hz('B6'), 0.45)
    return out


def sfx_checkpoint():
    out = array('f', [0.0]) * int(1.0 * SR)
    for k, n in enumerate(('C6', 'E6', 'G6')): bell(out, k * 0.11, note_hz(n), 0.45, 4.0)
    return out


def sfx_complete():
    out = array('f', [0.0]) * int(1.8 * SR)
    mar = table([(1, 1), (2, 0.18), (4, 0.32)])
    for k, n in enumerate(('C5', 'E5', 'G5', 'C6')):
        add_voice(out, k * 0.14, 0.9 if k == 3 else 0.4, note_hz(n), 0.35, mar, attack=0.003, decay=3.0 if k == 3 else 5.0, release=0.05, wrap=False)
    for n in ('C4', 'E4', 'G4'):
        add_voice(out, 0.42, 1.0, note_hz(n), 0.12, table([(1, 1), (2, 0.4), (3, 0.2)]), attack=0.05, release=0.3, wrap=False)
    return out


def sfx_creak():
    """Old wooden planks giving way (trap warning, D-64): a pitch-wobbling buzzy groan with grit, about 1.4 s."""
    n = int(1.4 * SR); out = array('f', [0.0]) * n
    rng = random.Random(77); ph = 0.0; grit = noise(n, 78)
    for i in range(n):
        t = i / SR
        hz = 95 + 35 * math.sin(TAU * 1.7 * t) + 18 * math.sin(TAU * 5.3 * t + 1.0)   # wobbling groan
        ph += hz / SR
        saw = 2.0 * (ph % 1.0) - 1.0
        stick = 1.0 if (int(t * 23) % 3 == 0) else 0.35                                   # stick-slip pulses
        env = min(1.0, t / 0.08) * (0.55 + 0.45 * math.sin(math.pi * min(1.0, t / 1.4)))
        out[i] = (0.55 * saw * stick + 0.25 * grit[i]) * env
    return lowpass(out, 0.35)


def sfx_rumble():
    """Deep surge rumble (waterfall hazard warning, D-64): low filtered noise + 40 Hz swell, about 2.2 s."""
    n = int(2.2 * SR); b = lowpass(lowpass(noise(n, 91), 0.05), 0.08)
    tone = array('f', [0.0]) * n
    add_voice(tone, 0.0, 2.2, 41, 0.6, table([(1, 1), (2, 0.35), (3, 0.1)]), attack=0.6, decay=None, release=0.4, wrap=False)
    out = mix(b, tone, 0, 0.8)
    for i in range(n):
        t = i / SR
        out[i] *= min(1.0, t / 0.9) * (1.0 - max(0.0, (t - 1.9) / 0.3))
    return out


def sfx_rockfall():
    """Rocks crashing onto the path (rockfall hazard, D-60): three heavy thuds over a gravel crunch, about 1.4 s."""
    n = int(1.4 * SR); out = array('f', [0.0]) * n
    crunch = lowpass(noise(n, 57), 0.3)
    hits = (0.0, 0.17, 0.42)
    for i in range(n):
        t = i / SR
        env = sum(math.exp(-(t - h) * 8.0) for h in hits if t >= h)
        out[i] = crunch[i] * min(1.0, env) * 0.7
    for h, hz in zip(hits, (54, 47, 60)):
        add_voice(out, h, 0.4, hz, 0.9, table([(1, 1), (2, 0.45), (3, 0.2)]), attack=0.002, decay=10, release=0.05, wrap=False)
    return out


def sfx_star(i):
    """Results star chime (D-67): a bright bell note, rising C6 -> E6 -> G6 for stars 1-3, with a soft sparkle."""
    hz = (1046.5, 1318.5, 1568.0)[i]
    n = int(0.75 * SR); out = array('f', [0.0]) * n
    bell = table([(1, 1.0), (2, 0.42), (3, 0.18), (4.2, 0.12), (5.4, 0.06)])
    add_voice(out, 0.0, 0.6, hz, 0.55, bell, attack=0.003, decay=6.5, release=0.12, wrap=False)
    add_voice(out, 0.012, 0.4, hz * 2.0, 0.16, table([(1, 1)]), attack=0.002, decay=11, release=0.08, wrap=False)
    return out


def sfx_click():
    out = array('f', [0.0]) * int(0.06 * SR)
    add_voice(out, 0.0, 0.03, 1400, 0.6, table([(1, 1)]), attack=0.0005, decay=120, release=0.005, wrap=False)
    return out


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else '.'
    os.makedirs(out_dir, exist_ok=True)
    print("[WS-AUDIO] synthesising to", out_dir)
    if '--only-steps' in sys.argv:          # regenerate just the footsteps (leaves every other clip untouched)
        write_steps(lambda name, buf, peak=0.85: write_wav(os.path.join(out_dir, name), buf, peak))
        print("[WS-AUDIO] done (steps)"); return
    W = lambda name, buf, peak=0.85: write_wav(os.path.join(out_dir, name), buf, peak)
    W('music_island_theme.wav', island_theme(), 0.8)
    W('amb_ocean.wav', ocean_loop(), 0.7)
    W('amb_jungle.wav', jungle_loop(), 0.6)
    W('sfx_jump.wav', sfx_jump()); W('sfx_land.wav', sfx_land())
    for k in range(3): W(f'sfx_grab_{k + 1}.wav', sfx_grab(k))
    write_steps(W)
    W('sfx_pickup.wav', sfx_pickup()); W('sfx_checkpoint.wav', sfx_checkpoint()); W('sfx_complete.wav', sfx_complete())
    W('sfx_ui_click.wav', sfx_click(), 0.6)
    W('sfx_trap_creak.wav', sfx_creak(), 0.8); W('sfx_trap_rumble.wav', sfx_rumble(), 0.85); W('sfx_trap_rockfall.wav', sfx_rockfall(), 0.9)
    for i in range(3): W('sfx_star_%d.wav' % (i + 1), sfx_star(i), 0.8)
    print("[WS-AUDIO] done")


if __name__ == '__main__':
    main()
