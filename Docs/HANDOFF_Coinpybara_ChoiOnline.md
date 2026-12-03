# Bàn giao: Giao diện chơi online (Ghép nhanh, Lập đội, Phòng chờ, Hồ sơ, trong ván, vào lại) — Coinpybara

> **Ghi chú 03/12/2026:** tài liệu thiết kế cũ (bản 1, đã có bản 2). `LocalRoomService`, `LocalMatchmakingService` và "cờ debug kiểu `FakeAuthConfig`" không còn trong project: phòng và ghép bàn chạy thật qua máy chủ Cloudflare (`Net*Service`, Phụ lục 53). Xem `Docs/walkthrough.md` Phụ lục 65–71 cho hiện trạng.

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 26/11/2026. User đã chốt canvas mockup tương tác: https://claude.ai/artifact/8uiWXN8RYZa1yWYWXpsZpp
> Mã nguồn từng màn chép ở `Docs/online-mockup/*.dc.html` (kèm `canvas.json`).
>
> Đây là **đợt 5 "Giao diện online"** trong `Docs/PhuongAn_ChoiOnline.md`. Máy chủ (Cloud Functions + Realtime Database) **chưa có**. Đợt này làm giao diện chạy trên **bản giả** (mục 3), y như cách Đăng nhập / Hộp thư đã làm. Sau này chỉ thay bản thật trong `GameServices`.
>
> **Đọc mockup thế nào:**
> - Khung 2145×965 đơn vị Canvas (màn 20:9), như các mockup trước. Toạ độ trong tài liệu theo khung đó.
> - Mỗi file `.dc.html` có markup (toạ độ, màu, chữ) và một class JS mô phỏng logic. **Chữ trên giao diện lấy đúng như trong mockup.** User đã sửa tay một số chữ trên canvas, file chép về là bản cuối.
> - Các link `/_blob/...` không mở được ngoài Claude. Mục 9 có bảng đổi sang file trong project.
> - Nền của nhiều màn là **ảnh chụp** màn hình chính / bàn chơi. Đó là đồ minh hoạ, trong game là scene thật phía sau.
> - Tên người, mã phòng, số liệu, ID là dữ liệu giả.
> - Các tuỳ chọn trong panel Tweaks của canvas (`view`, `state`, `result`, `size`, `source`, `someoneAfk`) chỉ để xem từng trạng thái. **Không làm trong game.**

---

## 1. Phạm vi

1. **Pop-up CHẾ ĐỘ** mở từ nút "Chế độ Thường" ở màn hình chính: 3 thẻ Ghép nhanh / Lập đội / Chơi với máy (mục 5.1).
2. **Ghép nhanh** và **màn ghép bàn**: tìm người, đủ người thì mọi người bấm Sẵn sàng trong 15 giây (mục 5.2).
3. **Lập đội**: bấm là tạo phòng ngay, vào **Phòng chờ** 4 vị trí có capy 3D, chat, mời ra, thêm bot, mở / đóng ghế (mục 5.4).
4. **Nhập mã bạn bè** (pop-up bàn phím số), mở từ Phòng chờ (mục 5.3).
5. **Hồ sơ người chơi**, mở khi chạm capy / bảng tên trong Phòng chờ (mục 5.6).
6. **Trong ván**: chỉ báo mạng, người khác rớt mạng, mình rớt mạng, hộp rời ván bản online (mục 5.7).
7. **Mở lại game khi ván còn chạy**: tự tải thẳng vào trận, không hỏi (mục 5.8).
8. **Chơi với máy** chọn được 2 / 3 / 4 người (cần sửa `GameManager`, mục 5.1).

**Không làm đợt này:** máy chủ thật, đồng bộ ván qua mạng (đợt 1–4 của phương án), Xếp hạng, hệ thống bạn bè. Hạng "Vàng II" trong Hồ sơ là chỗ giữ.

---

## 2. User đã chốt

