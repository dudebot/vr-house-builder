using System;
using System.Collections.Generic;
using HouseBuilder;
using UnityEditor;
using UnityEngine;

/// Makes the few small meshes every shape is put together from, the grips and arrows, and ahead of time the
/// finished meshes of the standard pieces and of the example house, so the world starts without that work.
public static class HBMeshes
{
    const int SIDES = 16, INSIDE = 115, OUTSIDE = 170; // usual wall thicknesses; others are made in the world

    public static void Fill(HBView view, string path, string sampleCode)
    {
        AssetDatabase.DeleteAsset(path);
        Mesh cube = Cube();
        AssetDatabase.CreateAsset(cube, path);
        Mesh tube = Cone("Tube", SIDES, 0.5f, 0.5f, false), oval = Cone("Oval", 20, 0.5f, 0.5f, true), soft = Soft(), ball = Ball(12, 7), taper = Cone("Taper", SIDES, 0.5f, 0.31f, true), thin = Cone("Thin tube", 8, 0.5f, 0.5f, false);
        view.partMeshes = new[] { cube, tube, oval, soft, ball, taper, thin };
        // arrows point along x and lie flat; the double ones have their middle at the origin
        Vector2[] head = { new Vector2(0.22f, -0.13f), new Vector2(0.42f, 0), new Vector2(0.22f, 0.13f) }, bar = { new Vector2(-0.22f, -0.045f), new Vector2(0.22f, -0.045f), new Vector2(0.22f, 0.045f), new Vector2(-0.22f, 0.045f) };
        Mesh post = Join("Post", (tube, new Vector3(0, 0, 0), new Vector3(0.09f, 0.7f, 0.09f)), (ball, new Vector3(0, 0.38f, 0), Vector3.one * 0.2f), (ball, new Vector3(0, -0.38f, 0), Vector3.one * 0.2f));
        Mesh dot = Join("Dot", (oval, new Vector3(0, 0.01f, 0), new Vector3(0.32f, 0.02f, 0.32f)));
        view.gripMeshes = new[]
        {
            cube,
            Flat("Arrow", bar, head, Turn(head, 180)),
            Flat("Four arrows", bar, Turn(bar, 90), head, Turn(head, 90), Turn(head, 180), Turn(head, 270)),
            post, dot,
            Flat("Front arrow", new[] { new Vector2(0, -0.08f), new Vector2(0.22f, -0.08f), new Vector2(0.22f, 0.08f), new Vector2(0, 0.08f) }, new[] { new Vector2(0.22f, -0.23f), new Vector2(0.55f, 0), new Vector2(0.22f, 0.23f) }),
        };

        var keys = new List<long>(); var made = new List<Mesh>();
        void Add(int[] s)
        {
            long k = view.KeyOf(s);
            if (keys.Contains(k)) return;
            Mesh m = view.Bake(s);
            m.name = "Kind " + s[0] + " type " + s[1] + " " + s[2] + "x" + s[3] + "x" + s[4] + " " + s[5];
            keys.Add(k); made.Add(m);
        }
        int types = HBSchema.EnumCount(HBSchema.K_FURNITURE, HBSchema.U_TYPE);
        for (int i = 0; i < types; i++) Add(new[] { HBSchema.K_FURNITURE, i, HBSchema.FurnitureSize(i, 0), HBSchema.FurnitureSize(i, 1), HBSchema.FurnitureSize(i, 2), 0 });
        for (int type = 0; type <= HBSchema.OP_PASSAGE; type++)
            foreach (int thick in type == HBSchema.OP_DOOR ? new[] { INSIDE } : type == HBSchema.OP_PASSAGE ? new[] { INSIDE, OUTSIDE } : new[] { OUTSIDE })
                for (int swing = 0; swing < (type < HBSchema.OP_WINDOW ? 4 : 1); swing++)
                    Add(new[] { HBSchema.K_OPENING, type, HBTools.OpeningSize(type, 0), thick, HBTools.OpeningSize(type, 1), swing });
        int[] t = HBStore.Create(1000, 0, 500);
        if (HBPack.Unpack(HBPack.FromText(sampleCode), t) == HBPack.OK)
        {
            var s = new int[HBProps.SHAPE];
            for (int i = 0; i < t[HBSchema.COUNT]; i++) if (HBProps.Shape(t, HBStore.At(i), s)) Add(s);
        }
        else Debug.LogWarning("House Builder: the example house could not be read; its shapes will be made in the world instead");
        view.readyMeshes = made.ToArray(); view.readyKeys = keys.ToArray();

        foreach (Mesh m in view.partMeshes) if (m != cube) AssetDatabase.AddObjectToAsset(m, path);
        foreach (Mesh m in view.gripMeshes) if (m != cube) AssetDatabase.AddObjectToAsset(m, path);
        foreach (Mesh m in made) AssetDatabase.AddObjectToAsset(m, path);
        AssetDatabase.SaveAssets();
    }

