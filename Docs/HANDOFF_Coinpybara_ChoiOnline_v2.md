# Bàn giao (bản 2): Giao diện chơi online — Coinpybara

> **Ghi chú 03/12/2026:** tài liệu thiết kế cũ. `LocalRoomService`, `LocalMatchmakingService` và "cờ debug kiểu `FakeAuthConfig`" không còn trong project: phòng và ghép bàn chạy thật qua máy chủ Cloudflare (`Net*Service`, Phụ lục 53). Xem `Docs/walkthrough.md` Phụ lục 65–71 cho hiện trạng.

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 26/11/2026. **Bản này thay cho `Docs/HANDOFF_Coinpybara_ChoiOnline.md`** (bản 1, giữ nguyên để đối chiếu, **đừng làm theo bản 1**). Mockup bản 1 ở `Docs/online-mockup/` cũng đã cũ.
>
> Canvas mockup tương tác user đã chốt: https://claude.ai/artifact/8uiWXN8RYZa1yWYWXpsZpp
> Mã nguồn bản cuối chép ở **`Docs/online-mockup-v2/`** (10 file `.dc.html` + `canvas.json`).
>
> Đây là **đợt 5 "Giao diện online"** trong `Docs/PhuongAn_ChoiOnline.md`. Máy chủ (Cloud Functions + Realtime Database) **chưa có**. Đợt này làm giao diện chạy trên **bản giả** (mục 3), như cách Đăng nhập / Hộp thư đã làm. Sau này chỉ thay bản thật trong `GameServices`.
>
> **Đọc mockup thế nào:**
> - Khung 2145×965 đơn vị Canvas (màn 20:9), như các mockup trước. Toạ độ trong tài liệu theo khung đó.
> - Mỗi file `.dc.html` có markup (toạ độ, màu, chữ) và một class JS mô phỏng logic. **Chữ trên giao diện lấy đúng như trong mockup**, kể cả chỗ user tự viết.
> - Link `/_blob/...` không mở được ngoài Claude. Mục 9 có bảng đổi sang file trong project.
> - Nền của nhiều màn là **ảnh chụp** màn hình chính / bàn chơi / Loading. Đó chỉ là minh hoạ, trong game là scene thật phía sau.
> - Tên người, mã phòng, số liệu, ID là dữ liệu giả.
> - **Không làm trong game:** panel Tweaks của canvas (`ban`, `afk`, `size`, `source`, `view`, `state`, `result`, `preset`, `sticky`…), và hàng màn **"Xem nhanh từng trạng thái"** (các file `XN_*` trên canvas, không chép về). Đó chỉ là cách để xem từng trạng thái.

---

## 1. Phạm vi

1. **Pop-up CHẾ ĐỘ** mở từ nút "Chế độ Thường" ở màn hình chính: 3 thẻ Ghép nhanh / Lập đội / Chơi với máy (5.1).
2. **Màn ghép bàn** (Ghép nhanh, hoặc Phòng chờ bấm Xuất phát khi còn ghế trống): tìm người, đủ người thì mọi người bấm Sẵn sàng trong 15 giây (5.2).
3. **Khoá ghép trận** khi từ chối ghép (không bấm Sẵn sàng), tăng dần theo số lần (5.2, 5.1).
4. **Lập đội**: bấm là tạo phòng ngay, vào **Phòng chờ** 4 vị trí có capy 3D, chat, mời ra, thêm bot, mở / đóng ghế (5.4).
5. **Nhập mã bạn bè** (pop-up bàn phím số), mở từ Phòng chờ (5.3).
6. **Hồ sơ người chơi**, mở khi chạm capy / bảng tên trong Phòng chờ (5.6).
7. **Trong ván**: chỉ báo mạng, người khác rớt mạng, mình rớt mạng, hộp rời ván bản online (5.7).
8. **Mở lại game khi ván còn chạy**: tự tải thẳng vào trận (5.8).
9. **Chơi với máy** chọn được 2 / 3 / 4 người (cần sửa `GameManager`, 5.1).

**Không làm đợt này:** máy chủ thật, đồng bộ ván qua mạng (đợt 1–4 của phương án), Xếp hạng, hệ thống bạn bè. Hạng "Vàng II" trong Hồ sơ là chỗ giữ.

