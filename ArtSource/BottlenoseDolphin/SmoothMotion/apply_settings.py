import re,json
from pathlib import Path
R=Path('D:/GIT Project/Underwater-VR');scene=R/'Assets/Scenes/Underwater_Realistic.unity';backup=R/'.utmp/DolphinSmoothBackup/Underwater_Realistic.unity';text=scene.read_text();assert text==backup.read_text(),'Source scene changed during validation'
ids=re.findall(r'^  suppliedSwim: \{fileID: (\d+)\}',text,re.M);assert len(ids)==3
for ident in ids:
 pattern=rf'(^--- !u!114 &{ident}\n.*?)(?=^--- !u!|\Z)';match=re.search(pattern,text,re.M|re.S);assert match
 block=match.group(1);assert '  exactTravelSync: 1' in block
 if '  travelRateSmoothTime:' in block:block=re.sub(r'^  travelRateSmoothTime: .*$', '  travelRateSmoothTime: 0.22',block,flags=re.M)
 else:block=block.replace('  exactTravelSync: 1\n','  exactTravelSync: 1\n  travelRateSmoothTime: 0.22\n')
 text=text[:match.start()]+block+text[match.end():]
scene.write_text(text,encoding='utf-8',newline='\n');(R/'ArtSource/BottlenoseDolphin/SmoothMotion/ScenePatch.json').write_text(json.dumps({'updatedPlaybackComponents':ids,'field':'travelRateSmoothTime','seconds':.22,'allOtherSceneTextPreserved':True},indent=2));print('THREE_DOLPHIN_SETTINGS_APPLIED')
