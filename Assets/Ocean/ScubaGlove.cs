using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater {
    public sealed class ScubaGlove : MonoBehaviour {
        SkinnedMeshRenderer skin;
        Mesh mesh;
        Transform controllerFit;
        public Transform Wrist=>controllerFit;
        Material material;
        Vector3 fitPosition;Vector3[] restVertices,triggerDelta,gripDelta,holdDelta;int[][] fingerVertices;
        SeaLife contactFish,ownFish;float contactScale=1,visibleTrigger,visibleGrip,visibleHold,poseStep=.12f;

        public static ScubaGlove Create(Transform rig, bool left) {
            var glove = new GameObject(left ? "Left glove" : "Right glove").AddComponent<ScubaGlove>();
            glove.transform.SetParent(rig,false);
            var visual = new GameObject("Swimmer hand").transform;
            glove.controllerFit=new GameObject("Controller hand fit").transform;
            glove.controllerFit.SetParent(glove.transform,false);
            visual.SetParent(glove.controllerFit,false);
            visual.localRotation=Quaternion.Euler(0,0,left ? 90 : -90);
            // Center the authored palm midpoint on the tracked controller grip.
            visual.localScale=Vector3.one;
            glove.SetControllerFit(Vector3.zero,Vector3.zero,left);
            glove.Load(visual,left);
            // Scale about the palm, rather than the mesh origin. The mesh
            // bounds include the asymmetric thumb, so cancel its lateral bias.
            visual.localPosition=-(visual.localRotation*glove.palmCenter);
            return glove;
        }

        public void SetControllerFit(Vector3 position,Vector3 rotation,bool left){
            controllerFit.localPosition=new Vector3(left?-position.x:position.x,position.y,position.z);
            fitPosition=controllerFit.localPosition;
            // OpenXR grip points along the curled knuckle line. The authored
            // open hand extends along mesh +Z, which belongs along grip -Y.
            controllerFit.localRotation=Quaternion.Euler(rotation.x,left?-rotation.y:rotation.y,left?-rotation.z:rotation.z)*Quaternion.Euler(90,0,0);
        }
        static Vector3 Vector(BinaryReader reader) => new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());

        Transform palmSpace;Vector3 palmCenter;
        public Vector3 PalmCenterPosition=>palmSpace?palmSpace.TransformPoint(palmCenter):transform.position;
        public Vector3 PalmPosition=>gripAnchor?gripAnchor.position:palmSpace?palmSpace.TransformPoint(palmCenter):transform.position;
        Vector3 tipPoint,tipTrigger,tipGrip,tipHold;float triggerPose,gripPose,holdPose,holdBlend,holdClosure=1;
        SeaLife posedFish;
        public Vector3 FingertipPosition=>palmSpace?palmSpace.TransformPoint(tipPoint+tipTrigger*visibleTrigger+tipGrip*visibleGrip+tipHold*visibleHold):transform.position;
        public float HoldingPoseWeight=>holdPose;
        Transform gripAnchor;
        public Transform GripAnchor=>gripAnchor?gripAnchor:transform;
        void Load(Transform visual,bool left) {
            var data=Resources.Load<TextAsset>(left ? "GloveLeft" : "GloveRight");
            using var reader=new BinaryReader(new MemoryStream(data.bytes));
            int count=reader.ReadInt32();
            var indices=new int[reader.ReadInt32()];
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            var colors=new Color[count];
            var trigger=new Vector3[count];
            var grip=new Vector3[count];
            for(int i=0;i<count;i++){
                vertices[i]=Vector(reader);normals[i]=Vector(reader);
                uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                colors[i]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                trigger[i]=Vector(reader);grip[i]=Vector(reader);
            }
            for(int i=0;i<indices.Length;i++) indices[i]=reader.ReadInt32();
            var labels=Resources.Load<TextAsset>(left?"GloveLeftContact":"GloveRightContact").bytes;
            int handVertexCount=System.BitConverter.ToInt32(labels,0);
            // Keep the authored sleeve. Give the hand a 2 mm neoprene shell,
            // with pose-specific surface normals instead of a painted bare hand.
            var open=(Vector3[])vertices.Clone();var posed=new Vector3[count];SmoothSeams(open,normals,handVertexCount);
            var thickness=new float[count];
            for(int i=0;i<count;i++){
                float palmSide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.25f,-.8f,normals[i].y));
                float radial=new Vector2(open[i].x/.037f,(open[i].z+.018f)/.047f).magnitude;
                float pad=(1-Mathf.SmoothStep(.87f,.97f,radial))*palmSide;
                float seam=Mathf.SmoothStep(.86f,.91f,radial)*(1-Mathf.SmoothStep(.95f,1.01f,radial))*palmSide;
                thickness[i]=.002f+pad*.0015f+seam*.0007f;
            }
            var normalProbe=new Mesh {vertices=vertices,triangles=indices};
            var hold=new Vector3[count];for(int i=0;i<count;i++)hold[i]=trigger[i]*.65f+grip[i]*.68f;
            var poseNormals=new Vector3[3][];var poses=new[]{trigger,grip,hold};
            for(int pose=0;pose<3;pose++){
                for(int i=0;i<count;i++)posed[i]=open[i]+poses[pose][i];
                normalProbe.vertices=posed;normalProbe.RecalculateNormals();var targetNormals=normalProbe.normals;SmoothSeams(open,targetNormals,handVertexCount);
                poseNormals[pose]=new Vector3[count];
                for(int i=0;i<count;i++){poses[pose][i]+=(targetNormals[i]-normals[i])*thickness[i];poseNormals[pose][i]=targetNormals[i]-normals[i];}
            }
            if(Application.isPlaying)Destroy(normalProbe);else DestroyImmediate(normalProbe);
            var palmBounds=new Bounds();bool palmFound=false;
            for(int i=0;i<handVertexCount;i++)if(open[i].z>-.04f&&open[i].z<-.005f){if(!palmFound){palmBounds=new Bounds(open[i],Vector3.zero);palmFound=true;}else palmBounds.Encapsulate(open[i]);}
            palmCenter=new Vector3(palmBounds.center.x,palmBounds.center.y,-.015f);
            var fingerTips=new float[6];for(int i=0;i<handVertexCount;i++)fingerTips[labels[i+4]]=Mathf.Max(fingerTips[labels[i+4]],open[i].z);
            for(int i=0;i<count;i++){
                vertices[i]+=normals[i]*thickness[i];
                float palm=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,-.65f,normals[i].y));
                float tipMask=i<handVertexCount&&labels[i+4]>0?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.012f,fingerTips[labels[i+4]]-open[i].z)):0;
                colors[i]=new Color(palm,i>=handVertexCount?1:0,tipMask,1);
            }
            // A short inward return makes the open wrist visibly thick.
            if(count-handVertexCount>=256){
                int rimStart=count;System.Array.Resize(ref vertices,count+64);System.Array.Resize(ref normals,count+64);System.Array.Resize(ref uv,count+64);System.Array.Resize(ref colors,count+64);
                System.Array.Resize(ref trigger,count+64);System.Array.Resize(ref grip,count+64);System.Array.Resize(ref hold,count+64);
                for(int pose=0;pose<3;pose++){var n=poseNormals[pose];System.Array.Resize(ref n,count+64);poseNormals[pose]=n;}
                var triangles=new System.Collections.Generic.List<int>(indices);
                for(int ring=0;ring<2;ring++)for(int k=0;k<32;k++){
                    int v=rimStart+ring*32+k,source=handVertexCount+k;var radial=new Vector3(vertices[source].x,vertices[source].y,0).normalized;
                    vertices[v]=vertices[source]-radial*.003f+Vector3.forward*(ring*.006f);normals[v]=-radial;uv[v]=uv[source];colors[v]=new Color(1,1,0,1);
                    int a=ring==0?source:rimStart+k,b=ring==0?handVertexCount+(k+1)%32:rimStart+(k+1)%32,c=v,d=rimStart+ring*32+(k+1)%32;
                    triangles.Add(a);triangles.Add(c);triangles.Add(b);triangles.Add(b);triangles.Add(c);triangles.Add(d);
                }
                indices=triangles.ToArray();count+=64;
            }
            restVertices=vertices;triggerDelta=trigger;gripDelta=grip;holdDelta=hold;
            var groups=new System.Collections.Generic.List<int>[5];for(int i=0;i<5;i++)groups[i]=new System.Collections.Generic.List<int>();
            for(int i=0;i<System.BitConverter.ToInt32(labels,0);i++)if(labels[i+4]>0)groups[labels[i+4]-1].Add(i);
            fingerVertices=new int[5][];for(int i=0;i<5;i++)fingerVertices[i]=groups[i].ToArray();
            mesh=new Mesh {name="Fitted dive glove",vertices=vertices,normals=normals,uv=uv,colors=colors,triangles=indices};
            var fabric=new Vector2[count];for(int i=0;i<count;i++)fabric[i]=new Vector2(i<open.Length?open[i].x:vertices[i].x,i<open.Length?open[i].z:vertices[i].z);mesh.uv2=fabric;
            mesh.RecalculateBounds();palmSpace=visual;
            int tip=0;for(int i=1;i<handVertexCount;i++)if(vertices[i].z>vertices[tip].z)tip=i;tipPoint=vertices[tip];tipTrigger=trigger[tip];tipGrip=grip[tip];
            gripAnchor=new GameObject("Palm fish grip").transform;gripAnchor.SetParent(visual,false);
            var palmSamples=new System.Collections.Generic.List<float>();for(int i=0;i<vertices.Length;i++)if(Mathf.Abs(vertices[i].x-palmCenter.x)<.035f&&vertices[i].z>-.045f&&vertices[i].z<.02f&&normals[i].y<-.4f)palmSamples.Add(vertices[i].y);
            palmSamples.Sort();float palmY=palmSamples.Count>0?palmSamples[palmSamples.Count/3]:palmCenter.y-.025f;
            // The snap belongs on the actual palm skin, not a percentile of
            // neighboring vertices from a curved palm pad.
            palmY=PalmSurfaceY(vertices,indices,palmCenter.x,-.015f,palmY);
            gripAnchor.localPosition=new Vector3(palmCenter.x,palmY,-.015f);
            gripAnchor.localRotation=Quaternion.LookRotation(Vector3.forward,Vector3.down);
            mesh.AddBlendShapeFrame("Index trigger",100,trigger,poseNormals[0],null);
            mesh.AddBlendShapeFrame("Grip",100,grip,poseNormals[1],null);
            // A soft opposing-thumb hold, rather than a fully clenched fist.
            tipHold=hold[tip];mesh.AddBlendShapeFrame("Fish hold",100,hold,poseNormals[2],null);
            skin=visual.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.localBounds=new Bounds(Vector3.zero,Vector3.one*.45f);
            var tropical=Resources.Load<Material>("TropicalDiveGlove");
            material=tropical?new Material(tropical):new Material(Resources.Load<Shader>("NeopreneGlove"));
            skin.sharedMaterial=material;skin.shadowCastingMode=ShadowCastingMode.Off;
            skin.allowOcclusionWhenDynamic=false;skin.updateWhenOffscreen=true;
        }

        public void Animate(float trigger,float grip,float dt,SeaLife heldFish=null) {
            poseStep=Mathf.Max(0,dt)*8;
            ownFish=heldFish&&heldFish.IsHeld?heldFish:null;
            bool holding=heldFish&&heldFish.IsHeld;
            if(holding&&posedFish!=heldFish){
                posedFish=heldFish;var touch=heldFish.GetComponent<FishTouchBody>();
                var size=touch?Vector3.Scale(touch.bodyBounds.size,heldFish.transform.lossyScale):Vector3.one*.08f;
                float thickness=heldFish.HasGrabSnap?heldFish.HeldThickness:Mathf.Min(Mathf.Abs(size.x),Mathf.Abs(size.y));
                holdClosure=Mathf.Lerp(1,.45f,Mathf.InverseLerp(.06f,.28f,thickness));
            }
            if(!holding)posedFish=null;
            holdBlend=Mathf.MoveTowards(holdBlend,holding?1:0,Mathf.Max(0,dt)*8);
            SetPose(0,trigger*(1-holdBlend),dt);SetPose(1,grip*(1-holdBlend),dt);SetPose(2,holdBlend*holdClosure,dt);
        }
        void SetPose(int index,float value,float dt) {
            float previous=(index==0?triggerPose:index==1?gripPose:holdPose)*100;
            float next=Mathf.MoveTowards(previous,Mathf.Clamp01(value)*100,dt*700);
            if(index==0)triggerPose=next*.01f;else if(index==1)gripPose=next*.01f;else holdPose=next*.01f;
            skin.SetBlendShapeWeight(index,next);
        }
        static void SmoothSeams(Vector3[] positions,Vector3[] normals,int count){
            var sums=new System.Collections.Generic.Dictionary<Vector3Int,Vector3>();
            for(int i=0;i<count;i++){var key=Vector3Int.RoundToInt(positions[i]*100000);sums[key]=sums.TryGetValue(key,out var n)?n+normals[i]:normals[i];}
            for(int i=0;i<count;i++)normals[i]=sums[Vector3Int.RoundToInt(positions[i]*100000)].normalized;
        }
        static float PalmSurfaceY(Vector3[] vertices,int[] triangles,float x,float z,float fallback){
            float surface=float.PositiveInfinity;
            for(int i=0;i<triangles.Length;i+=3){var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                float det=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(det)<1e-10f)continue;
                float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/det,v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/det;
                if(u<0||v<0||u+v>1)continue;surface=Mathf.Min(surface,u*a.y+v*b.y+(1-u-v)*c.y);
            }
            return float.IsPositiveInfinity(surface)?fallback:surface;
        }
        public void SetContactFish(SeaLife fish){contactFish=fish;}
        void LateUpdate(){ResolveContact();}
        public void ResolveContact(){
            controllerFit.localPosition=fitPosition;
            // Fish thickness already adjusts the authored holding curl. A coarse
            // contact volume must not cancel every finger at the first knuckle contact.
            contactScale=1;
            visibleTrigger=triggerPose*contactScale;visibleGrip=gripPose*contactScale;visibleHold=holdPose*contactScale;
            skin.SetBlendShapeWeight(0,visibleTrigger*100);skin.SetBlendShapeWeight(1,visibleGrip*100);skin.SetBlendShapeWeight(2,visibleHold*100);
        }
        static bool InEllipsoid(Vector3 p,Vector3 r)=>p.x*p.x/(r.x*r.x)+p.y*p.y/(r.y*r.y)+p.z*p.z/(r.z*r.z)<1;
        public int PenetratingVertices(FishTouchBody body){int count=0;var baked=new Mesh();skin.BakeMesh(baked);foreach(var p in baked.vertices)if(body.InsideGrip(palmSpace.TransformPoint(p),-.0005f))count++;if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);return count;}
        void OnDestroy(){if(Application.isPlaying){if(mesh)Destroy(mesh);if(material)Destroy(material);}else{if(mesh)DestroyImmediate(mesh);if(material)DestroyImmediate(material);}}
    }
}
