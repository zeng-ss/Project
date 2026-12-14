#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using CasualGame.CoffeeAway;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 美术工具：
/// 3 · 生成 2×6 咖啡托盘（12 个杯位）：把 StandardHolder 的托盘网格按“排”切片重排成 6 排，
///     不是把 4 排拉长，所以孔位数量、间距、圆角都不变形。
/// 4 · 用托盘替换 ExpandableHolder 的竞品模型。
/// 6 · 把星星杯 PF_StarCup 注册进场景 CoffeePool 的第 19 项（SpawnFactory.STAR_CUP_IDX）。
/// </summary>
public static class CoffeeTrayTool
{
    private const string StandardHolderPrefab = "Assets/RawAsset/Prefab/Holder/StandardHolder.prefab";
    private const string ExpandableHolderPrefab = "Assets/RawAsset/Prefab/Holder/ExpandableHolder.prefab";
    private const string TrayPrefab = "Assets/RawAsset/Prefab/Holder/PF_CoffeeTray2x6.prefab";
    private const string StarCupPrefab = "Assets/RawAsset/Prefab/Coffee/PF_StarCup.prefab";
    private const string MeshDir = "Assets/Mesh/CupMesh/Generated";
    private const float CarDepthSpacing = 2.75f;
    private const int Rows = 6;

    private static readonly string[] TrayParts =
    {
        "Tray_00_B", "Tray_01_B", "Tray_02_B", "Tray_03_B", "Tray_04_B"
    };

    // ---------------------------------------------------------------- 3

