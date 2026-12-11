import json, numpy as np
m=json.load(open('analysis_music.json')); b=np.array(m['beats']); s=np.array(m['strong_onsets'])
d=np.array([np.min(np.abs(b-x)) for x in s]); half=np.array([np.min(np.abs(b+0.18575-x)) for x in s])
print('on-grid', (d<0.04).mean(), 'offbeat', (half<0.04).mean(), 'step', np.diff(b).mean())
