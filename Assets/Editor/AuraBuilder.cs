using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Bake the animation parameters once. No particle simulation or per-frame mesh uploads.
public sealed class AuraBuilder
{
    readonly List<Vector3> vertices = new();
    readonly List<Vector4> motion = new();
    readonly List<Color32> colors = new();
    readonly List<int> triangles = new();
    static Vector3 Radial(float a) => new(Mathf.Cos(a),0,Mathf.Sin(a));
    static readonly Vector3 Up = Vector3.up;

    void Vertex(Vector3 p, Color32 color, Vector4 data)
    {
        vertices.Add(p);
        colors.Add(color);
        motion.Add(data);
    }

    void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 baseColor, Color32 tip, Vector4 data, float sway = 0)
    {
        int n = vertices.Count;
        Vertex(a,baseColor,data);
        Vertex(b,baseColor,data);
        data.z += sway;
        Vertex(c,tip,data);
        triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
    }

    void Gem(float angle, float radius, float height, float size, Color32 color, Color32 light, Vector4 data)
    {
        var p = Radial(angle)*radius + height*Up;
        for (int i=0; i<4; i++)
        {
            var a = p + Radial(i*Mathf.PI/2)*size*.48f;
            var b = p + Radial((i+1)*Mathf.PI/2)*size*.48f;
            Triangle(a,b,p+Up*size,color,light,data);
            Triangle(a,b,p-Up*size,color,color,data);
        }
    }

    void Arc(float angle, float radius, float height, float rise, float length, float width, float spin, Color32 color)
    {
        const int steps=24;
        int n = vertices.Count;
        for (int i=0; i<=steps; i++)
        {
            float t = i/(float)steps;
            float a = angle + length*t;
            var p = Radial(a)*radius + Up*(height+rise*t);
            var data = new Vector4(spin,a,.16f,0);
            float w = width * Mathf.Min(1,t*5,(1-t)*8);
            Vertex(p,color,data);
            Vertex(p + Up*w,color.g < 50 ? new Color32(93,20,225,230) : new Color32(235,252,255,220),data);
            if (i==0) continue;
            int k=n+(i-1)*2;
            triangles.AddRange(new[]{k,k+1,k+2,k+1,k+2,k+3});
        }
    }

    void Fire()
    {
        var red=new Color32(255,43,3,226);
        var amber=new Color32(255,106,0,255);
        var yellow=new Color32(255,250,104,245);
        for (int i=0;i<16;i++)
        {
            float a=i*Mathf.PI/8;
            float h=1.38f+(i*7%5)*.43f;
            var p=Radial(a)*2.12f+Up*.22f;
            var side=Radial(a+Mathf.PI/2);
            var data=new Vector4(.65f,i*2.7f,.06f,0);
            Triangle(p-side*.53f,p+side*.53f,p+side*(i%2==0?.51f:-.22f)+Up*h,red,amber,data,.47f);
            Triangle(p-side*.34f,p+side*.32f,p+Up*h*.58f,amber,yellow,data,.23f);
            Gem(a,2.4f,1,.145f,amber,yellow,new Vector4(.98f,i*.618f,0,.54f+i%3*.14f));
        }
    }

    void Neon()
    {
        var cyan=new Color32(0,246,255,232);
        var pink=new Color32(255,55,197,225);
        for(int i=0;i<2;i++)
        {
            float a=i*Mathf.PI;
            var color=i==0?cyan:pink;
            Arc(a,2.54f,.38f,4.6f,5.2f,.33f,1.52f,color);
            Arc(a,2.3f,.25f,.07f,2.96f,.21f,-1.8f,color);
            for (int j=0;j<4;j++)
                Gem(a+j*.75f,2.72f,.9f+j*1.5f,.26f,color,Color.white,new Vector4(-1.25f,j,.3f,0));
        }
    }

    void Eclipse()
    {
        var shadow=new Color32(21,5,50,253);
        var violet=new Color32(142,30,255,244);
        for(int i=0;i<3;i++)
        {
            float a=i*Mathf.PI*2/3;
            Arc(a,2.26f,.27f,.92f,1.88f,.49f,-1.6f,violet);
            Arc(a,2.32f,.22f,.92f,1.88f,.23f,-1.6f,shadow);
        }
        for(int i=0;i<9;i++)
        {
            float a=i*Mathf.PI*2/9;
            var data=new Vector4(-.91f,i*2,.46f,0);
            float y=1.9f+(i*5%3)*1.46f;
            Gem(a,2.55f,y,.64f,shadow,violet,data);
            Gem(a,2.79f,y,.27f,violet,new Color32(255,137,255,255),data);
            Gem(a,2.92f,1,.13f,violet,Color.white,new Vector4(.76f,i*.618f,0,.31f));
        }
    }

    [MenuItem("Tools/RunAway/Bake auras")]
    public static void Bake()
    {
        const string folder="Assets/Art/RunShop/";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"Aura.mat");
        if (!mat)
        {
            mat=new Material(Shader.Find("RunAway/Aura"));
            AssetDatabase.CreateAsset(mat,folder+"Aura.mat");
        }
        foreach(string id in new[]{"inferno","neon","eclipse"})
        {
            var b=new AuraBuilder();
            if(id=="inferno") b.Fire();
            else if(id=="neon") b.Neon();
            else b.Eclipse();
            string path=folder+id+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh=new Mesh {name=id}; AssetDatabase.CreateAsset(mesh,path); }
            mesh.Clear();
            mesh.SetVertices(b.vertices);
            mesh.SetUVs(0,b.motion);
            mesh.SetColors(b.colors);
            mesh.SetTriangles(b.triangles,0);
            mesh.bounds=new Bounds(Up*3.5f,new Vector3(7,8,7));
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var go=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/RunShop/"+id+".prefab");
            Object.DestroyImmediate(go);
        }
    }
}