| Việc | Chốt |
|---|---|
| Vào online | Nút "Chế độ Thường" mở pop-up **CHẾ ĐỘ**, không thêm nút mới ở màn hình chính |
| Bot trong Ghép nhanh | **Giấu kín**: thiếu người thì bot vào như người thường (tên người, không nhãn, không đổi màu). Không có chữ nào nói "bot vào thay" |
| Cỡ bàn | Ghép nhanh và Chơi với máy chọn **2 / 3 / 4 người** ngay trên thẻ, mặc định 4 |
| Lập đội | Bấm là **tạo phòng luôn**, vào thẳng Phòng chờ. Không có danh sách phòng công khai, không chọn công khai / riêng tư |
| Phòng mới | Mở **2 ghế**. Chủ phòng mở / đóng ghế ngay tại từng vị trí (vòng nét đứt có dấu + / −), tối đa 4, tối thiểu 2. Không đóng được ghế đang có người |
| Ghép người lạ vào phòng | **Chỉ lúc chủ phòng bấm XUẤT PHÁT** mà còn ghế trống. Phòng được ghép chung hàng chờ với Ghép nhanh **cùng cỡ bàn** và các phòng khác còn thiếu người |
| XUẤT PHÁT | Còn ghế trống → sang **màn ghép bàn** (giống Ghép nhanh). Đủ ghế → vào thẳng **màn Loading** vào trận |
| Xác nhận sẵn sàng | Đủ người thì **đếm ngược 15 giây**, ai cũng phải bấm SẴN SÀNG. Đủ hết → vào trận. Hết giờ: ai **chưa** sẵn sàng thì **về thẳng** chỗ cũ (có phòng → về phòng, không phòng → về màn hình chính), **không thông báo, không nút**. Ai **đã** sẵn sàng thì quay lại vòng ghép |
| Huỷ ghép | Lúc đang tìm người có nút HUỶ GHÉP. Lúc đếm ngược xác nhận thì nút là SẴN SÀNG |
| Mời ra | Có hộp hỏi lại. **Người bị mời ra không vào lại phòng đó được.** Bỏ bot thì không hỏi |
| Chủ phòng rời phòng | Vương miện chuyển cho **người ngồi ghế kế tiếp**. Phòng không còn ai thì đóng |
| Phòng treo lâu | Quá **10 phút** chưa xuất phát thì **tự đóng**, không cảnh báo trước. Mọi người bị đưa về màn hình chính, hiện hộp "Phòng đã đóng" + nút OK |
| Lỗi nhập mã | Chỉ báo lỗi khi: mã không tồn tại / phòng đã đủ người / ván đã bắt đầu / mình đã bị mời ra khỏi phòng đó. Mỗi lỗi một câu riêng |
| Phòng chờ | Capy 3D của từng người (nhân vật đang diện) trên mây + bục gỗ, chạm vào xem hồ sơ. Có khung **chat** (thay cho 4 nút biểu cảm). Không có nút Rủ bạn, không có chữ "Chủ phòng" (vương miện là đủ) |
| Mở lại game khi ván còn chạy | **Tự tải thẳng vào trận**, không hỏi, không có nút |
| Chỉ báo mạng trong ván | Đặt **sát bên phải, đáy thẳng đáy** bảng người chơi của mình, để không che vòng sáng đếm giờ |

---

## 3. Kiến trúc (bản giả trước, máy chủ sau)

### 3.1 Interface mới

Đặt cạnh `IAccountService` (`Assets/Scripts/Account/IAccountService.cs`), đăng ký trong `GameServices`:

```csharp
public interface IRoomService
{
    Room Current { get; }                          // null khi không ở phòng nào
    void Create(Action<Room> done);                // phòng mới, 2 ghế, mình là chủ
    void JoinByCode(string code, Action<JoinResult> done);
    void Leave();
    void SetSeatCount(int count);                  // 2..4, chỉ chủ phòng; không bớt ghế đang có người
    void AddBot();  void RemoveBot(string botId);  // chủ phòng
    void Kick(string playerId);                    // chủ phòng; đưa vào danh sách cấm của phòng
    void SetReady(bool ready);                     // người vào phòng
    void SendChat(string text);
    void Start();                                  // chủ phòng bấm XUẤT PHÁT
    event Action<Room> Changed;                    // ghế, người, sẵn sàng, chủ phòng đổi
    event Action<ChatLine> Chat;                   // gồm dòng hệ thống (chủ phòng đổi…)
    event Action<RoomClosedReason> Closed;         // Timeout, Kicked
    event Action<MatchTicket> GoToMatchmaking;     // Start() khi còn ghế trống
    event Action<string> GoToMatch;                // Start() khi đủ ghế → matchId
}
public enum JoinResult { Ok, NotFound, Full, Started, Kicked }

public interface IMatchmakingService
{
    void Queue(int tableSize, Action<MatchTicket> started);   // Ghép nhanh
    void Resume(MatchTicket ticket);                          // từ phòng chờ (nhóm người cùng phòng)
    void Cancel();
    void SetReady();
    event Action<MatchSeats> SeatsChanged;          // ghế có người / còn trống, ai đã sẵn sàng
    event Action<float> ConfirmStarted;             // đủ người, hạn 15 giây
    event Action Requeued;                          // mình đã sẵn sàng nhưng có người chưa → ghép lại
    event Action<MatchExitTarget> Expelled;         // mình chưa sẵn sàng → Room / MainMenu
    event Action<string> MatchReady;                // cả bàn sẵn sàng → matchId
}
```

