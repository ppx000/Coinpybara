# Bàn giao: Đăng nhập, tài khoản khách, liên kết tài khoản và Quà liên kết — Coinpybara

> **Ghi chú 03/12/2026 — tư liệu thiết kế, một số phần đã được thay.** Đã xoá ngày 02/12: `LocalAccountService`, `FakeAuthConfig` (+ asset) và `AuthSimulationMenu` (menu Giả lập) — mục 3.4 và mọi chỗ nhắc menu Giả lập không còn áp dụng. `IAccountService` không còn sự kiện `SessionLost` (mục 3.1, 3.3, 3.5, 12, 13, 14): đẩy máy / khoá tài khoản nay do `SessionLink` + `SessionLostWatcher` xử lý, theo máy chủ. Email hỗ trợ, bảo trì, bắt cập nhật nay do máy chủ trả (`/v1/health`). Hiện trạng thật: `Docs/walkthrough.md` Phụ lục 65–71.

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User đã chốt hai canvas mockup tương tác:
> - **Luồng đăng nhập + Hộp thư:** https://claude.ai/artifact/1KL9jSTczcrqaqFicesiYw. Mã nguồn chép ở `Docs/login-flow-mockup.dc.html` (luồng đăng nhập) và `Docs/mail-gift-mockup.dc.html` (Hộp thư, thư Quà liên kết).
> - **Pop-up Cài đặt, bản mới:** https://claude.ai/artifact/5Bv8wvgieEvV1wFgHZdSM2. Mã nguồn chép **đè** lên `Docs/settings-popup-mockup.dc.html`. Chỉ tab Tài khoản thay đổi so với bản đã làm ở Phụ lục 32 (mục 8).
>
> Các file mockup là HTML tham khảo, có toạ độ, màu, chữ, path SVG (`icons()`) và logic trạng thái chính xác. **Chữ trên giao diện lấy đúng như trong mockup**: user đã sửa tay một số chữ trên canvas, file chép về là bản cuối cùng. Các link `/_blob/...` không mở được ngoài Claude.
>
> **Riêng mockup:**
> - Khung game là màn 20:9, rộng 2145×965 đơn vị Canvas, như các mockup trước. Toạ độ trong tài liệu này tính theo khung đó.
> - **Không làm trong game:** thanh giả lập bên dưới khung luồng đăng nhập (y 965–1165), các pill "Mockup · …" ở góc trên-trái (Cài đặt, Hộp thư), và các thẻ "MOCKUP · CHUYỂN SCENE".
> - Các khung nét đứt "GIẢ LẬP · cửa sổ này do hệ điều hành / SDK vẽ" là cửa sổ của Google/Facebook/Apple. **Game không tự vẽ khung này**: đó là UI của SDK. Bản giả trong Unity không cần dựng nó (mục 3.4).
> - Phần "độ dày" của nút vẽ bằng drop-shadow trong mockup. Trong Unity làm như các nút khác của project (`ShopSkin` / `UIKit`).
> - Tên, ID, email, ngày là dữ liệu giả.

---

## 1. Phạm vi

1. **Màn Đăng nhập trong scene Loading**, chen giữa Loading và MainMenu. Có 6 màn: chọn cách đăng nhập, đăng nhập Email, đăng ký, xác minh email, quên mật khẩu (2 bước), đặt tên lần đầu.
2. **Các cách đăng nhập:** Google, Facebook, Apple (chỉ iOS), Email + mật khẩu, **Khách** (nút CHƠI NGAY).
3. **Tự đăng nhập lại** khi mở game nếu còn phiên.
4. **Hộp lỗi / sự cố:** mất mạng, bảo trì, bắt buộc cập nhật, bị khoá, đăng nhập ở máy khác, email trùng, tài khoản khách.
5. **Bàn phím ảo trên màn ngang:** panel trượt lên trên bàn phím.
6. **Cài đặt ▸ Tài khoản:** thẻ "Liên kết tài khoản" (liên kết thêm Google / Facebook / Apple / Email, **không có gỡ**), nhãn tài khoản khách, chấm đỏ, Đăng xuất khi là khách.
7. **Nhắc khách liên kết.**
8. **Quà liên kết 300 Ngọc gửi vào Hộp thư** + pop-up báo quà.
9. **Hộp thư tối thiểu:** danh sách thư, đọc thư, nhận quà đính kèm. Hiện game chưa có Hộp thư; nút thư ở màn hình chính còn nằm trong `comingSoonButtons`.

**Không làm trong đợt này:** máy chủ thật, SDK thật (Google Sign-In, Facebook SDK, Sign in with Apple), các loại thư khác ngoài thư quà. Mọi thứ đi qua interface có **bản giả**, như cách đã làm ở Cài đặt (HANDOFF Cài đặt mục 7). Sau này chỉ cần thay bản thật trong `GameServices`.

---

## 2. User đã chốt

| Việc | Chốt |
|---|---|
| Hướng game | Chơi trực tuyến. **Bắt buộc có tài khoản** mới vào game. Tài khoản khách cũng là tài khoản thật trên máy chủ, chỉ chưa gắn cách đăng nhập nào |
| Cách đăng nhập | Google, Facebook, Email + mật khẩu, Khách. Trên iOS thêm Apple (mục 11) |
| Lần đầu tạo tài khoản (kể cả khách) | Đặt tên + đồng ý Điều khoản / Bảo mật → vào thẳng **Hướng dẫn màn 1** |
| Lần sau mở game | Tự đăng nhập, đi thẳng vào màn hình chính |
| Liên kết thêm cách đăng nhập | **Có**, làm trong Cài đặt ▸ Tài khoản. **Chưa cho gỡ.** Liên kết luôn, **không có hộp hỏi lại** |
| Đăng nhập ở máy thứ hai | **Đẩy máy cũ ra** (hộp "Đăng nhập ở máy khác") |
| Sau khi đổi mật khẩu | **Bắt đăng nhập lại.** Mọi máy khác cũng bị thoát |
| Bàn phím ảo | **Cách A:** panel game trượt lên trên bàn phím, không dùng ô nhập toàn màn hình của Android |
| Quà liên kết | **300 Ngọc gửi vào Hộp thư**, mỗi tài khoản một lần. Tạo tài khoản bằng Google/Facebook/Apple/Email ngay từ đầu cũng được quà |
| Logo trên nút | Dùng file user gửi, đã đổi sẵn sang PNG ở `Docs/login-logos/` (mục 4.3) |

---

## 3. Kiến trúc

### 3.1 Luồng scene

```
Mở game → Loading
  ├─ SettingsApplyStep, khởi tạo, tải asset (như cũ)
  └─ AuthStep: hỏi IAccountService.ResumeSession
       ├─ Có phiên, Ok               → nạp MainMenu (như hiện nay)
       ├─ Không có phiên             → thanh chạy hết → màn Đăng nhập
       ├─ Phiên hết hạn              → màn Đăng nhập + dải vàng "Phiên đăng nhập đã hết hạn…"
       ├─ Mất mạng                   → thanh dừng ~55 %, hộp MẤT KẾT NỐI, THỬ LẠI chạy lại bước
       └─ Bảo trì / Cập nhật / Khoá  → hộp tương ứng (mục 6)

Màn Đăng nhập → đăng nhập xong:
  ├─ Tài khoản đã có tên        → nạp MainMenu
  └─ Tài khoản mới (NeedsProfile) → màn Đặt tên → BẮT ĐẦU CHƠI → nạp Gameplay, Hướng dẫn màn 1
```

- **Màn Đăng nhập là một panel trong scene `Loading`**, không phải scene riêng: dùng chung nền và logo. Khi thanh tải chạy xong mà cần đăng nhập thì ẩn thanh, dòng trạng thái và câu Mẹo. **Logo trượt lên** trong 0,5 s, từ vị trí Loading (trên 36, rộng 640, giữa màn) lên vị trí đăng nhập (trên 14, rộng 420, giữa màn). Sau đó panel hiện ra.
- **Nạp scene kế tiếp.** `SceneLoadStep` hiện nạp ngầm MainMenu ngay từ khung đầu với `allowSceneActivation = false`, và không huỷ được. Vì vậy:
  - **Có phiên:** giữ nguyên như hiện nay.
  - **Phải đăng nhập:** chưa nạp gì cả. Đăng nhập xong mới biết đích là MainMenu hay Gameplay. Khi đó ẩn panel, hiện lại thanh với dòng "Đang vào game…" (tự quyết, mục 12), rồi chạy `SceneLoadStep` cho đích đó.
  - **Đích Hướng dẫn màn 1:** đặt `TutorialManager.PendingLevelIndex = 1` và `TutorialManager.LaunchedFromMenu = true` (giống `MainMenuController.PlayTutorial`), rồi nạp `Gameplay`. Kiểm tra lại xem chơi xong màn 1 có quay về MainMenu bình thường không, vì lần này người chơi chưa từng vào MainMenu.
