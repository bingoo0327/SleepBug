import numpy as np, soundfile as sf
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT = Path(r"I:\NewWork2026\SleepBug\音效样音_20261208_深海生物鸣叫")
files = sorted(OUT.glob("*.wav"))

# ---------- numeric checks ----------
for f in files:
    x, sr = sf.read(str(f), dtype="float64")
    d = np.abs(np.diff(x))
    print(f"{f.name:<20} dur={len(x)/sr:5.2f} peak={np.max(np.abs(x)):.3f} "
          f"maxstep={d.max():.4f} dc={x.mean():+.2e} "
          f"start={np.max(np.abs(x[:20])):.4f}")

# ---------- spectrogram sheet ----------
W, H = 1100, 60 + 200 * len(files)
img = Image.new("RGB", (W, H), (6, 14, 24))
dr = ImageDraw.Draw(img)
try:
    ft = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 16)
except Exception:
    ft = ImageFont.load_default()

for i, f in enumerate(files):
    x, sr = sf.read(str(f), dtype="float64")
    nfft, hop = 2048, 256
    frames = 1 + max(0, (len(x) - nfft) // hop)
    S = np.zeros((nfft // 2 + 1, frames))
    win = np.hanning(nfft)
    for k in range(frames):
        seg = x[k * hop:k * hop + nfft] * win
        S[:, k] = np.abs(np.fft.rfft(seg))
    S = 20 * np.log10(S + 1e-9)
    S -= S.max()
    S = np.clip((S + 70) / 70, 0, 1)
    top = 5000
    rows = int(top / (sr / 2) * S.shape[0])
    S = S[:rows][::-1]
    y0 = 60 + i * 200
    dr.text((16, y0 - 24), f.name, font=ft, fill=(200, 230, 245))
    im = Image.fromarray((np.stack([S * 180, S * 235, S * 255], -1)).astype(np.uint8))
    im = im.resize((W - 80, 170))
    img.paste(im, (40, y0))
    # 0-5k 刻度
    for hz in (500, 1000, 2000, 3000, 4000, 5000):
        yy = y0 + 170 - int(hz / top * 170)
        dr.line([(36, yy), (40, yy)], fill=(120, 160, 180))
        dr.text((4, yy - 8), f"{hz//1000}k" if hz >= 1000 else str(hz), font=ft,
                fill=(120, 160, 180))

img.save(OUT / "00_频谱总览.png")
print("saved spectrogram")
