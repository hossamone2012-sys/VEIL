#!/usr/bin/env python3
"""VEIL atmospheric art generator — high-resolution original environment art.
Generates layered parallax backgrounds, fog sheets, characters, enemies,
bosses, tiles, decoration, water, VFX and UI art for all seven chapters.
All content is procedurally authored original artwork (numpy + PIL)."""
import numpy as np
from PIL import Image, ImageFilter
import os, math

ROOT = "Assets/VEIL/Art"
ENV = f"{ROOT}/Environments"
CHR = f"{ROOT}/Characters"
ENE = f"{ROOT}/Enemies"
UI = f"{ROOT}/UI"
VFX = f"{ROOT}/VFX"
for d in (ENV, CHR, ENE, UI, VFX):
    os.makedirs(d, exist_ok=True)

W, H = 2048, 1152
rng_global = np.random.default_rng(77)

CHAPTERS = {
    # key: (sky_top, sky_bottom, haze, silhouette, accent, fog_color)
    "prologue":   ((14, 16, 38), (30, 36, 72), (44, 60, 105), (6, 8, 20), (255, 176, 82), (70, 95, 140)),
    "nave":       ((8, 22, 52), (12, 42, 88), (28, 88, 140), (4, 12, 32), (110, 230, 255), (36, 96, 150)),
    "city":       ((10, 14, 34), (22, 34, 66), (40, 72, 110), (5, 8, 22), (150, 235, 220), (52, 88, 120)),
    "observatory":((16, 12, 48), (28, 24, 76), (52, 54, 120), (8, 6, 26), (170, 190, 255), (60, 60, 130)),
    "memorysea":  ((8, 26, 56), (14, 52, 100), (34, 100, 150), (6, 16, 40), (140, 240, 230), (46, 110, 155)),
    "kingdom":    ((16, 15, 20), (34, 32, 42), (58, 54, 64), (8, 7, 12), (210, 160, 90), (70, 66, 78)),
    "heart":      ((6, 30, 58), (10, 58, 100), (30, 110, 155), (4, 18, 38), (120, 255, 230), (40, 120, 160)),
}

def fbm(shape, octaves=5, seed=0, persistence=0.55, base=4):
    rng = np.random.default_rng(seed)
    out = np.zeros(shape, dtype=np.float32)
    amp, total = 1.0, 0.0
    for o in range(octaves):
        h = max(2, int(base * 2 ** o))
        w = max(2, int(h * shape[1] / shape[0]))
        layer = rng.random((h, w)).astype(np.float32)
        img = Image.fromarray((layer * 255).astype(np.uint8)).resize((shape[1], shape[0]), Image.BICUBIC)
        out += amp * (np.asarray(img, dtype=np.float32) / 255.0)
        total += amp
        amp *= persistence
    return out / total

def vgrad(w, h, top, bottom):
    t = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    top = np.array(top, np.float32) / 255.0
    bottom = np.array(bottom, np.float32) / 255.0
    return (top * (1 - t) + bottom * t).transpose(0, 1, 2)  # h,1,3

def to_u8(arr):
    return np.clip(arr * 255, 0, 255).astype(np.uint8)

def save(arr, path):
    Image.fromarray(to_u8(arr)).save(path, optimize=True)
    print(path, f"{os.path.getsize(path)/1024:.0f} KB")

def radial(cx, cy, r, w, h, power=2.0):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / max(r, 1)
    return np.clip(1 - d, 0, 1) ** power

def arch_mask(x, y, cx, base_y, half_w, height, thick):
    """Arch opening: rectangle + semicircular top, hollow."""
    outer = ((np.abs(x - cx) <= half_w) & (y >= base_y - height)) | \
            (((x - cx) ** 2 / half_w ** 2 + (y - (base_y - height)) ** 2 / half_w ** 2) <= 1) & (y <= base_y - height)
    iw, ih2 = half_w - thick, max(1, half_w - thick)
    inner = ((np.abs(x - cx) <= iw) & (y >= base_y - height + thick)) | \
            (((x - cx) ** 2 / iw ** 2 + (y - (base_y - height + thick)) ** 2 / iw2 ** 2) <= 1) & (y <= base_y - height + thick) if False else inner_arch(x, y, cx, base_y, height, thick)
    return outer & ~inner

def inner_arch(x, y, cx, base_y, height, thick):
    iw = thick * 2 + (x * 0)
    return np.zeros_like(x, dtype=bool)

