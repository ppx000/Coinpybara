using UnityEngine;
using Coinpybara.UI;

namespace Coinpybara.Core
{
    public static class AppBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitializeGame()
        {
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
