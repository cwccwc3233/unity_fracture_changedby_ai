// 放到 Assets/Editor/FractureBakerWindow.cs
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using Project.Scripts.Fractures;


public class FractureBakerWindow : EditorWindow
{
    private GameObject target;
    private Material insideMaterial;
    private Material outsideMaterial;
    private Anchor anchor = Anchor.Bottom;
    private int chunks = 200;
    private float density = 50f;
    private float internalStrength = 100f;
    private int seed = 0;

    [MenuItem("Window/Fracture Baker")]
    public static void ShowWindow()
    {
        GetWindow<FractureBakerWindow>("Fracture Baker");
    }

    private void OnGUI()
    {
        GUILayout.Label("Fracture Baker (Editor)", EditorStyles.boldLabel);
        target = (GameObject)EditorGUILayout.ObjectField("Target GameObject", target, typeof(GameObject), true);
        anchor = (Anchor)EditorGUILayout.EnumPopup("Anchor", anchor);
        chunks = EditorGUILayout.IntField("Chunks", chunks);
        density = EditorGUILayout.FloatField("Density", density);
        internalStrength = EditorGUILayout.FloatField("Internal Strength", internalStrength);
        insideMaterial = (Material)EditorGUILayout.ObjectField("Inside Material", insideMaterial, typeof(Material), false);
        outsideMaterial = (Material)EditorGUILayout.ObjectField("Outside Material", outsideMaterial, typeof(Material), false);
        seed = EditorGUILayout.IntField("Seed (0 = random)", seed);

        if (GUILayout.Button("Bake Fracture to Assets"))
        {
            if (target == null) { Debug.LogError("Select a target GameObject first."); return; }
            if (seed == 0) seed = Random.Range(int.MinValue, int.MaxValue);
            BakeSelected(target, seed);
        }
    }

    private void BakeSelected(GameObject go, int seed)
    {
        // 调用你的 Fracture 方法（注意：可能需要在 Fracture 提供一个 Editor 可调用的入口）
        var fractureGO = new GameObject("Fracture_Temp");
        // 这里直接调用 Fracture.FractureGameObject，假定它返回 ChunkGraphManager
        var mgr = Project.Scripts.Fractures.Fracture.FractureGameObject(go, anchor, seed, chunks, insideMaterial, outsideMaterial, internalStrength, density);

        if (mgr == null)
        {
            Debug.LogError("Fracture returned null. Check Fracture.FractureGameObject.");
            return;
        }

        // 输出目录
        string baseFolder = Path.Combine("Assets/Fractured", go.name, seed.ToString());
        if (!AssetDatabase.IsValidFolder("Assets/Fractured")) AssetDatabase.CreateFolder("Assets", "Fractured");
        if (!AssetDatabase.IsValidFolder(Path.Combine("Assets/Fractured", go.name)))
            AssetDatabase.CreateFolder("Assets/Fractured", go.name);
        if (!AssetDatabase.IsValidFolder(baseFolder))
        {
            string parent = Path.Combine("Assets/Fractured", go.name);
            AssetDatabase.CreateFolder(parent, seed.ToString());
        }

        // 遍历碎片并保存 mesh + 生成 prefab
        var chunksParent = mgr.gameObject;
        int index = 0;
        var createdPrefabs = new List<string>();
        foreach (Transform child in chunksParent.transform)
        {
            var chunkGO = child.gameObject;
            var mf = chunkGO.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            // 拷贝 mesh 避免引用原 Mesh（可选）
            Mesh meshCopy = Object.Instantiate(mf.sharedMesh);
            meshCopy.name = $"{go.name}_chunk_{index}";

            // 保存 mesh asset
            string meshAssetPath = Path.Combine(baseFolder, meshCopy.name + ".asset");
            meshAssetPath = meshAssetPath.Replace("\\", "/");
            AssetDatabase.CreateAsset(meshCopy, meshAssetPath);

            // 更新 MeshFilter 的 sharedMesh 为 asset（在临时对象）
            mf.sharedMesh = meshCopy;

            // 如果有 MeshCollider，也设置其 sharedMesh
            var mc = chunkGO.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = meshCopy;

            // 创建 prefab（包含 MeshRenderer, MeshFilter, Rigidbody, MeshCollider 等）
            string prefabPath = Path.Combine(baseFolder, chunkGO.name + ".prefab").Replace("\\", "/");
            PrefabUtility.SaveAsPrefabAssetAndConnect(chunkGO, prefabPath, InteractionMode.UserAction);
            createdPrefabs.Add(prefabPath);

            index++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Baked {index} chunks into {baseFolder}");

        // 可选：销毁临时 fracture GameObject（如果你不想保留）
        // DestroyImmediate(mgr.gameObject);
    }
}
