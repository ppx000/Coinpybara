using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Danh sách mô hình tượng bảo vật. Mỗi phần tử là một prefab đã căn sẵn (đứng thẳng, cao ~0.7,
    /// tâm nằm đúng gốc) — sinh ra dưới Hover của Relic_Statue là vừa khít, không phải chỉnh gì.
    ///
    /// Không cần sửa tay: menu Coinpybara ▸ Công cụ lẻ ▸ Cập nhật thư viện tượng quét Assets/Model, tạo prefab
    /// cho model mới vào Assets/Prefabs/RelicModels rồi điền lại danh sách này.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Relic Model Library", fileName = "RelicModelLibrary")]
    public class RelicModelLibrary : ScriptableObject
    {
        [Tooltip("Cac prefab mo hinh tuong. Menu Cap nhat thu vien tuong tu dien lai danh sach nay.")]
        public List<GameObject> models = new List<GameObject>();

        private static readonly List<GameObject> candidates = new List<GameObject>();

        /// <summary>
        /// Bốc ngẫu nhiên một mô hình KHÔNG nằm trong <paramref name="inUse"/>. Hết mô hình để bốc
        /// (thư viện ít hơn số ô) thì mới chịu trùng, chứ không để trống ô.
        /// </summary>
        public GameObject PickRandom(ICollection<GameObject> inUse)
        {
            candidates.Clear();
            foreach (var m in models)
            {
                if (m != null && (inUse == null || !inUse.Contains(m))) candidates.Add(m);
            }

            if (candidates.Count == 0)
            {
                foreach (var m in models) if (m != null) candidates.Add(m);
            }

            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }
    }
}
