using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Một thành tựu. <see cref="targets"/>[i] là mốc của bậc i, <see cref="rewards"/>[i] là Ngọc của bậc đó.
    /// Mô tả có "{t}" thì thay bằng mốc của bậc đang làm.
    /// </summary>
    [Serializable]
    public class AchievementDef
    {
        public string id;
        [Tooltip("Icon net trang (nuong san boi builder)")]
        public Sprite icon;
        public string name;
        [Tooltip("{t} = moc cua bac dang lam")]
        public string description;
        public AchievementCounter counter;
        public int[] targets = { 1 };
        [Tooltip("Ngoc tung bac, cung do dai voi targets")]
        public int[] rewards = { 10 };
        [Tooltip("Chua nhan bac nao thi giau ten + mo ta")]
        public bool secret;
        [Tooltip("Chu tren pill khoa. Trong = khong khoa")]
        public string lockLabel;

        public int Tiers => targets != null ? targets.Length : 0;
        public bool IsLocked => !string.IsNullOrEmpty(lockLabel);

        public int Target(int tier) => Tiers == 0 ? 0 : targets[Mathf.Clamp(tier, 0, Tiers - 1)];
        public int Reward(int tier) => rewards == null || rewards.Length == 0 ? 0 : rewards[Mathf.Clamp(tier, 0, rewards.Length - 1)];

        /// <summary>Mô tả của bậc <paramref name="tier"/> ("{t}" → mốc).</summary>
        public string Describe(int tier) => (description ?? string.Empty).Replace("{t}", Target(tier).ToString());
    }

    /// <summary>Một khu vực (Sưu Tầm / Dấu Chân / Vinh Quang): tên, dòng phụ, 4 màu, ảnh huy hiệu, 9 thành tựu.</summary>
    [Serializable]
    public class AchievementAreaDef
    {
        public string id;
        public string name;
        public string subtitle;
        [Tooltip("c1 nhat")] public Color light = Color.white;
        [Tooltip("c2 chinh")] public Color main = Color.white;
        [Tooltip("c3 dam")] public Color dark = Color.white;
        [Tooltip("ink - mau chu")] public Color ink = Color.black;
        public Sprite emblem;
        [Tooltip("Pill khoa o the khu vuc. Trong = khong khoa")]
        public string lockLabel;
        public List<AchievementDef> achievements = new List<AchievementDef>();

        public bool IsLocked => !string.IsNullOrEmpty(lockLabel);
    }

    /// <summary>Một hạng Xếp hạng: ảnh đầy đủ (đã đạt) và ảnh chỉ có viền (chưa đạt) — cùng cỡ, cùng vị trí hình.</summary>
    [Serializable]
    public class RankDef
    {
        public string name;
        public Sprite full;
        public Sprite ghost;
    }

    /// <summary>
    /// Danh mục thành tựu (Docs/HANDOFF_Coinpybara_ThanhTuu.md mục 6). Asset ở Assets/Data/AchievementCatalog.asset —
    /// Coinpybara ▸ Dựng màn Thành tựu tạo lần đầu, chạy lại KHÔNG ghi đè. Sửa chữ, mốc, thưởng trong Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Achievement Catalog", fileName = "AchievementCatalog")]
    public class AchievementCatalog : ScriptableObject
    {
        public List<AchievementAreaDef> areas = new List<AchievementAreaDef>();
        [Tooltip("Thang hang, thap → cao")]
        public List<RankDef> ranks = new List<RankDef>();
        [Tooltip("Icon dau hoi cua thanh tuu bi mat chua dat")]
        public Sprite secretIcon;

        public AchievementDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var a in areas)
                if (a != null)
                    foreach (var d in a.achievements)
                        if (d != null && d.id == id) return d;
            return null;
        }

        public IEnumerable<AchievementDef> All()
        {
            foreach (var a in areas)
                if (a != null)
                    foreach (var d in a.achievements)
                        if (d != null) yield return d;
        }
    }
}
