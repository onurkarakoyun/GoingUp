"""Rank 0.75 s windows of the new capture by action, dropping fades/banners
(window +-1 s must keep luma near the region median) -> picks3.json."""
import json

import numpy as np

rows = np.array(json.load(open("analysis_video_v3.json"))["rows"])
t, score, luma = rows[:, 0], rows[:, 1] + 30 * rows[:, 2], rows[:, 6]
REGIONS = {  # name: (ranges, count, min gap s)
    "combat": ([(30, 88), (100, 115), (130, 338), (345, 388), (440, 515), (520, 558), (570, 632), (650, 665),
                (680, 698), (740, 818), (825, 888), (1090, 1110)], 48, 3.0),
    "boss": ([(905, 1000)], 24, 2.5),
    "escape": ([(1009, 1037)], 8, 2.0),
}
out = {}
for name, (regs, n, gap) in REGIONS.items():
    cands = []
    for a, b in regs:
        med = np.median(luma[(t >= a) & (t < b)])
        for s in np.arange(a, b - 1, 0.25):
            m = (t >= s) & (t < s + 0.75)
            ctx = (t >= s - 1) & (t < s + 1.75)
            if luma[ctx].min() < 0.85 * med or luma[ctx].max() > 1.25 * med:
                continue
            cands.append((float(score[m].mean()), round(float(s), 2)))
    cands.sort(reverse=True)
    picks = []
    for sc, s in cands:
        if all(abs(s - p) >= gap for _, p in picks):
            picks.append((sc, s))
        if len(picks) == n:
            break
    out[name] = sorted(s for _, s in picks)
    print(name, len(out[name]), out[name])
json.dump(out, open("picks3.json", "w"))