- **Dòng trạng thái dưới thanh.** Các câu ngẫu nhiên hiện có vẫn chạy cho tới khi AuthStep bắt đầu. Sau đó:
  - **có phiên:** "Đang đăng nhập…", xong thì "Chào mừng trở lại, {Tên}!" thay cho "Sẵn sàng!";
  - **mất mạng:** "Không kết nối được máy chủ".
- **Đăng xuất / Xoá tài khoản ở Cài đặt** đều về scene `Loading`. Không còn phiên nên rơi vào màn Đăng nhập. Hiện thông báo nhanh "Đã đăng xuất" hoặc "Đã xoá tài khoản. Hẹn gặp lại!", truyền qua scene bằng một biến tĩnh, ví dụ `LoginScreen.PendingToast`.
- **Mất phiên giữa chừng** (`SessionLost`: bị đẩy ra vì máy khác, bị khoá) ở màn hình chính hay giữa ván: hiện hộp tương ứng trên mọi thứ khác (Canvas sort cao nhất). Bấm nút của hộp thì về scene `Loading`.

### 3.2 `IAccountService` mở rộng

Giữ các thành viên đang có (`DisplayName`, `PlayerId`, `NameChanged`, `CheckName`, `Rename`, `DeleteAccount`). Đổi và thêm như sau (gợi ý, được chỉnh tên cho hợp code):

```csharp
public enum AuthProvider { Google, Facebook, Apple, Email, Guest }

public enum AuthStatus
{
    Ok, Cancelled, Offline, Maintenance, UpdateRequired, Banned, SessionExpired, Kicked,
    WrongCredentials, TooManyAttempts, EmailUnverified, EmailTaken,
    EmailUsedByOtherMethod,   // email của Google/Facebook trùng một tài khoản Email đã có
    CodeWrong, CodeExpired, CodeLocked,
    AccountTakenByOther,      // lúc liên kết: tài khoản Google/… đó đã thuộc tài khoản Coinpybara khác
    NameTaken
}

public struct AuthResult
{
    public AuthStatus status;
    public int triesLeft;       // CodeWrong, WrongCredentials
    public int lockSeconds;     // TooManyAttempts
    public string until;        // Banned, Maintenance (giờ hiển thị)
    public bool needsProfile;   // tài khoản mới, chưa có tên
    public string email;        // EmailUsedByOtherMethod: email bị trùng
}

public struct LinkedLogin { public AuthProvider provider; public string label; } // "ca•••@gmail.com", tên Facebook, "email ẩn"

// Thêm vào IAccountService:
bool HasSession { get; }
bool IsGuest { get; }                       // chưa liên kết cách nào
bool NeedsProfile { get; }                  // đã có tài khoản nhưng chưa đặt tên
IReadOnlyList<LinkedLogin> Links { get; }   // thay cho IsLinked / ProviderLabel / MaskedEmail
event Action<AuthStatus> SessionLost;       // Kicked, Banned khi đang chơi

void ResumeSession(Action<AuthResult> done);
void SignIn(AuthProvider p, Action<AuthResult> done);                 // Google / Facebook / Apple / Guest
void SignInEmail(string email, string password, Action<AuthResult> done);
void RegisterEmail(string email, string password, Action<AuthResult> done);
void VerifyEmail(string code, Action<AuthResult> done);
void ResendCode(Action<AuthResult> done);
void RequestPasswordReset(string email, Action<AuthResult> done);
void ResetPassword(string code, string newPassword, Action<AuthResult> done);
void CreateProfile(string name, Action<AuthResult> done);             // tên + đã đồng ý Điều khoản
void Link(AuthProvider p, Action<AuthResult> done);                   // Google / Facebook / Apple
void LinkEmail(string email, string password, Action<AuthResult> done);
void VerifyLinkEmail(string code, Action<AuthResult> done);
void SwitchToTakenAccount(Action<AuthResult> done);                   // khách chọn CHUYỂN (mục 8.4)
void Logout();                                                        // xoá phiên; người gọi tự về Loading
```

- `Logout(Action<string> notify)` cũ (chỉ báo "Đăng nhập sẽ có khi game lên mạng") **bỏ**. Từ giờ đăng xuất thật.
- `IsLinked` có thể giữ dưới dạng `Links.Count > 0` nếu chỗ khác còn dùng. `ProviderLabel` / `MaskedEmail` bỏ, vì `SettingsPopup.RefreshAccount` chuyển sang đọc `Links`.
- Mọi lệnh đều bất đồng bộ (callback), như `CheckName`. Khi đang chờ, màn hiện chữ "ĐANG …" trên nút và **khoá các nút gửi khác** (mục 10).

### 3.3 Lỗi → giao diện

| `AuthStatus` | Ở đâu | Hiện gì |
|---|---|---|
| `Cancelled` (SDK) | Đăng nhập / liên kết | Thông báo nhanh "Đã huỷ đăng nhập bằng {X}" / "Đã huỷ liên kết {X}". Không hiện hộp |
| `Offline` | Mọi lệnh | Hộp MẤT KẾT NỐI. THỬ LẠI **chạy lại đúng lệnh vừa bấm**. Còn mất mạng thì báo nhanh "Vẫn chưa có mạng" và giữ hộp |
| `WrongCredentials` | Đăng nhập Email | Dòng đỏ "Email hoặc mật khẩu chưa đúng", từ lần sai thứ 3 thêm " · còn N lần thử". Viền đỏ **cả hai ô**: không nói ô nào sai |
| `TooManyAttempts` | Đăng nhập Email | Sai lần thứ 5: khoá 5 phút, xoá ô mật khẩu. Dòng đỏ "Sai quá 5 lần. Thử lại sau m:ss", nút "THỬ LẠI SAU m:ss" (xám), đếm ngược từng giây |
| `EmailUnverified` | Đăng nhập Email | Sang màn Xác minh (gửi mã mới), báo nhanh "Email chưa xác minh. Đã gửi mã mới tới {email che}" |
| `EmailTaken` | Đăng ký | Dòng đỏ "Email này đã có tài khoản." + link "Đăng nhập bằng email này" (sang Đăng nhập Email, điền sẵn email) |
| `EmailUsedByOtherMethod` | Đăng nhập Google/Facebook/Apple | Hộp EMAIL ĐÃ CÓ TÀI KHOẢN (mục 6) |
| `CodeWrong` / `CodeExpired` / `CodeLocked` | Xác minh, Đặt mật khẩu mới, Thêm email | "Mã chưa đúng · còn N lần thử" / "Mã đã hết hạn. Bấm Gửi lại mã để nhận mã mới" / "Sai quá 5 lần. Bấm Gửi lại mã để nhận mã mới" (ô mã khoá, nền `#EEF2F6`) |
| `NameTaken` | Đặt tên | Dòng gợi ý đỏ "Tên này đã có người dùng". Kiểm lại lúc bấm BẮT ĐẦU CHƠI, phòng có người lấy tên đó trong lúc đang gõ |
| `AccountTakenByOther` | Liên kết trong Cài đặt | Tài khoản thường: hộp "Không liên kết được". Khách: hộp "Đã có tài khoản khác" (mục 8.4) |
| `SessionExpired` | ResumeSession | Màn Đăng nhập + dải vàng |
| `Maintenance` / `UpdateRequired` / `Banned` / `Kicked` | Loading, hoặc `SessionLost` | Hộp tương ứng (mục 6) |

Email sai định dạng và mật khẩu chưa đủ điều kiện được báo ngay trên máy, không cần gửi máy chủ (mục 5).

### 3.4 Bản giả `LocalAccountService` + `FakeAuthConfig`

Không có máy chủ, nên mọi tình huống phải thử được trong Editor:

