using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Shop;

namespace Coinpybara.Online
{
    /// <summary>
    /// Một ghế ở màn ghép bàn (HANDOFF mục 5.2): thẻ 292×340. Chưa sẵn sàng (kể cả lúc đang tìm) nền trắng, vòng avatar #C9D4E2;
    /// sẵn sàng nền xanh lá, vòng xanh. Ghế trống: vòng nét đứt + vòng xoay, chữ "Đang tìm…". Người mới vào thì avatar nảy lên.
    /// </summary>
    public class MatchSeatView : MonoBehaviour
    {
        public Image card;
        public Sprite cardNormal, cardReady;
        public GameObject filled;
        public Image avatar;
        public Image avatarRing;
        public Color ringNormal = new Color32(0xC9, 0xD4, 0xE2, 0xFF);
        public Color ringReady = new Color32(0x2F, 0x9C, 0x6C, 0xFF);
        public GameObject empty;
        public TextMeshProUGUI nameText;
        public string searchingLabel = "Đang tìm…";

        private string shownId;

        public void Bind(OnlinePlayer p, bool showReady)
        {
            bool has = p != null;
            filled.SetActive(has);
            empty.SetActive(!has);
            bool ready = has && showReady && p.ready;
            card.sprite = ready ? cardReady : cardNormal;
            avatarRing.color = ready ? ringReady : ringNormal;
            Coinpybara.UI.NameFit.Set(nameText, has ? p.name : searchingLabel);

            // Cả id lẫn nhân vật: ghế của mình luôn cùng id, đổi nhân vật ở Kho đồ rồi ghép lại phải hiện mặt mới.
            string id = has ? p.id + "|" + p.characterId : null;
            if (id == shownId) return;
            shownId = id;
            if (!has) return;
            avatar.sprite = Avatar(p.characterId);
            if (isActiveAndEnabled) StartCoroutine(Pop());
        }

        /// <summary>Ảnh mặt nhân vật (CharacterModelLibrary). Thiếu thì báo lỗi.</summary>
        public static Sprite Avatar(string characterId)
        {
            var lib = CharacterModelLibrary.Load();
            if (lib != null && lib.TryGet(characterId, out var e) && e.avatar != null) return e.avatar;
            Debug.LogError($"[MatchSeatView] Không có ảnh mặt cho nhân vật \"{characterId}\" trong Resources/{CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
            return null;
        }

        /// <summary>Đóng màn giữa lúc đang nảy: về cỡ thường, lần mở sau nảy lại từ đầu.</summary>
        private void OnDisable()
        {
            if (filled != null) filled.transform.localScale = Vector3.one;
            shownId = null;
        }

        /// <summary>Mockup: scale 0,6 → 1,08 (70%) → 1 trong 0,35 giây.</summary>
        private IEnumerator Pop()
        {
            var t = filled.transform;
            float e = 0f;
            while (e < 0.35f)
            {
                float k = e / 0.35f;
                float s = k < 0.7f ? Mathf.Lerp(0.6f, 1.08f, k / 0.7f) : Mathf.Lerp(1.08f, 1f, (k - 0.7f) / 0.3f);
                t.localScale = new Vector3(s, s, 1f);
                yield return null;
                e += Time.unscaledDeltaTime;
            }
            t.localScale = Vector3.one;
        }
    }
}