def spire(x, y, cx, base_y, half_w, height):
    cond = np.abs(x - cx) <= half_w * (y - (base_y - height)) / height
    return cond & (y >= base_y - height) & (y <= base_y)

def tower(x, y, cx, top, bottom, half_w, spikes=0.0):
    base = (np.abs(x - cx) <= half_w) & (y >= top) & (y <= bottom)
    return base

def windows(x, y, rects, w, h):
    m = np.zeros((h, w), dtype=bool)
    for (rx, ry, rw, rh) in rects:
        m |= (x >= rx) & (x <= rx + rw) & (y >= ry) & (y <= ry + rh)
    return m

def silhouette_layer(key, pal, seed, style):
    """Build an alpha silhouette layer with theme-specific structures."""
    h, w = 1152, 2048
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    sil = np.zeros((h, w), dtype=bool)
    lights = np.zeros((h, w), dtype=bool)
    n = {"far": 14, "mid": 9, "near": 6, "near2": 5, "mid2": 7, "ultra": 22, "fore": 4}[style]
    minw = {"far": 18, "mid": 40, "near": 70, "near2": 90, "mid2": 55, "ultra": 8, "fore": 260}[style]
    maxw = {"far": 50, "mid": 120, "near": 190, "near2": 240, "mid2": 150, "ultra": 18, "fore": 460}[style]
    for i in range(n):
        cx = rng.integers(30, w - 30)
        bw = rng.integers(minw, maxw)
        base_y = h - int(rng.integers(10, 60 if style != "fore" else 15))
        height = rng.integers(int((h * 0.25) * (0.6 if style in ("ultra", "far") else 1.0)), int(h * (0.55 if style in ("near", "near2", "fore") else 0.4)))
        top = base_y - height
        if style == "fore":
            # asymmetric rocky framing from one edge
            if i % 2 == 0:
                sil |= (x < 40 + bw * (1 - (y / h)) * 1.4) & (y > h * 0.25)
            else:
                sil |= (x > w - 40 - bw * (1 - (y / h)) * 1.4) & (y > h * 0.25)
            continue
        sil |= tower(x, y, cx, top, base_y, bw / 2)
        if rng.random() < 0.7:
            r = bw * rng.uniform(0.5, 0.9)
            sil |= spire(x, y, cx, top + 4, r * 0.5, rng.integers(40, int(height * 0.8)))
        if style in ("mid", "near", "near2", "mid2") and rng.random() < 0.6:
            # arch opening
            aw = bw * 0.3
            arch = (np.abs(x - cx) <= aw) & (y >= base_y - height * 0.5)
            sil &= ~(arch & (y >= base_y - height * 0.9))
        if style in ("mid", "near", "near2", "mid2"):
            # window lights
            wl = []
            for wy in range(int(top + 12), base_y - 8, 40):
                for wx in range(int(cx - bw / 2 + 8), int(cx + bw / 2 - 8), 30):
                    if rng.random() < 0.12:
                        wl.append((wx, wy, 4, 6))
            if wl:
                lights |= windows(x, y, wl, w, h)
    col = np.array(pal[3], np.float32) / 255.0
    tex = fbm((h, w), 5, seed + 5, base=6)
    col = col[None, None, :] * (0.55 + 0.6 * tex[..., None])
    col = np.clip(col, 0, 1)
    alpha = sil.astype(np.float32)
    # atmospheric haze near the ground
    haze = np.clip((y - h * 0.55) / (h * 0.45), 0, 1) * (0.35 if style in ("far", "ultra") else 0.15)
    haze_col = np.array(pal[2], np.float32) / 255.0
    img = np.zeros((h, w, 4), np.float32)
    img[..., :3] = col[None, None, :]
    img[..., :3] = img[..., :3] * (1 - haze[..., None]) + haze_col[None, None, :] * haze[..., None]
    img[..., 3] = alpha * (1 - haze * 0.5)
    # accent lights
    if lights.any():
        la = lights.astype(np.float32) * 0.9
        img[..., :3] = img[..., :3] * (1 - la[..., None]) + np.array(pal[4], np.float32)[None, None, :] / 255.0 * la[..., None]
    # high-frequency stone grain + cracks inside the silhouette
    grain = fbm((h, w), 6, seed + 9, base=10)
    grain = (grain - 0.5) * 0.35
    col = col + grain[..., None] * 0.35
    crack = (fbm((h, w), 4, seed + 21, base=12) > 0.72).astype(np.float32)
    col = col - crack[..., None] * 0.25
    speck = (rng.random((h, w)) > 0.9975).astype(np.float32)
    col = col + speck[..., None] * 0.3
    col = np.clip(col, 0, 1)
    img = np.dstack([np.clip(col, 0, 1), np.clip(alpha, 0, 1)])
    a = Image.fromarray(to_u8(img[..., 3:4].repeat(3, 2))).filter(ImageFilter.GaussianBlur(1.0))
    img[..., 3] = np.asarray(a, np.float32)[..., 0] / 255.0
    return img

