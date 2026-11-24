# Bàn giao: pop-up Nhiệm vụ + hiệu ứng Ngọc bay — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User đã duyệt mockup tương tác: https://claude.ai/artifact/NmEywDc5jpEDwgSNwcjyNV
> Mã nguồn mockup chép kèm ở `Docs/quest-popup-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ, màu, icon và logic trạng thái chính xác. Các link `/_blob/...` không mở được ngoài Claude.
>
> **Riêng mockup:** bấm **ĐI** sẽ giả như làm xong nhiệm vụ, để thử thanh điểm. Trong game, ĐI là nút dẫn đường (mục 5).

---

## 1. Phạm vi

1. **Pop-up Nhiệm vụ:** mở từ nút Nhiệm vụ ở thanh dưới màn hình chính. Nút này hiện còn nằm trong `comingSoonButtons`.
2. **Hai tab:**
   - **Hằng ngày:** làm mới lúc 0 giờ. Nhiệm vụ chỉ cộng điểm. Đủ mốc điểm thì mở hộp quà.
   - **Hành trình:** làm một lần, thưởng lớn.
3. **Thưởng toàn bằng Ngọc** (tiền có icon viên kim cương tím, `Icon_Ngoc`). User gọi là "kim cương"; trên giao diện vẫn ghi **"Ngọc"** cho khớp với Cửa hàng. Từ đợt này Ngọc **có thể nhận miễn phí qua nhiệm vụ**, không còn chỉ đến từ nạp tiền (user chốt).
4. **Hiệu ứng Ngọc bay** mỗi khi nhận thưởng (mục 6), user yêu cầu riêng.
5. **Số đỏ** trên nút Nhiệm vụ ở màn hình chính.

---

## 2. Kiến trúc đề xuất

| Việc | Cách làm |
|---|---|
| Nơi dựng | Một lớp phủ trong scene MainMenu, dựng bằng `MainMenuBuilder`, như bảng chọn màn. Không cần scene riêng |
| Dữ liệu | ScriptableObject `Assets/Data/QuestCatalog.asset`: danh sách Hằng ngày (id, icon, tên, mục tiêu, điểm, đích của nút ĐI), danh sách Hành trình (id, icon, tên, mục tiêu, Ngọc, đích), 3 mốc hộp quà. Builder chỉ tạo lần đầu, chạy lại không ghi đè (như `ShopCatalog`) |
| Đếm tiến độ | Class tĩnh `QuestEvents.Report(QuestStat stat, int amount = 1)`. Code trong ván chỉ gọi hàm này, còn `QuestService` lo cộng dồn, lưu và làm mới mỗi ngày |
| Lưu | PlayerPrefs theo tiền tố của `PlayerProfile`: bộ đếm hằng ngày kèm ngày, hộp đã mở hôm nay, bộ đếm Hành trình tích luỹ, Hành trình đã nhận, tổng số nhiệm vụ hằng ngày đã xong. `ResetAll` xoá hết |
| Giờ | Dùng `ShopClock.Now` / `Today`, như Quà mỗi ngày |
| Cộng Ngọc | `PlayerProfile.AddNgoc` |

---

## 3. Bố cục

Pop-up **1360×860**, nằm giữa Canvas 1920×1080, tức ở `(280, 110)`. Toạ độ bên dưới tính từ góc trên-trái của pop-up.

- **Nền tối** phủ toàn màn hình: `rgba(10,20,46,0.55)`.
- **Panel:** panel kem (`ShopSkin.Cream`), bo 44, viền 4 `#A9BCD0` 80%, bóng đặc `0 10 0` `#0A142E` 35%.

### 3.1 Đầu pop-up

