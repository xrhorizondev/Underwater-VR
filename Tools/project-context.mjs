// Deterministic, bounded context inventory. No credentials, raw logs or generated trees.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const cachePath=path.join(root,'.tmp/context-cache.json');
const roots=['Assets/Ocean','Assets/Editor/CodexBuildAutomation','Packages','ProjectSettings','CodexBuild','Tools/UnityBuildToolkit','Tools'];
const files=new Set(['AGENTS.md','Documentation/AI-CHECKPOINT.md','.agents/skills/underwater-vr/SKILL.md','Assets/Scenes/Underwater_Realistic.unity']);
function visit(rel,depth=0){
 if(depth>8)return;
 const full=path.join(root,rel);
 if(!fs.existsSync(full)||fs.lstatSync(full).isSymbolicLink())return;
 if(fs.statSync(full).isDirectory()){
  for(const n of fs.readdirSync(full))visit(path.join(rel,n),depth+1);
 }else if(/\.(cs|shader|cginc|ps1|py|mjs|json|toml|md)$/.test(rel)||/^ProjectSettings.*\.(asset|txt)$/.test(rel))files.add(rel);
}
roots.forEach(r=>visit(r));
let previous={};try{previous=JSON.parse(fs.readFileSync(cachePath,'utf8')).files}catch{}
let current={},changed=[],readBytes=0,reused=0;
for(const rel of [...files].sort()){
 const full=path.join(root,rel);if(!fs.existsSync(full))continue;
 const s=fs.statSync(full),old=previous[rel];
 if(!process.argv.includes('--rehash')&&old?.size===s.size&&old?.mtimeMs===s.mtimeMs){current[rel]=old;reused++;continue}
 const bytes=fs.readFileSync(full);readBytes+=bytes.length;
 const hash=crypto.createHash('sha256').update(bytes).digest('hex');
 current[rel]={size:s.size,mtimeMs:s.mtimeMs,sha256:hash};
 if(old?.sha256!==hash)changed.push(rel);
}
const deleted=Object.keys(previous).filter(k=>!current[k]);
fs.mkdirSync(path.dirname(cachePath),{recursive:true});
fs.writeFileSync(cachePath,JSON.stringify({files:current},null,2));
const limit=process.argv.includes('--all')?Infinity:40;
console.log(JSON.stringify({files:Object.keys(current).length,reused,readBytes,changedCount:changed.length,changed:changed.slice(0,limit),deletedCount:deleted.length,deleted:deleted.slice(0,limit),tokenSavings:null,note:'Content reads avoided are measured; token savings are not inferred. Use --rehash after timestamp-preserving changes; --all lists all changed paths.'},null,2));
