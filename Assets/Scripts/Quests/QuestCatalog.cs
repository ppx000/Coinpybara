using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Quests
{
    /// <summary>Một nhiệm vụ. Hằng ngày: <see cref="reward"/> là điểm; Hành trình: là Ngọc.</summary>
    [Serializable]
    public class QuestDef
    {
        public string id;
        public string title;
        [Tooltip("Icon net trang (nuong san boi builder)")]
        public Sprite icon;
        public Color iconColor = Color.white;
        public QuestStat stat;
        [Min(1)] public int target = 1;
        [Tooltip("Hang ngay: diem. Hanh trinh: Ngoc")]
        public int reward;
        public QuestGo go;
    }

    /// <summary>Một hộp quà Hằng ngày: đủ <see cref="points"/> điểm thì chạm mở, nhận <see cref="ngoc"/> Ngọc.</summary>
    [Serializable]
    public class QuestChestDef
    {
        public int points;
        public int ngoc;
    }

    /// <summary>
    /// Danh mục nhiệm vụ (Docs/HANDOFF_Coinpybara_NhiemVu.md mục 5). Asset ở Assets/Data/QuestCatalog.asset —
    /// Coinpybara ▸ Dựng màn hình chính tạo lần đầu, chạy lại KHÔNG ghi đè. Sửa chữ, mục tiêu, thưởng trong Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Quest Catalog", fileName = "QuestCatalog")]
    public class QuestCatalog : ScriptableObject
    {
        public List<QuestDef> daily = new List<QuestDef>();
        public List<QuestDef> journey = new List<QuestDef>();

        [Tooltip("Thanh diem Hang ngay dung o day")]
        public int dailyPointsMax = 100;
        public List<QuestChestDef> chests = new List<QuestChestDef>();

        public QuestDef Find(string id)
        {
            foreach (var q in daily) if (q != null && q.id == id) return q;
            foreach (var q in journey) if (q != null && q.id == id) return q;
            return null;
        }
    }
}
