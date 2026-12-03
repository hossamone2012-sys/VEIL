#!/usr/bin/env python3
"""VEIL multi-frame sprite strips — regenerates characters, enemies, bosses and
tiles as animation-frame sheets that match VeilAssetPipeline slice grids (plan C:
cell dims x4, PPU x4 => identical world scale, 16x source resolution).
Characters: 256x288 cells @200ppu. Enemies: (cw*4)x(ch*4) cells @200ppu.
Bosses: 2x2 grid of 512x512 @200ppu. Tiles: 8x4 grid of 64x64 @64ppu."""
import sys, os, math
sys.path.insert(0, "/tmp")
import numpy as np
from PIL import Image, ImageFilter
import veil_art_gen as g

ROOT = "Assets/VEIL/Art"
CHR = f"{ROOT}/Characters"
ENE = f"{ROOT}/Enemies"
ENV = f"{ROOT}/Environments"
UI = f"{ROOT}/UI"

CHAR_STATES = {"idle": 6, "walk": 8, "run": 8, "jump": 4, "fall": 4, "land": 4,
               "dash": 4, "climb": 6, "attack": 5, "hurt": 3, "death": 6,
               "ability": 5, "cine": 2}
CW, CH = 256, 288

# enemy kind -> (cellW, cellH) at x4 of pipeline EnemyCellW/CellHeight
ENEMY_CELLS = {
    "wisp": (128, 128), "sentinel": (192, 224), "remnant": (192, 224),
    "keeper": (192, 224), "citizen": (160, 192), "leech": (144, 112),
    "stalker": (208, 160), "knight": (224, 256),
}


def char_frame(st, i, n, acc, lantern):
    S = CH
    W = CW
    img = np.zeros((S, W, 4), np.float32)
    y, x = np.mgrid[0:S, 0:W].astype(np.float32)
    cx = W / 2
    ph = 2 * math.pi * i / max(1, n)
    bob = math.sin(ph) * S * 0.018 if st in ("idle", "walk", "run", "climb", "cine", "ability") else 0.0
    yy = y - bob
    lean = {"run": 10, "dash": 22, "walk": 5, "attack": -8, "hurt": 8}.get(st, 0)
    if st in ("walk", "run"):
        lean += math.sin(ph) * (4 if st == "walk" else 7)
    if st == "attack":
        lean -= math.sin(ph) * 5
    body_col = np.array([16, 18, 30], np.float32) / 255.0
    if st == "hurt":
        body_col = body_col * 1.8 + acc * 0.25
    top = S * 0.16
    bot = S * 0.94
    squash = 1.0
    if st == "land":
        squash = 1.0 + 0.16 * math.sin(math.pi * (i + 0.5) / n)
    t = np.clip((yy - top) / (bot - top), 0, 1)
    halfw = (S * 0.16) * (0.55 + 0.75 * t) + lean * (t - 0.5) * 0.5
    if st == "fall":
        halfw = halfw * (1.0 + 0.22 * (1 - t))
    if st == "land":
        halfw = halfw * squash
    cloak = (np.abs(x - cx - lean * (t - 0.5) * 0.8) <= halfw) & (yy >= top) & (yy <= bot)
    hy = S * 0.17
    cloak |= np.sqrt((x - cx) ** 2 + (yy - hy) ** 2) <= S * 0.10
    if st in ("walk", "run"):
        swing = math.sin(ph)
        for s in (-1, 1):
            lx = cx + s * S * (0.10 if st == "walk" else 0.16) + swing * s * S * 0.05
            cloak |= (np.abs(x - lx) < S * 0.045) & (yy > bot - S * 0.18) & (yy < bot)
    elif st in ("jump", "fall"):
        cloak |= (np.abs(x - cx - S * 0.12) < S * 0.04) & (yy > bot - S * 0.2) & (yy < bot - S * 0.02)
        cloak |= (np.abs(x - cx + S * 0.1) < S * 0.04) & (yy > bot - S * 0.16) & (yy < bot)
    elif st == "dash":
        cloak |= (np.abs(x - cx) < S * 0.3) & (np.abs(yy - S * 0.55) < S * 0.10) & \
                 (np.sqrt((x - cx) ** 2 + (yy - S * 0.55) ** 2) > S * 0.18)
        trail = (np.abs(x - cx + S * 0.32) < S * 0.1) & (np.abs(yy - S * 0.55) < S * 0.12)
        img[..., 3] += np.clip(trail.astype(np.float32) * (0.35 * (1 - i / n)), 0, 1)
        img[..., :3] += (trail)[..., None] * acc[None, None, :] * 0.4
    elif st == "death":
        cloak &= yy > S * (0.45 + 0.09 * i)
    elif st == "climb":
        for s in (-1, 1):
            ly = S * 0.5 + math.sin(ph + (0 if s > 0 else math.pi)) * S * 0.08
            cloak |= (np.abs(x - cx + s * S * 0.08) < S * 0.035) & (yy > ly) & (yy < ly + S * 0.16)
    a = cloak.astype(np.float32)
    edge = a - np.asarray(Image.fromarray(g.to_u8(a)).filter(ImageFilter.GaussianBlur(3)), np.float32) / 255.0
    edge = np.clip(edge * 2.2, 0, 1)
    img[..., :3] = body_col[None, None, :]
    img[..., 3] = np.clip(img[..., 3] + a, 0, 1)
    img[..., :3] += edge[..., None] * acc[None, None, :] * 0.85
    if st == "attack":
        ang = np.arctan2(yy - S * 0.45, x - cx - S * 0.1)
        rad = np.sqrt((x - cx - S * 0.1) ** 2 + (yy - S * 0.45) ** 2)
        arc = (np.abs(rad - S * 0.3) < S * 0.035) & (np.abs(ang) < 0.9) & (i > 0)
        img[..., :3] += arc[..., None] * acc[None, None, :] * (0.9 * (1 - i / n))
        img[..., 3] = np.clip(img[..., 3] + arc.astype(np.float32) * 0.8, 0, 1)
    if lantern:
        gx = cx + S * 0.24 + (math.sin(ph) * S * 0.015 if st in ("walk", "run", "idle") else 0)
        gy = S * 0.45 - bob
        gr = g.radial(gx, gy, S * 0.2, W, S, power=2)
        img[..., :3] += (gr * (a > 0))[..., None] * acc[None, None, :] * (0.3 + 0.1 * math.sin(ph * 2))
    return img


