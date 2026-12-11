"""v2 trailer: every cut on the 160 BPM grid, music edited at phrase boundaries,
native-4K Unity shots mixed with the player's capture (tracked crop + CAS sharpening),
kinetic 'slam' titles, flashes/zoom punches on accents, grain + vignette finish."""
import hashlib
import json
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, "..", ".."))
VIDEO = r"C:\Users\User\Videos\2026-12-09 02-26-30.mp4"
FR = os.path.join(PROJ, "Trailer", "frames")
OV = os.path.join(ROOT, "cards2")
SEG = os.path.join(ROOT, "seg2")
SFX = os.path.join(PROJ, "Assets", "_Project", "Audio", "Sfx")
MUSIC = os.path.join(PROJ, "Assets", "_Project", "Audio", "Music", "Music_Main.ogg")
OUT = os.path.join(PROJ, "Trailer", "trailer_4k.mp4")
FPS = 60
W, H = 3840, 2160
BEAT = 0.375            # 160 BPM
PHASE = 0.334           # music time of beat 0
COLD = 6.0              # cold open before the music's first downbeat
SECTION_START = {"A": COLD, "B": COLD + 96 * BEAT, "C": COLD + 128 * BEAT}
MUSIC_PARTS = [  # (music_from, music_to, trailer_at)
    (0.0, PHASE + 96 * BEAT, COLD - PHASE),
    (PHASE + 128 * BEAT, PHASE + 160 * BEAT, SECTION_START["B"]),
    (PHASE + 160 * BEAT, 84.0, SECTION_START["C"]),
]
ENC = ["-c:v", "libx264", "-preset", "medium", "-crf", "14", "-pix_fmt", "yuv420p", "-r", str(FPS), "-an"]
FINISH = "eq=contrast=1.06:saturation=1.10,vignette=angle=0.55,noise=alls=7:allf=t"
UPSCALE = f"scale={W}:{H}:flags=lanczos,cas=strength=0.75"

ANALYSIS = json.load(open(os.path.join(ROOT, "analysis_video.json")))


