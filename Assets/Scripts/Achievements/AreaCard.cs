using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Thẻ khu vực ở Tổng quan (HANDOFF Thành tựu 3.2): cả thẻ là một nút. Màu, huy hiệu, tên, dòng phụ dựng sẵn
    /// theo khu; lúc chạy chỉ đổi vòng tiến độ, "3/9", huy chương gần đây, pill "N chờ nhận".
    /// </summary>
    public class AreaCard : MonoBehaviour
    {
        public Button button;

        [Header("Vong tien do")]
        [Tooltip("Image Filled Radial360, bat dau 12 gio, chieu kim dong ho")]
        public Image ringFill;
        [Tooltip("Dau tron o 12 gio")]
        public GameObject ringStartCap;
        [Tooltip("Tam vong — xoay theo phan da dat; con la dau tron cuoi")]
        public RectTransform ringEndPivot;
        public TextMeshProUGUI doneText;
        public TextMeshProUGUI totalText;

        [Header("Huy chuong gan day")]
        [Tooltip("O xep ngang (tat o thi hang huy chuong tu can giua lai)")]
        public GameObject[] recentSlots = new GameObject[3];
        public Image[] recentMedals = new Image[3];
        public Image[] recentIcons = new Image[3];
        [Tooltip("Chua co, Dong, Bac, Vang — co 64")]
        public Sprite[] medalSprites = new Sprite[4];
        public TextMeshProUGUI footText;

        [Header("Pill")]
        public GameObject readyPill;
        public TextMeshProUGUI readyText;
        public GameObject lockPill;

        public void Init(Action open)
        {
            if (button != null) button.onClick.AddListener(() => open());
        }

        public void Bind(AchievementAreaDef area)
        {
            int done = AchievementService.Done(area), total = AchievementService.Count(area);
            float k = total > 0 ? Mathf.Clamp01((float)done / total) : 0f;
            if (ringFill != null)
            {
                ringFill.gameObject.SetActive(k > 0f);
                ringFill.fillAmount = k;
            }
            if (ringStartCap != null) ringStartCap.SetActive(k > 0f);
            if (ringEndPivot != null)
            {
                ringEndPivot.gameObject.SetActive(k > 0f);
                ringEndPivot.localEulerAngles = new Vector3(0f, 0f, -360f * k);   // chiều kim đồng hồ
            }
            if (doneText != null) doneText.text = done.ToString();
            if (totalText != null) totalText.text = "/" + total;

            var recent = AchievementService.Recent(area, recentMedals.Length);
            for (int i = 0; i < recentMedals.Length; i++)
            {
                bool used = i < recent.Count;
                if (i < recentSlots.Length && recentSlots[i] != null) recentSlots[i].SetActive(used);
                if (used && recentMedals[i] != null) recentMedals[i].sprite = medalSprites[AchievementService.MedalLevel(recent[i])];
                if (used && i < recentIcons.Length && recentIcons[i] != null) recentIcons[i].sprite = recent[i].icon;
            }
            if (footText != null) footText.text = recent.Count > 0 ? "Huy chương gần đây" : "Chưa có huy chương nào";

            int ready = AchievementService.ReadyTiers(area);
            if (readyPill != null) readyPill.SetActive(ready > 0);
            if (readyText != null) readyText.text = ready + " chờ nhận";
            if (lockPill != null) lockPill.SetActive(area.IsLocked);
        }
    }
}
