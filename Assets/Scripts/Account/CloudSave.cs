using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Net;
using Coinpybara.Tutorial;

namespace Coinpybara.Account
{
    /// <summary>
    /// Lưu hộ hồ sơ người chơi trên máy chủ (user chốt 01/12/2026, mức "Lưu hộ" + kiểm mức 1 ở máy chủ).
    /// Máy vẫn đọc / ghi PlayerPrefs như cũ (<see cref="PlayerProfile"/>, hộp thư); PlayerPrefs là bản sao của tài khoản
    /// <see cref="KOwner"/>. Lớp này:
    ///   • <see cref="Load"/> (màn Loading, sau đăng nhập): GET /v1/profile rồi quyết định giữ bản trên máy hay lấy bản máy chủ;
    ///   • cứ <see cref="TickSeconds"/> giây so hồ sơ trên máy với bản máy chủ đã nhận gần nhất, khác thì PUT /v1/profile
    ///     (gom mọi thay đổi trong khoảng đó thành một lần gửi); chuyển ra ngoài / tắt game thì gửi ngay.
    ///
    /// Quy tắc khi tải (Load):
    ///   • Máy chủ có hồ sơ: lấy bản máy chủ — trừ khi trên máy là của đúng tài khoản này, cùng số bản (rev) và có thay đổi chưa
    ///     gửi (tắt game trước khi kịp gửi) thì giữ bản trên máy và gửi lên.
    ///   • Máy chủ chưa có: trên máy là của tài khoản này → gửi lên. Máy chưa từng đồng bộ (bản game cũ) và phiên đăng nhập có
    ///     sẵn lúc mở game → ĐƯA DỮ LIỆU TRÊN MÁY LÊN một lần (user chốt 01/12/2026). Còn lại (dữ liệu của tài khoản khác) → xoá
    ///     tiến trình trên máy, tài khoản này bắt đầu từ 0.
    /// Gửi mà máy chủ đang giữ bản mới hơn (máy khác cùng tài khoản đã ghi — 409) → lấy bản đó về, bỏ thay đổi trên máy này.
    /// Máy chủ từ chối hồ sơ (400 — kiểm mức 1) → báo lỗi, giữ nguyên dữ liệu trên máy, không gửi lại tới khi hồ sơ đổi.
    /// </summary>
    public class CloudSave : MonoBehaviour
    {
        public const string KOwner = "coinpybara.save.owner";
        public const string KRev = "coinpybara.save.rev";
        public const string KSynced = "coinpybara.save.synced";
        private const string Path = "/v1/profile";

        /// <summary>Gom thay đổi: cứ ngần này giây xem hồ sơ có đổi không, đổi thì gửi một lần.</summary>
        private const float TickSeconds = 2f;
        /// <summary>Gửi hỏng vì mạng / máy chủ: chờ ngần này giây rồi thử lại.</summary>
        private const float RetrySeconds = 10f;

        private static CloudSave instance;
        /// <summary>Tài khoản đã tải hồ sơ trong lần mở game này — chỉ đồng bộ khi còn đúng tài khoản đó.</summary>
        private static string activeUid;
        private static bool sending;
        /// <summary>Hồ sơ máy chủ vừa từ chối — không gửi lại đúng bản đó (đỡ gọi vô ích, đỡ log lặp).</summary>
        private static string rejected;
        private static float nextTick;

        /// <summary>Bản máy chủ đã nhận gần nhất (chuỗi so sánh). Rỗng = chưa có / cần gửi.</summary>
        private static string Synced => PlayerPrefs.GetString(KSynced, string.Empty);
        private static int Rev => PlayerPrefs.GetInt(KRev, 0);

        /// <summary>
        /// Tải hồ sơ cho tài khoản <paramref name="uid"/>. done(true) = xong, PlayerPrefs là hồ sơ của tài khoản này;
        /// done(false) = không kết nối được / máy chủ lỗi (đã log) — màn Loading hiện hộp MẤT KẾT NỐI, THỬ LẠI gọi lại.
        /// <paramref name="allowMigrate"/>: phiên đăng nhập có sẵn lúc mở game (không phải vừa đăng nhập ở màn Đăng nhập).
        /// </summary>
        public static void Load(string uid, bool allowMigrate, Action<bool> done)
        {
            if (string.IsNullOrEmpty(uid))
            {
                Debug.LogError("[Lưu hộ] Tải hồ sơ khi chưa có tài khoản.");
                done?.Invoke(false);
                return;
            }
            activeUid = null;   // đang tải: chưa đồng bộ gì
            ServerHttp.Get(Path, (code, text) =>
            {
                if (code != 200)
                {
                    Debug.LogWarning($"[Lưu hộ] Không tải được hồ sơ: HTTP {code} {text} — {ServerConfig.Label}");
                    done?.Invoke(false);
                    return;
                }
                int rev;
                JObject server;
                try
                {
                    var o = JObject.Parse(text);
                    rev = (int)o["rev"];
                    server = o["profile"] as JObject;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Lưu hộ] Máy chủ trả hồ sơ sai dạng: {e.Message} — {text}");
                    done?.Invoke(false);
                    return;
                }
                done?.Invoke(Decide(uid, allowMigrate, rev, server));
            });
        }

