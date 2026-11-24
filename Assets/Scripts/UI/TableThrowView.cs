using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Phần chung của xúc xắc và đồng xu ném xuống bàn (Dice3DView, CoinFlip3DView). Khối bay LIỀN MẠCH từ
    /// ngay sau bảng góc của người tung (canvas vẽ đè lên nên như chui ra từ sau bảng), rơi xuống bàn, nảy,
    /// lăn rồi nằm phẳng — rồi xoay RUỘT cho mặt kết quả ngửa lên.
    ///
    /// Cú ném chỉ lấy từ thư viện BAKE sẵn (Resources/Throws, menu Coinpybara ▸ Bake cú ném): bốc ngẫu nhiên
    /// một cú của đúng góc này. Lúc bake đã loại mọi cú chạm chồng bài / chỗ lá bài, nên không phải lọc gì.
    /// Bỏ mô phỏng tại chỗ và đường vẽ sẵn (03/11/2026). Thiếu file bake thì báo lỗi, không ném.
    /// Điểm xuất phát thật (theo bảng góc trên màn hình này) lệch chút so với lúc bake — phần lệch được kéo dần
    /// về 0 trong startBlendSeconds đầu, lúc khối còn ở trên cao.
    ///
    /// Nằm phẳng là báo ThrowSync ngay: DiceManager / CoinFlipManager lộ kết quả đúng lúc đó, không đợi mốc cố định.
    ///
    /// Ô nào đã nằm trong scene thì đổi mặc định trong code không có tác dụng — muốn đổi thì đổi tên ô.
    /// </summary>
    public abstract class TableThrowView : MonoBehaviour
    {
        [Header("Xuat phat sau bang goc")]
        [Tooltip("Diem xuat phat nam tren duong ngam qua bang goc, o do cao nay so voi mat ban. Canvas ve de len " +
                 "canh 3D nen khoi nhu chui ra tu sau bang goc.")]
        [SerializeField] protected float startHeight = 4f;

        [Tooltip("Cu bake bat dau o diem hoi khac diem xuat phat that — keo phan lech ve 0 trong bay nhieu giay dau")]
        [SerializeField] protected float startBlendSeconds = 0.45f;

        [Tooltip("Phat lai nhanh hon bay nhieu lan so voi mo phong (1 = dung toc do mo phong)")]
        [SerializeField] protected float playbackSpeed = 1.2f;

        [Header("San (doc tu ArenaFloor neu co)")]
        [SerializeField] protected float fieldHalfSize = 5f;
        [SerializeField] protected float floorTopY = 0.1f;
        [Tooltip("Luc nao cung phai cach mep san it nhat bay nhieu")]
        [SerializeField] protected float edgeMargin = 0.7f;

        [Header("Nhip")]
        [Tooltip("Co cu khac dang cho thi nam yen it nhat bay nhieu giay roi moi thu ve")]
        [SerializeField] protected float minHoldSeconds = 0.6f;
        [Tooltip("Nam yen bay nhieu giay sau khi dung (ket qua lo ngay luc dung) roi moi thu ve")]
        [SerializeField] protected float holdAfterSettle = 1.0f;
        [SerializeField] protected float vanishSeconds = 0.2f;

        // ---------- Lớp con khai ----------

        /// <summary>Khuôn mô hình (con của Main Camera), nhân bản một lần ra sân.</summary>
        protected abstract GameObject Template { get; }

        /// <summary>Phóng khuôn bao nhiêu lần khi nằm trên sân.</summary>
        protected abstract float VisualScale { get; }

        /// <summary>Bộ số vật lý (ô serialize của lớp con — mỗi lớp một mặc định riêng).</summary>
        protected abstract DiceThrowPlanner.Settings Physics { get; }

        /// <summary>Đắp cỡ thật của khối vào bộ số trước khi dựng sân ảo.</summary>
        protected abstract void PrepareSettings(DiceThrowPlanner.Settings s);

        /// <summary>Xoay ruột sao cho mặt <paramref name="value"/> nằm đúng chỗ mặt <paramref name="landedFace"/>.</summary>
        protected abstract Quaternion ModelRotation(int value, int landedFace);

        /// <summary>Tên file thư viện bake: Resources/Throws/&lt;tên&gt;.bytes.</summary>
        public abstract string LibraryName { get; }

        /// <summary>Loại khối — để ThrowSync báo đúng bên chờ (xúc xắc / đồng xu).</summary>
        protected abstract ThrowSync.Kind Kind { get; }

        /// <summary>Ngay trước mỗi lần ném (khối đã có trong <see cref="model"/>): đổi vẻ ngoài theo người tung.</summary>
        protected virtual void BeforeThrow(PlayerController player) { }

        /// <summary>Khối vừa nằm phẳng, mặt trên là <paramref name="value"/> (cùng khung báo ThrowSync.Settled).</summary>
        protected virtual void OnSettled(PlayerController player, int value) { }

        // ---------- Trạng thái ----------

        private struct Throw
        {
            public PlayerController player;
            public int value;
        }

        private readonly Queue<Throw> pending = new Queue<Throw>();
        private Coroutine routine;

        protected Transform visual;   // vị trí + góc xoay của cả khối
        protected Transform model;    // ruột: xoay để đúng mặt, phóng to / thu nhỏ
        private bool fieldMeasured;

        private ThrowLibrary library;
        private bool libraryLoaded;

        protected virtual void Awake()
        {
            if (Template != null) Template.SetActive(false);   // bản gốc dưới camera chỉ là khuôn
        }

        protected virtual void OnDestroy()
        {
            if (visual != null) Destroy(visual.gameObject);
        }

        /// <summary>Xếp thêm một lần ném vào hàng đợi. Cục trước thu về xong mới ném cục này.</summary>
        protected void Enqueue(PlayerController player, int value)
        {
            if (Template == null) return;
            ThrowSync.Begin(Kind);   // từ giờ tới lúc nằm phẳng, bên tung phải chờ
            pending.Enqueue(new Throw { player = player, value = value });
            if (routine == null) routine = StartCoroutine(DrainQueueRoutine());
        }

        private IEnumerator DrainQueueRoutine()
        {
            // Giữ chốt suốt chuỗi ném: GameManager đợi xem xong rồi mới sang lượt.
            PresentationGate.Acquire();
            try
            {
                while (pending.Count > 0) yield return ThrowRoutine(pending.Dequeue());
            }
            finally
            {
                PresentationGate.Release();
                routine = null;
            }
        }

        // ============================================================
        //  MOT LAN NEM
        // ============================================================

        private IEnumerator ThrowRoutine(Throw th)
        {
            bool signaled = false;
            try
            {
                if (!EnsureVisual()) yield break;
                BeforeThrow(th.player);
                MeasureField();
                PrepareSettings(Physics);   // bộ số phải mang cỡ thật của khối (mặt ngửa, độ cao lúc nằm)
                EnsureLibrary();

                Vector3 cornerOnFloor = ThrowerCornerOnFloor(th.player, out Vector3? start);
                var baked = PickBaked(cornerOnFloor);
                if (baked == null)
                {
                    // Báo lỗi rồi bỏ lượt ném, không throw: coroutine con văng exception thì DrainQueueRoutine
                    // không chạy finally, PresentationGate kẹt và ván đứng.
                    Debug.LogError($"[{GetType().Name}] Không có cú bake nào cho góc này — thiếu / hỏng " +
                                   $"Resources/Throws/{LibraryName}.bytes. Chạy Coinpybara ▸ Bake cú ném xúc xắc + đồng xu.");
                    yield break;
                }

                Vector3 offset = start.HasValue ? start.Value - baked.Start : Vector3.zero;
                visual.gameObject.SetActive(true);
                yield return Playback(baked.pos, baked.rot, baked.Rest, library.Step, th.value, offset);

                // Nằm phẳng rồi: báo cho bên tung lộ kết quả ngay.
                ThrowSync.Settled(Kind);
                signaled = true;
                OnSettled(th.player, th.value);

                // Nằm yên cho người chơi đọc; có cục khác đang chờ thì thu về sớm hơn.
                float settledAt = Time.time;
                while (true)
                {
                    float e = Time.time - settledAt;
                    if (e >= holdAfterSettle || (pending.Count > 0 && e >= minHoldSeconds)) break;
                    yield return null;
                }

                // Thu về
                float t = 0f;
                while (t < vanishSeconds)
                {
                    t += Time.deltaTime;
                    model.localScale = Vector3.one * VisualScale * (1f - Mathf.Clamp01(t / vanishSeconds));
                    yield return null;
                }
                visual.gameObject.SetActive(false);
                model.localScale = Vector3.one * VisualScale;
            }
            finally
            {
                // Lỡ thoát giữa chừng (thiếu khuôn...) thì vẫn phải nhả bên đang chờ.
                if (!signaled) ThrowSync.Settled(Kind);
            }
        }

        /// <summary>
        /// Phát lại một cú bake tới khung rest, nhanh gấp playbackSpeed. startOffset được kéo dần về 0 trong
        /// startBlendSeconds đầu. Cuối cùng nắn vài độ còn lệch để mặt trên thẳng tuyệt đối.
        /// </summary>
        private IEnumerator Playback(IList<Vector3> pos, IList<Quaternion> rot, int rest, float step, int value,
                                     Vector3 startOffset)
        {
            var shape = Physics;
            rest = Mathf.Clamp(rest, 1, pos.Count - 1);

            Quaternion endRot = rot[rest];
            int landed = shape.Up(endRot);
            Quaternion restRot = Quaternion.FromToRotation(endRot * shape.Normal(landed), Vector3.up) * endRot;
            Vector3 restPos = pos[rest];
            restPos.y = floorTopY + shape.RestHalfHeight;

            // Xoay ruột để mặt kết quả nằm đúng chỗ mặt đang ngửa. Ném từ sau bảng góc nên đủ cỡ sẵn.
            model.localRotation = ModelRotation(value, landed);
            model.localScale = Vector3.one * VisualScale;

            float duration = rest * step;
            float speed = Mathf.Max(0.1f, playbackSpeed);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime * speed;
                float f = Mathf.Clamp(t / step, 0f, rest - 0.0001f);
                int i = (int)f;
                float k = f - i;
                float blend = (startBlendSeconds > 0f) ? 1f - Mathf.SmoothStep(0f, 1f, t / startBlendSeconds) : 0f;
                visual.SetPositionAndRotation(Vector3.Lerp(pos[i], pos[i + 1], k) + startOffset * blend,
                                              Quaternion.Slerp(rot[i], rot[i + 1], k));
                yield return null;
            }

            // Nắn nốt vài độ còn lệch
            Vector3 p0 = visual.position;
            Quaternion r0 = visual.rotation;
            const float settle = 0.05f;
            t = 0f;
            while (t < settle)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / settle);
                visual.SetPositionAndRotation(Vector3.Lerp(p0, restPos, k), Quaternion.Slerp(r0, restRot, k));
                yield return null;
            }
            visual.SetPositionAndRotation(restPos, restRot);
        }

        // ============================================================
        //  THU VIEN BAKE
        // ============================================================

        private void EnsureLibrary()
        {
            if (libraryLoaded) return;
            libraryLoaded = true;
            library = ThrowLibrary.Load(LibraryName);
        }

        /// <summary>Bốc ngẫu nhiên một cú bake của góc này. Null nếu không có thư viện.</summary>
        private ThrowLibrary.Entry PickBaked(Vector3 cornerOnFloor)
        {
            if (library == null) return null;
            var list = library.byCorner[ThrowLibrary.CornerIndex(cornerOnFloor)];
            return (list.Count > 0) ? list[Random.Range(0, list.Count)] : null;
        }

        /// <summary>
        /// Cho menu Bake: bộ số đã đắp cỡ thật của khối và của sân, cùng độ cao xuất phát và lề mép.
        /// </summary>
        public DiceThrowPlanner.Settings PrepareBakeSettings(out float startHeightOut, out float edgeMarginOut)
        {
            MeasureField();
            var s = Physics;
            s.fieldHalfSize = fieldHalfSize;
            s.floorTopY = floorTopY;
            s.edgeMargin = edgeMargin;
            PrepareSettings(s);
            startHeightOut = startHeight;
            edgeMarginOut = edgeMargin;
            return s;
        }

        // ============================================================
        //  DUNG SAN
        // ============================================================

        private bool EnsureVisual()
        {
            if (visual != null) return true;
            if (Template == null) return false;

            visual = new GameObject($"Thrown_{Template.name}").transform;
            var m = Instantiate(Template, visual, false);
            m.name = "Model";
            m.SetActive(true);
            model = m.transform;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one * VisualScale;

            // Bỏ collider của khuôn: trên sân chỉ để nhìn, không được chắn tia chạm.
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);

            visual.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Đo sân thật nếu có, để đổi cỡ sân trong ArenaBuilder thì tự theo.</summary>
        private void MeasureField()
        {
            if (fieldMeasured) return;
            fieldMeasured = true;
            var floorGo = GameObject.Find("ArenaFloor");
            var floorR = (floorGo != null) ? floorGo.GetComponent<Renderer>() : null;
            if (floorR == null) return;
            fieldHalfSize = Mathf.Min(floorR.bounds.extents.x, floorR.bounds.extents.z);
            floorTopY = floorR.bounds.max.y;
        }

        /// <summary>
        /// Góc sân phía người tung: chỗ đường ngắm từ camera qua bảng góc của người đó cắt mặt sân (chưa kéo
        /// vào trong). Không có bảng góc thì lấy chỗ capy của người đó đứng.
        /// </summary>
        /// <param name="startBehindPanel">
        /// Điểm xuất phát: trên chính đường ngắm đó, ở độ cao startHeight — trên màn hình nó nằm đúng sau bảng góc.
        /// Null nếu không có bảng góc.
        /// </param>
        private Vector3 ThrowerCornerOnFloor(PlayerController player, out Vector3? startBehindPanel)
        {
            startBehindPanel = null;
            var cam = Camera.main;
            var slot = (player != null && TabletopUIManager.Instance != null)
                ? TabletopUIManager.Instance.GetSlotFor(player.playerId) : null;

            if (cam != null && slot != null)
            {
                var rt = (RectTransform)slot.transform;
                var canvas = slot.GetComponentInParent<Canvas>();
                Camera uiCam = (canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    ? null : canvas.rootCanvas.worldCamera;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCam, rt.TransformPoint(rt.rect.center));

                var ray = cam.ScreenPointToRay(screen);
                var startPlane = new Plane(Vector3.up, new Vector3(0f, floorTopY + startHeight, 0f));
                if (startPlane.Raycast(ray, out float hs)) startBehindPanel = ray.GetPoint(hs);

                var floor = new Plane(Vector3.up, new Vector3(0f, floorTopY, 0f));
                if (floor.Raycast(ray, out float hit)) return ray.GetPoint(hit);
                // Đường ngắm không chạm sàn (bảng góc ở quá cao): lấy hướng ngang của nó.
                return new Vector3(ray.direction.x, 0f, ray.direction.z) * (fieldHalfSize * 4f);
            }

            var station = (player != null) ? Player3DStation.Find(player.playerId) : null;
            return (station != null) ? station.HomeAnchor.position : Vector3.zero;
        }
    }
}
