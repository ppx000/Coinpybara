using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Dice;
using Coinpybara.Enums;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Hiển thị kết quả xúc xắc / tung đồng xu ngay giữa màn hình.
    /// Bắt mọi lượt đổ: tìm bảo vật, hiệu ứng thẻ Cơ hội, và minigame.
    /// Panel tự hiện khi có kết quả và tự ẩn sau holdSeconds.
    /// </summary>
    public class DiceResultView : MonoBehaviour
    {
        [Header("Panel")]
        [Tooltip("GameObject cha cua ca bang ket qua - se duoc bat/tat tu dong")]
        [SerializeField] private GameObject panel;

        [Tooltip("RectTransform de chay hieu ung pop (thuong chinh la panel)")]
        [SerializeField] private RectTransform popTarget;

        [SerializeField] private Image valueBackground;

        [Header("Texts")]
        [Tooltip("Ten nguoi choi dang do xuc xac")]
        [SerializeField] private TextMeshProUGUI ownerText;

        [Tooltip("Con so lon o giua (1-6, hoac SAP/NGUA)")]
        [SerializeField] private TextMeshProUGUI valueText;

        [Tooltip("Dong mo ta ket qua: nhan bao vat / hut / +xu...")]
        [SerializeField] private TextMeshProUGUI resultText;

        [Header("Mat dong xu (Figma Gameplay_CoinResult)")]
        [Tooltip("O hien mat dong xu vua tung. Dung chung texture voi dong xu 3D tren ban.")]
        [SerializeField] private RawImage coinFace;
        [Tooltip("Mat SAP = qua quyt (CoinSide.Heads)")]
        [SerializeField] private Texture sapFace;
        [Tooltip("Mat NGUA = capy (CoinSide.Tails)")]
        [SerializeField] private Texture nguaFace;

        [Header("Colors")]
        [SerializeField] private Color newRelicColor = new Color(1.00f, 0.84f, 0.15f); // Vang kim
        [SerializeField] private Color duplicateColor = new Color(0.45f, 0.48f, 0.55f); // Xam
        [SerializeField] private Color utilityColor = new Color(0.30f, 0.75f, 0.95f);  // Xanh duong
        [SerializeField] private Color coinFlipColor = new Color(0.72f, 0.52f, 0.95f); // Tim

        [Header("Xuc xac")]
        [Tooltip("Hien bang so khi tung XUC XAC. Tat tu 28/10/2026: xuc xac nem ra nam tren san, nguoi choi doc " +
                 "mat tren cua no. Dong xu van hien bang nhu cu.")]
        [SerializeField] private bool showDiceResults = false;

        [Header("Timing")]
        [Tooltip("Thoi gian giu bang ket qua tren man hinh truoc khi tu an")]
        [SerializeField] private float holdSeconds = 1.1f;
        [SerializeField] private float popDuration = 0.18f;

        private Coroutine hideRoutine;
        private Coroutine popRoutine;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
                DiceManager.Instance.OnSingleDiceResult += HandleRelicDice;

                DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
                DiceManager.Instance.OnUtilityDiceRolled += HandleUtilityDice;
            }

            if (CoinFlipManager.Instance != null)
            {
                CoinFlipManager.Instance.OnCoinFlipResult -= HandleCoinFlip;
                CoinFlipManager.Instance.OnCoinFlipResult += HandleCoinFlip;
            }
        }

        private void UnsubscribeEvents()
        {
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
                DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
            }

            if (CoinFlipManager.Instance != null)
            {
                CoinFlipManager.Instance.OnCoinFlipResult -= HandleCoinFlip;
            }
        }

        private void HandleRelicDice(PlayerController player, int value, bool isNewRelic)
        {
            if (!showDiceResults) return;
            Show(
                player,
                value.ToString(),
                isNewRelic ? $"NHẬN BẢO VẬT #{value}!" : $"Đã có Bảo Vật #{value} — hụt rồi!",
                isNewRelic ? newRelicColor : duplicateColor);
        }

        private void HandleUtilityDice(PlayerController player, int value, string context)
        {
            // Bật lại thì lưu ý: sự kiện này bắn lúc xúc xắc VỪA ném, nên bảng sẽ lộ số trước khi xúc xắc dừng.
            if (!showDiceResults) return;
            Show(player, value.ToString(), context, utilityColor);
        }

        private void HandleCoinFlip(PlayerController player, CoinSide side)
        {
            // CoinSide.Heads chú thích là "Sấp" — mặt quả quýt; Tails là "Ngửa" — mặt capy.
            if (coinFace != null)
            {
                var face = (side == CoinSide.Heads) ? sapFace : nguaFace;
                coinFace.texture = face;
                coinFace.enabled = face != null;
            }
            Show(player, side == CoinSide.Heads ? "SẤP" : "NGỬA", "Tung đồng xu", coinFlipColor);
        }

        private void Show(PlayerController player, string value, string result, Color tint)
        {
            if (panel == null) return;

            panel.SetActive(true);

            if (ownerText != null)
            {
                // Figma: tên người tung màu trắng, không nhuộm màu ghế.
                ownerText.text = (player != null) ? player.playerName : string.Empty;
            }

            if (valueText != null)
            {
                valueText.text = value;
                valueText.color = tint;
            }

            if (resultText != null) resultText.text = result;
            if (valueBackground != null) valueBackground.color = new Color(tint.r, tint.g, tint.b, 0.22f);

            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine());

            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator PopRoutine()
        {
            var target = (popTarget != null) ? popTarget : panel.GetComponent<RectTransform>();
            if (target == null) yield break;

            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popDuration;
                // Bung tu 0.6 len 1.1 roi ve 1.0
                float scale = (t < 0.65f)
                    ? Mathf.Lerp(0.6f, 1.1f, t / 0.65f)
                    : Mathf.Lerp(1.1f, 1.0f, (t - 0.65f) / 0.35f);
                target.localScale = Vector3.one * scale;
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(holdSeconds);
            if (panel != null) panel.SetActive(false);
            hideRoutine = null;
        }
    }
}