**Quyết định Xếp hạng (user chốt 02/12/2026, K34):** người Rời ván mà **thua thì vẫn bị trừ điểm, còn nếu đáng ra thắng thì không được cộng điểm**; những người còn lại được tính điểm như thường. Quyết định này THAY quyết định cũ "không tính điểm ván có người Rời ván". (Chưa có handoff riêng cho Xếp hạng; khi làm thì chép quyết định này sang đó.)

---

## 2. User đã chốt

| Việc | Chốt |
|---|---|
| Vào online | Nút "Chế độ Thường" mở pop-up **CHẾ ĐỘ**. Không thêm nút mới ở màn hình chính |
| "Về màn hình chính" | Luôn là **màn hình chính của game** (sảnh có capy trên mây), **không phải** pop-up CHẾ ĐỘ |
| Bot trong Ghép nhanh | **Giấu kín**: thiếu người thì bot vào như người thường (tên người, không nhãn, không đổi màu). Không có chữ nào nói "bot vào thay" |
| Cỡ bàn | Ghép nhanh và Chơi với máy chọn **2 / 3 / 4 người** ngay trên thẻ, mặc định 4 |
| Lập đội | Bấm là **tạo phòng luôn**, vào thẳng Phòng chờ. Không có danh sách phòng công khai, không chọn công khai / riêng tư |
| Phòng mới | Mở **2 ghế**. Chủ phòng mở / đóng ghế ngay tại từng vị trí (vòng nét đứt có dấu + / −), tối đa 4, tối thiểu 2. Không đóng được ghế đang có người |
| Ghép người lạ vào phòng | **Chỉ lúc chủ phòng bấm XUẤT PHÁT** mà còn ghế trống. Phòng ghép chung hàng chờ với Ghép nhanh **cùng cỡ bàn** và các phòng khác còn thiếu người |
| XUẤT PHÁT | Còn ghế trống → sang **màn ghép bàn**. Đủ ghế → vào thẳng **màn Loading** vào trận |
| Xác nhận sẵn sàng | Đủ người thì **đếm ngược 15 giây**, ai cũng phải bấm SẴN SÀNG. Đủ hết → vào trận |
| Hết 15 giây, **mình** chưa bấm | **Về thẳng màn hình chính** (dù đi từ Ghép nhanh hay từ phòng), không hộp, không nút. Bị **khoá ghép trận** |
| Hết 15 giây, **người cùng phòng** chưa bấm | **Cả phòng** về màn hình chính. Người đã bấm **không bị khoá**, thấy thông báo nhỏ tự mờ "Bạn cùng phòng từ chối ghép trận." Người không bấm bị khoá |
| Hết 15 giây, **người lạ** chưa bấm | Những ai đã sẵn sàng (cả nhóm cùng phòng) quay lại vòng ghép, người lạ không bấm bị khoá |
| Khoá ghép trận | Lần 1: 5 phút · lần 2: 10 phút · lần 3: 20 phút · lần 4 trở đi: 30 phút. **Sau 6 tiếng không vi phạm** thì quay về mốc 5 phút. Bị khoá thì không vào được **Ghép nhanh** và **Lập đội**; **Chơi với máy vẫn chơi được** |
| Báo đang bị khoá | Không đánh dấu gì trên thẻ. Chỉ khi bấm **TÌM VÁN** hoặc thẻ **Lập đội** mới hiện thông báo nhỏ, tự mờ sau ~2,5 giây (5.1) |
| Huỷ ghép | Lúc đang tìm người có nút HUỶ GHÉP. Lúc đếm ngược xác nhận thì nút là SẴN SÀNG |
| Mời ra | Có hộp hỏi lại. **Người bị mời ra không vào lại phòng đó được.** Bỏ bot thì không hỏi |
| Chủ phòng rời phòng | Vương miện chuyển cho **người ngồi ghế kế tiếp**. Phòng không còn ai thì đóng |
| Phòng treo lâu | Quá **10 phút** chưa xuất phát thì **tự đóng**, không cảnh báo trước. Mọi người về màn hình chính, thấy hộp "Phòng đã đóng" + nút OK |
| Lỗi nhập mã | Chỉ báo lỗi khi: mã không tồn tại / phòng đã đủ người / ván đã bắt đầu / mình đã bị mời ra khỏi phòng đó. Câu **ngắn**, căn giữa |
| Phòng chờ | Capy 3D của từng người (nhân vật đang diện) trên mây + bục gỗ, chạm vào xem hồ sơ. Có khung **chat**. Không có nút Rủ bạn, không có chữ "Chủ phòng" (vương miện là đủ) |
| Rời ván | **Rời là rời hẳn**, không vào lại được, và **bị tính về chót** |
| Rớt mạng / tắt game giữa ván | Bot đánh thay. Mở lại game khi ván còn chạy thì **tự tải thẳng vào trận**, không hỏi. Ván kết thúc trước khi kịp vào lại thì **bị tính về chót** |
| Đang kết nối lại | Hộp chỉ có vòng xoay + chữ, **không có nút** |
| Chỉ báo mạng trong ván | Đặt **sát bên phải, đáy thẳng đáy** bảng người chơi của mình, không che vòng sáng đếm giờ |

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
    MatchBan Ban { get; }                          // null hoặc { Until, Level }
    void Queue(int tableSize, Action<MatchTicket> started);   // Ghép nhanh
    void Resume(MatchTicket ticket);                          // từ phòng chờ (nhóm người cùng phòng)
    void Cancel();
    void SetReady();
    event Action<MatchSeats> SeatsChanged;          // ghế có người / còn trống, ai đã sẵn sàng
    event Action<float> ConfirmStarted;             // đủ người, hạn 15 giây
    event Action Requeued;                          // mình đã sẵn sàng nhưng người lạ chưa → ghép lại
    event Action<ExpelReason> Expelled;             // SelfNotReady (bị khoá) / MateNotReady (cả phòng về)
    event Action<string> MatchReady;                // cả bàn sẵn sàng → matchId
}
```

Tên và chữ ký chỉ là gợi ý; giữ đúng các trạng thái và sự kiện. Tính mức khoá (5/10/20/30 phút, reset sau 6 tiếng) là việc của **máy chủ**; bản giả tự tính và lưu PlayerPrefs.

### 3.2 Bản giả

`LocalRoomService` + `LocalMatchmakingService` chạy hoàn toàn trên máy, giả lập bằng hẹn giờ giống logic JS trong mockup:
- Ghép bàn: người lạ vào ở giây 3 / 6 / 9, người cùng phòng có mặt từ đầu. Đủ người thì đếm 15 giây, các "người" khác bấm sẵn sàng ở giây 2 / 4 / 6 của lượt đếm.
- Cờ debug (ScriptableObject kiểu `FakeAuthConfig`) để thử: một người lạ không bấm, người cùng phòng không bấm, mã phòng trả về từng `JoinResult`, chủ phòng rời phòng, phòng hết giờ, mức khoá hiện tại.
- "Người" do bản giả sinh ra chính là **bot giấu kín**: tên người, capy ngẫu nhiên trong catalog, có cả hồ sơ giả (5.6).

### 3.3 Luồng scene

```
MainMenu ─ nút Chế độ Thường → pop-up CHẾ ĐỘ (overlay trong MainMenu)
   ├─ TÌM VÁN (Ghép nhanh) ─ đang bị khoá → thông báo nhỏ, ở lại pop-up
   │                       └─ không khoá → overlay GHÉP BÀN (5.2)
   ├─ Lập đội ─ đang bị khoá → thông báo nhỏ
   │          └─ không khoá → scene Lobby mới (5.4) ─ XUẤT PHÁT
   │                              ├─ còn ghế trống → overlay GHÉP BÀN (nguồn = phòng)
   │                              └─ đủ ghế       → Loading → Gameplay
   └─ Chơi với máy → Gameplay offline như PlayNormal() hiện nay, số người = lựa chọn
