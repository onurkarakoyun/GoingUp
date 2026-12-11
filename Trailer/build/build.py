"""Cut the 4K trailer: per-segment ffmpeg renders, concat, then music + SFX mix.

Sources: the player's 1080p60 gameplay capture (its audio is NOT used), Unity 4K frame
sequences captured in-editor (hub + elevator ride), PIL title cards, game music/SFX.
"""
import json
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, "..", ".."))
VIDEO = r"C:\Users\User\Videos\2026-12-09 02-26-30.mp4"
FRAMES = os.path.join(PROJ, "Trailer", "frames")
CARDS = os.path.join(ROOT, "cards")
SEG = os.path.join(ROOT, "seg")
SFX = os.path.join(PROJ, "Assets", "_Project", "Audio", "Sfx")
MUSIC = os.path.join(PROJ, "Assets", "_Project", "Audio", "Music", "Music_Main.ogg")
OUT = os.path.join(PROJ, "Trailer", "trailer_4k.mp4")
FPS = 60
W, H = 3840, 2160
ENC = ["-c:v", "libx264", "-preset", "medium", "-crf", "15", "-pix_fmt", "yuv420p",
       "-r", str(FPS), "-an"]

SHARP = "unsharp=5:5:0.55:5:5:0.0"
MODES = {
    # combat rooms: crop away map / timer HUD, keep the painted room
    "room": f"crop=1440:810:360:190,scale={W}:{H}:flags=lanczos,{SHARP}",
    # boss arena is tall: full-height arena over a blurred, darkened copy of itself
    "arena": None,
    # punch-in on Velour and her hands
    "punch": f"crop=1248:702:380:70,scale={W}:{H}:flags=lanczos,{SHARP}",
    "full": f"scale={W}:{H}:flags=lanczos,{SHARP}",
    # escape: keep the top-centre countdown in frame
    "escape": f"crop=1440:810:360:0,scale={W}:{H}:flags=lanczos,{SHARP}",
}
ARENA = (f"crop=1160:1080:380:0,split[a][b];"
         f"[b]scale={W}:{H},boxblur=40:2,eq=brightness=-0.22:saturation=1.2[bg];"
         f"[a]scale=2320:{H}:flags=lanczos,{SHARP}[fg];[bg][fg]overlay=(W-w)/2:0")

# (kind, ...) ; durations in seconds
TIMELINE = [
    ("vid", "punch", 738.4, 0.9, None),        # hook: Velour's clap
    ("card", "c_open", 1.6),
    ("seq", "hub_idle", 40, 75, "o_hub"),
    ("seq", "hub_ride", 40, 135, "o_down"),
    ("vid", "room", 39.6, 2.0, None),          # KAT 1 - Sirkin Girisi
    ("vid", "room", 63.5, 1.6, None),
    ("vid", "room", 72.6, 1.5, None),
    ("vid", "room", 93.4, 1.5, None),
    ("vid", "room", 98.4, 1.5, None),
    ("vid", "room", 173.3, 1.4, None),
    ("vid", "room", 219.2, 1.3, None),         # TEMIZLENDI room clear
    ("card", "c_acts", 1.2),
    ("vid", "room", 203.6, 1.2, None),
    ("vid", "room", 253.5, 1.2, None),
    ("vid", "room", 393.5, 1.1, None),
    ("vid", "room", 399.2, 1.2, None),
    ("vid", "room", 469.1, 1.1, None),
    ("vid", "room", 673.5, 1.1, None),
    ("vid", "room", 509.8, 1.8, None),         # mini boss
    ("card", "c_puzzle", 1.2),
    ("vid", "room", 335.6, 2.4, None),         # chess ghosts board
    ("vid", "room", 565.2, 2.4, None),         # cup game
    ("card", "c_her", 1.6),
    ("vid", "arena", 728.0, 2.4, "o_velour"),
    ("vid", "arena", 731.0, 1.8, None),        # vertical hand drag
    ("vid", "punch", 737.6, 2.2, None),        # horizontal drag + clap
    ("vid", "arena", 740.4, 1.6, None),        # burning goo
    ("vid", "punch", 748.4, 1.6, None),
    ("vid", "punch", 770.8, 1.4, None),
    ("vid", "arena", 786.8, 1.4, None),
    ("vid", "punch", 789.4, 1.2, None),
    ("vid", "arena", 791.6, 1.0, None),
    ("card", "c_run", 1.2),
    ("vid", "escape", 806.0, 2.0, None),       # escape countdown
    ("vid", "escape", 815.5, 1.4, None),
    ("vid", "escape", 820.5, 1.3, None),
    ("vid", "escape", 825.5, 1.1, None),
    ("vid", "escape", 830.0, 1.0, None),
    ("vid", "escape", 835.5, 1.0, None),
    ("vid", "escape", 840.3, 1.4, None),
    ("card", "c_title", 5.5),
]


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0:
        print(" ".join(cmd))
        print(r.stderr[-3000:])
        sys.exit(1)


