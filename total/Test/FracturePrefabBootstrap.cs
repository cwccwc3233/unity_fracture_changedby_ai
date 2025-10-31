using UnityEngine;

[DefaultExecutionOrder(-100)]
public class FracturePrefabBootstrap : MonoBehaviour
{
    void Awake()
    {
        // 先兜底清理/修复关节
        var joints = GetComponentsInChildren<FixedJoint>(true);
        foreach (var j in joints)
        {
            if (!j) continue;

            // 无效或跨根的连接，直接删除，避免蓝线指到原点
            if (j.connectedBody == null || j.connectedBody.transform.root != transform.root)
            {
                Destroy(j);
                continue;
            }

            // 确保锚点自动配置（防止连到默认(0,0,0)）
            j.autoConfigureConnectedAnchor = true;
        }

        // 正常重建图：让断裂后能自动解冻并掉落
        var gm = GetComponent<Project.Scripts.Fractures.ChunkGraphManager>();
        if (gm != null)
        {
            var rbs = GetComponentsInChildren<Rigidbody>(true);
            gm.Setup(rbs);
        }
    }
}