GHÉP BÀN ─ cả bàn sẵn sàng → Loading → Gameplay
         ─ hết giờ, mình / người cùng phòng chưa bấm → MainMenu (màn hình chính, đóng pop-up CHẾ ĐỘ)
Loading (AuthStep xong) ─ có ván đang chạy (rớt mạng / tắt game, KHÔNG phải bấm Rời ván) → màn Vào lại (5.8) → Gameplay
```

- **Scene Lobby** cần cảnh 3D (4 capy trên mây). Làm theo kiểu `Characters` / `CapyStage`, dùng prefab `Assets/Prefabs/CapyModels/CapyModel_*.prefab` + `CapyCloudRider` (bồng bềnh) + `Cloud.prefab`.
- Overlay GHÉP BÀN dùng chung cho hai nguồn, nền là màn hình chính làm tối.

---

## 4. Bố cục chung

- Font Baloo 2, chữ tiêu đề trắng viền xanh đậm `#1E3A5F` (`.ol` viền 7, `.ols` viền 5), như các màn trước.
- Pop-up: nền kem gradient `#FFFFFF → #FFF9EF → #F5EFE8`, bo 44, viền 4 `rgba(169,188,208,.8)`, đổ bóng đặc `0 10 0 rgba(10,20,46,.35)`, lớp tối phía sau `rgba(10,20,46,.55–.6)`.
- Nút: cam `#FFD27A→#FF9F2E→#F28A12` viền / độ dày `#C96A0C`; xanh lá `#C4F5DF→#7EE0B5→#4FC896` / `#2F9C6C`; xanh dương `#A9DEFF→#6EC6FF→#3FA9F0` / `#2A7FC0`; xám `#F4F7FB→#DCE4EE→#C9D4E2` / `#8C9BB0`; tím `#E2D4FF→#B58CFF→#9A6CF2` / `#8A62E0`; hồng (đóng / huỷ) `#FFC2CE→#FF8FA3→#F06A84` / `#C2405E`. Độ dày nút làm bằng lớp đặc **nằm dưới** mặt nút như `SettingsPopupBuilder.Raised`.
- **Hộp thông báo / xác nhận:** nền xanh đậm `#24477A→#1E3A5F`, viền 5 `#6EC6FF`, bo 40, rộng 800, tiêu đề vàng `#FFD54A` 46–52px, **cao vừa nội dung** (đệm trên 34, dưới 40), nằm giữa màn hình theo chiều dọc.
- **Thông báo nhỏ tự mờ** (khoá ghép, bạn cùng phòng từ chối): khối xanh đậm `#24477A→#1E3A5F`, viền 4 `#6EC6FF`, bo 30, rộng tối thiểu 640, đệm 22×40, tâm ngang màn hình, top 400. Dòng chính trắng 30px đậm; dòng phụ (nếu có) vàng `#FFD54A` 26px. Hiện: mờ vào + phóng nhẹ 0,9→1 trong ~0,25 giây, giữ tới ~2,25 giây, mờ dần tới 3 giây rồi biến mất. Không có nút, không chặn bấm.