- **`Assets/Data/FakeAuthConfig.asset`** (ScriptableObject, sửa trong Inspector):
  - `offline` (bool): mọi lệnh trả `Offline`.
  - `server`: `Ok` / `Maintenance` / `UpdateRequired` / `Banned`. Áp dụng ở `ResumeSession` và lần đăng nhập kế tiếp.
  - `providerOutcome`: `NewAccount` / `ExistingAccount` / `Cancel` / `EmailUsedByOtherMethod` / `TakenByOther`. Áp dụng cho Google / Facebook / Apple, cả lúc đăng nhập lẫn lúc liên kết.
  - `pretendIOS` (bool): hiện nút Apple và ô Apple trong Editor / Android để xem bố cục.
  - `delaySeconds` = 0,65: giả độ trễ máy chủ.
- **Dữ liệu thử cố định**, giống ô "Dữ liệu thử" của mockup:
  - `capy@gmail.com` + `capy1234`: tài khoản đã có, tên "Capy Cam".
  - `moi@gmail.com` + `capy1234`: chưa xác minh email.
  - Đăng ký bằng `capy@gmail.com` hoặc `moi@gmail.com`: báo `EmailTaken`.
  - Mã đúng `123456`; mã `000000` báo hết hạn; mã khác báo sai.
  - Tên `Capy` (không phân biệt hoa thường): `NameTaken`. `CheckName` của bản giả cũng trả về trùng cho tên này, thay vì luôn trả "không trùng" như hiện nay.
  - Liên kết Email bằng `minhanh@gmail.com`: "Email này đã thuộc một tài khoản Coinpybara khác".
- **Phiên** lưu ở PlayerPrefs `coinpybara.auth.session` (JSON: `accountId`, `guest`, `links[]`, `needsProfile`). Bản thật phải lưu vé ở chỗ an toàn của hệ điều hành (mục 11).
- **Dữ liệu chơi.** Bản giả chỉ có một bộ dữ liệu trên máy (`PlayerProfile`). "Đăng nhập vào tài khoản đã có" hay "chuyển sang tài khoản khác" chỉ cần đổi phiên và tên, không cần giả nhiều bộ dữ liệu. Ghi rõ điều này trong walkthrough.
- **Menu Editor `Coinpybara ▸ Giả lập ▸ Đăng nhập ở máy khác`**: phát `SessionLost(Kicked)` để thử hộp này khi đang ở màn hình chính hay giữa ván. Thêm một menu xoá phiên (về trạng thái chưa đăng nhập).

### 3.5 `IMailService` (Hộp thư)

```csharp
public class MailItem
{
    public string id, kind;          // kind: "link_gift" (khách liên kết) | "welcome_gift" (tạo tài khoản bằng cách thật)
    public string subject, sender, date;
    public string[] paragraphs;
    public int ngoc;                 // quà đính kèm; 0 = không có quà
    public bool read, claimed;
}

public interface IMailService
{
    IReadOnlyList<MailItem> Mails { get; }
    int BadgeCount { get; }          // thư chưa đọc + thư có quà chưa nhận
    event Action Changed;
    void MarkRead(string id);
    void Claim(string id, Action<bool> done);   // Ok thì cộng Ngọc vào PlayerProfile
    MailItem PendingGiftPopup { get; }          // thư quà chưa báo bằng pop-up, null nếu không có
    void MarkGiftPopupShown(string id);
}
```

- Thêm `Mail` vào `GameServices`. Bản giả `LocalMailService` lưu JSON ở PlayerPrefs `coinpybara.mail.items`.
- **Ai gửi thư quà.** Bản thật do máy chủ gửi, và **mỗi tài khoản chỉ một lần**: máy chủ giữ cờ, không tin máy khách. Bản giả: `LocalAccountService` gọi `LocalMailService.AddGift(kind, provider)` khi
  - tạo tài khoản mới bằng Google / Facebook / Apple / Email → `welcome_gift`;
  - khách liên kết **lần đầu** → `link_gift`.

  Cờ `coinpybara.mail.giftSent` chặn gửi lần hai. Liên kết thêm cách thứ hai, thứ ba hoặc khách chọn CHUYỂN thì **không có quà**.
- `PlayerProfile.ResetAll` / Xoá tài khoản xoá luôn thư và cờ.

### 3.6 Khoá PlayerPrefs mới

| Khoá | Ý nghĩa |
|---|---|
| `coinpybara.auth.session` | Phiên (bản giả) |
| `coinpybara.mail.items`, `coinpybara.mail.giftSent` | Hộp thư giả |
| `coinpybara.link.remindLast` | Ngày nhắc liên kết gần nhất (yyyy-MM-dd) |
| `coinpybara.link.remindedAfterTutorial` | Đã nhắc lần đầu sau Hướng dẫn |

Cài đặt (`coinpybara.set.*`) vẫn thuộc về máy, không xoá khi đăng xuất hay xoá tài khoản (như Phụ lục 32).

---

## 4. Bố cục chung (màn Đăng nhập)

### 4.1 Khung

- **Nền:** `BG_Loading` như màn Loading. Khi không ở Loading thì phủ thêm lớp `rgba(10,20,46,0.30)`.
- **Logo:** neo giữa trên, rộng 420, cách mép trên 14.
- **Vùng panel:** rộng 840, giữa màn, từ y 196 tới y 952. Panel nằm giữa vùng này theo chiều dọc.
- **Panel:**
  - kích thước: rộng 840, cao theo nội dung;
  - hình: bo 44, nền chuyển `#FFFFFF → #FFF9EF → #F5EFE8`, viền 4 `rgba(169,188,208,0.8)`, độ dày 10 `rgba(10,20,46,0.35)`;
  - lề trong: trên 30, ngang 52, dưới 36;
  - màn mở ra thì nội dung nảy nhẹ (mờ → rõ, trượt lên 18 px, 0,28 s).
- **Nút Quay lại:** tròn Ø72, `Blue`, mũi tên trắng, ở góc trên-trái panel (26, 26). Có ở các màn Email, Đăng ký, Xác minh, Quên mật khẩu.
  - Đăng ký / Email → về màn chọn cách.
  - Xác minh → màn trước đó (Đăng ký, hoặc Đăng nhập Email nếu đến từ "chưa xác minh").
  - Quên mật khẩu bước 2 → bước 1; bước 1 → Đăng nhập Email.

  Nút Back của Android làm như nút này. Ở màn chọn cách và màn Đặt tên thì Back không làm gì.
- **Góc dưới-trái** (chỉ ở màn chọn cách): link chữ trắng gạch chân, bóng navy "Gặp sự cố khi đăng nhập?", 21. Mở trang hỗ trợ: URL để trống trong một hằng số, chưa điền thì log lỗi như `TermsUrl`.
- **Góc dưới-phải:** "v" + `Application.version`, giữ như Loading.
- **Dải mất mạng:** pill ở góc trên-trái (24, 24), cao 52, nền `rgba(20,40,74,0.92)`, viền 3 `#F25C5C`, icon wifi gạch chéo `#FF9C9C` + chữ trắng 21 "Không có mạng. Kiểm tra Wi-Fi hoặc dữ liệu di động." Hiện khi máy mất mạng (`Application.internetReachability`) trong lúc đang ở các màn Đăng nhập.
- **Thông báo nhanh:** dùng lại `SettingsToast`.

### 4.2 Thành phần

| Thành phần | Thông số |
|---|---|
| Tiêu đề | Chữ trắng viền navy `#1E3A5F` dày 7. Màn chọn cách và Đặt tên: 52. Các màn khác: 50, chừa 80 mỗi bên cho nút Quay lại |
| Nhãn ô nhập | 22 đậm `#3B5675`, cách ô 8 |
| Ô nhập | Cao 72, bo 22, nền trắng, viền 3 `#A9BCD0` (lỗi: `#E5485F`), chữ 27 đậm `#1E3A5F`, lề 24. Chữ gợi ý `ten@gmail.com` màu `#9FB0C3` |
| Ô mật khẩu | Như ô nhập, lề phải 80. Nút mắt 52×52 bo 16 nền `#EAF2FA` (phải 10, trên 10), icon 28 `#3B5675`. Nhãn đọc: "Hiện mật khẩu" / "Ẩn mật khẩu". Trạng thái hiện/ẩn dùng chung cho mọi ô mật khẩu |
| Điều kiện mật khẩu | 2 mục cạnh nhau cách 28: "8 ký tự trở lên", "Có cả chữ và số". Chữ 20 đậm + icon 24: đạt = ✓ `#2F9C6C`, chưa đạt = gạch ngang `#8FA4BC`, chữ `#5A7391`. Đổi theo từng ký tự gõ |
| Dòng báo | Cao tối thiểu 30, chữ 21 đậm, căn giữa. Đỏ `#D93B3B` / xanh `#2F9C6C` / trung tính `#5A7391`. Xoá khi người chơi sửa ô |
| Nút chính | Rộng hết panel, cao 84, bo 28, viền 4, chữ 32 trắng viền navy. `Green` cho Đăng nhập, Tạo tài khoản, Xác minh, Đổi mật khẩu, Bắt đầu chơi; `Blue` cho Gửi mã |
| Nút chính chưa đủ điều kiện | **Vẫn bấm được** (như nút GỬI của Góp ý): xám, alpha 0,5. **Xám cả mặt nút lẫn phần độ dày** (lỗi đã gặp ở mockup: độ dày vẫn xanh). Bấm thì báo điều còn thiếu |
| Link chữ | 21–22 đậm `#2A6FA8` gạch chân |
| Ô mã 6 số | 6 ô 78×92 bo 20 cách 14, nền trắng, viền 3 `#A9BCD0`, số 46 đậm. Ô đang chờ gõ: viền `#5BBAF7` + vòng sáng 5 px `rgba(91,186,247,0.25)`. Lỗi: cả 6 ô viền `#E5485F`. Khoá: nền `#EEF2F6`. Thực chất là **một** `TMP_InputField` trong suốt phủ lên 6 ô: chỉ nhận số, tối đa 6, bàn phím số (`contentType = IntegerNumber`), gợi ý tự điền mã một lần nếu hệ điều hành hỗ trợ |

