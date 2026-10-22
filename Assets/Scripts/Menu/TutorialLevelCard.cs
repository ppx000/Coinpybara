using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Tutorial;

namespace Coinpybara.Menu
{
    /// <summary>Một ô trong bảng chọn màn: số màn, tên, cụm, và trạng thái Đã xong / Chưa chơi / Khoá.</summary>
    public class TutorialLevelCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI numberText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI clusterText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Mau")]
        [SerializeField] private Color openColor   = new Color(0.16f, 0.13f, 0.08f, 0.95f);
        [SerializeField] private Color doneColor   = new Color(0.10f, 0.22f, 0.13f, 0.95f);
        [SerializeField] private Color lockedColor = new Color(0.12f, 0.12f, 0.12f, 0.80f);
        [SerializeField] private Color doneText    = new Color(0.55f, 0.90f, 0.55f);
        [SerializeField] private Color openText    = new Color(0.91f, 0.77f, 0.35f);
        [SerializeField] private Color lockedText  = new Color(0.55f, 0.55f, 0.55f);

        public void Bind(TutorialLevelData level, System.Action<TutorialLevelData> onPick)
        {
            bool done = PlayerProfile.IsLevelCompleted(level.levelIndex);
            bool open = PlayerProfile.IsLevelUnlocked(level.levelIndex);

            if (numberText != null) numberText.text = $"MÀN {level.levelIndex}";
            if (titleText != null) titleText.text = level.title;
            if (clusterText != null) clusterText.text = level.clusterName;
            if (statusText != null)
            {
                statusText.text = done ? "ĐÃ XONG" : (open ? "CHƠI NGAY" : "KHOÁ");
                statusText.color = done ? doneText : (open ? openText : lockedText);
            }
            if (background != null) background.color = done ? doneColor : (open ? openColor : lockedColor);

            // Màn khoá vẫn hiện đầy đủ tên — để người chơi biết phía trước còn gì — nhưng chữ mờ đi.
            float a = open ? 1f : 0.45f;
            SetAlpha(numberText, a);
            SetAlpha(titleText, a);
            SetAlpha(clusterText, a);

            if (button != null)
            {
                button.interactable = open;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onPick?.Invoke(level));
            }
        }

        private static void SetAlpha(TextMeshProUGUI t, float a)
        {
            if (t == null) return;
            var c = t.color;
            c.a = a;
            t.color = c;
        }
    }
}
