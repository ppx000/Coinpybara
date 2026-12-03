# Bàn giao tiếp tục — Coinpybara (25/11/2026)

> **Đã lỗi thời (ghi chú 03/12/2026).** Mục 1 (cách làm việc) vẫn đúng. Phần còn lại là bản 25/11: số phụ lục hiện tới **72** (không phải 36); bản giả `LocalAccountService` + `FakeAuthConfig` + menu Giả lập đã xoá 02/12 (tài khoản chạy thật bằng Firebase + máy chủ Cloudflare); gần hết danh sách "Vẫn là bản giả" đã làm thật (Google / Facebook, đẩy máy cũ, bảo trì, lưu dữ liệu lên máy chủ; riêng kiểm tên trùng còn chờ, là K19 Đợt F). Đọc `Docs/walkthrough.md` Phụ lục 65–72 và `Docs/ChotLoi_02-12.md` để biết hiện trạng. Script kiểm biên dịch ở mục 1 gắn cứng `C:UnityCoinpybara` — đổi đường dẫn nếu máy khác.

> Dành cho agent tiếp nhận project Unity `C:\Unity\Coinpybara` (Unity 2022.3.62f3, URP, Android ngang).
> Người dùng nói tiếng Việt. Mọi trao đổi, chú thích code, tài liệu đều viết **tiếng Việt có dấu**.
> Tài liệu chính của project: `Docs/walkthrough.md`. Mỗi đợt việc xong thì thêm một **Phụ lục** đánh số tiếp theo (đã tới **Phụ lục 72** ở 03/12/2026).

---

## 1. Cách làm việc với người dùng (bắt buộc)

1. **Đề xuất trước, làm sau.** Việc thay đổi thiết kế hoặc kiến trúc: nêu 2–3 phương án kèm ưu/nhược, chờ người dùng chốt rồi mới code. Việc đã giao rõ hoặc lỗi nhỏ thì làm luôn.
2. **Hỏi từng câu một.** Nhiều điểm cần chốt thì hỏi lần lượt, không dồn một lúc.
3. **Không tự thêm thứ không được yêu cầu.** Không tự chế đường dự phòng hay "chốt an toàn". Thiếu dữ liệu bắt buộc thì `Debug.LogError` rồi dừng. Thấy cần thêm gì thì nêu ra cho người dùng quyết.
4. **Người dùng báo lỗi lúc đang làm việc khác thì chỉ GHI LẠI** vào danh sách chờ (mục 5), không sửa ngay, trừ khi họ nói "sửa" / "sửa luôn".
5. **Người dùng tự dựng scene bằng menu Editor.** Agent viết script và builder; người dùng bấm menu và Play. Không sửa tay file `.unity` / `.prefab`. Sửa builder rồi bảo người dùng chạy lại menu.
6. **Mỗi menu Editor làm một việc**, tên menu nói đúng việc đó. Nhóm menu bằng priority: chênh nhau ≥ 11 thì Unity chèn vạch ngăn. Builder chạy lại không được ghi đè asset dữ liệu người dùng đã chỉnh (catalog, `FakeAuthConfig`…).
7. **Lỗi hiển thị Unity:** đọc cấu trúc object con trước khi đoán. Thường là lớp đè, không phải transform.
8. Mỗi lần làm xong, báo rõ "**chưa chạy thử trong Unity**" nếu chưa chạy. Có thể đọc log thật ở `%LOCALAPPDATA%\Unity\Editor\Editor.log`.

### Bẫy kỹ thuật đã gặp

- **Sửa file tiếng Việt bằng công cụ Edit/Write.** Không dùng `perl -pi`; PowerShell thay chuỗi hàng loạt dễ nuốt ký tự. Biến PowerShell không phân biệt hoa thường nên dễ trùng tên.
- **TMP + font Baloo 2:** khung chữ thấp hơn 1,6 em mà bật `Ellipsis` thì TMP xoá sạch chữ. Font **không có ký tự ✓**, nên mọi dấu tích phải dùng icon.
- **`FigmaSkin`:** nút có "độ dày" thì vẽ bóng thành lớp đặc NẰM DƯỚI mặt nút (`SettingsPopupBuilder.Raised`). Không dùng Drop, sẽ hở một đường sáng.
- **MonoBehaviour / ScriptableObject** phải nằm trong file trùng tên class.
- **Canvas** dùng 1920×1080, `matchWidthOrHeight = 0.5`. Trên màn 20:9 thành khung 2145×965, trùng toạ độ các mockup `.dc.html`.