### 4.3 Nút đăng nhập bằng nhà cung cấp

Cao 72, bo 24, viền 3, độ dày 6, chữ 28 đậm căn giữa, logo ở mép trái (cách 22). Thứ tự từ trên xuống: **Apple (chỉ iOS), Google, Facebook**.

| Nút | Nền | Viền / độ dày | Chữ | Logo |
|---|---|---|---|---|
| Tiếp tục với Apple | `#3A3A3C → #111111` | `#000000` | trắng | `Logo_Apple_White.png` 30×36 |
| Tiếp tục với Google | `#FFFFFF → #F1F4F8` | `#C9D3DE` / `#AEBBCA` | `#1E3A5F` | `Logo_Google.png` 38×38 |
| Tiếp tục với Facebook | `#3D8EF7 → #1877F2` | `#0F5BC4` | trắng | `Logo_Facebook.png` 40×40 đặt trên vòng tròn trắng Ø44 |

- Logo: chép `Docs/login-logos/*.png` vào `Assets/Sprites/UI/Login/`. Có thêm `Logo_Apple_Black.png` cho ô Apple trong Cài đặt (nền trắng).
- Bấm nút thì chữ đổi thành "Đang mở Google…" (Apple / Facebook tương tự) cho tới khi SDK trả kết quả.
- Trước khi phát hành, đối chiếu nút với hướng dẫn thương hiệu của từng hãng: cỡ logo tối thiểu, khoảng trống quanh logo, chữ trên nút.

### 4.4 Hộp báo (mục 6) và pop-up quà (mục 9)

- **Hộp báo:** nền tối `rgba(10,20,46,0.55)` phủ toàn màn; panel kem như mục 4.1, rộng 760, lề 34 / 44 / 44, bo 40.
  - Từ trên xuống: vòng icon Ø92 (màu theo bảng mục 6, icon trắng 46), tiêu đề 44 viền navy, nội dung 24 `#3B5675` căn giữa, hàng nút cách nhau 28.
  - Nút cao 76, rộng tối thiểu 260, bo 26, chữ 28.
- Không dùng `ConfirmDialog` hiện có, vì hộp đó không có vòng icon và luôn có 2 nút. Làm một hộp mới (ví dụ `NoticeDialog`) nhận icon, màu, 1–2 nút. Hộp mới dùng chung cho màn Đăng nhập, màn hình chính và trong ván.

### 4.5 Bàn phím ảo (cách A)

- Tắt ô nhập riêng của Android: `TMP_InputField.shouldHideMobileInput = true` cho mọi ô ở màn Đăng nhập và hộp Thêm email.
- **Đo chiều cao bàn phím:** `TouchScreenKeyboard.area.height` (pixel → đổi sang đơn vị Canvas). Bàn phím đang hiện mà đo được 0 (một số máy Android) thì coi như **47 % chiều cao màn hình**.
- **Khi bàn phím hiện:**
  - logo mờ hẳn (0,2 s);
  - vùng panel chuyển lên y 12, cao bằng phần còn lại phía trên bàn phím, panel dính mép trên;
  - lề trên panel 22, lề dưới 26;
  - **ẩn tạm** những thứ sau, chỉ còn ô nhập, điều kiện mật khẩu, dòng báo và nút chính:

| Màn | Ẩn khi bàn phím mở |
|---|---|
| Mọi màn | Tiêu đề, nút Quay lại |
| Đăng nhập Email | "Chưa có tài khoản? Đăng ký" (hàng "Mật khẩu / Quên mật khẩu?" vẫn giữ) |
| Đăng ký | "Đã có tài khoản? Đăng nhập" |
| Xác minh | Vòng icon thư, câu "Nhập mã 6 số vừa gửi tới…", dòng Gửi lại mã, dòng "Không thấy thư?…" |
| Quên mật khẩu 1 | Câu mô tả |
| Quên mật khẩu 2 | Câu "Nếu … có tài khoản…", dòng Gửi lại mã |
| Đặt tên | Dòng "Đã đăng nhập bằng…", ảnh đại diện + mô tả, ô tích đồng ý, "Dùng tài khoản khác" |

- Bàn phím đóng thì mọi thứ về như cũ.

---

## 5. Từng màn

Chữ dưới đây lấy từ mockup. Chỗ nào khác mockup thì **làm theo mockup**.

### 5.1 Chọn cách đăng nhập

Các phần cách nhau 13, từ trên xuống:
1. Tiêu đề **ĐĂNG NHẬP** (user đã bỏ dòng mô tả dưới tiêu đề).
2. Dải vàng, chỉ hiện khi phiên hết hạn: nền `#FFF4D6`, viền 2 `#F0B429`, bo 20, chữ 21 đậm `#7A4A00`, "Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại nhé."
3. [iOS] Tiếp tục với Apple · Tiếp tục với Google · Tiếp tục với Facebook (mục 4.3).
4. Đường kẻ "hoặc": chữ 20 đậm `#5A7391`, hai bên là vạch 2 `#DCE5EF`.
5. Nút `Blue` cao 84 **ĐĂNG NHẬP BẰNG EMAIL** (user đã bỏ icon) → màn Đăng nhập Email.
6. "Chưa có tài khoản? **Đăng ký bằng email**" → màn Đăng ký.
7. Nút xám cao 68, bo 24, chữ 26 **CHƠI NGAY** (user đã bỏ icon; nền `#F4F7FA → #DCE4EC → #C9D3DE`, viền / độ dày `#8FA4BC`) → hộp TÀI KHOẢN KHÁCH (mục 6). Bấm CHƠI NGAY trong hộp thì gọi `SignIn(Guest)` → màn Đặt tên.

Kết quả đăng nhập bằng nhà cung cấp:
- tài khoản đã có tên → vào game, báo nhanh "Chào mừng trở lại, {Tên}!";
- tài khoản mới → màn Đặt tên;
- huỷ → báo nhanh;
- email trùng → hộp.

### 5.2 Đăng nhập Email

1. Tiêu đề **ĐĂNG NHẬP**.
2. Ô Email.
3. Hàng: nhãn "Mật khẩu" bên trái, link "Quên mật khẩu?" bên phải → màn Quên mật khẩu, điền sẵn email đang gõ.
4. Ô mật khẩu.
5. Dòng báo.
6. Nút **ĐĂNG NHẬP**.
7. "Chưa có tài khoản? **Đăng ký**".

Bấm ĐĂNG NHẬP:
- **thiếu ô nào:** "Nhập email và mật khẩu", viền đỏ ô thiếu;
- **email sai dạng:** "Email chưa đúng dạng, ví dụ: ten@gmail.com";
- **đủ:** gửi máy chủ, xử lý theo bảng mục 3.3.

Nút mờ khi thiếu ô hoặc đang bị khoá.

### 5.3 Đăng ký

1. Tiêu đề **ĐĂNG KÝ**.
2. Ô Email.
3. Ô Mật khẩu.
4. Điều kiện mật khẩu.
5. Dòng báo, có thể kèm link "Đăng nhập bằng email này".
6. Nút **TẠO TÀI KHOẢN**.
7. "Đã có tài khoản? **Đăng nhập**".