| Phần | Vị trí / cỡ | Ghi chú |
|---|---|---|
| Ô Ngọc | `(40, 30)`, 248×58, bo 29, nền navy | Icon `Icon_Ngoc` 62 ở `(−4, −6)`, số 29 trắng, lề trái 58. **Đây là đích của hiệu ứng bay** |
| Tiêu đề | Giữa pop-up, y 22, cao 72 | `Icon_Quest` 68, cách chữ 12. Chữ **NHIỆM VỤ** 54, trắng viền navy |
| Nút đóng × | `(1260, 22)`, tròn 76 | `ShopSkin.Pink`. Chạm ra ngoài pop-up cũng đóng |
| 2 tab | `(40, 112)`, mỗi tab 250×68, cách 12, bo 24 | Đang chọn dùng `OrangeSoft`, chữ trắng viền cam. Không chọn dùng `TabDefault`. Số đỏ Ø36 ở góc trên-phải, lệch (−10, −12) |
| Ô bên phải | `(990, 116)`, 330×60, nền navy | Hằng ngày: icon đồng hồ + "Làm mới sau HH:MM:SS", đếm ngược mỗi giây. Hành trình: "Đã xong x/8" |
| NHẬN TẤT CẢ | `(724, 112)`, 250×68 | Nút `Green`. **Chỉ ở tab Hành trình** và chỉ khi có từ 2 thưởng nhận được trở lên |

### 3.2 Tab Hằng ngày: thanh điểm + 3 hộp quà

Khung `(40, 200)`, 1280×150, bo 28, nền `#EAF2FA`, viền 2 `#C9D8E8`.

- **Chữ bên trái:**
  - Nhãn "ĐIỂM HÔM NAY", chữ 20, ở `(32, 22)`.
  - Con số điểm, chữ 56, ở `(32, 50)`, theo sau là "/100" chữ 28.
- **Thanh điểm:** `(260, 92)`, 960×22, bo 11, nền `#D3E0EE`.
  - Phần đã đạt màu vàng → cam. Đủ 100 thì đổi sang xanh lá.
  - Khi điểm tăng thì thanh chạy dần tới chỗ mới, không nhảy.
- **3 hộp quà `Icon_QuaTang`, cỡ 80:**
  - **Tâm hộp nằm đúng mốc** 30 / 60 / 100 trên thanh, tức x = 260 + 960 × mốc / 100. Hộp đặt ở y 4.
  - Dưới mỗi hộp, ở y 118: "30 · [Ngọc 24] 20". Nhãn của hộp cuối căn phải để không tràn khung.

| Mốc | Thưởng |
|---|---|
| 30 điểm | 20 Ngọc |
| 60 điểm | 30 Ngọc |
| 100 điểm | 50 Ngọc |
| **Tổng** | **100 Ngọc / ngày** |

**Ba trạng thái của hộp:**

| Trạng thái | Hiển thị |
|---|---|
| Chưa đủ điểm | Ảnh xám (grayscale), alpha 0,5, không bấm được |
| Đủ điểm, chưa mở | Ảnh màu, **sáng lên** (quầng vàng `#FFD54A` mờ 12 + viền sáng trắng) và **nhún** liên tục: nhích lên 8px, phóng 1,06 ↔ 1,1, chu kỳ 1,1 giây. **Không có nhãn hay nút NHẬN. Chạm vào hộp là nhận** |
| Đã mở | Alpha 0,45, hơi xám, có huy hiệu ✓ xanh Ø30 ở góc dưới-phải |

### 3.3 Danh sách nhiệm vụ

- **Vị trí:**
  - Tab Hằng ngày: `(40, 370)`, 1280×458.
  - Tab Hành trình: `(40, 200)`, 1280×628.
- Cuộn dọc, các dòng cách nhau 12.

**Một dòng** cao 104, bo 24, lề ngang 18. Các phần cách nhau 20, từ trái sang:
1. **Icon tròn 72** nền màu theo loại, bóng trong `0 −5 0` đen 14%. Icon nét trắng cỡ 38 (mục 4).
2. **Cột chữ** (co giãn):
   - Tên nhiệm vụ, chữ 26 đậm. Tên dài thì cắt và thêm "…".
   - Dưới tên, cách 8: thanh tiến độ 300×16 (vàng → cam, đủ thì xanh lá) và chữ "4/6" cỡ 20.
