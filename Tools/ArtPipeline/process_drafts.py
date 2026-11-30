"""Post-process AI animation drafts into game-ready pixel sprite sheets.

Input : Docs/Media/AnimationDrafts/*.webp (flat chroma background, N frames in one row)
Output: Docs/Media/Processed/<Char>_<Action>.png   rows = D, DR, R, UR, U ; columns = frames
        Docs/Media/Processed/preview/*              4x previews, animated GIFs, size lineups

Steps per frame: chroma key -> erode fringe -> premultiplied box downscale to target height
-> alpha threshold -> map colours to the character's model-sheet palette -> 1 px dark outline
-> place in fixed cell with feet on the baseline.
Run: python3 Tools/ArtPipeline/process_drafts.py   (needs Pillow and numpy)
"""
import os
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DRAFTS = os.path.join(ROOT, "Docs/Media/AnimationDrafts")
SHEETS = os.path.join(ROOT, "Docs/Media/ModelSheets")
OUT = os.path.join(ROOT, "Docs/Media/Processed")
PREVIEW = os.path.join(OUT, "preview")
DIRS = ["D", "DR", "R", "UR", "U"]
OUTLINE = (7, 8, 15)
BG = (33, 41, 59)  # bus floor navy, for previews only

CHARS = {
    # cell, character height (art px), feet baseline y, chroma key, palette size
    "Player": dict(cell=128, height=80, base=104, key=(255, 0, 255), colors=32,
                   model="Player_ModelSheet_v1.webp"),
    "Zombie": dict(cell=96, height=72, base=84, key=(0, 255, 0), colors=24,
                   model="Zombie_ModelSheet_v2.webp"),
}

# action: frames, fps, per-direction file, align ("frame" = re-centre every frame, "sheet" = keep source motion)
ACTIONS = {
    ("Player", "Walk"):    dict(frames=6, fps=10, align="frame", files={"D": "Player_Walk_D_v2", "DR": "Player_Walk_DR_v1", "R": "Player_Walk_R_v1", "UR": "Player_Walk_UR_v1", "U": "Player_Walk_U_v1"}),
    ("Player", "Idle"):    dict(frames=4, fps=6, align="frame", files={"D": "Player_Idle_D_v1", "DR": "Player_Idle_DR_v1", "R": "Player_Idle_R_v1", "UR": "Player_Idle_UR_v1", "U": "Player_Idle_U_v1"}),
    ("Player", "AttackA"): dict(frames=3, fps=12, align="sheet", files={"D": "Player_AttackA_D_v2", "DR": "Player_AttackA_DR_v1", "R": "Player_AttackA_R_v1", "UR": "Player_AttackA_UR_v1", "U": "Player_AttackA_U_v2"}),
    ("Player", "Hurt"):    dict(frames=2, fps=8, align="sheet", files={"D": "Player_Hurt_D_v1", "DR": "Player_Hurt_DR_v1", "R": "Player_Hurt_R_v1", "UR": "Player_Hurt_UR_v1", "U": "Player_Hurt_U_v1"}),
    ("Zombie", "Walk"):    dict(frames=6, fps=8, align="frame", files={"D": "Zombie_Walk_D_v1", "DR": "Zombie_Walk_DR_v1", "R": "Zombie_Walk_R_v1", "UR": "Zombie_Walk_UR_v1", "U": "Zombie_Walk_U_v1"}),
    ("Zombie", "Attack"):  dict(frames=4, fps=8, align="sheet", files={"D": "Zombie_Attack_D_v1", "DR": "Zombie_Attack_DR_v1", "R": "Zombie_Attack_R_v1", "UR": "Zombie_Attack_UR_v1", "U": "Zombie_Attack_U_v1"}),
    ("Zombie", "Hit"):     dict(frames=2, fps=8, align="sheet", files={"D": "Zombie_Hit_D_v1", "DR": "Zombie_Hit_DR_v1", "R": "Zombie_Hit_R_v1", "UR": "Zombie_Hit_UR_v1", "U": "Zombie_Hit_U_v2"}),
    ("Zombie", "Death"):   dict(frames=6, fps=10, align="sheet", scale_from_first=True, files={"D": "Zombie_Death_D_v1"}),
}


def fg_mask(rgb, key):
    return np.abs(rgb - np.array(key)).sum(2) > 150