    [MenuItem("Tools/Coffee/3 · 生成 2×6 咖啡托盘预制体（12 个杯位）")]
    public static void BuildTray()
    {
        // 从标准容器的 prefab contents 里拼：只保留托盘本体，其余部件删掉
        GameObject contents = PrefabUtility.LoadPrefabContents(StandardHolderPrefab);
        try
        {
            Transform trayB = contents.transform.Find("Tray_B");
            Transform probe = trayB != null ? trayB.Find(TrayParts[3]) : null;
            var probeFilter = probe != null ? probe.GetComponent<MeshFilter>() : null;
            if (probeFilter == null || probeFilter.sharedMesh == null)
            {
                Debug.LogError("[CoffeeTray] 找不到 Tray_B 网格");
                return;
            }

            float depth = probeFilter.sharedMesh.bounds.size.z;
            int baseRows = Mathf.Max(2, Mathf.RoundToInt(depth / CarDepthSpacing));

            // 6 排 = 头 + 中间两排循环 + 尾：0,1,2,1,2,3
            var order = new List<int> { 0 };
            while (order.Count < Rows - 1) order.Add(order.Count % 2 == 1 ? 1 : 2);
            order.Add(baseRows - 1);

            if (!Directory.Exists(MeshDir)) Directory.CreateDirectory(MeshDir);

            // 先取材质，再删原部件
            var mats = new Dictionary<string, Material[]>();
            var shadows = new Dictionary<string, UnityEngine.Rendering.ShadowCastingMode>();
            var sourceMeshes = new Dictionary<string, Mesh>();
            foreach (string partName in TrayParts)
            {
                Transform src = trayB != null ? trayB.Find(partName) : null;
                var mr = src != null ? src.GetComponent<MeshRenderer>() : null;
                var mf = src != null ? src.GetComponent<MeshFilter>() : null;
                mats[partName] = mr != null ? mr.sharedMaterials : new Material[0];
                shadows[partName] = mr != null ? mr.shadowCastingMode : UnityEngine.Rendering.ShadowCastingMode.On;
                if (mf != null && mf.sharedMesh != null) sourceMeshes[partName] = mf.sharedMesh;
            }

            // 孔位中心：托盘内衬（Tray_03_B）的孔壁顶点质心，保证和网格排布无关
            float[] holeCenters = DetectHoleCenters(sourceMeshes[TrayParts[3]], baseRows);
            if (holeCenters == null)
            {
                Debug.LogError("[CoffeeTray] 孔位检测失败，退化为均分");
                holeCenters = new float[baseRows];
                for (int i = 0; i < baseRows; i++) holeCenters[i] = -baseRows * CarDepthSpacing * 0.5f + (i + 0.5f) * CarDepthSpacing;
            }

            // 切排边界：首尾各留半排，中间取相邻孔位中点
            var bounds = new float[baseRows + 1];
            bounds[0] = holeCenters[0] - CarDepthSpacing * 0.5f;
            for (int i = 1; i < baseRows; i++) bounds[i] = (holeCenters[i - 1] + holeCenters[i]) * 0.5f;
            bounds[baseRows] = holeCenters[baseRows - 1] + CarDepthSpacing * 0.5f;

            // 目标中心：6 排居中，间距 = 2.75（和容器格子一致）
            var dstCenters = new float[Rows];
            for (int i = 0; i < Rows; i++) dstCenters[i] = -Rows * CarDepthSpacing * 0.5f + (i + 0.5f) * CarDepthSpacing;

            // 清空根节点：只留一个 Transform（避免托盘预制体带上 Holder / Collider）
            // 注意要先拍快照：边遍历边 Destroy 会漏掉一半子物体
            var oldChildren = new List<GameObject>();
            foreach (Transform child in contents.transform) oldChildren.Add(child.gameObject);
            foreach (GameObject oldChild in oldChildren) Object.DestroyImmediate(oldChild);

            foreach (var c in contents.GetComponents<Component>())
            {
                if (!(c is Transform)) Object.DestroyImmediate(c);
            }

            contents.name = "PF_CoffeeTray2x6";

            foreach (string partName in TrayParts)
            {
                if (!sourceMeshes.TryGetValue(partName, out Mesh sourceMesh) || sourceMesh == null) continue;

                // 所有部件用同一套切排边界 + 孔位对齐偏移
                Mesh sliced = SliceMeshToRows(sourceMesh, bounds, order, holeCenters, dstCenters);
                if (sliced == null) continue;

                sliced.name = $"{partName}_2x6";
                string meshPath = $"{MeshDir}/{sliced.name}.asset";

                Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existing != null)
                {
                    // 覆盖已有资产的内容，保持引用不断
                    existing.Clear();
                    existing.SetVertices(sliced.vertices);
                    existing.SetNormals(sliced.normals);
                    existing.SetUVs(0, sliced.uv);
                    existing.SetTriangles(sliced.triangles, 0);
                    existing.RecalculateBounds();
                    EditorUtility.SetDirty(existing);
                }
                else
                {
                    AssetDatabase.CreateAsset(sliced, meshPath);
                }

                AssetDatabase.SaveAssets();
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    Debug.LogError($"[CoffeeTray] 网格存盘失败：{meshPath}");
                    continue;
                }

                var go = new GameObject(partName);
                go.transform.SetParent(contents.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats[partName];
                r.shadowCastingMode = shadows[partName];
                r.receiveShadows = false;
            }

            string dir = Path.GetDirectoryName(TrayPrefab);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            PrefabUtility.SaveAsPrefabAsset(contents, TrayPrefab);
            Debug.Log($"[CoffeeTray] 已生成 {TrayPrefab}：{Rows} 排 × 2 列 = {Rows * 2} 个杯位（按排切片重排，未拉伸）");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- 4

    [MenuItem("Tools/Coffee/4 · 用托盘替换 ExpandableHolder 的竞品模型")]
    public static void SwapExpandableVisuals()
    {
        var trayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrayPrefab);
        if (trayPrefab == null)
        {
            Debug.LogError($"[CoffeeTray] 先执行 3 生成托盘：{TrayPrefab}");
            return;
        }

        GameObject holder = PrefabUtility.LoadPrefabContents(ExpandableHolderPrefab);
        try
        {
            Transform visuals = holder.transform.Find("Visuals");
            if (visuals == null)
            {
                Debug.LogError("[CoffeeTray] ExpandableHolder 里找不到 Visuals");
                return;
            }

            for (int i = visuals.childCount - 1; i >= 0; i--)
            {
                Transform child = visuals.GetChild(i);
                if (child.name == "CoffeeTray2x6") Object.DestroyImmediate(child.gameObject);
            }

            foreach (Transform child in visuals) child.gameObject.SetActive(false);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(trayPrefab, visuals);
            inst.name = "CoffeeTray2x6";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(holder, ExpandableHolderPrefab);
            Debug.Log("[CoffeeTray] ExpandableHolder 已换成 2×6 咖啡托盘（原竞品模型已隐藏）");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(holder);
        }
    }