# ------------------------------------------------------------------ sources
def track_crop(t0, dur, cw=1360, ch=765):
    """Crop window that drifts with the action (motion centroid), kept inside the painted room
    and clear of the minimap (x<360) and the timer (top right)."""
    rows = [r for r in ANALYSIS["rows"] if t0 <= r[0] <= t0 + dur]
    def centre(rs):
        if not rs:
            return 960, 560
        return sum(r[4] for r in rs) / len(rs) * 1920, sum(r[5] for r in rs) / len(rs) * 1080
    half = max(1, len(rows) // 2)
    (x0, y0), (x1, y1) = centre(rows[:half]), centre(rows[half:])
    def clamp(x, y):
        x = min(max(x - cw / 2, 360), 1920 - cw)
        y = min(max(y - ch / 2, 150), 1080 - ch - 40)
        return round(x), round(y)
    a, b = clamp(x0, y0), clamp(x1, y1)
    # damp the drift so it reads as a slow camera move, not a jitter
    b = (round(a[0] + (b[0] - a[0]) * 0.6), round(a[1] + (b[1] - a[1]) * 0.6))
    return (f"crop={cw}:{ch}:'{a[0]}+({b[0]}-{a[0]})*t/{dur:.3f}':'{a[1]}+({b[1]}-{a[1]})*t/{dur:.3f}'")


VID_MODES = {
    "kat1": f"crop=1440:810:300:40,{UPSCALE}",
    "escape": f"crop=1440:810:360:0,{UPSCALE}",
    "puzzle": f"crop=1500:844:300:60,{UPSCALE}",
    "bosspunch": f"crop=1248:702:380:70,{UPSCALE}",
}

SEQ_FPS = {"hub_idle": 30, "hub_ride": 30}


def seq_input(folder, start, nframes):
    fps = SEQ_FPS.get(folder, 60)
    return ["-framerate", str(fps), "-start_number", str(start), "-i", os.path.join(FR, folder, "%05d.jpg")], fps


# ------------------------------------------------------------------ edit list
# (section, beat, beats, kind, src, at, fx)   kind: seq(folder, frame) | vid(mode, seconds)
# fx: set of 'flash', 'zoom', 'push' (slow push-in), 'face' (tight 4K crop on Velour)
CC = "cc_c"   # 4K close combat take
COMBAT = [411.2, 413.9, 418.1, 423.3, 427.4, 435.4, 438.7, 443.2, 456.0, 481.0, 486.0, 489.4,
          492.0, 495.1, 608.0, 625.3, 628.2, 630.8, 634.7, 640.0, 646.0, 650.1, 432.4, 458.6]
CC_FRAMES = []  # filled from cc_picks.json


def edl():
    # second pass over the close-combat picks uses the back half of each 90-frame window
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
    # ---- C: 63 beats until the music ends
    C = [
        (0, 2, "seq", "velour_wide", 430, {"flash"}),      # vertical drag lane, wide
        (2, 2, "seq", "velour_mid", 230, set()),           # horizontal drag -> clap
        (4, 2, "seq", "velour_mid", 135, set()),           # goo spit -> puddles
        (6, 2, "vid", "bosspunch", 787.0, set()),
        (8, 1, "seq", "velour_mid", 1325, {"zoom"}),       # clap
        (9, 1, "vid", "bosspunch", 789.6, set()),
        (10, 1, "seq", "velour_mid", 2930, {"face"}),
        (11, 1, "seq", "velour_wide", 1890, set()),
        (12, 4, "seq", "velour_mid", 960, set()),          # breath: vertical drag rises
        (16, 2, "seq", "velour_mid", 1850, {"flash"}),
        (18, 2, "vid", "bosspunch", 741.4, set()),
        (20, 2, "seq", "velour_wide", 1720, set()),
        (22, 2, "seq", "velour_mid", 1760, set()),
        (24, 1, "vid", "bosspunch", 770.4, set()),
        (25, 1, "seq", "velour_mid", 2395, {"zoom"}),
        (26, 1, "seq", "velour_wide", 1500, set()),
        (27, 1, "vid", "bosspunch", 792.2, set()),
        (28, 4, "seq", "velour_wide", 2330, {"push"}),
        (32, 2, "seq", "velour_mid", 2885, {"flash"}),
        (34, 2, "vid", "bosspunch", 773.3, set()),
        (36, 2, "seq", "velour_mid", 2540, {"face"}),
        (38, 1, "seq", "velour_mid", 3455, {"zoom"}),
        (39, 1, "vid", "bosspunch", 748.5, set()),
        (40, 2, "vid", "escape", 806.4, {"flash"}),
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
    ]
    for b, n, k, s, a, fx in C:
        E.append(("C", b, n, k, s, a, fx))
    return E


OVERLAYS = [  # (section, beat, beats, png)
    ("A", 64, 4, "ov_floor"),
    ("B", 0, 4, "ov_outwit"),
    ("C", 0, 4, "ov_velour"),
    ("C", 40, 4, "ov_run"),
]
TITLE_HOLD = 4.4   # seconds the title stays after the music ends


def t_of(section, beat):
    return SECTION_START[section] + beat * BEAT


def frame_of(t):
    return int(round(t * FPS))


# ------------------------------------------------------------------ render
def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True, stdin=subprocess.DEVNULL)
    if r.returncode != 0:
        print(" ".join(cmd)[:2000])
        print(r.stderr[-3000:])
        sys.exit(1)


def seg_path(key):
    return os.path.join(SEG, hashlib.md5(repr(key).encode()).hexdigest()[:12] + ".mp4")


