// Generates Assets/Scenes/Circuit.unity (road mesh, props from Assets/TrackLibrary, checkpoints, spawns, HUD...).
// NOT part of the game: it lives in /Tools and is only copied into a project's Assets/Editor to be run in batch mode:
//   Unity -batchmode -nographics -projectPath <copy> -executeMethod CircuitSceneBuilder.Build -quit
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

public static class CircuitSceneBuilder
{
    const string Models = "Assets/TrackLibrary/Models/";
    const string ScenePath = "Assets/Scenes/Circuit.unity";
    const string OutDir = "Assets/Circuit";
    const string MatDir = "Assets/Circuit/Materials";

    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string CheckpointPrefabPath = "Assets/Prefabs/Checkpoint.prefab";
    const string CameraPrefabPath = "Assets/Prefabs/playableSceneCamera.prefab";
    const string HudPrefabPath = "Assets/Menu/Prefabs/RaceHUD.prefab";
    const string ScoreboardPrefabPath = "Assets/Menu/Prefabs/Scoreboard.prefab";

    const float H = 14f;           // asphalt half width (28 m wide: room for 13 cars)
    const float KerbW = 1.6f;
    const float ShoulderW = 10f;
    const float GroundY = -0.05f;   // ground almost level with the road: nothing to launch the cars
    const float Step = 2.5f;
    const float XZScale = 2.6f;    // fast cars (up to 400 km/h) -> big, open corners
    const float YScale = 1.6f;
    const float OuterEdge = H + KerbW;
    const float CheckpointSpacing = 200f;
    const int GridSlots = 13;

    // Completely flat (y = 0): the wheel-collider physics behave much better without slopes. Index 1 = start/finish line.
    static readonly Vector3[] Ctrl =
    {
        new Vector3(0, 0, -150),
        new Vector3(0, 0, 50),
        new Vector3(0, 0, 260),
        new Vector3(50, 0, 360),
        new Vector3(150, 0, 400),
        new Vector3(260, 0, 380),
        new Vector3(330, 0, 320),
        new Vector3(300, 0, 240),
        new Vector3(200, 0, 200),
        new Vector3(110, 0, 150),
        new Vector3(120, 0, 70),
        new Vector3(210, 0, 30),
        new Vector3(300, 0, 60),
        new Vector3(390, 0, 20),
        new Vector3(450, 0, -60),
        new Vector3(430, 0, -180),
        new Vector3(350, 0, -250),
        new Vector3(260, 0, -230),
        new Vector3(220, 0, -290),
        new Vector3(220, 0, -360),
        new Vector3(140, 0, -410),
        new Vector3(30, 0, -400),
        new Vector3(-60, 0, -340),
        new Vector3(-50, 0, -230),
    };

    static Vector3[] P, F, R, U;
    static float[] Curv, SCurv;
    static int N;
    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    static Transform PropsRoot;
    static int propCount;
    static Random rnd;