def build_palette(char):
    cfg = CHARS[char]
    rgb = np.array(Image.open(os.path.join(SHEETS, cfg["model"])).convert("RGB")).astype(int)
    m = fg_mask(rgb, cfg["key"])
    m = np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(9))) > 0
    px = rgb[m].astype(np.uint8).reshape(-1, 1, 3)
    q = Image.fromarray(px, "RGB").quantize(colors=cfg["colors"], method=Image.Quantize.MEDIANCUT)
    pal = np.array(q.getpalette()[: cfg["colors"] * 3]).reshape(-1, 3)
    return pal


def frame_boxes(mask, frames):
    h, w = mask.shape
    cw = w / frames
    boxes = []
    for i in range(frames):
        x0, x1 = int(i * cw), int((i + 1) * cw)
        ys, xs = np.nonzero(mask[:, x0:x1])
        boxes.append((x0 + xs.min(), x0 + xs.max() + 1, ys.min(), ys.max() + 1))
    return boxes


def downscale(rgb, alpha, scale):
    h, w = alpha.shape
    nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
    a = Image.fromarray((alpha * 255).astype(np.uint8)).resize((nw, nh), Image.BOX)
    pm = [Image.fromarray((rgb[..., c] * alpha).astype(np.uint8)).resize((nw, nh), Image.BOX) for c in range(3)]
    A = np.array(a).astype(float) / 255
    out = np.stack([np.array(p).astype(float) for p in pm], 2) / np.maximum(A[..., None], 1e-3)
    return np.clip(out, 0, 255), A > 0.5


def drop_specks(mask, min_px=6):
    """Remove tiny isolated islands (noise left by chroma keying)."""
    from collections import deque
    h, w = mask.shape
    seen = np.zeros_like(mask)
    out = mask.copy()
    for y in range(h):
        for x in range(w):
            if mask[y, x] and not seen[y, x]:
                comp, q = [], deque([(y, x)])
                seen[y, x] = True
                while q:
                    cy, cx = q.popleft(); comp.append((cy, cx))
                    for ny, nx in ((cy+1, cx), (cy-1, cx), (cy, cx+1), (cy, cx-1)):
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True; q.append((ny, nx))
                if len(comp) < min_px:
                    for cy, cx in comp:
                        out[cy, cx] = False
    return out


def to_palette(rgb, mask, pal):
    flat = rgb[mask]
    d = ((flat[:, None, :] - pal[None, :, :]) ** 2).sum(2)
    out = rgb.copy()
    out[mask] = pal[d.argmin(1)]
    return out


def outline(rgb, mask):
    m = mask.copy()
    edge = m & ~(np.roll(m, 1, 0) & np.roll(m, -1, 0) & np.roll(m, 1, 1) & np.roll(m, -1, 1))
    edge[0, :] |= m[0, :]; edge[-1, :] |= m[-1, :]; edge[:, 0] |= m[:, 0]; edge[:, -1] |= m[:, -1]
    rgb = rgb.copy()
    rgb[edge] = OUTLINE
    return rgb


