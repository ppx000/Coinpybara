# Bàn giao: màn Thành tựu — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User đã chốt mockup tương tác: https://claude.ai/artifact/S9wErCQMNaSTQpqLf5X1Tu
> Mã nguồn mockup chép kèm ở `Docs/achievement-screen-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ, màu, icon và logic trạng thái chính xác. Các link `/_blob/...` không mở được ngoài Claude; ảnh thật nằm ở `Assets/Sprites/UI/Achievements/` (mục 5).
>
> **Riêng mockup:**
> - Số liệu tiến độ và 240 Ngọc là dữ liệu giả để xem các trạng thái.
> - Bấm vào khiên hạng ở băng Vinh Quang là để xem thử như đã đạt hạng đó. Trong game khiên không bấm được (mục 3.4).
> - Mockup chưa có hiệu ứng Ngọc bay, chỉ hiện thông báo "+N Ngọc". Trong game **phải có** hiệu ứng bay (mục 4).

---

## 1. Phạm vi

1. **Màn Thành tựu:** mở từ nút Thành tựu (`AchievementButton`) ở thanh dưới màn hình chính. Nút này hiện còn nằm trong `comingSoonButtons`.
2. **Ba khu vực, mỗi khu 9 thành tựu (tổng 27):**
   - **Sưu Tầm:** gom nhân vật, xúc xắc, lưng thẻ, mặt thẻ.
   - **Dấu Chân:** những chặng đường đã đi trong game (user đặt lại tên từ "Hành trình").
   - **Vinh Quang:** thành tựu chế độ Xếp hạng. **Cả khu đang khoá** vì Xếp hạng chưa có.
3. **Bậc huy chương** Đồng / Bạc / Vàng. Mỗi bậc thưởng **Ngọc**.
4. **Hiệu ứng Ngọc bay** khi nhận thưởng, dùng lại của pop-up Nhiệm vụ.
5. **Ảnh vẽ bằng Figma AI:** 3 huy hiệu khu vực + 6 khiên hạng. Mỗi khiên có thêm bản **chỉ có viền** dùng khi chưa đạt hạng.
6. **Số đỏ** trên nút Thành tựu ở màn hình chính.

**Không làm danh hiệu.** Bản nháp đầu có danh hiệu, user đã bỏ.

---

## 2. Kiến trúc đề xuất

| Việc | Cách làm |
|---|---|
| Nơi dựng | **Scene riêng `Achievements.unity`, mở additive** từ MainMenu, giống Cửa hàng / Nhân vật / Kho đồ. Builder mới `Editor/AchievementBuilder.cs`, thêm vào `SceneOrder` / `SceneRebuild`. Có cờ `AchievementScene.IsOpenAdditive` như các scene kia |
| Dữ liệu | ScriptableObject `Assets/Data/AchievementCatalog.asset`: 3 khu vực (id, tên, dòng phụ, 4 màu, ảnh huy hiệu), mỗi khu một danh sách thành tựu (id, icon, tên, mô tả có `{t}`, mảng mốc `t[]`, mảng thưởng `r[]`, cờ bí mật, chữ khoá) và thang 6 hạng (tên, ảnh đầy đủ, ảnh viền). Builder chỉ tạo lần đầu, chạy lại không ghi đè (như `ShopCatalog`, `QuestCatalog`) |
| Đếm tiến độ | **Dùng lại `QuestEvents.Report`**. Nhiều thành tựu Dấu Chân trùng với bộ đếm tích luỹ của Nhiệm vụ (ván, đấu giá, bảo vật, về nhất), nên `AchievementService` đọc bộ đếm tích luỹ của `QuestService` (thêm hàm public `Total(QuestStat)` nếu chưa có), không đếm lần hai. Stat mới (mục 6) thêm vào `QuestStat` và theo dõi trong `QuestGameTracker` |
| Tự tính | Các thành tựu Sưu Tầm đọc thẳng `PlayerProfile.HasItem` / `GetEquipped` / `GachaSpins` và `ShopCatalog`, nên **tính cả đồ đã có từ trước** |
| Lưu | PlayerPrefs qua `PlayerProfile`, tiền tố `coinpybara.ach.*`: số bậc đã nhận của từng thành tựu và các bộ đếm riêng (xu cao nhất, chuỗi ngày dài nhất, chuỗi hiện tại, ngày vào game gần nhất, cờ đã đạt của `c_fullset`). `ResetAll` xoá hết |
| Cộng Ngọc | `PlayerProfile.AddNgoc`, cộng ngay lúc bấm. Hiệu ứng bay chỉ để nhìn |
| Hiệu ứng Ngọc bay | Dùng lại thành phần Ngọc bay đã làm cho pop-up Nhiệm vụ (Phụ lục 29) |

---

## 3. Bố cục

Canvas 1920×1080. Toạ độ tính từ góc trên-trái màn hình, trừ khi ghi khác.

**Nền:**
- Ảnh nền như các màn phụ (Cửa hàng / Nhân vật / Kho đồ).
- Phủ thêm một lớp radial: tâm `(50%, 38%)`, bán kính `70% × 60%`, từ `rgba(255,240,190,0.18)` ra `rgba(14,28,58,0.55)` ở 75%. Tạo cảm giác "phòng trưng bày" có đèn chiếu giữa.

**Font:** Baloo 2 như các màn khác. Chữ tiêu đề trắng viền navy `#1E3A5F` dày 7 (`.ol`), chữ nút viền 5 (`.ols`).

