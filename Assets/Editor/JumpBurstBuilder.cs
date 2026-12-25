using System.Collections.Generic;
using Assets._Scripts.GameControllers.GameShop;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed class JumpBurstBuilder
{
    const string Folder = "Assets/Art/RunShop/";
    readonly List<Vector3> vertices = new(), centers = new();
    readonly List<Color32> colors = new();
    readonly List<int> indices = new();
    static readonly Vector3 Up = Vector3.up;

    static Vector3 Radial(float turns) => new Vector3(Cos(turns * PI * 2), 0, Sin(turns * PI * 2));

    void Vertex(Vector3 point, Vector3 center, uint rgb)
    {
        indices.Add(vertices.Count);
        vertices.Add(point);
        centers.Add(center);
        colors.Add(new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
    }

    void Triangle(Vector3 center, Vector3 a, Vector3 b, Vector3 c, uint edge, uint core)
    {
        Vertex(a, center, edge);
        Vertex(b, center, edge);
        Vertex(c, center, core);
    }

    void Ring(float radius, float width, uint color)
    {
        for (int i = 0; i < 32; i++)
        {
            Vector3 a = Radial(i / 32f), b = Radial((i + 1) / 32f);
            float inner = radius - width;
            Vertex(a * radius, a * radius, color);
            Vertex(b * radius, b * radius, color);
            Vertex(a * inner, a * inner, 0xffffff);
            Vertex(a * inner, a * inner, 0xffffff);
            Vertex(b * inner, b * inner, 0xffffff);
            Vertex(b * radius, b * radius, color);
        }
    }

    void Fire()
    {
        Ring(3.2f, .34f, 0xff4608);
        for (int i = 0; i < 16; i++)
        {
            var d = Radial(i / 16f);
            var side = Vector3.Cross(Up, d);
            var p = d * 2.45f;
            var tip = p + d * .8f + Up * (i % 2 == 0 ? 2.7f : 1.5f);
            Triangle(p, p - side * .53f, p + side * .53f, tip, 0xff310d, 0xffac09);
            var q = p + d * .07f;
            Triangle(q, q - side * .34f, q + side * .34f, Vector3.Lerp(q,tip,.65f), 0xff8c00, 0xfffee1);
            var spark = d * 3.65f + Up * (2 + i * 7 % 5 * .5f);
            Triangle(spark, spark - side * .15f, spark + side * .15f, spark + Up * .52f, 0xff6700, 0xffff56);
        }
    }

    void Electric()
    {
        Ring(2.6f, .24f, 0x215aff);
        for (int i = 0; i < 10; i++)
        {
            var d = Radial(i / 10f);
            var side = Vector3.Cross(Up, d);
            var p = d * 2.32f;
            var mid = p + Up * (i % 2 == 0 ? 1.65f : 1.15f);
            var extent = mid - p;
            foreach (float width in new[] { .64f, .43f })
            {
                var shift = width < .5f ? d * .045f : Vector3.zero;
                uint color = width < .5f ? 0x54ffffu : 0x4325ffu;
                var a = mid + shift + side * width + extent * .19f;
                var b = mid + shift - side * width - extent * .19f;
                var c = mid + shift + side * .11f - extent * .22f;
                var e = mid + shift - side * .11f + extent * .22f;
                Triangle(p, a, e, p - side * .68f + shift, color, 0xeeffff);
                Triangle(p, b, c, mid + extent + side * .68f + shift, color, 0xeeffff);
                Triangle(p, a, b, c, color, 0xeeffff);
                Triangle(p, a, b, e, color, 0xeeffff);
            }
        }
    }

    void Stars()
    {
        Ring(3.4f, .23f, 0xff64e9);
        Ring(2.2f, .32f, 0x9056ff);
        for (int i = 0; i < 12; i++)
        {
            var d = Radial(i / 12f);
            var side = Vector3.Cross(Up, d);
            var p = d * 3f + Up * (i % 2 == 0 ? 2.5f : 1.4f);
            float size = i % 2 == 0 ? .8f : .49f;
            Vector3 Point(int k)
            {
                var dir = Radial(k / 10f);
                return p + (Up * dir.x + side * dir.z) * size * (k % 2 == 0 ? 1 : .47f);
            }
            for (int k = 0; k < 10; k++)
                Triangle(p, Point(k), Point(k + 1), p, i % 2 == 0 ? 0xffb000u : 0xff61e4u, 0xffffff);
        }
    }

    [MenuItem("Tools/RunAway/Bake jump effects")]
    public static void Bake()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "JumpBurst.mat");
        if (!mat)
        {
            mat = new Material(Shader.Find("RunAway/JumpBurst"));
            AssetDatabase.CreateAsset(mat, Folder + "JumpBurst.mat");
        }
        foreach (var id in new[] { "blast", "voltage", "starwave" })
        {
            var b = new JumpBurstBuilder();
            if (id == "blast") b.Fire();
            else if (id == "voltage") b.Electric();
            else b.Stars();
            var path = Folder + id + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = id };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.SetVertices(b.vertices);
            mesh.SetColors(b.colors);
            mesh.SetUVs(0, b.centers);
            mesh.SetTriangles(b.indices, 0);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var go = new GameObject(id);
            var effect = go.AddComponent<JumpBurst>();
            effect.Shape = mesh;
            effect.Surface = mat;
            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/RunShop/" + id + ".prefab");
            Object.DestroyImmediate(go);
        }
    }
}
