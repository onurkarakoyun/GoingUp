s = open("build2.py", encoding="utf-8").read()
old_a = s[s.index('    cc = iter(CC_FRAMES)'):s.index('    # ---- C: 63 beats')]
new_a = '''    # second pass over the close-combat picks uses the back half of each 90-frame window
    cc = iter(list(CC_FRAMES) + [(f, a + 45) for f, a in CC_FRAMES])
    cb = iter(COMBAT)
    E = []
    # ---- A: 96 beats
    E.append(("A", 0, 4, "vid", "kat1", 39.6, {"flash"}))
    beat = 4
    for p in ["c", "cc", "c"]:
        if p == "c":
            E.append(("A", beat, 4, "vid", "track", round(next(cb) - 0.3, 2), set()))
        else:
            f, a = next(cc)
            E.append(("A", beat, 4, "seq", f, a, set()))
        beat += 4
    # beat 16..96: 2-beat cuts, native-4K close combat favoured 2:1 over the upscaled capture
    alt = 0
    while beat < 96:
        fx = {"flash"} if beat == 32 else ({"zoom"} if beat % 8 == 0 else set())
        if beat == 24:
            E.append(("A", beat, 2, "vid", "track", 511.4, {"zoom"}))     # miniboss
        elif beat == 56:
            E.append(("A", beat, 2, "vid", "track", 520.1, fx))
        elif beat == 94:
            E.append(("A", beat, 2, "vid", "kat1", 219.0, fx))       # room cleared banner closes the act
        elif alt % 3 == 1:
            E.append(("A", beat, 2, "vid", "track", round(next(cb) - 0.2, 2), fx))
        else:
            f, a = next(cc)
            E.append(("A", beat, 2, "seq", f, a, fx))
        alt += 1
        beat += 2
    # ---- B: 32 beats, breathing but never still for long
    E.append(("B", 0, 8, "vid", "puzzle", 335.8, {"push"}))
    E.append(("B", 8, 4, "vid", "puzzle", 572.6, {"push"}))
    E.append(("B", 12, 4, "vid", "kat1", 727.6, {"push"}))            # the boss-room door opens
    E.append(("B", 16, 8, "seq", "velour_wide", 60, {"push"}))
    E.append(("B", 24, 8, "seq", "velour_mid", 1110, {"push", "face"}))
'''
s = s.replace(old_a, new_a)
s = s.replace('''        (0, 2, "seq", "velour_mid", 230, {"flash"}),       # horizontal drag -> clap
        (2, 2, "seq", "velour_wide", 430, set()),          # vertical drag lane, wide''',
'''        (0, 2, "seq", "velour_wide", 430, {"flash"}),      # vertical drag lane, wide
        (2, 2, "seq", "velour_mid", 230, set()),           # horizontal drag -> clap''')
old_c = s[s.index('        (40, 1, "seq", "velour_mid", 3425, set()),'):s.index('    ]\n    for b, n, k, s, a, fx in C:')]
new_c = '''        (40, 2, "vid", "escape", 806.4, {"flash"}),
        (42, 2, "vid", "escape", 811.6, set()),
        (44, 2, "vid", "escape", 816.6, {"zoom"}),
        (46, 2, "vid", "escape", 824.4, set()),
        (48, 1, "vid", "escape", 828.2, {"zoom"}),
        (49, 1, "vid", "escape", 832.4, set()),
        (50, 1, "vid", "escape", 835.0, set()),
        (51, 1, "vid", "escape", 836.6, set()),
        (52, 2, "vid", "escape", 839.9, set()),
        (54, 2, "vid", "escape", 841.0, set()),
        (56, 7, "seq", "menu_clean", 200, {"flash", "title"}),
'''
s = s.replace(old_c, new_c)
s = s.replace('("A", 64, 4, "ov_floor"),', '("A", 64, 4, "ov_floor"),')
s = s.replace('("B", 0, 6, "ov_outwit"),', '("B", 0, 4, "ov_outwit"),')
s = s.replace('("C", 41, 4, "ov_run"),', '("C", 40, 4, "ov_run"),')
s = s.replace('t_of("C", 41), 0.45', 't_of("C", 40), 0.45').replace('t_of("C", 47), 0.4', 't_of("C", 46), 0.4')
open("build2.py", "w", encoding="utf-8").write(s)