### 3.1 Header (dùng cho cả hai chế độ xem)

Hàng ngang ở `(40, 28)`, cao 92, các phần cách nhau 28.

| Phần | Cỡ | Ghi chú |
|---|---|---|
| Nút quay lại | 92×92, bo 26, nền navy, viền 4, bóng đặc 7 | Mũi tên trái nét 3,4. Ở Tổng quan: về màn hình chính (đóng scene). Ở Chi tiết: về Tổng quan |
| Tiêu đề | Chữ 64 | "Thành tựu" ở Tổng quan, tên khu vực ở Chi tiết |
| Ô "Đã đạt" | 360×58, bo 29, nền navy | Chữ "Đã đạt" 24 + thanh 16 (vàng `#FFE680` → `#F2B92E`) + số "7/27" 28 màu `#FFD54A`. Đếm số thành tựu đã nhận ít nhất 1 bậc |
| (khoảng trống co giãn) | | |
| Ô Ngọc | 248×58, nền navy | Giống pop-up Nhiệm vụ: icon `Icon_Ngoc` 62 ở `(−4, −6)`, số 29 trắng. **Đích của hiệu ứng Ngọc bay** |

### 3.2 Tổng quan: 3 thẻ khu vực

Lưới 3 cột ở `(40, 160)`, 1840×880, cách nhau 60 (mỗi thẻ ≈573 rộng). Cả thẻ là một nút, bấm vào thì sang Chi tiết của khu đó.

**Màu theo khu vực** (dùng ở mọi chỗ ghi `c1/c2/c3/ink`):

| Khu | c1 (nhạt) | c2 (chính) | c3 (đậm) | ink (chữ) |
|---|---|---|---|---|
| Sưu Tầm | `#C4F5DF` | `#4FC896` | `#2F9C6C` | `#1E6B4A` |
| Dấu Chân | `#FFE36A` | `#FF9F2E` | `#C25E00` | `#A34E00` |
| Vinh Quang | `#D6C0FF` | `#8C5BEA` | `#6B44C2` | `#4A2A9A` |

**Một thẻ** (toạ độ tính từ góc thẻ):
- Khung: cao 880, bo 48, viền 5 `c3`, bóng đặc `0 10 0 c3` + bóng mờ `0 18 30` navy 35%. Nền dọc `c1` → `#FFFDF6` (38%) → `#F5EFE8`.
- **Đèn chiếu:** elip trắng mờ 520×420, tâm ngang, top −60, radial trắng 95% → trong suốt.
- **Huy hiệu khu vực:** ảnh `Emblem_*` 260×260, tâm ngang, top 40. Bóng đổ đặc `0 12 0 c3` và bóng mờ `0 18 18` navy 25%. Ảnh đã có viền tròn riêng, **không** vẽ thêm vòng tròn nền.
- **Dải băng tên:** `left 40, right 40, top 318`, cao 84, bo 22, nền dọc `c2` → `c3`, bóng đặc 6. Tên khu vực chữ 46 kiểu `.ol`.
- **Dòng phụ:** top 418, căn giữa, chữ 23 `#3B5675`.
  - Sưu Tầm: "Gom đủ nhân vật, xúc xắc và bộ thẻ"
  - Dấu Chân: "Những chặng đường bạn đã đi qua"
  - Vinh Quang: "Dấu ấn của bạn trên bảng Xếp hạng"