---

## 5. Từng màn

### 5.0 Màn hình chính (`ManHinhChinh.dc.html`)

Chính là màn hình chính hiện có. Mockup chỉ dùng ảnh chụp + vùng bấm lên nút "Chế độ Thường". Thông báo "Bạn cùng phòng từ chối ghép trận." hiện ở đây khi cả phòng bị đưa về (mục 2).

### 5.1 Pop-up CHẾ ĐỘ (`Main.dc.html`)

- Pop-up 1500×780 tại (322, 92). Tiêu đề **CHẾ ĐỘ**. Nút đóng X hồng góc phải.
- 3 thẻ 440×540 cách nhau 30, bắt đầu x 56, y 130:
  - **Ghép nhanh** (cam), nhãn trắng "ĐỀ XUẤT" góc phải. Ảnh `Icon_Dice` 150. Mô tả "Tự tìm {N−1} người chơi khác / rồi vào ván ngay." Hàng chọn **2 người · 3 người · 4 người**. Nút trắng **TÌM VÁN**.
  - **Lập đội** (xanh dương), cả thẻ bấm được. Ảnh 2 capy (Capy Gà + Capy Cá Sấu chồng nhau). Mô tả "Mở ngay một phòng riêng, rủ bạn bè hoặc ghép thêm người." Nút **MỞ PHÒNG**.
  - **Chơi với máy** (xanh lá). Ảnh `Mode_Normal`. Mô tả "Đấu {N−1} bot ngay, / không cần mạng." Hàng chọn 2 / 3 / 4. Nút **CHƠI NGAY**.
- Hàng chọn số người: 3 nút cao 58 chia đều. Đang chọn: nền `#1E3A5F`, chữ `#FFD54A`, viền trắng 4. Chưa chọn: nền trắng 25%, viền trắng 70%. Mỗi thẻ nhớ lựa chọn riêng.
- **Đang bị khoá ghép trận:** thẻ trông bình thường. Bấm **TÌM VÁN** hoặc thẻ **Lập đội** thì không đi đâu cả, hiện thông báo nhỏ tự mờ (mục 4):
  - Dòng chính: **"Bạn tạm thời bị khóa đấu giá do từ chối ghép trận"** (nguyên văn của user; nếu hỏi lại thì có thể user muốn "khóa ghép trận")
  - Dòng phụ: **"Mở lại sau: 4:59"** (đếm ngược phút:giây theo `Ban.Until`)
  - Bấm lại thì thông báo chạy lại từ đầu.