### Kiểm tra biên dịch không cần mở Unity

Script PowerShell, chạy bằng `powershell -NoProfile -ExecutionPolicy Bypass -File check.ps1` (máy không có Python):

```powershell
$ErrorActionPreference = 'Stop'
$proj = 'C:\Unity\Coinpybara'; $out = $PSScriptRoot
Push-Location $proj
[xml]$x = Get-Content 'Assembly-CSharp-Editor.csproj'
$refs = $x.Project.ItemGroup.Reference | ? { $_.HintPath } | % { $_.HintPath } | ? { $_ -notmatch 'ScriptAssemblies.Assembly-CSharp.dll' }
$defs = ($x.Project.PropertyGroup | ? { $_.DefineConstants } | Select -First 1).DefineConstants
$src = Get-ChildItem -Recurse -Filter *.cs Assets | ? { $_.FullName -notmatch 'Assets.(Plugins|Firebase|ExternalDependencyManager).' } | % { $_.FullName }
$lines = @('-target:library','-nostdlib+','-nowarn:CS0649,CS0414,CS0169,CS0618','-langversion:9',"-out:$out\check.dll","-define:$defs")
$lines += $refs | % { "-r:`"$_`"" }; $lines += $src | % { "`"$_`"" }
$lines | Set-Content -Encoding utf8 "$out\build.rsp"
& dotnet 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Data\DotNetSdkRoslyn\csc.dll' "@$out\build.rsp" | Select-String 'error'
Pop-Location
```

Phải bỏ `Assets/Plugins`, `Assets/Firebase`, `Assets/ExternalDependencyManager` ra khỏi danh sách source: các thư mục này có asmdef riêng, đưa vào sẽ ra lỗi giả. File `.cs` mới mà Unity chưa sinh lại csproj thì vẫn được tính, vì script quét toàn bộ thư mục `Assets`.

---

## 2. Việc vừa xong: Đăng nhập (HANDOFF_Coinpybara_DangNhap.md)

Chi tiết ở **Phụ lục 35** (bản giả) và **Phụ lục 36** (Firebase) của walkthrough.

- **Màn Đăng nhập** là Canvas riêng trong scene Loading:
  - 6 màn: chọn cách, Email, Đăng ký, Xác minh, Quên mật khẩu, Đặt tên;
  - code ở `Scripts/Login/*`, builder `Editor/LoginBuilder.cs`;
  - widget dùng chung ở `Editor/LoginKit.cs`.
- **Hộp báo dùng chung** `Scripts/UI/NoticeDialog.cs`, prefab `Resources/UI/NoticeDialog.prefab` (menu **Dựng hộp báo**): mất mạng, bảo trì, cập nhật, khoá, máy khác, email trùng, khách, nhắc liên kết.
- **Cài đặt ▸ Tài khoản:** thẻ Liên kết (`LinkCard`, `LinkTile`), hộp Thêm email (`LinkEmailDialog`), chấm đỏ, nhãn khách.
- **Hộp thư + pop-up Quà liên kết 300 Ngọc:** `Scripts/Mail/*`, builder `MailPopupBuilder.cs` (gọi từ Dựng màn hình chính).
- **Nhắc khách liên kết:** `Scripts/Menu/LinkReminder.cs`. Hộp nhắc cũng hiện trước lần nạp Ngọc đầu tiên (`ShopTopUpPage`).
- **Đăng nhập thật bằng Firebase Authentication** (gói Spark miễn phí), project `coinpybara-a7d66`:
  - `GameServices.Account = new FirebaseAccountService(...)` trong `Scripts/Account/IAccountService.cs`;
  - ~~bản giả `LocalAccountService` + `FakeAuthConfig` vẫn giữ~~ — đã xoá 02/12/2026 (Phụ lục 68);
  - đợt 1 làm thật: **khách ẩn danh + Email/mật khẩu**. Xác minh email và quên mật khẩu dùng **link trong thư**, không dùng mã 6 số (người dùng đã đồng ý đổi màn);
  - SDK Firebase Auth 14.2.0 đã import. Cấu hình ở `Assets/google-services.json` và `Assets/StreamingAssets/google-services-desktop.json`;
  - console đã bật Email/Password, Anonymous, Google (Google chỉ để đặt tên công khai, chưa dùng). Mẫu thư đã chọn tiếng Việt.
- **Các sửa sau lần chạy thử 25/11**, đã có trong code:
  - chờ Firebase nạp xong phiên đã lưu rồi mới đọc;
  - chỉ kết thúc phiên khi tài khoản bị xoá, hoặc vé bị thu hồi mà không phải khách;
  - email chưa xác minh không tính là đã liên kết; thêm email lần nữa thì gỡ email cũ ra;
  - quà liên kết chỉ gửi khi email đã xác minh;
  - tạo tài khoản mới thì xoá tiến độ chơi trên máy;
  - làm mới vé ngay sau khi gắn email;
  - "+300" ở Hộp thư nằm đúng cạnh ô Ngọc.

**Thứ tự menu khi cần dựng lại:**
1. Dựng pop-up Cài đặt
2. Dựng hộp báo
3. Dựng màn Loading + Đăng nhập
4. Dựng dữ liệu Hướng dẫn
5. Dựng màn hình chính

**Vẫn là bản giả (để đợt sau) — danh sách này là của 25/11, nay đã làm thật gần hết (xem ghi chú đầu file):**
- Google, Facebook, Apple: đang báo "… sẽ có ở bản sau";
- kiểm tên trùng: luôn trả "còn trống";
- Hộp thư và quà: lưu trên máy;
- đẩy máy cũ ra: chỉ có menu **Coinpybara ▸ Giả lập** (nay do máy chủ, Phụ lục 66);
- bảo trì / bắt buộc cập nhật: đọc `FakeAuthConfig.server` (nay do máy chủ trả qua `/v1/health`, Phụ lục 68, 70);
- **dữ liệu chơi (`PlayerProfile`) chỉ lưu trên máy** (nay lưu hộ lên máy chủ, Phụ lục 65).

---

## 3. Việc tiếp theo — theo thứ tự đã đề xuất (người dùng chưa chốt, hỏi lại trước khi làm)

### 3.1 Lỗi đăng nhập Email sai mật khẩu báo "Có lỗi xảy ra"

`Editor.log` ghi hai lần: `[Firebase] Lỗi Failure: An internal error has occurred.` từ `FirebaseAccountService.SignInEmail` → `Map`.

Nhiều khả năng đây là lỗi `INVALID_LOGIN_CREDENTIALS`. Firebase có chế độ chống dò email: sai email và sai mật khẩu gộp làm một lỗi. Bản SDK chạy trong Editor trả lỗi này về dưới dạng `AuthError.Failure`, không phải `WrongPassword`.

Hướng sửa: trong `SignInEmail`, coi `AuthError.Failure` cũng là `WrongCredentials` (đếm lần sai, báo "Email hoặc mật khẩu chưa đúng · còn N lần thử"). Nên kiểm thêm nội dung thông báo lỗi nếu có. Thử lại bằng email đúng + mật khẩu sai, và email không tồn tại.

### 3.2 Commit git

- Repo ở nhánh `main`, đang có khoảng 309 file thay đổi chưa commit. Commit gần nhất: `17b98ca`. Remote là GitHub private; máy không có `gh`.
- **Phải sửa `.gitattributes` trước khi commit.** Thêm LFS cho `*.dll`, `*.so`, `*.bundle`, `*.aar`, `*.srcaar`, `*.exe`, `*.jar`.
  - Lý do: `Assets/Firebase/Plugins/x86_64/FirebaseCppApp-14_2_0.bundle` nặng **100,3 MB**, vượt giới hạn 100 MB của GitHub. Các file `.so`, `.dll`, `.srcaar` / `.aar` của Firebase cũng từ 16–79 MB.
- Quyết định với người dùng việc có commit `Assets/GeneratedLocalRepo` hay không: thư mục này do Android Resolver sinh ra.
- `google-services.json` được phép commit vì repo là private.
- **Chỉ commit khi người dùng đồng ý.**

### 3.3 Danh sách lỗi đã ghi (người dùng muốn sửa sau khi xong đăng nhập)

1. **Nhạc trong ván (`mus_game_base`) vẫn còn khoảng lặng ở đầu.**
   - Phụ lục 34 đã thêm `SoundDef.startOffset` (6,6 s), áp dụng trong `AudioService` (khoảng dòng 304).
   - **Phát hiện:** trong `Assets/Data/SoundCatalog.asset`, mục `mus_game_base` không có dòng `startOffset`, tức giá trị đang là 0.
   - Kiểm tra `Editor/SoundBuilder.cs`: menu "Âm thanh ▸ Dựng danh mục âm thanh" chỉ điền ô còn giá trị mặc định cũ. Có thể người dùng chưa chạy lại menu, hoặc builder không điền trường mới cho asset đã có.
2. **Hướng dẫn: âm "Tới lượt bạn" (`turn_you`) phát khi chưa bấm nút bắt đầu Hướng dẫn.**
   - Phát từ `Scripts/Audio/MatchAudio.cs`, sự kiện `TurnManager.OnTurnStarted` (khoảng dòng 45–47).
   - Cần chặn khi `TutorialManager` đang chờ người chơi bấm bắt đầu.
3. **Hướng dẫn màn 1, bước "Bảng tin báo ngay chuyện vừa xảy ra…":** vùng sáng khoanh dải bảng tin trên cùng nhưng lúc đó chưa có thông báo nào. Đề xuất cho người dùng chọn: hiện một thông báo mẫu đúng lúc khoanh, hoặc dời bước này tới sau lượt đặt giá đầu tiên.
4. **Hướng dẫn màn 1:** có bước bảo bấm TIẾP để rút lá bài, nhưng bấm xong không rút. Ảnh chụp ở khoảng bước 12/13, câu "Tới lượt bạn trả giá thì đồng hồ này đếm ngược 18 giây…".
   - Dữ liệu màn: `Assets/Tutorial/Levels/Level_01.asset`, chữ sinh bởi `Editor/TutorialBuilder.cs`.
   - Logic: `Scripts/Tutorial/TutorialManager.cs`.
5. **Lật lá bài vừa rút thì một nửa lá chìm xuống sàn.** Nghi trục xoay hoặc độ cao lúc lật trong `Scripts/Cards/Card3DView.cs` / `DeckPileView.cs`.
6. **Lá bài đang đấu giá trên bàn rất khó bấm** (bước "Chạm vào lá bài để phóng to"). Ảnh chụp: capy đối thủ đứng đè lên góc lá. Nghi capy / mây chặn tia chạm, hoặc collider của lá quá nhỏ. Xem cách nhận chạm của `Card3DView` / `UI/CardZoomView.cs`.
7. **(Thuộc đăng nhập)** Tài khoản mới vào Hướng dẫn màn 1, thoát game giữa chừng, mở lại thì tự đăng nhập và vào thẳng màn hình chính.
   - Hướng sửa: `LoadingScreenController`, nếu phiên Ok mà `PlayerProfile` chưa xong màn 1 thì nạp Gameplay với `TutorialManager.PendingLevelIndex = 1` và `LaunchedFromMenu = true`.
   - **Hỏi người dùng trước:** áp dụng cho mọi tài khoản chưa xong màn 1, hay chỉ tài khoản mới tạo.

(Đã kiểm: thời gian trả giá 18 giây là đúng, `AuctionManager.bidTimeoutSeconds = 18`.)

### 3.4 Để sau

- **Đợt 2 đăng nhập: Google + Facebook.**
  - Google: thêm SHA-1 khoá ký vào Firebase, tải lại `google-services.json`, cần plugin Google Sign-In.
  - Facebook: tạo app ở developers.facebook.com, cài Facebook SDK cho Unity, điền App ID / secret vào Firebase.
  - Apple: cần tài khoản Apple Developer 99 USD/năm.
- **Lưu tiến độ lên đám mây (Firestore)** để mỗi tài khoản có dữ liệu riêng và đổi máy không mất.
- Bảo trì / cập nhật qua Remote Config.
- Hộp thư và quà do máy chủ gửi (Cloud Functions cần gói Blaze, có trả phí).

---

## 4. Các file quan trọng

| Phần | File |
|---|---|
| Tài khoản | `Scripts/Account/` (`IAccountService`, `FirebaseAccountService`, `LocalAccountService`, `AuthTypes`, `FakeAuthConfig`, `NameRules`, `LegalLinks`, `SessionLostWatcher`, `ServiceRunner`) |
| Màn Đăng nhập | `Scripts/Login/`, `Scripts/Loading/LoadingScreenController.cs`, `AuthStep.cs` |
| Hộp thư | `Scripts/Mail/` |
| Builder | `Editor/LoginBuilder.cs`, `LoginKit.cs`, `NoticeDialogBuilder.cs`, `MailPopupBuilder.cs`, `SettingsPopupBuilder.cs`, `MainMenuBuilder.cs`, `LoadingBuilder.cs` |
| Dữ liệu chơi | `Scripts/Tutorial/PlayerProfile.cs` (PlayerPrefs `coinpybara.*`) |
| Handoff gốc | `Docs/HANDOFF_Coinpybara_DangNhap.md`, mockup `Docs/login-flow-mockup.dc.html`, `mail-gift-mockup.dc.html`, `settings-popup-mockup.dc.html` |
