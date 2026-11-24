using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Nhân vật đang dùng (chọn ở Cửa hàng) thay cho capy của người chơi — ghế 0 — trong ván:
    /// mô hình cưỡi mây, avatar bảng góc, capy trên bục màn thắng. Bot giữ nguyên nhân vật của mình
    /// (trùng với người chơi cũng được — user chốt 11/11/2026).
    ///
    /// Tự chạy mỗi khi một scene có [3D_Tabletop] được nạp, sau Awake và trước Start của scene đó.
    /// Chưa chọn hoặc chọn món mặc định (Capy Cá) thì giữ nguyên model dựng sẵn.
    /// </summary>
    public static class EquippedCharacter
    {
        private const string TabletopRoot = "[3D_Tabletop]";
        private const string RiderPath = "Capy_0/Visual/Rider";
        private const string ModelChild = "Model";

        /// <summary>ID nhân vật đang dùng, chuỗi rỗng nếu là mặc định.</summary>
        public static string CurrentId
        {
            get
            {
                string id = PlayerProfile.GetEquipped(ShopService.Slot(ShopCategory.Character));
                return id == ShopIds.CapyCa ? string.Empty : id;
            }
        }

        /// <summary>Avatar của nhân vật đang dùng; null nếu là mặc định (dùng Avatar_0 như cũ).</summary>
        public static Sprite Avatar
        {
            get
            {
                string id = CurrentId;
                if (string.IsNullOrEmpty(id)) return null;
                var lib = CharacterModelLibrary.Load();
                return lib != null && lib.TryGet(id, out var e) ? e.avatar : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Transform rider = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == TabletopRoot) { rider = root.transform.Find(RiderPath); break; }
            if (rider == null) return;   // không phải scene ván đấu

            string id = CurrentId;
            if (string.IsNullOrEmpty(id)) return;

            var lib = CharacterModelLibrary.Load();
            if (lib == null)
            {
                Debug.LogError($"[EquippedCharacter] Thiếu Resources/{CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
                return;
            }
            if (!lib.TryGet(id, out var entry) || entry.model == null)
            {
                Debug.LogError($"[EquippedCharacter] Không có mô hình cho nhân vật \"{id}\" trong {CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
                return;
            }

            var old = rider.Find(ModelChild);
            if (old != null)
            {
                // Destroy chỉ xoá cuối frame: đổi tên + tắt ngay để Find("…/Model") không vớ phải con cũ.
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
                    podium.ReplaceSeatModel(0, entry.model);
        }
    }
}
