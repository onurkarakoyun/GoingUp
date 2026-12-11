import build2 as b, json, os
b.CC_FRAMES = json.load(open("cc_picks.json"))
os.makedirs(b.SEG, exist_ok=True)
E = b.edl()
print(len(E), "clips; last beat", E[-1][:3])
tests = [("cold1","seq","hub_ride",45,240,set(),[("ov_down",1.2,2.2)]),
         ("A4","vid","track",413.6,90,set(),[]),
         ("A40","seq","cc_c",1280,45,{"zoom"},[]),
         ("C0","seq","velour_mid",230,45,{"flash"},[("ov_velour",0,1.5)])]
for t in tests: print(b.render_clip(*t))
