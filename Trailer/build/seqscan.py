"""Scan a 4K frame folder: per-frame red-lane (drag telegraph), orange (goo/fire) and motion, to find attack beats."""
import json
import os
import sys

import numpy as np
from PIL import Image

folder = sys.argv[1]
step = int(sys.argv[2]) if len(sys.argv) > 2 else 5
files = sorted(os.listdir(folder))
rows = []
prev = None
for i in range(0, len(files), step):
    im = Image.open(os.path.join(folder, files[i]))
    im.draft("RGB", (480, 270))
    a = np.asarray(im.convert("RGB").resize((240, 135)), dtype=np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    red = float(((r > 150) & (g < 60) & (b < 90)).mean())
    orange = float(((r > 200) & (g > 90) & (g < 190) & (b < 80)).mean())
    pink = float(((r > 180) & (b > 150) & (g < 140)).mean())
    gray = a.mean(axis=2)
    motion = float(np.abs(gray - prev).mean()) if prev is not None else 0.0
    prev = gray
    rows.append([i, round(red, 4), round(orange, 4), round(pink, 4), round(motion, 3)])
name = os.path.basename(folder.rstrip("/\\"))
json.dump(rows, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), f"scan_{name}.json"), "w"))
# report: red-lane onsets (drags) and pink peaks (claps)
red = np.array([x[1] for x in rows]); pink = np.array([x[3] for x in rows]); mot = np.array([x[4] for x in rows])
on = [rows[k][0] for k in range(1, len(rows)) if red[k] > 0.01 and red[k - 1] <= 0.01]
print(name, "frames", len(files))
print("drag onsets", on)
pk = [rows[k][0] for k in range(1, len(rows) - 1) if pink[k] > max(0.004, pink[k - 1], pink[k + 1]) and pink[k] > np.percentile(pink, 92)]
print("pink peaks", pk)
mk = np.argsort(mot)[::-1][:15]
print("motion peaks", sorted(rows[k][0] for k in mk))
