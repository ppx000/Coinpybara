using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Player;
using Coinpybara.Shop;
using Coinpybara.UI;

namespace Coinpybara.Online
{
    /// <summary>
    /// Ván online: ghế của người khác hiện đúng nhân vật người đó đang diện — mô hình cưỡi mây, ảnh mặt ở bảng góc,
    /// capy trên bục màn thắng. Cách thay như EquippedCharacter làm cho ghế 0.
    /// </summary>
    public static class OnlineSeats
    {
        private const string TabletopRoot = "[3D_Tabletop]";
        private const string ModelChild = "Model";

        public static void ShowCharacter(int seat, string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return;
            var lib = CharacterModelLibrary.Load();
            if (lib == null)
            {
                Debug.LogError($"[OnlineSeats] Thiếu Resources/{CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
                return;
            }
            if (!lib.TryGet(characterId, out var entry) || entry.model == null)
            {
                Debug.LogError($"[OnlineSeats] Không có mô hình cho nhân vật \"{characterId}\" trong {CharacterModelLibrary.ResourcePath}.asset.");
                return;
            }

            PlayerPalette.SetAvatarOverride(seat, entry.avatar);

            var scene = SceneManager.GetActiveScene();
            Transform rider = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == TabletopRoot) { rider = root.transform.Find($"Capy_{seat}/Visual/Rider"); break; }
            if (rider == null)
            {
                Debug.LogError($"[OnlineSeats] Không thấy {TabletopRoot}/Capy_{seat}/Visual/Rider — chạy lại Coinpybara ▸ Dựng sân đấu.");
                return;
            }

            var old = rider.Find(ModelChild);
            if (old != null)
            {
                old.name = ModelChild + "_Old";
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
            var model = Object.Instantiate(entry.model, rider);
            model.name = ModelChild;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            foreach (var root in scene.GetRootGameObjects())
                foreach (var podium in root.GetComponentsInChildren<VictoryPodiumView>(true))
                    podium.ReplaceSeatModel(seat, entry.model);
        }
    }
}