Tên và chữ ký chỉ là gợi ý; giữ đúng các trạng thái và sự kiện.

### 3.2 Bản giả

`LocalRoomService` + `LocalMatchmakingService` chạy hoàn toàn trên máy, giả lập bằng hẹn giờ, giống logic JS trong mockup:
- Ghép bàn: người lạ vào ở giây 3 / 6 / 9, người cùng phòng có mặt từ đầu. Đủ người thì đếm 15 giây, các "người" khác bấm sẵn sàng ở giây 2 / 4 / 6 của lượt đếm.
- Có cờ debug (ScriptableObject kiểu `FakeAuthConfig`) để thử: một người không bấm sẵn sàng, mã phòng trả về từng `JoinResult`, chủ phòng rời phòng, phòng hết giờ.
- "Người" do bản giả sinh ra chính là **bot giấu kín**: tên người, capy ngẫu nhiên trong catalog.

### 3.3 Luồng scene

```
MainMenu ─ nút Chế độ Thường → pop-up CHẾ ĐỘ (overlay trong MainMenu)
   ├─ Ghép nhanh  → overlay GHÉP BÀN (5.2) ─ đủ & cả bàn sẵn sàng → Loading → Gameplay
   ├─ Lập đội     → scene Lobby mới (5.4) ─ XUẤT PHÁT
   │                   ├─ còn ghế trống → overlay GHÉP BÀN (nguồn = phòng) → …
   │                   └─ đủ ghế       → Loading → Gameplay
   └─ Chơi với máy → Gameplay offline như PlayNormal() hiện nay, số người = lựa chọn
Loading (AuthStep xong) ─ có ván đang chạy → màn Vào lại (5.8) → Gameplay
```

- **Scene Lobby** cần cảnh 3D (4 capy trên mây). Làm theo kiểu `Characters` / `CapyStage`, dùng prefab `Assets/Prefabs/CapyModels/CapyModel_*.prefab` + `CapyCloudRider` (bồng bềnh) + `Cloud.prefab`.
- Overlay GHÉP BÀN dùng chung cho cả hai nguồn. Khi đi từ phòng thì nền vẫn là màn hình chính như mockup 04b.

---

## 4. Bố cục chung

- Font Baloo 2, chữ tiêu đề trắng viền xanh đậm `#1E3A5F` (`.ol` viền 7, `.ols` viền 5), như các màn trước.
- Pop-up: nền kem gradient `#FFFFFF → #FFF9EF → #F5EFE8`, bo 44, viền 4 `rgba(169,188,208,.8)`, đổ bóng đặc `0 10 0 rgba(10,20,46,.35)`, lớp tối phía sau `rgba(10,20,46,.55–.6)`.
- Nút: cam `#FFD27A→#FF9F2E→#F28A12` viền / độ dày `#C96A0C`; xanh lá `#C4F5DF→#7EE0B5→#4FC896` / `#2F9C6C`; xanh dương `#A9DEFF→#6EC6FF→#3FA9F0` / `#2A7FC0`; xám `#F4F7FB→#DCE4EE→#C9D4E2` / `#8C9BB0`; tím `#E2D4FF→#B58CFF→#9A6CF2` / `#8A62E0`; hồng (đóng / huỷ) `#FFC2CE→#FF8FA3→#F06A84` / `#C2405E`. Độ dày nút làm bằng lớp đặc **nằm dưới** mặt nút như `SettingsPopupBuilder.Raised`.
- Hộp thông báo / xác nhận: nền xanh đậm `#24477A→#1E3A5F`, viền 5 `#6EC6FF`, tiêu đề vàng `#FFD54A`, 800×350.

---

## 5. Từng màn

