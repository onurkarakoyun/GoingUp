"""v3 trailer, 1080p, cut only from the 2026-12-16 capture: every cut on the 160 BPM grid,
music edited at phrase boundaries, tracked crop of the playfield (minimap/HUD cropped out),
kinetic titles, flashes and zoom punches on accents. Capture audio is not used."""
import hashlib
import json
import os
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, "..", ".."))
VIDEO = r"C:\Users\User\Videos\2026-12-16 01-12-05.mp4"
OV = os.path.join(ROOT, "cards2")
SEG = os.path.join(ROOT, "seg3")
SFX = os.path.join(PROJ, "Assets", "_Project", "Audio", "Sfx")
MUSIC = os.path.join(PROJ, "Assets", "_Project", "Audio", "Music", "Music_Main.ogg")
OUT = os.path.join(PROJ, "Trailer", "trailer_1080p.mp4")
FPS, W, H = 60, 1920, 1080
BEAT, PHASE, COLD = 0.375, 0.334, 4.5
SECTION_START = {"A": COLD, "B": COLD + 96 * BEAT, "C": COLD + 128 * BEAT}
MUSIC_PARTS = [  # (music_from, music_to, trailer_at)
    (0.0, PHASE + 96 * BEAT, COLD - PHASE),
    (PHASE + 128 * BEAT, PHASE + 160 * BEAT, SECTION_START["B"]),
    (PHASE + 160 * BEAT, 84.0, SECTION_START["C"]),
]
ENC = ["-c:v", "libx264", "-preset", "fast", "-crf", "17", "-pix_fmt", "yuv420p", "-r", str(FPS), "-an"]
FINISH = "eq=contrast=1.06:saturation=1.12,unsharp=5:5:0.6,vignette=angle=0.5"
ROWS = json.load(open(os.path.join(ROOT, "analysis_video_v3.json")))["rows"]

# visually checked windows (start s) of the capture
COMBAT = [139.25, 227.25, 264.75, 312.75, 834.0, 332.25, 151.25, 347.25, 160.75, 366.25, 273.25, 330.75,
          276.5, 374.75, 132.25, 379.0, 255.5, 491.75, 508.25, 580.25, 593.75, 603.75, 606.75, 627.25,
          663.75, 692.25, 755.25, 800.25, 813.25, 816.75, 825.0, 848.0, 866.75, 876.75, 881.75,
          1092.75, 1097.25, 1102.75, 218.75, 283.75, 350.25, 369.25, 382.75, 828.0, 1100.5]
ELITE = [463.0, 520.75, 529.75, 536.0, 539.75, 553.25]
BOSS = [906.0, 908.5, 911.0, 915.75, 918.75, 923.0, 926.25, 930.5, 936.25, 938.75, 942.25, 945.0, 948.25,
        952.25, 955.25, 957.75, 961.5, 965.25, 967.75, 971.25, 973.75, 998.75]
ESCAPE = [1012.5, 1016.0, 1022.0, 1028.25, 1035.0, 1020.0, 1032.5, 1026.0]


