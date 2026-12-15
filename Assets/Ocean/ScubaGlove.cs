using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater {
    public sealed class ScubaGlove : MonoBehaviour {
        SkinnedMeshRenderer skin;
        Mesh mesh;
        Transform controllerFit;
        public Transform Wrist=>controllerFit;
        public bool LeftHand{get;private set;}
        Material material;
        Vector3 fitPosition;Vector3[] restVertices,triggerDelta,gripDelta,holdDelta;int[][] fingerVertices;
        SeaLife contactFish,ownFish;float visibleTrigger,visibleGrip,visibleHold,poseStep=.12f;

        public static ScubaGlove Create(Transform rig, bool left) {
            var glove = new GameObject(left ? "Left glove" : "Right glove").AddComponent<ScubaGlove>();
            glove.LeftHand=left;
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
        SeaLife posedFish;float holdIndex=.65f,holdWrap=.68f;
        readonly float[] fingerRetraction=new float[5];
        readonly float[] targetRetraction=new float[5];
        FishGripSurface gripSurface;float[] contactNeed;
        Vector3[][][] digitPose;float[][] contactEffect;Vector3[] thumbSlope;
        Vector3[][] thumbOpen,thumbClosed;Vector3[] thumbOffset;float[] thumbCosts,thumbWeights;int thumbTarget;bool thumbOffsetActive;
        SeaLife lastFitFish;Vector3 lastFitPose;Matrix4x4 lastFitMatrix;float nextFit;
        int tipIndex,contactFrame=-1;float[][] fingerWeights;bool[] fingerPoint;
        public Vector3 FingertipPosition{
            get{if(!palmSpace)return transform.position;var point=tipPoint+tipTrigger*visibleTrigger+tipGrip*visibleGrip+tipHold*visibleHold+thumbOffset[tipIndex];for(int f=0;f<5;f++)point-=DigitDelta(f,tipIndex)*fingerRetraction[f];return palmSpace.TransformPoint(point);}
        }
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
                    vertices[v]=vertices[source]-radial*.003f+Vector3.forward*(ring*.006f);normals[v]=ring==0?Vector3.back:-radial;uv[v]=uv[source];colors[v]=new Color(1,1,0,1);
                    int a=ring==0?source:rimStart+k,b=ring==0?handVertexCount+(k+1)%32:rimStart+(k+1)%32,c=v,d=rimStart+ring*32+(k+1)%32;
                    triangles.Add(a);triangles.Add(c);triangles.Add(b);triangles.Add(b);triangles.Add(c);triangles.Add(d);
                }
                // Back the open forearm with recessed neoprene, so the seabed cannot show through it.
                int center=count+64;
                System.Array.Resize(ref vertices,center+1);System.Array.Resize(ref normals,center+1);System.Array.Resize(ref uv,center+1);System.Array.Resize(ref colors,center+1);
                System.Array.Resize(ref trigger,center+1);System.Array.Resize(ref grip,center+1);System.Array.Resize(ref hold,center+1);
                for(int pose=0;pose<3;pose++){var n=poseNormals[pose];System.Array.Resize(ref n,center+1);poseNormals[pose]=n;}
                for(int k=0;k<32;k++)vertices[center]+=vertices[rimStart+32+k]/32;
                normals[center]=Vector3.back;colors[center]=new Color(1,1,0,1);
                for(int k=0;k<32;k++){
                    int a=rimStart+32+k,b=rimStart+32+(k+1)%32;
                    if(Vector3.Cross(vertices[a]-vertices[center],vertices[b]-vertices[center]).z<0){triangles.Add(center);triangles.Add(a);triangles.Add(b);}
                    else {triangles.Add(center);triangles.Add(b);triangles.Add(a);}
                }
                indices=triangles.ToArray();count=center+1;
            }
            restVertices=vertices;triggerDelta=trigger;gripDelta=grip;holdDelta=hold;
            var groups=new System.Collections.Generic.List<int>[5];for(int i=0;i<5;i++)groups[i]=new System.Collections.Generic.List<int>();
            for(int i=0;i<System.BitConverter.ToInt32(labels,0);i++)if(labels[i+4]>0)groups[labels[i+4]-1].Add(i);
            fingerPoint=new bool[count];for(int i=0;i<handVertexCount;i++)fingerPoint[i]=labels[i+4]>0;
            fingerVertices=new int[5][];for(int i=0;i<5;i++)fingerVertices[i]=groups[i].ToArray();
            // Use original skin weights and each digit's actual joint contribution.
            // Label-based smoothing can make one finger deform its neighbour.
            var rawDigits=new Vector3[5][];fingerWeights=new float[5][];
            for(int f=0;f<5;f++){rawDigits[f]=new Vector3[count];fingerWeights[f]=new float[count];}
            using(var digitReader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(left?"GloveLeftDigits":"GloveRightDigits").bytes))){
                int sourceCount=digitReader.ReadInt32();if(sourceCount!=handVertexCount)throw new System.InvalidOperationException("Digit pose vertex count mismatch");
                for(int v=0;v<sourceCount;v++)for(int f=0;f<5;f++){fingerWeights[f][v]=digitReader.ReadSingle();rawDigits[f][v]=Vector(digitReader);}
            }
            digitPose=new Vector3[5][][];contactEffect=new float[5][];
            for(int f=0;f<5;f++){digitPose[f]=new Vector3[3][];for(int pose=0;pose<3;pose++)digitPose[f][pose]=new Vector3[count];contactEffect[f]=new float[count];}
            for(int v=0;v<count;v++){
                float sum=0;for(int f=0;f<5;f++)sum+=fingerWeights[f][v];if(sum<.000001f)continue;
                var rawGrip=rawDigits[1][v]+rawDigits[2][v]+rawDigits[3][v]+rawDigits[4][v];
                var residualTrigger=trigger[v]-rawDigits[0][v];var residualGrip=grip[v]-rawGrip;var residualHold=hold[v]-rawDigits[0][v]*.65f-rawGrip*.68f;
                for(int f=0;f<5;f++){
                    float share=fingerWeights[f][v]/sum;fingerWeights[f][v]=share;
                    digitPose[f][0][v]=(f==0?rawDigits[f][v]:Vector3.zero)+residualTrigger*share;
                    digitPose[f][1][v]=(f==0?Vector3.zero:rawDigits[f][v])+residualGrip*share;
                    digitPose[f][2][v]=rawDigits[f][v]*(f==0?.65f:.68f)+residualHold*share;
                }
            }
            contactNeed=new float[count];thumbSlope=new Vector3[count];
            mesh=new Mesh {name="Fitted dive glove",vertices=vertices,normals=normals,uv=uv,colors=colors,triangles=indices};
            var fabric=new Vector2[count];for(int i=0;i<count;i++)fabric[i]=new Vector2(i<open.Length?open[i].x:vertices[i].x,i<open.Length?open[i].z:vertices[i].z);mesh.uv2=fabric;
            mesh.RecalculateBounds();palmSpace=visual;
            int tip=0;for(int i=1;i<handVertexCount;i++)if(vertices[i].z>vertices[tip].z)tip=i;tipPoint=vertices[tip];tipTrigger=trigger[tip];tipGrip=grip[tip];tipIndex=tip;
            gripAnchor=new GameObject("Palm fish grip").transform;gripAnchor.SetParent(visual,false);
            var palmSamples=new System.Collections.Generic.List<float>();for(int i=0;i<vertices.Length;i++)if(Mathf.Abs(vertices[i].x-palmCenter.x)<.035f&&vertices[i].z>-.045f&&vertices[i].z<.02f&&normals[i].y<-.4f)palmSamples.Add(vertices[i].y);
            palmSamples.Sort();float palmY=palmSamples.Count>0?palmSamples[palmSamples.Count/3]:palmCenter.y-.025f;
            // The snap belongs on the actual palm skin, not a percentile of
            // neighboring vertices from a curved palm pad.
            palmY=PalmSurfaceY(vertices,indices,palmCenter.x,-.015f,palmY);
            gripAnchor.localPosition=new Vector3(palmCenter.x,palmY,-.015f);
            // The thenar pad protrudes beyond the palm's central hollow. Seat the
            // fish on that real flesh support, otherwise even an open thumb starts
            // inside the fish before any curl is applied.
            int support=-1;
            for(int v=0;v<handVertexCount;v++)if(vertices[v].z>-.055f&&vertices[v].z<0&&Mathf.Abs(vertices[v].x-palmCenter.x)<.035f&&normals[v].y<-.25f&&(support<0||vertices[v].y<vertices[support].y))support=v;
            if(support>=0)gripAnchor.localPosition=vertices[support];
            gripAnchor.localRotation=Quaternion.LookRotation(Vector3.forward,Vector3.down);
            mesh.AddBlendShapeFrame("Index trigger",100,trigger,poseNormals[0],null);
            mesh.AddBlendShapeFrame("Grip",100,grip,poseNormals[1],null);
            // A soft opposing-thumb hold, rather than a fully clenched fist.
            tipHold=hold[tip];mesh.AddBlendShapeFrame("Fish hold",100,hold,poseNormals[2],null);
            // Independent inverse pose channels let each finger stop at the fish,
            // while preserving the authored curl trajectory and normal changes.
            for(int finger=0;finger<5;finger++)for(int pose=0;pose<3;pose++){
                var delta=new Vector3[count];var normalDelta=new Vector3[count];
                for(int v=0;v<count;v++){delta[v]=-digitPose[finger][pose][v];normalDelta[v]=-poseNormals[pose][v]*fingerWeights[finger][v];}
                mesh.AddBlendShapeFrame("Contact "+finger+" "+pose,100,delta,normalDelta,null);
            }
            using(var thumbReader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(left?"GloveLeftOpposition":"GloveRightOpposition").bytes))){
                int sourceCount=thumbReader.ReadInt32(),posesCount=thumbReader.ReadInt32();if(sourceCount!=handVertexCount)throw new System.InvalidOperationException("Thumb pose vertex count mismatch");
                thumbOpen=new Vector3[posesCount][];thumbClosed=new Vector3[posesCount][];thumbCosts=new float[posesCount];thumbWeights=new float[posesCount];thumbOffset=new Vector3[count];
                var oppositionProbe=new Mesh{vertices=vertices,triangles=indices};
                for(int pose=0;pose<posesCount;pose++){
                    thumbCosts[pose]=thumbReader.ReadSingle();
                    for(int closed=0;closed<2;closed++){
                        var delta=new Vector3[count];for(int v=0;v<sourceCount;v++)delta[v]=Vector(thumbReader);
                        if(closed==0)thumbOpen[pose]=delta;else thumbClosed[pose]=delta;
                        var target=new Vector3[count];for(int v=0;v<count;v++)target[v]=vertices[v]+delta[v];oppositionProbe.vertices=target;oppositionProbe.RecalculateNormals();var targetNormals=oppositionProbe.normals;SmoothSeams(vertices,targetNormals,handVertexCount);for(int v=0;v<count;v++)targetNormals[v]-=normals[v];
                        if(thumbCosts[pose]==0)System.Array.Clear(targetNormals,0,targetNormals.Length);
                        mesh.AddBlendShapeFrame("Thumb CMC "+pose+" "+closed,100,delta,targetNormals,null);
                    }
                }
                if(Application.isPlaying)Destroy(oppositionProbe);else DestroyImmediate(oppositionProbe);
            }
            skin=visual.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.localBounds=new Bounds(Vector3.zero,Vector3.one*.45f);
            var tropical=Resources.Load<Material>("TropicalDiveGlove");
            material=tropical?new Material(tropical):new Material(ReefUrpMaterials.Lit);
            ReefUrpMaterials.Convert(material);skin.sharedMaterial=material;skin.shadowCastingMode=ShadowCastingMode.Off;
            skin.allowOcclusionWhenDynamic=false;skin.updateWhenOffscreen=true;
        }

        public void Animate(float trigger,float grip,float dt,SeaLife heldFish=null) {using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.Glove);
            poseStep=Mathf.Max(0,dt)*8;
            ownFish=heldFish&&heldFish.IsHeld?heldFish:null;
            bool holding=heldFish&&heldFish.IsHeld;
            if(holding&&posedFish!=heldFish){
                posedFish=heldFish;var touch=heldFish.GetComponent<FishTouchBody>();gripSurface=FishGripSurface.For(heldFish);
                var size=touch?Vector3.Scale(touch.bodyBounds.size,heldFish.transform.lossyScale):Vector3.one*.08f;
                float thickness=heldFish.HasGrabSnap?heldFish.HeldThickness:Mathf.Min(Mathf.Abs(size.x),Mathf.Abs(size.y));
                holdClosure=Mathf.Lerp(1,.45f,Mathf.InverseLerp(.06f,.28f,thickness));
                // Independently shape the precision finger and opposing-thumb wrap.
                float broad=Mathf.InverseLerp(.045f,.18f,thickness);
                float along=touch?Mathf.Abs(heldFish.transform.InverseTransformPoint(heldFish.HeldContactPosition).z-touch.GripCenter.z)/Mathf.Max(.025f,touch.GripRadii.z):0;
                holdIndex=Mathf.Lerp(.82f,.32f,broad)*Mathf.Lerp(1,.85f,Mathf.Clamp01(along));
                holdWrap=Mathf.Lerp(.74f,.40f,broad);
            }
            if(!holding){posedFish=null;gripSurface=null;}
            holdBlend=Mathf.MoveTowards(holdBlend,holding?1:0,Mathf.Max(0,dt)*8);
            SetPose(0,Mathf.Lerp(.10f,1,Mathf.Clamp01(trigger))*(1-holdBlend)+holdBlend*Mathf.Max(0,holdIndex-.65f*holdClosure),dt);
            SetPose(1,Mathf.Lerp(.16f,1,Mathf.Clamp01(grip))*(1-holdBlend)+holdBlend*Mathf.Max(0,holdWrap-.68f*holdClosure),dt);
            SetPose(2,holdBlend*holdClosure,dt);
        }
        void SetPose(int index,float value,float dt) {
            float previous=(index==0?triggerPose:index==1?gripPose:holdPose)*100;
            float next=Mathf.MoveTowards(previous,Mathf.Clamp01(value)*100,dt*700);
            if(index==0)triggerPose=next*.01f;else if(index==1)gripPose=next*.01f;else holdPose=next*.01f;
            if(Mathf.Abs(next-previous)>.0001f)skin.SetBlendShapeWeight(index,next);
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
        Vector3 DigitDelta(int finger,int vertex)=>digitPose[finger][0][vertex]*visibleTrigger+digitPose[finger][1][vertex]*visibleGrip+digitPose[finger][2][vertex]*visibleHold;
        public void ResolveContact(){
            using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.Glove);
            controllerFit.localPosition=fitPosition;visibleTrigger=triggerPose;visibleGrip=gripPose;visibleHold=holdPose;
            float step=Application.isPlaying&&contactFrame==Time.frameCount?0:poseStep;contactFrame=Time.frameCount;
            var coefficients=new Vector3(visibleTrigger,visibleGrip,visibleHold);var toFish=ownFish?ownFish.transform.worldToLocalMatrix*palmSpace.localToWorldMatrix:Matrix4x4.identity;
            bool fit=lastFitFish!=ownFish||(coefficients-lastFitPose).sqrMagnitude>.000225f||Time.unscaledTime>=nextFit;
            if(ownFish&&!fit)for(int row=0;row<3;row++)for(int col=0;col<4;col++)if(Mathf.Abs(toFish[row,col]-lastFitMatrix[row,col])>(col==3?.002f:.007f))fit=true;
            float curl=Mathf.Clamp01(visibleGrip+visibleHold*.68f);
            if(fit){
                thumbTarget=0;
                if(ownFish&&gripSurface!=null){float best=float.PositiveInfinity;
                    for(int pose=0;pose<thumbCosts.Length;pose++){
                        if(thumbCosts[pose]>=best)continue;float score=thumbCosts[pose];
                        foreach(int v in fingerVertices[4]){
                            var point=restVertices[v]+triggerDelta[v]*visibleTrigger+gripDelta[v]*visibleGrip+holdDelta[v]*visibleHold;
                            for(int f=0;f<5;f++)point-=DigitDelta(f,v)*fingerRetraction[f];
                            point+=Vector3.Lerp(thumbOpen[pose][v],thumbClosed[pose][v],curl*(1-fingerRetraction[4]))*holdBlend;
                            if(gripSurface.Contains(toFish.MultiplyPoint3x4(point)))score+=1000000;
                            if(gripSurface.Contains(toFish.MultiplyPoint3x4(restVertices[v]+thumbOpen[pose][v]*holdBlend)))score+=1000000;
                            if(score>best)break;
                        }
                        if(score<best){best=score;thumbTarget=pose;}
                    }
                }
            }
            bool changed=false;for(int pose=0;pose<thumbWeights.Length;pose++){float next=Mathf.MoveTowards(thumbWeights[pose],ownFish&&pose==thumbTarget?1:0,step);changed|=Mathf.Abs(next-thumbWeights[pose])>.00001f;thumbWeights[pose]=next;}
            fit|=changed;
            if(fit){
                lastFitFish=ownFish;lastFitPose=coefficients;lastFitMatrix=toFish;nextFit=Time.unscaledTime+.1f;System.Array.Clear(targetRetraction,0,5);System.Array.Clear(contactNeed,0,contactNeed.Length);
                if(ownFish&&gripSurface!=null){
                    var normalToWorld=ownFish.transform.worldToLocalMatrix.transpose;var normalToHand=palmSpace.localToWorldMatrix.transpose;
                    for(int v=0;v<restVertices.Length;v++){
                        var cmc=Vector3.zero;var slope=Vector3.zero;
                        for(int pose=0;pose<thumbWeights.Length;pose++)if(thumbWeights[pose]>.00001f&&thumbCosts[pose]>0){float weight=thumbWeights[pose]*holdBlend;cmc+=Vector3.Lerp(thumbOpen[pose][v],thumbClosed[pose][v],curl)*weight;slope+=(thumbClosed[pose][v]-thumbOpen[pose][v])*curl*weight;}
                        thumbSlope[v]=slope;
                        var desired=restVertices[v]+triggerDelta[v]*visibleTrigger+gripDelta[v]*visibleGrip+holdDelta[v]*visibleHold+cmc;var open=desired;
                        for(int f=0;f<5;f++)open-=DigitDelta(f,v)+(f==4?slope:Vector3.zero);
                        var from=toFish.MultiplyPoint3x4(open);var to=toFish.MultiplyPoint3x4(desired);
                        if(!gripSurface.Raycast(from,to,out float hit,out var normal))continue;
                        var worldNormal=normalToWorld.MultiplyVector(normal).normalized;if(Vector3.Dot(ownFish.transform.TransformVector(to-from),worldNormal)>0)continue;
                        var handNormal=normalToHand.MultiplyVector(worldNormal);var hitWorld=ownFish.transform.TransformPoint(Vector3.Lerp(from,to,hit));float required=.0015f-Vector3.Dot(palmSpace.TransformPoint(desired)-hitWorld,worldNormal),capacity=0;
                        for(int f=0;f<5;f++){float effect=-Vector3.Dot(DigitDelta(f,v)+(f==4?slope:Vector3.zero),handNormal);contactEffect[f][v]=effect;capacity+=effect;}
                        contactNeed[v]=Mathf.Max(0,Mathf.Min(required,capacity-.00001f));
                    }
                    ProjectContact(targetRetraction);
                }
            }
            for(int f=0;f<5;f++)fingerRetraction[f]=targetRetraction[f]>fingerRetraction[f]?targetRetraction[f]:Mathf.MoveTowards(fingerRetraction[f],targetRetraction[f],step*.5f);
            if(ownFish&&gripSurface!=null)ProjectContact(fingerRetraction);
            for(int f=0;f<5;f++){float r=fingerRetraction[f]*100;skin.SetBlendShapeWeight(3+f*3,visibleTrigger*r);skin.SetBlendShapeWeight(4+f*3,visibleGrip*r);skin.SetBlendShapeWeight(5+f*3,visibleHold*r);}
            float effectiveCurl=curl*(1-fingerRetraction[4]);bool active=false;
            for(int pose=0;pose<thumbWeights.Length;pose++){float weight=thumbWeights[pose]*holdBlend;skin.SetBlendShapeWeight(18+pose*2,weight*(1-effectiveCurl)*100);skin.SetBlendShapeWeight(19+pose*2,weight*effectiveCurl*100);if(weight>.00001f&&thumbCosts[pose]>0)active=true;}
            if(active)for(int v=0;v<thumbOffset.Length;v++){var offset=Vector3.zero;for(int pose=0;pose<thumbWeights.Length;pose++)if(thumbWeights[pose]>.00001f&&thumbCosts[pose]>0)offset+=Vector3.Lerp(thumbOpen[pose][v],thumbClosed[pose][v],effectiveCurl)*thumbWeights[pose]*holdBlend;thumbOffset[v]=offset;}
            else if(thumbOffsetActive)System.Array.Clear(thumbOffset,0,thumbOffset.Length);thumbOffsetActive=active;
        }
        void ProjectContact(float[] retraction){
            for(int pass=0;pass<16;pass++){
                float worst=0;
                for(int v=0;v<contactNeed.Length;v++)if(contactNeed[v]>0){
                    float current=0,denominator=0;for(int f=0;f<5;f++){float a=contactEffect[f][v];current+=a*retraction[f];if(a>0&&retraction[f]<.99999f)denominator+=a*a;}
                    float missing=contactNeed[v]-current;worst=Mathf.Max(worst,missing);if(missing<.00001f||denominator<1e-12f)continue;
                    for(int f=0;f<5;f++)if(contactEffect[f][v]>0)retraction[f]=Mathf.Min(1,retraction[f]+missing*contactEffect[f][v]/denominator);
                }
                if(worst<.00001f)return;
            }
            for(int v=0;v<contactNeed.Length;v++)if(contactNeed[v]>0){float value=0;for(int f=0;f<5;f++)value+=contactEffect[f][v]*retraction[f];if(contactNeed[v]-value>.0001f){for(int f=0;f<5;f++)retraction[f]=1;return;}}
        }
        public int PenetratingVertices(FishTouchBody body,bool fitted=true,bool fingersOnly=false){int shapes=skin.sharedMesh.blendShapeCount-3;var saved=new float[shapes];if(!fitted)for(int i=0;i<shapes;i++){saved[i]=skin.GetBlendShapeWeight(i+3);skin.SetBlendShapeWeight(i+3,0);}int count=0;var baked=new Mesh();skin.BakeMesh(baked);var bakedPoints=baked.vertices;for(int i=0;i<bakedPoints.Length;i++)if((!fingersOnly||fingerPoint[i])&&body.InsideGrip(palmSpace.TransformPoint(bakedPoints[i]),-.0005f))count++;if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);if(!fitted)for(int i=0;i<shapes;i++)skin.SetBlendShapeWeight(i+3,saved[i]);return count;}
        void OnDestroy(){if(Application.isPlaying){if(mesh)Destroy(mesh);if(material)Destroy(material);}else{if(mesh)DestroyImmediate(mesh);if(material)DestroyImmediate(material);}}
    }
}
