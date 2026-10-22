using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Mốc đánh dấu cho bước hướng dẫn. Gắn lên object bất kỳ (UI hoặc 3D) rồi điền id:
    /// - id trùng tên một <see cref="TutorialTarget"/> (vd "ChatLog") → ghi đè chỗ resolver tự tìm.
    /// - id tự đặt → dùng với Highlight Target = Anchor, Anchor Id = id đó.
    /// </summary>
    public class TutorialAnchor : MonoBehaviour
    {
        public string id;

        private static readonly List<TutorialAnchor> all = new List<TutorialAnchor>();

        private void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        private void OnDisable() { all.Remove(this); }

        /// <summary>Chỉ thấy mốc đang bật — mốc tắt nghĩa là thứ đó đang không hiện trên màn hình.</summary>
        public static TutorialAnchor Find(string anchorId)
        {
            if (string.IsNullOrEmpty(anchorId)) return null;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].id == anchorId) return all[i];
            return null;
        }
    }
}
