using UnityEngine;
using Coinpybara.Shop;

namespace Coinpybara.Characters
{
    /// <summary>
    /// Capy cưỡi mây ở giữa màn (màn hình chính, màn Nhân vật): đổi con <c>Rider/Model</c> theo nhân vật, rồi dựng
    /// lại hộp bấm của MenuCapySpin theo model mới (builder chỉ tính hộp này một lần lúc dựng).
    /// Gắn lên object gốc của cụm (MenuCapy) — cùng chỗ với BoxCollider + MenuCapySpin.
    /// </summary>
    public class CapyStage : MonoBehaviour
    {
        private const string ModelChild = "Model";

        [Tooltip("Visual/Rider — model nhan vat nam duoi day")]
        [SerializeField] private Transform rider;
        [Tooltip("Hop bam keo-xoay (MenuCapySpin)")]
        [SerializeField] private BoxCollider hitBox;

        [Tooltip("Nhan vat cua model dung san trong scene (builder ghi) — trung thi khoi thay")]
        [SerializeField] private string builtId;

        private string shownId;

        private void Awake() => shownId = builtId;

        /// <summary>Hiện nhân vật đang dùng (chưa chọn = Capy Cá).</summary>
        public void ShowEquipped()
        {
            string id = EquippedCharacter.CurrentId;
            Show(string.IsNullOrEmpty(id) ? ShopIds.CapyCa : id);
        }

        /// <summary>Thay model bằng nhân vật <paramref name="characterId"/> (CharacterModelLibrary).</summary>
        public void Show(string characterId)
        {
            if (characterId == shownId || rider == null) return;

            var lib = CharacterModelLibrary.Load();
            if (lib == null)
            {
                Debug.LogError($"[CapyStage] Thiếu Resources/{CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
                return;
            }
            if (!lib.TryGet(characterId, out var entry) || entry.model == null)
            {
                Debug.LogError($"[CapyStage] Không có mô hình cho nhân vật \"{characterId}\" trong {CharacterModelLibrary.ResourcePath}.asset — chạy Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.");
                return;
            }

            var old = rider.Find(ModelChild);
            if (old != null)
            {
                // Destroy xoá cuối frame: đổi tên + tắt ngay để Find("Model") và hộp bấm không tính con cũ.
                old.name = ModelChild + "_Old";
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            var model = Instantiate(entry.model, rider);
            model.name = ModelChild;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            shownId = characterId;

            FitHitBox();
        }

        /// <summary>Hộp bấm bao quanh mây + capy (bỏ hạt lấp lánh), tính trong toạ độ của cụm (cụm đang xoay).</summary>
        private void FitHitBox()
        {
            if (hitBox == null) return;
            bool any = false;
            var b = new Bounds();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.gameObject.activeInHierarchy) continue;
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = wb.center + Vector3.Scale(wb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = transform.InverseTransformPoint(corner);
                    if (!any) { b = new Bounds(local, Vector3.zero); any = true; }
                    else b.Encapsulate(local);
                }
            }
            if (!any) return;
            hitBox.center = b.center;
            hitBox.size = b.size * 1.1f;
        }
    }
}