def build_characters():
    accents = {0: (255, 190, 90), 1: (120, 230, 255)}
    for name, pidx in (("hoss", 0), ("abdo", 1)):
        acc = np.array(accents[pidx], np.float32) / 255.0
        for st, n in CHAR_STATES.items():
            frames = [char_frame(st, i, n, acc, pidx == 0) for i in range(n)]
            strip = np.concatenate(frames, axis=1)
            g.save(strip, f"{CHR}/{name}_{st}.png")


def build_enemies():
    simple = {"wisp": 0, "remnant": 1, "citizen": 2, "leech": 3, "sentinel": 4,
              "stalker": 5, "knight": 6, "keeper": 3}
    names = {"wisp": "enemy_veil_wisp", "remnant": "enemy_drowned_remnant",
             "citizen": "enemy_forgotten_citizen", "leech": "enemy_memory_leech",
             "sentinel": "enemy_hollow_sentinel", "stalker": "enemy_shard_stalker",
             "knight": "enemy_veilbound_knight", "keeper": "enemy_observatory_keeper"}
    pals = list(g.CHAPTERS.values())
    for kind, pidx in simple.items():
        cw, chh = ENEMY_CELLS[kind]
        base = g.enemy_sheet(kind, pals[pidx], 42)
        base_img = Image.fromarray(g.to_u8(base))
        cell_img = base_img.resize((cw, chh), Image.LANCZOS)
        cell = np.asarray(cell_img, np.float32) / 255.0
        frames = []
        for i in range(4):
            f = cell.copy()
            pulse = 0.75 + 0.5 * math.sin(2 * math.pi * i / 4)
            f[..., :3] = np.clip(f[..., :3] * (0.85 + 0.35 * pulse), 0, 1)
            f[..., 3] = np.clip(f[..., 3] * (0.9 + 0.1 * math.sin(2 * math.pi * i / 4)), 0, 1)
            bob = int(round(math.sin(2 * math.pi * i / 4) * chh * 0.02))
            f = np.roll(f, bob, axis=0)
            frames.append(f)
        g.save(np.concatenate(frames, axis=1), f"{ENE}/{names[kind]}.png")