- **Vòng tiến độ:** 190×190, tâm ngang, top 480. Bán kính 80, nét 18, nền vòng `#E1E9F2`, phần đã đạt màu `c2`, đầu tròn, bắt đầu từ 12 giờ, chạy theo chiều kim đồng hồ.
  - Giữa vòng, **hai dòng**: dòng trên "3" (60, navy) liền với "/9" (36, `#5A7391`), **không xuống dòng**; dòng dưới "đã đạt" (22, `#5A7391`).
- **Huy chương gần đây:** top 700, tối đa 3 huy chương Ø64 cách nhau 14, căn giữa. Màu theo bậc (mục 4), icon trắng 34. Dưới đó ở top 786: "Huy chương gần đây", hoặc "Chưa có huy chương nào".
- **Pill "N chờ nhận"** ở góc trên-phải (right 22, top 22): cao 44, nền hồng `#FF8FA3` → `#E5485F`, viền 3 trắng, chữ 21 trắng, nhịp phóng 1 ↔ 1,06 chu kỳ 1,2 giây. **Ghép thành một chuỗi rồi mới gán vào Text**, có khoảng trắng giữa số và chữ. Chỉ hiện khi N > 0.
- **Pill khoá** (chỉ Vinh Quang) ở góc trên-trái: cao 44, nền navy 92%, viền 2 `#B58CFF`, icon ổ khoá + "Mở cùng chế độ Xếp hạng" 19.

### 3.3 Chi tiết một khu vực

**Thanh chọn khu vực bên trái:** cột ở `(40, 150)`, rộng 380. 3 ô cao 150, cách nhau 18, bo 32, lề ngang 22.
- Mỗi ô: ảnh huy hiệu 108 + cột chữ (tên 34, dưới là "3/9 đã đạt" 20 `#5A7391`).
- **Đang chọn:** nền `c1` → trắng, viền 5 `c3`, bóng đặc 7 `c3`, **dịch phải 10**, tên màu `ink`.
- **Không chọn:** nền trắng → `#F5EFE8`, viền 4 `#A9BCD0` 80%, bóng đặc 6 navy 25%, tên navy.
- Số đỏ Ø38 ở góc trên-phải (lệch −8, −10): số bậc chờ nhận của khu đó.

**Khung nội dung:** `(450, 150)`, 1430×890, bo 40, padding 20, panel kem như pop-up (trắng → `#FFF9EF` → `#F5EFE8`), viền 4 `#A9BCD0` 70%, bóng đặc 8.

**Băng đầu khu vực** (trong khung, ở `(20, 20)`): 1382×172, bo 30, nền chéo 135° `c2` → `c3`, bóng trong `0 −6 0` đen 12%. Lề ngang 22, các phần cách 22:
1. Ảnh huy hiệu 144, bóng đặc 6.
2. Cột chữ rộng 520: tên khu vực 50 `.ol`; dòng phụ 22 trắng; thanh 300×18 (nền trắng 35%, phần đạt trắng) + "3/9 đã đạt · 6/21 bậc" 22 trắng.
3. Khoảng trống co giãn.
4. **Bên phải, tuỳ khu:**
   - **Vinh Quang:** thang 6 khiên hạng (mục 3.4).
   - **Khu khác:** nút **NHẬN TẤT CẢ** 250×72, bo 26, nút `Green` (viền 4 `#2F9C6C`, bóng đặc 7), chữ 28. **Chỉ hiện khi có từ 2 thành tựu chờ nhận trở lên.**

**Lưới thành tựu:** trong khung ở `(20, 210)`, 1382×652, 3 cột cách 16, cuộn dọc. 9 thẻ vừa khít 3 hàng.

**Một thẻ thành tựu**, rộng ≈450, cao 208, bo 28 (toạ độ tính từ góc thẻ):

