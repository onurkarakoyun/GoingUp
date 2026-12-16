"""Analyse the music (beats, energy sections) and the gameplay capture (action score,
motion centroid) so the cut can sit on the beat and use only the busiest moments."""
import json
import os
import subprocess
import sys

import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, "..", ".."))
MUSIC = os.path.join(PROJ, "Assets", "_Project", "Audio", "Music", "Music_Main.ogg")
VIDEO = sys.argv[2] if len(sys.argv) > 2 else r"C:\Users\User\Videos\2026-12-09 02-26-30.mp4"


def music():
    sr = 22050
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", MUSIC, "-ac", "1", "-ar", str(sr), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    x = np.frombuffer(raw, dtype=np.float32)
    hop, win = 512, 2048
    n = (len(x) - win) // hop
    frames = np.lib.stride_tricks.as_strided(x, (n, win), (x.strides[0] * hop, x.strides[0]))
    spec = np.abs(np.fft.rfft(frames * np.hanning(win), axis=1))
    logspec = np.log1p(spec * 10)
    flux = np.maximum(0, np.diff(logspec, axis=0)).sum(axis=1)
    flux = (flux - flux.mean()) / (flux.std() + 1e-9)
    fps = sr / hop
    # tempo by autocorrelation of onset envelope (60-180 bpm)
    ac = np.correlate(flux, flux, mode="full")[len(flux) - 1:]
    lags = np.arange(len(ac)) / fps
    valid = (lags > 60 / 180) & (lags < 60 / 60)
    period = lags[valid][np.argmax(ac[valid])]
    bpm = 60 / period
    # phase: pick offset maximising onset energy on the grid
    step = period * fps
    best, best_off = -1e9, 0
    for off in np.arange(0, step, 0.5):
        idx = (off + np.arange(0, len(flux) / step - 1) * step).astype(int)
        s = flux[idx].sum()
        if s > best:
            best, best_off = s, off
    beats = [round((best_off + k * step) / fps, 3) for k in range(int((len(flux) - best_off) / step))]
    # loudness per second
    rms = [float(np.sqrt(np.mean(x[i * sr:(i + 1) * sr] ** 2))) for i in range(len(x) // sr)]
    peak_onsets = np.argsort(flux)[::-1][:60] / fps
    return {"bpm": round(float(bpm), 2), "beats": beats, "rms_per_sec": [round(r, 4) for r in rms],
            "strong_onsets": sorted(round(float(t), 2) for t in peak_onsets)}


def video(fps=10, w=192, h=108):
    proc = subprocess.Popen(["ffmpeg", "-v", "error", "-i", VIDEO, "-vf", f"fps={fps},scale={w}:{h}",
                             "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    size = w * h * 3
    prev = None
    out = []
    ys, xs = np.mgrid[0:h, 0:w]
    i = 0
    while True:
        buf = proc.stdout.read(size)
        if len(buf) < size:
            break
        f = np.frombuffer(buf, np.uint8).reshape(h, w, 3).astype(np.float32)
        gray = f.mean(axis=2)
        mx, mn = f.max(axis=2), f.min(axis=2)
        sat = (mx - mn) / (mx + 1)
        fx = float(((mx > 200) & (sat > 0.45)).mean())         # bright saturated VFX (slashes, fire, flashes)
        red = float(((f[..., 0] > 150) & (f[..., 1] < 70)).mean())
        if prev is not None:
            d = np.abs(gray - prev)
            d[:, :int(w * 0.19)] = 0                             # ignore minimap / hearts column
            motion = float(d.mean())
            m = d > 18
            cnt = int(m.sum())
            cx = float(xs[m].mean() / w) if cnt > 30 else 0.5
            cy = float(ys[m].mean() / h) if cnt > 30 else 0.5
        else:
            motion, cx, cy = 0.0, 0.5, 0.5
        out.append([round(i / fps, 2), round(motion, 3), round(fx, 4), round(red, 4), round(cx, 3), round(cy, 3),
                    round(float(gray.mean()), 1)])
        prev = gray
        i += 1
    return {"fps": fps, "cols": ["t", "motion", "fx", "red", "cx", "cy", "luma"], "rows": out}


if __name__ == "__main__":
    which = sys.argv[1]
    data = music() if which == "music" else video()
    with open(os.path.join(ROOT, f"analysis_{which}{sys.argv[3] if len(sys.argv) > 3 else ''}.json"), "w") as f:
        json.dump(data, f)
    if which == "music":
        print("bpm", data["bpm"], "beats", len(data["beats"]), "first", data["beats"][:8])
        print("rms", data["rms_per_sec"])
    else:
        print("frames", len(data["rows"]))