    // The second UV starts at 0: joining moves it to the colour. Vertex colour is a little darker at the bottom.
    static Mesh Finish(string name, List<Vector3> v, List<Vector3> n, List<int> tris, bool shade)
    {
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tris, 0);
        var c = new List<Color>();
        foreach (Vector3 p in v) { float k = shade ? Mathf.Lerp(0.8f, 1f, p.y + 0.5f) : 1f; c.Add(new Color(k, k, k, 1)); }
        m.SetColors(c);
        m.SetUVs(1, new Vector2[v.Count]);
        m.RecalculateBounds();
        return m;
    }

    static void Quad(List<int> t, int a, int b, int c, int d) { t.AddRange(new[] { a, b, c, a, c, d }); }

    static Mesh Cube()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        foreach (Vector3 d in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        {
            Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(d, u);
            int k = v.Count;
            v.Add((d - u - w) * 0.5f); v.Add((d + u - w) * 0.5f); v.Add((d + u + w) * 0.5f); v.Add((d - u + w) * 0.5f);
            for (int i = 0; i < 4; i++) n.Add(d);
            Quad(t, k, k + 1, k + 2, k + 3);
        }
        return Finish("Cube", v, n, t, true);
    }

    // Upright, radius from low to high, closed at both ends.
    static Mesh Cone(string name, int sides, float low, float high, bool shade)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            float a = i * 2 * Mathf.PI / sides;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v.Add(d * low - Vector3.up * 0.5f); v.Add(d * high + Vector3.up * 0.5f);
            Vector3 normal = (d + Vector3.up * (low - high)).normalized;
            n.Add(normal); n.Add(normal);
            if (i < sides) Quad(t, i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
        }
        foreach (int end in new[] { 0, 1 })
        {
            int k = v.Count;
            for (int i = 0; i < sides; i++) { v.Add(v[i * 2 + end]); n.Add(end == 1 ? Vector3.up : Vector3.down); }
            for (int i = 1; i < sides - 1; i++) t.AddRange(end == 1 ? new[] { k, k + i + 1, k + i } : new[] { k, k + i, k + i + 1 });
        }
        return Finish(name, v, n, t, shade);
    }

    // A block with rounded edges: a grid on each face, pulled in to a ball round the inner corners.
    static Mesh Soft()
    {
        const float R = 0.14f;
        float[] at = { -0.5f, -0.5f + R, 0.5f - R, 0.5f };
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        foreach (Vector3 d in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        {
            Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(d, u);
            int k = v.Count;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    Vector3 p = d * 0.5f + u * at[i] + w * at[j], inner = new Vector3(Mathf.Clamp(p.x, -0.5f + R, 0.5f - R), Mathf.Clamp(p.y, -0.5f + R, 0.5f - R), Mathf.Clamp(p.z, -0.5f + R, 0.5f - R));
                    Vector3 o = (p - inner).normalized;
                    v.Add(inner + o * R); n.Add(o);
                    if (i < 3 && j < 3) Quad(t, k + i * 4 + j, k + i * 4 + j + 4, k + i * 4 + j + 5, k + i * 4 + j + 1);
                }
        }
        return Finish("Soft", v, n, t, true);
    }

    static Mesh Ball(int around, int rows)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int r = 0; r <= rows; r++)
            for (int i = 0; i <= around; i++)
            {
                float a = i * 2 * Mathf.PI / around, b = r * Mathf.PI / rows - Mathf.PI / 2;
                var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                v.Add(d * 0.5f); n.Add(d);
                if (r < rows && i < around) { int k = r * (around + 1) + i; Quad(t, k, k + around + 1, k + around + 2, k + 1); }
            }
        return Finish("Ball", v, n, t, true);
    }

    static Vector2[] Turn(Vector2[] p, float degrees) { return Array.ConvertAll(p, q => (Vector2)(Quaternion.Euler(0, 0, degrees) * q)); }

    // Convex outlines in plan, 30 mm thick, so they can be seen from the side as well.
    static Mesh Flat(string name, params Vector2[][] outlines)
    {
        const float H = 0.03f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        foreach (Vector2[] o in outlines)
        {
            foreach (int end in new[] { 0, 1 })
            {
                int k = v.Count;
                foreach (Vector2 p in o) { v.Add(new Vector3(p.x, end * H, p.y)); n.Add(end == 1 ? Vector3.up : Vector3.down); }
                for (int i = 1; i < o.Length - 1; i++) t.AddRange(end == 1 ? new[] { k, k + i + 1, k + i } : new[] { k, k + i, k + i + 1 });
            }
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length], d = (b - a).normalized;
                int k = v.Count;
                v.Add(new Vector3(a.x, 0, a.y)); v.Add(new Vector3(a.x, H, a.y)); v.Add(new Vector3(b.x, H, b.y)); v.Add(new Vector3(b.x, 0, b.y));
                for (int j = 0; j < 4; j++) n.Add(new Vector3(d.y, 0, -d.x));
                Quad(t, k, k + 1, k + 2, k + 3);
            }
        }
        return Finish(name, v, n, t, false);
    }

    static Mesh Join(string name, params (Mesh mesh, Vector3 at, Vector3 size)[] parts)
    {
        var m = new Mesh { name = name };
        m.CombineMeshes(Array.ConvertAll(parts, p => new CombineInstance { mesh = p.mesh, transform = Matrix4x4.TRS(p.at, Quaternion.identity, p.size) }), true, true);
        return m;
    }
}
