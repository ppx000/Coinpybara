using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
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

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            if (podiumCamera != null) podiumCamera.enabled = false;
            if (tapAnywhere != null)
            {
                tapAnywhere.onClick.RemoveAllListeners();
                tapAnywhere.onClick.AddListener(BackToMenu);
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
            var holder = capyBySeat[seat].transform;
            for (int i = holder.childCount - 1; i >= 0; i--) Destroy(holder.GetChild(i).gameObject);
            var m = Instantiate(modelPrefab, holder);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            m.transform.localScale = Vector3.one;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }

        /// <summary>Người thắng đứng đầu; còn lại: nhiều bảo vật hơn, rồi nhiều xu hơn, rồi ghế nhỏ hơn.</summary>
        public static List<PlayerController> Rank(PlayerController winner, IEnumerable<PlayerController> players)
        {
            var rest = players.Where(p => p != null && p != winner)
                              .OrderByDescending(p => p.RelicCount)
                              .ThenByDescending(p => p.Coins)
                              .ThenBy(p => p.playerId);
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
                    if (name != null) name.text = p.playerName;   // Figma: không kèm "(BẠN)"
                }
            }

            EnsureTexture();
            podiumCamera.enabled = true;
            panel.SetActive(true);
            PlaceLabels();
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
