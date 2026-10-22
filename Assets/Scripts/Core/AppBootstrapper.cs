using UnityEngine;
using Coinpybara.UI;

namespace Coinpybara.Core
{
    public static class AppBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitializeGame()
        {
            // Scene đầu tiên là màn hình chính → không có ván đấu nào để dựng. Hàm này chỉ chạy
            // một lần mỗi phiên, nên scene ván đấu mở sau đó phải tự đủ manager — Gameplay
            // đã lưu sẵn cả [GameCore] lẫn [Canvas_TabletopUI] nên không cần bootstrapper.
            if (Object.FindObjectOfType<Menu.MainMenuController>() != null) return;
            // Bản build mở bằng màn Loading (scene index 0) rồi mới sang màn hình chính — cũng không có ván đấu.
            if (Object.FindObjectOfType<Loading.LoadingScreenController>() != null) return;

            if (Object.FindObjectOfType<SceneSetup>() == null)
            {
                var bootstrapperObj = new GameObject("[Coinpybara_AutoBootstrapper]");
                bootstrapperObj.AddComponent<SceneSetup>();
                bootstrapperObj.AddComponent<TabletopUIBuilder>();
                Object.DontDestroyOnLoad(bootstrapperObj);

                Debug.Log("<color=cyan>🚀 [Coinpybara] AutoBootstrapper initialized game systems and UI successfully!</color>");
            }
        }
    }
}
