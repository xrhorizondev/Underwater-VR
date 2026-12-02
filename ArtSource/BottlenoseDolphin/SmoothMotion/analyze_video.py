import json,math,numpy as np,subprocess
from pathlib import Path
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin/SmoothMotion');data=json.loads((P/'BoneMotion.json').read_text())
for entry in data:
 poses=entry['poses'];print(entry['name'])
 for name in ['MAIN','spine.004','spine.007','fluke.L.001']:
  a=np.array([p[name] for p in poses]);dot=np.abs(np.sum(a[:-1]*a[1:],axis=1));steps=np.degrees(2*np.arccos(np.clip(dot,0,1)));print(name,'step max',steps.max(),'seam speeds',steps[0],steps[-1])
for name,rect in [('124501',(0,0,1218,472)),('124435',(350,40,340,240))]:
 p=Path('C:/Users/mobin/Downloads')/('Recording 2026-12-01 '+name+'.mp4');x,y,w,h=rect
 raw=subprocess.check_output(['C:/ffmpeg/bin/ffmpeg.exe','-v','error','-i',str(p),'-vf',f'crop={w}:{h}:{x}:{y},scale=320:160','-f','rawvideo','-pix_fmt','gray','-']);frames=np.frombuffer(raw,dtype=np.uint8).reshape(-1,160,320).astype(float);diff=np.abs(np.diff(frames,axis=0)).mean(axis=(1,2));print(name,'diff',np.round(diff,2).tolist(),'nearDuplicates',int(sum(diff<.03)))
