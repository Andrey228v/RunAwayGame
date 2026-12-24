using System.Collections.Generic;
using Assets._Scripts.GameControllers.GameShop;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed class RespawnBuilder
{
    const string Folder = "Assets/Art/RunShop/";
    readonly List<Vector3> vertices = new();
    readonly List<Vector4> centers = new(), offsets = new();
    readonly List<Color> colors = new();
    readonly List<int> indices = new();
    static Vector3 Radial(float t) => new Vector3(Cos(t*2*PI), 0, Sin(t*2*PI));
    static readonly Vector3 Y = Vector3.up;

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color,
        Vector3 center, Vector3 drift, float spin = 0, float arc = 0)
    {
        int n = vertices.Count;
        vertices.AddRange(new[] {a,b,c,d});
        for (int i=0; i<4; i++)
        {
            centers.Add(new Vector4(center.x,center.y,center.z,spin));
            offsets.Add(new Vector4(drift.x,drift.y,drift.z,arc));
            colors.Add(color);
        }
        indices.AddRange(new[] {n,n+1,n+2,n,n+2,n+3});
    }

    void Cubes()
    {
        for (int i=0; i<30; i++)
        {
            var dir = Radial(i*.382f);
            var p = Y*(.55f+i%6*.86f) + dir*.65f;
            var drift = dir*(2.5f+i%5*.58f) - Y*(p.y-.35f);
            Color tint = Color.HSVToRGB(i*.27f%1f,.86f,1);
            float r = .28f+i%3*.08f;
            var x = Radial(.08f)*r;
            var z = Radial(.33f)*r;
            var y = Y*r;
            void Face(Vector3 u,Vector3 v,Vector3 w,float shade)
            {
                var h = p+w;
                var col = tint*shade;
                col.a = 1;
                Quad(h-u-v,h+u-v,h+u+v,h-u+v,col,p,drift,i%2==0?4:-5,5+i%4);
            }
            Face(x,y,-z,1); Face(x,y,z,.72f);
            Face(z,y,x,.68f); Face(z,y,-x,.84f);
            Face(x,z,y,1.3f); Face(x,z,-y,.58f);
        }
    }

    void Portal()
    {
        for (int k=0;k<4;k++)
        {
            float radius = k==0 ? 2.85f : 2.18f;
            var p = Y*(.14f+k*.55f);
            var drift = Y*(k*2.35f);
            for (int i=0;i<24;i++)
            {
                var a = Radial(i/24f);
                var b = Radial((i+1)/24f);
                var color = k%2==0 ? Color.cyan : new Color(.32f,.42f,1);
                Quad(p+a*radius,p+b*radius,p+b*(radius-.32f),p+a*(radius-.32f),color,p,drift);
                Quad(p+a*radius,p+b*radius,p+b*radius+Y*.14f,p+a*radius+Y*.14f,Color.white,p,drift);
            }
        }
        for (int i=0;i<16;i++)
        {
            var p = Radial(i/16f)*1.78f;
            var w = Vector3.Cross(p,Y)*.065f;
            var top = p + Y*(2+i%5);
            Quad(p-w,p+w,top+w,top-w,new Color(.18f,.96f,1,.65f),p,Y*(1+i%3));
        }
    }

    void Ghost()
    {
        // Camera-facing scalloped silhouette, bright rim and two dark eyes.
        var p = Y*2.45f;
        void Panel(float x,float y,float width,float height,float z,Color color)
        {
            var a = new Vector3(x-width*.5f,y,z);
            var b = a + Vector3.right*width;
            Quad(a,b,b+Y*height,a+Y*height,color,p,Y*4.4f);
        }
        for (int i=-6;i<=6;i++)
        {
            float top = 3.32f+Sqrt(42.25f-i*i)*.29f;
            float bottom = .38f+Abs(i%4)*.22f;
            Panel(i*.31f,bottom,.312f,top-bottom,0,new Color(.63f,.93f,1,.76f));
            Panel(i*.31f,top,.312f,.17f,-.02f,Color.white);
            Panel(i*.31f,bottom,.312f,.28f,-.02f,new Color(.65f,.4f,1));
        }
        foreach (int side in new[]{-1,1})
        {
            Panel(side*.72f,2.95f,.48f,.95f,-.08f,new Color(.12f,.09f,.34f));
            Panel(side*.72f,3.54f,.22f,.24f,-.1f,Color.white);
            Panel(side*1.25f,2.53f,.52f,.22f,-.1f,new Color(1,.49f,.87f));
        }
        Panel(0,2.2f,.4f,.55f,-.1f,new Color(.14f,.1f,.36f));
        for(int i=0;i<12;i++)
        {
            var a=Radial(i/12f)*2.8f+Y*(i%4);
            Quad(a-Y*.45f,a+Vector3.right*.18f,a+Y*.45f,a-Vector3.right*.18f,
                i%2==0?Color.cyan:new Color(.8f,.55f,1),a,Y*(2+i%5));
        }
    }

    [MenuItem("Tools/RunAway/Bake respawn effects")]
    public static void Bake()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Respawn.mat");
        if (!mat)
        {
            mat = new Material(Shader.Find("RunAway/Respawn"));
            AssetDatabase.CreateAsset(mat, Folder+"Respawn.mat");
        }
        foreach (var id in new[]{"lifeCubes","lifePortal","lifeGhost"})
        {
            var b = new RespawnBuilder();
            if (id=="lifeCubes") b.Cubes();
            else if (id=="lifePortal") b.Portal();
            else b.Ghost();
            var path = Folder+id+".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh {name=id};
                AssetDatabase.CreateAsset(mesh,path);
            }
            mesh.Clear();
            mesh.SetVertices(b.vertices);
            mesh.SetUVs(0,b.centers);
            mesh.SetUVs(1,b.offsets);
            mesh.SetColors(b.colors);
            mesh.SetTriangles(b.indices,0);
            mesh.bounds = new Bounds(Y*5,new Vector3(14,14,14));
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var go = new GameObject(id);
            var burst = go.AddComponent<RespawnBurst>();
            burst.Shape = mesh;
            burst.Surface = mat;
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/RunShop/"+id+".prefab");
            Object.DestroyImmediate(go);
        }
    }
}