| Phần | Vị trí / cỡ | Ghi chú |
|---|---|---|
| Huy chương | `(22, 20)`, Ø116, viền 5 | Nền radial theo bậc (mục 4), bóng đặc 5. Bên trong cách 10 có vòng nét đứt 2 trắng 70%. Icon trắng 54, nét 2,2 |
| Hạt bậc | Dưới huy chương, top 146, căn giữa theo huy chương | Chỉ với thành tựu nhiều bậc: mỗi bậc một ô vuông 16 xoay 45°, bo 3. Đã nhận thì tô màu bậc, chưa nhận thì `#E1E9F2` viền `#B9C6D3` |
| Tên | `(152, 16)`, chữ 24 đậm, rộng ≈276 | Một dòng, dài thì "…" |
| Mô tả | `(152, 52)`, chữ 18, cao dòng 1,35, ô cao 50 | **Tối đa 2 dòng.** `{t}` thay bằng mốc của bậc đang làm. Đã đo cả 27 mô tả ở mọi mốc bằng font Baloo 2: đều vừa 2 dòng. Sửa mô tả thì đo lại |
| Thanh tiến độ | `(152, 110)`, cao 14 | Vàng `#FFD54A` → cam `#FF9F2E`. Đủ mốc hoặc xong hết thì xanh lá `#7EE0B5` → `#4FC896`. Bên phải là chữ "12/50" (18), xong hết thì "Xong" |
| Thưởng | `(152, 146)` | Icon Ngọc 34 + "+20" (22, `#6B44C2`) = thưởng của bậc kế tiếp. Ẩn khi đã xong hết |
| Góc dưới-phải | right 16, bottom 16–20 | Một trong: nút **NHẬN** 120×48 (`Green`, chữ 22, nhịp phóng 1 ↔ 1,06); pill **✓ HOÀN THÀNH** (cao 38, vàng `#FFE680` → `#F2B92E`, viền 2 `#B98500`); pill khoá (cao 36, navy 90%, ổ khoá + chữ khoá 16) |

**Kiểu thẻ:**

| Trạng thái | Nền và viền |
|---|---|
| Đang làm | Nền trắng, viền 2 `#DCE5EF`, bóng đặc 5 navy 10% |
| Chờ nhận | Nền `#F2FCF7` → trắng, viền 3 `#4FC896`, bóng đặc 5 xanh 30% |
| Xong hết các bậc | Nền `#FFF8DC` → trắng, viền 3 `#F2B92E`, bóng đặc 5 vàng 30%. Huy chương có quầng vàng mờ 18 |
| Bị khoá | Như "Đang làm", alpha 0,72 |

**Thứ tự thẻ:** giữ đúng thứ tự trong danh mục (mục 6), không sắp lại theo trạng thái.

**Thành tựu bí mật** (`j_secret`), khi chưa nhận bậc nào:
- Tên "Thành tựu bí mật".
- Mô tả "Cứ chơi tiếp, biết đâu một ngày bạn sẽ mở được nó…".
- Icon dấu hỏi, tiến độ "?", thanh rỗng, không hiện thưởng.
- Đạt rồi thì lộ tên và mô tả thật.

### 3.4 Thang hạng ở băng Vinh Quang

6 khiên xếp ngang, cách 10, căn đáy, lề phải 10. Mỗi khiên chiếm ô rộng 92: ảnh 84×84 (giữ tỉ lệ) và tên hạng 17 trắng ở dưới, cách 4.

| Trạng thái | Ảnh | Hiển thị |
|---|---|---|
| **Chưa đạt** | `Rank_*_Ghost` (chỉ có viền trắng, ruột trắng mờ) | Alpha 0,85, tên alpha 0,55 |
| **Đã đạt** | `Rank_*` (đầy đủ màu) | Bóng đặc 4 navy 25%, tên alpha 1 |
| **Hạng cao nhất đã đạt** | `Rank_*` | Như "Đã đạt", **phóng 1,12** và có quầng sáng vàng nhạt `rgba(255,240,170,0.95)` mờ 10 |