def overlay_chain(ovs, base_label, nframes):
    """ovs: list of (png, start_s, dur_s) relative to the segment. Slam: 1.35x -> 1.0 in 0.18 s."""
    parts, inputs, label = [], [], base_label
    for k, (png, st, du) in enumerate(ovs):
        inputs += ["-loop", "1", "-framerate", str(FPS), "-i", os.path.join(OV, png + ".png")]
        idx = 1 + k
        parts.append(f"[{idx}:v]format=rgba,trim=duration={st + du:.3f},setpts=PTS-STARTPTS,"
                     f"fade=t=in:st={st:.3f}:d=0.08:alpha=1,fade=t=out:st={st + du - 0.25:.3f}:d=0.25:alpha=1,"
                     f"scale=w='{W}*(1+0.35*max(0\\,1-(t-{st:.3f})/0.18))':h=-1:eval=frame[o{k}]")
        parts.append(f"[{label}][o{k}]overlay=x='(W-w)/2':y='(H-h)/2':eval=frame:eof_action=pass[l{k}]")
        label = f"l{k}"
    return inputs, parts, label


def render_clip(key, kind, src, at, nframes, fx, ovs):
    path = seg_path((key, kind, src, at, nframes, sorted(fx), ovs, FINISH, UPSCALE))
    if os.path.exists(path):
        return path
    dur = nframes / FPS
    if kind == "seq":
        inputs, fps = seq_input(src, int(at), nframes)
        base = f"[0:v]fps={FPS}"
        if "face" in fx:
            base += ",crop=2560:1440:640:0"
        base += f",scale={W}:{H}:flags=lanczos"
    else:
        inputs = ["-ss", f"{at:.3f}", "-t", f"{dur + 0.1:.3f}", "-i", VIDEO]
        flt = track_crop(at, dur) + f",{UPSCALE}" if src == "track" else VID_MODES[src]
        base = f"[0:v]{flt}"
    if "push" in fx:      # slow push-in over the shot
        base += (f",scale=w='{W}*(1+0.06*t/{dur:.3f})':h=-1:eval=frame,crop={W}:{H}")
    if "zoom" in fx:      # beat punch: starts 8% in, settles
        base += f",scale=w='{W}*(1+0.08*max(0\\,1-t/0.22))':h=-1:eval=frame,crop={W}:{H}"
    if "flash" in fx:
        base += ",fade=t=in:st=0:d=0.12:color=white"
    if "title" in fx:
        base += f",fade=t=out:st={dur - 0.9:.3f}:d=0.9"
    base += f",{FINISH},setsar=1[v0]"
    ov_inputs, ov_parts, label = overlay_chain(ovs, "v0", nframes)
    fc = ";".join([base] + ov_parts)
    run(["ffmpeg", "-v", "error", "-y", *inputs, *ov_inputs, "-filter_complex", fc, "-map", f"[{label}]",
         "-frames:v", str(nframes), *ENC, path])
    return path


def build():
    global CC_FRAMES
    CC_FRAMES = json.load(open(os.path.join(ROOT, "cc_picks.json")))
    os.makedirs(SEG, exist_ok=True)
    E = edl()
    clips = []
    # cold open: hub (2.4 s) then the shaft ride with GOING DOWN
    clips.append(("cold0", "seq", "hub_idle", 30, frame_of(2.4), {"push"}, []))
    clips.append(("cold1", "seq", "hub_ride", 45, frame_of(COLD) - frame_of(2.4), set(),
                  [("ov_down", 1.2, 2.2)]))
    edges = []
    for i, (sec, b, n, kind, src, at, fx) in enumerate(E):
        t0, t1 = t_of(sec, b), t_of(sec, b + n)
        if "title" in fx:
            t1 = MUSIC_PARTS[-1][2] + (MUSIC_PARTS[-1][1] - MUSIC_PARTS[-1][0]) + TITLE_HOLD
        nfr = frame_of(t1) - frame_of(t0)
        ovs = []
        for (os_, ob, on, png) in OVERLAYS:
            if os_ == sec and b <= ob < b + n:
                ovs.append((png, (ob - b) * BEAT, on * BEAT))
        if "title" in fx:
            ovs.append(("ov_soon", 1.2, (t1 - t0) - 1.2))
        clips.append((f"{sec}{b}", kind, src, at, nfr, fx, ovs))
        edges.append((t0, sec, b, fx))
    # check continuity
    total = 0
    paths = []
    for c in clips:
        print("render", c[0], c[1], c[2], c[3], c[4], flush=True)
        paths.append(render_clip(*c))
        total += c[4]
    with open(os.path.join(SEG, "list.txt"), "w") as f:
        f.write("".join(f"file '{p.replace(os.sep, '/')}'\n" for p in paths))
    video = os.path.join(SEG, "video.mp4")
    run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", os.path.join(SEG, "list.txt"),
         "-c", "copy", video])
    json.dump({"edges": [(round(t, 3), s, b, sorted(fx)) for t, s, b, fx in edges], "frames": total},
              open(os.path.join(SEG, "timeline.json"), "w"), indent=0)
    mix(edges, total / FPS, video)