3. **Cột thưởng**, rộng 330:
   - Hằng ngày: pill **"+20 điểm"** cao 40, nền `#D4EEFF`, viền 2 `#4983A8`, chữ 22.
   - Hành trình: icon Ngọc 44 + số **"+100"** cỡ 28, màu `#6B44C2`.
4. **Cột nút**, rộng 160:
   - Chưa xong: nút **ĐI**, 140×54, bo 18, viền 3, bóng đặc 5, màu `Blue`, chữ 24 trắng viền navy.
   - Hành trình đã xong, chưa nhận: nút **NHẬN**, cùng cỡ, màu `Green`.
   - **Hằng ngày đã xong:** không có nút. Hiện "✓ Xong", chữ 22 `#4F9C78`. Điểm **tự cộng** ngay khi xong.
   - Hành trình đã nhận: "✓ Đã nhận".

**Kiểu dòng:**

| Trạng thái dòng | Nền và viền |
|---|---|
| Thường | Nền trắng, viền 2 `#DCE5EF`, bóng đặc 4 navy 10% |
| Nhận được (chỉ Hành trình) | Nền `#F2FCF7`, viền 3 `#4FC896` |
| Đã xong / đã nhận | Như dòng thường, alpha 0,6 |

**Thứ tự:**
- Hằng ngày: đang làm → đã xong.
- Hành trình: nhận được → đang làm → đã nhận.

---

## 4. Icon nhiệm vụ

Lấy từ mockup, là các path SVG trên khung 24×24, nét 2,2, đầu và góc nét tròn. Path đầy đủ nằm trong hàm `icons()` của mockup. Đề xuất nướng ra PNG trắng 128×128 có lề trong (như các ảnh `FigmaSkin` khác), lưu vào thư mục ảnh của Cửa hàng.

Mình đã dựng thử để kiểm tra: icon nào cũng nằm giữa vòng tròn và cùng độ nặng nét.

| Khoá | Hình | Màu nền |
|---|---|---|
| play | Tam giác "chơi" (lệch phải nhẹ cho cân) | `#5BBAF7` |
| gavel | Búa đấu giá | `#FFB12E` |
| dice | Xúc xắc mặt 5 | `#FF8FA3` |
| gem | Viên ngọc (bảo vật) | `#4FC896` |
| card | Lá thẻ có dấu hỏi (Thẻ Huyền Bí) | `#B58CFF` |
| star | Ngôi sao 5 cánh (Minigame) | `#F2B92E` |
| trophy | Cúp (về nhất) | `#F2B92E` |
| book | Sách mở (Hướng dẫn) | `#5BBAF7` |
| cart | Xe đẩy (Cửa hàng) | `#FFB12E` |
| capy | Hình người (nhân vật) | `#B58CFF` |
| list | Danh sách có dấu tích | `#FF8FA3` |

---

## 5. Nội dung nhiệm vụ

Ghi chung cho cả hai bảng:
- "Ván" chỉ tính **chế độ Thường**, không tính Hướng dẫn.
- Mọi bộ đếm **chỉ tính người chơi (ghế 0)**.

### 5.1 Hằng ngày

Tổng điểm là **120**, để bỏ qua một nhiệm vụ vẫn đủ 100. Thanh điểm dừng ở 100.

| id | Tên | Mục tiêu | Điểm | Sự kiện đếm (`QuestStat`) | ĐI |
|---|---|---|---|---|---|
| d_play | Chơi 2 ván chế độ Thường | 2 | 25 | Ván Thường kết thúc, kể cả khi thua | Đóng pop-up, bắt đầu ván Thường (như nút Chế độ Thường) |
| d_bid | Thắng 3 lượt đấu giá | 3 | 20 | Người chơi thắng một phiên đấu giá | như trên |
| d_dice | Tung xúc xắc tìm bảo vật 6 lần | 6 | 20 | Mỗi lần tung tìm bảo vật | như trên |
| d_relic | Nhận 3 bảo vật | 3 | 20 | Mỗi bảo vật nhận được (cả Máy gắp) | như trên |
| d_mys | Mua 1 Thẻ Huyền Bí | 1 | 20 | Mua (thắng đấu giá) một thẻ loại Mystery | như trên |
| d_mini | Chơi 1 lượt Minigame | 1 | 15 | Một thẻ Minigame được kích hoạt trong ván có người chơi tham gia | như trên |