def fade_overlay(dur):
    out = max(0.0, dur - 0.3)
    return f"format=rgba,fade=t=in:st=0.1:d=0.3:alpha=1,fade=t=out:st={out:.2f}:d=0.3:alpha=1"


def seg_path(item):
    import hashlib
    key = hashlib.md5((repr(item) + (MODES.get(item[1]) or "") + ARENA).encode()).hexdigest()[:10]
    return os.path.join(SEG, f"{key}.mp4")


def render(i, item):
    path = seg_path(item)
    kind = item[0]
    if kind == "card":
        _, name, dur = item
        vf = (f"fade=t=in:st=0:d=0.25,fade=t=out:st={dur - 0.25:.2f}:d=0.25" if name != "c_title"
              else f"zoompan=z='1+0.00012*on':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s={W}x{H}:fps={FPS},"
                   f"fade=t=in:st=0:d=0.6,fade=t=out:st={dur - 1.0:.2f}:d=1.0")
        run(["ffmpeg", "-v", "error", "-y", "-loop", "1", "-framerate", str(FPS), "-t", f"{dur}",
             "-i", os.path.join(CARDS, name + ".png"), "-vf", vf, *ENC, "-t", f"{dur}", path])
        return dur, path
    if kind == "seq":
        _, folder, start, count, ov = item
        dur = count / 30.0
        inputs = ["-framerate", "30", "-start_number", str(start),
                  "-i", os.path.join(FRAMES, folder, "%05d.jpg")]
        base = f"[0:v]fps={FPS},scale={W}:{H}"
    else:
        _, mode, start, dur, ov = item
        inputs = ["-ss", f"{start}", "-t", f"{dur}", "-i", VIDEO]
        base = "[0:v]" + (ARENA if mode == "arena" else MODES[mode])
    if ov:
        inputs += ["-loop", "1", "-framerate", str(FPS), "-t", f"{dur}", "-i", os.path.join(CARDS, ov + ".png")]
        fc = f"{base}[v0];[1:v]{fade_overlay(dur)}[ov];[v0][ov]overlay=0:0:shortest=1[v]"
    else:
        fc = f"{base}[v]"
    run(["ffmpeg", "-v", "error", "-y", *inputs, "-filter_complex", fc, "-map", "[v]",
         "-frames:v", str(int(round(dur * FPS))), *ENC, path])
    return dur, path


def main():
    os.makedirs(SEG, exist_ok=True)
    only = set(int(a) for a in sys.argv[1:]) if len(sys.argv) > 1 else None
    t = 0.0
    starts = []
    listing = []
    for i, item in enumerate(TIMELINE):
        path = seg_path(item)
        if (only is not None and i in only) or not os.path.exists(path):
            print(f"render {i:02d} {item}", flush=True)
            dur, path = render(i, item)
        else:
            dur = item[2] if item[0] == "card" else (item[3] / 30.0 if item[0] == "seq" else item[3])
        starts.append((t, item))
        listing.append(f"file '{path.replace(os.sep, '/')}'")
        t += int(round(dur * FPS)) / FPS
    total = t
    with open(os.path.join(SEG, "list.txt"), "w") as f:
        f.write("\n".join(listing) + "\n")
    with open(os.path.join(SEG, "timeline.json"), "w") as f:
        json.dump([{"t": round(s, 3), "item": list(it)} for s, it in starts], f, indent=1)
    print("total", round(total, 2))
    video = os.path.join(SEG, "video.mp4")
    run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", os.path.join(SEG, "list.txt"),
         "-c", "copy", video])
    mix_audio(starts, total, video)


