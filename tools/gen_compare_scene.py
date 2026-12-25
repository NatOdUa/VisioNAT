#!/usr/bin/env python3
"""Generate clean, atmospheric 1280x720 dark tactical corridor scene (zero text, zero cartoon blobs)."""
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw

W, H = 1280, 720
OUT = Path(__file__).resolve().parents[1] / "website" / "assets" / "compare_raw.webp"


def apply_visionat_lut(rgb: np.ndarray, gamma=1.68, dark_boost=0.55, s_curve=True):
    x = np.arange(256, dtype=np.float32) / 255.0
    y = np.power(np.clip(x, 0.0, 1.0), 1.0 / gamma)
    if dark_boost > 0:
        y += dark_boost * 0.24 * np.power(1.0 - x, 2.15) * (1.0 - np.exp(-x * 16.0))
    if s_curve:
        s = y * y * (3.0 - 2.0 * y)
        y = y * 0.60 + s * 0.40
    return np.clip(y * 255.0, 0, 255).astype(np.uint8)[rgb]


def fbm_noise(h: int, w: int, seed: int = 42) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.5
    for scale in (4, 8, 16, 32, 64):
        nh, nw = max(2, h // scale), max(2, w // scale)
        grid = rng.uniform(-1.0, 1.0, (nh, nw)).astype(np.float32)
        acc += cv2.resize(grid, (w, h), interpolation=cv2.INTER_CUBIC) * amp
        amp *= 0.5
    return acc


def main():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    tex = fbm_noise(H, W, seed=1337)
    fine = fbm_noise(H, W, seed=4096)

    vp_x, vp_y = 640.0, 324.0
    # Cold brutalist concrete interior
    dist = np.sqrt(((xx - vp_x) / 680.0) ** 2 + ((yy - vp_y) / 410.0) ** 2)
    vign = np.clip(1.0 - 0.80 * np.power(dist, 1.25), 0.08, 1.0)

    arr = np.zeros((H, W, 3), dtype=np.float32)
    arr[..., 0] = (12.0 + 18.0 * (1.0 - yy / H)) * vign
    arr[..., 1] = (17.0 + 25.0 * (1.0 - yy / H)) * vign
    arr[..., 2] = (24.0 + 34.0 * (1.0 - yy / H)) * vign

    # Far bunker opening — cool cyan-blue dusk skylight
    dx0, dy0, dx1, dy1 = 548, 210, 732, 422
    haze = np.exp(-(((xx - 640.0) / 145.0) ** 2 + ((yy - 310.0) / 135.0) ** 2))
    arr[..., 0] += haze * 36.0
    arr[..., 1] += haze * 66.0
    arr[..., 2] += haze * 86.0

    # Warm amber emergency beacon glow far right deep in shadow
    amb = np.exp(-(((xx - 980.0) / 190.0) ** 2 + ((yy - 355.0) / 170.0) ** 2))
    arr[..., 0] += amb * 34.0
    arr[..., 1] += amb * 19.0
    arr[..., 2] += amb * 6.0

    # Subtle cyan security light spill far left deep in shadow
    cyn = np.exp(-(((xx - 295.0) / 180.0) ** 2 + ((yy - 365.0) / 160.0) ** 2))
    arr[..., 0] += cyn * 6.0
    arr[..., 1] += cyn * 24.0
    arr[..., 2] += cyn * 30.0

    # Slanted volumetric dust shafts from ceiling vents
    for cx, slope, width, intensity in ((640, 0.0, 125, 0.65), (420, 0.22, 70, 0.28), (865, -0.22, 70, 0.28)):
        bx = cx + (yy - 100.0) * slope
        beam = np.exp(-((xx - bx) / width) ** 2) * np.clip(1.0 - np.maximum(0, yy - 100.0) / 620.0, 0.0, 1.0)
        arr[..., 0] += beam * 14.0 * intensity
        arr[..., 1] += beam * 26.0 * intensity
        arr[..., 2] += beam * 36.0 * intensity

    # Back wall coordinates & smooth wet concrete specular reflection down center aisle (zero stair-stepping!)
    bx0, by0, bx1, by1 = 436, 178, 844, 422
    floor_mask = np.clip((yy - by1) / 14.0, 0.0, 1.0)
    spread = 70.0 + np.maximum(0.0, yy - by1) * 0.48
    sheen = np.exp(-((xx - 640.0) / spread) ** 2) * floor_mask * np.clip(1.0 - np.maximum(0.0, yy - by1) / 380.0, 0.15, 1.0)
    arr[..., 0] += sheen * 20.0
    arr[..., 1] += sheen * 38.0
    arr[..., 2] += sheen * 50.0
    # Add realistic raw concrete mottling
    arr += tex[..., None] * 9.0 + fine[..., None] * 3.5

    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGB").convert("RGBA")
    dr = ImageDraw.Draw(img, "RGBA")

    # Back bunker concrete wall + ribbed armored blast door
    bx0, by0, bx1, by1 = 436, 178, 844, 422
    dr.rectangle([bx0, by0, bx1, by1], fill=(13, 18, 26, 180))
    for rx in range(bx0 + 18, bx1, 28):
        if dx0 - 10 <= rx <= dx1 + 10:
            continue
        dr.line([(rx, by0), (rx, by1)], fill=(26, 36, 50, 145), width=2)
    # Recessed blast doorway frame + partially open heavy shutter
    dr.rectangle([dx0 - 10, dy0 - 10, dx1 + 10, dy1], fill=(16, 22, 31, 230), outline=(44, 62, 82, 210), width=2)
    # Bright dusk exterior slit below half-raised roll shutter
    dr.rectangle([dx0, dy0, dx1, dy1], fill=(38, 66, 84, 235))
    shutter_b = dy0 + 96
    dr.rectangle([dx0, dy0, dx1, shutter_b], fill=(17, 23, 32, 248), outline=(38, 52, 68, 200), width=2)
    for sy in range(dy0 + 16, shutter_b, 16):
        dr.line([(dx0 + 2, sy), (dx1 - 2, sy)], fill=(30, 42, 56, 200), width=2)
    # Far steel ladder & staircase rail visible through haze
    for ry in range(shutter_b + 14, dy1 - 6, 18):
        dr.line([(684, ry), (710, ry)], fill=(20, 34, 44, 155), width=2)
    dr.line([(684, shutter_b), (684, dy1)], fill=(20, 34, 44, 165), width=3)
    dr.line([(710, shutter_b), (710, dy1)], fill=(20, 34, 44, 165), width=3)

    # Perspective concrete floor tiles
    dr.polygon([(bx0, by1), (bx1, by1), (W, H), (0, H)], fill=(11, 15, 22, 130))
    for i in range(-8, 9):
        dr.line([(640 + i * 26, by1), (640 + i * 260, H)], fill=(24, 34, 48, 130), width=2)
    for k in range(1, 12):
        yk = int(by1 + ((k / 11.0) ** 1.95) * (H - by1))
        dr.line([(0, yk), (W, yk)], fill=(22, 31, 44, 135), width=2)

    # Industrial side walls, piping & heavy ribbed columns
    for side in (-1, 1):
        ox = 0 if side < 0 else W
        ix = bx0 if side < 0 else bx1
        dr.polygon([(ox, 0), (ix, by0), (ix, by1), (ox, H)], fill=(6, 9, 14, 145))
        # Conduit pipes running into depth
        for py_out, py_in, w_p, col in ((112, 206, 8, (28, 39, 52, 210)), (134, 218, 5, (20, 29, 40, 210)), (H - 120, by1 - 24, 6, (26, 35, 48, 195))):
            dr.line([(ox, py_out), (ix, py_in)], fill=col, width=w_p)
        # 3 receding steel I-beam columns
        for frac in (0.18, 0.48, 0.78):
            px = int(ox + (ix - ox) * frac)
            pt = int(by0 * frac)
            pb = int(H - (H - by1) * frac)
            pw = int(56 * (1.0 - frac * 0.62))
            dr.rectangle([px - pw // 2, pt, px + pw // 2, pb], fill=(9, 13, 19, 232), outline=(28, 39, 54, 175), width=1)
            # Inner flange groove
            dr.line([(px, pt + 4), (px, pb - 4)], fill=(20, 28, 38, 185), width=max(1, pw // 6))
            # Diagonal hazard stripe near base
            hb = int(34 * (1.0 - frac * 0.5))
            hy0 = pb - int(82 * (1.0 - frac * 0.35))
            dr.rectangle([px - pw // 2 + 3, hy0, px + pw // 2 - 3, hy0 + hb], fill=(82, 60, 18, 210))
            for st in range(-2, 4):
                sx = px - pw // 2 + st * 12
                dr.line([(sx, hy0 + hb), (sx + 10, hy0)], fill=(12, 14, 18, 220), width=4)

    # Ceiling trusses & recessed industrial light strips
    for frac in (0.18, 0.48, 0.78):
        by = int(by0 * frac)
        x_a = int(bx0 * frac)
        x_b = int(W - (W - bx1) * frac)
        bh = int(32 * (1.0 - frac * 0.55))
        dr.rectangle([x_a, max(0, by - bh), x_b, by], fill=(8, 12, 18, 240), outline=(28, 39, 52, 165), width=1)
        lw = int(92 * (1.0 - frac * 0.5))
        dr.rectangle([640 - lw, by - 3, 640 + lw, by + 3], fill=(120, 198, 220, 230))

    # Emergency lights on far walls (amber right, cyan left)
    dr.rounded_rectangle([962, 336, 982, 368], radius=4, fill=(215, 132, 36, 235), outline=(255, 192, 108, 200), width=1)
    dr.rounded_rectangle([294, 344, 314, 376], radius=4, fill=(22, 180, 194, 235), outline=(140, 245, 250, 200), width=1)

    # Heavy military cargo crates & concrete barriers (rich shadow detail revealed by VisioNAT!)
    def draw_crate(x0, y0, x1, y1, tint=0, accent=None):
        dr.ellipse([x0 - 18, y1 - 12, x1 + 22, y1 + 20], fill=(2, 4, 8, 200))
        dr.rounded_rectangle([x0, y0, x1, y1], radius=4, fill=(16 + tint, 21 + tint, 28 + tint, 252), outline=(36 + tint, 48 + tint, 64 + tint, 220), width=2)
        th = max(14, int((y1 - y0) * 0.14))
        dr.rectangle([x0 + 2, y0 + 2, x1 - 2, y0 + th], fill=(25 + tint, 32 + tint, 42 + tint, 248))
        # Cross bracing
        pad = 16
        dr.rectangle([x0 + pad, y0 + th + 10, x1 - pad, y1 - pad], outline=(32 + tint, 43 + tint, 56 + tint, 210), width=3)
        dr.line([(x0 + pad, y0 + th + 10), (x1 - pad, y1 - pad)], fill=(26 + tint, 36 + tint, 48 + tint, 185), width=2)
        dr.line([(x1 - pad, y0 + th + 10), (x0 + pad, y1 - pad)], fill=(26 + tint, 36 + tint, 48 + tint, 185), width=2)
        if accent:
            dr.rectangle([x0 + 24, y0 + th + 20, x0 + 78, y0 + th + 28], fill=accent)
            dr.rectangle([x0 + 24, y0 + th + 34, x0 + 58, y0 + th + 39], fill=(80, 96, 114, 170))
        # Corner latches
        for rx in (x0 + 8, x1 - 8):
            for ry in (y0 + 8, y1 - 8):
                dr.ellipse([rx - 2, ry - 2, rx + 2, ry + 2], fill=(64, 80, 98, 220))

    draw_crate(210, 444, 412, 594, tint=0, accent=(0, 178, 186, 200))
    draw_crate(272, 374, 398, 446, tint=2, accent=None)
    draw_crate(842, 432, 1068, 596, tint=1, accent=(186, 130, 36, 215))
    draw_crate(776, 492, 916, 616, tint=-2, accent=None)
    # Soft atmospheric dust motes in center skylight (subtle, non-distracting)
    rng = np.random.default_rng(99)
    for _ in range(42):
        mx = int(rng.uniform(360, 920))
        my = int(rng.uniform(140, 520))
        ma = int(rng.uniform(18, 52))
        dr.ellipse([mx - 1, my - 1, mx + 1, my + 1], fill=(160, 225, 240, ma))

    # Realistic optical bloom + dark-crush grade + subtle grain
    rgb = np.array(img.convert("RGB"), dtype=np.float32)
    bloom = cv2.GaussianBlur(rgb, (0, 0), sigmaX=26, sigmaY=26)
    rgb = rgb * 0.86 + bloom * 0.24
    # Deep shadow grade representing uncalibrated dark gaming corridor
    rgb = np.power(np.clip(rgb / 255.0, 0.0, 1.0), 1.38) * 255.0
    rgb += rng.uniform(-1.1, 1.1, rgb.shape).astype(np.float32)
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)

    OUT.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgb, mode="RGB").save(OUT, format="WEBP", quality=88, method=6)

    boosted = apply_visionat_lut(rgb, gamma=1.68, dark_boost=0.55, s_curve=True)
    preview = rgb.copy()
    preview[:, W // 2 :] = boosted[:, W // 2 :]
    preview[:, W // 2 - 2 : W // 2 + 2] = (0, 229, 231)
    qc_path = Path(r"C:\Users\w\.gemini\antigravity\brain\ba015ec2-4885-4912-adab-1b481cd975cf\scratch\compare_qc.png")
    qc_path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(preview, mode="RGB").save(qc_path, format="PNG")
    print(f"COMPARE_RAW_OK path={OUT} bytes={OUT.stat().st_size} qc={qc_path}")


if __name__ == "__main__":
    main()
