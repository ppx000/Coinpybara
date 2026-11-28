using System;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    /// thì đóng là nạp hẳn màn hình chính.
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
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        public static void Close(string menuScene, LobbyExit exit)
        {
            if (!IsOpenAdditive)
            {
                SceneManager.LoadScene(menuScene);
                return;
            }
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
    }
}
