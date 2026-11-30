using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Account;
using Coinpybara.Online;

namespace Coinpybara.Lobby
{
    public enum LobbyExitKind
    {
        /// <summary>Bấm RỜI PHÒNG.</summary>
        Left,
        /// <summary>Phòng tự đóng (hết 10 phút) hoặc mình bị mời ra.</summary>
        Closed,
        /// <summary>XUẤT PHÁT khi còn ghế trống → màn ghép bàn (nguồn = phòng).</summary>
        Matchmaking,
        /// <summary>Đủ ghế → vào trận.</summary>
        Match,
    }

    /// <summary>Phòng chờ đóng vì sao, kèm vé ghép bàn / ván.</summary>
    public class LobbyExit
    {
        public LobbyExitKind kind;
        public RoomClosedReason reason;
        public MatchTicket ticket;
        public MatchInfo match;
    }

    /// <summary>
    /// Mở / đóng Phòng chờ — viết như CharacterScene: scene "Lobby" tải CHỒNG lên màn hình chính (Additive), đóng thì gỡ scene,
    /// dọn ảnh khỏi bộ nhớ rồi báo màn hình chính kèm việc cần làm tiếp. Mở scene Lobby trực tiếp (chơi thử trong Editor)
    /// thì đóng là nạp hẳn màn hình chính. Chạm đúp đã có LobbyController.closing chặn.
    /// Scene bị gỡ ngoài ý muốn (cả màn hình bị thay — bị đẩy ra, bị khoá → scene Loading; Đợt 4, 30/11/2026): tự hạ cờ để lần
    /// sau Lập đội mở được, và tự rời phòng trên máy chủ (như màn ghép bàn bỏ vé khi bị đẩy ra — user chốt 27/11/2026).
    /// </summary>
    public static class LobbyScene
    {
        public const string SceneName = "Lobby";

        private static Action<LobbyExit> onClosed;

        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action<LobbyExit> closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            onClosed = closed;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            // Thoát game / dừng Play: thôi nghe — không rời phòng giữa lúc dọn dẹp (máy chủ tự cho rời khi kết nối đóng).
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        public static void Close(string menuScene, LobbyExit exit)
        {
            if (!IsOpenAdditive)
            {
                SceneManager.LoadScene(menuScene);
                return;
            }
            SceneManager.sceneUnloaded -= OnUnloaded;
            IsOpenAdditive = false;
            var callback = onClosed;
            onClosed = null;
            var op = SceneManager.UnloadSceneAsync(SceneName);
            if (op == null)
            {
                callback?.Invoke(exit);
                return;
            }
            op.completed += _ =>
            {
                Resources.UnloadUnusedAssets();
                callback?.Invoke(exit);
            };
        }

        /// <summary>
        /// Scene Phòng chờ bị gỡ mà không qua <see cref="Close"/>: hạ cờ, bỏ callback (trỏ tới màn hình chính đã huỷ cùng lúc),
        /// rời phòng đang ngồi trên máy chủ.
        /// </summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            IsOpenAdditive = false;
            onClosed = null;
            var rooms = GameServices.Rooms;
            Debug.Log($"[LobbyScene] Phòng chờ bị gỡ cùng màn hình chính (không qua nút đóng) — hạ cờ{(rooms.Current != null ? ", rời phòng " + rooms.Current.code : "")}.");
            if (rooms.Current != null) rooms.Leave();
        }

        private static void OnQuitting()
        {
            Application.quitting -= OnQuitting;
            SceneManager.sceneUnloaded -= OnUnloaded;
        }
    }
}