- **Chơi với máy N người:** `GameManager.playerCount` đang cố định 4 và ghế 0 mặc định là người (`ai: i > 0`). Cần cho 2–3 ghế. Việc này trùng với đợt 1 của phương án online ("ghế nào cũng có thể là người, bot hoặc người ở máy khác").

### 5.2 Ghép bàn (`GhepNhanh.dc.html`; bản đi từ phòng: `GhepPhong.dc.html`)

- Pop-up 1400×780 tại (372, 92) trên nền màn hình chính tối.
- Tiêu đề, dưới là viên xanh đậm có icon `QuestClock` + đồng hồ.
- Ghế theo cỡ bàn: thẻ 292×340, cách 30, căn giữa trong 1260 (x 70, y 200). Avatar tròn 150 (nhân vật đang diện) + tên. **Mình hiện tên thật**, không phải "Bạn".
- **Màu ghế:** chưa sẵn sàng (kể cả lúc đang tìm) nền **trắng**, viền `#D9E4EF`, vòng avatar `#C9D4E2`. Sẵn sàng thì nền **xanh lá** `#C4F5DF→#7EE0B5`, viền `#2F9C6C`, vòng avatar xanh. Ghế trống: vòng nét đứt + vòng xoay. 4 ghế cùng một kiểu, không có ô riêng cho mình, không có nhãn chữ dưới tên.
- Dưới ghế (y 580): dòng trạng thái trái, bộ đếm phải, thanh tiến độ cao 22.

| Giai đoạn | Tiêu đề | Đồng hồ | Dòng trạng thái · đếm | Thanh | Nút (y 668–672) |
|---|---|---|---|---|---|
| Đang tìm | ĐANG GHÉP BÀN | `0:12` đã chờ | "Đang tìm bạn cùng bàn xứng tầm…" · `x/N người` | % số người, vàng→cam | **HUỶ GHÉP** (xám) |
| Ghép lại | ĐANG GHÉP LẠI… | như trên | "Có người chưa sẵn sàng, đang tìm người mới thay vào…" | như trên | HUỶ GHÉP |
| Đủ người | ĐÃ ĐỦ N CAPY! | `Còn 12 giây`, ≤5 giây nền đỏ | "Bấm Sẵn sàng trước khi hết giờ để vào trận." · `x/N sẵn sàng` | thời gian còn lại co dần, ≤5 giây đỏ | **SẴN SÀNG** (xanh lá) → bấm rồi thành **ĐÃ SẴN SÀNG** (xám, khoá) |
| Cả bàn sẵn sàng | VÀO TRẬN THÔI! | Đang vào… | "Cả bàn đã sẵn sàng!" | đầy, xanh lá | game tự sang Loading (nút VÀO TRẬN trong mockup chỉ để bấm thử) |

- **Hết 15 giây** (theo mục 2):
  - Mình chưa bấm → **về thẳng màn hình chính** ngay, không hiện gì. Ghi một lần vi phạm, khoá ghép theo mức.
  - Người cùng phòng chưa bấm (mình đã bấm) → cả phòng về màn hình chính, hiện thông báo nhỏ **"Bạn cùng phòng từ chối ghép trận."** trên màn hình chính.
  - Người lạ chưa bấm (mình đã bấm) → giai đoạn "Ghép lại": nhóm cùng phòng giữ chỗ, người lạ được thay.
- **HUỶ GHÉP:** đi từ Ghép nhanh → về màn hình chính; đi từ phòng → cả phòng về Phòng chờ. Huỷ chủ động **không** bị tính vi phạm.
- Trong mockup còn sót vài chuỗi không dùng ("BẠN CHƯA SẴN SÀNG", "Đang đưa bạn về…"). **Bỏ qua**, không có màn nào như vậy.

### 5.3 Nhập mã bạn bè (`PhongBanBe.dc.html`)

