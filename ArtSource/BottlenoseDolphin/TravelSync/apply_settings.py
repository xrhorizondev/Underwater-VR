import re,json
from pathlib import Path
R=Path('D:/GIT Project/Underwater-VR');P=R/'ArtSource/BottlenoseDolphin/TravelSync';scene=R/'Assets/Scenes/Underwater_Realistic.unity';original=(R/'.utmp/DolphinTravelSyncBefore.unity').read_text();assert scene.read_text()==original,'Source scene changed during validation';updated=(R/'.utmp/BottlenoseProject/Assets/Scenes/Underwater_Realistic.unity').read_text()
def docs(text):return {int(re.match(r'--- !u!\d+ &(-?\d+)',d).group(1)):d for d in re.split(r'(?=^--- !u!)',text,flags=re.M)[1:]}
old=docs(original);new=docs(updated);changes=[];result=original
for ident,doc in old.items():
 if 'm_EditorClassIdentifier: Assembly-CSharp::Underwater.DolphinSwimController\n' not in doc:continue
 go=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',doc,re.M).group(1);playback=int(re.search(r'^  suppliedSwim: \{fileID: (\d+)\}',doc,re.M).group(1));patrol=next(i for i,d in old.items() if 'm_EditorClassIdentifier: Assembly-CSharp::Underwater.ReefLargeAnimalPatrol\n' in d and f'  m_GameObject: {{fileID: {go}}}\n' in d)
 for target,field in [(ident,'referenceSpeed'),(playback,'referenceTravelSpeed'),(patrol,'speed')]:
  value=re.search(r'^  '+field+r': ([^\n]+)',new[target],re.M).group(1);assert 2.6<float(value)<2.8
  before=old[target];after=re.sub(r'^  '+field+r': [^\n]+',f'  {field}: {value}',before,flags=re.M);assert before in result;result=result.replace(before,after,1);changes.append({'component':target,'field':field,'value':float(value)})
assert len(changes)==9
scene.write_text(result,encoding='utf-8',newline='\n');(P/'AppliedFields.json').write_text(json.dumps(changes,indent=2));print('APPLIED_NINE_DOLPHIN_SPEED_FIELDS_ONLY')
