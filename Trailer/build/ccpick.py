"""Pick high-action, non-overlapping windows from 4K combat takes -> cc_picks.json (list of [folder, start])."""
import json, sys, numpy as np
out = []
for name in sys.argv[1:]:
    rows = json.load(open(f"scan_{name}.json"))
    fr = np.array([r[0] for r in rows]); mot = np.array([r[4] for r in rows]) + 40*np.array([r[2] for r in rows])
    win = 18  # 90 frames at step 5
    score = np.convolve(mot, np.ones(win), "valid")
    used = np.zeros(len(score), bool); picks = []
    for k in np.argsort(score)[::-1]:
        if fr[k] < 60 or used[max(0,k-win):k+win].any(): continue
        used[k] = True; picks.append((int(fr[k]), float(score[k])))
    picks.sort(key=lambda p: -p[1])
    out += [[name, f] for f, s in picks[:14]]
    print(name, [(f, round(s,1)) for f, s in picks[:14]])
json.dump(out, open("cc_picks.json", "w"))