    // =====================================================================================
    public static void Build()
    {
        rnd = new Random(1337);
        propCount = 0;
        EnsureFolder("Assets", "Circuit");
        EnsureFolder(OutDir, "Materials");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        MakeMaterials();
        SampleTrack();

        // ---- circuit
        Transform grpCircuit = new GameObject("Grp_Circuit").transform;
        GameObject road = BuildRoad();
        road.transform.SetParent(grpCircuit, false);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(grpCircuit, false);
        ground.transform.position = new Vector3(520, GroundY - 0.02f, 0);
        ground.transform.localScale = new Vector3(600, 1, 600); // 6 km x 6 km
        ground.GetComponent<MeshRenderer>().sharedMaterial = Mats["grass"];

        // ---- props from the TrackLibrary
        PropsRoot = new GameObject("Grp_Environment").transform;
        BuildStartArea();
        BuildCorners();
        BuildScenery();

        // ---- gameplay objects (existing project components)
        List<Transform> spawns = BuildSpawns();
        BuildCheckpoints();
        BuildCircuitManager(spawns);
        BuildCamera();
        BuildUi();
        BuildLighting();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("CircuitSceneBuilder: OK. " + N + " samples, ~" + Mathf.RoundToInt(N * Step) + " m, " + propCount + " props -> " + ScenePath);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    // =====================================================================================
    // Materials
    // =====================================================================================
    static void MakeMaterials()
    {
        Mats.Clear();
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        AddMat("asphalt", sh, new Color(0.20f, 0.21f, 0.23f), 0.25f);
        AddMat("white", sh, new Color(0.93f, 0.93f, 0.93f), 0.2f);
        AddMat("red", sh, new Color(0.85f, 0.14f, 0.16f), 0.2f);
        AddMat("concrete", sh, new Color(0.46f, 0.46f, 0.44f), 0.1f);
        AddMat("grass", sh, new Color(0.10f, 0.26f, 0.09f), 0.0f);
    }

    static void AddMat(string name, Shader sh, Color c, float smooth)
    {
        string path = MatDir + "/Circuit_" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        Mats[name] = m;
    }

    // =====================================================================================
    // Spline sampling (closed centripetal Catmull-Rom, resampled every Step metres)
    // =====================================================================================
    static float Tj(float t, Vector3 a, Vector3 b) { return t + Mathf.Pow(Mathf.Max((b - a).magnitude, 1e-4f), 0.5f); }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t0 = 0f, t1 = Tj(t0, p0, p1), t2 = Tj(t1, p1, p2), t3 = Tj(t2, p2, p3);
        float u = Mathf.Lerp(t1, t2, t);
        Vector3 A1 = (t1 - u) / (t1 - t0) * p0 + (u - t0) / (t1 - t0) * p1;
        Vector3 A2 = (t2 - u) / (t2 - t1) * p1 + (u - t1) / (t2 - t1) * p2;
        Vector3 A3 = (t3 - u) / (t3 - t2) * p2 + (u - t2) / (t3 - t2) * p3;
        Vector3 B1 = (t2 - u) / (t2 - t0) * A1 + (u - t0) / (t2 - t0) * A2;
        Vector3 B2 = (t3 - u) / (t3 - t1) * A2 + (u - t1) / (t3 - t1) * A3;
        return (t2 - u) / (t2 - t1) * B1 + (u - t1) / (t2 - t1) * B2;
    }

    static void SampleTrack()
    {
        int n = Ctrl.Length;
        Vector3[] c = new Vector3[n];
        for (int i = 0; i < n; i++) c[i] = new Vector3(Ctrl[i].x * XZScale, Ctrl[i].y * YScale, Ctrl[i].z * XZScale);

        const int Sub = 60;
        List<Vector3> dense = new List<Vector3>();
        for (int i = 0; i < n; i++)
            for (int k = 0; k < Sub; k++)
                dense.Add(CatmullRom(c[(i - 1 + n) % n], c[i], c[(i + 1) % n], c[(i + 2) % n], k / (float)Sub));

        List<Vector3> res = new List<Vector3>();
        float carry = 0f;
        res.Add(dense[0]);
        for (int j = 0; j < dense.Count; j++)
        {
            Vector3 a = dense[j], b = dense[(j + 1) % dense.Count];
            float len = Vector3.Distance(a, b);
            if (len < 1e-5f) continue;
            float pos = 0f;
            while (len - pos + carry >= Step)
            {
                pos += Step - carry;
                carry = 0f;
                res.Add(Vector3.Lerp(a, b, pos / len));
            }
            carry += len - pos;
        }
        if (Vector3.Distance(res[res.Count - 1], res[0]) < Step * 0.5f) res.RemoveAt(res.Count - 1);

        // index 0 = start/finish line (control point 1)
        Vector3 startPt = c[1];
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < res.Count; i++)
        {
            float d = (new Vector2(res[i].x, res[i].z) - new Vector2(startPt.x, startPt.z)).sqrMagnitude;
            if (d < bd) { bd = d; best = i; }
        }
        N = res.Count;
        P = new Vector3[N];
        for (int i = 0; i < N; i++) P[i] = res[(i + best) % N];

