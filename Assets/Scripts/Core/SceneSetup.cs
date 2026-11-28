using UnityEngine;

namespace Coinpybara.Core
{
    /// <summary>
    /// Bảo đảm scene ván đấu có [GameCore] với GameManager (bộ điều phối ván) khi vào Play,
    /// không bắt người dùng kéo thả. Luật nằm ở lõi Coinpybara.Rules — không còn manager luật nào khác để gắn.
    /// </summary>
    public class SceneSetup : MonoBehaviour
    {
        private void Awake()
        {
            var coreObj = GameObject.Find("[GameCore]");
            if (coreObj == null) coreObj = new GameObject("[GameCore]");
            if (coreObj.GetComponent<GameManager>() == null) coreObj.AddComponent<GameManager>();
        }
    }
}