- Ảnh đầy đủ và ảnh viền của cùng một hạng có **cùng kích thước và cùng vị trí hình**, nên chỉ cần đổi sprite, không phải căn lại.
- Hiện Xếp hạng chưa có, nên trong game **tất cả 6 khiên ở dạng viền**. Khi làm Xếp hạng thì đọc hạng cao nhất từng đạt để tô.

### 3.5 Thông báo nhanh

Pill `(610, 132)`, 700 × tối thiểu 68, nền navy 95%, viền 3 `#FFD54A`, chữ 26 trắng giữa. Tự ẩn sau 2 giây. Dùng cho:
- "+20 Ngọc"
- "Nhận tất cả: +70 Ngọc"

---

## 4. Huy chương, bậc và nhận thưởng

Màu huy chương (radial từ 35%/30%: màu sáng → màu giữa ở 70%; viền màu đậm):

| Bậc | Sáng | Giữa | Viền |
|---|---|---|---|
| Chưa có | `#EEF2F7` | `#B9C6D3` | `#8FA4BC` |
| Đồng | `#F9D3AE` | `#D08A4E` | `#9C5A26` |
| Bạc | `#FFFFFF` | `#C3D0DC` | `#7F95AB` |
| Vàng | `#FFF0A8` | `#F2B92E` | `#A87A1C` |

**Huy chương hiện màu gì** theo số bậc đã **nhận** (không phải đã đạt):

| Số bậc của thành tựu | Nhận 1 bậc | Nhận 2 bậc | Nhận 3 bậc |
|---|---|---|---|
| 3 bậc | Đồng | Bạc | Vàng |
| 2 bậc | Bạc | Vàng | — |
| 1 bậc | Vàng | — | — |

Chưa nhận bậc nào: màu "Chưa có", ruột huy chương phủ thêm `rgba(143,164,188,0.25)`.

**Nhận thưởng:**
- **NHẬN** ở một thẻ nhận **một bậc**. Nếu đã vượt nhiều mốc một lúc, thẻ vẫn ở trạng thái chờ nhận cho bậc sau.
- **NHẬN TẤT CẢ** nhận mọi bậc đã đạt của mọi thành tựu trong khu đang xem.
- **Hiệu ứng Ngọc bay (bắt buộc):** mỗi lần nhận đều phát.
  - Nguồn là tâm nút NHẬN. Với NHẬN TẤT CẢ, mỗi thẻ phát một chùm từ nút NHẬN của thẻ đó, các chùm nối nhau cách 0,12 giây (thẻ đang nằm ngoài vùng cuộn thì bay từ tâm nút NHẬN TẤT CẢ).
  - Đích là icon trong ô Ngọc ở header.
  - Số viên, thời gian, đường bay, nảy icon, đếm số tăng dần và chữ "+N" như mục 6 của `HANDOFF_Coinpybara_NhiemVu.md`.

**Icon thành tựu:** path SVG 24×24, nét 2,2, đầu và góc tròn, nằm trong hàm `icons()` của mockup. Nhiều icon trùng bộ đã nướng cho Nhiệm vụ (play, gavel, dice, gem, trophy, book, capy). Nướng thêm các icon mới thành PNG trắng 128×128 có lề trong, như icon Nhiệm vụ: `cards`, `box`, `shirt`, `sparkle`, `crown`, `tree`, `coins`, `calendar`, `friends`, `secret`, `swords`, `shield`, `flame`, `cal2`.

---

## 5. Ảnh (đã chép sẵn vào project)

Thư mục `Assets/Sprites/UI/Achievements/`. Cả 15 ảnh là PNG nền trong suốt, vuông, cạnh ~450–500 px.

| File | Dùng ở |
|---|---|
| `Emblem_SuuTam.png` | Huy hiệu Sưu Tầm (rương báu) |
| `Emblem_DauChan.png` | Huy hiệu Dấu Chân (dấu chân) |
| `Emblem_VinhQuang.png` | Huy hiệu Vinh Quang (vương miện + nguyệt quế) |
| `Rank_Dong.png` / `Rank_Dong_Ghost.png` | Khiên Đồng |
| `Rank_Bac.png` / `Rank_Bac_Ghost.png` | Khiên Bạc (có ruy băng) |
| `Rank_Vang.png` / `Rank_Vang_Ghost.png` | Khiên Vàng (cánh nhỏ) |
| `Rank_BachKim.png` / `Rank_BachKim_Ghost.png` | Khiên Bạch Kim (cánh + đá xanh ngọc) |
| `Rank_KimCuong.png` / `Rank_KimCuong_Ghost.png` | Khiên Kim Cương (cánh pha lê) |
| `Rank_CaoThu.png` / `Rank_CaoThu_Ghost.png` | Khiên Cao Thủ (vương miện, cánh vàng) |

