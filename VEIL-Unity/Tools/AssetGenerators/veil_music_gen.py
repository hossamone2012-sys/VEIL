#!/usr/bin/env python3
"""VEIL full-length soundtrack generator — original layered synth arrangements.
Per-chapter pads, sub bass, arpeggios, melody fragments and noise swells with
feedback-delay reverb. Mono 44.1kHz 16-bit WAV (Unity forces mono + Vorbis)."""
import numpy as np, wave, os

SR = 44100
OUT = "Assets/VEIL/Resources/Audio"

def note_f(n):
    return 440.0 * 2 ** ((n - 69) / 12.0)

def env(n, a=0.4, r=1.2, sr=SR):
    e = np.ones(n, np.float32)
    an, rn = int(a * sr), int(r * sr)
    an, rn = min(an, n), min(rn, n)
    if an > 0: e[:an] = np.linspace(0, 1, an)
    if rn > 0: e[-rn:] *= np.linspace(1, 0, rn)
    return e

def pad(freq, dur, detune=0.4, sr=SR):
    n = int(dur * sr)
    t = np.arange(n) / sr
    out = np.zeros(n, np.float32)
    for d in (-detune, 0, detune, 0.13):
        ph = np.random.default_rng(int(abs(freq * 100) + abs(d * 1000))).random()
        out += np.sin(2 * np.pi * (freq + d) * t + ph)
        out += 0.35 * np.sin(2 * np.pi * (freq + d) * 2 * t + ph * 1.7)
    return out / 4.0 * env(n, 1.0, 1.5, sr)

def sub(freq, dur, sr=SR):
    n = int(dur * sr)
    t = np.arange(n) / sr
    s = np.sin(2 * np.pi * freq * t) + 0.2 * np.sin(2 * np.pi * freq * 0.5 * t)
    return s / 1.2 * env(n, 0.02, 0.4, sr)

def pluck(freq, dur, sr=SR, bright=1.0):
    n = int(dur * sr)
    t = np.arange(n) / sr
    s = np.sin(2 * np.pi * freq * t) + bright * 0.5 * np.sin(2 * np.pi * freq * 2 * t) \
        + 0.25 * np.sin(2 * np.pi * freq * 3 * t) + 0.1 * np.sin(2 * np.pi * freq * 4.02 * t)
    return s * np.exp(-t * 3.2)

def breath_noise(dur, sr=SR, seed=0):
    rng = np.random.default_rng(seed)
    n = int(dur * sr)
    t = np.arange(n) / sr
    noise = rng.standard_normal(n).astype(np.float32)
    # simple lowpass
    for _ in range(2):
        noise = np.convolve(noise, np.ones(64) / 64, mode="same")
    return noise * env(n, dur * 0.4, dur * 0.5, sr) * 0.5

def echo(x, delay_s=0.36, fb=0.42, sr=SR):
    d = int(delay_s * sr)
    y = np.copy(x)
    g = fb
    for i in range(1, 6):
        if i * d >= len(y): break
        y[i * d:] += x[:len(y) - i * d] * g
        g *= fb
    return y

SCALES = {
    "prologue":   [0, 3, 5, 7, 10],       # minor pentatonic, restrained
    "nave":       [0, 2, 3, 7, 8],        # deep, suspended
    "city":       [0, 2, 3, 5, 7, 10],
    "observatory":[0, 1, 5, 7, 8],         # mysterious
    "memorysea":  [0, 2, 4, 7, 9],         # ethereal major-ish
    "kingdom":    [0, 3, 5, 6, 10],        # dark, tritone
    "heart":      [0, 2, 4, 7, 11],        # luminous
    "menu":       [0, 2, 3, 7, 10],
}

