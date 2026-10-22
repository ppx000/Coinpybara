using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Một giai đoạn load chạy ngầm sau màn Loading. Thanh loading KHÔNG vẽ theo Progress (nó chạy đều theo
    /// thời gian), chỉ cần mọi step Done thì thanh mới được tới 100%.
    /// Giai đoạn nào project chưa có thật (server, Addressables) thì dùng <see cref="FakeTimedStep"/>,
    /// sau này viết class thật cài interface này rồi thay vào danh sách trong LoadingScreenController.
    /// </summary>
    public interface ILoadStep
    {
        /// <summary>0..1, chỉ tăng. Để log / debug.</summary>
        float Progress { get; }
        bool Done { get; }
        IEnumerator Run();
    }

    /// <summary>Step giả: chờ đủ số giây rồi báo xong.</summary>
    public class FakeTimedStep : ILoadStep
    {
        private readonly float seconds;

        public float Progress { get; private set; }
        public bool Done { get; private set; }

        public FakeTimedStep(float seconds) => this.seconds = seconds;

        public IEnumerator Run()
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Progress = t / seconds;
                yield return null;
            }
            Progress = 1f;
            Done = true;
        }
    }

    /// <summary>
    /// Kết nối server (giả, theo thời gian) chạy song song với LoadSceneAsync của scene kế tiếp.
    /// Scene được nạp với allowSceneActivation = false: progress chỉ lên tới 0.9 rồi đứng chờ,
    /// controller bật <see cref="Operation"/>.allowSceneActivation khi màn đã mờ hẳn.
    /// </summary>
    public class SceneLoadStep : ILoadStep
    {
        /// <summary>Phần tiến độ của bước dành cho kết nối giả, phần còn lại cho nạp scene.</summary>
        private const float ConnectShare = 0.4f;

        private readonly string sceneName;
        private readonly float connectSeconds;

        public float Progress { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Null nếu scene không có trong Build Settings.</summary>
        public AsyncOperation Operation { get; private set; }

        public SceneLoadStep(string sceneName, float connectSeconds)
        {
            this.sceneName = sceneName;
            this.connectSeconds = connectSeconds;
        }

        public IEnumerator Run()
        {
            Operation = SceneManager.LoadSceneAsync(sceneName);
            if (Operation == null)
            {
                Debug.LogError($"[Loading] Không nạp được scene \"{sceneName}\" — chưa có trong Build Settings? " +
                               "Chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn để xếp lại danh sách scene.");
                Progress = 1f;
                Done = true;
                yield break;
            }
            Operation.allowSceneActivation = false;

            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float connect = connectSeconds > 0f ? Mathf.Clamp01(t / connectSeconds) : 1f;
                float scene = Mathf.Clamp01(Operation.progress / 0.9f);
                Progress = Mathf.Max(Progress, connect * ConnectShare + scene * (1f - ConnectShare));
                if (connect >= 1f && Operation.progress >= 0.9f) break;
                yield return null;
            }
            Progress = 1f;
            Done = true;
        }
    }
}