### 5.1 Pop-up CHẾ ĐỘ (`Main.dc.html`)

- Pop-up 1500×780 tại (322, 92). Tiêu đề **CHẾ ĐỘ**. Nút đóng X hồng góc phải.
- 3 thẻ 440×540 cách nhau 30, bắt đầu x 56, y 130:
  - **Ghép nhanh** (cam), nhãn trắng "ĐỀ XUẤT" góc phải. Ảnh `Icon_Dice`. Mô tả "Tự tìm {N−1} người chơi khác rồi vào ván ngay." Hàng chọn **2 người · 3 người · 4 người**. Nút trắng **TÌM VÁN**.
  - **Lập đội** (xanh dương). Ảnh 2 capy (Capy Gà + Capy Cá Sấu chồng nhau). Mô tả "Mở ngay một phòng riêng, rủ bạn bè hoặc ghép thêm người." Nút **MỞ PHÒNG**. Bấm cả thẻ cũng được.
  - **Chơi với máy** (xanh lá). Ảnh `Mode_Normal`. Mô tả "Đấu {N−1} bot ngay, không cần mạng." Hàng chọn 2 / 3 / 4. Nút **CHƠI NGAY**.
- Hàng chọn số người: 3 nút cao 58 chia đều. Đang chọn: nền `#1E3A5F`, chữ `#FFD54A`, viền trắng 4. Chưa chọn: nền trắng 25%, viền trắng 70%.
- Mỗi thẻ nhớ lựa chọn riêng. **Nhớ lựa chọn lần trước** (PlayerPrefs) là chỗ tự quyết.
- **Chơi với máy N người:** `GameManager.playerCount` đang cố định 4 và ghế 0 mặc định là người (`ai: i > 0`). Cần cho 2–3 ghế. Việc này trùng với đợt 1 của phương án online ("ghế nào cũng có thể là người, bot hoặc người ở máy khác").

### 5.2 Ghép bàn (`GhepNhanh.dc.html`, bản đi từ phòng: `GhepPhong.dc.html`)

- Pop-up 1400×780 tại (372, 92) trên nền màn hình chính tối.
- Tiêu đề, dưới là viên xanh đậm có icon `QuestClock` + đồng hồ.
- Ghế theo cỡ bàn: thẻ 292×340, cách 30, căn giữa trong 1260 (x 70, y 200). Avatar tròn 150 (ảnh nhân vật đang diện), tên dưới avatar. **Mình hiện tên thật**, không phải "Bạn".
- **Màu ghế:** chưa sẵn sàng (kể cả lúc đang tìm) là nền **trắng**, viền `#D9E4EF`. Sẵn sàng thì nền **xanh lá** `#C4F5DF→#7EE0B5`, viền `#2F9C6C`, vòng avatar cũng xanh. Ghế trống: vòng nét đứt + vòng xoay. 4 ghế cùng một kiểu, không có ô riêng cho mình.
- Dưới ghế (y 580): dòng trạng thái bên trái, bộ đếm bên phải, thanh tiến độ cao 22.

| Giai đoạn | Tiêu đề | Đồng hồ | Dòng trạng thái / đếm | Thanh | Nút (y 668–672) |
|---|---|---|---|---|---|
| Đang tìm | ĐANG GHÉP BÀN | `0:12` đã chờ | "Đang tìm bạn cùng bàn xứng tầm…" · `x/N người` | % số người, vàng→cam | **HUỶ GHÉP** (xám) |
| Ghép lại | ĐANG GHÉP LẠI… | như trên | "Có người chưa sẵn sàng, đang tìm người mới thay vào…" | như trên | HUỶ GHÉP |
| Đủ người | ĐÃ ĐỦ N CAPY! | `Còn 12 giây`, ≤5 giây chuyển nền đỏ | "Bấm Sẵn sàng trước khi hết giờ để vào trận." · `x/N sẵn sàng` | thời gian còn lại co dần, ≤5 giây đỏ | **SẴN SÀNG** (xanh lá) → bấm rồi thành **ĐÃ SẴN SÀNG** (xám, khoá) |
| Cả bàn sẵn sàng | VÀO TRẬN THÔI! | Đang vào… | "Cả bàn đã sẵn sàng!" | đầy, xanh lá | (game chuyển luôn sang Loading; nút VÀO TRẬN trong mockup chỉ để bấm thử) |