        private static bool Decide(string uid, bool allowMigrate, int rev, JObject server)
        {
            string owner = PlayerPrefs.GetString(KOwner, string.Empty);
            string local = PlayerProfile.CloudText(PlayerProfile.ExportCloud());
            bool mine = owner == uid;

            if (server != null)
            {
                if (mine && Rev == rev && local != Synced)
                    Debug.Log($"[Lưu hộ] Trên máy có thay đổi chưa gửi (bản {rev}) — giữ bản trên máy, gửi lên.");
                else if (!Take(rev, server)) return false;
            }
            else if (mine)
            {
                Debug.Log("[Lưu hộ] Máy chủ chưa có hồ sơ tài khoản này — gửi bản trên máy lên.");
                SetMeta(0, string.Empty);
            }
            else if (owner.Length == 0 && allowMigrate)
            {
                Debug.Log($"[Lưu hộ] Lần đầu đồng bộ trên máy này — đưa dữ liệu trên máy lên cho tài khoản {uid}.");
                SetMeta(0, string.Empty);
            }
            else
            {
                Debug.Log($"[Lưu hộ] Tài khoản {uid} chưa có hồ sơ, dữ liệu trên máy không phải của tài khoản này — bắt đầu từ 0.");
                PlayerProfile.ResetAll();
                SetMeta(0, string.Empty);
            }
            PlayerPrefs.SetString(KOwner, uid);
            PlayerPrefs.Save();
            rejected = null;
            Begin(uid);
            return true;
        }

        /// <summary>
        /// Tài khoản vừa tạo xong (màn Đặt tên — FirebaseAccountService.CreateProfile, sau khi đã xoá tiến trình cũ): dữ liệu
        /// trên máy từ giờ là của tài khoản này (cả thư quà chào mừng gửi ngay sau đó).
        /// </summary>
        public static void Claim(string uid)
        {
            PlayerPrefs.SetString(KOwner, uid);
            SetMeta(0, string.Empty);
        }