        F = new Vector3[N];
        for (int i = 0; i < N; i++) F[i] = (P[(i + 1) % N] - P[(i - 1 + N) % N]).normalized;

        float[] sc = new float[N];
        for (int i = 0; i < N; i++)
        {
            Vector3 a = Flat(F[(i - 1 + N) % N]), b = Flat(F[(i + 1) % N]);
            sc[i] = Vector3.SignedAngle(a, b, Vector3.up) * Mathf.Deg2Rad / (2f * Step); // + = right turn
        }
        SCurv = Smooth(sc, 4);
        Curv = new float[N];
        for (int i = 0; i < N; i++) Curv[i] = Mathf.Abs(SCurv[i]);

        float[] bank = new float[N];
        // flat road: no banking (bank stays 0)
        bank = Smooth(bank, 8);

        R = new Vector3[N];
        U = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            Vector3 flatRight = Vector3.Cross(Vector3.up, Flat(F[i])).normalized;
            R[i] = (Quaternion.AngleAxis(bank[i], F[i]) * flatRight).normalized;
            U[i] = Vector3.Cross(F[i], R[i]).normalized;
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

    static float[] Smooth(float[] a, int w)
    {
        int n = a.Length;
        float[] o = new float[n];
        for (int i = 0; i < n; i++)
        {
            float s = 0f;
            for (int k = -w; k <= w; k++) s += a[((i + k) % n + n) % n];
            o[i] = s / (2 * w + 1);
        }
        return o;
    }

    static int Wrap(int i) { return ((i % N) + N) % N; }
    // nearest sample to "meters" from the start whose surroundings (+-60 m) are straight
    static int StraightNear(float meters)
    {
        int c = IdxAt(meters);
        for (int d = 0; d < N / 2; d++)
            foreach (int sgn in new[] { 1, -1 })
            {
                int i = Wrap(c + sgn * d);
                bool ok = true;
                for (int k = -24; k <= 24; k += 6)
                    if (Curv[Wrap(i + k)] > 1f / 1200f) { ok = false; break; }
                if (ok) return i;
            }
        return c;
    }

    static int IdxAt(float meters) { return Wrap(Mathf.RoundToInt(meters / Step)); }

    // =====================================================================================
    // Road mesh
    // =====================================================================================
    struct Pt { public float x, dy; public bool ground; public Pt(float x, float dy, bool g = false) { this.x = x; this.dy = dy; ground = g; } }
    const int M_ASPHALT = 0, M_WHITE = 1, M_RED = 2, M_CONCRETE = 3, M_GRASS = 4;

