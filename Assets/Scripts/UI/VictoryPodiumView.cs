using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Màn thắng của ván thường (Figma Gameplay_Victory): bục xếp hạng 3D do Unity dựng, mô hình capy của từng
    /// người đứng trên bục theo hạng, số hạng và bảng tên màu ghế. Chạm bất kỳ đâu để về màn hình chính.
    ///
    /// Xếp hạng theo số bảo vật: người thắng (đủ 6) hạng 1; còn lại bằng bảo vật thì so xu, vẫn bằng thì theo
    /// thứ tự ghế (user chốt 04/11/2026). Không có nút Menu / Chơi lại, không có dòng tiêu đề.
    ///
    /// Cảnh bục nằm ở [Podium] (menu Coinpybara ▸ Dựng màn thắng), xa sân đấu. Camera bục vẽ vào RenderTexture,
    /// hiện qua <see cref="podiumImage"/> nằm trên lớp phủ tối. Số hạng / bảng tên đặt theo vị trí bục chiếu lên.
    /// Màn hướng dẫn có bảng kết quả riêng nên bỏ qua.
    ///
    /// Script đặt trên [Canvas_TabletopUI].
    /// </summary>
    public class VictoryPodiumView : MonoBehaviour
    {
        [Header("UI")]
        [Tooltip("Ca man thang — co Canvas rieng sort cao, phu len ca nut cai dat")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RawImage podiumImage;
        [SerializeField] private Button tapAnywhere;

        [Tooltip("So hang 1..4 (theo hang)")]
        [SerializeField] private RectTransform[] rankLabels = new RectTransform[4];
        [Tooltip("Bang ten 1..4 (theo hang): Image nen + TextMeshProUGUI con")]
        [SerializeField] private RectTransform[] namePlates = new RectTransform[4];
        [Tooltip("Nen bang ten theo ghe 0..3")]
        [SerializeField] private Sprite[] plateBySeat = new Sprite[4];

        [Header("Canh 3D (Dung man thang)")]
        [SerializeField] private Camera podiumCamera;
        [Tooltip("Bục theo hang 1..4 — an buc thua khi van it nguoi")]
        [SerializeField] private GameObject[] boxes = new GameObject[4];
        [Tooltip("Cho capy dung tren moi buc, theo hang")]
        [SerializeField] private Transform[] standPoints = new Transform[4];
        [Tooltip("Diem giua mat truoc buc (so hang), theo hang")]
        [SerializeField] private Transform[] rankPoints = new Transform[4];
        [Tooltip("Diem chan mat truoc buc (bang ten), theo hang")]
        [SerializeField] private Transform[] platePoints = new Transform[4];
        [Tooltip("Mo hinh capy theo ghe 0..3")]
        [SerializeField] private GameObject[] capyBySeat = new GameObject[4];

        private RenderTexture rt;
        private int shownRanks;

        // Căn giữa cụm bục đang dùng (ván 2–3 người) — user báo bục lệch 28/11/2026.
        private Vector3 camBasePos;
        private bool camBaseSet;

        // Kéo ngang để xoay capy gần ngón tay nhất (user chốt 30/11/2026: buông ra trôi thêm chút rồi đứng yên).
        private const float DegreesPerPixel = 0.4f;
        private const float InertiaKeep = 0.05f;
        private Transform spinTarget;
        private float spinVelocity;
        private bool spinHeld;
        private readonly List<PlayerController> shownOrder = new List<PlayerController>();

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            if (podiumCamera != null) podiumCamera.enabled = false;
            if (tapAnywhere != null)
            {
                tapAnywhere.onClick.RemoveAllListeners();
                tapAnywhere.onClick.AddListener(BackToMenu);
                // Kéo trên cùng object với nút: kéo thì Unity không tính là bấm → không về màn hình chính.
                var drag = tapAnywhere.gameObject.GetComponent<SpinDrag>() ?? tapAnywhere.gameObject.AddComponent<SpinDrag>();
                drag.view = this;
            }
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
        }

        private void OnDestroy()
        {
            MatchFeed.OnEvent -= HandleEvent;
            ReleaseTexture();
        }

        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            if (e is Coinpybara.Rules.GameWon w) Show(MatchFeed.Player(w.player));
        }

        /// <summary>
        /// Thay mô hình capy trên bục của ghế <paramref name="seat"/> (nhân vật đang dùng ở Cửa hàng).
        /// Giữ cách đặt như Dựng màn thắng: gốc ở chân, quay 180° cho capy nhìn vào máy quay bục.
        /// </summary>
        public void ReplaceSeatModel(int seat, GameObject modelPrefab)
        {
            if (seat < 0 || seat >= capyBySeat.Length || capyBySeat[seat] == null || modelPrefab == null) return;
            // Capy cưỡi mây (Dựng màn thắng từ 30/11/2026): model nằm dưới Rider, mây giữ nguyên. Bản dựng cũ: model ngay dưới ghế.
            var holder = capyBySeat[seat].transform;
            var rider = holder.Find("Rider");
            if (rider != null) holder = rider;
            for (int i = holder.childCount - 1; i >= 0; i--) Destroy(holder.GetChild(i).gameObject);
            var m = Instantiate(modelPrefab, holder);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            m.transform.localScale = Vector3.one;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }

        /// <summary>
        /// Người thắng đứng đầu; còn lại: nhiều bảo vật hơn, rồi nhiều xu hơn, rồi ghế nhỏ hơn — ván online xét số ghế MÁY CHỦ
        /// (GameManager.TieBreakSeat) cho khớp máy chủ và mọi máy cùng bàn (Server/worker/src/game/matchHost.ts computeResult).
        /// </summary>
        public static List<PlayerController> Rank(PlayerController winner, IEnumerable<PlayerController> players)
        {
            var gm = GameManager.Instance;
            var rest = players.Where(p => p != null && p != winner)
                              .OrderByDescending(p => p.RelicCount)
                              .ThenByDescending(p => p.Coins)
                              .ThenBy(p => gm != null ? gm.TieBreakSeat(p.playerId) : p.playerId);
            var list = new List<PlayerController>();
            if (winner != null) list.Add(winner);
            list.AddRange(rest);
            return list;
        }

        private void Show(PlayerController winner)
        {
            if (Tutorial.TutorialManager.IsActive) return;   // màn hướng dẫn có bảng kết quả riêng
            if (panel == null || podiumCamera == null)
            {
                Debug.LogError("[VictoryPodiumView] Chua dung man thang — chay Coinpybara ▸ Dung man thang roi Dung Canvas UI.");
                return;
            }

            Coinpybara.Analytics.GameAnalytics.Screen("match_result");
            var order = Rank(winner, GameManager.Instance != null ? GameManager.Instance.Players : new List<PlayerController>());
            shownRanks = Mathf.Min(order.Count, 4);

            foreach (var c in capyBySeat) if (c != null) c.SetActive(false);
            for (int r = 0; r < 4; r++)
            {
                bool used = r < shownRanks;
                if (r < boxes.Length && boxes[r] != null) boxes[r].SetActive(used);
                if (r < rankLabels.Length && rankLabels[r] != null) rankLabels[r].gameObject.SetActive(used);
                if (r < namePlates.Length && namePlates[r] != null) namePlates[r].gameObject.SetActive(used);
                if (!used) continue;

                var p = order[r];
                int seat = Mathf.Clamp(p.playerId, 0, 3);
                var capy = (seat < capyBySeat.Length) ? capyBySeat[seat] : null;
                if (capy != null && r < standPoints.Length && standPoints[r] != null)
                {
                    capy.transform.SetParent(standPoints[r], false);
                    capy.transform.localPosition = Vector3.zero;
                    capy.transform.localRotation = Quaternion.identity;
                    capy.SetActive(true);
                }

                var plate = namePlates[r];
                if (plate != null)
                {
                    var bg = plate.GetComponent<Image>();
                    if (bg != null && seat < plateBySeat.Length && plateBySeat[seat] != null) bg.sprite = plateBySeat[seat];
                    var name = plate.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (name != null) NameFit.Set(name, p.playerName);   // Figma: không kèm "(BẠN)"
                }
            }

            CenterCamera();
            shownOrder.Clear();
            shownOrder.AddRange(order.Take(shownRanks));
            EnsureTexture();
            podiumCamera.enabled = true;
            panel.SetActive(true);
            PlaceLabels();
            Coinpybara.Audio.MatchAudio.Podium(shownRanks);   // mỗi bậc một tiếng trống, hạng thấp trước (podium_step)
        }

        /// <summary>Dời máy quay ngang cho cụm bục đang dùng nằm giữa (bục thừa bị ẩn khi ván ít người).</summary>
        private void CenterCamera()
        {
            if (!camBaseSet) { camBasePos = podiumCamera.transform.position; camBaseSet = true; }
            float all = 0f, used = 0f;
            int na = 0, nu = 0;
            for (int r = 0; r < boxes.Length; r++)
            {
                if (boxes[r] == null) continue;
                float x = boxes[r].transform.position.x;
                all += x; na++;
                if (r < shownRanks) { used += x; nu++; }
            }
            podiumCamera.transform.position = camBasePos + (na > 0 && nu > 0 ? new Vector3(used / nu - all / na, 0f, 0f) : Vector3.zero);
        }

        // ---------- Kéo xoay capy ----------

        private sealed class SpinDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public VictoryPodiumView view;
            public void OnBeginDrag(PointerEventData e) => view?.BeginSpin(e.position);
            public void OnDrag(PointerEventData e) => view?.Spin(e.delta.x);
            public void OnEndDrag(PointerEventData e) => view?.EndSpin();
        }

        /// <summary>Chọn capy có chỗ đứng gần ngón tay nhất (theo chiều ngang trên ảnh bục).</summary>
        private void BeginSpin(Vector2 screen)
        {
            spinTarget = null;
            var area = podiumImage != null ? podiumImage.rectTransform : panel.transform as RectTransform;
            if (area == null || podiumCamera == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out var local)) return;
            Rect a = area.rect;
            float vx = (local.x - a.xMin) / Mathf.Max(1f, a.width);
            float best = float.MaxValue;
            for (int r = 0; r < shownRanks && r < standPoints.Length && r < shownOrder.Count; r++)
            {
                if (standPoints[r] == null) continue;
                float d = Mathf.Abs(podiumCamera.WorldToViewportPoint(standPoints[r].position).x - vx);
                int seat = Mathf.Clamp(shownOrder[r].playerId, 0, 3);
                var capy = seat < capyBySeat.Length ? capyBySeat[seat] : null;
                if (capy != null && d < best) { best = d; spinTarget = capy.transform; }
            }
            spinVelocity = 0f;
            spinHeld = spinTarget != null;
        }

        private void Spin(float dxPixels)
        {
            if (spinTarget == null) return;
            float step = -dxPixels * DegreesPerPixel;
            spinTarget.Rotate(0f, step, 0f, Space.Self);
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) spinVelocity = step / dt;
        }

        private void EndSpin() => spinHeld = false;

        private void Update()
        {
            if (spinTarget == null || spinHeld) return;
            float dt = Time.unscaledDeltaTime;
            if (Mathf.Abs(spinVelocity) <= 1f) { spinVelocity = 0f; return; }
            spinTarget.Rotate(0f, spinVelocity * dt, 0f, Space.Self);
            spinVelocity *= Mathf.Pow(InertiaKeep, dt);
        }

        private void LateUpdate()
        {
            if (panel == null || !panel.activeSelf) return;
            EnsureTexture();   // cửa sổ đổi cỡ thì dựng lại ảnh cho nét
            PlaceLabels();
        }

        private void EnsureTexture()
        {
            int w = Mathf.Max(16, Screen.width), h = Mathf.Max(16, Screen.height);
            if (rt != null && rt.width == w && rt.height == h) return;
            ReleaseTexture();
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "PodiumRT" };
            podiumCamera.targetTexture = rt;
            if (podiumImage != null) podiumImage.texture = rt;
        }

        private void ReleaseTexture()
        {
            if (rt == null) return;
            if (podiumCamera != null) podiumCamera.targetTexture = null;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        /// <summary>Đặt số hạng và bảng tên đúng chỗ bục trên ảnh (ảnh phủ kín panel nên viewport = panel).</summary>
        private void PlaceLabels()
        {
            var area = podiumImage != null ? podiumImage.rectTransform : panel.transform as RectTransform;
            if (area == null) return;
            Rect a = area.rect;
            for (int r = 0; r < shownRanks; r++)
            {
                Follow(rankLabels, rankPoints, r, area, a);
                Follow(namePlates, platePoints, r, area, a);
            }
        }

        private void Follow(RectTransform[] uis, Transform[] points, int r, RectTransform area, Rect a)
        {
            if (r >= uis.Length || r >= points.Length || uis[r] == null || points[r] == null) return;
            Vector3 v = podiumCamera.WorldToViewportPoint(points[r].position);
            Vector2 local = new Vector2(a.xMin + v.x * a.width, a.yMin + v.y * a.height);
            Vector3 world = area.TransformPoint(local);
            uis[r].position = world;
        }

        private void BackToMenu()
        {
            if (Tutorial.TutorialManager.Instance == null)
            {
                Debug.LogError("[VictoryPodiumView] Khong co TutorialManager trong scene — khong ve duoc man hinh chinh.");
                return;
            }
            Tutorial.TutorialManager.Instance.GoToMenu();
        }
    }
}
