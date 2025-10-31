using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Project.Scripts.Utils;
using UnityEngine;

namespace Project.Scripts.Fractures
{
    public class ChunkGraphManager : MonoBehaviour
    {
        private ChunkNode[] nodes;
        private bool initialized = false; // 只有 Setup 完成后才启用 FixedUpdate 的逻辑

        public void Setup(Rigidbody[] bodies)
        {
            if (bodies == null || bodies.Length == 0)
            {
                nodes = new ChunkNode[0];
                initialized = true;
                return;
            }

            nodes = new ChunkNode[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] == null)
                {
                    nodes[i] = null;
                    continue;
                }

                var node = bodies[i].GetOrAddComponent<ChunkNode>();
                node.Setup();
                nodes[i] = node;
            }

            initialized = true;
        }

        private void FixedUpdate()
        {
            // 如果还没初始化，直接返回（避免在 Setup 未调用前访问 nodes）
            if (!initialized) return;

            // nodes 可能是空数组，这里也要安全处理
            if (nodes == null || nodes.Length == 0) return;

            var runSearch = false;

            // 保护：只迭代非 null 的节点，防止其中某些元素为 null 导致空引用
            foreach (var brokenNodes in nodes.Where(n => n != null && n.HasBrokenLinks))
            {
                brokenNodes.CleanBrokenLinks();
                runSearch = true;
            }

            if (runSearch)
            {
                // 传入 SearchGraph 的应该是非 null 的节点数组
                SearchGraph(nodes.Where(n => n != null).ToArray());
            }
        }

        private Color[] colors =
        {
            Color.blue,
            Color.green,
            Color.magenta,
            Color.yellow
        };

        public void SearchGraph(ChunkNode[] objects)
        {
            // 防护：参数可能为 null 或长度为 0
            if (objects == null || objects.Length == 0) return;

            // 只保留非空项并判断 IsStatic（IsStatic 本身在 ChunkNode 已做空保护）
            var anchors = objects.Where(o => o != null && o.IsStatic).ToList();

            // search 初始集合也只包含非空对象
            ISet<ChunkNode> search = new HashSet<ChunkNode>(objects.Where(o => o != null));
            var index = 0;
            foreach (var o in anchors)
            {
                if (o == null) continue;

                if (search.Contains(o))
                {
                    var subVisited = new HashSet<ChunkNode>();
                    Traverse(o, search, subVisited);
                    var color = colors[index++ % colors.Length];
                    foreach (var sub in subVisited)
                    {
                        if (sub == null) continue;
                        sub.Color = color;
                    }

                    // 仅保留那些未被访问的节点
                    search = search.Where(s => s != null && subVisited.Contains(s) == false).ToSet();
                }
            }

            foreach (var sub in search)
            {
                if (sub == null) continue;
                sub.Unfreeze();
                sub.Color = Color.black;
            }
        }

        private void Traverse(ChunkNode o, ISet<ChunkNode> search, ISet<ChunkNode> visited)
        {
            if (o == null) return; // 额外保护
            if (search.Contains(o) && visited.Contains(o) == false)
            {
                visited.Add(o);

                if (o.NeighboursArray == null) return;

                for (var i = 0; i < o.NeighboursArray.Length; i++)
                {
                    var neighbour = o.NeighboursArray[i];
                    if (neighbour == null) continue; // 防止 null 引用
                    Traverse(neighbour, search, visited);
                }
            }
        }
    }
}