def track_crop(t0, dur, cw=1080, ch=608):
    """Crop centred on the room horizontally (x centre 960, clear of the minimap at x<400),
    drifting vertically with the action (motion centroid)."""
    rs = [r for r in ROWS if t0 <= r[0] <= t0 + dur]
    def centre(part):
        if not part:
            return 1060, 540
        return sum(r[4] for r in part) / len(part) * 1920, sum(r[5] for r in part) / len(part) * 1080
    half = max(1, len(rs) // 2)
    (x0, y0), (x1, y1) = centre(rs[:half]), centre(rs[half:])
    def clamp(x, y):
        return round(max(960 - cw / 2, 400)), round(min(max(y - ch / 2, 40), 1080 - ch))
    a, b = clamp(x0, y0), clamp(x1, y1)
    b = (round(a[0] + (b[0] - a[0]) * 0.6), round(a[1] + (b[1] - a[1]) * 0.6))
    return f"crop={cw}:{ch}:'{a[0]}+({b[0]}-{a[0]})*t/{dur:.3f}':'{a[1]}+({b[1]}-{a[1]})*t/{dur:.3f}'"


ZOOM = False  # user wants the full frame with UI; push-ins and zoom punches off for now
CROPS = {  # only the end card is processed; every other shot is the full, uncropped frame
    "menu": "crop=1920:1080:0:0,boxblur=12:2,eq=brightness=-0.18",
}


def edl():
    cb, el, bs, es = iter(COMBAT), iter(ELITE), iter(BOSS), iter(ESCAPE)
    E = []
    # ---- A: 96 beats of combat
    E.append(("A", 0, 4, "track", next(cb), {"flash"}))
    for b in (4, 8, 12):
        E.append(("A", b, 4, "track", next(cb), set()))
    for b in range(16, 96, 2):
        fx = {"flash"} if b == 32 else ({"zoom"} if b % 8 == 0 else set())
        if b in (24, 48, 56, 58, 60, 62):
            E.append(("A", b, 2, "track", next(el), fx))     # elite / miniboss fights
        else:
            E.append(("A", b, 2, "track", next(cb), fx))
    # ---- B: breakdown, puzzles and the boss door
    E += [("B", 0, 8, "room", 401.0, {"push"}),              # chess
          ("B", 8, 4, "room", 721.0, {"push"}),              # cups
          ("B", 12, 4, "room", 428.5, set()),                # chess board goes red
          ("B", 16, 8, "boss", 901.0, {"push"}),             # Velour's room
          ("B", 24, 8, "bossface", 944.0, {"push"})]
    # ---- C: climax, boss then escape, then the title
    pat = [2, 2, 2, 2, 1, 1, 1, 1, 4, 2, 2, 2, 2, 1, 1, 1, 1, 4, 4, 2, 1, 1]  # 40 beats, 22 boss windows
    b = 0
    for k, n in enumerate(pat):
        fx = {"flash"} if b in (0, 16, 32) else ({"zoom"} if n == 1 and b % 2 == 0 else set())
        E.append(("C", b, n, "bossface" if n == 4 else "boss", next(bs), fx))
        b += n
    assert b == 40, b
    for b, n in ((40, 2), (42, 2), (44, 2), (46, 2), (48, 1), (49, 1), (50, 2), (52, 4)):
        E.append(("C", b, n, "trackz", next(es), {"flash"} if b == 40 else ({"zoom"} if n == 1 else set())))
    E.append(("C", 56, 7, "menu", 1070.0, {"flash", "title"}))
    return E


OVERLAYS = [("A", 64, 4, "ov_floor"), ("B", 0, 4, "ov_outwit"), ("C", 0, 4, "ov_velour"), ("C", 40, 4, "ov_run")]
TITLE_HOLD = 4.0


def t_of(sec, beat):
    return SECTION_START[sec] + beat * BEAT


def frame_of(t):
    return int(round(t * FPS))


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True, stdin=subprocess.DEVNULL)
    if r.returncode != 0:
        print(r.stderr[-3000:])
        sys.exit(1)


def render(key, mode, at, nframes, fx, ovs):
    path = os.path.join(SEG, hashlib.md5(repr((key, mode, at, nframes, sorted(fx), ovs, FINISH, CROPS.get(mode))).encode())
                        .hexdigest()[:12] + ".mp4")
    if os.path.exists(path):
        return path
    dur = nframes / FPS
    crop = CROPS.get(mode, "null")
    v = f"[0:v]{crop},scale={W}:{H}:flags=lanczos"
    if ZOOM and "push" in fx:
        v += f",scale=w='{W}*(1+0.07*t/{dur:.3f})':h=-1:eval=frame,crop={W}:{H}"
    if ZOOM and "zoom" in fx:
        v += f",scale=w='{W}*(1+0.08*max(0\\,1-t/0.22))':h=-1:eval=frame,crop={W}:{H}"
    if "flash" in fx:
        v += ",fade=t=in:st=0:d=0.12:color=white"
    if "title" in fx:
        v += f",fade=t=out:st={dur - 0.9:.3f}:d=0.9"
    v += f",{FINISH},setsar=1[v0]"
    parts, inputs, label = [v], [], "v0"
    for k, (png, st, du) in enumerate(ovs):   # slam in: 1.35x -> 1x over 0.18 s
        inputs += ["-loop", "1", "-framerate", str(FPS), "-i", os.path.join(OV, png + ".png")]
        parts.append(f"[{k + 1}:v]format=rgba,trim=duration={st + du:.3f},setpts=PTS-STARTPTS,"
                     f"fade=t=in:st={st:.3f}:d=0.08:alpha=1,fade=t=out:st={st + du - 0.25:.3f}:d=0.25:alpha=1,"
                     f"scale=w='{W}*(1+0.35*max(0\\,1-(t-{st:.3f})/0.18))':h=-1:eval=frame[o{k}]")
        parts.append(f"[{label}][o{k}]overlay=x='(W-w)/2':y='(H-h)/2':eval=frame:eof_action=pass[l{k}]")
        label = f"l{k}"
    tmp = path + ".part.mp4"
    run(["ffmpeg", "-v", "error", "-y", "-ss", f"{at:.3f}", "-t", f"{dur + 0.2:.3f}", "-i", VIDEO, *inputs,
         "-filter_complex", ";".join(parts), "-map", f"[{label}]", "-frames:v", str(nframes), *ENC, tmp])
    for _ in range(20):   # Windows (AV scan) can briefly lock a fresh file
        try:
            os.replace(tmp, path)   # only finished segments enter the cache
            break
        except PermissionError:
            time.sleep(0.5)
    else:
        os.replace(tmp, path)
    return path