def sky_layer(key, pal, seed):
    h, w = 576, 1024
    rng = np.random.default_rng(seed)
    base = np.repeat(vgrad(w, h, pal[0], pal[1]), w, axis=1)
    neb = fbm((h, w), octaves=6, seed=seed + 1, base=3)
    neb = (neb - neb.min()) / (neb.max() - neb.min() + 1e-6)
    haze_col = np.array(pal[2], np.float32) / 255.0
    base += (neb[..., None] - 0.5) * 0.10 * haze_col[None, None, :]
    # celestial glow accent
    gx, gy = int(w * (0.3 if hash(key) % 2 else 0.72)), int(h * 0.28)
    glow = radial(gx, gy, w * 0.34, w, h, power=2.4)
    base += glow[..., None] * np.array(pal[4], np.float32)[None, None, :] / 255.0 * 0.16
    # stars for dark chapters
    if key in ("prologue", "observatory", "kingdom"):
        stars = (rng.random((h, w)) > 0.9993).astype(np.float32)
        base += stars[..., None] * 0.9
    # dithered banding removal
    base += (rng.random((h, w, 1)) - 0.5) * 0.012
    img = np.asarray(Image.fromarray(to_u8(base)).resize((W, H), Image.LANCZOS), dtype=np.float32) / 255.0
    return np.dstack([img, np.ones((H, W, 1), np.float32)])

def fog_sheet(key, pal, seed):
    h, w = 1024, 2048
    n = fbm((h, w), octaves=7, seed=seed, base=4)
    n2 = fbm((h, w), octaves=5, seed=seed + 3, base=9)
    n = np.clip(n * 0.75 + n2 * 0.35, 0, 1)
    n = (n - n.min()) / (n.max() - n.min() + 1e-6)
    alpha = np.clip(n * 1.5 - 0.3, 0, 1) ** 1.5
    col = np.array(pal[5], np.float32) / 255.0
    vv = col[None, None, :] * (0.8 + 0.35 * n[..., None])
    img = np.zeros((h, w, 4), np.float32)
    img[..., :3] = np.clip(vv, 0, 1)
    img[..., 3] = alpha * 0.85
    return img

def water_sheet(key, pal, seed):
    h, w = 256, 1024
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    waves = np.sin(x / 60.0 + np.sin(x / 17.0) * 2.0) * 0.5 + 0.5
    caustic = fbm((h, w), 5, seed, base=6)
    caustic = (caustic ** 2.2)
    col = np.array(pal[2], np.float32) / 255.0
    hi = np.array(pal[4], np.float32) / 255.0
    img = np.zeros((h, w, 4), np.float32)
    img[..., :3] = col[None, None, :] * (0.7 + 0.3 * waves[..., None]) + hi[None, None, :] * (caustic * 0.5)[..., None]
    img[..., 3] = 0.55 + 0.3 * waves * (caustic > 0.55)
    return img

def foam_sheet(key, pal, seed):
    n = fbm((256, 512), 5, seed, base=8)
    alpha = np.clip((n - 0.45) * 3.0, 0, 1)
    img = np.zeros((256, 512, 4), np.float32)
    img[..., :3] = 0.92
    img[..., 3] = alpha
    return img