- Import: Sprite (2D and UI), tắt mipmap, nén chất lượng cao, giữ alpha. Có thể đặt trong builder giống các ảnh `FigmaSkin` / `ShopSkin`.
- Ảnh gốc 1024×1024 nằm trong Figma, trang "Coinpybara Achievement Assets" (file `sISSPCzqzj7EnsoukcGmJp`), nếu cần xuất lại nét hơn.
- **Ảnh huy hiệu và khiên cũng nên dùng lại khi làm Xếp hạng** (nút Xếp hạng, màn kết quả mùa, v.v.).

---

## 6. Nội dung thành tựu

Ghi chung:
- "Ván" chỉ tính **chế độ Thường**, không tính Hướng dẫn. Mọi bộ đếm **chỉ tính người chơi (ghế 0)**, như Nhiệm vụ.
- `t` = mốc từng bậc, `r` = Ngọc từng bậc.
- "Tính cả cũ" = đọc trạng thái hiện tại nên người chơi cũ có tiến độ ngay.
- **Dùng đúng tên và mô tả dưới đây** (user đã chốt, tránh chữ "Hồ").

### 6.1 Sưu Tầm (tổng 500 Ngọc)

| id | Icon | Tên | Mô tả | t | r | Đếm |
|---|---|---|---|---|---|---|
| c_chars | capy | Bạn Của Mọi Nhà | Sở hữu {t} nhân vật | 3 / 5 / 6 | 10 / 20 / 40 | Số nhân vật đã có, gồm mặc định. Tính cả cũ |
| c_dice | dice | Tay Xúc Xắc | Sở hữu {t} mẫu xúc xắc | 3 / 5 / 6 | 10 / 20 / 40 | Số xúc xắc đã có. Tính cả cũ |
| c_backs | cards | Mặt Sau Cũng Đẹp | Sở hữu {t} bộ lưng thẻ | 2 / 3 | 10 / 30 | Số lưng thẻ đã có. Tính cả cũ |
| c_faces | book | Bộ Bài Của Riêng Tôi | Sở hữu một bộ mặt thẻ ngoài bộ gốc | 1 | 30 | Có mặt thẻ không phải "Capy Nguyên Bản". Tính cả cũ |
| c_items | box | Kho Đồ Đầy Ắp | Sở hữu tổng cộng {t} vật phẩm | 10 / 15 / 20 | 10 / 20 / 40 | Tổng món đã có ở mọi loại, gồm mặc định. Tính cả cũ |
| c_fullset | shirt | Diện Từ Đầu Tới Chân | Cùng lúc dùng nhân vật, xúc xắc, lưng và mặt thẻ không mặc định | 1 | 30 | Kiểm tra mỗi lần trang bị và khi mở màn. Đạt một lần là giữ |
| c_bee | sparkle | Ong Vàng Ghé Thăm | Sở hữu Bumblebara | 1 | 50 | `HasItem("char_bumblebara")`. Tính cả cũ |
| c_legend | crown | Kho Báu Huyền Thoại | Sở hữu {t} vật phẩm Huyền Thoại | 1 / 3 | 20 / 50 | Số món `ShopRarity.Legendary` đã có. Tính cả cũ |
| c_tree | tree | Người Rung Cây | Rung Cây {t} lần | 10 / 50 / 100 | 10 / 20 / 40 | `PlayerProfile.GachaSpins`. Tính cả cũ |

Số món tối đa của mỗi loại lấy từ `ShopCatalog`. **Kiểm tra lại các mốc cao nhất** (6 nhân vật, 6 xúc xắc, 3 lưng, 20 vật phẩm) với danh mục thật. Nếu lệch thì sửa mốc cho khớp tổng số món, và ghi lại trong walkthrough.

