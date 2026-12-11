import json
import subprocess
import sys

p = json.load(open("picks.json"))
V = r"C:\Users\User\Videos\2026-12-09 02-26-30.mp4"
S = sys.argv[1]
i = 0
for name in ["combat", "miniboss", "chess", "cups", "boss", "escape"]:
    for s, t in p[name]:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", str(t), "-i", V, "-frames:v", "1", "-vf",
                        "scale=480:-1,drawtext=fontfile='C\\:/Windows/Fonts/arial.ttf':text='%s %.1f':x=4:y=4:"
                        "fontsize=22:fontcolor=yellow:box=1:boxcolor=black" % (name, t),
                        f"{S}/{i:03d}.jpg"], stdin=subprocess.DEVNULL)
        i += 1