def build_bosses():
    bosses = {"drowned_choir": ("boss_drowned_choir", 1), "heart_of_veil": ("boss_heart_of_veil", 6),
              "memory_tide": ("boss_memory_tide", 4), "nameless_regent": ("boss_nameless_regent", 5),
              "warden": ("boss_observatory_warden", 3)}
    pals = list(g.CHAPTERS.values())
    for kind, (fname, pidx) in bosses.items():
        base = g.boss_sheet(kind, pals[pidx], 43)
        base_img = Image.fromarray(g.to_u8(base)).resize((512, 512), Image.LANCZOS)
        cell = np.asarray(base_img, np.float32) / 255.0
        grid = np.zeros((1024, 1024, 4), np.float32)
        for i in range(4):
            f = cell.copy()
            pulse = 0.8 + 0.45 * math.sin(2 * math.pi * i / 4)
            f[..., :3] = np.clip(f[..., :3] * pulse, 0, 1)
            f[..., 3] = np.clip(f[..., 3] * (0.92 + 0.08 * math.sin(2 * math.pi * i / 4)), 0, 1)
            r, c = divmod(i, 2)
            grid[r * 512:(r + 1) * 512, c * 512:(c + 1) * 512] = f
        g.save(grid, f"{ENE}/{fname}.png")


def build_tiles():
    for i, (key, pal) in enumerate(g.CHAPTERS.items()):
        seed = 1000 + i * 37 + 14
        h, w = 256, 512
        cell = 64
        n = g.fbm((h, w), 5, seed, base=6)
        col = np.array(pal[1], np.float32) / 255.0
        dk = np.array(pal[3], np.float32) / 255.0
        hi = np.array(pal[4], np.float32) / 255.0
        acc = np.array(pal[2], np.float32) / 255.0
        v = col[None, None, :] * (0.55 + 0.45 * n[..., None])
        img = np.zeros((h, w, 4), np.float32)
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        row = (yy // cell).astype(int)
        inrow = yy % cell
        # row 0: ground stone
        img[..., :3] = v * 0.75 + dk[None, None, :] * 0.2
        img[..., 3] = 1.0
        # row 1: platform slab (brighter top, dark underside)
        slab = (row == 1)
        img[..., :3] = np.where(slab[..., None], v * 0.95 + hi[None, None, :] * 0.1, img[..., :3])
        img[..., :3] = np.where((slab & (inrow > 48))[..., None], dk[None, None, :] * 0.9, img[..., :3])
        # row 2: bricks
        bh, bw = 20, 40
        brick = (((yy % bh) < bh - 2) & (((xx + (yy // bh % 2) * (bw // 2)) % bw) < bw - 2))
        brickrow = (row == 2)
        img[..., :3] = np.where((brickrow & brick)[..., None],
                                col[None, None, :] * (0.6 + 0.4 * n[..., None]), img[..., :3])
        img[..., :3] = np.where((brickrow & ~brick)[..., None], dk[None, None, :] * 0.8, img[..., :3])
        # row 3: spikes on dark base
        spikerow = (row == 3)
        base_mask = spikerow & (inrow > 52)
        tri_x = xx % 32
        tri = spikerow & (inrow <= 52) & (np.abs(tri_x - 16) < (52 - inrow) * 0.28)
        img[..., :3] = np.where(base_mask[..., None], dk[None, None, :] * 0.7, img[..., :3])
        img[..., :3] = np.where(tri[..., None], acc[None, None, :] * (0.7 + 0.3 * n[..., None]), img[..., :3])
        img[..., 3] = np.where(tri | base_mask | (row <= 2), 1.0, 0.0)
        # bevel detail + cracks
        edge = (n > 0.78)
        img[..., :3] += edge[..., None] * hi[None, None, :] * 0.1
        g.save(img, f"{ENV}/tiles_{key}.png")


def build_portraits():
    accents = {0: (255, 190, 90), 1: (120, 230, 255)}
    for name, pidx in (("hoss", 0), ("abdo", 1)):
        acc = np.array(accents[pidx], np.float32) / 255.0
        img = char_frame("idle", 0, 6, acc, pidx == 0)
        g.save(img, f"{UI}/portrait_{name}.png")


if __name__ == "__main__":
    print("== character strips ==")
    build_characters()
    print("== enemy strips ==")
    build_enemies()
    print("== boss grids ==")
    build_bosses()
    print("== tile sheets ==")
    build_tiles()
    print("== portraits ==")
    build_portraits()
    print("STRIPS DONE")
