using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Capy chạy trên thanh loading: flipbook sprite + chuyển động nảy/co giãn tính bằng công thức.
    /// Object này (pivot ở chân) do <see cref="LoadingBarView"/> đặt theo X; con <c>body</c> (pivot cũng ở chân)
    /// nhận độ cao theo Y và scale co giãn.
    ///
    /// Chuyển động tính theo vị trí liên tục trong vòng chạy (frame + phần đã trôi của frame), nên mượt ở mọi
    /// tốc độ khung hình dù sprite chỉ đổi 12.5 lần/giây. Đổi <see cref="style"/> ngay lúc đang Play để so.
    /// Tốc độ chạy theo tốc độ thanh: thanh đứng thì capy chạy chậm tại chỗ chứ không đứng hình.
    /// </summary>
    public class CapyRunner : MonoBehaviour
    {
        public enum JumpStyle
        {
            /// <summary>Không nảy thêm, chỉ có độ bay vẽ sẵn trong sprite.</summary>
            None,
            /// <summary>Mỗi vòng một cú nhảy theo trọng lực: parabol, dẹt khi chạm đất, nhún lấy đà.</summary>
            Hop,
            /// <summary>Nhún nhẹ theo bước chân, nhiều nhịp nhỏ mỗi vòng.</summary>
            Trot,
        }

        [SerializeField] private Image body;
        [Tooltip("Các frame chạy theo thứ tự Capy_Run_01, 02…")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("Số frame mỗi giây ở tốc độ 1× (12.5 = 80ms/frame, giống prototype Figma).")]
        [SerializeField] private float fps = 12.5f;

        [Header("Kiểu nhảy — đổi được lúc đang Play")]
        [SerializeField] private JumpStyle style = JumpStyle.Hop;
        [Tooltip("Bật/tắt co giãn (dẹt khi chạm đất, dài ra khi bay) cho mọi kiểu.")]
        [SerializeField] private bool squashStretch = true;

        [Header("Hop — nhảy theo trọng lực")]
        [Tooltip("Độ cao đỉnh cú nhảy (px ở 1080p), cộng vào độ bay vẽ sẵn trong sprite.")]
        [SerializeField] private float hopHeight = 36f;
        [Tooltip("Lúc rời đất, tính theo số frame (3.5 = giữa frame 03).")]
        [SerializeField] private float takeoffFrame = 3.5f;
        [Tooltip("Lúc chạm đất, tính theo số frame (9.5 = giữa frame 09). Đỉnh nằm giữa lúc rời đất và lúc chạm đất.")]
        [SerializeField] private float landFrame = 9.5f;
        [Tooltip("Độ dẹt khi chạm đất (0.05 = thấp đi 5%, bè ra tương ứng).")]
        [SerializeField] private float landSquash = 0.05f;
        [Tooltip("Số frame để hết dẹt sau khi chạm đất.")]
        [SerializeField] private float landRecoverFrames = 1.5f;
        [Tooltip("Độ nhún lấy đà ngay trước khi rời đất.")]
        [SerializeField] private float anticipationSquash = 0.025f;
        [SerializeField] private float anticipationFrames = 1.5f;
        [Tooltip("Độ dài ra khi bay nhanh (lúc vừa rời đất và sắp chạm đất); ở đỉnh thì về bình thường.")]
        [SerializeField] private float airStretch = 0.03f;

        [Header("Trot — nhún theo bước chân")]
        [Tooltip("Độ cao mỗi nhịp nhún (px ở 1080p).")]
        [SerializeField] private float trotHeight = 6f;
        [Tooltip("Số nhịp nhún mỗi vòng 12 frame.")]
        [SerializeField] private int trotBounces = 2;
        [Tooltip("Dịch nhịp nhún cho khớp lúc chân chạm đất (0..1 của một nhịp).")]
        [Range(0f, 1f)]
        [SerializeField] private float trotPhase = 0f;
        [Tooltip("Độ dẹt lúc chạm đất mỗi nhịp.")]
        [SerializeField] private float trotSquash = 0.03f;

        [Header("Tốc độ theo thanh")]
        [Tooltip("Tốc độ animation khi thanh đứng yên / khi thanh chạy nhanh nhất.")]
        [SerializeField] private float slowestSpeed = 0.4f, fastestSpeed = 1.5f;

        private RectTransform rect;
        private int frame;
        private float frameTimer;   // 0..1: đã đi được bao nhiêu phần thời gian của frame hiện tại
        private float animSpeed;

        private void Awake()
        {
            rect = (RectTransform)transform;
            animSpeed = slowestSpeed;
            ShowFrame(0);
            ApplyMotion();
        }

        /// <summary>Vị trí chân capy trong hệ toạ độ của thanh.</summary>
        public void SetPosition(Vector2 feet)
        {
            if (rect == null) rect = (RectTransform)transform;
            rect.anchoredPosition = feet;
        }

        /// <summary>ratio = vận tốc thanh / vận tốc tối đa (0..1).</summary>
        public void SetSpeedRatio(float ratio) => animSpeed = Mathf.Lerp(slowestSpeed, fastestSpeed, ratio);

        private void Update()
        {
            if (body == null || frames == null || frames.Length == 0) return;

            frameTimer += LoadingClock.Delta * fps * animSpeed;
            if (frameTimer >= 1f)
            {
                int advance = (int)frameTimer;
                frameTimer -= advance;
                ShowFrame((frame + advance) % frames.Length);
            }
            ApplyMotion();
        }

        private void ShowFrame(int index)
        {
            if (body == null || frames == null || frames.Length == 0) return;
            frame = index;
            body.sprite = frames[index];
        }

        private void ApplyMotion()
        {
            if (body == null) return;
            int n = frames != null && frames.Length > 0 ? frames.Length : 1;
            float f = frame + frameTimer;   // vị trí trong vòng chạy, 0..n (0 = đầu frame 01)

            float y = 0f;
            float sy = 0f;   // > 0: dài ra theo chiều dọc, < 0: dẹt xuống
            switch (style)
            {
                case JumpStyle.Hop: Hop(f, n, out y, out sy); break;
                case JumpStyle.Trot: Trot(f, n, out y, out sy); break;
            }

            body.rectTransform.anchoredPosition = new Vector2(0f, y);
            if (!squashStretch) sy = 0f;
            // Giữ thể tích: cao lên bao nhiêu thì hẹp lại bấy nhiêu.
            body.rectTransform.localScale = new Vector3(1f / (1f + sy), 1f + sy, 1f);
        }

        private void Hop(float f, int n, out float y, out float sy)
        {
            y = 0f;
            sy = 0f;
            float t0 = takeoffFrame - 1f, t1 = landFrame - 1f;   // đổi số frame (bắt đầu từ 1) sang vị trí 0..n
            float air = t1 - t0;
            if (air <= 0f || air >= n) return;

            float u = Wrap(f - t0, n) / air;   // 0..1 khi đang bay
            if (u < 1f)
            {
                y = hopHeight * 4f * u * (1f - u);   // parabol: lên chậm dần, lơ lửng ở đỉnh, rơi nhanh dần
                // Dài ra theo tốc độ rơi/bay; vào dần trong 15% đầu để không giật ngay lúc rời đất.
                sy = airStretch * Mathf.Abs(1f - 2f * u) * Mathf.Clamp01(u / 0.15f);
                return;
            }

            float sinceLand = Wrap(f - t1, n);
            if (landRecoverFrames > 0f && sinceLand < landRecoverFrames)
            {
                float k = 1f - sinceLand / landRecoverFrames;
                sy -= landSquash * k * k;   // dẹt mạnh ngay lúc chạm đất rồi bật lại nhanh
            }
            float untilTakeoff = Wrap(t0 - f, n);
            if (anticipationFrames > 0f && untilTakeoff < anticipationFrames)
            {
                float k = 1f - untilTakeoff / anticipationFrames;
                sy -= anticipationSquash * Mathf.Sin(Mathf.PI * k);   // nhún xuống rồi duỗi lại đúng lúc rời đất
            }
        }

        private void Trot(float f, int n, out float y, out float sy)
        {
            float phase = f / n * Mathf.Max(1, trotBounces) + trotPhase;
            float s = Mathf.Abs(Mathf.Sin(Mathf.PI * phase));   // 0 lúc chạm đất, 1 ở đỉnh nhịp
            y = trotHeight * s;
            float ground = 1f - s;
            sy = -trotSquash * ground * ground * ground;
        }

        private static float Wrap(float x, int n) => ((x % n) + n) % n;
    }
}
