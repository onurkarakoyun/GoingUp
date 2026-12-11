import subprocess, numpy as np, json
sr=22050
x=np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",r"C:\Users\User\Desktop\ElevatorGame\Assets\_Project\Audio\Music\Music_Main.ogg","-ac","1","-ar",str(sr),"-f","f32le","-"],capture_output=True,stdin=subprocess.DEVNULL).stdout,np.float32)
hop=256;win=1024;n=(len(x)-win)//hop
fr=np.lib.stride_tricks.as_strided(x,(n,win),(4*hop,4))
sp=np.log1p(10*np.abs(np.fft.rfft(fr*np.hanning(win),axis=1)))
fl=np.maximum(0,np.diff(sp,axis=0)).sum(1); fl=(fl-fl.mean())/fl.std(); fps=sr/hop
t=np.arange(len(fl))/fps
best=[]
for bpm in np.arange(70,190,0.02):
    p=60/bpm; ph=(t%p)/p
    # circular mean of flux-weighted phase
    c=np.abs(np.sum(fl.clip(0)*np.exp(2j*np.pi*ph)))/fl.clip(0).sum()
    best.append((c,bpm))
best.sort(reverse=True)
print(best[:8])
c,bpm=best[0]; p=60/bpm; ph=np.angle(np.sum(fl.clip(0)*np.exp(2j*np.pi*(t%p)/p)))/(2*np.pi)*p % p
print('bpm',bpm,'phase',ph)
on=t[(fl>2.5)]
d=np.minimum((on-ph)%p, p-(on-ph)%p); print('onsets within 30ms', (d<0.03).mean(), len(on))