- Mở từ nút **NHẬP MÃ BẠN BÈ** ở Phòng chờ. Pop-up 840×740 tại (652, 112) trên nền Phòng chờ làm mờ.
- Tiêu đề **VÀO PHÒNG BẠN BÈ**, nút đóng X hồng (về Phòng chờ).
- Nhãn "Mã phòng 6 số" + nút **DÁN MÃ** (lấy từ clipboard). 6 ô 100×108: ô đang nhập viền cam, ô đã có số viền xanh, lỗi thì viền đỏ.
- Dòng báo cao 40, **căn giữa**, ngay dưới 6 ô. Bàn phím số tự vẽ 3×4 (1–9, **XOÁ**, 0, **VÀO**), VÀO chỉ sáng khi đủ 6 số. Không bật bàn phím hệ thống (màn ngang).
- Câu báo (đúng chữ):
  - Đang nhập: *(trống)*
  - Đang vào: **Đang vào phòng…** (xanh lá)
  - `NotFound`: **Mã phòng không tồn tại.**
  - `Full`: **Phòng đã đủ người.**
  - `Started`: **Phòng đã vào trận.**
  - `Kicked`: **Bạn đã bị mời ra khỏi phòng này.**
  - Lỗi: chữ hồng `#C2405E`.
- Vào được thì rời phòng hiện tại (nếu mình là chủ thì vương miện chuyển) và sang phòng mới.

### 5.4 Phòng chờ (`PhongCho.dc.html`)

**Nền:** cảnh màn hình chính làm mờ (blur 14) + phủ gradient `rgba(110,198,255,.35) → rgba(30,58,95,.5)`. Trong Unity là scene 3D Lobby; nền mờ hay nền riêng đều được.

**Thanh trên (y 24–108):**
- Trái: **RỜI PHÒNG** (hồng, icon `SetIcon_logout`) → về màn hình chính.
- Giữa: viên xanh đậm "MÃ PHÒNG" + mã chữ vàng 54px cách chữ 6 + nút **CHÉP MÃ** (đổi thành ĐÃ CHÉP, icon `SetIcon_copy`).
- Phải: nút trắng viền xanh **NHẬP MÃ BẠN BÈ** → 5.3.

**4 vị trí:** x = 72 / 592 / 1112 / 1632, rộng 440, top 118. Mỗi vị trí có bục gỗ (elip 360×110 tại y+430). Thứ tự: chủ phòng, người khác theo thứ tự vào, ghế trống, ghế đóng.
- **Có người:** capy 3D nhân vật đang diện (300×300 tại +70,+70) trên mây, bồng bềnh lệch pha 0,7 giây mỗi ghế. Chủ phòng có **vương miện** trên đầu (ảnh user sẽ tạo lại; tạm dùng hình trong mockup). Ghế của mình có **vòng sáng vàng** quanh bục.
  - Bong bóng trên đầu (người khác): "Sẵn sàng!" (nền `#7EE0B5`) / "Đợi xíu…" (nền trắng). Chủ phòng không có bong bóng. Tin chat vừa gửi hiện thành bong bóng trắng viền xanh 3 giây trên đầu người gửi.
  - Bảng tên (y+560, cao 58): **của mình nền cam, tên thật, không có icon i**. Người khác nền xanh đậm + **icon i**.
  - **Chạm capy hoặc bảng tên → Hồ sơ** (5.6).
  - Chủ phòng thấy nút nhỏ **Mời ra** (hồng) dưới tên người khác, **Bỏ bot** dưới bot.
- **Ghế trống (mở):** vòng nét đứt 210 (viền trắng 85%, nền trắng 14%) có dấu **−** ở giữa → bấm là đóng ghế đó. Còn 2 ghế thì vòng không có dấu, không bấm được. Đúng chỗ bảng tên là nút tím **+ THÊM BOT**. Bot vào với tên kiểu "Bé Ong (bot)".
- **Ghế đóng:** bục mờ 40% + xám, vòng nét đứt mờ hơn (45%, nền 6%) có dấu **+** → bấm ghế nào thì mở tới ghế đó (bàn 2 bấm ghế 4 → bàn 4).
- Người vào phòng (không phải chủ) không thấy + / −, Mời ra, Thêm bot. Ghế đóng chỉ là bục mờ.

**Khung chat (trái dưới):** (40, 756), 640×162 (đáy thẳng đáy nút XUẤT PHÁT), nền `rgba(30,58,95,.55)`, viền trắng 35%. Hiện tối đa 4 dòng gần nhất: tên vàng (mình, mockup ghi "Bạn:") / xanh nhạt (người khác) + nội dung. Dòng hệ thống chữ nghiêng vàng, không có tên. Ô nhập "Nhập tin nhắn…" + nút gửi là ảnh `Icon_Send` (không nền). Enter để gửi. Có thể dùng lại `MenuChatView`.

