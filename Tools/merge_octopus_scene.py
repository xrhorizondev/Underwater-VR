"""Transfer only the tested octopus subtree and its owning scene components.
Unity may serialize new defaults on unrelated animals when saving the full scene.
This keeps those unrelated source blocks byte-for-byte intact.
"""
import re,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
source=root/'Assets/Scenes/Underwater_Realistic.unity'
tested=root/'.utmp/BottlenoseProject/Assets/Scenes/Underwater_Realistic.unity'
def parse(path):
 text=path.read_text(encoding='utf-8');chunks=re.split(r'(?m)(?=^--- !u!)',text);blocks={};order=[]
 for b in chunks[1:]:
  match=re.match(r'--- !u!(\d+) &(\d+)',b);assert match
  key=int(match[2]);blocks[key]=(int(match[1]),b);order.append(key)
 return chunks[0],blocks,order
def field(block,name):
 m=re.search(r'(?m)^ +'+name+r': \{fileID: (\d+)\}',block);return int(m[1]) if m else None
def wrapper(blocks):
 for key,(kind,b) in blocks.items():
  if kind==4 and field(b,'m_Father')==863812923:
   go=field(b,'m_GameObject')
   if go in blocks and '\n  m_Name: Prepared animated model\n' in blocks[go][1]:return key
 raise RuntimeError('Octopus wrapper missing')
def subtree(blocks):
 transforms={wrapper(blocks)};objects=set();prefabs=set();selected=set()
 while True:
  before=(len(transforms),len(objects),len(prefabs),len(selected))
  for key,(kind,b) in blocks.items():
   if kind==4 and (key in transforms or field(b,'m_Father') in transforms):
    transforms.add(key);selected.add(key)
    if field(b,'m_GameObject') is not None:objects.add(field(b,'m_GameObject'))
   if kind==1001 and field(b,'m_TransformParent') in transforms:prefabs.add(key);selected.add(key)
   if field(b,'m_PrefabInstance') in prefabs:
    selected.add(key)
    if kind==4:
     transforms.add(key)
     if field(b,'m_GameObject') is not None:objects.add(field(b,'m_GameObject'))
    if kind==1:objects.add(key)
   if (kind==1 and key in objects) or field(b,'m_GameObject') in objects:selected.add(key)
  if before==(len(transforms),len(objects),len(prefabs),len(selected)):return selected
header,old,order=parse(source);_,new,new_order=parse(tested)
removed=subtree(old);added=subtree(new)
root_components={863812919,863812923}
types={'ReefSphereBody','ReefCreatureInfo','CreatureContactSurface','ReefEncounter','OctopusTravel','OctopusCrawlMotion'}
for key,(kind,b) in new.items():
 if field(b,'m_GameObject')==863812919 and any('::Underwater.'+name+'\n' in b for name in types):root_components.add(key)
replace=root_components|added
for key in added:
 assert key not in old or key in removed,('New ID collides with unrelated source block',key)
result=[];written=set()
for key in order:
 if key in removed:continue
 if key in replace:result.append(new[key][1]);written.add(key)
 else:result.append(old[key][1]);written.add(key)
for key in new_order:
 if key in replace and key not in written:result.append(new[key][1]);written.add(key)
text=header+''.join(result)
leftover=set(re.findall(r'fileID: (\d+)',text))&{str(i) for i in removed if i not in written}
assert not leftover,('Dangling octopus references',sorted(leftover))
output=root/'.utmp/OctopusMerged.unity';output.write_text(text,encoding='utf-8')
report={'removedOctopusBlocks':len(removed),'addedOctopusBlocks':len(added),'owningComponentsUpdated':sorted(root_components),'unrelatedBlocksPreserved':len(old)-len(removed)-len(root_components&old.keys()),'output':str(output)}
(root/'.utmp/OctopusMergeReport.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