Không có ô "nhập lại mật khẩu", vì đã có nút mắt.

Bấm TẠO TÀI KHOẢN:
- email sai dạng → báo như trên;
- mật khẩu chưa đạt → "Mật khẩu cần 8 ký tự trở lên, có cả chữ và số";
- đủ → máy chủ. Thành công thì sang màn Xác minh, báo nhanh "Đã gửi mã 6 số tới {email che}".

**Email che:** 2 ký tự đầu + "•••@" + tên miền, ví dụ `ba•••@gmail.com`.

### 5.4 Xác minh email

Các phần căn giữa, cách nhau 16:
1. Tiêu đề **XÁC MINH EMAIL**.
2. Vòng Ø92 `#5BBAF7` có icon thư.
3. "Nhập mã 6 số vừa gửi tới **{email che}**" / "Mã dùng được trong 10 phút." (2 dòng, 23).
4. Ô mã 6 số.
5. Dòng báo.
6. Nút **XÁC MINH**, mờ khi chưa đủ 6 số. Bấm khi thiếu: "Nhập đủ 6 số".
7. "Chưa nhận được mã? Gửi lại sau 0:59" → hết giờ thì thành "Chưa nhận được mã? **Gửi lại mã**". Chờ **60 giây** giữa hai lần gửi. Gửi lại: xoá ô mã, đặt lại số lần thử, báo nhanh "Đã gửi mã mới tới {email che}".
8. "Không thấy thư? Xem cả mục Thư rác (Spam). · **Đổi email**" (20 `#5A7391`). Đổi email → màn Đăng ký, điền sẵn email.

Mã đúng thì báo nhanh "Đã xác minh email" → màn Đặt tên.

### 5.5 Quên mật khẩu

**Bước 1:**
1. Tiêu đề **QUÊN MẬT KHẨU**.
2. "Nhập email bạn dùng để đăng ký. Coinpybara sẽ gửi mã 6 số để bạn đặt mật khẩu mới."
3. Ô Email.
4. Dòng báo.
5. Nút `Blue` **GỬI MÃ** (đang chờ: "ĐANG GỬI…").

**Bước 2:**
1. Tiêu đề **ĐẶT MẬT KHẨU MỚI**.
2. "Nếu **{email che}** có tài khoản Coinpybara, mã 6 số đã được gửi tới đó."

   Câu này **không nói email có tài khoản hay không**: máy chủ luôn trả Ok cho bước 1.
3. Ô mã 6 số.
4. Dòng Gửi lại mã (như màn Xác minh).
5. Nhãn "Mật khẩu mới".
6. Ô mật khẩu mới.
7. Điều kiện mật khẩu.
8. Dòng báo.
9. Nút **ĐỔI MẬT KHẨU**.

Thành công thì về Đăng nhập Email, điền sẵn email, ô mật khẩu trống, báo nhanh "Đã đổi mật khẩu. Đăng nhập bằng mật khẩu mới nhé". Máy chủ đồng thời thu hồi mọi phiên khác của tài khoản (mục 2).

### 5.6 Đặt tên (lần đầu, mọi cách đăng nhập kể cả khách)

Các phần cách nhau 16:
1. Tiêu đề **CHÀO MỪNG!**
2. Pill trắng cao 44, viền 2 `#C9D8E8`, ✓ xanh + chữ 19 đậm `#3B5675`:
   - "Đã đăng nhập bằng Google · {email che}";
   - "Đã đăng nhập bằng Facebook";
   - "Đã đăng nhập bằng Apple · email ẩn";
   - "Đã tạo tài khoản bằng Email · {email che}";
   - "Tài khoản khách · chỉ lưu trên máy này".
3. Hàng: ảnh đại diện Ø112 viền 5 trắng (cùng ảnh góc trên-trái màn hình chính) + cột chữ:
   - nhãn "Đặt tên cho bạn" 28;
   - "Tên hiện ở hồ sơ, màn hình chính và trong ván. Đổi lại được trong Cài đặt." 20 `#5A7391`.
4. Hàng: ô tên (cao 76, bo 24, chữ 32, số đếm "n/12" 22 `#8FA4BC` ở mép phải trong ô) + nút xúc xắc vuông 76 `Blue`, nhãn đọc "Gợi ý tên ngẫu nhiên".
5. Dòng gợi ý.
6. Hàng: ô tích 44×44 bo 12 (tích: nền `#4FC896` viền `#2F9C6C` dấu ✓ trắng; bỏ tích: nền trắng viền `#A9BCD0`) + "Tôi đồng ý với **Điều khoản dịch vụ** và **Chính sách bảo mật**" (21). Hai link mở `TermsUrl` / `PrivacyUrl`: chuyển hai hằng này khỏi `SettingsPopup` sang một chỗ dùng chung. **Mặc định chưa tích.**
7. Nút **BẮT ĐẦU CHƠI** (đang chờ: "ĐANG TẠO NHÂN VẬT…").
8. Link "Dùng tài khoản khác" → `Logout()`, về màn chọn cách, báo nhanh "Đã thoát. Chọn cách đăng nhập khác nhé".

Quy tắc tên: **giống hộp Đổi tên** (HANDOFF Cài đặt mục 3.6a), chuẩn hoá NFC như `RenameDialog`. Dùng chung code kiểm tra.
- Bỏ dòng "Đây là tên hiện tại của bạn" vì ở đây chưa có tên.
- **Thêm** trạng thái chờ máy chủ: gõ xong 0,45 s mới gọi `CheckName`. Trong lúc chờ, dòng gợi ý trung tính "Đang kiểm tra tên…" và nút coi như chưa đủ điều kiện.

Điền sẵn ô tên:
- Google/Facebook/Apple trả về tên hợp lệ theo quy tắc (ví dụ "Minh Anh") thì điền sẵn;
- tên không hợp lệ (quá 12 ký tự…) thì để trống.

**Nút xúc xắc:** chọn ngẫu nhiên một tên khác tên đang có trong danh sách sau, rồi kiểm tra như khi gõ:

> Capy Quýt · Bánh Bao · Xu Vàng 7 · Capy Lười · Đậu Hũ · Mít Tơ Capy · Capy Búa Gỗ · Quýt Nhỏ 22

Danh sách để trong một mảng hoặc asset, dễ thêm. Chỉ cần tên còn trống khi kiểm tra.

**BẮT ĐẦU CHƠI** luôn bấm được (mờ khi chưa đủ):
- tên lỗi → báo nhanh đúng câu lỗi;
- đang kiểm tra → "Đợi kiểm tra tên xong nhé";
- trống → "Đặt tên từ 3 đến 12 ký tự trước đã";
- chưa tích → "Hãy đồng ý Điều khoản và Chính sách bảo mật để bắt đầu";
- đủ → `CreateProfile(name)` → Hướng dẫn màn 1 (mục 3.1).

### 5.7 Chữ trên nút khi đang chờ

| Nút | Khi đang chờ |
|---|---|
| ĐĂNG NHẬP | ĐANG ĐĂNG NHẬP… |
| TẠO TÀI KHOẢN | ĐANG TẠO… |
| XÁC MINH | ĐANG KIỂM TRA… |
| GỬI MÃ | ĐANG GỬI… |
| ĐỔI MẬT KHẨU | ĐANG ĐỔI… |
| BẮT ĐẦU CHƠI | ĐANG TẠO NHÂN VẬT… |
| Tiếp tục với {X} | Đang mở {X}… |

---

## 6. Hộp báo / sự cố