def mix(edges, total, video):
    inputs = ["-i", video]
    parts, labels = [], []
    # music, cut at phrase boundaries with 15 ms fades
    for k, (a, b, at) in enumerate(MUSIC_PARTS):
        inputs += ["-i", MUSIC]
        d = b - a
        tail = ",afade=t=out:st={:.3f}:d=0.6".format(d - 0.6) if k == len(MUSIC_PARTS) - 1 else \
            ",afade=t=out:st={:.3f}:d=0.015".format(d - 0.015)
        ms = int(at * 1000)
        parts.append(f"[{k + 1}:a]atrim={a:.3f}:{b:.3f},asetpts=PTS-STARTPTS,afade=t=in:d=0.015{tail},"
                     f"aformat=sample_rates=48000:channel_layouts=stereo,volume=0.9,adelay={ms}|{ms}[m{k}]")
        labels.append(f"[m{k}]")
    n0 = len(MUSIC_PARTS) + 1
    title_t = next(t for t, s, b, fx in edges if "title" in fx)
    cues = [
        ("amb_industrial_drone.wav", 0.0, 0.9),
        ("sfx_elevator_ding.wav", 0.4, 0.6),
        ("sfx_grate_door.wav", 1.6, 0.7),
        ("sfx_elevator_rumble.wav", 2.4, 1.0),
        ("sfx_elevator_rumble.wav", 4.4, 0.8),
        ("sfx_elevator_ding.wav", COLD - 0.12, 1.0),
        ("sfx_heartbeat.wav", t_of("B", 24), 1.0),
        ("sfx_heartbeat.wav", t_of("B", 26), 1.0),
        ("sfx_heartbeat.wav", t_of("B", 28), 1.0),
        ("sfx_heartbeat.wav", t_of("B", 30), 1.0),
        ("sfx_escape_siren_urgent.wav", t_of("C", 40), 0.45),
        ("sfx_escape_siren_urgent.wav", t_of("C", 46), 0.4),
        ("sfx_door_slam.wav", title_t, 1.0),
        ("sfx_elevator_ding.wav", title_t + 2.6, 0.9),
    ]
    for t, sec, b, fx in edges:
        if "flash" in fx and "title" not in fx:
            cues.append(("sfx_door_slam.wav", t, 0.55))
        elif "zoom" in fx:
            cues.append(("sfx_hit_enemy.wav", t, 0.5))
    for k, (name, when, vol) in enumerate(cues):
        inputs += ["-i", os.path.join(SFX, name)]
        ms = max(0, int(when * 1000))
        parts.append(f"[{n0 + k}:a]aformat=sample_rates=48000:channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{k}]")
        labels.append(f"[s{k}]")
    parts.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest,"
                 f"atrim=0:{total:.3f},afade=t=out:st={total - 1.2:.3f}:d=1.2,"
                 f"loudnorm=I=-14:TP=-1.5:LRA=11[a]")
    run(["ffmpeg", "-v", "error", "-y", *inputs, "-filter_complex", ";".join(parts),
         "-map", "0:v", "-map", "[a]", "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-maxrate", "68M", "-bufsize", "136M", "-pix_fmt", "yuv420p", "-profile:v", "high", "-level", "5.2", "-c:a", "aac", "-b:a", "256k", "-ar", "48000",
         "-movflags", "+faststart", OUT])
    print("wrote", OUT, round(total, 2), "s")


if __name__ == "__main__":
    build()
