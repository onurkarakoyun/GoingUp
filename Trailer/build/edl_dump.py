import build2 as b, json
b.CC_FRAMES = json.load(open("cc_picks.json"))
for sec, bt, n, k, s, a, fx in b.edl():
    print(f"{sec}{bt:>3} +{n}b T={b.t_of(sec,bt):6.2f}s {k}:{s}@{a} {','.join(sorted(fx))}")
print("OVERLAYS", b.OVERLAYS)