    static GameObject BuildRoad()
    {
        float SE = H + KerbW + ShoulderW;
        Pt[] prof =
        {
            new Pt(-SE, GroundY, true), new Pt(-SE, 0f), new Pt(-(H + KerbW), 0f), new Pt(-(H + KerbW), 0f),
            new Pt(-(H + 0.5f), 0f), new Pt(-H, 0f), new Pt(-H + 0.3f, 0f), new Pt(-0.12f, 0f),
            new Pt(0.12f, 0f), new Pt(H - 0.3f, 0f), new Pt(H, 0f), new Pt(H + 0.5f, 0f),
            new Pt(H + KerbW, 0f), new Pt(H + KerbW, 0f), new Pt(SE, 0f), new Pt(SE, GroundY, true),
        };
        int PL = prof.Length, rows = N + 1;

        List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>();
        List<int>[] tris = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        Vector3[][] rp = new Vector3[rows][];
        for (int k = 0; k < rows; k++)
        {
            int i = k % N;
            rp[k] = new Vector3[PL];
            for (int j = 0; j < PL; j++)
            {
                Pt q = prof[j];
                if (q.ground)
                {
                    float sgn = Mathf.Sign(q.x);
                    Vector3 edge = P[i] + R[i] * (sgn * SE);
                    float sx = Mathf.Max(0.4f, (edge.y - GroundY) * 1.3f);
                    Vector3 v = P[i] + R[i] * (sgn * (SE + sx));
                    v.y = GroundY;
                    rp[k][j] = v;
                }
                else rp[k][j] = P[i] + R[i] * q.x + U[i] * q.dy;
            }
        }

        for (int k = 0; k < rows - 1; k++)
            for (int j = 0; j < PL - 1; j++)
            {
                int m = SegMat(j, k);
                Vector3 a = rp[k][j], b = rp[k][j + 1], c = rp[k + 1][j + 1], d = rp[k + 1][j];
                if ((a - b).sqrMagnitude < 1e-8f && (d - c).sqrMagnitude < 1e-8f) continue; // flat kerb step: nothing to draw
                Vector3 nrm = Vector3.Cross(d - a, c - a);
                if (nrm.sqrMagnitude < 1e-10f) nrm = Vector3.Cross(d - a, b - a);
                nrm.Normalize();
                int bi = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                for (int q = 0; q < 4; q++) norms.Add(nrm);
                tris[m].Add(bi); tris[m].Add(bi + 3); tris[m].Add(bi + 2);
                tris[m].Add(bi); tris[m].Add(bi + 2); tris[m].Add(bi + 1);
            }

        Mesh mesh = new Mesh { name = "CircuitRoad" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.subMeshCount = 5;
        for (int s = 0; s < 5; s++) mesh.SetTriangles(tris[s], s);
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(OutDir + "/CircuitRoad.asset");
        AssetDatabase.CreateAsset(mesh, OutDir + "/CircuitRoad.asset");

        GameObject go = new GameObject("Road");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Mats["asphalt"], Mats["white"], Mats["red"], Mats["concrete"], Mats["grass"] };
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    static int SegMat(int j, int k)
    {
        bool alt = (k % 2 == 0);
        switch (j)
        {
            case 0: case 1: case 13: case 14: return M_GRASS;
            case 2: case 12: return M_CONCRETE;
            case 3: case 4: case 10: case 11: return alt ? M_RED : M_WHITE;
            case 5: case 9: return M_WHITE;
            case 7: return alt ? M_WHITE : M_ASPHALT;
            default: return M_ASPHALT;
        }
    }

    // =====================================================================================
    // Prop helpers
    // =====================================================================================
    enum Col { None, Box }

    static GameObject Spawn(string cat, string name, Vector3 pos, Quaternion rot, Vector3? scale = null, Col col = Col.None, float mass = 0f, Transform parent = null)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + cat + "/" + name + ".fbx");
        if (prefab == null) { Debug.LogWarning("Missing model: " + cat + "/" + name); return null; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent != null ? parent : PropsRoot, false);
        // The TrackLibrary FBX files come into Unity turned by 180 degrees (their +Y arrives as -Z and X is flipped):
        // compensate here so "forward" / "front" of every prop matches the rotation we ask for.
        go.transform.SetPositionAndRotation(pos, rot * LibFix);
        if (scale.HasValue) go.transform.localScale = scale.Value;

