// Build anatomical thumb CMC opposition correctives; retain all existing hand geometry.
const fs=require('fs'),path=require('path');
const root=path.resolve(__dirname,'..');
const sub=(a,b)=>a.map((v,k)=>v-b[k]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
function rotate(point,pivot,axis,angle){const length=Math.hypot(...axis);if(length<1e-9)return point;axis=axis.map(v=>v/length);const p=sub(point,pivot),c=Math.cos(angle),s=Math.sin(angle),t=cross(axis,p),dot=p.reduce((v,x,k)=>v+x*axis[k],0);return p.map((v,k)=>pivot[k]+v*c+t[k]*s+axis[k]*dot*(1-c));}
function inverse(m){const a=Array.from({length:4},(_,r)=>[...Array.from({length:4},(_,c)=>m[c*4+r]),...Array.from({length:4},(_,c)=>+(r===c))]);for(let c=0;c<4;c++){let p=c;for(let r=c+1;r<4;r++)if(Math.abs(a[r][c])>Math.abs(a[p][c]))p=r;[a[c],a[p]]=[a[p],a[c]];const d=a[c][c];a[c]=a[c].map(v=>v/d);for(let r=0;r<4;r++)if(r!==c){const f=a[r][c];a[r]=a[r].map((v,k)=>v-f*a[c][k]);}}return a.map(r=>r.slice(4));}
for(const side of ['Left','Right']){
 const data=fs.readFileSync(path.join(root,'Tools','glove-'+side.toLowerCase()+'.glb')),length=data.readUInt32LE(12),doc=JSON.parse(data.subarray(20,20+length)),blob=data.subarray(28+length);
 function accessor(id){const a=doc.accessors[id],v=doc.bufferViews[a.bufferView],n={VEC3:3,VEC4:4,MAT4:16}[a.type],bytes={5121:1,5123:2,5126:4}[a.componentType],stride=v.byteStride||n*bytes,offset=(v.byteOffset||0)+(a.byteOffset||0);return Array.from({length:a.count},(_,i)=>Array.from({length:n},(_,k)=>{const at=offset+i*stride+k*bytes;return a.componentType===5126?blob.readFloatLE(at):a.componentType===5121?blob.readUInt8(at):blob.readUInt16LE(at);}));}
 const skin=doc.skins[0],names=skin.joints.map(k=>doc.nodes[k].name),bind=accessor(skin.inverseBindMatrices).map(inverse),rawJoints=bind.map(m=>m.slice(0,3).map(r=>r[3])),wrist=rawJoints[names.indexOf('wrist')],sign=side==='Left'?1:-1;
 const axes=p=>[-sign*p[2],-sign*p[0],-p[1]-.065];
 const joints=rawJoints.map(p=>axes(sub(p,wrist))),attr=doc.meshes[0].primitives[0].attributes,positions=accessor(attr.POSITION).map(p=>axes(sub(p,wrist))),ids=accessor(attr.JOINTS_0),weights=accessor(attr.WEIGHTS_0);
 const chain=['thumb-phalanx-proximal','thumb-phalanx-intermediate','thumb-phalanx-distal','thumb-tip'].map(n=>names.indexOf(n)).filter(n=>n>=0),pivot=joints[names.indexOf('thumb-metacarpal')];if(!pivot)throw Error('Thumb CMC missing');
 const digits=['index-finger','middle-finger','ring-finger','pinky-finger','thumb'];
 const digitChains=digits.map(d=>['phalanx-proximal','phalanx-intermediate','phalanx-distal','tip'].map(s=>names.indexOf(d+'-'+s)).filter(n=>n>=0));
 const digitData=Buffer.alloc(4+positions.length*5*16);digitData.writeInt32LE(positions.length);let digitAt=4,maxError=0;
 const prepared=fs.readFileSync(path.join(root,'Assets','Ocean','Resources','Glove'+side+'.bytes'));
 for(let v=0;v<positions.length;v++){
  const deltas=digits.map(()=>[0,0,0]),ownership=digits.map(()=>0);
  for(let k=0;k<4;k++){
   const bone=ids[v][k],weight=weights[v][k],f=digits.findIndex(d=>names[bone].startsWith(d));if(!weight||f<0)continue;ownership[f]+=weight;const chain=digitChains[f],rank=chain.indexOf(bone);let q=positions[v].slice();
   if(rank>=0)for(const h of chain.slice(0,Math.min(rank+1,chain.length-1)).reverse()){const index=chain.indexOf(h),forward=sub(joints[chain[index+1]],joints[h]),angle=f===4?.62:[.8,.95,.55][index];q=rotate(q,joints[h],cross(forward,[0,-1,0]),angle);}
   for(let axis=0;axis<3;axis++)deltas[f][axis]+=(q[axis]-positions[v][axis])*weight;
  }
  for(let axis=0;axis<3;axis++){const grip=deltas.slice(1).reduce((n,d)=>n+d[axis],0);maxError=Math.max(maxError,Math.abs(deltas[0][axis]-prepared.readFloatLE(8+v*68+44+axis*4)),Math.abs(grip-prepared.readFloatLE(8+v*68+56+axis*4)));}
  for(let f=0;f<5;f++)for(const x of [ownership[f],...deltas[f]]){digitData.writeFloatLE(x,digitAt);digitAt+=4;}
 }
 if(maxError>.0001)throw Error(side+' authored digit pose mismatch: '+maxError);
 fs.writeFileSync(path.join(root,'Assets','Ocean','Resources','Glove'+side+'Digits.bytes'),digitData);
 const old=[];
 for(let v=0;v<positions.length;v++){
  const samples=[];for(let k=0;k<4;k++){const bone=ids[v][k],weight=weights[v][k];if(!weight||!names[bone].startsWith('thumb'))continue;let posed=positions[v].slice();const rank=chain.indexOf(bone);if(rank>=0)for(const h of chain.slice(0,Math.min(rank+1,chain.length-1)).reverse()){const index=chain.indexOf(h),forward=sub(joints[chain[index+1]],joints[h]);posed=rotate(posed,joints[h],cross(forward,[0,-1,0]),.62);}samples.push({weight,open:positions[v],closed:posed});}old.push(samples);
 }
 const poses=[];for(const abduction of [0,15,30,45,60])for(const opposition of [0,20,40])poses.push({abduction,opposition});
 const out=Buffer.alloc(8+poses.length*(4+positions.length*3*4*2));out.writeInt32LE(positions.length,0);out.writeInt32LE(poses.length,4);let at=8;
 for(const pose of poses){out.writeFloatLE(pose.abduction*pose.abduction+pose.opposition*pose.opposition,at);at+=4;for(const closed of [false,true])for(let v=0;v<positions.length;v++){const delta=[0,0,0];for(const sample of old[v]){const p=closed?sample.closed:sample.open;let q=rotate(p,pivot,[0,0,sign],pose.abduction*Math.PI/180);q=rotate(q,pivot,[0,-sign,0],pose.opposition*Math.PI/180);for(let k=0;k<3;k++)delta[k]+=(q[k]-p[k])*sample.weight;}for(const d of delta){out.writeFloatLE(d,at);at+=4;}}}
 const target=path.join(root,'Assets','Ocean','Resources','Glove'+side+'Opposition.bytes');fs.writeFileSync(target,out);console.log(side+': '+poses.length+' thumb CMC poses, '+positions.length+' vertices');
}