- Hết 15 giây:
  - Mình **chưa** sẵn sàng → **về thẳng** chỗ cũ, không thông báo, không nút: đi từ Ghép nhanh thì về màn hình chính (mở lại pop-up CHẾ ĐỘ hay không: tự quyết), đi từ phòng thì về Phòng chờ.
  - Mình **đã** sẵn sàng → giai đoạn "Ghép lại": người cùng phòng (nếu có) giữ chỗ, người lạ được thay.
- HUỶ GHÉP: đi từ Ghép nhanh thì về màn hình chính, đi từ phòng thì cả phòng về Phòng chờ.
- Bot giấu kín: thiếu người lâu thì bản giả / máy chủ chèn "người" như bình thường. **Không có chữ nào nhắc tới bot.**

### 5.3 Nhập mã bạn bè (`PhongBanBe.dc.html`)

- Mở từ nút **NHẬP MÃ BẠN BÈ** ở Phòng chờ. Pop-up 840×740 tại (652, 112) trên nền Phòng chờ làm mờ.
- Tiêu đề **VÀO PHÒNG BẠN BÈ**, nút đóng X hồng (về Phòng chờ).
- Nhãn "Mã phòng 6 số" + nút **DÁN MÃ** (lấy từ clipboard). 6 ô 100×108: ô đang nhập viền cam, ô đã có số viền xanh, lỗi thì viền đỏ.
- Dòng báo (cao 40) và bàn phím số tự vẽ 3×4 (1–9, **XOÁ**, 0, **VÀO**). VÀO chỉ sáng khi đủ 6 số. Dùng bàn phím riêng, không bật bàn phím hệ thống (màn ngang).
- Câu báo:
  - Đủ 6 số: "Đủ 6 số rồi, bấm VÀO thôi!" (chưa đủ thì để trống)
  - Đang vào: "Đang gõ cửa phòng 482915…"
  - `NotFound`: "Không có phòng nào mang mã này. Kiểm tra lại giúp mình nhé."
  - `Full`: "Phòng này đã đủ người rồi."
  - `Started`: "Phòng này đã vào trận mất rồi."
  - `Kicked`: "Bạn đã bị mời ra khỏi phòng này nên không vào lại được."
- Vào được thì rời phòng hiện tại (nếu mình là chủ thì vương miện chuyển, mục 2) và sang phòng mới.

### 5.4 Phòng chờ (`PhongCho.dc.html`)

**Nền:** cảnh màn hình chính làm mờ (blur 14) + phủ gradient `rgba(110,198,255,.35) → rgba(30,58,95,.5)`. Trong Unity dùng scene 3D Lobby, nền làm mờ hoặc nền riêng đều được.

**Thanh trên (y 24–108):**
- Trái: **RỜI PHÒNG** (hồng, icon `SetIcon_logout`) → về màn hình chính.
- Giữa: viên xanh đậm "MÃ PHÒNG" + mã chữ vàng 54px cách chữ 6 + nút **CHÉP MÃ** (đổi thành ĐÃ CHÉP, icon `SetIcon_copy`).
- Phải: nút trắng viền xanh **NHẬP MÃ BẠN BÈ** → 5.3.

**4 vị trí:** x = 72 / 592 / 1112 / 1632, rộng 440, top 118. Mỗi vị trí có bục gỗ (elip 360×110 tại y+430). Thứ tự: chủ phòng, những người khác theo thứ tự vào, ghế trống, ghế đóng.
- **Có người:** capy 3D của nhân vật đang diện (300×300 tại +70,+70) ngồi trên mây, bồng bềnh lệch pha 0,7 giây mỗi ghế. Chủ phòng có **vương miện** trên đầu (ảnh user sẽ tạo lại; tạm dùng hình trong mockup). Ghế của mình có **vòng sáng vàng** quanh bục.
  - Bong bóng trên đầu (người khác): "Sẵn sàng!" (nền `#7EE0B5`) / "Đợi xíu…" (nền trắng). Chủ phòng không có bong bóng. Chat mới gửi hiện thành bong bóng trắng viền xanh 3 giây trên đầu người gửi.
  - Bảng tên (y+560, cao 58): **của mình nền cam, ghi tên thật, không có icon i**. Người khác nền xanh đậm + **icon i**.
  - **Chạm capy hoặc bảng tên → Hồ sơ** (5.6).
  - Chủ phòng thấy nút nhỏ **Mời ra** (hồng) dưới tên người khác, **Bỏ bot** dưới bot.
