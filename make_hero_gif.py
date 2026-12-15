# -*- coding: utf-8 -*-
"""Generate hero.gif — a seamless looping animated aurora background for the hero panel.
Writes hero.gif + a few preview PNG frames (hero_frame_0.png / hero_frame_mid.png)."""
import numpy as np
from PIL import Image
import os

HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 700, 192
N = 40
DUR = 120  # ms per frame -> ~5.3 s loop

xs = np.linspace(0.0, 1.0, W, dtype=np.float32)
ys = np.linspace(0.0, 1.0, H, dtype=np.float32)
xu, yu = np.meshgrid(xs, ys)          # H x W
xx = np.arange(W, dtype=np.float32)[None, :]
yy = np.arange(H, dtype=np.float32)[:, None]


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# base diagonal gradient (close to previous hero gradient 34,38,86 -> 15,18,36)
t = np.clip(0.80 * xu + 0.42 * yu, 0.0, 1.0)[..., None]
base = np.array([33, 37, 86], np.float32) * (1 - t) + np.array([13, 16, 32], np.float32) * t

# fixed star field
rng = np.random.default_rng(20261215)
NS = 30
star_x = rng.uniform(0.02, 0.98, NS)
star_y = rng.uniform(0.06, 0.94, NS)
star_ph = rng.uniform(0, 1, NS)
star_sz = rng.uniform(0.75, 1.35, NS)
star_br = rng.uniform(0.25, 0.8, NS)


def frame(ph):
    """ph in [0,1) — all phases are periodic so the loop is seamless."""
    a = 2 * np.pi * ph
    img = base.copy()

    # --- aurora ribbons (violet / blue / teal) ---
    ribbons = [
        # color, base y, sigma px, amp px, freq, harmonic, gain, phase
        ((124, 107, 255), 0.34, 30.0, 30.0, 1.15, 2.20, 0.50, 0.0),
        ((72, 118, 255), 0.62, 34.0, 22.0, 0.90, 1.70, 0.38, 1.8),
        ((62, 214, 200), 0.86, 24.0, 18.0, 1.35, 2.60, 0.32, 3.4),
    ]
    for idx, (col, yc0, sig, amp, freq, harm, gain, off) in enumerate(ribbons):
        sign = 1 if idx % 2 == 0 else -1
        yc = (H * yc0
              + amp * np.sin(2 * np.pi * (xs * freq + sign * ph) + off)
              + amp * 0.45 * np.sin(2 * np.pi * (xs * harm - 2 * sign * ph) + off * 1.7))
        band = np.exp(-((yy - yc[None, :]) / sig) ** 2)
        # stronger on the right, gentle on the left (keeps power button / text readable)
        m = 0.28 + 0.72 * smoothstep(0.18, 0.78, xs)
        inten = band * m[None, :] * gain
        img += inten[..., None] * np.array(col, np.float32)

    # --- slow diagonal light sweep ---
    band_c = (0.15 + 1.15 * ph) * (W + H * 0.5)
    diag = (xx + 0.5 * yy - band_c) / 90.0
    sweep = np.exp(-diag * diag) * 0.07
    img += sweep[..., None] * np.array([150, 160, 255], np.float32)

    # --- twinkling stars ---
    for k in range(NS):
        sx = star_x[k] * (W - 1) + 3.0 * np.sin(a + k)
        sy = star_y[k] * (H - 1) + 2.0 * np.cos(a + 1.7 * k)
        tw = 0.45 + 0.55 * np.sin(2 * np.pi * (ph + star_ph[k])) ** 2
        g = np.exp(-(((xx - sx) ** 2 + (yy - sy) ** 2) / (2 * star_sz[k] ** 2)))
        img += (g * star_br[k] * tw * 120.0)[..., None] * np.array([210, 220, 255], np.float32)

    # lift the dark bottom a touch so the teal ribbon is visible
    return np.clip(img, 0, 255).astype(np.uint8)


frames_rgb = []
for i in range(N):
    arr = frame(i / N)
    frames_rgb.append(Image.fromarray(arr, "RGB"))

# ---- global palette for smaller GIF ----
mosaic_strip = Image.new("RGB", (W, H * 3))
for j, idx in enumerate((0, N // 3, (2 * N) // 3)):
    mosaic_strip.paste(frames_rgb[idx], (0, j * H))
pal_src = mosaic_strip.quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)

pal_frames = []
for im in frames_rgb:
    q = im.quantize(palette=pal_src, dither=Image.Dither.FLOYDSTEINBERG)
    pal_frames.append(q)

out = os.path.join(HERE, "hero.gif")
pal_frames[0].save(out, save_all=True, append_images=pal_frames[1:], duration=DUR, loop=0, optimize=True)

frames_rgb[0].save(os.path.join(HERE, "hero_frame_0.png"))
frames_rgb[N // 2].save(os.path.join(HERE, "hero_frame_mid.png"))
print("hero.gif", os.path.getsize(out), "bytes", "frames", N, "size", W, "x", H)