| Hộp | Vòng icon | Tiêu đề | Nội dung | Nút |
|---|---|---|---|---|
| Mất kết nối | `#8FA4BC`, wifi gạch | MẤT KẾT NỐI | Coinpybara cần mạng để chơi. Kiểm tra Wi-Fi hoặc dữ liệu di động rồi thử lại. | THỬ LẠI (`Blue`) |
| Bảo trì | `#FFB12E`, cờ lê | MÁY CHỦ ĐANG BẢO TRÌ | Dự kiến xong lúc {giờ}. Bạn quay lại sau nhé! | THỬ LẠI (`Blue`) |
| Bắt buộc cập nhật | `#4FC896`, mũi tên tải xuống | CÓ BẢN MỚI | Cập nhật Coinpybara lên bản mới nhất để tiếp tục chơi trực tuyến. | CẬP NHẬT (`Green`) → mở trang game trên Google Play / App Store. **Hộp không đóng** |
| Bị khoá | `#F25C5C`, ổ khoá | TÀI KHOẢN BỊ KHOÁ | Tài khoản ID {ID} bị khoá tới {ngày}. Cần hỗ trợ, gửi email tới {email hỗ trợ} kèm ID này. | ĐÃ HIỂU (xám) → màn Đăng nhập |
| Máy khác | `#5BBAF7`, hai thiết bị | ĐĂNG NHẬP Ở MÁY KHÁC | Tài khoản của bạn vừa vào game trên một máy khác. Mỗi lúc chỉ chơi được trên một máy. | ĐĂNG NHẬP LẠI (`Blue`) → scene Loading |
| Email trùng | `#B58CFF`, người | EMAIL ĐÃ CÓ TÀI KHOẢN | {email} đã có tài khoản Coinpybara tạo bằng Email. Đăng nhập bằng Email, rồi vào Cài đặt ▸ Tài khoản để liên kết Facebook. ("Facebook" thay bằng cách vừa bấm) | HUỶ (xám) · DÙNG EMAIL (`Blue`) → Đăng nhập Email, điền sẵn email |
| Tài khoản khách | `#FFB12E`, người | TÀI KHOẢN KHÁCH | Dữ liệu chỉ lưu trên máy này: xoá game hoặc đổi máy là mất hết. Bạn liên kết Google, Facebook hoặc Email lúc nào cũng được trong Cài đặt. | QUAY LẠI (xám) · CHƠI NGAY (`Green`) |
| Nhắc liên kết | `#5BBAF7`, đám mây + mũi tên lên | GIỮ TIẾN ĐỘ CỦA BẠN | Bạn đang chơi bằng tài khoản khách. Xoá game hoặc đổi máy là mất Quýt, Ngọc và vật phẩm. Liên kết ngay để giữ lại và nhận 300 Ngọc qua Hộp thư. | ĐỂ SAU (xám) · LIÊN KẾT NGAY (`Green`) |

- Path icon của từng hộp nằm trong `icons()` của `login-flow-mockup.dc.html`: `wifiOff`, `wrench`, `download`, `lock`, `devices`, `user`, `cloud`.
- Nướng icon thành sprite trắng 128×128 như các đợt trước (`FigmaSkin` / `SvgPath`).
- Giờ, ngày, email hỗ trợ trong hộp do máy chủ trả về. Bản giả dùng chuỗi cố định.

---

## 7. Tài khoản khách và nhắc liên kết

- **Vé (phiên) của khách không bao giờ tự hết hạn.** Mất vé là mất luôn tài khoản: khách bỏ game 90 ngày rồi quay lại vẫn phải vào được.
- **Có liên kết bất kỳ cách nào là hết là khách:** `IsGuest = false`, nhãn và chấm đỏ tự mất.
- **`LinkReminder`** chỉ chạy ở màn hình chính, **không bao giờ giữa ván**, và mỗi lần vào màn hình chính chỉ hiện tối đa một hộp. Hộp nhắc hiện khi:
  1. **Lần đầu về màn hình chính sau khi xong Hướng dẫn.** Điều kiện "xong Hướng dẫn" giống điều kiện mở Xếp hạng / Cửa hàng (Phụ lục 14). Nhắc xong đặt cờ `remindedAfterTutorial`.
  2. **Mỗi lần mở game vào màn hình chính**, nếu đã qua mục 1 và lần nhắc trước cách **từ 3 ngày** trở lên (ngày theo giờ máy).
  3. **Trước lần nạp Ngọc đầu tiên** ở Cửa hàng ▸ Nạp Ngọc: hiện hộp nhắc trước khi mua. ĐỂ SAU thì vẫn cho mua (chưa chốt, mục 12).
- **Chấm đỏ** Ø22 (`#F25C5C`, viền 3 trắng) hiện cho tới khi liên kết, ở nút Cài đặt ngoài màn hình chính và tab Tài khoản trong Cài đặt.
- **ĐỂ SAU:** ghi `remindLast` = hôm nay, báo nhanh "Sẽ nhắc lại sau vài ngày".
- **LIÊN KẾT NGAY:** mở Cài đặt ở tab Tài khoản.

---

## 8. Cài đặt ▸ Tài khoản (sửa pop-up đã có)

Xem tab Tài khoản trong `Docs/settings-popup-mockup.dc.html`. Hai pill "Máy: Android / iOS" và "Tài khoản: Đã liên kết / Khách" ở góc trên-trái chỉ để xem mockup.

### 8.1 Bố cục khung nội dung

Từ trên xuống, cách nhau 14: thẻ hồ sơ (giữ, cao 150) → **thẻ Liên kết tài khoản (mới, cao ~170)** → dòng Đăng xuất → dòng Xoá tài khoản. **Bỏ** dòng "Đăng nhập bằng". Tổng ~586, vừa khung 604.

### 8.2 Thẻ hồ sơ

Khi là khách, thêm nhãn sau nút sao chép ID:
- chữ "Tài khoản khách";
- cao 36, bo 18, nền `#FFE36A`, viền 2 `#C25E00`;
- chữ 18 đậm `#7A3E00`.

### 8.3 Thẻ "Liên kết tài khoản"

- **Khung thẻ:** nền trắng, viền 2 `#DCE5EF`, bo 24, độ dày 4 `rgba(30,58,95,0.1)`, lề 14 / 22 / 16.
- **Hàng đầu:** vòng Ø56 `#5BBAF7` có icon chìa khoá (`key`, đã có từ Cài đặt), rồi cột chữ:
  - Tiêu đề **"Liên kết tài khoản"**: 27 đậm `#1E3A5F`. User đã sửa chữ này.
  - Dòng phụ 18:
    - tài khoản thường: "Liên kết thêm để vào game bằng cách nào cũng được." (`#5A7391`, user đã sửa);
    - khách: "Tài khoản khách chỉ lưu trên máy này. Liên kết để không mất dữ liệu." (đậm `#A34E00`).
- **Hàng ô:** cách hàng đầu 12. Các ô chia đều chiều ngang, cách nhau 12, cao 68, bo 18. Thứ tự: **Google, Facebook, Apple (chỉ iOS), Email**.
- **Mỗi ô:** logo 32 (Email dùng icon thư nét `#3B5675`) + cột chữ: tên 19 đậm `#1E3A5F`, dưới là dòng 15.
  - **Đã liên kết:** nền `#F2FCF7`, viền 3 `#4FC896`. Dòng dưới "✓ {nhãn}" màu `#2F9C6C`, dài thì "…" (ví dụ "✓ ca•••@gmail.com", "✓ Ngọc Anh", "✓ email ẩn"). **Không bấm được.**
  - **Chưa liên kết:** nền trắng, viền 3 `#5BBAF7`, độ dày 4 `#2A6FA8`. Dòng dưới "+ Liên kết" (Email: "+ Thêm"), màu `#2A6FA8`. **Cả ô là một nút.** Nhãn đọc: "Liên kết Google" / "Thêm đăng nhập bằng Email".

### 8.4 Liên kết

- **Google / Facebook / Apple:** `Link(p)`.
  - **Ok:**
    - khách liên kết lần đầu → pop-up QUÀ LIÊN KẾT (mục 9.1);
    - còn lại → báo nhanh "Đã liên kết {X}".

    Ô đổi sang trạng thái đã liên kết.
  - **Huỷ:** báo nhanh "Đã huỷ liên kết {X}".
  - **`AccountTakenByOther`, tài khoản thường:** hộp hỏi chỉ một nút
    - Tiêu đề "Không liên kết được".
    - Nội dung "Tài khoản {X} này đã gắn với một tài khoản Coinpybara khác. Hãy chọn tài khoản khác."
    - Nút **ĐÃ HIỂU** (`Blue`).

    Không gộp hai tài khoản.

    → `ConfirmDialog` cần thêm chế độ một nút.
  - **`AccountTakenByOther`, khách:** hộp hỏi
    - Tiêu đề "Đã có tài khoản khác".
    - Nội dung "Tài khoản {X} này đã có dữ liệu Coinpybara. Chuyển sang đó thì tài khoản khách trên máy này sẽ mất."
    - Nút **HUỶ** (`Blue`) · **CHUYỂN** (đỏ). CHUYỂN → `SwitchToTakenAccount` → scene Loading → vào tài khoản đó. **Không có quà.**
