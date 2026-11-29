using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.Core;
using Coinpybara.Player;
using Coinpybara.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Đổi <see cref="TutorialTarget"/> thành một khung chữ nhật TRÊN MÀN HÌNH (pixel) để overlay
    /// khoét sáng. Gọi mỗi frame, vì capybara đi lại và lá bài bay qua bay lại.
    ///
    /// Thứ tự tìm: TutorialAnchor cùng id (ghi đè) → tự tìm theo các manager có sẵn.
    /// Trả về false khi đối tượng chưa có hoặc đang tắt — bước hướng dẫn sẽ đợi nó hiện ra.
    /// </summary>
    public static class TutorialTargetResolver
    {
        private const string TabletopRoot = "[3D_Tabletop]";

        public static bool TryGetScreenRect(TutorialStep step, out Rect rect)
        {
            rect = default;
            if (step == null || step.highlightTarget == TutorialTarget.None) return false;

            string anchorId = (step.highlightTarget == TutorialTarget.Anchor)
                ? step.anchorId
                : step.highlightTarget.ToString();

            var anchor = TutorialAnchor.Find(anchorId);
            if (anchor != null) return TryRectOf(anchor.gameObject, out rect);
            if (step.highlightTarget == TutorialTarget.Anchor) return false;

            return TryRectOf(FindBuiltIn(step.highlightTarget), out rect);
        }

        private static GameObject FindBuiltIn(TutorialTarget target)
        {
            var ui = TabletopUIManager.Instance;
            switch (target)
            {
                case TutorialTarget.Arena:
                    return FindUnderTabletop("ArenaFloor");

                case TutorialTarget.DrawPile:
                {
                    var pile = FindUnderTabletop("DrawDeckPile");
                    if (pile != null) return pile;
                    var view = Object.FindObjectOfType<DeckPileView>();
                    return view != null ? view.gameObject : null;
                }

                case TutorialTarget.CurrentCard:
                    return (Card3DView.Instance != null && Card3DView.Instance.CardRootTransform != null)
                        ? Card3DView.Instance.CardRootTransform.gameObject : null;

                case TutorialTarget.MyCapybara:   return StationModel(HumanId());
                case TutorialTarget.BotCapybara:  return StationModel(BotId());
                case TutorialTarget.MyRelicTray:  return StationObject(HumanId());
                case TutorialTarget.BotRelicTray: return StationObject(BotId());

                case TutorialTarget.MyPlayerPanel:  return SlotObject(ui, HumanId());
                case TutorialTarget.BotPlayerPanel: return SlotObject(ui, BotId());
                case TutorialTarget.MyCoins:
                {
                    var slot = (ui != null) ? ui.GetSlotFor(HumanId()) : null;
                    return (slot != null && slot.CoinTextRect != null) ? slot.CoinTextRect.gameObject : null;
                }
                case TutorialTarget.BotCoins:
                {
                    var slot = (ui != null) ? ui.GetSlotFor(BotId()) : null;
                    return (slot != null && slot.CoinTextRect != null) ? slot.CoinTextRect.gameObject : null;
                }

                case TutorialTarget.Announcements:
                    return (ui != null && ui.AnnouncementRoot != null) ? ui.AnnouncementRoot.gameObject : null;
                case TutorialTarget.ChatLog:
                    // Nhật ký đang thu thì mở ngay (không hoạt ảnh) trước khi lấy khung, và khoá nút thu
                    // trong lúc bước này còn khoanh (TutorialOverlay hỏi mỗi frame).
                    if (ChatLogDrawer.Instance != null) ChatLogDrawer.Instance.HoldOpen();
                    return (ChatLogView.Instance != null) ? ChatLogView.Instance.Panel : null;
                case TutorialTarget.BidTimer:
                    // Đồng hồ đặt giá giờ là vạch thời gian quanh bảng góc của bạn (Figma Timed).
                    return SlotObject(ui, HumanId());

                case TutorialTarget.AuctionBar:  return (ui != null) ? ui.AuctionPanel : null;
                case TutorialTarget.BidControls: return (ui != null) ? ui.BidControls : null;
                case TutorialTarget.BidSlider:   return (ui != null && ui.BidSlider != null) ? ui.BidSlider.gameObject : null;
                case TutorialTarget.BidButton:   return (ui != null && ui.BidButton != null) ? ui.BidButton.gameObject : null;
                case TutorialTarget.PassButton:  return (ui != null && ui.PassButton != null) ? ui.PassButton.gameObject : null;
                case TutorialTarget.RollButton:
                    return (DiceRollPrompt.Instance != null && DiceRollPrompt.Instance.RollButton != null)
                        ? DiceRollPrompt.Instance.RollButton.gameObject : null;
            }
            return null;
        }

        // ============================================================
        //  NGƯỜI CHƠI / GHẾ
        // ============================================================

        private static int HumanId()
        {
            var players = (GameManager.Instance != null) ? GameManager.Instance.Players : null;
            var p = players?.Find(x => x != null && !x.isAI);
            return (p != null) ? p.playerId : 0;
        }

        /// <summary>Bot đầu tiên — màn hướng dẫn chỉ có 1 bot, ngồi ghế trên.</summary>
        private static int BotId()
        {
            var players = (GameManager.Instance != null) ? GameManager.Instance.Players : null;
            var p = players?.Find(x => x != null && x.isAI);
            return (p != null) ? p.playerId : -1;
        }

        private static GameObject StationObject(int playerId)
        {
            var st = Player3DStation.Find(playerId);
            return (st != null) ? st.gameObject : null;
        }

        private static GameObject StationModel(int playerId)
        {
            var st = Player3DStation.Find(playerId);
            return (st != null) ? st.playerModel : null;
        }

        private static GameObject SlotObject(TabletopUIManager ui, int playerId)
        {
            var slot = (ui != null) ? ui.GetSlotFor(playerId) : null;
            return (slot != null) ? slot.gameObject : null;
        }

        private static GameObject FindUnderTabletop(string child)
        {
            var root = GameObject.Find(TabletopRoot);
            var t = (root != null) ? root.transform.Find(child) : null;
            return (t != null) ? t.gameObject : null;
        }

        // ============================================================
        //  ĐỔI RA KHUNG MÀN HÌNH
        // ============================================================

        public static bool TryRectOf(GameObject go, out Rect rect)
        {
            rect = default;
            if (go == null || !go.activeInHierarchy) return false;

            if (go.transform is RectTransform rt) return TryUIRect(rt, out rect);
            return TryWorldRect(go, out rect);
        }

        private static readonly Vector3[] corners = new Vector3[4];

        private static bool TryUIRect(RectTransform rt, out Rect rect)
        {
            rect = default;
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;

            // Canvas Overlay: toạ độ world của góc CHÍNH LÀ pixel màn hình, camera = null.
            Camera cam = (canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : canvas.worldCamera;

            rt.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            // Scale = 0 (vd PlayerHudFollow giấu đi) thì coi như đang không hiện.
            if (max.x - min.x < 1f || max.y - min.y < 1f) return false;
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        private static bool TryWorldRect(GameObject go, out Rect rect)
        {
            rect = default;
            var cam = Camera.main;
            if (cam == null) return false;

            bool any = false;
            Bounds b = default;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer) continue;   // hạt bụi bay xa làm khung phình ra
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return false;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            Vector3 c = b.center, e = b.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x,
                                             (i & 2) == 0 ? -e.y : e.y,
                                             (i & 4) == 0 ? -e.z : e.z);
                Vector3 p = cam.WorldToScreenPoint(corner);
                if (p.z < 0f) continue;   // nằm sau lưng camera
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            if (min.x > max.x) return false;

            rect = Rect.MinMaxRect(Mathf.Max(0f, min.x), Mathf.Max(0f, min.y),
                                   Mathf.Min(Screen.width, max.x), Mathf.Min(Screen.height, max.y));
            return rect.width > 1f && rect.height > 1f;
        }
    }
}