**Nút chính (phải dưới):** right 40, top 818, cao 100, rộng tối thiểu 340.
- Chủ phòng: **XUẤT PHÁT** (cam). Khoá khi còn người chưa sẵn sàng. Còn ghế trống → 5.2 (nguồn = phòng); đủ ghế → Loading vào trận.
- Người vào phòng: **SẴN SÀNG** (xanh lá) ↔ **HUỶ SẴN SÀNG** (xám).

**Hộp thoại / sự kiện:**
- Mời ra: "Mời {tên} ra?" / "Bạn ấy sẽ rời phòng ngay và không vào lại phòng này được nữa." / **THÔI** (xám) · **MỜI RA** (hồng).
- Chủ phòng rời: vương miện chuyển cho người ghế kế tiếp, chat hiện dòng hệ thống "{cũ} đã rời phòng. {mới} giờ là chủ phòng." Người mới làm chủ có ngay các quyền chủ phòng.
- Phòng hết giờ (10 phút): mọi người về **màn hình chính**, trên đó hiện hộp **"Phòng đã đóng"** / "Phòng chờ quá lâu mà chưa xuất phát nên đã tự đóng." / nút **OK** (cam) đóng hộp.

### 5.5 Loading vào trận

Dùng **màn Loading đã có** (`LoadingVaoTran.dc.html` chỉ là ảnh chụp để nối luồng).

### 5.6 Hồ sơ người chơi (`HoSo.dc.html`)

- Pop-up 1800×860 tại (172, 50) trên nền mờ. Nút đóng X hồng → về chỗ vừa mở.
- **Cột trái** 600×804: nền gradient tím → xanh (`#B58CFF → #8FB8FF → #6EC6FF`), capy 3D nhân vật đang diện cỡ lớn trên mây + bục, bồng bềnh. Dưới là tên (60px, `.ol`) và viên "ID 204 813" + icon chép. Xem **chính mình**: cạnh tên có nút bút cam (đổi tên). **Không có danh hiệu.**
- **Cột phải** (x 660):
  - Hạng: ảnh khiên `Rank_Vang` 104 + "HẠNG MÙA NÀY" + tên hạng + thanh lên hạng (chỗ giữ cho Xếp hạng).
  - 6 ô số liệu (lưới 3×2, cao 128): ô màu nhạt + icon trắng trên ô màu đậm. Ván đã chơi (`QuestIcon_play`, cam) · Lần về nhất (`QuestIcon_trophy`, vàng) · Tỉ lệ về nhất (`AchIcon_crown`, xanh) · Bảo vật đã gom (`AchIcon_box`, xanh lá) · Phiên đấu giá thắng (`QuestIcon_gavel`, tím) · Ngày ghé liên tiếp (`AchIcon_flame`, hồng).
  - Phong độ 5 ván gần đây: 5 tròn `#1`–`#4` (1 vàng, 2 bạc, 3 đồng, 4 xám).
  - **Đang diện**: 3 ô nhân vật / xúc xắc (`Dice_*`) / bộ lưng (`Back_*`). Xem chính mình thì có nút **ĐỔI ĐỒ** → mở Kho đồ.
  - **Thành tựu**: 3 huy hiệu khu (`Emblem_SuuTam / DauChan / VinhQuang`) + "đã xong/9".
- Dữ liệu của **người khác** lấy từ máy chủ. Bản giả sinh số liệu cho cả người thật lẫn bot giấu kín, để bấm vào bot không bị lộ.

### 5.7 Trong ván (`TrongVan.dc.html`)

Chỉ ở chế độ online; ván offline giữ nguyên.
- **Chỉ báo mạng** của mình: viên xanh đậm tại (494, 886), cao 52, icon `Icon_Wifi_Good / Medium / Weak` + chữ. Chữ xanh lá `#9BF5CB` "45 ms" (tốt), vàng `#FFD54A` "380 ms" (chậm), hồng `#FF8FA3` "Mất mạng".
- **Người khác rớt mạng:** thông báo viên xanh đậm giữa trên "**Capy Xù** mất kết nối..." (tên vàng). Bảng người đó không đổi gì.
- **Mình rớt mạng:** lớp tối + hộp 900 rộng, cao vừa nội dung: vòng xoay vàng / "Đang kết nối lại…" / "Đừng lo, ván vẫn chạy và capy của bạn đang được đánh hộ. Có mạng lại là bạn cầm lái ngay." **Không có nút.**
- **Rời ván (online):** sửa hộp đang có trong `InGameMenu`: **"Rời bàn giữa chừng?"** / **"Rời rồi là không quay lại ván này được nữa, và bạn bị tính về chót."** / **Ở LẠI** (cam) · **RỜI VÁN** (xám) → về màn hình chính. Rời là rời hẳn: không vào lại được, mở lại game cũng không bị kéo về ván này; bot đánh thay cho những người còn lại.

