using System.Collections.Generic;
using System.Linq;
using Project.Scripts.Utils;
using UnityEngine;

namespace Project.Scripts.Fractures
{
    // 建议：确保每个 ChunkNode 都带 Rigidbody（可选，但推荐）
    [RequireComponent(typeof(Rigidbody))]
    public class ChunkNode : MonoBehaviour
    {
        public HashSet<ChunkNode> Neighbours = new HashSet<ChunkNode>();
        public ChunkNode[] NeighboursArray = new ChunkNode[0];
        private Dictionary<Joint, ChunkNode> JointToChunk = new Dictionary<Joint, ChunkNode>();
        private Dictionary<ChunkNode, Joint> ChunkToJoint = new Dictionary<ChunkNode, Joint>();
        private Rigidbody rb;
        private Vector3 frozenPos;
        private Quaternion forzenRot;
        private bool frozen;
        // 空安全的 IsStatic：当 rb 为 null 时返回 false（或按你需要改为 true）
        public bool IsStatic => rb != null && rb.isKinematic;
        public Color Color { get; set; } = Color.black;
        public bool HasBrokenLinks { get; private set; }

        private bool Contains(ChunkNode chunkNode)
        {
            return Neighbours.Contains(chunkNode);
        }

        private void Awake()
        {
            // 运行时尽早缓存 Rigidbody
            if (rb == null) rb = GetComponent<Rigidbody>();
        }

#if UNITY_EDITOR
        // 编辑器下也会调用，能够在编辑器里打开 prefab/场景时尽早初始化 rb
        private void OnValidate()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
        }
#endif

        private void FixedUpdate()
        {
            // Kinda hacky, but otherwise the chunks slowly drift apart.
            if (frozen)
            {
                transform.position = frozenPos;
                transform.rotation = forzenRot;
            }
        }

        public void Setup()
        {
            // 确保 rb 已被缓存
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                Debug.LogWarning($"{name}: Setup called but no Rigidbody found.");
                return;
            }

            Freeze();

            JointToChunk.Clear();
            ChunkToJoint.Clear();

            // 保护 joint.connectedBody 可能为 null 的情况
            foreach (var joint in GetComponents<Joint>())
            {
                if (joint == null || joint.connectedBody == null) continue;

                var chunk = joint.connectedBody.GetOrAddComponent<ChunkNode>();
                JointToChunk[joint] = chunk;
                ChunkToJoint[chunk] = joint;
            }

            foreach (var chunkNode in ChunkToJoint.Keys)
            {
                if (chunkNode == null) continue;
                Neighbours.Add(chunkNode);

                if (chunkNode.Contains(this) == false)
                {
                    chunkNode.Neighbours.Add(this);
                }
            }

            NeighboursArray = Neighbours.ToArray();
        }

        private void OnJointBreak(float breakForce)
        {
            HasBrokenLinks = true;
        }

        public void CleanBrokenLinks()
        {
            var brokenLinks = JointToChunk.Keys.Where(j => j == false).ToList();
            foreach (var link in brokenLinks)
            {
                var body = JointToChunk[link];

                JointToChunk.Remove(link);
                ChunkToJoint.Remove(body);

                body.Remove(this);
                Neighbours.Remove(body);
            }

            NeighboursArray = Neighbours.ToArray();
            HasBrokenLinks = false;
        }

        private void Remove(ChunkNode chunkNode)
        {
            ChunkToJoint.Remove(chunkNode);
            Neighbours.Remove(chunkNode);
            NeighboursArray = Neighbours.ToArray();
        }

        public void Unfreeze()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                Debug.LogWarning($"{name}: Unfreeze called but no Rigidbody found.");
                return;
            }

            frozen = false;
            rb.constraints = RigidbodyConstraints.None;
            rb.useGravity = true;
            rb.gameObject.layer = LayerMask.NameToLayer("Default");
        }

        private void Freeze()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                Debug.LogWarning($"{name}: Freeze called but no Rigidbody found.");
                return;
            }

            frozen = true;
            rb.constraints = RigidbodyConstraints.FreezeAll;
            rb.useGravity = false;
            rb.gameObject.layer = LayerMask.NameToLayer("FrozenChunks");
            frozenPos = rb.transform.position;
            forzenRot = rb.transform.rotation;
        }

        // private void OnDrawGizmos()
        // {
        //     // 使用缓存的 rb，如果没有再试着 GetComponent，一旦还是 null 就跳过绘制以避免异常
        //     if (rb == null) rb = GetComponent<Rigidbody>();
        //     if (rb == null) return;

        //     var worldCenterOfMass = transform.TransformPoint(rb.centerOfMass);

        //     if (IsStatic)
        //     {
        //         Gizmos.color = Color.red;
        //         Gizmos.DrawSphere(worldCenterOfMass, 0.05f);
        //     }
        //     else
        //     {
        //         Gizmos.color = Color.SetAlpha(0.5f);
        //         Gizmos.DrawSphere(worldCenterOfMass, 0.1f);
        //     }

        //     // 遍历 JointToChunk 时也要确保 joint 与 connectedBody 非空
        //     foreach (var kv in JointToChunk)
        //     {
        //         var joint = kv.Key;
        //         if (joint == null) continue;
        //         if (joint.connectedBody == null) continue;

        //         var from = transform.TransformPoint(rb.centerOfMass);
        //         var to = joint.connectedBody.transform.TransformPoint(joint.connectedBody.centerOfMass);
        //         Gizmos.color = Color;
        //         Gizmos.DrawLine(from, to);
        //     }
        // }

        // private void OnDrawGizmosSelected()
        // {
        //     if (Neighbours == null || Neighbours.Count == 0) return;

        //     foreach (var node in Neighbours)
        //     {
        //         if (node == null) continue;
        //         var mf = node.GetComponent<MeshFilter>();
        //         // 在编辑器/场景中优先用 sharedMesh，避免生成实例（并且检查 null）
        //         Mesh mesh = mf != null ? mf.sharedMesh : null;
        //         if (mesh == null) continue;

        //         Gizmos.color = Color.yellow.SetAlpha(.2f);
        //         Gizmos.DrawMesh(mesh, node.transform.position, node.transform.rotation);
        //     }
        // }
    }
}
