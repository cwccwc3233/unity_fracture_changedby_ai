// Assets/Editor/FractureBakeToPrefab.cs
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class FractureBaker
{
    [MenuItem("Fracture/Save Selected Runtime Fracture To Prefab")]
    static void SaveSelectedFractureToPrefab()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("需要 Play 模式", "请先进入 Play 模式并生成碎片，然后再使用本工具。", "OK");
            return;
        }

        GameObject[] sels = Selection.gameObjects;
        if (sels == null || sels.Length == 0)
        {
            EditorUtility.DisplayDialog("未选择对象", "请在 Hierarchy 中选中要保存的破碎对象根节点。", "OK");
            return;
        }

        foreach (var root in sels)
        {
            SaveRuntimeFracture(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("完成", "已保存选中对象为 Prefab（Assets/Fractured）", "OK");
    }


    static void SaveRuntimeFracture(GameObject root)
    {
        string baseFolder = "Assets/Fractured";
        if (!AssetDatabase.IsValidFolder(baseFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Fractured");
        }

        string timeTag = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string folderName = $"{root.name}_{timeTag}";
        string folderPath = Path.Combine(baseFolder, folderName).Replace("\\", "/");
        Directory.CreateDirectory(folderPath); // create folder on disk
        AssetDatabase.ImportAsset(folderPath);

        // collect all mesh-related components
        MeshFilter[] mfs = root.GetComponentsInChildren<MeshFilter>(true);
        SkinnedMeshRenderer[] skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        MeshCollider[] meshColliders = root.GetComponentsInChildren<MeshCollider>(true);

        Dictionary<Mesh, Mesh> savedMap = new Dictionary<Mesh, Mesh>(); // runtimeMesh -> saved asset mesh

        int meshIndex = 0;
        // MeshFilters (static meshes)
        foreach (var mf in mfs)
        {
            Mesh runtimeMesh = mf.mesh; // runtime instance (in play mode)
            if (runtimeMesh == null) continue;

            if (!savedMap.ContainsKey(runtimeMesh))
            {
                Mesh copy = Object.Instantiate(runtimeMesh);
                copy.name = $"{root.name}_mesh_{meshIndex}";
                string assetPath = $"{folderPath}/{copy.name}.asset";
                AssetDatabase.CreateAsset(copy, assetPath);
                savedMap.Add(runtimeMesh, copy);
                meshIndex++;
            }
            // assign the saved asset mesh to sharedMesh so prefab will reference it
            mf.sharedMesh = savedMap[runtimeMesh];
        }

        // Skinned mesh renderers
        foreach (var smr in skinned)
        {
            Mesh runtimeMesh = smr.sharedMesh ?? smr.sharedMesh; // try get
            if (runtimeMesh == null)
                runtimeMesh = smr.sharedMesh;

            if (runtimeMesh == null) continue;

            if (!savedMap.ContainsKey(runtimeMesh))
            {
                Mesh copy = Object.Instantiate(runtimeMesh);
                copy.name = $"{root.name}_skinnedMesh_{meshIndex}";
                string assetPath = $"{folderPath}/{copy.name}.asset";
                AssetDatabase.CreateAsset(copy, assetPath);
                savedMap.Add(runtimeMesh, copy);
                meshIndex++;
            }
            smr.sharedMesh = savedMap[runtimeMesh];
        }

        // MeshColliders (if they use convex/mesh colliders)
        foreach (var mc in meshColliders)
        {
            Mesh runtimeMesh = mc.sharedMesh;
            // sometimes colliders reference the same mesh instances
            if (runtimeMesh == null) continue;
            if (!savedMap.ContainsKey(runtimeMesh))
            {
                Mesh copy = Object.Instantiate(runtimeMesh);
                copy.name = $"{root.name}_colliderMesh_{meshIndex}";
                string assetPath = $"{folderPath}/{copy.name}.asset";
                AssetDatabase.CreateAsset(copy, assetPath);
                savedMap.Add(runtimeMesh, copy);
                meshIndex++;
            }
            mc.sharedMesh = savedMap[runtimeMesh];
        }

        if (root.GetComponent<FracturePrefabBootstrap>() == null)
        {
            root.AddComponent<FracturePrefabBootstrap>();
        }
        
        // Save a prefab from the root (the root GameObject in scene will be used to generate prefab)
        string prefabPath = $"{folderPath}/{root.name}.prefab";
        // Ensure unique path
        prefabPath = AssetDatabase.GenerateUniqueAssetPath(prefabPath);

        // Create prefab asset - use SaveAsPrefabAsset (works in editor even during play)
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        if (prefab == null)
        {
            Debug.LogError($"保存 Prefab 失败: {prefabPath}");
        }
        else
        {
            Debug.Log($"已保存 Prefab: {prefabPath}，包含 {savedMap.Count} 个 Mesh 资源。");
        }
    }

   
}