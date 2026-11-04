using UnityEngine;

namespace Coinpybara.Effects
{
    /// <summary>
    /// Chỗ duy nhất giữ các prefab hiệu ứng hạt của sân đấu (khói, bụi, loé sáng) — muốn đổi hiệu ứng
    /// thì kéo prefab khác vào đây, không phải lục từng script.
    ///
    /// Đặt trên [GameFX]. Ô nào để trống thì hoạt ảnh vẫn chạy, chỉ thiếu phần hạt.
    /// Prefab mặc định lấy từ Cartoon FX Remaster Free (Assets/Plugins/JMO Assets), tự huỷ khi chạy xong.
    /// </summary>
    public class ArenaFx : MonoBehaviour
    {
        public static ArenaFx Instance { get; private set; }

        [Header("Tuong bao vat")]
        [Tooltip("No ra khi tuong bi pha (Pha ket, Huy giao dich, Thao tung thi truong, Tu huy)")]
        public GameObject relicBreak;

        [Tooltip("Loe len khi tuong bi cuop bay toi khay nguoi cuop")]
        public GameObject relicArrive;

        [Header("Xuc xac / dong xu")]
        [Tooltip("Lan khoi luc xuc xac / dong xu hien ra tren ban. De trong thi dung luon khoi tuong vo.")]
        public GameObject throwAppear;

        [Header("Tu")]
        [Tooltip("Bui bung len khi long sat dap xuong")]
        public GameObject jailSlam;

        [Tooltip("Loe len khi long sat nhac ra")]
        public GameObject jailRelease;

        [Header("Chung")]
        [Tooltip("Phong to/thu nho moi hieu ung — prefab CFXR lam cho canh ~1 don vi, capy cao ~2.5")]
        public float globalScale = 1f;

        [Tooltip("Xoa hieu ung sau bay nhieu giay neu prefab khong tu huy")]
        public float safetyLifetime = 6f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) Destroy(this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void RelicBreak(Vector3 pos)   => Play(Instance != null ? Instance.relicBreak : null, pos);
        public static void RelicArrive(Vector3 pos)  => Play(Instance != null ? Instance.relicArrive : null, pos);
        public static void ThrowAppear(Vector3 pos)
        {
            if (Instance == null) return;
            Play(Instance.throwAppear != null ? Instance.throwAppear : Instance.relicBreak, pos);
        }

        public static void JailSlam(Vector3 pos)     => Play(Instance != null ? Instance.jailSlam : null, pos);
        public static void JailRelease(Vector3 pos)  => Play(Instance != null ? Instance.jailRelease : null, pos);

        private static void Play(GameObject prefab, Vector3 pos)
        {
            if (prefab == null) return;

            var go = Instantiate(prefab, pos, prefab.transform.rotation);
            if (!Mathf.Approximately(Instance.globalScale, 1f)) go.transform.localScale *= Instance.globalScale;

            // CFXR tự huỷ khi hạt tắt hết; dòng này chỉ đề phòng prefab khác không tự dọn.
            Destroy(go, Instance.safetyLifetime);
        }
    }
}