- **Email:** hộp **THÊM EMAIL** 760 rộng, kiểu hộp phụ của Cài đặt.
  - **Bước 1:**
    - Tiêu đề **THÊM EMAIL**.
    - "Dùng email và mật khẩu này để vào tài khoản trên máy khác."
    - Ô Email, ô Mật khẩu, điều kiện mật khẩu, dòng báo.
    - Nút HUỶ (xám) · **TIẾP TỤC** (`Green`, mờ khi chưa đủ).
    - Lỗi: email sai dạng, mật khẩu chưa đạt, "Email này đã thuộc một tài khoản Coinpybara khác".
  - **Bước 2:**
    - Tiêu đề **XÁC MINH EMAIL**.
    - "Nhập mã 6 số vừa gửi tới **{email che}**. Mã dùng được trong 10 phút."
    - Ô mã.
    - Nút HUỶ · **XÁC MINH**.

    Mockup Cài đặt vẽ ô mã đơn giản thành một ô dài. **Trong game dùng chung component 6 ô của màn Xác minh** cho đồng bộ, có dòng Gửi lại mã như mục 5.4.
  - Hộp Thêm email cũng dùng cách A của mục 4.5 khi bàn phím mở.
- **Không có nút gỡ liên kết** (user chốt).

### 8.5 Đăng xuất khi là khách

- Dòng phụ đổi thành "Tài khoản khách: đăng xuất là mất toàn bộ dữ liệu".
- Hộp hỏi:
  - Tiêu đề "Đăng xuất?"
  - Nội dung "Tài khoản khách chưa liên kết: đăng xuất là mất hết Quýt, Ngọc và vật phẩm. Liên kết trước để giữ lại."
  - Nút HUỶ · **VẪN THOÁT** (đỏ).
- Đăng xuất khách = xoá tài khoản khách (bản giả: như `DeleteAccount`) → scene Loading.

Tài khoản thường vẫn dùng hộp Đăng xuất cũ.

### 8.6 Chấm đỏ

Chấm đỏ trên tab Tài khoản (Ø22, góc trên-phải tab: phải 14, trên 12) khi là khách.

---

## 9. Quà liên kết 300 Ngọc

### 9.1 Pop-up QUÀ LIÊN KẾT

- **Khung:** panel kem rộng 800, lề 34 / 48 / 44, trên nền tối 0,55.
- **Tiêu đề:** **QUÀ LIÊN KẾT** 50.
- **Hình:** vùng 300×256.
  - Đốm sáng tròn Ø260, chuyển `#FFF1B8 → trong suốt`.
  - Ảnh `Pack_Ngoc_3` (túi Ngọc của Cửa hàng) 220×220.
  - Chồng ở mép dưới: nhãn cam cao 58, bo 29, nền `#FFE36A → #FFB12E → #F08A12`, viền 3 / độ dày 4 `#C25E00`. Trong nhãn: `Icon_Ngoc` 42 + chữ "300 Ngọc" 32 trắng viền `#A34E00`.
- **Nội dung:** 24 `#3B5675`.
  - Tài khoản mới: "Cảm ơn bạn đã tạo tài khoản bằng {X}. Nhóm gửi bạn 300 Ngọc, quà đang chờ trong Hộp thư."
  - Khách vừa liên kết: "Tài khoản đã liên kết với {X}: đổi máy hay cài lại game cũng không mất dữ liệu. Nhóm gửi bạn 300 Ngọc, quà đang chờ trong Hộp thư."
- **Nút:**
  - ĐỂ SAU (xám): báo nhanh "Quà vẫn nằm trong Hộp thư".
  - **MỞ HỘP THƯ** (`Green`): mở Hộp thư, chọn sẵn thư quà. Từ Cài đặt thì đóng Cài đặt trước.
- **Khi nào hiện:**
  - **khách vừa liên kết lần đầu:** ngay sau khi liên kết xong, trong Cài đặt;
  - **tạo tài khoản bằng cách thật:** lần đầu vào màn hình chính (`MainMenuController` hỏi `Mail.PendingGiftPopup`), tức sau Hướng dẫn màn 1. Không chen vào lúc đang học chơi.
- Hiện xong gọi `MarkGiftPopupShown`. **Mỗi thư quà chỉ báo một lần.**

### 9.2 Hộp thư

Xem `Docs/mail-gift-mockup.dc.html`.

**Khung:**
- Pop-up 1500×800 giữa màn, khung kem như Cài đặt.
- Đầu pop-up:
  - icon `Icon_Mail` 68 + tiêu đề **HỘP THƯ** 54;
  - ô Ngọc hiện có ở bên phải tiêu đề: nền `#1E3A5F`, viền 3 `#0F2440`, `Icon_Ngoc` 44 + số 26 trắng;
  - nút đóng hồng Ø76 như Cài đặt.

**Cột trái: danh sách**
- Kích thước 420×644, nền `#EAF2FA`, viền 2 `#C9D8E8`, bo 30, lề 16, các thư cách nhau 12.
- **Mỗi thư:** cao 112, bo 24, nền trắng.
  - Thư đang chọn: viền 3 `#FFB12E`, độ dày 4 `#C25E00`.
  - Ô ảnh 72 bo 20 nền `#FFF4D6`, trong có túi Ngọc 56. Đã nhận quà thì ô ảnh xám, alpha 0,6.
  - Tiêu đề 23 đậm, dài thì "…".
  - "Nhóm Coinpybara · dd/MM" 17.
  - Nhãn 16 đậm: "Có quà: 300 Ngọc" (`#C25E00`) / "Đã nhận quà" (`#5A7391`).
  - Chưa đọc: chấm đỏ Ø20 ở góc trên-phải.
- Không có thư nào: "Chưa có thư nào." ở giữa (tự quyết).

**Cột phải: nội dung thư**
- Kích thước 984×644, nền trắng, viền 2 `#C9D8E8`, bo 30, lề 30 / 40.
- **Người gửi:** ảnh đại diện capy Ø60 + "Nhóm Coinpybara" 21 đậm / "{dd/MM/yyyy} · Quà không hết hạn" 17.
- **Tiêu đề thư:** 36 đậm.
- **Thân thư:** 23 `#3B5675`, dòng cao 1,5.
  - Mở bằng "Chào **{Tên}**,".
  - Rồi 2 đoạn theo loại thư (mục 9.3).
  - Ký "Nhóm Coinpybara" đậm.
- **Ô quà đính kèm:** dính đáy.
  - Khung: nền `#FFF8E6`, viền 2 nét đứt `#F0B429`, bo 24.
  - Chữ "Quà đính kèm" 20 `#7A4A00`.
  - Ô quà cao 76: `Icon_Ngoc` 52 + "300 Ngọc" 26. Viền `#F0B429`; đã nhận thì viền `#4FC896` và thêm "✓ Đã nhận".
  - Nút **NHẬN QUÀ** (`Green`) ở mép phải. Đã nhận thì nút "ĐÃ NHẬN", xám mờ, không bấm được.

**Mở thư và nhận quà**
- Mở thư thì `MarkRead`.
- NHẬN QUÀ:
  - `Claim`: Ngọc cộng vào `PlayerProfile`;
  - **dùng `GemFlyView`** cho Ngọc bay từ ô quà về ô Ngọc ở đầu pop-up, như pop-up Nhiệm vụ;
  - báo nhanh "+300 Ngọc".
- Thư có quà **không hết hạn**. Nhận quà xong thư vẫn ở đó. Chưa có chức năng xoá thư (để sau).

**Màn hình chính**
- Nút Hộp thư ra khỏi `comingSoonButtons`, mở pop-up này.
- Số đỏ trên nút = `Mail.BadgeCount`, kiểu số đỏ của nút Nhiệm vụ.

### 9.3 Nội dung thư (`{X}` = Google / Facebook / Apple / Email)

| | Thư `link_gift` (khách liên kết lần đầu) | Thư `welcome_gift` (tạo tài khoản bằng cách thật) |
|---|---|---|
| Tiêu đề | Quà liên kết tài khoản | Quà chào mừng |
| Đoạn 1 | Cảm ơn bạn đã liên kết tài khoản với {X}. Từ giờ Quýt, Ngọc và vật phẩm của bạn được giữ an toàn: đổi máy hay cài lại game, chỉ cần đăng nhập bằng {X} là vào lại đúng tài khoản này. | Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã gắn với {X}, nên đổi máy hay cài lại game, chỉ cần đăng nhập bằng {X} là vào lại đúng tài khoản này. |
| Đoạn 2 | Nhóm gửi bạn 300 Ngọc làm quà. Chúc bạn đấu giá thật vui! | Nhóm gửi bạn 300 Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui! |
| Quà | 300 Ngọc | 300 Ngọc |

