using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小游戏裁掉 Physics 后没有 MeshCollider。不要用 CreatePrimitive。
/// </summary>
public static class SleepBugPrims
{
    static Mesh _quad;
    static Mesh _cube;
    static Mesh _sphere;
    static Mesh _cylinder;

    public static GameObject Quad(string name, Material mat)
    {
        return Make(name, QuadMesh(), mat);
    }

    public static GameObject Cube(string name, Material mat)
    {
        return Make(name, CubeMesh(), mat);
    }

    public static GameObject Mesh(string name, Mesh mesh, Material mat)
    {
        return Make(name, mesh, mat);
    }

    public static Mesh SharkSilhouetteMesh()
    {
        // 侧视鲨鱼剪影（朝 +X），单位约 1 宽
        var outline = new[]
        {
            new Vector2(-0.48f, 0.02f),
            new Vector2(-0.42f, 0.10f),
            new Vector2(-0.28f, 0.14f),
            new Vector2(-0.05f, 0.16f),
            new Vector2(0.12f, 0.22f), // 背鳍尖
            new Vector2(0.08f, 0.14f),
            new Vector2(0.28f, 0.12f),
            new Vector2(0.42f, 0.10f),
            new Vector2(0.50f, 0.20f), // 上尾
            new Vector2(0.44f, 0.02f),
            new Vector2(0.50f, -0.14f), // 下尾
            new Vector2(0.36f, -0.06f),
            new Vector2(0.10f, -0.10f),
            new Vector2(-0.05f, -0.18f), // 胸鳍
            new Vector2(-0.02f, -0.08f),
            new Vector2(-0.22f, -0.08f),
            new Vector2(-0.38f, -0.04f),
            new Vector2(-0.48f, -0.01f),
        };
        return BuildSilhouette("SharkSilhouette", outline);
    }

    public static Mesh FishSilhouetteMesh()
    {
        var outline = new[]
        {
            new Vector2(-0.48f, 0.00f),
            new Vector2(-0.30f, 0.12f),
            new Vector2(-0.05f, 0.16f),
            new Vector2(0.18f, 0.10f),
            new Vector2(0.32f, 0.06f),
            new Vector2(0.48f, 0.14f),
            new Vector2(0.38f, 0.00f),
            new Vector2(0.48f, -0.12f),
            new Vector2(0.30f, -0.05f),
            new Vector2(0.10f, -0.12f),
            new Vector2(-0.15f, -0.14f),
            new Vector2(-0.35f, -0.08f),
        };
        return BuildSilhouette("FishSilhouette", outline);
    }

    static Mesh BuildSilhouette(string name, Vector2[] outline)
    {
        int n = outline.Length;
        var c = Vector2.zero;
        for (int i = 0; i < n; i++) c += outline[i];
        c /= n;

        var verts = new Vector3[n + 1];
        var norms = new Vector3[n + 1];
        verts[0] = new Vector3(c.x, c.y, 0f);
        norms[0] = Vector3.back;
        for (int i = 0; i < n; i++)
        {
            verts[i + 1] = new Vector3(outline[i].x, outline[i].y, 0f);
            norms[i + 1] = Vector3.back;
        }

        var tris = new int[n * 3];
        int t = 0;
        for (int i = 0; i < n; i++)
        {
            int a = i + 1;
            int b = (i + 1) % n + 1;
            tris[t++] = 0;
            tris[t++] = a;
            tris[t++] = b;
        }

        var mesh = new Mesh { name = name };
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    static GameObject Make(string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    public static Mesh QuadMesh()
    {
        if (_quad != null)
        {
            if (_quad.colors == null || _quad.colors.Length != 4)
            {
                _quad.colors = new[]
                {
                    Color.white, Color.white, Color.white, Color.white
                };
            }
            return _quad;
        }
        _quad = new Mesh { name = "SleepBugQuad" };
        _quad.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f)
        };
        _quad.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        _quad.colors = new[]
        {
            Color.white, Color.white, Color.white, Color.white
        };
        _quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        _quad.RecalculateBounds();
        return _quad;
    }

    public static Mesh CubeMesh()
    {
        if (_cube != null) return _cube;
        var p = new[]
        {
            new Vector3(-0.5f, -0.5f, -0.5f),
            new Vector3(0.5f, -0.5f, -0.5f),
            new Vector3(0.5f, 0.5f, -0.5f),
            new Vector3(-0.5f, 0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, 0.5f),
            new Vector3(0.5f, -0.5f, 0.5f),
            new Vector3(0.5f, 0.5f, 0.5f),
            new Vector3(-0.5f, 0.5f, 0.5f)
        };
        _cube = new Mesh { name = "SleepBugCube" };
        _cube.vertices = new[]
        {
            p[0], p[1], p[2], p[3],
            p[5], p[4], p[7], p[6],
            p[4], p[0], p[3], p[7],
            p[1], p[5], p[6], p[2],
            p[3], p[2], p[6], p[7],
            p[4], p[5], p[1], p[0]
        };
        var n = new Vector3[24];
        for (int i = 0; i < 4; i++) n[i] = Vector3.back;
        for (int i = 4; i < 8; i++) n[i] = Vector3.forward;
        for (int i = 8; i < 12; i++) n[i] = Vector3.left;
        for (int i = 12; i < 16; i++) n[i] = Vector3.right;
        for (int i = 16; i < 20; i++) n[i] = Vector3.up;
        for (int i = 20; i < 24; i++) n[i] = Vector3.down;
        _cube.normals = n;
        var tris = new int[36];
        int t = 0;
        for (int f = 0; f < 6; f++)
        {
            int o = f * 4;
            tris[t++] = o;
            tris[t++] = o + 1;
            tris[t++] = o + 2;
            tris[t++] = o;
            tris[t++] = o + 2;
            tris[t++] = o + 3;
        }
        _cube.triangles = tris;
        _cube.RecalculateBounds();
        return _cube;
    }

