using UnityEngine;
using Random = System.Random;

namespace Project.Scripts.Fractures
{
    public class FractureThis : MonoBehaviour
    {
        [SerializeField] private Anchor anchor = Anchor.Bottom; // 碎片的锚点，默认为底部
        [SerializeField] private int chunks = 50; // 碎片数量
        [SerializeField] private float density = 30; // 碎片密度
        [SerializeField] private float internalStrength = 100; // 内部强度

        [SerializeField] private Material insideMaterial; // 内部材质
        [SerializeField] private Material outsideMaterial; // 外部材质

        private Random rng = new Random(); // 随机数生成器

        private void Start()
        {
            FractureGameobject(); // 开始时进行碎裂操作
            gameObject.SetActive(false); // 禁用当前游戏对象
        }

        public ChunkGraphManager FractureGameobject()
        {
            var seed = rng.Next(); // 生成随机种子
            return Fracture.FractureGameObject(
                gameObject,
                anchor,
                seed,
                chunks,
                insideMaterial,
                outsideMaterial,
                internalStrength,
                density
            ); // 调用碎裂函数，返回碎片图管理器
        }
    }
}
