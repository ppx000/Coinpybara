using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Chọn số bảo vật bằng cách bấm thẳng lên khay 3D (Figma Gameplay_TargetRelic), thay cho hàng nút số (ô được chọn tô sáng, không còn số):
    ///   • Máy gắp bảo vật — khay của chính bạn, ô CHƯA có tô sáng vàng, bấm là nhận;
    ///   • Huỷ giao dịch (bước chọn bảo vật) — khay của đối thủ, ô ĐÃ có tô sáng đỏ, bấm là huỷ.
    /// Màn hình tối đi trừ khay (HoleMask), khay có khung sáng, dưới cùng là dòng gợi ý.
    /// Không giới hạn thời gian, không có nút huỷ: phải chọn một.
    ///
    /// Ô được phép chọn được tô sáng ngay trên ô khay 3D (không còn số đè lên mô hình — user chốt 06/12/2026, ảnh 644);
    /// chạm ô hoặc mô hình đứng trên ô là chọn. Ô khay chiếu lên màn hình, cập nhật mỗi frame (đổi cỡ cửa sổ vẫn khớp).
    /// Script đặt trên [Canvas_TabletopUI].
    /// </summary>
    public class TraySelectView : MonoBehaviour
    {
        public static TraySelectView Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private HoleMask mask;
        [SerializeField] private TextMeshProUGUI hintText;

        [Tooltip("6 vung bam — o i ung voi bao vat i+1. Moi o: Button (vung bam trong suot) + khung 'Tile' chua anh nen 'Tile/Bg' (to sang o khay).")]
        [SerializeField] private List<Button> badges = new List<Button>();

        [Tooltip("Nen o so: chon de nhan (vang) / chon de huy (do)")]
        [SerializeField] private Sprite pickTile;
        [SerializeField] private Sprite destroyTile;

        [Tooltip("O sang rong hon khay bay nhieu moi phia (Figma 14)")]
        [SerializeField] private float holePadding = 14f;

        [Tooltip("Vung bam toi thieu moi canh (don vi canvas) de bam duoc tren dien thoai")]
        [SerializeField] private float minHit = 56f;

        [Tooltip("Vung bam keo len tren o khay bay nhieu lan chieu cao o (de bam trung mo hinh dung tren o)")]
        [SerializeField] private float modelReach = 1.6f;

        [Tooltip("Do dac cua to sang o khay: nhap nhay giua hai muc")]
        [SerializeField] private Vector2 glowAlpha = new Vector2(0.45f, 0.85f);
        [SerializeField] private float glowSpeed = 4f;

        [Tooltip("O sang no len tren mat o bay nhieu (don vi world) de bao ca cho tuong dung")]
        [SerializeField] private float statueReach = 1.2f;

        private readonly List<RectTransform> tiles = new List<RectTransform>();
        private readonly List<Image> tileImages = new List<Image>();
        private Player3DStation station;
        private readonly bool[] choosable = new bool[6];
        private int picked = -1;
        private bool waiting;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }

            foreach (var b in badges)
            {
                var tile = (b != null) ? b.transform.Find("Tile") as RectTransform : null;
                tiles.Add(tile);
                tileImages.Add(tile != null ? tile.Find("Bg")?.GetComponent<Image>() : null);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Hiện khay của <paramref name="owner"/> và chờ người chơi bấm một trong các số <paramref name="choices"/> (1–6).
        /// destroy = true: tô đỏ (huỷ bảo vật của đối thủ). Trả số qua onChosen, -1 nếu không dựng được bảng.
        /// </summary>
        public IEnumerator RequestRelic(PlayerController owner, List<int> choices, bool destroy, string hint, Action<int> onChosen, Func<bool> abort = null)
        {
            station = (owner != null) ? Player3DStation.Find(owner.playerId) : null;
            if (panel == null || mask == null || station == null || choices == null || choices.Count == 0)
            {
                Debug.LogError("[TraySelectView] Thieu bang chon tren khay hoac khong thay khay 3D cua " +
                               $"{(owner != null ? owner.playerName : "?")} — chay lai Coinpybara ▸ Dung Canvas UI / Dung san dau.");
                onChosen?.Invoke(-1);
                yield break;
            }

            for (int i = 0; i < 6; i++) choosable[i] = choices.Contains(i + 1);
            for (int i = 0; i < badges.Count; i++)
            {
                var b = badges[i];
                if (b == null) continue;
                b.onClick.RemoveAllListeners();
                int n = i + 1;
                b.onClick.AddListener(() => { picked = n; waiting = false; });
                b.gameObject.SetActive(i < 6 && choosable[i]);
                if (i < tileImages.Count && tileImages[i] != null)
                {
                    var s = destroy ? destroyTile : pickTile;
                    if (s != null) tileImages[i].sprite = s;
                }
            }
            if (hintText != null) hintText.text = hint;

            picked = -1;
            waiting = true;
            panel.SetActive(true);
            Layout();
            // abort (ván máy chủ): máy chủ đã chọn hộ lúc hết giờ → đóng bảng, trả -1.
            while (waiting && (abort == null || !abort())) yield return null;
            if (waiting) { waiting = false; picked = -1; }
            panel.SetActive(false);
            station = null;
            onChosen?.Invoke(picked);
        }

        private void LateUpdate()
        {
            if (waiting) Layout();
        }

        private void Layout()
        {
            var cam = Camera.main;
            if (cam == null || station == null) return;

            // Ô sáng bao 6 ô đá, nới lên chỗ tượng đứng. Tính theo ô (đứng yên) chứ không theo tượng (đang
            // xoay) — không thì mép ô sáng rung theo tượng.
            Bounds b = default;
            bool any = false;
            var cellsForBounds = station.trayRenderers;
            if (cellsForBounds != null)
                foreach (var r in cellsForBounds)
                {
                    if (r == null) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
            if (!any) return;
            b.Encapsulate(b.center + Vector3.up * (b.extents.y + statueReach));

            Rect screen = ScreenRect(cam, b);
            Rect hole = mask.ScreenToCanvas(screen);
            hole.xMin -= holePadding; hole.yMin -= holePadding;
            hole.xMax += holePadding; hole.yMax += holePadding;
            mask.Show(hole);

            // Khung ô khay (đứng yên) trên Canvas. Tô sáng vừa khít ô; vùng bấm ≥ minHit và kéo lên chỗ mô hình đứng,
            // cắt bớt khi chạm ô khác ở phía trên (khay trái/phải xếp dọc) để bấm không nhầm ô.
            var cells = station.relicCells;
            var rects = new Rect[6];
            var has = new bool[6];
            for (int i = 0; i < 6; i++)
            {
                if (cells == null || i >= cells.Count || cells[i] == null) continue;
                rects[i] = mask.ScreenToCanvas(ScreenRect(cam, cells[i].bounds));
                has[i] = true;
            }

            for (int i = 0; i < badges.Count && i < 6; i++)
            {
                var badge = badges[i];
                if (badge == null || !choosable[i] || !has[i]) continue;
                Rect cell = rects[i];
                float cw = Mathf.Max(minHit, cell.width);
                float chh = Mathf.Max(minHit, cell.height);
                Rect hit = Rect.MinMaxRect(cell.center.x - cw * 0.5f, cell.center.y - chh * 0.5f,
                                           cell.center.x + cw * 0.5f, cell.center.y + chh * 0.5f);
                float top = hit.yMax + cell.height * modelReach;
                for (int j = 0; j < 6; j++)
                {
                    if (j == i || !has[j]) continue;
                    var o = rects[j];
                    bool above = o.center.y > cell.center.y;
                    bool overlapX = Mathf.Abs(o.center.x - cell.center.x) < (o.width + cell.width) * 0.5f;
                    if (above && overlapX) top = Mathf.Min(top, Mathf.Max(hit.yMax, o.yMin));
                }
                hit.yMax = top;

                var rt = (RectTransform)badge.transform;
                // Neo giữa panel (cùng hệ toạ độ với canvasRect).
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = hit.size;
                rt.anchoredPosition = hit.center;
                var tile = (i < tiles.Count) ? tiles[i] : null;
                if (tile != null)
                {
                    tile.anchorMin = tile.anchorMax = tile.pivot = new Vector2(0.5f, 0.5f);
                    tile.sizeDelta = cell.size;
                    tile.anchoredPosition = cell.center - hit.center;
                }
            }

            // Nhấp nháy nhẹ cho ô tô sáng dễ thấy.
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * glowSpeed);
            float alpha = Mathf.Lerp(glowAlpha.x, glowAlpha.y, k);
            for (int i = 0; i < tileImages.Count && i < 6; i++)
                if (tileImages[i] != null) { var c = tileImages[i].color; c.a = alpha; tileImages[i].color = c; }
        }

        private static Rect ScreenRect(Camera cam, Bounds b)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 s = cam.WorldToScreenPoint(c);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