        /// <summary>Tài khoản đã bị xoá: bỏ dấu đồng bộ, ngừng gửi.</summary>
        public static void Forget()
        {
            activeUid = null;
            PlayerPrefs.DeleteKey(KOwner);
            PlayerPrefs.DeleteKey(KRev);
            PlayerPrefs.DeleteKey(KSynced);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Máy này bị máy khác đẩy ra (SessionLink): ngừng gửi ngay. Dấu đồng bộ giữ nguyên — đăng nhập lại đúng tài khoản này thì
        /// máy chủ đã có bản mới hơn (do máy kia lưu) nên lấy bản đó.
        /// </summary>
        public static void Halt() => activeUid = null;

        /// <summary>
        /// Gửi ngay thay đổi chưa gửi (nếu có) rồi gọi <paramref name="next"/> — trước khi Đăng xuất. Gửi hỏng vẫn gọi next
        /// (thay đổi còn trên máy; đăng nhập lại đúng tài khoản này thì gửi tiếp). Sau đó ngừng đồng bộ.
        /// </summary>
        public static void FlushThen(Action next)
        {
            Send(() =>
            {
                activeUid = null;
                next?.Invoke();
            });
        }

        // ============================================================

        private static bool Take(int rev, JObject server)
        {
            try { PlayerProfile.ImportCloud(server); }
            catch (Exception e)
            {
                Debug.LogError($"[Lưu hộ] Không ghi được hồ sơ máy chủ (bản {rev}) xuống máy: {e.Message}");
                return false;
            }
            // Chuỗi so sánh lấy lại từ PlayerPrefs (đúng cách ExportCloud sắp xếp), không lấy nguyên chuỗi máy chủ.
            SetMeta(rev, PlayerProfile.CloudText(PlayerProfile.ExportCloud()));
            Debug.Log($"[Lưu hộ] Đã tải hồ sơ bản {rev} từ máy chủ.");
            return true;
        }

        private static void SetMeta(int rev, string synced)
        {
            PlayerPrefs.SetInt(KRev, rev);
            PlayerPrefs.SetString(KSynced, synced);
            PlayerPrefs.Save();
        }

        private static void Begin(string uid)
        {
            activeUid = uid;
            nextTick = 0f;
            if (instance != null) return;
            var go = new GameObject("[CloudSave]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CloudSave>();
        }

        private static bool Active => activeUid != null && activeUid == GameServices.Account?.PlayerId;

        /// <summary>
        /// Đã tải hồ sơ cho tài khoản đang đăng nhập trong lần mở game này (màn Loading lần sau — vào ván, Chơi với máy… —
        /// khỏi tải lại).
        /// </summary>
        public static bool Loaded => Active;

        /// <summary>Có thay đổi chưa gửi thì gửi; xong (kể cả không cần gửi / hỏng) gọi done.</summary>
        private static void Send(Action done)
        {
            if (!Active || sending) { done?.Invoke(); return; }
            var profile = PlayerProfile.ExportCloud();
            string text = PlayerProfile.CloudText(profile);
            if (text == Synced || text == rejected) { done?.Invoke(); return; }

            sending = true;
            string uid = activeUid;
            int baseRev = Rev;
            var body = new JObject { ["baseRev"] = baseRev, ["profile"] = profile };
            ServerHttp.Send("PUT", Path, PlayerProfile.CloudText(body), (code, reply) =>
            {
                sending = false;
                if (uid != activeUid) { done?.Invoke(); return; }   // đã đổi tài khoản / đăng xuất giữa chừng
                switch (code)
                {
                    case 200:
                        try { SetMeta((int)JObject.Parse(reply)["rev"], text); }
                        catch (Exception e) { Debug.LogError($"[Lưu hộ] Máy chủ trả sai dạng sau khi lưu: {e.Message} — {reply}"); }
                        break;
                    case 409:
                        OnConflict(reply);
                        break;
                    case 403:
                        // Máy khác đã nhận phiên tài khoản (SessionLink) mà máy này lỡ chưa nhận tin đẩy ra: thôi gửi, báo luôn.
                        Debug.LogWarning($"[Lưu hộ] Máy chủ không nhận: máy này không còn giữ phiên tài khoản ({reply}).");
                        SessionLink.KickedByServer();
                        break;
                    case 400:
                    case 413:
                        rejected = text;
                        Debug.LogError($"[Lưu hộ] Máy chủ TỪ CHỐI hồ sơ (kiểm dữ liệu): {reply}. Dữ liệu trên máy giữ nguyên, chưa lưu lên được. " +
                                       "Thêm đồ mới mà chưa deploy máy chủ? (Coinpybara ▸ Công cụ lẻ ▸ Xuất danh sách đồ cho máy chủ)");
                        break;
                    default:
                        Debug.LogWarning($"[Lưu hộ] Chưa gửi được hồ sơ: HTTP {code} {reply} — thử lại sau {RetrySeconds:0} s.");
                        nextTick = Time.realtimeSinceStartup + RetrySeconds;
                        break;
                }
                done?.Invoke();
            });
        }

        private static void OnConflict(string reply)
        {
            int rev;
            JObject server;
            try
            {
                var o = JObject.Parse(reply);
                rev = (int)o["rev"];
                server = o["profile"] as JObject;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Lưu hộ] Máy chủ báo lệch bản nhưng trả sai dạng: {e.Message} — {reply}");
                return;
            }
            if (server == null)
            {
                // Máy chủ không còn hồ sơ (vd đã xoá) mà máy tưởng có: gửi lại từ đầu.
                Debug.LogWarning("[Lưu hộ] Máy chủ không còn hồ sơ tài khoản này — gửi lại bản trên máy.");
                SetMeta(0, string.Empty);
                return;
            }
            Debug.LogWarning($"[Lưu hộ] Tài khoản vừa được lưu từ máy khác (bản {rev}) — lấy bản đó, bỏ thay đổi chưa gửi trên máy này.");
            Take(rev, server);
        }

        private void Update()
        {
            if (!Active || sending || Time.realtimeSinceStartup < nextTick) return;
            nextTick = Time.realtimeSinceStartup + TickSeconds;
            Send(null);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Send(null);
        }

        private void OnApplicationQuit() => Send(null);
    }
}
