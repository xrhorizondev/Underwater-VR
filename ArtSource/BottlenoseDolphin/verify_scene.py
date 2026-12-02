from pathlib import Path
import re,subprocess,json
R=Path('D:/GIT Project/Underwater-VR');p=R/'Assets/Scenes/Underwater_Realistic.unity';old=subprocess.check_output(['git','show','HEAD:Assets/Scenes/Underwater_Realistic.unity'],cwd=R).decode();text=p.read_text();oldids={int(x) for x in re.findall(r'^--- !u!\d+ &(-?\d+)',old,re.M)};parts=re.split(r'(?=^--- !u!)',text,flags=re.M)
for i in range(1,len(parts)):
 ident=int(re.match(r'--- !u!\d+ &(-?\d+)',parts[i]).group(1))
 if ident not in oldids:parts[i]='\n'.join(line.rstrip() for line in parts[i].split('\n'))
text=''.join(parts);p.write_text(text,encoding='utf-8',newline='\n')
def missing(t):
 ids={int(x) for x in re.findall(r'^--- !u!\d+ &(-?\d+)',t,re.M)};refs={int(x) for x in re.findall(r'\{fileID: (-?\d+)\}',t)};return refs-ids-{0}
added=missing(text)-missing(old);assert not added,added
print('FINAL_SCENE_REFERENCE_CHECK_PASSED')