def process_sheet(char, action, cfg, pal, report):
    c = CHARS[char]
    rows = []
    for d in DIRS:
        name = cfg["files"].get(d)
        if not name:
            continue
        rgb = np.array(Image.open(os.path.join(DRAFTS, name + ".webp")).convert("RGB")).astype(float)
        mask = fg_mask(rgb, c["key"])
        boxes = frame_boxes(mask, cfg["frames"])
        heights = [b[3] - b[2] for b in boxes]
        ref = heights[0] if cfg.get("scale_from_first") else float(np.median(heights))
        scale = c["height"] / ref
        # erode ~1 art px worth of source fringe
        er = max(3, int(round(0.6 / scale)) | 1)
        core = np.array(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(er))) > 0
        cells, clipped = [], 0
        small_frames = []
        for (x0, x1, y0, y1) in boxes:
            s_rgb, s_m = downscale(rgb[y0:y1, x0:x1], core[y0:y1, x0:x1].astype(float), scale)
            s_m = drop_specks(s_m)
            s_rgb = to_palette(s_rgb, s_m, pal)
            s_rgb = outline(s_rgb, s_m)
            small_frames.append((s_rgb, s_m, x0))
        # horizontal anchor
        def torso_cx(m):
            h = m.shape[0]
            band = m[int(h * 0.3): int(h * 0.6)]
            xs = np.nonzero(band.any(0))[0]
            return (xs.min() + xs.max()) / 2 if len(xs) else m.shape[1] / 2
        if cfg["align"] == "sheet":
            # one offset for the whole row: keeps the source's in-place motion
            src_x = [x0 * scale for (_, _, x0) in small_frames]
            cx0 = torso_cx(small_frames[0][1])
        for i, (s_rgb, s_m, x0) in enumerate(small_frames):
            if cfg["align"] == "frame":
                px = int(round(c["cell"] / 2 - torso_cx(s_m)))
            else:
                frame_local = (boxes[i][0] - (i * (rgb.shape[1] / cfg["frames"]))) * scale
                frame0_local = (boxes[0][0] - 0) * scale
                px = int(round(c["cell"] / 2 - cx0 + (frame_local - frame0_local)))
            py = c["base"] - s_m.shape[0]
            cell = np.zeros((c["cell"], c["cell"], 4), np.uint8)
            h, w = s_m.shape
            for yy in range(h):
                ty = py + yy
                if not (0 <= ty < c["cell"]):
                    clipped += int(s_m[yy].sum()); continue
                for xx in np.nonzero(s_m[yy])[0]:
                    tx = px + xx
                    if 0 <= tx < c["cell"]:
                        cell[ty, tx, :3] = s_rgb[yy, xx]; cell[ty, tx, 3] = 255
                    else:
                        clipped += 1
            cells.append(cell)
        report.append(f"{char}_{action}_{d}: scale={scale:.4f} src_heights={heights} clipped_px={clipped}")
        rows.append((d, cells))
    return rows


def save_outputs(char, action, cfg, rows):
    c = CHARS[char]
    n = cfg["frames"]
    sheet = np.zeros((c["cell"] * len(rows), c["cell"] * n, 4), np.uint8)
    for r, (_, cells) in enumerate(rows):
        for i, cell in enumerate(cells):
            sheet[r * c["cell"]:(r + 1) * c["cell"], i * c["cell"]:(i + 1) * c["cell"]] = cell
    Image.fromarray(sheet, "RGBA").save(os.path.join(OUT, f"{char}_{action}.png"))
    # preview: 3x, all directions side by side, animated
    k = 3
    gif = []
    for i in range(n):
        canvas = Image.new("RGBA", (c["cell"] * len(rows), c["cell"]), BG + (255,))
        for r, (_, cells) in enumerate(rows):
            canvas.alpha_composite(Image.fromarray(cells[i], "RGBA"), (r * c["cell"], 0))
        gif.append(canvas.resize((canvas.width * k, canvas.height * k), Image.NEAREST).convert("RGB"))
    gif[0].save(os.path.join(PREVIEW, f"{char}_{action}.gif"), save_all=True, append_images=gif[1:],
                duration=int(1000 / cfg["fps"]), loop=0)
    return rows


def lineup(char, all_rows):
    """First frame of every action x direction on one baseline, to compare sizes."""
    c = CHARS[char]
    items = [(a, d, cells[0]) for a, rows in all_rows for d, cells in rows]
    k = 3
    W = c["cell"] * len(items)
    canvas = Image.new("RGBA", (W, c["cell"]), BG + (255,))
    for i, (_, _, cell) in enumerate(items):
        canvas.alpha_composite(Image.fromarray(cell, "RGBA"), (i * c["cell"], 0))
    arr = np.array(canvas)
    arr[c["base"], :, :3] = (220, 60, 60)          # feet baseline
    arr[c["base"] - c["height"], :, :3] = (60, 200, 220)  # target head height
    Image.fromarray(arr).resize((W * k, c["cell"] * k), Image.NEAREST).save(os.path.join(PREVIEW, f"{char}_lineup.png"))
    return [f"{a}_{d}" for a, d, _ in items]


def main():
    os.makedirs(PREVIEW, exist_ok=True)
    report = []
    for char in CHARS:
        pal = build_palette(char)
        all_rows = []
        for (ch, action), cfg in ACTIONS.items():
            if ch != char:
                continue
            rows = process_sheet(char, action, cfg, pal, report)
            save_outputs(char, action, cfg, rows)
            all_rows.append((action, rows))
        order = lineup(char, all_rows)
        report.append(f"{char} lineup order: {', '.join(order)}")
    with open(os.path.join(OUT, "report.txt"), "w") as f:
        f.write("\n".join(report) + "\n")
    print("\n".join(report))


if __name__ == "__main__":
    main()