### 6.2 Dấu Chân (tổng 530 Ngọc)

| id | Icon | Tên | Mô tả | t | r | Đếm |
|---|---|---|---|---|---|---|
| j_grad | book | Capy Tốt Nghiệp | Hoàn thành 10 màn Hướng dẫn | 10 | 30 | `IsLevelCompleted(1..10)`. Tính cả cũ |
| j_games | play | Capy Chăm Chỉ | Chơi {t} ván | 10 / 50 / 200 | 10 / 20 / 40 | Tích luỹ `NormalGamePlayed` |
| j_bids | gavel | Vua Đấu Giá | Thắng {t} lượt đấu giá | 20 / 100 / 500 | 10 / 20 / 40 | Tích luỹ `AuctionWon` |
| j_relics | gem | Thợ Săn Bảo Vật | Nhận {t} bảo vật | 50 / 200 / 1000 | 10 / 20 / 40 | Tích luỹ `RelicGained` |
| j_wins | trophy | Capy May Mắn | Về nhất {t} ván | 5 / 25 / 100 | 10 / 20 / 40 | Tích luỹ `NormalGameWon` |
| j_rich | coins | Túi Xu Căng Phồng | Giữ {t} xu cùng lúc trong một ván | 30 | 30 | **Stat mới** `CoinsHeldMax`: mỗi lần xu của ghế 0 đổi, báo số xu hiện có. Lưu **giá trị lớn nhất**, không cộng dồn |
| j_streak | calendar | Ngày Nào Cũng Ghé | Vào game {t} ngày liên tiếp | 7 / 30 | 20 / 50 | **Mới:** mỗi lần vào màn hình chính, theo `ShopClock.Today`: hôm qua đã vào thì chuỗi +1, cách hơn 1 ngày thì về 1, cùng ngày thì giữ. Tiến độ = **chuỗi dài nhất từng có** |
| j_friends | friends | Bạn Bè Khắp Nơi | Kết bạn với {t} người | 1 / 5 / 10 | 10 / 20 / 40 | **Khoá**, chữ khoá "Cần chơi trực tuyến". Chưa đếm |
| j_secret | secret | Ra Tù Làm Vua | Về nhất một ván mà bạn từng phải đi tù | 1 | 50 | **Bí mật** (mục 3.3). **Mới:** `QuestGameTracker` ghi cờ "ghế 0 từng vào tù trong ván này" (lúc `IsInJail` bật), về nhất mà cờ bật thì +1 |

Các bộ đếm tích luỹ dùng chung với Nhiệm vụ đã bắt đầu từ bản cập nhật Nhiệm vụ, nên không cần chuyển dữ liệu cũ.

### 6.3 Vinh Quang (tổng 430 Ngọc), **cả khu đang khoá**

Mọi dòng có chữ khoá "Mở cùng Xếp hạng", không đếm, không nhận được. Khai báo đủ trong danh mục để sau này chỉ cần nối bộ đếm.

| id | Icon | Tên | Mô tả | t | r |
|---|---|---|---|---|---|
| r_first | swords | Ra Trận | Chơi ván Xếp hạng đầu tiên | 1 | 20 |
| r_silver | shield | Lên Bạc | Lần đầu đạt hạng Bạc | 1 | 20 |
| r_gold | shield | Ánh Vàng | Lần đầu đạt hạng Vàng | 1 | 30 |
| r_plat | shield | Bạch Kim Lấp Lánh | Lần đầu đạt hạng Bạch Kim | 1 | 40 |
| r_dia | gem | Kim Cương Bất Hoại | Lần đầu đạt hạng Kim Cương | 1 | 50 |
| r_master | crown | Đỉnh Cao Capy | Lần đầu đạt hạng Cao Thủ | 1 | 100 |
| r_keep | flame | Giữ Vững Phong Độ | Kết thúc {t} mùa liên tiếp ở hạng Vàng trở lên | 3 | 50 |
| r_seasons | cal2 | Bền Bỉ Như Capy | Tham gia {t} mùa Xếp hạng | 3 / 10 | 20 / 50 |
| r_top | trophy | Bất Bại Ba Ván | Về nhất {t} ván Xếp hạng liên tiếp | 3 | 50 |