Hộp quà: 30 → 20 Ngọc, 60 → 30 Ngọc, 100 → 50 Ngọc.

**Làm mới lúc 0 giờ** (`ShopClock`): bộ đếm Hằng ngày và hộp đã mở về 0.
- **Tự quyết, cần user xác nhận:** hộp đã đủ điểm mà người chơi chưa mở trước 0 giờ thì **tự cộng Ngọc vào tài khoản** lúc làm mới, để không ai mất quà. Lần mở pop-up tiếp theo báo một dòng "Đã cộng N Ngọc từ hôm qua".

### 5.2 Hành trình

Làm một lần, không làm mới. Bấm **NHẬN** để lấy thưởng.

| id | Tên | Mục tiêu | Ngọc | Đếm | ĐI |
|---|---|---|---|---|---|
| j_tut | Hoàn thành 10 màn Hướng dẫn | 10 | 100 | Số màn Hướng dẫn đã xong (`PlayerProfile.IsLevelCompleted`). **Tính cả tiến độ cũ** | Mở bảng chọn màn |
| j_shop | Mua món đầu tiên ở Cửa hàng | 1 | 30 | `ShopService.Buy` thành công. **Đã sở hữu món nào không phải mặc định thì coi như xong** | Mở Cửa hàng |
| j_play10 | Chơi 10 ván chế độ Thường | 10 | 50 | Như d_play, tích luỹ | Bắt đầu ván Thường |
| j_win | Về nhất 1 ván chế độ Thường | 1 | 50 | Người chơi hạng 1 lúc kết thúc ván | Bắt đầu ván Thường |
| j_equip | Trang bị một nhân vật khác Capy Cá | 1 | 30 | Nhân vật đang dùng khác `char_capy_ca`. **Tính cả trạng thái hiện tại** | Mở màn Nhân vật |
| j_bid30 | Thắng tổng cộng 30 lượt đấu giá | 30 | 50 | Như d_bid, tích luỹ | Bắt đầu ván Thường |
| j_relic50 | Nhận tổng cộng 50 bảo vật | 50 | 100 | Như d_relic, tích luỹ | Bắt đầu ván Thường |
| j_daily20 | Hoàn thành 20 nhiệm vụ hằng ngày | 20 | 150 | +1 mỗi lần một nhiệm vụ Hằng ngày đạt mục tiêu | (không có nút ĐI) |

Tổng Hành trình là 560 Ngọc. Các bộ đếm tích luỹ bắt đầu từ 0 kể từ bản cập nhật này, trừ những dòng ghi "tính cả" ở trên.

---

## 6. Hiệu ứng Ngọc bay (user yêu cầu)

Chạy mỗi khi Ngọc được cộng từ pop-up:
- chạm hộp quà;
- bấm NHẬN ở một dòng;
- bấm NHẬN TẤT CẢ (mỗi dòng phát một chùm, nối nhau cách 0,12 giây);
- dòng báo cộng bù từ hôm qua.

**Nguồn và đích:**
- Ngọc bay ra từ **tâm hộp quà** hoặc **tâm nút NHẬN**.
- Đích là **icon Ngọc trong ô Ngọc ở góc trên-trái pop-up**.

**Diễn biến:**
1. **Bung ra** (0,25 giây). Sinh N viên `Icon_Ngoc` cỡ 44 tại nguồn.
   - N = 5 cho ≤ 20 Ngọc, 7 cho ≤ 50, 10 cho > 50.
   - Mỗi viên văng ra một điểm ngẫu nhiên quanh nguồn, bán kính 60–120, ease-out.
   - Cùng lúc, cỡ viên nảy từ 0,3 lên 1,1 rồi về 1, và xoay ngẫu nhiên ±20°.
   - Chạm hộp quà thì hộp nảy lên 1,2 rồi chuyển sang trạng thái "đã mở", kèm vài tia `FX_Sparkle` (đã có trong ảnh Cửa hàng).
