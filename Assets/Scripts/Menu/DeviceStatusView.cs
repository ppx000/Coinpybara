using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Icon pin và wifi ở góc phải trên màn hình chính, đọc từ máy thật, cập nhật vài giây một lần.
    ///
    /// ▸ Pin: <c>SystemInfo.batteryLevel</c> — chạy trên điện thoại, máy tính bảng, laptop. Máy không
    ///   báo được pin (máy bàn, WebGL, Editor trên máy bàn) trả về -1 → ẩn icon pin.
    /// ▸ Mạng: <c>Application.internetReachability</c> chỉ biết wifi/mạng dây, dữ liệu di động hay mất mạng.
    ///   Unity không phân biệt được 4G với 5G, nên dữ liệu di động luôn ghi "4G".
    /// ▸ Chất lượng wifi: chỉ Android đọc được độ mạnh sóng (RSSI) — cần quyền ACCESS_WIFI_STATE, thiếu quyền
    ///   thì coi như sóng mạnh. iPhone không cho app đọc sóng wifi → luôn "mạnh" khi có wifi.
    /// </summary>
    public class DeviceStatusView : MonoBehaviour
    {
        [Header("Pin")]
        [SerializeField] private GameObject batteryRoot;
        [Tooltip("Icon_Battery_Fill, Image Type = Filled, Horizontal, Origin Left")]
        [SerializeField] private Image batteryFill;
        [Tooltip("Thanh pin trong anh Icon_Battery_Fill chi nam o x 46..193 tren anh rong 256px")]
        [SerializeField] private float fillStartPx = 46f;
        [SerializeField] private float fillWidthPx = 147f;
        [SerializeField] private float spriteWidthPx = 256f;
        [SerializeField] private Color batteryOk = Color.white;
        [SerializeField] private Color batteryLow = new Color(1.00f, 0.45f, 0.45f);
        [Range(0f, 1f)] [SerializeField] private float lowThreshold = 0.2f;

        [Header("Wifi")]
        [SerializeField] private Image wifiImage;
        [SerializeField] private Sprite wifiGood;
        [SerializeField] private Sprite wifiMedium;
        [SerializeField] private Sprite wifiWeak;
        [Tooltip("Chu 4G hien khi dung du lieu di dong (thay cho icon wifi)")]
        [SerializeField] private GameObject cellularLabel;

        [SerializeField] private float refreshSeconds = 5f;

        private float nextRefresh;

        private void OnEnable() => nextRefresh = 0f;

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + refreshSeconds;
            RefreshBattery();
            RefreshNetwork();
        }

        private void RefreshBattery()
        {
            float level = SystemInfo.batteryLevel;
            bool known = level >= 0f;
            if (batteryRoot != null) batteryRoot.SetActive(known);
            if (!known || batteryFill == null) return;

            level = Mathf.Clamp01(level);
            batteryFill.fillAmount = (fillStartPx + level * fillWidthPx) / spriteWidthPx;
            batteryFill.color = level <= lowThreshold ? batteryLow : batteryOk;
        }

        private void RefreshNetwork()
        {
            var reach = Application.internetReachability;
            bool cellular = reach == NetworkReachability.ReachableViaCarrierDataNetwork;
            if (cellularLabel != null) cellularLabel.SetActive(cellular);
            if (wifiImage == null) return;
            wifiImage.gameObject.SetActive(!cellular);
            if (cellular) return;

            int bars = reach == NetworkReachability.NotReachable ? 0 : WifiBars();
            wifiImage.sprite = bars >= 2 ? wifiGood : (bars == 1 ? wifiMedium : wifiWeak);
        }

        /// <summary>Độ mạnh sóng 0..3. Ngoài Android không đọc được → 3.</summary>
        private static int WifiBars()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var wifi = activity.Call<AndroidJavaObject>("getSystemService", "wifi"))
                using (var info = wifi.Call<AndroidJavaObject>("getConnectionInfo"))
                {
                    int rssi = info.Call<int>("getRssi");   // dBm, càng gần 0 càng mạnh
                    if (rssi >= -55) return 3;
                    if (rssi >= -67) return 2;
                    if (rssi >= -80) return 1;
                    return 0;
                }
            }
            catch (System.Exception)
            {
                return 3;   // thiếu quyền ACCESS_WIFI_STATE hoặc đang dùng mạng dây
            }
#else
            return 3;
#endif
        }
    }
}