TRACKS = {
    # name: (root midi, bpm feel scalar, duration_s, root_note_offset, energy 0..1)
    "music_prologue":        (45, 0.8, 96, "prologue", 0.35),
    "music_prologue_tense":  (45, 1.1, 84, "prologue", 0.7),
    "music_nave":            (43, 0.7, 108, "nave", 0.3),
    "music_nave_tense":      (43, 1.15, 84, "nave", 0.72),
    "music_city":            (41, 0.9, 100, "city", 0.42),
    "music_city_tense":      (41, 1.2, 84, "city", 0.75),
    "music_observatory":     (46, 0.75, 104, "observatory", 0.35),
    "music_observatory_tense": (46, 1.1, 84, "observatory", 0.7),
    "music_memorysea":       (48, 0.85, 110, "memorysea", 0.4),
    "music_memorysea_tense": (48, 1.1, 84, "memorysea", 0.68),
    "music_kingdom":         (40, 0.8, 96, "kingdom", 0.45),
    "music_kingdom_tense":   (40, 1.2, 84, "kingdom", 0.78),
    "music_heart":           (50, 0.9, 112, "heart", 0.5),
    "music_heart_tense":     (50, 1.2, 88, "heart", 0.8),
    "music_epilogue":        (48, 0.6, 100, "menu", 0.28),
    "music_menu":            (47, 0.6, 92, "menu", 0.3),
    "music_gameover":        (38, 0.5, 60, "kingdom", 0.2),
    "music_victory":         (52, 1.0, 56, "heart", 0.55),
    "music_boss_drowned_choir": (38, 1.3, 96, "nave", 0.85),
    "music_boss_heart":      (44, 1.35, 100, "heart", 0.9),
    "music_boss_memory_tide":(42, 1.3, 96, "memorysea", 0.85),
    "music_boss_regent":     (36, 1.25, 96, "kingdom", 0.88),
    "music_boss_warden":     (41, 1.28, 96, "observatory", 0.86),
    "amb_prologue":          (45, 0.4, 90, "prologue", 0.12),
    "amb_nave":              (43, 0.4, 90, "nave", 0.1),
    "amb_city":              (41, 0.4, 90, "city", 0.12),
    "amb_observatory":       (46, 0.4, 90, "observatory", 0.1),
    "amb_memorysea":         (48, 0.4, 90, "memorysea", 0.12),
    "amb_kingdom":           (40, 0.4, 90, "kingdom", 0.1),
    "amb_heart":             (50, 0.4, 90, "heart", 0.14),
    "amb_epilogue":          (48, 0.35, 90, "menu", 0.1),
    "amb_zone_depths":       (36, 0.35, 90, "kingdom", 0.08),
    "amb_zone_heights":      (52, 0.35, 90, "observatory", 0.08),
    "amb_zone_water":        (43, 0.35, 90, "nave", 0.08),
}

def render(name, root, tempo, dur_s, scale_name, energy):
    rng = np.random.default_rng(abs(hash(name)) % (2**31))
    scale = SCALES[scale_name]
    n_total = int(dur_s * SR)
    out = np.zeros(n_total, np.float32)
    chord_deg = [0, 2, 4]
    beat = 60.0 / (68 * tempo)
    bar = beat * 4
    t_bar = 0.0
    bi = 0
    while t_bar < dur_s - 2:
        # chord root cycles i, VI, III, VII feel
        deg = [0, 5, 3, 4][bi % 4]
        base = root + scale[deg % len(scale)] + 12 * (deg // len(scale))
        n0 = int(t_bar * SR)
        n1 = min(int((t_bar + bar * 1.05) * SR), n_total)
        seg = n1 - n0
        if seg <= 0: break
        # pad chord
        for off in chord_deg:
            nn = base + scale[(deg + off) % len(scale)] - scale[deg % len(scale)] + 12
            f = note_f(nn)
            pseg = pad(f, seg / SR)
            tk = min(len(pseg), seg)
            out[n0:n0 + tk] += pseg[:tk] * 0.16 * (0.7 + 0.5 * energy)
        # sub bass
        sseg = sub(note_f(base - 12), seg / SR)
        tk = min(len(sseg), seg)
        out[n0:n0 + tk] += sseg[:tk] * 0.22 * (0.6 + 0.6 * energy)
        # arpeggio / melody on stronger tracks
        if energy > 0.3:
            step = beat / 2
            k = 0
            tt = t_bar
            while tt < t_bar + bar and tt < dur_s - 1:
                if rng.random() < 0.55 + 0.3 * energy:
                    nn = base + 12 + scale[rng.integers(0, len(scale))] + 12 * rng.integers(0, 2)
                    pn = int(tt * SR)
                    pl = pluck(note_f(nn), min(1.2, dur_s - tt))
                    take = min(len(pl), n_total - pn)
                    out[pn:pn + take] += pl[:take] * (0.10 + 0.14 * energy)
                tt += step
                k += 1
        # percussion pulse for boss tracks
        if energy > 0.8:
            for hb in range(8):
                pn = int((t_bar + hb * beat / 2) * SR)
                if pn + int(0.08 * SR) < n_total:
                    hit = breath_noise(0.08, SR, seed=int(rng.integers(1e6))) * 0.5
                    take = min(len(hit), n_total - pn)
                    out[pn:pn + take] += hit[:take]
        t_bar += bar
        bi += 1
    # ambient noise bed
    out += breath_noise(dur_s, SR, seed=bi) * (0.05 + 0.10 * (1 - energy))
    out = echo(out, 0.38, 0.30 + 0.2 * energy)
    # gentle intro/outro
    out *= env(n_total, 2.0, 3.0)
    peak = np.max(np.abs(out)) + 1e-9
    out = out / peak * 0.85
    pcm = (out * 32767).astype(np.int16)
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"{name}: {dur_s}s {os.path.getsize(f'{OUT}/{name}.wav')/1e6:.1f} MB")

for name, (root, tempo, dur, scale_name, energy) in TRACKS.items():
    render(name, root, tempo, dur, scale_name, energy)
print("ALL MUSIC DONE")
