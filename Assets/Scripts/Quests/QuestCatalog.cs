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
        [Tooltip("SO GOC xuat cho may chu; app doc muc tieu tu cau hinh may chu. Tieu de co the dung {0} = muc tieu")]
        [Min(1)] public int target = 1;
        [Tooltip("Hang ngay: diem. Hanh trinh: Ngoc. SO GOC xuat cho may chu; app doc thuong tu cau hinh may chu")]
        public int reward;
        public QuestGo go;

        /// <summary>Mục tiêu theo cấu hình máy chủ (<see cref="QuestConfig.Target"/>) — KHÔNG đọc <see cref="target"/> (số gốc để xuất cho máy chủ).</summary>
        public int Target => QuestConfig.Target(this);

        /// <summary>Thưởng theo cấu hình máy chủ (<see cref="QuestConfig.Reward"/>) — Hằng ngày: điểm; Hành trình: Ngọc.</summary>
        public int Reward => QuestConfig.Reward(this);

        /// <summary>Tên hiện ra: <c>{0}</c> trong <see cref="title"/> được thay bằng mục tiêu của cấu hình máy chủ (vd "Chơi {0} ván chế độ Thường").</summary>
        public string TitleText => (title ?? string.Empty).Replace("{0}", Target.ToString());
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
    /// Coinpybara ▸ Dựng màn hình chính tạo lần đầu, chạy lại KHÔNG ghi đè. Sửa chữ trong Inspector; mục tiêu + thưởng + điểm tối đa + hộp quà chỉ là SỐ GỐC xuất cho máy chủ — app đọc từ cấu hình máy chủ (<see cref="QuestConfig"/>). Số trong chữ (vd mục tiêu) viết là {0}.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Quest Catalog", fileName = "QuestCatalog")]
    public class QuestCatalog : ScriptableObject
    {
        public List<QuestDef> daily = new List<QuestDef>();
        public List<QuestDef> journey = new List<QuestDef>();

        [Tooltip("Thanh diem Hang ngay dung o day. SO GOC xuat cho may chu; app doc tu cau hinh may chu")]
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