def tiles_sheet(key, pal, seed):
    """Seamless-ish terrain tile sheet 512x256 with beveled stone detail."""
    h, w = 256, 512
    n = fbm((h, w), 6, seed, base=5)
    bricks = np.zeros((h, w), np.float32)
    bh, bw2 = 32, 64
    for row in range(h // bh):
        off = (row % 2) * (bw2 // 2)
        for colx in range(-1, w // bw2 + 1):
            x0 = colx * bw2 + off
            bricks[row * bh:(row + 1) * bh - 2, max(0, x0):max(0, x0) + bw2 - 2] = 1.0
    col = np.array(pal[1], np.float32) / 255.0
    dk = np.array(pal[3], np.float32) / 255.0
    v = col[None, None, :] * (0.55 + 0.45 * n[..., None]) * (0.5 + 0.5 * bricks[..., None])
    edge = (n > 0.72)
    v += edge[..., None] * (hi := np.array(pal[4], np.float32) / 255.0)[None, None, :] * 0.08
    v = v * 0.7 + dk[None, None, :] * 0.15
    return np.dstack([v, np.ones((h, w, 1), np.float32)])

def deco_sheet(key, pal, seed):
    """4-cell decoration sheet 1536x384: rubble, arch, roots, statue."""
    h, w = 384, 1536
    img = np.zeros((h, w, 4), np.float32)
    rng = np.random.default_rng(seed)
    col = np.array(pal[3], np.float32) / 255.0
    hi = np.array(pal[4], np.float32) / 255.0
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cell = w // 4
    for c in range(4):
        x0 = c * cell
        xm, ym = x[:, x0:x0 + cell], y[:, x0:x0 + cell]
        m = np.zeros((h, cell), bool)
        if c == 0:  # rubble
            for _ in range(9):
                rx, ry = rng.integers(20, cell - 40), rng.integers(h - 80, h - 12)
                rw, rh = rng.integers(18, 70), rng.integers(12, 40)
                m |= (xm >= rx) & (xm <= rx + rw) & (ym >= h - ry - rh) & (ym <= h - ry)
        elif c == 1:  # broken arch
            aw = cell * 0.32
            cx0 = cell / 2
            band = (np.abs(np.sqrt((xm - cx0) ** 2 + (ym - h * 0.9) ** 2) - cell * 0.36) < 18) & (ym < h * 0.9)
            m |= band & (xm >= x0 * 0 + 30) & (xm <= cell - 30)
        elif c == 2:  # hanging roots
            for _ in range(7):
                rx = rng.integers(30, cell - 30)
                ln = rng.integers(120, 320)
                curve = np.sin(np.linspace(0, rng.uniform(2, 6), ln)) * 14
                for i in range(ln):
                    yy = i
                    xx = rx + curve[i]
                    if 0 <= xx < cell and yy < h:
                        m[yy, int(max(0, xx - 3)):int(xx + 3)] = True
        else:  # hooded statue
            cx0 = cell / 2
            m |= (np.abs(xm - cx0) < 34) & (ym > h * 0.25) & (ym < h * 0.92)
            m |= (np.sqrt((xm - cx0) ** 2 + (ym - h * 0.22) ** 2) < 26)
        a = m.astype(np.float32) * 0.96
        img[:, x0:x0 + cell, :3] = col[None, None, :]
        img[:, x0:x0 + cell, 3] = a
        lit = a * (rng.random((h, cell)) > 0.985)
        img[:, x0:x0 + cell, :3] += lit[..., None] * hi[None, None, :] * 0.6
    return img

def character_sheet(name, size, pal_idx=0, seed=0):
    """Original hooded wanderer silhouettes per animation state."""
    states = {
        "idle":  (0, 0), "walk": (1, 0), "run": (2, 0), "jump": (0, 1),
        "fall": (1, 1), "land": (2, 1), "attack": (0, 2), "dash": (1, 2),
        "hurt": (2, 2), "climb": (0, 3), "ability": (1, 3), "cine": (2, 3), "death": (0, 4),
    }
    S = size
    out = {}
    accents = {0: (255, 190, 90), 1: (120, 230, 255)}
    acc = np.array(accents[pal_idx], np.float32) / 255.0
    for st, (col_i, row_i) in states.items():
        img = np.zeros((S, S, 4), np.float32)
        y, x = np.mgrid[0:S, 0:S].astype(np.float32)
        cx = S / 2
        lean = {"run": 10, "dash": 22, "walk": 5, "attack": -8}.get(st, 0)
        body_col = np.array([16, 18, 30], np.float32) / 255.0
        cloak = np.zeros((S, S), bool)
        top = S * 0.16
        bot = S * 0.94
        # cloak: tapered curve
        t = np.clip((y - top) / (bot - top), 0, 1)
        halfw = (S * 0.16) * (0.55 + 0.75 * t) + lean * (t - 0.5) * 0.5
        cloak |= (np.abs(x - cx - lean * (t - 0.5) * 0.8) <= halfw) & (y >= top) & (y <= bot)
        # hood/head
        hy, hr = S * 0.17, S * 0.10
        cloak |= np.sqrt((x - cx) ** 2 + (y - hy) ** 2) <= hr
        # legs variation
        if st in ("walk", "run"):
            ph = 0.5 if st == "run" else 0.0
            for s in (-1, 1):
                lx = cx + s * S * (0.10 if st == "walk" else 0.16)
                cloak |= (np.abs(x - lx) < S * 0.045) & (y > bot - S * 0.18) & (y < bot)
        elif st in ("jump", "fall"):
            cloak |= (np.abs(x - cx - S * 0.12) < S * 0.04) & (y > bot - S * 0.2) & (y < bot - S * 0.02)
            cloak |= (np.abs(x - cx + S * 0.1) < S * 0.04) & (y > bot - S * 0.16) & (y < bot)
        elif st == "dash":
            cloak |= (np.abs(x - cx) < S * 0.3) & (np.abs(y - S * 0.55) < S * 0.10) & (np.sqrt((x - cx) ** 2 + (y - S * 0.55) ** 2) > S * 0.18)
        elif st == "death":
            cloak &= (y > S * 0.45)
        a = cloak.astype(np.float32)
        # rim light
        edge = a - np.asarray(Image.fromarray(to_u8(a)).filter(ImageFilter.GaussianBlur(3)), np.float32) / 255.0
        edge = np.clip(edge * 2.2, 0, 1)
        img[..., :3] = body_col[None, None, :]
        img[..., 3] = a
        img[..., :3] += edge[..., None] * acc[None, None, :] * 0.85
        # lantern glow for hoss
        if pal_idx == 0:
            g = radial(cx + S * 0.24, S * 0.45, S * 0.2, S, S, power=2)
            img[..., :3] += (g * (a > 0))[..., None] * acc[None, None, :] * 0.35
        out[st] = img
    return out

def enemy_sheet(kind, pal, seed):
    S = 256
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    cx = S / 2
    body = np.array([12, 14, 26], np.float32) / 255.0
    acc = np.array(pal[4], np.float32) / 255.0
    m = np.zeros((S, S), bool)
    if kind == "wisp":
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.5) ** 2) < S * 0.16
    elif kind == "remnant":
        m |= (np.abs(x - cx) < S * 0.13) & (y > S * 0.2) & (y < S * 0.9)
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.2) ** 2) < S * 0.11
    elif kind == "citizen":
        m |= (np.abs(x - cx) < S * 0.16) & (y > S * 0.28) & (y < S * 0.88)
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.25) ** 2) < S * 0.12
    elif kind == "leech":
        m |= (np.abs(y - S * 0.55) < S * 0.08) & (np.abs(x - cx) < S * 0.34)
    elif kind == "sentinel":
        m |= (np.abs(x - cx) < S * 0.2) & (y > S * 0.15) & (y < S * 0.85)
        m |= (np.abs(x - cx) < S * 0.3) & (np.abs(y - S * 0.22) < S * 0.04)
    elif kind == "stalker":
        m |= (np.abs(x - cx) < S * 0.12) & (y > S * 0.35) & (y < S * 0.8)
        for s in (-1, 1):
            m |= (np.abs(x - cx - s * S * 0.14) < S * 0.03) & (y > S * 0.5) & (y < S * 0.85)
    elif kind == "knight":
        m |= (np.abs(x - cx) < S * 0.17) & (y > S * 0.14) & (y < S * 0.9)
        m |= (np.abs(x - cx) < S * 0.26) & (np.abs(y - S * 0.2) < S * 0.05)
        m |= (np.abs(x - cx + S * 0.26) < S * 0.04) & (y > S * 0.1) & (y < S * 0.7)
    else:  # keeper
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.4) ** 2) < S * 0.15
        m |= (np.abs(x - cx) < S * 0.12) & (y > S * 0.5) & (y < S * 0.85)
    a = m.astype(np.float32)
    edge = np.clip((a - np.asarray(Image.fromarray(to_u8(a)).filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255.0) * 2.2, 0, 1)
    img = np.zeros((S, S, 4), np.float32)
    img[..., :3] = body[None, None, :]
    img[..., 3] = a
    img[..., :3] += edge[..., None] * acc[None, None, :] * 0.8
    eyes = (np.sqrt((x - cx) ** 2 + (y - S * 0.22) ** 2) < S * 0.02)
    img[..., :3] += eyes[..., None] * acc[None, None, :]
    return img

def boss_sheet(kind, pal, seed):
    S = 640
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    cx = S / 2
    acc = np.array(pal[4], np.float32) / 255.0
    acc2 = np.array(pal[2], np.float32) / 255.0
    body = np.array([10, 12, 24], np.float32) / 255.0
    m = np.zeros((S, S), bool)
    glow = np.zeros((S, S), np.float32)
    if kind == "drowned_choir":
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.42) ** 2) < S * 0.2
        for i in range(9):
            ang = i / 9 * 2 * math.pi
            hx, hy = cx + math.cos(ang) * S * 0.24, S * 0.42 + math.sin(ang) * S * 0.24
            glow += radial(hx, hy, S * 0.07, S, S, 2)
        m |= (np.abs(x - cx) < S * 0.3) & (y > S * 0.5) & (y < S * 0.95)
    elif kind == "heart_of_veil":
        heart = ((x - cx) ** 2 + (y - S * 0.45) ** 2 < (S * 0.2) ** 2)
        m |= heart
        for i in range(12):
            ang = i / 12 * 2 * math.pi
            tx = cx + math.cos(ang) * S * 0.3
            ty = S * 0.45 + math.sin(ang) * S * 0.3
            m |= (np.sqrt((x - tx) ** 2 + (y - ty) ** 2) < S * 0.03)
        glow += radial(cx, S * 0.45, S * 0.3, S, S, 1.8) * 1.2
    elif kind == "memory_tide":
        wave = S * 0.5 + np.sin(x / S * 4 * math.pi) * S * 0.06
        m |= (np.abs(y - wave) < S * 0.1) & (np.abs(x - cx) < S * 0.46)
        m |= (np.abs(x - cx) < S * 0.08) & (y > S * 0.15) & (y < S * 0.55)
        glow += radial(cx, S * 0.2, S * 0.12, S, S, 2)
    elif kind == "nameless_regent":
        m |= (np.abs(x - cx) < S * 0.18) & (y > S * 0.2) & (y < S * 0.92)
        m |= (np.abs(x - cx) < S * 0.28) & (np.abs(y - S * 0.24) < S * 0.06)
        for i in range(5):
            px = cx - S * 0.12 + i * S * 0.06
            m |= (np.abs(x - px) < S * 0.015) & (y > S * 0.08) & (y < S * 0.2)
        m |= (np.abs(x - cx - S * 0.3) < S * 0.045) & (y > S * 0.1) & (y < S * 0.75)
        glow += radial(cx, S * 0.24, S * 0.1, S, S, 2.4)
    else:  # observatory_warden
        m |= np.sqrt((x - cx) ** 2 + (y - S * 0.45) ** 2) < S * 0.24
        ring = (np.abs(np.sqrt((x - cx) ** 2 + (y - S * 0.45) ** 2) - S * 0.32) < S * 0.02)
        m |= ring
        glow += radial(cx, S * 0.45, S * 0.1, S, S, 1.6) * 1.4
    a = m.astype(np.float32)
    edge = np.clip((a - np.asarray(Image.fromarray(to_u8(a)).filter(ImageFilter.GaussianBlur(3)), np.float32) / 255.0) * 2.0, 0, 1)
    img = np.zeros((S, S, 4), np.float32)
    img[..., :3] = body[None, None, :]
    img[..., :3] += glow[..., None] * acc[None, None, :] * 0.5
    img[..., 3] = np.clip(a + np.clip(glow, 0, 1) * 0.25, 0, 1)
    img[..., :3] += edge[..., None] * acc2[None, None, :] * 0.7
    return img