2. **Bay về** (mỗi viên 0,55 giây, các viên xuất phát cách nhau 0,04 giây). Đường cong bezier bậc hai: điểm kiểm soát lệch lên trên đoạn thẳng nối hai đầu một khoảng 30% độ dài. Ease-in, càng gần đích viên càng nhỏ lại còn 0,6.
3. **Tới đích:**
   - Icon trong ô Ngọc nảy 1,15 rồi về 1 trong 0,12 giây.
   - Con số **đếm tăng dần** từng phần (tổng chia đều cho N viên). Viên cuối chốt đúng số.
4. **Kết thúc:** chữ **"+N"** màu `#B58CFF` viền trắng hiện cạnh ô Ngọc, bay lên 40px và mờ dần trong 0,8 giây (giống chữ +N ở bảng góc trong ván).

**Kỹ thuật:**
- Vẽ trên một Canvas con có sort cao hơn pop-up, để viên Ngọc bay đè lên mọi thứ.
- Dùng một pool viên Ngọc, không sinh mới liên tục.
- Không chặn chạm. Người chơi có thể đóng pop-up giữa chừng; khi đó số Ngọc được chốt ngay.
- **Cộng vào `PlayerProfile` ngay lúc bấm.** Hiệu ứng chỉ để nhìn, không làm sai số nếu bị ngắt.
- Có thể dựa theo cách `CoinFlowView` cho xu bay giữa các bảng góc.

---

## 7. Màn hình chính

- Bỏ nút Nhiệm vụ (`QuestButton`) khỏi `comingSoonButtons`. Bấm vào thì mở pop-up.
- **Số đỏ trên nút Nhiệm vụ** = số hộp quà đủ điểm chưa mở + số dòng Hành trình nhận được. Bằng 0 thì ẩn.
- Làm mới số này mỗi khi vào màn chính, đóng pop-up, đóng Cửa hàng / Nhân vật / Kho đồ, và sau 0 giờ nếu đang mở màn chính.
- **Số đỏ trên từng tab** của pop-up:
  - Hằng ngày: số hộp đủ điểm chưa mở.
  - Hành trình: số dòng nhận được.

---

## 8. File dự kiến

| File | Việc |
|---|---|
| `Scripts/Quests/QuestCatalog`, `QuestTypes` (`QuestStat`, `QuestIds`) | Dữ liệu |
| `Scripts/Quests/QuestService`, `QuestEvents` | Đếm, lưu, làm mới mỗi ngày, nhận thưởng |
| `Scripts/Quests/QuestPopup`, `QuestRow`, `QuestChest` | Giao diện |
| `Scripts/UI/GemFlyView` (hoặc mở rộng `CoinFlowView`) | Hiệu ứng Ngọc bay |
| Các chỗ trong ván: `GameManager`, `AuctionManager`, `DiceManager`, `Player3DStation` / `PlayerController`, `MinigameManager`, `CardResolver` | Gọi `QuestEvents.Report(...)`. Tìm đúng chỗ phát sự kiện, chỉ ghế 0, chỉ chế độ Thường |
| `ShopService`, `EquippedCharacter` / `ShopService.Equip`, `TutorialManager` | Báo cho j_shop, j_equip, j_tut |
| `Scripts/Tutorial/PlayerProfile` | Khoá lưu mới, xoá trong `ResetAll` |
| `Scripts/Menu/MainMenuController`, `Editor/MainMenuBuilder` | Nút Nhiệm vụ, số đỏ, dựng pop-up |
| `Editor/ShopSkin` / `FigmaSkin` | Nướng 11 icon nhiệm vụ |

---

## 9. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Làm xong thì thêm phụ lục mới vào `Docs/walkthrough.md`, đánh số tiếp sau phụ lục cuối, ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - các chỗ gọi `QuestEvents.Report` (tên file, tên hàm);
  - chỗ tự quyết, nhất là cách xử lý hộp chưa mở lúc 0 giờ;
  - "chưa chạy thử trong Unity" nếu chưa chạy.
