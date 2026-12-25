from pathlib import Path
import json
import subprocess
import sys
from PIL import Image,ImageDraw

root=Path(__file__).resolve().parent.parent
sys.path.insert(0,str(root/'Tools'/'PreviewVideo'))
import imageio_ffmpeg

frames=root/'Previews'/'AnimationFrames'
files=sorted(frames.glob('frame-*.jpg'))
if len(files)!=300:
    raise RuntimeError(f'Expected 300 completed Unity frames; found {len(files)}')
report=(root/'Previews'/'Lakeside-animation-preview.txt').read_text(encoding='utf-8-sig')
if 'SimulationSeconds: 10' not in report:
    raise RuntimeError('Capture must confirm ten seconds of synchronized animation and gameplay clocks.')
output=root/'Previews'/'Lakeside-Polished-Animation.mp4'
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-y','-loglevel','error','-framerate','30','-i',str(frames/'frame-%04d.jpg'),'-an','-c:v','libx264','-preset','medium','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',str(output)],check=True)
gif_frames=[]
for i in range(6,92,3):
    im=Image.open(files[i]).convert('RGB');im.thumbnail((800,450))
    gif_frames.append(im.quantize(colors=160,method=Image.Quantize.MEDIANCUT))
gif=root/'Previews'/'Lakeside-Polished-Punch.gif'
gif_frames[0].save(gif,save_all=True,append_images=gif_frames[1:],duration=100,loop=0,optimize=False)
sheet=Image.new('RGB',(1600,900),'#131e29')
for k,n in enumerate([15,24,28,32,39,49,210,240]):
    im=Image.open(files[n]).convert('RGB');im.thumbnail((400,225))
    x=k%4*400;y=k//4*450
    sheet.paste(im,(x,y+25));ImageDraw.Draw(sheet).text((x+8,y+6),f'Frame {n} / {n/30:.2f}s',fill='white')
sheet.save(root/'Previews'/'Lakeside-Animation-ContactSheet.jpg',quality=91)
print(json.dumps({'mp4':str(output),'bytes':output.stat().st_size,'frames':len(files),'seconds':10,'gif':str(gif),'scope':'Silent Unity-rendered automated desktop input demonstration, not VIVE footage'},ensure_ascii=False))
