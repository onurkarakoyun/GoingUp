"""Rank 0.75 s windows of the new capture by action (motion + VFX) per section -> picks3.json."""
import json
import numpy as np

rows = np.array(json.load(open("analysis_video_v3.json"))["rows"])
t, score = rows[:, 0], rows[:, 1] + 30 * rows[:, 2]
REGIONS = {
    "combat": [(30, 88), (100, 115), (130, 338), (345, 395), (440, 515), (520, 558), (570, 635), (650, 665),
               (680, 698), (740, 818), (825, 888), (1090, 1115)],
    "boss": [(900, 1003)],
    "escape": [(1005, 1037)],
}
N = {"combat": 40, "boss": 24, "escape": 10}
out = {}
for name, regs in REGIONS.items():
    cands = []
    for a, b in regs:
        for s in np.arange(a, b - 1, 0.25):
            m = (t >= s) & (t < s + 0.75)
            cands.append((float(score[m].mean()), round(float(s), 2)))
    cands.sort(reverse=True)
    picks = []
    gap = 2.5 if name != "combat" else 4.0
    for sc, s in cands:
        if all(abs(s - p) >= gap for _, p in picks):
            picks.append((sc, s))
        if len(picks) == N[name]:
            break
    out[name] = sorted(s for _, s in picks)
    print(name, out[name])
json.dump(out, open("picks3.json", "w"))
assert all(len(v) >= 8 for v in out.values())