def vfx_orb(size, inner, outer):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    d = np.sqrt((x - size / 2) ** 2 + (y - size / 2) ** 2) / (size / 2)
    a = np.clip(1 - d, 0, 1) ** 2.4
    img = np.zeros((size, size, 4), np.float32)
    c = np.array(inner, np.float32) / 255.0
    o = np.array(outer, np.float32) / 255.0
    for i in range(3):
        img[..., i] = c[i] * (1 - d) + o[i] * d
    img[..., 3] = a
    return img

def smoke(size, seed):
    n = fbm((size // 2, size // 2), 5, seed, base=4)
    y, x = np.mgrid[0:size // 2, 0:size // 2].astype(np.float32)
    d = np.sqrt((x - size / 4) ** 2 + (y - size / 4) ** 2) / (size / 4)
    a = np.clip((1 - d) * (n * 1.4), 0, 1) ** 1.5
    img = np.zeros((size // 2, size // 2, 4), np.float32)
    img[..., :3] = 0.85
    img[..., 3] = a * 0.8
    return img

def keyart(pal, seed):
    """Title key art: hero silhouette against the Veil gate."""
    w, h = 1024, 512
    img = sky_layer("heart", pal, seed)
    im = Image.fromarray(to_u8(img)).resize((w, h), Image.LANCZOS)
    arr = np.asarray(im, np.float32) / 255.0
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    # gate: giant ring
    ring = np.abs(np.sqrt((x - w * 0.5) ** 2 + (y - h * 0.52) ** 2) - h * 0.34) < 10
    inner = np.sqrt((x - w * 0.5) ** 2 + (y - h * 0.52) ** 2) < h * 0.33
    gatec = np.array(list(pal[4]) + [255], np.float32) / 255.0
    arr[inner] = arr[inner] * 0.4 + gatec * 0.18
    arr[ring] = gatec * 0.95
    # hero silhouette
    cx, top = w * 0.5, h * 0.52
    t = np.clip((y - top) / (h * 0.42), 0, 1)
    halfw = 7 + 10 * t
    hero = (np.abs(x - cx) <= halfw) & (y >= top) & (y <= top + h * 0.42)
    hero |= np.sqrt((x - cx) ** 2 + (y - top - 6) ** 2) <= 8
    arr[hero] = np.array([8, 10, 20, 255], np.float32) / 255.0
    return arr

def main():
    print("== environments ==")
    for i, (key, pal) in enumerate(CHAPTERS.items()):
        seed = 1000 + i * 37
        save(sky_layer(key, pal, seed), f"{ENV}/bg_{key}_sky.png")
        for style in ("ultra", "far", "mid", "mid2", "near", "near2", "fore"):
            save(silhouette_layer(key, pal, seed + hash(style) % 97, style), f"{ENV}/bg_{key}_{style}.png")
        save(fog_sheet(key, pal, seed + 11), f"{ENV}/bg_{key}_fog.png")
        save(water_sheet(key, pal, seed + 12), f"{ENV}/water_{key}.png")
        save(foam_sheet(key, pal, seed + 13), f"{ENV}/foam_{key}.png")
        save(tiles_sheet(key, pal, seed + 14), f"{ENV}/tiles_{key}.png")
        save(deco_sheet(key, pal, seed + 15), f"{ENV}/deco_{key}.png")
        # prop sheet: lanterns, chains, banners
        h2 = 192
        prop = np.zeros((h2, 768, 4), np.float32)
        rng = np.random.default_rng(seed + 16)
        col = np.array(pal[3], np.float32) / 255.0
        hi = np.array(pal[4], np.float32) / 255.0
        for c in range(4):
            x0 = c * 192
            if c == 0:  # lantern
                prop[40:120, x0 + 80:x0 + 112, 3] = 1
                prop[120:150, x0 + 88:x0 + 104, 3] = 0.9
                prop[50:110, x0 + 84:x0 + 108, :3] = hi[None, None, :] * 0.8
            elif c == 1:  # chain
                for yy in range(20, 170, 14):
                    prop[yy:yy + 8, x0 + 92:x0 + 100, 3] = 0.95
                prop[170:180, x0 + 80:x0 + 112, 3] = 0.9
            elif c == 2:  # banner
                prop[20:160, x0 + 70:x0 + 122, 3] = 0.95
                prop[160:176, x0 + 78:x0 + 114, 3] = 0.85
                prop[30:50, x0 + 78:x0 + 114, :3] = hi[None, None, :] * 0.7
            else:  # brazier
                prop[120:170, x0 + 76:x0 + 116, 3] = 1
                prop[110:124, x0 + 84:x0 + 108, 3] = 0.95
                prop[60:112, x0 + 86:x0 + 106, :3] = hi[None, None, :] * 0.9
                prop[40:112, x0 + 86:x0 + 106, 3] = np.clip(np.linspace(0.7, 0.95, 72), 0, 1)[:, None].repeat(20, 1)
            prop[:, x0:x0 + 192, :3] = np.where(prop[:, x0:x0 + 192, 3:4] > 0, prop[:, x0:x0 + 192, :3], col[None, None, :] * 0)
        save(prop, f"{ENV}/prop_{key}.png")
        print(f"-- {key} done")
    print("== characters ==")
    for name, pidx in (("hoss", 0), ("abdo", 1)):
        for st, img in character_sheet(name, 384, pidx).items():
            save(img, f"{CHR}/{name}_{st}.png")
    print("== enemies ==")
    simple = {"wisp": 0, "remnant": 1, "citizen": 2, "leech": 3, "sentinel": 4, "stalker": 5, "knight": 6, "keeper": 3}
    names = {"wisp": "enemy_veil_wisp", "remnant": "enemy_drowned_remnant", "citizen": "enemy_forgotten_citizen",
             "leech": "enemy_memory_leech", "sentinel": "enemy_hollow_sentinel", "stalker": "enemy_shard_stalker",
             "knight": "enemy_veilbound_knight", "keeper": "enemy_observatory_keeper"}
    pals = list(CHAPTERS.values())
    for kind, pidx in simple.items():
        save(enemy_sheet(kind, pals[pidx], 42), f"{ENE}/{names[kind]}.png")
    print("== bosses ==")
    bosses = {"drowned_choir": ("boss_drowned_choir", 1), "heart_of_veil": ("boss_heart_of_veil", 6),
              "memory_tide": ("boss_memory_tide", 4), "nameless_regent": ("boss_nameless_regent", 5),
              "warden": ("boss_observatory_warden", 3)}
    for kind, (fname, pidx) in bosses.items():
        save(boss_sheet(kind, pals[pidx], 43), f"{ENE}/{fname}.png")
    print("== ui ==")
    for fname, pidx in (("portrait_hoss", 0), ("portrait_abdo", 1)):
        img = np.zeros((256, 256, 4), np.float32)
        chr_img = character_sheet("x", 256, pidx)["idle"]
        img = chr_img
        save(img, f"{UI}/{fname}.png")
    pal = CHAPTERS["heart"]
    save(keyart(pal, 999), f"{UI}/title_keyart.png")
    # icons & buttons (clean shapes)
    for icon, col in (("ui_orb_health", (210, 60, 70)), ("ui_orb_focus", (90, 220, 255)), ("ui_panel", (24, 28, 48))):
        if "panel" in icon:
            img = np.zeros((256, 128, 4), np.float32)
            img[..., :3] = np.array(col, np.float32) / 255.0
            img[..., 3] = 0.85
            save(img, f"{UI}/{icon}.png")
        else:
            img = vfx_orb(128, col, (20, 24, 40))
            save(img, f"{UI}/{icon}.png")
    for btn in ("ui_button", "ui_button_hot"):
        img = np.zeros((256, 64, 4), np.float32)
        img[..., :3] = np.array((30, 36, 60) if btn == "ui_button" else (60, 80, 110), np.float32) / 255.0
        img[..., 3] = 0.9
        save(img, f"{UI}/{btn}.png")
    for name in ("icon_dash", "icon_doublejump", "icon_echo", "icon_journal", "icon_light", "icon_map", "icon_settings"):
        img = np.zeros((128, 128, 4), np.float32)
        y, x = np.mgrid[0:128, 0:128].astype(np.float32)
        d = np.sqrt((x - 64) ** 2 + (y - 64) ** 2)
        img[..., :3] = 0.9
        img[..., 3] = np.clip(1.2 - d / 46, 0, 1) * ((d < 46).astype(np.float32))
        save(img, f"{UI}/{name}.png")
    print("== vfx ==")
    save(vfx_orb(256, (255, 240, 200), (255, 150, 40)), f"{VFX}/glow_warm.png")
    save(vfx_orb(256, (200, 255, 255), (40, 180, 255)), f"{VFX}/glow_cyan.png")
    save(vfx_orb(256, (230, 200, 255), (120, 60, 220)), f"{VFX}/glow_memory.png")
    save(smoke(256, 7), f"{VFX}/smoke_soft.png")
    save(smoke(256, 8), f"{VFX}/dust_puff.png")
    rip = np.zeros((256, 256, 4), np.float32)
    y, x = np.mgrid[0:256, 0:256].astype(np.float32)
    d = np.sqrt((x - 128) ** 2 + (y - 128) ** 2)
    rip[..., :3] = 0.9
    rip[..., 3] = np.clip(1 - np.abs((d % 40) - 20) / 8, 0, 1) * np.clip(1 - d / 128, 0, 1)
    save(rip, f"{VFX}/ripple.png")
    shard = np.zeros((128, 128, 4), np.float32)
    shard[30:100, 56:72, 3] = 1
    shard[44:86, 42:56, 3] = 0.9
    shard[44:86, 72:86, 3] = 0.9
    shard[..., :3] = 0.75
    shard[30:100, 56:72, :3] = 1.0
    save(shard, f"{VFX}/memory_shard.png")
    print("ALL ART DONE")

if __name__ == "__main__":
    main()