    // ---------------------------------------------------------------- 6

    [MenuItem("Tools/Coffee/6 · 把星星杯注册进 CoffeePool（第 19 项）")]
    public static void RegisterStarCupToPool()
    {
        var starPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StarCupPrefab);
        if (starPrefab == null)
        {
            Debug.LogError($"[CoffeeTray] 找不到 {StarCupPrefab}，先跑 Tools/Coffee/5");
            return;
        }

        Transform pool = null;
        foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
        {
            if (t.name == "CoffeePool") { pool = t; break; }
        }

        if (pool == null)
        {
            Debug.LogError("[CoffeeTray] 当前场景里没有 CoffeePool（先打开 MyGame 场景）");
            return;
        }

        var attachPool = pool.GetComponent<AttachParentPrefabPool>();
        if (attachPool == null)
        {
            Debug.LogError("[CoffeeTray] CoffeePool 上没有 AttachParentPrefabPool");
            return;
        }

        var so = new SerializedObject(attachPool);
        var list = so.FindProperty("prefabGameObjectList");
        while (list.arraySize <= SpawnFactory.STAR_CUP_IDX) list.InsertArrayElementAtIndex(list.arraySize);

        var existing = list.GetArrayElementAtIndex(SpawnFactory.STAR_CUP_IDX).objectReferenceValue as GameObject;
        if (existing == null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(starPrefab, pool);
            inst.name = "CoffeeCup_A_Star";
            inst.transform.localPosition = Vector3.zero;
            inst.SetActive(false);
            list.GetArrayElementAtIndex(SpawnFactory.STAR_CUP_IDX).objectReferenceValue = inst;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(pool.gameObject.scene);
        Debug.Log($"[CoffeeTray] 星星杯已注册到 CoffeePool[{SpawnFactory.STAR_CUP_IDX}]（记得保存场景）");
    }

    // ---------------------------------------------------------------- 切片

    /// <summary>把托盘网格按“孔位边界”切开，再按 order 重排成 6 排，每排平移到目标孔位中心。</summary>
    private static Mesh SliceMeshToRows(Mesh src, float[] bounds, List<int> order, float[] srcCenters, float[] dstCenters)
    {
        Vector3[] verts = src.vertices;
        Vector3[] normals = src.normals;
        Vector2[] uvs = src.uv;
        int[] tris = src.triangles;
        if (verts.Length == 0 || tris.Length == 0) return null;

        int rows = bounds.Length - 1;
        var rowPos = new List<Vector3>[rows];
        var rowNrm = new List<Vector3>[rows];
        var rowUv = new List<Vector2>[rows];
        for (int i = 0; i < rows; i++)
        {
            rowPos[i] = new List<Vector3>();
            rowNrm[i] = new List<Vector3>();
            rowUv[i] = new List<Vector2>();
        }

        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            var poly = new List<Vec>
            {
                new Vec(verts[tris[t]], SafeN(normals, tris[t]), SafeUV(uvs, tris[t])),
                new Vec(verts[tris[t + 1]], SafeN(normals, tris[t + 1]), SafeUV(uvs, tris[t + 1])),
                new Vec(verts[tris[t + 2]], SafeN(normals, tris[t + 2]), SafeUV(uvs, tris[t + 2])),
            };

            for (int row = 0; row < rows; row++)
            {
                List<Vec> clipped = Clip(poly, bounds[row], bounds[row + 1]);
                if (clipped == null || clipped.Count < 3) continue;

                for (int i = 1; i < clipped.Count - 1; i++)
                {
                    rowPos[row].Add(clipped[0].P);
                    rowNrm[row].Add(clipped[0].N);
                    rowUv[row].Add(clipped[0].UV);
                    rowPos[row].Add(clipped[i].P);
                    rowNrm[row].Add(clipped[i].N);
                    rowUv[row].Add(clipped[i].UV);
                    rowPos[row].Add(clipped[i + 1].P);
                    rowNrm[row].Add(clipped[i + 1].N);
                    rowUv[row].Add(clipped[i + 1].UV);
                }
            }
        }