**Thang hạng đề xuất:** Đồng → Bạc → Vàng → Bạch Kim → Kim Cương → Cao Thủ. (`ShopCatalog` đã có Capy Vịt thưởng "Hạng Vàng" và xúc xắc Hoàng Kim thưởng "Hạng Kim Cương"; thành tựu không đụng tới hai món này.)

### 6.4 Tổng thưởng

Tổng **1460 Ngọc** suốt đời: Sưu Tầm 500 + Dấu Chân 530 + Vinh Quang 430 (đang khoá). Hiện nhận được tối đa 1030 Ngọc, trừ phần Kết bạn (70) chưa mở thì còn 960.

---

## 7. Màn hình chính

- Bỏ nút Thành tựu (`AchievementButton`) khỏi `comingSoonButtons`. Bấm vào thì mở scene Thành tựu additive. Đóng thì quay lại màn chính như Nhân vật / Kho đồ.
- **Số đỏ trên nút Thành tựu** = tổng số **bậc** đang chờ nhận (không tính dòng bị khoá). Bằng 0 thì ẩn.
- Làm mới số này cùng lúc với số đỏ của Nhiệm vụ: khi vào màn chính và khi đóng các màn / pop-up phụ.
- Mỗi lần vào màn chính thì cập nhật chuỗi ngày (`j_streak`).

---

## 8. Chỗ tự quyết / chưa chốt (ghi vào walkthrough)

1. **Mức thưởng Ngọc** (10 / 20 / 40 cho thành tựu 3 bậc). Cộng thêm Nhiệm vụ thì Ngọc miễn phí khá nhiều. Muốn chỉnh chỉ cần sửa `AchievementCatalog.asset`.
2. **Tên 6 hạng** là đề xuất, vì chế độ Xếp hạng chưa có.
3. **`c_items` có tính đồ mặc định.** Nếu thấy dễ quá thì đổi sang chỉ đồ không mặc định và hạ mốc.
4. **`j_rich` mốc 30 xu** là ước lượng. Kiểm tra với xu ban đầu và mức xu thường gặp trong ván, quá dễ thì nâng.

---

## 9. File dự kiến

| File | Việc |
|---|---|
| `Scripts/Achievements/AchievementCatalog`, `AchievementTypes` | Dữ liệu (khu vực, thành tựu, thang hạng) |
| `Scripts/Achievements/AchievementService` | Tính tiến độ, lưu bậc đã nhận, nhận thưởng, số đỏ, chuỗi ngày |
| `Scripts/Achievements/AchievementScene`, `AchievementScreen`, `AchievementCard`, `AreaCard` | Giao diện |
| `Scripts/Quests/QuestTypes`, `QuestService`, `QuestGameTracker` | Thêm stat `CoinsHeldMax`, `JailWinner`; mở hàm đọc bộ đếm tích luỹ |
| `Scripts/Tutorial/PlayerProfile` | Khoá lưu mới, xoá trong `ResetAll` |
| `Scripts/Menu/MainMenuController`, `Editor/MainMenuBuilder` | Nút Thành tựu, số đỏ |
| `Editor/AchievementBuilder`, `SceneOrder`, `SceneRebuild` | Dựng scene `Achievements.unity` |
| `Editor/ShopSkin` / `FigmaSkin` | Nướng 14 icon mới, đặt import cho 15 ảnh |
| Thành phần Ngọc bay của Nhiệm vụ | Dùng lại, cho phép đặt nguồn / đích từ màn Thành tựu |

---

## 10. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Chuỗi có số ghép với chữ ("3 chờ nhận", "3/9 đã đạt") thì **ghép thành một chuỗi rồi gán vào Text**, và tắt xuống dòng cho các nhãn ngắn.
- Làm xong thì thêm phụ lục mới vào `Docs/walkthrough.md`, đánh số tiếp sau phụ lục cuối, ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - các chỗ gọi `QuestEvents.Report` mới (tên file, tên hàm);
  - các mốc đã sửa cho khớp `ShopCatalog` (nếu có);
  - chỗ tự quyết ở mục 8;
  - "chưa chạy thử trong Unity" nếu chưa chạy.
