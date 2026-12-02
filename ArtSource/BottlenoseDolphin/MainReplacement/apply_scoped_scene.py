import re,subprocess,json
from pathlib import Path
R=Path('D:/GIT Project/Underwater-VR');P=R/'ArtSource/BottlenoseDolphin';scene=R/'Assets/Scenes/Underwater_Realistic.unity'
original=(R/'.utmp/UploadedMainBackup.unity').read_text();assert scene.read_text()==original,'Source scene changed during validation';updated=(R/'.utmp/BottlenoseProject/Assets/Scenes/Underwater_Realistic.unity').read_text()
def parse(text):
 parts=re.split(r'(?=^--- !u!)',text,flags=re.M);docs={int(re.search(r'^--- !u!\d+ &(-?\d+)',d).group(1)):d for d in parts[1:]};return parts[0],docs
def owned(docs):
 roots={i for i,d in docs.items() if re.search(r'^  m_Name: Wreck dolphin [123]$',d,re.M)}
 transforms={i:(int(re.search(r'^  m_GameObject: \{fileID: (-?\d+)\}',d,re.M).group(1)),int(re.search(r'^  m_Father: \{fileID: (-?\d+)\}',d,re.M).group(1))) for i,d in docs.items() if d.startswith('--- !u!4 ') and '  m_Father:' in d}
 selected={i for i,(go,parent) in transforms.items() if go in roots}
 while True:
  more={i for i,(go,parent) in transforms.items() if parent in selected};before=len(selected);selected|=more
  if len(selected)==before:break
 gos={transforms[i][0] for i in selected};result=set(gos)|selected
 for i,d in docs.items():
  match=re.search(r'^  m_GameObject: \{fileID: (-?\d+)\}',d,re.M)
  if match and int(match.group(1)) in gos:result.add(i)
 assert len(roots)==3
 return result
header,old=parse(original);_,new=parse(updated);old_owned=owned(old);new_owned=owned(new);merged={}
for i,d in old.items():
 if i not in old_owned:merged[i]=d
 elif i in new:merged[i]=new[i]
for i in new_owned-old.keys():merged[i]=new[i]
assert all(merged[i]==d for i,d in old.items() if i not in old_owned)
# Keep SceneRoots as the final document for a readable Unity scene.
rootids=[i for i,d in merged.items() if d.startswith('--- !u!1660057539 ')]
text=header+''.join(d for i,d in merged.items() if i not in rootids)+''.join(merged[i] for i in rootids)
scene.write_text(text,encoding='utf-8',newline='\n')
report={'originalDolphinObjects':len(old_owned),'newDolphinObjects':len(new_owned),'unrelatedOriginalObjectsPreserved':len(old)-len(old_owned),'unrelatedEditorGeneratedObjectsExcluded':len(new.keys()-old.keys()-new_owned)}
(P/'MainReplacement/SceneScopeValidation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))