def build():
    os.makedirs(SEG, exist_ok=True)
    clips = [("cold", "hub", 1048.0, frame_of(COLD), {"push"}, [])]
    edges = []
    for sec, b, n, mode, at, fx in edl():
        t0, t1 = t_of(sec, b), t_of(sec, b + n)
        if "title" in fx:
            t1 = MUSIC_PARTS[-1][2] + (MUSIC_PARTS[-1][1] - MUSIC_PARTS[-1][0]) + TITLE_HOLD
        ovs = [(png, (ob - b) * BEAT, on * BEAT) for os_, ob, on, png in OVERLAYS if os_ == sec and b <= ob < b + n]
        if "title" in fx:
            ovs.append(("ov_end", 0.5, (t1 - t0) - 0.5))
        clips.append((f"{sec}{b}", mode, at, frame_of(t1) - frame_of(t0), fx, ovs))
        edges.append((t0, fx))
    paths, total = [], 0
    for c in clips:
        print("render", *c[:4], flush=True)
        paths.append(render(*c))
        total += c[3]
    lst = os.path.join(SEG, "list.txt")
    with open(lst, "w") as f:
        f.write("".join(f"file '{p.replace(os.sep, '/')}'\n" for p in paths))
    video = os.path.join(SEG, "video.mp4")
    run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", video])
    mix(edges, total / FPS, video)


def mix(edges, total, video):
    inputs, parts, labels = ["-i", video], [], []
    for k, (a, b, at) in enumerate(MUSIC_PARTS):
        inputs += ["-i", MUSIC]
        d = b - a
        tail = 0.6 if k == len(MUSIC_PARTS) - 1 else 0.015
        ms = int(at * 1000)
        parts.append(f"[{k + 1}:a]atrim={a:.3f}:{b:.3f},asetpts=PTS-STARTPTS,afade=t=in:d=0.015,"
                     f"afade=t=out:st={d - tail:.3f}:d={tail},aformat=sample_rates=48000:channel_layouts=stereo,"
                     f"volume=0.9,adelay={ms}|{ms}[m{k}]")
        labels.append(f"[m{k}]")
    title_t = next(t for t, fx in edges if "title" in fx)
    cues = [("amb_industrial_drone.wav", 0.0, 0.9), ("sfx_elevator_ding.wav", 0.3, 0.6),
            ("sfx_elevator_rumble.wav", 1.2, 1.0), ("sfx_elevator_ding.wav", COLD - 0.12, 1.0),
            *[("sfx_heartbeat.wav", t_of("B", b), 1.0) for b in (24, 26, 28, 30)],
            ("sfx_escape_siren_urgent.wav", t_of("C", 40), 0.45), ("sfx_door_slam.wav", title_t, 1.0),
            ("sfx_elevator_ding.wav", title_t + 2.4, 0.9)]
    for t, fx in edges:
        if "flash" in fx and "title" not in fx:
            cues.append(("sfx_door_slam.wav", t, 0.55))
        elif "zoom" in fx:
            cues.append(("sfx_hit_enemy.wav", t, 0.5))
    n0 = len(MUSIC_PARTS) + 1
    for k, (name, when, vol) in enumerate(cues):
        inputs += ["-i", os.path.join(SFX, name)]
        ms = max(0, int(when * 1000))
        parts.append(f"[{n0 + k}:a]aformat=sample_rates=48000:channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{k}]")
        labels.append(f"[s{k}]")
    parts.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest,atrim=0:{total:.3f},"
                 f"afade=t=out:st={total - 1.2:.3f}:d=1.2,loudnorm=I=-14:TP=-1.5:LRA=11[a]")
    run(["ffmpeg", "-v", "error", "-y", *inputs, "-filter_complex", ";".join(parts), "-map", "0:v", "-map", "[a]",
         "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-movflags", "+faststart", OUT])
    print("wrote", OUT, round(total, 2), "s")


if __name__ == "__main__":
    build()
