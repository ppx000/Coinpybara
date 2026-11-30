using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Characters;
using Coinpybara.Online;

namespace Coinpybara.Lobby
{
    /// <summary>
    /// Một vị trí ở Phòng chờ (HANDOFF Chơi online bản 2 mục 5.4, mockup PhongCho): khung 440×700, bục gỗ, capy 3D trên mây
    /// bồng bềnh (lệch pha 0,7 giây mỗi ghế), vương miện chủ phòng, bong bóng trên đầu, bảng tên, nút Mời ra / Bỏ bot,
    /// vòng nét đứt của ghế trống (−) / ghế đóng (+), nút + THÊM BOT.
    /// Người rớt mạng (máy chủ giữ ghế — Đợt 3, 30/11/2026): bong bóng "Mất kết nối" (nền / màu chữ như "Đợi xíu…"); chủ phòng
    /// vẫn bấm Mời ra được. Dùng bong bóng có sẵn nên không phải dựng lại scene.
    /// </summary>
    public class LobbySeatView : MonoBehaviour
    {
        public enum Ring { None, Minus, MinusOff, Plus, Faint }
        public enum Bubble { None, Ready, Wait, Say, Offline }

        [Header("Buc")]
        public Image podium;
        public Sprite podiumOn, podiumOff;
        public CanvasGroup podiumGroup;
        public GameObject meGlow;

        [Header("Co nguoi")]
        public GameObject filled;
        public CapyPortrait portrait;
        public Button capyButton;
        public GameObject crown;

        [Header("Ghe trong / dong")]
        public Button ringButton;
        public Image ringImage;
        public Sprite ringBright, ringFaint;
        public GameObject minusSign, plusSign;

        [Header("Bong bong")]
        public GameObject bubble;
        public Image bubbleBackground;
        public Sprite bubbleReady, bubbleWait, bubbleSay;
        public TextMeshProUGUI bubbleText;
        public Color inkReady = new Color32(0x0E, 0x4A, 0x31, 0xFF);
        public Color inkWait = new Color32(0x56, 0x67, 0x7F, 0xFF);
        public Color inkSay = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        [Header("Duoi")]
        public Button plateButton;
        public Image plateBackground;
        public Sprite plateMe, plateOther;
        public TextMeshProUGUI plateText;
        public GameObject infoIcon;
        public Button kickButton;
        public TextMeshProUGUI kickLabel;
        public Button addBotButton;

        /// <summary>Chạm capy / bảng tên.</summary>
        public event Action<OnlinePlayer> ProfileRequested;
        public event Action<OnlinePlayer> KickRequested;
        public event Action RingPressed;
        public event Action AddBotRequested;

        private OnlinePlayer player;
        private string shownCharacter;
        private float sayUntil;
        private Bubble baseBubble;

        private void Awake()
        {
            capyButton.onClick.AddListener(() => { if (player != null) ProfileRequested?.Invoke(player); });
            plateButton.onClick.AddListener(() => { if (player != null) ProfileRequested?.Invoke(player); });
            kickButton.onClick.AddListener(() => { if (player != null) KickRequested?.Invoke(player); });
            ringButton.onClick.AddListener(() => RingPressed?.Invoke());
            addBotButton.onClick.AddListener(() => AddBotRequested?.Invoke());
        }

        /// <summary>Ghế có người.</summary>
        public void ShowPlayer(OnlinePlayer p, bool me, bool host, bool canKick, Bubble b)
        {
            player = p;
            SetPodium(true);
            meGlow.SetActive(me);
            filled.SetActive(true);
            crown.SetActive(host);
            if (shownCharacter != p.characterId)
            {
                shownCharacter = p.characterId;
                portrait.Show(p.characterId);
            }
            ringButton.gameObject.SetActive(false);
            addBotButton.gameObject.SetActive(false);

            plateButton.gameObject.SetActive(true);
            plateBackground.sprite = me ? plateMe : plateOther;
            Coinpybara.UI.NameFit.Set(plateText, p.name);
            infoIcon.SetActive(!me);
            kickButton.gameObject.SetActive(canKick);
            kickLabel.text = p.isBot ? "Bỏ máy" : "Mời ra";

            baseBubble = b;
            ApplyBubble();
        }

        /// <summary>Ghế trống (mở) hoặc ghế đóng.</summary>
        public void ShowEmpty(bool closed, Ring ring, bool canAddBot)
        {
            player = null;
            SetPodium(!closed);
            meGlow.SetActive(false);
            filled.SetActive(false);
            plateButton.gameObject.SetActive(false);
            kickButton.gameObject.SetActive(false);
            addBotButton.gameObject.SetActive(canAddBot);
            sayUntil = 0f;
            baseBubble = Bubble.None;
            ApplyBubble();

            bool show = ring != Ring.None;
            ringButton.gameObject.SetActive(show);
            if (!show) return;
            bool faint = ring == Ring.Plus || ring == Ring.Faint;
            ringImage.sprite = faint ? ringFaint : ringBright;
            minusSign.SetActive(ring == Ring.Minus);
            plusSign.SetActive(ring == Ring.Plus);
            ringButton.interactable = ring == Ring.Minus || ring == Ring.Plus;
        }

        /// <summary>Tin chat vừa gửi: bong bóng trắng viền xanh 3 giây trên đầu người gửi.</summary>
        public void Say(string text)
        {
            if (player == null) return;
            sayUntil = Time.unscaledTime + 3f;
            bubbleText.text = text;
            ApplyBubble();
        }

        private void Update()
        {
            if (sayUntil > 0f && Time.unscaledTime >= sayUntil)
            {
                sayUntil = 0f;
                ApplyBubble();
            }
        }

        private void ApplyBubble()
        {
            var b = sayUntil > 0f ? Bubble.Say : baseBubble;
            bubble.SetActive(b != Bubble.None);
            switch (b)
            {
                case Bubble.Ready:
                    bubbleBackground.sprite = bubbleReady;
                    bubbleText.color = inkReady;
                    bubbleText.text = "Sẵn sàng!";
                    break;
                case Bubble.Wait:
                    bubbleBackground.sprite = bubbleWait;
                    bubbleText.color = inkWait;
                    bubbleText.text = "Đợi xíu…";
                    break;
                case Bubble.Offline:
                    bubbleBackground.sprite = bubbleWait;
                    bubbleText.color = inkWait;
                    bubbleText.text = "Mất kết nối";
                    break;
                case Bubble.Say:
                    bubbleBackground.sprite = bubbleSay;
                    bubbleText.color = inkSay;
                    break;
            }
        }

        private void SetPodium(bool on)
        {
            podium.sprite = on ? podiumOn : podiumOff;
            podiumGroup.alpha = on ? 1f : 0.4f;
        }
    }
}
