using System.Collections.Generic;
using Assets._Scripts.GameControllers.GameShop;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// All geometry is baked in the editor. Rig coordinates are Unit's bind pose, +Z forward.
public static class PremiumKitBuilder
{
    const string Art = "Assets/Art/RunShop/", Shop = "Assets/Resources/RunShop/";
    const uint Gold=0xffaf12, Sun=0xffe26b, White=0xfff8ea, Amber=0xb65a08,
        Ink=0x19142f, Plum=0x421779, Purple=0x913cf7, Pink=0xff45e5, Ice=0x58eeff;
    static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;

    static Vector3 Circle(float t) => X*Cos(t*2*PI)+Z*Sin(t*2*PI);
    static Vector3 Dial(float t) => X*Sin(t*2*PI)+Y*Cos(t*2*PI);

    sealed class Geometry
    {
        readonly List<Vector3> pos = new();
        readonly List<int> indices = new();
        readonly List<Color32> colors = new();
        readonly List<BoneWeight> weights = new();
        readonly List<Vector4> motion = new();
        public bool radial;
        public int bone;
        public Vector4 animation;
        public byte alpha = 255;

        void Add(Vector3 p, uint rgb)
        {
            pos.Add(p);
            colors.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha));
            weights.Add(new BoneWeight { boneIndex0=bone, weight0=1 });
            motion.Add(radial && animation == Vector4.zero ? (Vector4)p : animation);
        }

        public void Tri(Vector3 a,Vector3 b,Vector3 c,uint color)
        {
            int k=pos.Count;
            Add(a,color); Add(b,color); Add(c,color);
            indices.AddRange(new[]{k,k+1,k+2});
        }

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,uint color)
        {
            int k=pos.Count;
            Add(a,color); Add(b,color); Add(c,color); Add(d,color);
            indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }

        // Chamfered horizontal cross sections form armor plates with a broad face.
        public void Plate(Vector3 center,Vector3 size,uint color,float taper=1,float turn=0)
        {
            var rot=Quaternion.AngleAxis(turn,Z);
            var half=size*.5f;
            // Four rounded corners with a raised shoulder and inset top and bottom lips.
            Vector3 Point(int i,float y,float scale)
            {
                float a=(i/4*90+(i%4)*30)*Deg2Rad;
                float x=(i/4 is 0 or 1 ? .66f : -.66f)+.34f*Sin(a);
                float z=(i/4 is 0 or 3 ? .66f : -.66f)+.34f*Cos(a);
                return center+rot*Vector3.Scale(half,new Vector3(x*scale,y,z*scale));
            }
            for(int i=0;i<16;i++)
            {
                int j=(i+1)%16;
                void Strip(float lower,float upper,float start,float end) =>
                    Quad(Point(i,lower,start),Point(j,lower,start),Point(j,upper,end),Point(i,upper,end),color);
                Strip(-1,-.82f,taper*.92f,taper);
                Strip(-.82f,.58f,taper,1);
                Strip(.58f,.87f,1,.94f);
                Strip(.87f,1,.94f,.82f);
                Tri(center+rot*Y*half.y,Point(i,1,.82f),Point(j,1,.82f),color);
                Tri(center-rot*Y*half.y,Point(j,-1,taper*.92f),Point(i,-1,taper*.92f),color);
            }
        }

        public void Gem(Vector3 a,Vector3 tip,float width,float depth,uint light,uint dark)
        {
            var v=(tip-a).normalized;
            var side=Vector3.Cross(v,Z).normalized;
            if(side.sqrMagnitude<.1f) side=X;
            var mid=Vector3.Lerp(a,tip,.43f);
            var p=mid+side*width; var q=mid-side*width;
            var high=mid+Z*depth; var low=mid-Z*depth;
            foreach(var pair in new[]{(a,p),(p,tip),(tip,q),(q,a)})
            {
                Tri(pair.Item1,pair.Item2,high, pair.Item1==a||pair.Item1==p ? light:dark);
                Tri(pair.Item2,pair.Item1,low,pair.Item1==tip||pair.Item1==q ? light:dark);
            }
        }

        public void Medallion(Vector3 center,float size,uint face,uint edge,int sides=8)
        {
            for(int i=0;i<sides;i++)
            {
                var a=Dial((float)i/sides)*size; var b=Dial((i+1f)/sides)*size;
                foreach(float sign in new[]{1f,-1f})
                {
                    var p=center+Z*(sign*.11f);
                    if(sign>0) Tri(p+Z*.09f,p+b,p+a,face);
                    else Tri(p-Z*.09f,p+a,p+b,face);
                }
                Quad(center+a-Z*.11f,center+a+Z*.11f,center+b+Z*.11f,center+b-Z*.11f,edge);
            }
        }

        public void CopyFeatures(Mesh template,bool solar)
        {
            var p=template.vertices; var w=template.boneWeights; var uv=template.uv;
            var tri=template.triangles;
            var map=new Dictionary<int,int>();
            for(int k=0;k<tri.Length;k+=3)
            {
                int first=tri[k];
                bone=w[first].boneIndex0;
                int swatch=(int)(uv[first].x*32);
                if (bone!=0 && bone!=17 && !(solar && bone==21 && swatch is 5 or 6 or 15 or 16)) continue;
                for(int l=0;l<3;l++)
                {
                    int i=tri[k+l];
                    if(!map.TryGetValue(i,out int index))
                    {
                        index=pos.Count; map.Add(i,index);
                        Add(p[i],swatch switch {6=>0x171222u,15=>0xa74110u,16=>0xec7218u,_=>0xfff5f2u});
                    }
                    indices.Add(index);
                }
            }
        }

        public Mesh Bake(string id,Mesh rig=null,bool animated=false,bool portal=false)
        {
            string path=Art+id+".asset";
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!m){ m=new Mesh {name=id}; AssetDatabase.CreateAsset(m,path); }
            m.Clear(false);
            m.SetVertices(pos); m.SetColors(colors); m.SetTriangles(indices,0);
            if(rig) { m.bindposes=rig.bindposes; m.boneWeights=weights.ToArray(); }
            if(animated)
            {
                m.SetUVs(0,motion);
                if(portal) m.SetUVs(1,new Vector4[pos.Count]);
                m.bounds=new Bounds(Y*3,new Vector3(12,13,12));
            }
            else m.RecalculateNormals();
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }
    }

    static void Armor(bool solar,Material material)
    {
        string id=solar?"solarKnight":"cosmicRift";
        var body=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Units/Unit.prefab")
            .GetComponentInChildren<SkinnedMeshRenderer>();
        var template=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/RunSkins/StreetRunner.asset");
        var g=new Geometry();
        g.CopyFeatures(template,solar);
        uint shell=solar?White:Plum, line=solar?Gold:Pink, bevel=solar?Sun:Purple;
        g.bone=7;
        g.Plate(Y*2.06f,new(1.48f,.57f,.9f),Ink);
        g.Plate(Y*2.26f,new(1.65f,.24f,1.08f),line);
        g.Medallion(Y*2.24f+Z*.56f,.2f,bevel,Ink,6);
        g.bone=2;
        g.Plate(Y*2.96f,new(1.55f,1.41f,1.03f),solar?0xeed3a8u:Ink,.87f);
        g.Plate(Y*3.23f,new(1.83f,1.04f,1.27f),shell,.77f);
        g.Plate(Y*2.67f,new(1.56f,.23f,1.12f),bevel,.91f);
        g.Plate(Y*3.8f,new(1.24f,.32f,1.05f),Ink);
        g.Plate(Y*3.91f,new(1.26f,.13f,1.07f),line);
        var badge=Y*3.26f+Z*.69f;
        if(solar)
            for(int i=0;i<8;i++) g.Gem(badge+Dial(i/8f)*.1f,badge+Dial(i/8f)*.56f,.12f,.09f,Sun,Gold);
        g.Medallion(badge,.35f,solar?Gold:Purple,Ink,6);
        g.Medallion(badge+Z*.15f,.235f,solar?0xff6405u:Pink,bevel,6);
        foreach(int sign in new[]{-1,1})
        {
            float s=sign;
            g.bone=sign<0?4:18;
            g.Plate(new(1.12f*s,3.31f,-.04f),new(.81f,1.01f,.85f),Ink,1,18*s);
            g.Plate(new(1.2f*s,3.47f,-.04f),new(1.08f,.36f,1.17f),line,1,16*s);
            g.Plate(new(1.19f*s,3.65f,-.04f),new(1.11f,.56f,1.2f),shell,1,16*s);
            g.bone=sign<0?1:16;
            g.Plate(new(1.34f*s,2.78f,-.02f),new(.78f,.81f,.81f),shell,.92f,14*s);
            g.Plate(new(1.41f*s,2.5f,.05f),new(.83f,.23f,.88f),line,.99f,14*s);
            g.bone=sign<0?12:8;
            g.Plate(new(.407f*s,1.52f,0),new(.73f,1.03f,.81f),Ink);
            g.Plate(new(.416f*s,1.36f,.01f),new(.76f,.16f,.84f),solar?Amber:Purple);
            g.bone=sign<0?13:9;
            g.Plate(new(.41f*s,.81f,0),new(.77f,.81f,.83f),shell,.92f);
            g.Plate(new(.41f*s,1.09f,.02f),new(.78f,.17f,.86f),line);
            g.bone=sign<0?14:10;
            g.Plate(new(.426f*s,.14f,.15f),new(.826f,.26f,1.22f),solar?Amber:Ink);
            g.Plate(new(.426f*s,.33f,.15f),new(.807f,.45f,1.19f),solar?Gold:Purple);
            g.Plate(new(.426f*s,.31f,.54f),new(.815f,.32f,.58f),solar?Sun:White);
        }
        g.bone=21;
        if(solar)
        {
            foreach(int s in new[]{-1,1})
                g.Plate(new(.39f*s,4.99f,.894f),new(.83f,.115f,.135f),Gold,1,18*s);
            g.Gem(new(0,4.73f,1),new(0,5.27f,1),.124f,.11f,Sun,Gold);
        }
        else
        {
            g.Plate(new(0,4.75f,0),new(1.88f,1.77f,1.71f),Plum,.83f);
            g.Plate(new(0,4.78f,.31f),new(1.97f,1.3f,1.45f),Purple,.9f);
            g.Plate(new(0,4.75f,.45f),new(1.91f,1.12f,1.34f),0x0d0725,.89f);
            g.Plate(new(0,5.49f,.12f),new(.95f,.25f,1.37f),Purple);
            g.Plate(new(0,5.52f,.82f),new(.63f,.12f,.10f),Pink);
            foreach(int s in new[]{-1,1})
            {
                g.Plate(new(s*.97f,4.74f,0),new(.32f,.84f,.76f),Ink);
                g.Plate(new(s*1.12f,4.74f,0),new(.16f,.62f,.59f),Purple);
                g.Plate(new(s*1.21f,4.74f,0),new(.07f,.42f,.19f),Ice);
            }
            g.alpha=0;
            g.Plate(new(-.05f,4.85f,1.137f),new(1.30f,.069f,.038f),Pink,1,18);
            g.Gem(new(.43f,4.40f,1.15f),new(.43f,4.90f,1.15f),.058f,.02f,Ice,White);
            g.Gem(new(.25f,4.62f,1.15f),new(.63f,4.62f,1.15f),.047f,.02f,White,Ice);
        }
        g.alpha=255;
        foreach(int s in new[]{-1,1})
        {
            // Engraved shoulder crests and luminous boot guards follow their respective bones.
            g.bone=s<0?4:18;
            var center=new Vector3(s*1.21f,3.65f,.48f);
            g.Medallion(center,.185f,solar?Gold:Ink,bevel,8);
            for(int i=0;i<4;i++)
                g.Gem(center+Z*.16f,center+Z*.16f+Dial(i/4f)*.18f,.048f,.047f,solar?White:Ice,line);
            g.bone=s<0?13:9;
            g.Gem(new(s*.41f,.59f,.42f),new(s*.41f,1.15f,.47f),.17f,.083f,bevel,line);
            if(solar)
            {
                g.bone=s<0?1:16;
                g.Plate(new(s*1.34f,2.94f,0),new(.84f,.12f,.86f),Gold,1,14*s);
                g.bone=s<0?4:18;
                g.Plate(new(s*1.17f,3.91f,-.05f),new(.89f,.13f,.95f),Gold,.98f,16*s);
                g.bone=21;
                for(int j=0;j<3;j++)
                    g.Gem(new(s*(.55f+j*.14f),4.98f,.79f-j*.16f),
                        new(s*(.77f+j*.16f),5.51f-j*.09f,.76f-j*.16f),.106f,.09f,Sun,Gold);
            }
        }
        var mesh=g.Bake(id,template);
        string path=Shop+"Skins/"+id+".asset";
        var skin=AssetDatabase.LoadAssetAtPath<PlayerSkin>(path);
        if(!skin) { skin=ScriptableObject.CreateInstance<PlayerSkin>(); AssetDatabase.CreateAsset(skin,path); }
        skin.Configure(body,mesh,new[]{material},null);
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssetIfDirty(skin);
    }

    static void Render(GameObject go, Mesh mesh, Material surface)
    {
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=surface;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
    }

    static void Save(GameObject go)
    {
        try { PrefabUtility.SaveAsPrefabAsset(go,Shop+go.name+".prefab"); }
        finally { Object.DestroyImmediate(go); }
    }

    static void Wings(bool solar,Material surface)
    {
        string id=solar?"solarRays":"riftCrystals";
        var go=new GameObject(id);
        go.transform.localPosition=new(0,.1f,-.91f);
        var hub=new Geometry();
        hub.Medallion(Vector3.zero,.53f,solar?Gold:Plum,Ink,solar?12:6);
        hub.Medallion(-Z*.17f,.33f,solar?Sun:Pink,solar?Amber:Purple,solar?10:4);
        Render(go,hub.Bake(id+"Hub"),surface);
        var fan=new Geometry();
        var ends=solar?new Vector3[]{ new(2.42f,2.11f,0),new(3.21f,1.16f,0),new(3.14f,.16f,0),new(2.47f,-.81f,0) }
            : new Vector3[]{ new(2.38f,2.23f,0),new(3.32f,.87f,0),new(2.86f,-.61f,0) };
        for(int i=0;i<ends.Length;i++)
        {
            var a=new Vector3(.11f,.25f-i*.18f,0);
            var mid=Vector3.Lerp(a,ends[i],.57f);
            float width=solar?.265f:.46f;
            fan.Gem(a,ends[i],width,solar?.16f:.29f,solar?Sun:0xc463ffu,solar?Gold:0x7024dbu);
            var side=Vector3.Cross((ends[i]-a).normalized,Z);
            var edge=Vector3.Lerp(a,ends[i],.43f)-side*width;
            fan.Gem(edge,ends[i],.041f,.052f,White,solar?Sun:Pink);
            if(!solar) fan.Gem(a,mid,.13f,.32f,Pink,Purple);
        }
        var mesh=fan.Bake(id+"Fan");
        var rig=new SerializedObject(go.AddComponent<WingMotion>());
        foreach(int sign in new[]{-1,1})
        {
            var part=new GameObject(sign==1?"Right":"Left");
            part.transform.SetParent(go.transform,false);
            part.transform.localPosition=X*(.19f*sign);
            part.transform.localScale=new(sign,1,1);
            Render(part,mesh,surface);
            rig.FindProperty(sign==1?"_right":"_left").objectReferenceValue=part.transform;
        }
        rig.FindProperty("_frequency").floatValue=solar?.59f:.74f;
        rig.FindProperty("_sweep").floatValue=solar?13:10;
        rig.FindProperty("_lift").floatValue=solar?7:9;
        rig.ApplyModifiedPropertiesWithoutUndo();
        Save(go);
    }

    static void Aura(bool solar)
    {
        var g=new Geometry();
        if(solar)
        {
            // Leave the disk transparent so the eclipse never covers the avatar.
            var p=Y*4.97f-Z*.92f;
            for(int i=0;i<48;i++)
            {
                var a=Dial(i/48f); var b=Dial((i+1)/48f);
                g.animation=new(0,0,.09f,0);
                void Band(float r,float w,uint tint,byte alpha)
                {
                    g.alpha=alpha;
                    g.Quad(p+a*r,p+b*r,p+b*(r+w),p+a*(r+w),tint);
                }
                Band(1.47f,.09f,Ink,195);
                Band(1.56f,.071f,0xfffcab,255);
                Band(1.631f,.09f,0xff9f03,235);
                Band(1.721f,.14f,0xff8511,74);
                if(i%4==0)
                {
                    g.alpha=240;
                    g.animation=new(0,i*.7f,.13f,0);
                    g.Gem(p+a*1.84f,p+a*(i%8==0?2.36f:2.11f),.085f,.05f,Sun,Gold);
                }
            }
        }
        else
        {
            foreach(int s in new[]{1,-1})
            {
                var tilt=Quaternion.AngleAxis(17*s,Z);
                var center=Y*2.39f;
                g.animation=new(s*1.14f,0,.09f,0);
                for(int i=0;i<36;i++)
                {
                    var a=tilt*Circle(i/36f)*2.07f; var b=tilt*Circle((i+1)/36f)*2.07f;
                    var dw=tilt*Y*.044f;
                    uint c=s>0?Ice:Pink;
                    g.Quad(center+a-dw,center+b-dw,center+b+dw,center+a+dw,c);
                    g.Quad(center+a*.976f,center+b*.976f,center+b*1.024f,center+a*1.024f,c);
                    if(i%12==0) g.Gem(center+a-Y*.24f,center+a+Y*.24f,.18f,.18f,c,Purple);
                }
            }
        }
        var go=new GameObject(solar?"solarEclipse":"riftOrbit");
        Render(go,g.Bake(go.name,null,true),AssetDatabase.LoadAssetAtPath<Material>(Art+"Aura.mat"));
        Save(go);
    }

    static void Jump(bool neon)
    {
        var g=new Geometry { radial=true };
        for(int i=0;i<36;i++)
        {
            var a=Circle(i/36f); var b=Circle((i+1)/36f);
            if(!neon && i%6==5) continue;
            uint tint=neon?0x00ffccu:(i%12<6?Ice:Pink);
            g.Quad(a*2.7f,b*2.7f,b*2.48f,a*2.48f,tint);
            if(neon && i%3==0)
            {
                var center=a*2.55f+Y*(1.12f+.21f*(i%5));
                var side=Vector3.Cross(a,Y)*.32f;
                var tip=Y*.86f+a*.52f;
                g.animation=center;
                g.Quad(center-tip,center+side,center+tip,center-side,tint);
                g.Quad(center-tip*.63f+a*.04f,center+side*.49f+a*.04f,center+tip*.63f+a*.04f,center-side*.49f+a*.04f,White);
                g.animation=Vector4.zero;
            }
            if(!neon)
            {
                g.Quad(a*3.23f,b*3.23f,b*3.13f,a*3.13f,Purple);
                g.Quad(a*2.61f,b*2.61f,b*2.61f+Y*.2f,a*2.61f+Y*.2f,tint);
            }
        }
        // The jump shader expands the centers outwards; rings grow from the origin.
        var go=new GameObject(neon?"dashBurst":"riftWave");
        var burst=go.AddComponent<JumpBurst>();
        burst.Shape=g.Bake(go.name,null,true);
        burst.Surface=AssetDatabase.LoadAssetAtPath<Material>(Art+"JumpBurst.mat");
        Save(go);
    }

    static void Portal()
    {
        var g=new Geometry();
        var center=Y*2.96f;
        g.animation=new(0,2.96f,0,.46f);
        Vector3 Star(int i) => Dial(i*.1f)*(i%2==0?3.9f:1.88f);
        for(int i=0;i<10;i++)
        {
            var a=Star(i);var b=Star(i+1);
            g.alpha=148;
            g.Tri(center,center+a*.9f,center+b*.9f,0x33128e);
            g.alpha=255;
            g.Quad(center+a,center+b,center+b*.9f,center+a*.9f,i<5?Ice:Pink);
            g.Quad(center+a*1.12f,center+b*1.12f,center+b*1.09f,center+a*1.09f,Purple);
            var p=center+Dial(i*.1f)*3.95f;
            g.Gem(p-Y*.29f,p+Y*.29f,.112f,.07f,i%2==0?Pink:Ice,White);
        }
        var go=new GameObject("riftPortal");
        var burst=go.AddComponent<RespawnBurst>();
        burst.Shape=g.Bake(go.name,null,true,true);
        burst.Surface=AssetDatabase.LoadAssetAtPath<Material>(Art+"Respawn.mat");
        Save(go);
    }

    static void Trail(bool neon)
    {
        var go=new GameObject(neon?"dashArrows":"riftShards");
        Render(go,null,AssetDatabase.LoadAssetAtPath<Material>(Art+"Aura.mat"));
        go.AddComponent<PremiumTrail>().Shards=!neon;
        Save(go);
    }

    // Rigid bind-pose exhibits share the playable meshes, without another skeleton or Animator.
    static void Exhibit(int slot,Material mat)
    {
        string id=new[]{"neonDash","solarKnight","cosmicRift"}[slot];
        var go=new GameObject(id+"Display");
        if(slot==0)
        {
            var body=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Units/Unit.prefab")
                .GetComponentInChildren<SkinnedMeshRenderer>();
            // The off-level fitting room has no scene lighting. Keep the original atlas.
            const string path=Art+"NeonDisplay.mat";
            var neon=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!neon)
            {
                neon=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(neon,path);
            }
            neon.mainTexture=body.sharedMaterial.mainTexture;
            EditorUtility.SetDirty(neon);
            AssetDatabase.SaveAssetIfDirty(neon);
            Render(go,body.sharedMesh,neon);
            var sparks=new Geometry {alpha=0};
            for(int i=-3;i<=3;i++)
                sparks.Gem(new Vector3(i*.36f,.04f,.78f),new Vector3(i*.73f,1.64f-Abs(i)*.27f,1.2f),
                    .15f,.12f,0x24ffcc,0xf7ffff);
            for(int i=0;i<4;i++)
            {
                var tip=new Vector3(0,.15f+i*.29f,-1-i*.76f);
                foreach(int sign in new[]{-1,1})
                {
                    var end=tip+new Vector3(sign*1.14f,-.21f,-.65f);
                    var thick=new Vector3(0,.19f,.32f);
                    sparks.Quad(tip,end,end+thick,tip+thick,0x19ffda);
                    sparks.Quad(tip+thick,end+thick,end,tip,0x19ffda);
                }
            }
            var fx=new GameObject("Neon burst");
            fx.transform.SetParent(go.transform,false);
            Render(fx,sparks.Bake("dashSample"),mat);
        }
        else
        {
            Render(go,AssetDatabase.LoadAssetAtPath<Mesh>(Art+id+".asset"),mat);
            GameObject Attach(string item) =>
                Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Shop+item+".prefab"),go.transform,false);
            Attach(slot==1?"solarRays":"riftCrystals").transform.localPosition=new(0,3.32f,-.94f);
            Attach(slot==1?"solarEclipse":"riftOrbit");
        }
        Save(go);

        var podium=new Geometry();
        uint accent=slot switch{0=>0x22ffdau,1=>Gold,_=>0xec54ffu};
        for(int i=0;i<24;i++)
        {
            var a=Circle(i/24f); var b=Circle((i+1)/24f);
            void Band(float y,float z,float r,float t,uint color) =>
                podium.Quad(a*r+Y*y,a*t+Y*z,b*t+Y*z,b*r+Y*y,color);
            Band(0,.17f,3.54f,3.74f,Ink);
            Band(.17f,.31f,3.74f,3.74f,accent);
            Band(.31f,.83f,3.74f,3.46f,0x392463);
            Band(.83f,.98f,3.46f,3.46f,accent);
            Band(.98f,1,3.46f,3.12f,0xfffaff);
            podium.Tri(Y,Y+b*3.12f,Y+a*3.12f,Ink);
        }
        var stand=new GameObject(id+"Stand");
        Render(stand,podium.Bake(id+"Base"),mat);
        Save(stand);
    }

    [MenuItem("Tools/RunAway/Bake premium kits")]
    public static void Bake()
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"PremiumFacet.mat");
        if(!mat)
        {
            mat=new Material(Shader.Find("RunAway/PremiumFacet"));
            AssetDatabase.CreateAsset(mat,Art+"PremiumFacet.mat");
        }
        foreach(bool first in new[]{true,false})
        {
            Armor(first,mat);
            Wings(first,mat);
            Aura(first);
            Jump(first);
            Trail(first);
        }
        Portal();
        for(int i=0;i<3;i++) Exhibit(i,mat);
        Debug.Log("Baked 11 premium cosmetics for the Unit rig.");
    }
}

