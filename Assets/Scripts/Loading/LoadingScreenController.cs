using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Điều phối màn Loading: chạy ngầm song song các <see cref="ILoadStep"/>, cho thanh chạy đều trong
    /// <see cref="fillSeconds"/> (không theo tiến độ thật, để capy chạy một nhịp không giật), đổi dòng trạng thái
    /// theo thời gian, đổi câu mẹo mỗi lần chạm màn hình, rồi chuyển thẳng sang scene kế tiếp (không lớp phủ).
    /// Scene dựng bằng Coinpybara ▸ Dựng dữ liệu Hướng dẫn (LoadingBuilder).
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private LoadingBarView bar;
        [Tooltip("Dòng trạng thái ngay dưới thanh.")]
        [SerializeField] private FadingText statusText;
        [Tooltip("Câu mẹo ở đáy màn hình.")]
        [SerializeField] private FadingText tipText;
        [SerializeField] private TextMeshProUGUI versionText;
        [SerializeField] private LoadingTips texts;

        [Header("Chuyển cảnh")]
        [SerializeField] private string nextScene = "MainMenu";
        [Tooltip("Thanh chạy đều từ 0 đến 100% trong ngần này giây, không theo tiến độ load thật — " +
                 "capy chạy một nhịp, không giật. Dưới 1/maxSpeed của LoadingBarView (~1.7s) thì thanh không theo kịp.")]
        [SerializeField] private float fillSeconds = 2.5f;
        [Tooltip("Load thật chưa xong khi thanh tới mức này thì thanh dừng lại chờ (capy chạy chậm tại chỗ).")]
        [Range(0f, 1f)]
        [SerializeField] private float holdAt = 0.99f;
        [Tooltip("Giữ chữ \"Sẵn sàng!\" và 100% ngần này giây rồi mới chuyển scene.")]
        [SerializeField] private float readyHoldSeconds = 0.3f;

        [Header("Chữ")]
        [Tooltip("Cứ ngần này giây thì đổi dòng trạng thái dưới thanh.")]
        [SerializeField] private float statusIntervalSeconds = 1.2f;
        [SerializeField] private string readyLabel = "Sẵn sàng!";

        [Header("Giai đoạn load chạy ngầm — đang là step giả, thay bằng bản thật khi project có")]
        [Tooltip("Khởi tạo: config, save, SDK.")]
        [SerializeField] private float initSeconds = 0.6f;
        [Tooltip("Tải asset (Addressables / Resources).")]
        [SerializeField] private float assetSeconds = 1.2f;
        [Tooltip("Kết nối server (giả), chạy song song với nạp scene kế tiếp.")]
        [SerializeField] private float connectSeconds = 0.5f;

        private readonly List<ILoadStep> steps = new List<ILoadStep>();
        private int statusIndex = -1, tipIndex = -1;
        private float nextStatusTime;
        private bool ready, leaving;

        private void Awake()
        {
            if (versionText != null) versionText.text = "v" + Application.version;
            if (texts == null) Debug.LogWarning("[Loading] Chưa gán LoadingTips — dòng trạng thái và mẹo sẽ để trống.");
            NextStatus(true);
            NextTip(true);
        }

        private IEnumerator Start()
        {
            var sceneStep = new SceneLoadStep(nextScene, connectSeconds);
            steps.Add(new FakeTimedStep(initSeconds));
            steps.Add(new FakeTimedStep(assetSeconds));
            steps.Add(sceneStep);
            // Chạy song song: scene kế tiếp nạp ngay từ khung đầu, xong sớm trước khi thanh chạy hết,
            // để đoạn cuối thanh không bị khựng vì nạp scene và không phải đứng chờ ở holdAt.
            foreach (var step in steps) StartCoroutine(step.Run());

            // Thanh chạy đều theo LoadingClock (khung khựng không làm thanh nhảy cóc);
            // load thật chỉ quyết định khi nào được tới 100%.
            float elapsed = 0f;
            nextStatusTime = Time.unscaledTime + statusIntervalSeconds;
            while (!(AllDone() && bar.Shown >= 1f))
            {
                float timed = fillSeconds > 0f ? elapsed / fillSeconds : 1f;
                bar.SetTarget(AllDone() ? timed : Mathf.Min(timed, holdAt));
                yield return null;
                elapsed += LoadingClock.Delta;
            }

            ready = true;
            statusText.Set(readyLabel);
            yield return new WaitForSecondsRealtime(readyHoldSeconds);

            leaving = true;
            var op = sceneStep.Operation;
            if (op == null) yield break;   // scene không có trong Build Settings — đã báo lỗi ở SceneLoadStep
            // Chuyển thẳng, không lớp phủ: màn Loading đứng ở 100% cho tới khi MainMenu hiện ra.
            op.allowSceneActivation = true;
        }

        private void Update()
        {
            if (!ready && statusIntervalSeconds > 0f && Time.unscaledTime >= nextStatusTime && nextStatusTime > 0f)
            {
                nextStatusTime += statusIntervalSeconds;
                NextStatus(false);
            }
            if (!leaving && Input.GetMouseButtonDown(0)) NextTip(false);
        }

        private bool AllDone()
        {
            foreach (var s in steps)
                if (!s.Done) return false;
            return true;
        }

        private void NextStatus(bool instant)
        {
            if (texts == null || texts.statusLines.Count == 0 || statusText == null) return;
            statusIndex = LoadingTips.PickOther(texts.statusLines.Count, statusIndex);
            if (instant) statusText.Set(texts.statusLines[statusIndex]);
            else statusText.Swap(texts.statusLines[statusIndex]);
        }

        private void NextTip(bool instant)
        {
            if (texts == null || texts.tips.Count == 0 || tipText == null) return;
            tipIndex = LoadingTips.PickOther(texts.tips.Count, tipIndex);
            if (instant) tipText.Set(texts.tips[tipIndex]);
            else tipText.Swap(texts.tips[tipIndex]);
        }
    }
}