    /// <summary>单位球（直径 1）。微信裁 Physics 后勿用 CreatePrimitive。</summary>
    public static Mesh SphereMesh(int lon = 24, int lat = 16)
    {
        if (_sphere != null) return _sphere;
        lon = Mathf.Max(3, lon);
        lat = Mathf.Max(2, lat);
        int vCount = (lat + 1) * (lon + 1);
        var verts = new Vector3[vCount];
        var norms = new Vector3[vCount];
        var uvs = new Vector2[vCount];
        int vi = 0;
        for (int y = 0; y <= lat; y++)
        {
            float v = (float)y / lat;
            float phi = v * Mathf.PI;
            float sy = Mathf.Cos(phi);
            float sr = Mathf.Sin(phi);
            for (int x = 0; x <= lon; x++)
            {
                float u = (float)x / lon;
                float theta = u * Mathf.PI * 2f;
                var nrm = new Vector3(Mathf.Cos(theta) * sr, sy, Mathf.Sin(theta) * sr);
                verts[vi] = nrm * 0.5f;
                norms[vi] = nrm;
                uvs[vi] = new Vector2(u, 1f - v);
                vi++;
            }
        }

        var tris = new int[lat * lon * 6];
        int ti = 0;
        for (int y = 0; y < lat; y++)
        {
            for (int x = 0; x < lon; x++)
            {
                int i0 = y * (lon + 1) + x;
                int i1 = i0 + 1;
                int i2 = i0 + (lon + 1);
                int i3 = i2 + 1;
                tris[ti++] = i0;
                tris[ti++] = i2;
                tris[ti++] = i1;
                tris[ti++] = i1;
                tris[ti++] = i2;
                tris[ti++] = i3;
            }
        }

        _sphere = new Mesh { name = "SleepBugSphere" };
        _sphere.vertices = verts;
        _sphere.normals = norms;
        _sphere.uv = uvs;
        _sphere.triangles = tris;
        _sphere.RecalculateBounds();
        return _sphere;
    }

    /// <summary>单位圆柱：轴沿 +Y，高 1、直径 1。勿用 CreatePrimitive。</summary>
    public static Mesh CylinderMesh(int sides = 24)
    {
        if (_cylinder != null) return _cylinder;
        sides = Mathf.Max(3, sides);
        // 侧壁 + 顶底盖
        int ring = sides + 1;
        var verts = new List<Vector3>(ring * 2 + sides * 2);
        var norms = new List<Vector3>(verts.Capacity);
        var uvs = new List<Vector2>(verts.Capacity);
        var tris = new List<int>();

        for (int i = 0; i <= sides; i++)
        {
            float u = (float)i / sides;
            float a = u * Mathf.PI * 2f;
            float x = Mathf.Cos(a) * 0.5f;
            float z = Mathf.Sin(a) * 0.5f;
            var n = new Vector3(x, 0f, z).normalized;
            verts.Add(new Vector3(x, -0.5f, z));
            norms.Add(n);
            uvs.Add(new Vector2(u, 0f));
            verts.Add(new Vector3(x, 0.5f, z));
            norms.Add(n);
            uvs.Add(new Vector2(u, 1f));
        }
        for (int i = 0; i < sides; i++)
        {
            int i0 = i * 2;
            int i1 = i0 + 1;
            int i2 = i0 + 2;
            int i3 = i0 + 3;
            tris.Add(i0); tris.Add(i1); tris.Add(i2);
            tris.Add(i2); tris.Add(i1); tris.Add(i3);
        }

        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, 0.5f, 0f));
        norms.Add(Vector3.up);
        uvs.Add(new Vector2(0.5f, 0.5f));
        int topStart = verts.Count;
        for (int i = 0; i < sides; i++)
        {
            float a = (float)i / sides * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f, Mathf.Sin(a) * 0.5f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
        }
        for (int i = 0; i < sides; i++)
        {
            tris.Add(topCenter);
            tris.Add(topStart + i);
            tris.Add(topStart + (i + 1) % sides);
        }

        int botCenter = verts.Count;
        verts.Add(new Vector3(0f, -0.5f, 0f));
        norms.Add(Vector3.down);
        uvs.Add(new Vector2(0.5f, 0.5f));
        int botStart = verts.Count;
        for (int i = 0; i < sides; i++)
        {
            float a = (float)i / sides * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            norms.Add(Vector3.down);
            uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
        }
        for (int i = 0; i < sides; i++)
        {
            tris.Add(botCenter);
            tris.Add(botStart + (i + 1) % sides);
            tris.Add(botStart + i);
        }

        _cylinder = new Mesh { name = "SleepBugCylinder" };
        _cylinder.SetVertices(verts);
        _cylinder.SetNormals(norms);
        _cylinder.SetUVs(0, uvs);
        _cylinder.SetTriangles(tris, 0);
        _cylinder.RecalculateBounds();
        return _cylinder;
    }
}