def mix_audio(starts, total, video):
    def at(index):
        return starts[index][0]

    title_t = at(len(TIMELINE) - 1)
    boss_t = next(s for s, it in starts if it[0] == "card" and it[1] == "c_her")
    run_t = next(s for s, it in starts if it[0] == "card" and it[1] == "c_run")
    ride_t = at(2)
    cues = [  # (file, time, volume)
        ("sfx_sword_parry.wav", 0.05, 1.0),
        ("sfx_door_slam.wav", at(1), 0.9),
        ("sfx_elevator_rumble.wav", at(1) + 0.2, 0.9),
        ("sfx_elevator_ding.wav", at(1) + 0.2, 0.7),
        ("sfx_elevator_rumble.wav", ride_t, 1.0),
        ("sfx_elevator_rumble.wav", ride_t + 2.4, 1.0),
        ("sfx_elevator_ding.wav", at(3) - 0.15, 0.9),
        ("sfx_door_slam.wav", at(3), 0.8),
        ("sfx_room_clear.wav", next(s for s, it in starts if it[0] == "vid" and it[2] == 219.2), 0.8),
        ("sfx_stamp.wav", next(s for s, it in starts if it[0] == "card" and it[1] == "c_acts"), 0.9),
        ("sfx_stamp.wav", next(s for s, it in starts if it[0] == "card" and it[1] == "c_puzzle"), 0.9),
        ("sfx_power_down.wav", boss_t - 0.3, 0.9),
        ("sfx_heartbeat.wav", boss_t + 0.1, 1.0),
        ("sfx_heartbeat.wav", boss_t + 0.8, 1.0),
        ("sfx_door_slam.wav", boss_t + 1.6, 1.0),
        ("sfx_door_slam.wav", run_t - 0.05, 1.0),
        ("sfx_escape_siren_urgent.wav", run_t, 0.55),
        ("sfx_escape_siren_urgent.wav", run_t + 2.0, 0.5),
        ("sfx_escape_siren.wav", run_t + 4.0, 0.45),
        ("sfx_door_slam.wav", title_t, 1.0),
        ("sfx_elevator_ding.wav", title_t + 0.5, 0.9),
    ]
    # light hit accents on montage cuts
    for s, it in starts:
        if it[0] == "vid" and it[1] in ("room", "punch") and it[2] not in (219.2, 39.6, 738.4):
            cues.append(("sfx_hit_enemy.wav", s, 0.45))
    inputs = ["-i", video, "-i", MUSIC]
    parts = []
    labels = []
    # music: duck slightly under the cold open, full from the first fight, fade on the title
    parts.append(f"[1:a]atrim=0:{total:.3f},volume=0.85,"
                 f"afade=t=in:st=0:d=2.5,afade=t=out:st={title_t + 3.0:.2f}:d={total - title_t - 3.0:.2f}[mus]")
    labels.append("[mus]")
    for k, (name, when, vol) in enumerate(cues):
        inputs += ["-i", os.path.join(SFX, name)]
        idx = k + 2
        ms = max(0, int(when * 1000))
        parts.append(f"[{idx}:a]aformat=sample_rates=48000:channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{k}]")
        labels.append(f"[s{k}]")
    parts.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0:duration=first,"
                 f"atrim=0:{total:.3f},loudnorm=I=-14:TP=-1.5:LRA=11[a]")
    run(["ffmpeg", "-v", "error", "-y", *inputs, "-filter_complex", ";".join(parts),
         "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-ar", "48000",
         "-movflags", "+faststart", OUT])
    print("wrote", OUT)


if __name__ == "__main__":
    main()