- **Ghế trống (mở):** vòng tròn nét đứt 210 (viền trắng 85%) có dấu **−** ở giữa → bấm là đóng ghế đó. Còn 2 ghế thì vòng không có dấu, không bấm được. Dưới vòng, đúng chỗ bảng tên: nút tím **+ THÊM BOT**. Bot vào với tên kiểu "Bé Ong (bot)".
- **Ghế đóng:** bục mờ 40% + xám, vòng nét đứt mờ hơn (45%) có dấu **+** → bấm ghế nào thì mở tới ghế đó (bàn 2 bấm ghế 4 → bàn 4).
- Người vào phòng (không phải chủ) không thấy + / −, Mời ra, Thêm bot. Ghế đóng chỉ là bục mờ.

**Khung chat (trái dưới):** (40, 756), 640×162, nền `rgba(30,58,95,.55)`, viền trắng 35%. Hiện tối đa 4 dòng gần nhất: tên vàng (mình) / xanh nhạt (người khác) + nội dung. Dòng hệ thống chữ nghiêng vàng, không có tên. Ô nhập "Nhập tin nhắn…" + nút gửi là ảnh `Icon_Send` (không nền). Enter để gửi. Có thể dùng lại `MenuChatView`.

**Nút chính (phải dưới):** right 40, top 818, cao 100, rộng tối thiểu 340.
- Chủ phòng: **XUẤT PHÁT** (cam). Khoá khi còn người chưa sẵn sàng. Bấm thì còn ghế trống → 5.2 (nguồn = phòng); đủ ghế → Loading vào trận.
- Người vào phòng: **SẴN SÀNG** (xanh lá) ↔ **HUỶ SẴN SÀNG** (xám).

**Hộp thoại:**
- Mời ra: "Mời {tên} ra?" / "Bạn ấy sẽ rời phòng ngay và không vào lại phòng này được nữa." / **THÔI** (xám) · **MỜI RA** (hồng).
- Chủ phòng rời: vương miện chuyển cho người ghế kế tiếp, chat hiện dòng hệ thống "{cũ} đã rời phòng. {mới} giờ là chủ phòng."
- Phòng hết giờ (10 phút): mọi người về **màn hình chính**, trên đó hiện hộp "Phòng đã đóng" / "Phòng chờ quá lâu mà chưa xuất phát nên đã tự đóng." / nút **OK** (cam) đóng hộp.

### 5.5 Loading vào trận

Dùng **màn Loading đã có** (`LoadingVaoTran.dc.html` chỉ là ảnh chụp để nối luồng).

### 5.6 Hồ sơ người chơi (`HoSo.dc.html`)

- Pop-up 1800×860 tại (172, 50) trên nền mờ. Nút đóng X hồng → về chỗ vừa mở.
- **Cột trái** 600×804: nền gradient tím → xanh (`#B58CFF → #8FB8FF → #6EC6FF`), capy 3D nhân vật đang diện cỡ lớn trên mây + bục, bồng bềnh. Dưới là tên (60px, `.ol`) và viên "ID 204 813" + icon chép. Khi xem **chính mình**: cạnh tên có nút bút cam (đổi tên). **Không có danh hiệu.**
- **Cột phải** (x 660):
  - Hạng: ảnh khiên `Rank_Vang` 104 + "HẠNG MÙA NÀY" + tên hạng + thanh tiến độ lên hạng (chỗ giữ cho Xếp hạng).
  - 6 ô số liệu (lưới 3×2, 128 cao): ô màu nhạt + icon trắng trên ô màu đậm. Ván đã chơi (`QuestIcon_play`, cam) · Lần về nhất (`QuestIcon_trophy`, vàng) · Tỉ lệ về nhất (`AchIcon_crown`, xanh) · Bảo vật đã gom (`AchIcon_box`, xanh lá) · Phiên đấu giá thắng (`QuestIcon_gavel`, tím) · Ngày ghé liên tiếp (`AchIcon_flame`, hồng).
  - Phong độ 5 ván gần đây: 5 tròn `#1`–`#4` (1 vàng, 2 bạc, 3 đồng, 4 xám).
  - **Đang diện**: 3 ô nhân vật / xúc xắc (`Dice_*`) / bộ lưng (`Back_*`). Xem chính mình thì có nút **ĐỔI ĐỒ** → mở Kho đồ.
  - **Thành tựu**: 3 huy hiệu khu (`Emblem_SuuTam / DauChan / VinhQuang`) + "đã xong/9".
