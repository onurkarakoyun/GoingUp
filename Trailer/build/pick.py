import json, numpy as np
d=json.load(open('analysis_video.json')); r=np.array(d['rows']); fps=d['fps']
t,mo,fx,red,cx,cy,lu=r.T
def z(a): return (a-np.median(a))/(np.std(a)+1e-9)
score=z(mo)+1.5*z(fx)
ranges={'combat':[(42,118),(160,215),(222,325),(368,448),(455,505),(600,690)],
        'miniboss':[(505,540)],'chess':[(325,365)],'cups':[(555,580)],'boss':[(728,801)],'escape':[(806,845)]}
win=int(1.2*fps)
k=np.convolve(score,np.ones(win)/win,mode='same')
out={}
for name,rs in ranges.items():
    cand=[]
    for a,b in rs:
        idx=np.where((t>=a)&(t<=b))[0]
        cand+= [(float(k[i]),float(t[i])) for i in idx]
    cand.sort(reverse=True); picks=[]
    for s,tt in cand:
        if all(abs(tt-p[1])>2.5 for p in picks): picks.append((round(s,2),tt))
        if len(picks)>= {'combat':26,'boss':16,'escape':6}.get(name,3): break
    out[name]=sorted(picks,key=lambda x:x[1])
    print(name, out[name])
json.dump(out,open('picks.json','w'))
