# Bàn giao — Coinpybara: Xung khắc & Cộng hưởng của bảo vật (05/12/2026)

> **Bản chính thức**, thay bản tạm ngày 29/11/2026. Người dùng đã duyệt mockup ngày 05/12/2026.
>
> - Cách làm việc với người dùng: mục 1 của `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md`.
> - Mockup: `Docs/xung-khac-mockup/` (bản gốc trên canvas: https://claude.ai/artifact/FzjSLxrbbLGjrV2QuRpLjU). Xem mục 7.
> - **Các board tĩnh (01–05, 09–11) là bản chuẩn**: người dùng đã sửa tay trên đó. `Main.dc.html` là bản chạy thử bằng script, đã đồng bộ với các board tĩnh ngày 05/12. Nếu hai bên lệch nhau, **theo board tĩnh**.
> - Toạ độ trong mockup tính trên khung **2145×965** (ảnh chụp điện thoại 20:9). Với Canvas 1920×1080, `matchWidthOrHeight = 0.5`, khung này gần đúng 1 đơn vị Canvas = 1 px, nên số đo đọc thẳng thành đơn vị Canvas được.
> - Điều kiện cũ "làm sau `HANDOFF_Coinpybara_LuatChayMayChu.md`" **đã xong**: luật chạy ở máy chủ, `Server/worker/src/rules/`. Luật mới chỉ viết ở bản TS.

---

## 1. Luật (đã chốt)

- Đầu ván, mỗi người có **3 cặp**: chia 6 bảo vật (số 1–6) thành 3 cặp không trùng, rồi random cặp nào là loại nào:
  - **Cộng hưởng**: nhận **+3 xu** từ ngân hàng.
  - **Xung khắc – mất xu**: mất **3 xu** (không đủ thì trừ về 0, dùng `drain`).
  - **Xung khắc – đi tù**: **đi tù vòng sau** (`sendToJail`; đã có án vòng sau thì không cộng thêm).
- Random riêng từng người, mỗi ván khác nhau (15 cách chia × 3 cách chọn cặp dương = 45 khả năng). **Cả bàn thấy cặp của nhau.**
- Số xu 3/3 là con số người dùng đang dùng, chưa phản đối. Để trong cấu hình để chỉnh sau.
- **Kích hoạt** ngay khi nhận món thứ hai của cặp. Mất một món rồi gom lại đủ thì kích hoạt **lần nữa**, cả Cộng hưởng. Không ai tự bỏ bảo vật được nên không cày được.
- **Giao diện không phân biệt lần đầu với lần lặp**: cùng một bảng, cùng một câu bảng tin.
- Mất bảo vật thì không có hiệu ứng gì, cặp chỉ "vỡ".
- Đang ở tù thì không nhận được bảo vật nên không kích hoạt, nhưng vẫn có thể bị phá hoặc cướp bảo vật.
- Bảo vật có sẵn đầu ván (`startRelics`, chỉ ở Hướng dẫn) **không** kích hoạt. **Màn Hướng dẫn tắt cơ chế này.**
- Bảo vật thứ 6 luôn hoàn thành một cặp. Hiệu ứng vẫn chạy, còn thắng thì xét cuối lượt nên không ảnh hưởng.

---

## 2. Máy chủ (`Server/worker/src/`)

- **Random cặp:** dùng luồng ngẫu nhiên riêng tách từ hạt giống ván (`rules/rng.ts`, kiểu `derive(seed, <hằng mới>)` như `drawNumbers` / bot), để không làm lệch thứ tự xáo bài và xúc xắc. Cặp gắn với **ghế**, không theo thứ tự lượt.
- **`MatchConfig`:** thêm cờ bật/tắt (Hướng dẫn tắt), số xu Cộng hưởng và số xu Xung khắc.
- **`PlayerState`** (`rules/matchState.ts`): giữ 3 cặp.
- **Kiểm "vừa đủ cặp"** gọi trong `addRelic` (`rules/matchEngine.ts`, khoảng dòng 411). Phủ mọi đường nhận bảo vật:
  - tung tìm bảo vật (`relicRolls`);
  - Máy gắp;
  - Cướp kho bạc (người cướp nhận);
  - minigame có lượt tìm bảo vật.
- **Sự kiện mới** (`rules/matchEvents.ts`, tên do agent đặt):
  - Đầu ván: cặp của mọi ghế.
  - Kích hoạt: ghế, loại cặp, 2 số, **số xu thực sự cộng hoặc trừ**.
  - Phát **ngay sau** `RelicChanged` / `RelicRollResult` của món vừa đủ cặp, rồi mới tới `CoinsChanged` / `StatusChanged`. Không cần trường "lần lặp lại".
- **Bot** (`rules/botBrain.ts`): logic chọn, không phải giao diện.
  - Máy gắp: ưu tiên số hoàn thành Cộng hưởng, tránh số hoàn thành Xung khắc.
  - Huỷ giao dịch: ưu tiên phá món thuộc cặp Xung khắc đã đủ của đối thủ, tránh món thuộc Cộng hưởng đã đủ.
  - Chọn đối thủ (Phá két, Cướp kho bạc): giữ như cũ.
- **Nhịp** (`game/pacing.ts`):
  - Kích hoạt của **chính người chơi**: chờ khoảng **2,4 s** cho bảng kích hoạt (mục 3.5).
  - Kích hoạt của đối thủ: chỉ cần khoảng **1,2 s** cho chip nảy.
  - Màn công bố cặp: xem mục 6, câu 2.
- **`RULES_VERSION`** (`game/version.ts`, đang là 2) phải tăng lên **3**. Sinh lại ván mẫu và test theo `Server/README.md`, mục "Sửa luật thì làm gì".

---

## 3. Unity — giao diện

### 3.1 Màu, icon, font

| Loại cặp | Màu chính | Màu đậm | Chữ sáng trên nền navy | Ký hiệu |
|---|---|---|---|---|
| Cộng hưởng | `#2E9E57` | `#1F7A40` | `#8BE8AE` | `+3` |
| Xung khắc – mất xu | `#D93A55` | `#A8243C` | `#FF9FB0` | `−3` |
| Xung khắc – đi tù | `#7B55C9` | `#533694` | `#CDB8FF` | icon cửa ngục |

- Ba loại khác nhau cả ở màu lẫn ký hiệu, nên người khó phân biệt màu vẫn đọc được.
- **Icon tù là hình vector mới.** Không dùng `Icon_Jail.png` (ảnh cửa đá), vì ở cỡ 22–30 px ảnh đó nhoè. Vẽ trên viewBox 24×24, nét tròn đầu tròn góc, màu trắng trên nền tròn tím (hoặc tím đậm trên nền trắng):
  ```text
  cửa vòm : M5 20V10.5a7 7 0 0 1 14 0V20   (nét 2.8)
  2 song  : M9.6 4.4V20 M14.4 4.4V20         (nét 2.6)
  bậu cửa : M3 20.6h18                       (nét 2.8)
  ```
  Xuất thành sprite trắng 128 px (ví dụ `Icon_TuCap.png`) rồi tô màu bằng `Image.color` khi cần.
- Font Baloo 2. Navy `#1E3A5F` / `#24477A`, viền xanh `#6EC6FF`, cam `#FF9F2E`, đúng phong cách sẵn có.

### 3.2 Dải 3 cặp cạnh khung người chơi (thường trực) — board 02

- **Vị trí:** cột dọc **sát cạnh phía trong màn hình** của khung người chơi, cách khung **10**, mép trên và mép dưới **trùng khung**. Khung 356×125, lề 26:
  - Khung trái: dải ở x = 26 + 356 + 10 = **392**.
  - Khung phải: dải ở x = màn − 26 − 356 − 10 − 112.
- **Không đặt** phía trên hoặc dưới khung. Chỗ đó là của nhãn trạng thái (`SẼ ĐI TÙ VÒNG SAU`, `+1 xu (3 vòng)`…, cao 42, cách khung 8).
- **Ping đã nằm trong khung**, cạnh số xu (`OnlineMatchHud`), nên bên cạnh khung còn trống cho dải.
- **Kích thước:** dải **112×125**, gồm 3 chip **112×38** chia đều theo chiều dọc (space-between). Thứ tự từ trên xuống: Cộng hưởng, Xung khắc mất xu, Xung khắc đi tù.
- **Chip:** viền 3, bo 19, lề trong trái 1 / phải 2.
  - Bên trái là vòng icon **30** (nền màu cặp, chữ `+3`/`−3` cỡ 16, hoặc icon tù 18).
  - **Hai ô số 28 (chữ 18) dồn sát mép phải**, cách nhau 3, để tách hẳn khỏi icon.
- **Trạng thái ô số:**
  - Chưa có: nền `#EEF1F5`, viền đứt `#8E9BAD`, chữ `#5D6A7D`.
  - Đã có: tô màu cặp, chữ trắng.
- **Đủ cặp:** cả chip chuyển nền gradient (màu chính → màu đậm), viền trắng, phát sáng `0 0 16px 3px` màu cặp 60%. Ô số thành nền trắng chữ màu đậm, vòng icon nền trắng 22%.
- **Cảnh báo, chỉ trên dải của mình:** cặp Xung khắc đã có 1 món thì ô số còn thiếu có viền đứt màu cặp và vòng đỏ lan ra nhấp nháy (1,2 s, lặp).
- **Chạm cả dải** thì mở bảng chi tiết (3.4).

### 3.3 Công bố cặp đầu ván — board 01

- **Khi nào:** ngay sau khi pop-up Bốc thẻ chọn lượt đóng, trước lượt đầu. Màn Hướng dẫn thì không có.
- **Bố cục:**
  - Phủ tối toàn màn `rgba(10,20,46,0.74)`.
  - Tiêu đề **`CẶP BẢO VẬT`**: 70, viền chữ 7 `#1E3A5F`.
  - Dòng phụ **`Kích hoạt khi gom đủ 1 cặp bất kỳ`**: 28.
- **Bảng:** cột tên 380, ba cột cặp 340, khoảng cách 14.
  - **Hàng nhãn** cao 58, chữ 24, viền trắng 3 (box-sizing border-box, tức viền tính trong 340): `CỘNG HƯỞNG · +3 xu` (xanh), `XUNG KHẮC · −3 xu` (đỏ), `[icon tù] XUNG KHẮC · Đi tù 1 vòng` (tím).
  - **Mỗi người một hàng** cao 88: avatar 64, tên 32, 3 ô cặp gồm 2 số tròn 60 (chữ 36, viền 5 màu cặp) nối bằng dấu `+`.
  - **Hàng của mình nằm đầu**, nền `rgba(255,159,46,.24)`, viền `#FF9F2E`, nhãn `BẠN`.
- **Đóng:** dòng **`Chạm vào màn hình để đóng`** (28, trắng, **đứng yên, không nhấp nháy**), cách bảng 34. **Chạm bất kỳ đâu là đóng.**
- **Không** có thanh thời gian, **không** có nút ĐÃ NHỚ, **không** tự đóng sau 8 s.
- Bảng phải nằm giữa màn hình. Hàng nhãn và các ô thẳng cột đến từng px (đã đo trên mockup).

### 3.4 Bảng chi tiết khi chạm dải — board 03

- **Bảng:** rộng **580**, nền gradient `#24477A → #1E3A5F`, viền 4 `#6EC6FF`, bo 26, lề trong 16/18.
- **Vị trí:** mép ngoài trùng mép ngoài khung người chơi.
  - Khung dưới: đáy bảng cách đỉnh khung **60** (chừa chỗ nhãn trạng thái 42 + 8, thêm 10).
  - Khung trên: đỉnh bảng cách đáy khung **60**.
  - Bảng phía phải có thể che Nhật ký trong lúc mở. Chấp nhận được.
- **Đầu bảng:** avatar 52 + `Cặp bảo vật của <tên>` (thêm ` (Bạn)` nếu là mình), chữ 28; nút đóng tròn 46.
- **3 dòng, mỗi dòng là một nút:**
  - Icon 44, tiêu đề màu sáng 22 (`CỘNG HƯỞNG · +3 xu`…), 2 ô số.
  - Trạng thái 20 `#DCE6F2`, **chỉ một trong ba**: `Đã kích hoạt`, `Thiếu #n`, `Chưa có`.
  - **Không** có đoạn giải thích ở chân bảng.
- **Số trên khay 3D** (khi bảng mở): 6 ô số **46×46**, bo 12, viền 4 màu cặp; số đã có thì tô đặc.
  - Đặt lệch khỏi tâm ô khay về phía trong sân (khung 965): khay dưới (0, −62), trái (+58, 0), trên (0, +54), phải (−58, 0).
  - Bám vị trí **chiếu từ `relicCells[i]`** như `TraySelectView`, không đặt cứng.
  - Chạm một dòng: 2 ô của cặp đó phóng 1,22 và sáng vàng, các ô khác mờ 55%.

### 3.5 Khoảnh khắc kích hoạt — board 04, 05

**Chỉ khi chính người chơi kích hoạt:**
- **Khung:** phủ tối `rgba(10,20,46,.42)`. Bảng **880** giữa ngang, đỉnh ở y 228 (khung 965), lề trong **30/40/30**, bo 40, viền trắng 6, nền gradient màu cặp, toả sáng `0 0 80px 20px` màu cặp.
- **Nội dung, từ trên xuống:**
  1. Tiêu đề **`XUNG KHẮC!`** / **`CỘNG HƯỞNG!`**: cỡ **80, line-height 1.3**, viền chữ 8 màu đậm. Hai số trên được đặt để dấu (Ắ, Ộ, Ở) không chạm mép khung, **giữ nguyên**.
  2. Hai số tròn 112 (chữ 66, viền 7 màu đậm), ở giữa là tia sét (Xung khắc) hoặc 2 vòng nối nhau (Cộng hưởng), cỡ 70.
  3. Viên hiệu ứng nền trắng cao 76, chữ 46 màu đậm: `+3 XU` / **`−3 XU` (luôn ghi mức phạt, kể cả khi không đủ xu)** / `[icon tù] ĐI TÙ VÒNG SAU`.
- **Không** có dòng "<tên> gom đủ #… + #…".
- Chip tương ứng trên dải nảy 4 nhịp (phóng 1,12, 0,5 s).
- Khoảng **2,4 s** sau thì đóng bảng và áp hiệu ứng: xu chạy số, chữ bay **ghi số thực trừ** (ví dụ `−2`), hoặc hiện nhãn `SẼ ĐI TÙ VÒNG SAU`. Chạm để đóng sớm (tuỳ chọn).

**Đối thủ kích hoạt: không có bảng giữa sân.**
- Chỉ chip của cặp đó trên dải cạnh khung đối thủ nảy 4 nhịp.
- Khoảng 1,2 s sau áp hiệu ứng ở khung của họ (xu chạy số và chữ bay, hoặc nhãn tù), cùng một dòng bảng tin.

### 3.6 Bảng tin (và Nhật ký)

```text
[XUNG KHẮC] Bé Thử gom đủ #1 + #3 → mất 3 xu!
[XUNG KHẮC] Bé Thử gom đủ #1 + #3 → mất 2 xu (hết sạch)!
[XUNG KHẮC] Bé Thử gom đủ #4 + #6 → đi tù vòng sau!
[CỘNG HƯỞNG] Khôi gom đủ #1 + #6 → nhận 3 xu!
```

- Lần lặp lại dùng **đúng câu này**.
- Màu nhãn: Xung khắc `#FF9FB0`, Cộng hưởng `#8BE8AE`.
- Bảng tin ghi số xu **thực** bị trừ. Bảng to (3.5) thì luôn ghi `−3 XU`.

### 3.7 Bảng đấu giá và dải tin tự co theo bề ngang màn

Dải cặp chiếm thêm chỗ cạnh khung. Ở màn hẹp (16:9, iPad, 4:3), bảng đấu giá rộng 900 sẽ chạm dải (đã kiểm trên ảnh chụp iPad Air thật).

- **Phần trống ở giữa:** `FIT = canvasWidth − 2 × (26 + 356 + 10 + 112 + 10)`.
- **Bề rộng bảng** (`TabletopUIManager.LayoutAuctionBar`): lượt bạn và không đủ xu dùng `min(900, FIT)`, lượt người khác dùng **`min(680, FIT)`** (ở 4:3, FIT ≈ 634).
- Tính lại khi đổi cỡ màn (`OnRectTransformDimensionsChange`).

| Màn | Bề ngang Canvas | FIT | Bảng lượt bạn |
|---|---|---|---|
| Điện thoại 20:9 | ~2145 | 1117 | 900 |
| 16:9 | 1920 | 892 | 892 |
| iPad Air | ~1727 | 699 | 699 |
| 4:3 | ~1662 | 634 | 634 |

- **Bố cục bên trong** (x, y tính từ góc trên-trái của bảng, như `PlaceTopLeft`):
  - **W ≥ 900:** giữ đúng như hiện tại. Chữ lượt (22, 6, 330, 44); ô giá (360, 6, 520, 44); thanh kéo (26, 54, 714, 44); số (750, 54, 124, 44); Đặt giá (158, 104, 280, 72); Bỏ cuộc (462, 104, 280, 72).
  - **W < 900:**
    - Chữ lượt rộng 230. Ô giá x = 258, rộng W − 278, chữ 21 (hai phần trong ô chia theo tỉ lệ 190 / 304).
    - Thanh kéo rộng W − 186. Số ở x = W − 150.
    - Hai nút luôn ở giữa: Đặt giá x = W/2 − 292, Bỏ cuộc x = W/2 + 12.
  - **Không đủ xu:** Bỏ cuộc (W/2 − 120, 60, 240, 72).
- **Dải tin `EventFeed`** (1120 × 130, cách mép trên 10): mỗi viên tin giới hạn bề ngang tối đa **FIT** để không đè dải cặp hai góc trên. Ở 16:9 và iPad, 1120 đang đè.

### 3.8 Thứ tự ô khay

Theo `ArenaBuilder` (`Cell_1…6` xếp theo trục x cục bộ, trạm xoay theo ghế), thứ tự trên màn hình:

| Khay | Ô 1 → 6 |
|---|---|
| Dưới | trái → phải |
| Trái | trên → dưới |
| Trên | **phải → trái** |
| Phải | **dưới → trên** |

Mockup đã vẽ theo thứ tự này. **Kiểm lại trong Unity** (bật số trên khay ở 3.4 là thấy ngay).

---

## 4. Đã bỏ — không làm

- Gợi ý cặp khi chọn bảo vật ở **Máy gắp** và **Huỷ giao dịch** (huy hiệu trên ô số, chú thích). Người dùng đã xoá 2 màn này. Logic bot ở mục 2 vẫn giữ.
- Bảng kích hoạt giữa sân cho đối thủ (thay bằng chip nảy, 3.5).
- Câu riêng cho lần kích hoạt lặp lại.
- Thanh thời gian 8 s và nút ĐÃ NHỚ ở màn công bố.
- Phương án "ô màu số 1–6 trên khay" thay cho dải HUD.
- Phương án bỏ sân vuông.

---

## 5. Kiểm khi làm xong

- Dải cặp không đè nhãn trạng thái, Nhật ký hay bảng đấu giá ở **20:9, 16:9, iPad (Simulator iPad Air) và 4:3**.
- Màn công bố: hàng nhãn và các ô thẳng cột, chữ nhãn đi tù không xuống dòng.
- Chữ `XUNG KHẮC!` / `CỘNG HƯỞNG!` không tràn dấu ra ngoài khung (chạy bằng font Baloo 2 thật).
- Icon tù cỡ 30 trên điện thoại thật vẫn nhận ra.
- Đối thủ kích hoạt: không có bảng, chỉ chip nảy.
- Ván Hướng dẫn: không có gì của cơ chế này.

---

## 6. Còn mở — hỏi người dùng khi tới

1. **Số xu** 3/3: xác nhận sau khi chơi thử.
2. **Online, màn công bố cặp:** mỗi người tự chạm để đóng phía mình. Câu hỏi là ván (lượt đầu) có chờ không.
   - Đề xuất: máy chủ **không chờ**, màn công bố chỉ là lớp phủ phía máy người chơi.
   - Nếu người dùng muốn chờ thì đặt mức tối đa (ví dụ 8 s) trong `pacing.ts`.
3. **Cảnh báo nhấp nháy** chỉ trên dải của mình (đang làm thế), hay cả dải đối thủ.
4. **Câu bảng tin** khi án tù không cộng dồn. Đề xuất: `[XUNG KHẮC] … → đã có án tù vòng sau, không cộng thêm.`
5. Có giới thiệu cơ chế trong một màn Hướng dẫn không, màn nào.
6. Bot có nhắm mục tiêu theo cặp khi Phá két / Cướp kho bạc không.

---

## 7. Mockup trong `Docs/xung-khac-mockup/`

| File | Nội dung |
|---|---|
| `B01_CongBoCap` | Công bố cặp đầu ván (**chuẩn**, đã sửa tay) |
| `B02_BanChoi` | Bàn chơi thường trực với dải cặp. Thanh "Mô phỏng" ở trên **chỉ có trong mockup** |
| `B03_XemChiTiet` | Bảng chi tiết + số trên khay |
| `B04_XungKhac_MatXu`, `B05_XungKhac_DiTu` | Bảng kích hoạt của chính mình |
| `B09_DauGia`, `B10_DauGia_LuotMay`, `B11_DauGia_ThieuXu` | 3 kiểu bảng đấu giá ở 20:9 (900 / 680 / 900) |
| `B12_16x9_Bang900`, `B13_16x9_Bang760` | Minh hoạ bảng tự co trên ảnh chụp thật 16:9 (892) và iPad Air (699) |
| `Main.dc.html` | Bản chạy thử bằng script. Prop `screen`: `play`, `intro`, `board`, `detail`, `trig_coin`, `trig_jail`, `opp_plus` (đối thủ kích hoạt), `bid_bot`, `bid_you`, `bid_cant` |
| `canvas.json` | Vị trí board, ghi chú, đường gióng (lưới 10/50 px và vùng khung người chơi) |

- **Chạy thử trên canvas:** bấm Play ở board 01. Các board tĩnh nối với nhau bằng liên kết: 01 → 02 → 03 / 04 / 05 / 10 → 09 → …
- **Ảnh nền và ảnh mặt** nằm trên canvas (`/_blob/...`), không có trong thư mục.
  - Nền 20:9: `Coinpybara_ChupManHinh/test_29-11_02-11/057_ONLINE4_DangChoi.png`.
  - Nền 16:9 và iPad: ảnh chụp ngày 05/12.
- Thư mục `_bo_cu/` chứa board 06–08 của bản 29/11 (Cộng hưởng lần 2, Máy gắp, Huỷ giao dịch). **Đã bỏ, không làm theo.**