- Dữ liệu của **người khác** phải lấy từ máy chủ. Bản giả sinh số liệu cho cả người thật lẫn bot giấu kín, để bấm vào bot không bị lộ.

### 5.7 Trong ván (`TrongVan.dc.html`)

- **Chỉ báo mạng** của mình: viên xanh đậm tại (494, 886), cao 52, icon `Icon_Wifi_Good / Medium / Weak` + chữ ms. Chữ xanh lá `#9BF5CB` (tốt), vàng `#FFD54A` (chậm), hồng `#FF8FA3` "Mất mạng". Chỉ ở chế độ online.
- **Người khác rớt mạng:** thông báo viên xanh đậm giữa trên "**Capy Xù** mất kết nối..." (tên vàng). Bảng người đó không đổi gì.
- **Mình rớt mạng:** lớp tối + hộp 900×470 "Đang kết nối lại…" (vòng xoay vàng) / "Đừng lo, ván vẫn chạy và capy của bạn đang được đánh hộ. Có mạng lại là bạn cầm lái ngay." / nút **VỀ MÀN HÌNH CHÍNH**.
- **Rời ván (online):** sửa hộp đang có (`InGameMenu`): "Rời bàn giữa chừng?" / "Capy của bạn sẽ được đánh hộ. Muốn quay lại thì vào lại lúc nào cũng được, miễn ván chưa kết thúc." / **Ở LẠI** · **RỜI VÁN**. Ván offline giữ hộp cũ.

### 5.8 Mở lại game khi ván còn chạy (`VaoLai.dc.html`)

- Sau AuthStep, nếu tài khoản đang có ván chạy: hiện pop-up "ĐANG ĐƯA BẠN VỀ BÀN" / "Ván vẫn đang diễn ra · Vòng 3", 4 thẻ người chơi (avatar, tên, `x bảo vật · y xu`), vòng xoay + bước tải ("Đang nối lại máy chủ…" → "Đang bày lại bàn chơi…" → "Đang trả bạn về đúng ghế…" → "Vào bàn thôi!"), thanh tiến độ, dòng nhỏ "Ván vẫn chạy trong lúc tải, bạn không lỡ lượt nào đâu." **Không có nút**, tải xong vào Gameplay đúng ghế.
- Ván đã kết thúc trong lúc vắng: tiêu đề "VÁN ĐÃ KHÉP LẠI", nhãn **Hạng n** trên từng thẻ, "Capy của bạn đã được đánh hộ đến hết ván. Kết quả vẫn tính cho bạn nhé!" + nút **VỀ MÀN HÌNH CHÍNH**.

---

## 6. Hành vi chung

- Capy 3D trong Phòng chờ và Hồ sơ: nhân vật đang diện (`EquippedCharacter`), mây + bồng bềnh như màn hình chính.
- Âm thanh: dùng lại âm bấm nút / pop-up của `SoundCatalog`.
- Mọi pop-up mở / đóng theo hiệu ứng đang dùng ở Nhiệm vụ / Cài đặt.

---

## 7. Chỗ tự quyết / chưa chốt (ghi vào walkthrough)

1. **Nhóm cùng phòng khi có người chưa sẵn sàng.** Theo luật đã chốt, ai chưa sẵn sàng về phòng, ai sẵn sàng thì ghép tiếp, nên nhóm có thể bị tách. Claude (canvas) đã đề xuất "một người trong phòng chưa sẵn sàng thì cả phòng về Phòng chờ", **user chưa trả lời**. Hỏi lại user trước khi làm phần này.
2. Ghép nhanh bị trả về: về màn hình chính trơn, hay mở lại pop-up CHẾ ĐỘ.
3. Nhớ lựa chọn số người ở pop-up CHẾ ĐỘ.
4. Ảnh vương miện chủ phòng: user sẽ tạo lại. Tạm dùng hình trong mockup.
5. Hạng và thanh lên hạng trong Hồ sơ là chỗ giữ, chờ Xếp hạng.
6. Đổi tên trong Hồ sơ: dùng lại luồng đặt tên của Đăng nhập.
7. Mở Hồ sơ từ avatar màn hình chính và từ bảng người chơi trong ván: hợp lý nhưng chưa có trong mockup.

---

## 8. File dự kiến