        var pos = new List<Vector3>();
        var nrm = new List<Vector3>();
        var uv = new List<Vector2>();
        var idx = new List<int>();

        for (int r = 0; r < order.Count; r++)
        {
            int srcRow = order[r];
            float dz = dstCenters[r] - srcCenters[srcRow];

            int start = pos.Count;
            var srcPos = rowPos[srcRow];
            for (int i = 0; i < srcPos.Count; i++)
            {
                Vector3 p = srcPos[i];
                p.z += dz;
                pos.Add(p);
                nrm.Add(rowNrm[srcRow][i]);
                uv.Add(rowUv[srcRow][i]);
                idx.Add(start + i);
            }
        }

        if (pos.Count == 0) return null;

        var mesh = new Mesh { name = src.name + "_2x6" };
        mesh.indexFormat = pos.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(pos);
        mesh.SetNormals(nrm);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(idx, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>用孔壁顶点质心算出每个杯位孔的中心 z（托盘内衬网格）。</summary>
    private static float[] DetectHoleCenters(Mesh plate, int baseRows)
    {
        if (plate == null) return null;

        Vector3[] vs = plate.vertices;
        if (vs.Length == 0) return null;

        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var v in vs) { minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
        float cutY = minY + (maxY - minY) * 0.4f; // 孔壁/孔底那一圈

        var centers = new float[baseRows];
        float step = CarDepthSpacing;
        float z0 = -baseRows * step * 0.5f;

        for (int row = 0; row < baseRows; row++)
        {
            float guess = z0 + (row + 0.5f) * step;
            float sum = 0f;
            int n = 0;
            foreach (var v in vs)
            {
                if (v.y > cutY) continue;
                if (Mathf.Abs(v.z - guess) > 1.15f) continue;
                sum += v.z;
                n++;
            }

            centers[row] = n > 0 ? sum / n : guess;
        }

        return centers;
    }

    private struct Vec
    {
        public Vector3 P;
        public Vector3 N;
        public Vector2 UV;

        public Vec(Vector3 p, Vector3 n, Vector2 uv)
        {
            P = p;
            N = n;
            UV = uv;
        }
    }

    private static Vector3 SafeN(Vector3[] n, int i) => n != null && i < n.Length ? n[i] : Vector3.up;

    private static Vector2 SafeUV(Vector2[] uv, int i) => uv != null && i < uv.Length ? uv[i] : Vector2.zero;

    private static List<Vec> Clip(List<Vec> poly, float a, float b)
    {
        List<Vec> p1 = ClipPlane(poly, a, true);
        if (p1.Count < 3) return p1;
        return ClipPlane(p1, b, false);
    }

    // 保留 z ∈ [plane, +∞)（keepGreater）或 (-∞, plane]
    private static List<Vec> ClipPlane(List<Vec> poly, float plane, bool keepGreater)
    {
        var outPoly = new List<Vec>();
        for (int i = 0; i < poly.Count; i++)
        {
            Vec cur = poly[i];
            Vec nxt = poly[(i + 1) % poly.Count];
            float dc = keepGreater ? cur.P.z - plane : plane - cur.P.z;
            float dn = keepGreater ? nxt.P.z - plane : plane - nxt.P.z;

            if (dc >= 0f) outPoly.Add(cur);
            if ((dc >= 0f) != (dn >= 0f))
            {
                float t = dc / (dc - dn);
                outPoly.Add(new Vec(
                    Vector3.Lerp(cur.P, nxt.P, t),
                    Vector3.Lerp(cur.N, nxt.N, t).normalized,
                    Vector2.Lerp(cur.UV, nxt.UV, t)));
            }
        }

        return outPoly;
    }
}
#endif