### 5.8 Mở lại game khi ván còn chạy (`VaoLai.dc.html`)

Chỉ áp dụng khi **rớt mạng hoặc tắt game giữa ván**, không áp dụng khi đã bấm Rời ván.
- Sau AuthStep, nếu tài khoản đang có ván chạy: pop-up 1300 rộng, cao vừa nội dung, giữa màn hình. Tiêu đề **"ĐANG ĐƯA BẠN VỀ BÀN"**, 4 thẻ người chơi 250×270 (avatar, tên, `x bảo vật · y xu`), vòng xoay + bước tải ("Đang nối lại máy chủ…" → "Đang bày lại bàn chơi…" → "Đang trả bạn về đúng ghế…" → "Vào bàn thôi!"), thanh tiến độ, dòng nhỏ "Ván vẫn chạy trong lúc tải, bạn không lỡ lượt nào đâu." **Không có nút**, tải xong vào Gameplay đúng ghế.
- Ván đã kết thúc trước khi vào lại kịp: tiêu đề **"VÁN ĐÃ KHÉP LẠI"**, nhãn **Hạng n** trên từng thẻ, **mình là hạng chót**, rồi nút **VỀ MÀN HÌNH CHÍNH**. Không có câu giải thích.
- Thẻ của mình: mockup ghi "Bạn"; theo quy tắc ở màn ghép bàn nên hiện **tên thật** (tự quyết, mục 7).

---

## 6. Hành vi chung

- Capy 3D trong Phòng chờ và Hồ sơ: nhân vật đang diện (`EquippedCharacter`), mây + bồng bềnh như màn hình chính.
- Âm thanh: dùng lại âm bấm nút / pop-up trong `SoundCatalog`.
- Pop-up mở / đóng theo hiệu ứng đang dùng ở Nhiệm vụ / Cài đặt.

---

## 7. Chỗ tự quyết / chưa chốt (ghi vào walkthrough)

1. Câu khoá ghép "Bạn tạm thời bị khóa đấu giá…": user yêu cầu giữ **nguyên văn**, chữ "đấu giá" có thể là gõ nhầm "ghép trận". Hỏi lại user trước khi chốt chữ.
2. Mốc khoá ở giữa (10 và 20 phút) do Claude đề xuất; user chỉ nói "từ 5 đến 30 phút, tăng dần".
3. Khoá chặn cả Lập đội (không riêng Ghép nhanh); Chơi với máy không bị chặn.
4. Huỷ ghép chủ động không tính vi phạm.
5. Thẻ của mình ở màn Vào lại và dòng chat của mình: hiện tên thật hay "Bạn".
6. Nhớ lựa chọn số người ở pop-up CHẾ ĐỘ (PlayerPrefs).
7. Ảnh vương miện chủ phòng: user sẽ tạo lại.
8. Hạng và thanh lên hạng trong Hồ sơ là chỗ giữ, chờ Xếp hạng.
9. Đổi tên trong Hồ sơ: dùng lại luồng đặt tên của Đăng nhập.
10. Mở Hồ sơ từ avatar màn hình chính và từ bảng người chơi trong ván: hợp lý nhưng chưa có trong mockup.

---

## 8. File dự kiến

- `Assets/Scripts/Online/IRoomService.cs`, `IMatchmakingService.cs`, `LocalRoomService.cs`, `LocalMatchmakingService.cs`, `OnlineFakeConfig.cs` (+ asset), `MatchBanRules.cs` (mức khoá)
- `Assets/Scripts/Menu/ModeSelectPopup.cs` (pop-up CHẾ ĐỘ); sửa `MainMenuController.PlayNormal` → mở pop-up
- `Assets/Scripts/UI/FadeToast.cs` (thông báo nhỏ tự mờ, dùng chung)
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