- `Assets/Scripts/Online/IRoomService.cs`, `IMatchmakingService.cs`, `LocalRoomService.cs`, `LocalMatchmakingService.cs`, `OnlineFakeConfig.cs` (+ asset)
- `Assets/Scripts/Menu/ModeSelectPopup.cs` (pop-up CHẾ ĐỘ); sửa `MainMenuController.PlayNormal` → mở pop-up
- `Assets/Scripts/Online/MatchmakingOverlay.cs` (5.2), `JoinCodePopup.cs` (5.3)
- `Assets/Scripts/Lobby/LobbyController.cs`, `LobbySeatView.cs`, `LobbyChatView.cs` + scene `Lobby`
- `Assets/Scripts/Profile/ProfilePopup.cs` (5.6)
- `Assets/Scripts/Online/NetStatusView.cs`, `DisconnectOverlay.cs`; sửa `InGameMenu` (5.7)
- `Assets/Scripts/Loading/ResumeMatchStep.cs` (5.8)
- Sửa `GameManager` cho 2–4 người (5.1)
- Builder Editor cho từng phần, theo quy ước dưới

---

## 9. Ảnh trong mockup → file trong project

| Blob trong mockup | File |
|---|---|
| `1c82afc6…` `938036…` `ae628b2c…` `01a2f65d…` `e39c21d0…` `5545f2d6…` | `Sprites/UI/Shop/Char_CapyCa / Char_CapyGa / Char_CapyCaSau / Char_Vit / Char_CapyVit / Char_Bumblebara.png` (trong game là model 3D `CapyModel_*`) |
| `3eb17843…` | `Sprites/UI/Gameplay/Icon_Dice.png` |
| `070854fc…` | `Sprites/UI/MainMenu/Mode_Normal.png` |
| `6af21ad9…` | `Sprites/UI/Shop/Generated/QuestClock.png` |
| `7d4fae4a…` | `Sprites/UI/MainMenu/Icon_Send.png` |
| `da565e06…` `d1309d9d…` | `Sprites/UI/Settings/Generated/SetIcon_logout_3.0.png`, `SetIcon_copy_2.4.png` |
| `bb287e3e…` `b04607e7…` `cdb83bbc…` | `Sprites/UI/MainMenu/Icon_Wifi_Good / Medium / Weak.png` |
| `95781c5a…` | `Sprites/UI/Achievements/Rank_Vang.png` |
| `879b6dce…` `3d84cdee…` `d3febd6c…` | `Sprites/UI/Achievements/Emblem_SuuTam / DauChan / VinhQuang.png` |
| `025d1a29…` `8b94e3aa…` | `Sprites/UI/Shop/Dice_HoangKim.png`, `Back_ToOng_Thuong.png` |
| `ee83c8ed…` `c69a2e62…` `fb2e776d…` `c888be50…` `d8e1d5fa…` `cbaa9f6b…` | `Sprites/UI/Shop/Generated/QuestIcon_play / QuestIcon_trophy / AchIcon_crown / AchIcon_box / QuestIcon_gavel / AchIcon_flame.png` |
| `6f142fc2…` `05b6f940…` `40ebc76a…` | Ảnh chụp màn hình chính / bàn chơi / Loading, chỉ là nền minh hoạ |

Các icon nét đơn còn lại (X đóng, quay lại, vòng xoay, + / −, bút, bàn phím) vẽ bằng SVG trong mockup, cùng kiểu các màn Nhiệm vụ / Cài đặt. Nướng sang PNG như `SetIcon_*` nếu chưa có.

---

## 10. Quy ước của project (nhắc lại)

Xem đầy đủ trong `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md` mục 1. Tóm tắt:
- Đề xuất trước, làm sau với thay đổi thiết kế / kiến trúc. Hỏi từng câu một.
- Không tự thêm thứ không được yêu cầu. Thiếu dữ liệu bắt buộc thì `Debug.LogError` rồi dừng.
- User tự dựng scene bằng menu Editor; agent viết script + builder, không sửa tay `.unity` / `.prefab`. Mỗi menu làm một việc.
- Sửa file tiếng Việt bằng Edit/Write, không dùng `perl -pi`.
- Xong mỗi đợt: thêm **Phụ lục** mới vào `Docs/walkthrough.md` (đang tới Phụ lục 41), báo rõ "chưa chạy thử trong Unity" nếu chưa chạy.