        // Static collision only (never a Rigidbody: a dynamic prop would throw the car into the air).
        if (col == Col.Box)
        {
            MeshFilter mf = go.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>();
                Bounds bb = mf.sharedMesh.bounds;
                Vector3 size = bb.size;
                float bottom = bb.center.y - size.y / 2f;
                float need = 1.3f / Mathf.Max(0.01f, mf.transform.lossyScale.y);   // at least 1.3 m high in the world
                if (size.y < need) size.y = need;
                bc.size = size;
                bc.center = new Vector3(bb.center.x, bottom + size.y / 2f, bb.center.z);
            }
        }
        foreach (Transform t in go.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        propCount++;
        return go;
    }

    static readonly Quaternion LibFix = Quaternion.Euler(0f, 180f, 0f);

    static Vector3 At(int i, float d) { return P[Wrap(i)] + R[Wrap(i)] * d; }
    static Quaternion Along(int i) { return Quaternion.LookRotation(Flat(F[Wrap(i)]), Vector3.up); }
    static Quaternion FacingTrack(int i, int side) { return Quaternion.LookRotation(R[Wrap(i)] * side, Vector3.up); }
    static float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

    static void AlignToSurface(GameObject go, int idx)
    {
        idx = Wrap(idx);
        Vector3 pos = go.transform.position;
        go.transform.rotation = Quaternion.LookRotation(F[idx], U[idx]) * LibFix;
        go.transform.position = new Vector3(pos.x, P[idx].y + (R[idx] * Vector3.Dot(pos - P[idx], R[idx])).y, pos.z);
    }

    static void GridPose(int slot, out Vector3 pos, out Quaternion rot)
    {
        int row = slot / 2;
        int side = (slot % 2 == 0) ? -1 : 1;
        float behind = 10f + row * 12f + (side > 0 ? 6f : 0f);
        int idx = Wrap(-Mathf.RoundToInt(behind / Step));
        pos = P[idx] + R[idx] * (side * 6.5f) + U[idx] * 1.0f;
        rot = Quaternion.LookRotation(F[idx], U[idx]);
    }

    static void AddGantryColliders(Vector3 pos, Quaternion rot, float widthScale)
    {
        GameObject root = new GameObject("GantryColliders");
        root.transform.SetParent(PropsRoot, false);
        root.transform.SetPositionAndRotation(pos, rot);
        foreach (float sx in new[] { -6.8f * widthScale, 6.8f * widthScale })
        {
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(sx, 3.2f, 0f);
            bc.size = new Vector3(0.9f * widthScale, 6.4f, 0.9f);
        }
    }

    // =====================================================================================
    // Start area / pit complex
    // =====================================================================================
    static void BuildStartArea()
    {
        Vector3 wide = new Vector3(2.5f, 1f, 1f);
        Spawn("Structures", "gantry_start_finish", At(0, 0), Along(0), wide);
        AddGantryColliders(At(0, 0), Along(0), 2.5f);
        GameObject chk = Spawn("Decals", "decal_finish_line_checker", At(0, 0) + Vector3.up * 0.01f, Along(0), new Vector3(2.9f, 1f, 1f));
        if (chk != null) AlignToSurface(chk, 0);

        for (int s = 0; s < GridSlots; s++)
        {
            Vector3 pos; Quaternion rot;
            GridPose(s, out pos, out rot);
            int idx = Wrap(-Mathf.RoundToInt((10f + (s / 2) * 12f + ((s % 2 == 1) ? 6f : 0f)) / Step));
            GameObject g = Spawn("Decals", "decal_grid_slot", pos - rot * Vector3.forward * 1.8f - Vector3.up * 1.0f, rot);
            if (g != null) AlignToSurface(g, idx);
        }

        // sector gantries + arch
        foreach (float m in new[] { 1500f, 3200f })
        {
            int i = StraightNear(m);
            Spawn("Structures", m < 2000f ? "gantry_checkpoint_cyan" : "gantry_sponsor_blue", At(i, 0), Along(i), wide);
            AddGantryColliders(At(i, 0), Along(i), 2.5f);
        }
        int archIdx = StraightNear(4600f);
        Spawn("Structures", "arch_inflatable_red_white", At(archIdx, 0), Along(archIdx), Vector3.one * 3.4f);

        // pit complex (right side of the main straight)
        for (int k = 0; k < 8; k++)
        {
            int i = IdxAt(-230 + k * 20f);
            Spawn("Structures", "building_pit_garage", At(i, OuterEdge + 6.5f), FacingTrack(i, 1), null, Col.Box);
        }
        Spawn("Structures", "building_control_tower", At(IdxAt(22), OuterEdge + 7f), FacingTrack(IdxAt(22), 1), Vector3.one * 1.3f, Col.Box);
        Spawn("Structures", "podium_winners", At(IdxAt(55), OuterEdge + 8f), FacingTrack(IdxAt(55), 1), Vector3.one * 1.5f, Col.Box);
        Spawn("Structures", "trophy_cup", At(IdxAt(55), OuterEdge + 8f) + Vector3.up * 1.5f, FacingTrack(IdxAt(55), 1), Vector3.one * 2f);
        for (int k = 0; k < 6; k++)
        {
            int i = IdxAt(75 + k * 24f);
            Spawn("Structures", "tent_sponsor", At(i, OuterEdge + 6.5f), FacingTrack(i, 1), Vector3.one * 1.6f);
        }

        // grandstands (left side)
        for (int k = 0; k < 7; k++)
        {
            int i = IdxAt(-130 + k * 36f);
            Spawn("Structures", "grandstand_6_rows", At(i, -(OuterEdge + 1.0f)), FacingTrack(i, -1), Vector3.one * 1.2f, Col.Box);
        }

        // light towers, billboards, flags
        for (int side = -1; side <= 1; side += 2)
            for (int m = -3; m <= 4; m++)
            {
                int i = IdxAt(m * 70f + 10f);
                Spawn("Structures", "light_tower_12", At(i, side * (OuterEdge + 9f)), Quaternion.identity);
            }
        foreach (float bm in new[] { -520f, -380f, 220f, 340f, 480f, 620f })
        {
            int i = IdxAt(bm);
            Spawn("Signs", "sign_billboard_large", At(i, -(OuterEdge + 8f)), FacingTrack(i, -1), Vector3.one * 1.6f, Col.Box);
        }
        string[] flags = { "flag_red", "flag_yellow", "flag_green", "flag_blue", "flag_checker", "flag_white", "flag_checker", "flag_black" };
        for (int k = 0; k < 20; k++)
        {
            int i = IdxAt(-110 + k * 14f);
            Spawn("Flags", flags[k % flags.Length], At(i, -(OuterEdge + 2.5f)), Along(i));
        }

        // pit walls both sides of the main straight
        int a0 = Wrap(-Mathf.RoundToInt(230f / Step));
        int count = Mathf.RoundToInt(420f / Step / 2f);
        for (int c = 0; c < count; c++)
        {
            int i = Wrap(a0 + c * 2);
            Spawn("Barriers", "barrier_concrete_wall_painted_4", At(i, -(OuterEdge + 0.4f)), Along(i), new Vector3(1f, 1f, 1.25f), Col.Box);
            Spawn("Barriers", "barrier_concrete_wall_painted_4", At(i, OuterEdge + 0.4f), Along(i), new Vector3(1f, 1f, 1.25f), Col.Box);
        }
    }

    // =====================================================================================
    // Corners
    // =====================================================================================
    static void BuildCorners()
    {
        const float Th = 1f / 260f;
        List<int[]> corners = new List<int[]>();
        int scanStart = IdxAt(100f);
        int cs = -1;
        for (int c = 0; c <= N; c++)
        {
            int i = Wrap(scanStart + c);
            bool hot = c < N && Curv[i] > Th;
            if (hot && cs < 0) cs = c;
            if (!hot && cs >= 0)
            {
                if (c - cs > 6) corners.Add(new[] { Wrap(scanStart + cs), Wrap(scanStart + c) });
                cs = -1;
            }
        }

        int cornerNo = 0;
        foreach (int[] cr in corners)
        {
            cornerNo++;
            int start = cr[0];
            int len = Wrap(cr[1] - start);
            if (len == 0) len = N;
            int mid = Wrap(start + len / 2);
            int outer = SCurv[mid] > 0 ? -1 : 1;
            int inner = -outer;
            bool left = SCurv[mid] < 0;

            for (int k = -4; k < len + 6; k += 2)
            {
                int i = Wrap(start + k);
                float off = outer * (OuterEdge + 6.5f);
                if (((k / 2) & 1) == 0)
                    Spawn("Barriers", "tire_wall_5", At(i, off), Along(i), new Vector3(1f, 1f, 1.1f), Col.Box);
                else
                    Spawn("Barriers", "barrier_armco_4", At(i, off + outer * 0.6f), Along(i) * (outer > 0 ? Quaternion.Euler(0, 180, 0) : Quaternion.identity), new Vector3(1f, 1f, 1.25f), Col.Box);
            }

            for (int k = 0; k < len; k += 5)
            {
                int i = Wrap(start + k);
                Spawn("Signs", left ? "sign_chevron_arrow_left" : "sign_chevron_arrow", At(i, outer * (OuterEdge + 8.5f)), Along(i), Vector3.one * 1.5f);
            }

            for (int k = 0; k < len; k += 8)
            {
                int i = Wrap(start + k);
                Vector3 p = At(i, outer * (H + KerbW + 5.0f));
                GameObject g = Spawn("Ground", "ground_gravel_trap_20", new Vector3(p.x, P[i].y + 0.01f, p.z), Along(i), new Vector3(0.4f, 1f, 1f));
                if (g != null) AlignToSurface(g, i);
            }

            for (int k = -3; k <= 3; k += 2)
            {
                int i = Wrap(mid + k * 2);
                Spawn("Plots", "cone_traffic", At(i, inner * (OuterEdge + 0.8f)) + Vector3.up * 0.1f, Along(i), Vector3.one * 1.3f);
            }

            string[] bm = { "sign_brake_marker_3", "sign_brake_marker_2", "sign_brake_marker_1" };
            for (int b = 0; b < 3; b++)
            {
                int i = Wrap(start - Mathf.RoundToInt((300f - 100f * b) / Step));
                Spawn("Signs", bm[b], At(i, OuterEdge + 3.5f), Along(i), Vector3.one * 2.4f);
                Spawn("Signs", bm[b], At(i, -(OuterEdge + 3.5f)), Along(i), Vector3.one * 2.4f);
            }
            if (cornerNo % 2 == 0)
                Spawn("Signs", "sign_billboard_large", At(mid, inner * (OuterEdge + 8f)), FacingTrack(mid, inner), Vector3.one * 1.6f, Col.Box);
        }
        Debug.Log("CircuitSceneBuilder: " + corners.Count + " corners.");
    }

    // =====================================================================================
    // Scenery
    // =====================================================================================
    static void BuildScenery()
    {
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        foreach (Vector3 p in P)
        {
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
            minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
        }
        minX -= 400; maxX += 400; minZ -= 400; maxZ += 400;

        string[] types = { "Nature/tree_pine", "Nature/tree_pine", "Nature/tree_pine", "Nature/tree_round", "Nature/tree_round", "Nature/tree_autumn", "Nature/bush", "Nature/rock_small", "Nature/rock_big", "Nature/hay_roll" };
        int placed = 0;
        for (int attempt = 0; attempt < 9000 && placed < 1300; attempt++)
        {
            float x = Rand(minX, maxX), z = Rand(minZ, maxZ);
            float minD = float.MaxValue;
            for (int i = 0; i < N; i += 3)
            {
                float dx = P[i].x - x, dz = P[i].z - z;
                float d = dx * dx + dz * dz;
                if (d < minD) minD = d;
            }
            minD = Mathf.Sqrt(minD);
            if (minD < 100f) continue;
            if (minD > 260f && rnd.NextDouble() < 0.6) continue;
            string[] parts = types[rnd.Next(types.Length)].Split('/');
            float s = Rand(0.9f, 2.0f);
            if (parts[1].StartsWith("rock")) s *= Rand(1.0f, 2.4f);
            Spawn(parts[0], parts[1], new Vector3(x, GroundY, z), Quaternion.Euler(0, Rand(0, 360), 0), Vector3.one * s);
            placed++;
        }
    }

    // =====================================================================================
    // Gameplay: spawns, checkpoints, circuit manager, camera, UI, light
    // =====================================================================================
    static List<Transform> BuildSpawns()
    {
        Transform root = new GameObject("Spawns").transform;
        List<Transform> list = new List<Transform>();
        for (int i = 0; i < GridSlots; i++)
        {
            Vector3 pos; Quaternion rot;
            GridPose(i, out pos, out rot);
            GameObject go = new GameObject("spawn" + (i + 1));
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, rot);
            list.Add(go.transform);
        }
        return list;
    }

    static void BuildCheckpoints()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefabPath);
        if (prefab == null) { Debug.LogError("Checkpoint prefab missing: " + CheckpointPrefabPath); return; }

        Transform root = new GameObject("Grp_Checkpoints").transform;
        int count = Mathf.Max(8, Mathf.RoundToInt(N * Step / CheckpointSpacing));
        List<Checkpoint> cps = new List<Checkpoint>();
        for (int k = 0; k < count; k++)
        {
            int i = Wrap(Mathf.RoundToInt((float)k * N / count));
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Checkpoint (" + k + ")";
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(P[i], Quaternion.LookRotation(F[i], U[i]));
            // collider is 1 x 8.7 x 1 : stretch it across the road (x) and make it 6 m deep (z)
            go.transform.localScale = new Vector3(2f * (H + KerbW) + 6f, 1.6f, 6f);
            cps.Add(go.GetComponent<Checkpoint>());
        }
        for (int k = 0; k < cps.Count; k++)
        {
            SerializedObject so = new SerializedObject(cps[k]);
            so.FindProperty("<Id>k__BackingField").longValue = k;
            so.FindProperty("<NextCheckpoint>k__BackingField").objectReferenceValue = k + 1 < cps.Count ? cps[k + 1] : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Debug.Log("CircuitSceneBuilder: " + cps.Count + " checkpoints.");
    }

    static void BuildCircuitManager(List<Transform> spawns)
    {
        GameObject go = new GameObject("CircuitManager");
        CircuitManager cm = go.AddComponent<CircuitManager>();
        SerializedObject so = new SerializedObject(cm);
        SerializedProperty sp = so.FindProperty("spawns");
        sp.arraySize = spawns.Count;
        for (int i = 0; i < spawns.Count; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];

        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab == null) Debug.LogError("Player prefab missing: " + PlayerPrefabPath);
        else so.FindProperty("carPrefab").objectReferenceValue = playerPrefab.GetComponent<Unity.Netcode.NetworkObject>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildCamera()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
        if (prefab == null) { Debug.LogError("Camera prefab missing: " + CameraPrefabPath); return; }
        GameObject cam = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        // looks at the starting grid until the player's car takes over (CameraManager.SetViewPoint)
        cam.transform.position = P[Wrap(-14)] + Vector3.up * 14f + R[Wrap(-14)] * 34f;
        cam.transform.LookAt(P[Wrap(-14)] + Vector3.up * 1.5f);
        Camera c = cam.GetComponent<Camera>();
        if (c != null) { c.farClipPlane = 3500f; cam.tag = "MainCamera"; }
    }

    static void BuildUi()
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
        GameObject sbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ScoreboardPrefabPath);
        GameObject hud = hudPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab) : null;
        GameObject sb = sbPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(sbPrefab) : null;
        if (hud == null) Debug.LogError("RaceHUD prefab missing");
        if (sb == null) Debug.LogError("Scoreboard prefab missing");

        if (hud != null && sb != null)
        {
            RaceHUD rh = hud.GetComponentInChildren<RaceHUD>(true);
            Scoreboard sc = sb.GetComponentInChildren<Scoreboard>(true);
            if (rh != null)
            {
                SerializedObject so = new SerializedObject(rh);
                so.FindProperty("scoreboard").objectReferenceValue = sc;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        if (sb != null) sb.SetActive(false); // shown by the RaceHUD when the race ends
    }

    static void BuildLighting()
    {
        GameObject sunGo = new GameObject("Directional Light");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.00035f;
        RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.75f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.6f, 0.6f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.35f, 0.28f);
    }

    static void AddToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene s in scenes) if (s.path == path) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