Bản giả để chữ trong code. Bản thật do máy chủ gửi kèm thư.

---

## 10. Hành vi chung

- **Đang chờ máy chủ:** nút vừa bấm đổi chữ (mục 5.7), mọi nút gửi khác **không nhận bấm**. Ô nhập vẫn gõ được.
- **Mất mạng giữa chừng:** lệnh trả `Offline` → hộp MẤT KẾT NỐI. THỬ LẠI chạy lại đúng lệnh đó (giữ một `Action retry`).
- **Ẩn/hiện mật khẩu:** trạng thái dùng chung cho mọi ô mật khẩu trong một lần mở màn.
- **Chuyển màn trong panel:** xoá dòng báo và viền đỏ của màn cũ. Giữ email đã gõ khi đi qua lại giữa Đăng nhập Email, Đăng ký và Quên mật khẩu.

---

## 11. Phát hành và máy chủ thật (ghi để sau, không làm đợt này)

- **iOS:** App Store (quy tắc 4.8) yêu cầu: app có đăng nhập bằng Google/Facebook phải có thêm một cách đăng nhập tương đương, chỉ lấy tên + email, cho phép ẩn email, không theo dõi quảng cáo khi chưa đồng ý. **Sign in with Apple** là cách an toàn nhất để qua duyệt, nên nút Apple đã có chỗ trên iOS.
- **Google / Facebook / Apple thật:** SDK trả về ID token. **Máy chủ** kiểm token với nhà cung cấp rồi định danh tài khoản theo mã người dùng của nhà cung cấp, **không theo địa chỉ email**. Cần cấu hình dự án Google Cloud/Firebase (khoá ký bản build), ứng dụng Facebook, App ID của Apple.
- **Email + mật khẩu:**
  - Máy chủ băm mật khẩu (bcrypt / argon2) và đếm số lần sai **ở phía máy chủ**: 5 lần → khoá 5 phút.
  - Báo lỗi chung, không lộ email nào đã có tài khoản.
  - Mã 6 số: hạn 10 phút, 5 lần thử, gửi lại sau 60 giây.
  - Cần dịch vụ gửi email, cấu hình để thư không vào Spam.
- **Phiên:**
  - Vé tự gia hạn mỗi lần mở game; tài khoản đã liên kết hết hạn nếu bỏ game khoảng 60–90 ngày (máy chủ chốt).
  - **Vé khách không hết hạn.**
  - Lưu vé trong Android Keystore / iOS Keychain, không để trong PlayerPrefs.
  - Đổi mật khẩu thì thu hồi mọi vé.
  - Một tài khoản chỉ một phiên đang chơi: phiên mới đẩy phiên cũ ra (`Kicked`).
- **Quà:** máy chủ tự quyết gửi và chỉ gửi một lần. Không gửi theo yêu cầu của máy khách.

---

## 12. Chỗ tự quyết / chưa chốt (ghi vào walkthrough)

**Mình đề xuất, Claude Code cứ làm theo nếu không thấy vướng:**
1. Màn Đăng nhập là panel trong scene Loading. Sau khi đăng nhập thì hiện lại thanh với dòng "Đang vào game…" trong lúc nạp scene đích.
2. Back của Android làm như nút Quay lại; ở màn chọn cách và màn Đặt tên thì bỏ qua.
3. Hộp thư không có thư nào thì hiện "Chưa có thư nào."
4. Hộp thư chưa có xoá thư; thư có quà không hết hạn.
5. Bản giả chỉ có một bộ dữ liệu trên máy (mục 3.4).
6. Ô mã trong hộp Thêm email dùng 6 ô như màn Xác minh, khác mockup Cài đặt.

**Cần user quyết (chưa chốt, đang làm theo mặc định):**
- **Nạp Ngọc khi là khách:** đang làm "hiện hộp nhắc trước lần nạp đầu, ĐỂ SAU vẫn cho mua". Phương án khác là bắt liên kết trước khi nạp, để tránh mất tiền thật khi mất máy.
- **URL** Điều khoản, Bảo mật, trang Hỗ trợ, email hỗ trợ: vẫn trống.
- **Số ngày hết hạn phiên** cho tài khoản đã liên kết (đề xuất 60–90 ngày, tự gia hạn).

---

## 13. File dự kiến

| File | Việc |
|---|---|
| `Scripts/Account/AuthTypes` | `AuthProvider`, `AuthStatus`, `AuthResult`, `LinkedLogin` |
| `Scripts/Account/IAccountService`, `LocalAccountService`, `FakeAuthConfig` (+ `Assets/Data/FakeAuthConfig.asset`) | Mở rộng interface, viết lại bản giả, dữ liệu thử |
| `Scripts/Account/NameRules` (hoặc tách từ `RenameDialog`) | Quy tắc tên dùng chung cho Đổi tên và Đặt tên |
| `Scripts/Account/LegalLinks` | `TermsUrl`, `PrivacyUrl`, `SupportUrl` dùng chung (chuyển từ `SettingsPopup`) |
| `Scripts/Loading/AuthStep`, `LoadingScreenController` | Bước xác thực, hiện màn Đăng nhập, nạp scene đích sau khi đăng nhập |
| `Scripts/Login/LoginScreen` + các màn (`LoginHubView`, `EmailLoginView`, `RegisterView`, `VerifyView`, `ForgotView`, `ProfileView`) | Panel đăng nhập, chuyển màn, nút Quay lại, thông báo nhanh |
| `Scripts/Login/CodeInput`, `PasswordField`, `PasswordChecks`, `KeyboardAvoider` | Ô mã 6 số, ô mật khẩu có mắt, điều kiện mật khẩu, né bàn phím |
| `Scripts/UI/NoticeDialog` | Hộp báo có vòng icon, 1–2 nút (mục 4.4), dùng ở mọi scene |
| `Scripts/Mail/MailTypes`, `IMailService`, `LocalMailService`, `MailPopup`, `MailRow`, `GiftPopup` | Hộp thư, thư quà, pop-up quà |
| `Scripts/Menu/LinkReminder`, `MainMenuController` | Nhắc liên kết, nút Hộp thư + số đỏ, chấm đỏ Cài đặt, pop-up quà lần đầu, xử lý `SessionLost` |
| `Scripts/Settings/SettingsPopup`, `LinkCard`, `LinkTile`, `LinkEmailDialog`, `ConfirmDialog` (thêm chế độ 1 nút) | Tab Tài khoản mới (mục 8) |
| `Scripts/Shop/…` (trang Nạp Ngọc) | Hộp nhắc trước lần nạp đầu khi là khách |
| `Scripts/Tutorial/TutorialManager`, `PlayerProfile` | Vào Hướng dẫn màn 1 thẳng từ Loading; `ResetAll` xoá thêm khoá mới |
| `Editor/LoginBuilder` (hoặc trong `LoadingBuilder`), `Editor/MailPopupBuilder`, `SettingsPopupBuilder`, `MainMenuBuilder` | Dựng panel đăng nhập, Hộp thư, sửa Cài đặt, màn hình chính |
| `Editor/…` menu `Coinpybara ▸ Giả lập ▸ …` | Đăng nhập ở máy khác, xoá phiên |
| `Assets/Sprites/UI/Login/Logo_*.png` | Chép từ `Docs/login-logos/` |
| `Editor/FigmaSkin` / `SvgPath` | Nướng icon mới: wifi gạch, cờ lê, tải xuống, ổ khoá, hai thiết bị, người, đám mây, mắt, mắt gạch, xúc xắc, thư |

---

## 14. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Chuỗi có số ghép với chữ ("n/12", "còn 3 lần thử", "Thử lại sau 4:59") thì **ghép thành một chuỗi rồi gán vào Text**.
- Chữ có viền dày (tiêu đề, chữ trên nút) phải chừa chỗ cho viền, đừng để ô chứa cắt mất mép chữ.
- Mỗi menu Editor một việc. Builder chạy lại không đè chỗ user đã chỉnh trong asset dữ liệu (`FakeAuthConfig`).
- Làm xong thì thêm phụ lục mới vào `Docs/walkthrough.md`, đánh số tiếp sau phụ lục cuối, ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - cách thử từng tình huống bằng `FakeAuthConfig` và dữ liệu thử;
  - chỗ tự quyết ở mục 12;
  - "chưa chạy thử trong Unity" nếu chưa chạy.
