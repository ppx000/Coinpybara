# Bàn giao (BẢN TẠM) — Coinpybara: Xung khắc & Cộng hưởng của bảo vật (29/11/2026)

> **Bản tạm.** Người dùng sẽ sửa tiếp mockup và luật vào ngày mai. **Chưa code theo tài liệu này** khi người dùng chưa xác nhận bản chính thức.
>
> - Cách làm việc với người dùng: mục 1 của `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md`.
> - Mockup: thư mục `Docs/xung-khac-mockup/` (bản gốc trên canvas: https://claude.ai/artifact/FzjSLxrbbLGjrV2QuRpLjU). Ảnh nền và ảnh mặt nằm trên canvas (`/_blob/...`), không có trong thư mục.
> - **Phụ thuộc:** làm SAU `Docs/HANDOFF_Coinpybara_LuatChayMayChu.md`, tức sau khi luật chỉ còn chạy ở máy chủ (TypeScript). Luật mới chỉ viết **một lần, ở bản TS**. Nếu việc chuyển đó chưa xong hoặc bị huỷ thì hỏi lại người dùng trước khi làm.

---

## 1. Luật (người dùng chốt 29/11/2026)

**Tên gọi trong game:**
- **Cộng hưởng**: cặp có lợi.
- **Xung khắc**: cặp có hại.

**Chia cặp:**
- Đầu ván, mỗi người nhận **đúng 3 cặp**: 1 Cộng hưởng và 2 Xung khắc.
- Cách chia: 6 bảo vật (số 1–6) chia thành 3 cặp **không trùng nhau**, mỗi bảo vật thuộc đúng 1 cặp. Sau đó random xem cặp nào là cặp nào.
- Mỗi người random riêng, mỗi ván khác nhau. Tổng cộng 15 cách chia × 3 cách chọn cặp dương = 45 khả năng cho mỗi người.

**Hiệu ứng** (cố định, giống nhau với mọi người):

| Cặp | Hiệu ứng |
|---|---|
| Cộng hưởng | nhận **+M xu** từ ngân hàng |
| Xung khắc 1 | mất **N xu** (không đủ thì trừ về 0, dùng `drain`) |
| Xung khắc 2 | **đi tù vòng sau** (dùng `sendToJail`; đã có án vòng sau thì không cộng thêm, đúng như code hiện có) |

- Mockup đang để **N = M = 3**. Người dùng chưa chốt hẳn con số.

**Công khai:** cả bàn nhìn thấy cặp của nhau.

**Kích hoạt:**
- Kích hoạt **ngay lúc nhận bảo vật thứ hai** của cặp, mỗi lần đủ cặp thì kích hoạt **một lần**.
- Mất một món rồi gom lại đủ cặp thì **kích hoạt lần nữa**. Áp dụng cho cả Cộng hưởng, vì không ai tự bỏ bảo vật được nên không thể cày.
- Mất bảo vật thì không có hiệu ứng gì: cặp chỉ "vỡ", lần sau đủ lại thì tính.

**Những chỗ đặc biệt:**
- Đang ở tù thì không nhận được bảo vật, nên không thể kích hoạt. Vẫn có thể bị phá hoặc cướp bảo vật, khi đó cặp vỡ.
- Bảo vật có sẵn đầu ván (`startRelics`, chỉ có ở Hướng dẫn) **không** kích hoạt. Màn Hướng dẫn **tắt** cơ chế này; có giới thiệu riêng ở một màn hay không thì người dùng chưa chốt.
- Bảo vật thứ 6 luôn hoàn thành một cặp. Hiệu ứng vẫn chạy, nhưng thắng được xét ở cuối lượt nên không ảnh hưởng gì.

---

## 2. Máy chủ (lõi luật TS) — đề xuất

- **Random cặp:** dùng luồng ngẫu nhiên **riêng** lấy từ hạt giống ván (ví dụ `Rng.derive(seed, <hằng mới>)`, giống `drawNumbers` / botRng). Như vậy không làm lệch thứ tự xáo bài và xúc xắc.
- Cặp gắn với **ghế** (id người chơi), không theo thứ tự lượt. Chia trước khi bốc thẻ hay sau cũng được, miễn tất định theo hạt giống.
- `MatchConfig` thêm cờ bật/tắt (Hướng dẫn tắt), cùng N và M.
- `PlayerState` giữ 3 cặp. Thêm một hàm kiểm "vừa đủ cặp" gọi trong `addRelic`. Phủ các đường nhận bảo vật:
  - tung tìm bảo vật (`relicRolls`);
  - Máy gắp;
  - Cướp kho bạc (người cướp nhận);
  - minigame có lượt tìm bảo vật.
- **Sự kiện mới** (tên để agent đặt):
  - Chia cặp, phát đầu ván: cặp của mọi ghế.
  - Kích hoạt: ghế, loại cặp, 2 số, có phải lần lặp lại không, số xu thực sự cộng hoặc trừ.

  Phát **ngay sau** `RelicChanged` / `RelicRollResult` của món vừa đủ cặp, rồi mới tới `CoinsChanged` / `StatusChanged`.
- **Mã bảng tin mới** (chữ ở mục 4.6).
- **Bot (`BotBrain`):**
  - Máy gắp: ưu tiên số hoàn thành Cộng hưởng, tránh số hoàn thành Xung khắc.
  - Huỷ giao dịch: ưu tiên phá món thuộc cặp Xung khắc **đã đủ** của đối thủ (họ lấy lại sẽ dính lần nữa), tránh món thuộc Cộng hưởng đã đủ.
  - Chọn đối thủ (Phá két, Cướp kho bạc): có thể giữ như cũ. Hỏi người dùng.
- **Nhịp (`pacing.ts`):**
  - Thêm thời gian màn công bố cặp đầu ván: mockup để **8 s** hoặc đến khi bấm ĐÃ NHỚ. Online thì máy chủ chờ đủ 8 s.
  - Thêm khoảng chờ hoạt ảnh kích hoạt: mockup khoảng **2,4 s**.
- Cập nhật test và ván mẫu (nếu còn giữ dạng ảnh chụp, theo HANDOFF LuatChayMayChu mục 5.9).

---

## 3. Unity — tổng quan

Toạ độ trong mockup tính trên khung **2145×965**, cùng khung với các mockup trước (Canvas 1920×1080, `matchWidthOrHeight = 0.5`, màn 20:9). Màu, font và nút dùng lại phong cách sẵn có:
- navy `#1E3A5F` / `#24477A`;
- viền xanh `#6EC6FF`;
- nút cam `#FF9F2E`;
- font Baloo 2.

**Màu cơ chế mới:**

| Loại | Màu chính | Màu đậm | Chữ sáng trên nền navy |
|---|---|---|---|
| Cộng hưởng | `#2E9E57` | `#1F7A40` | `#8BE8AE` |
| Xung khắc | `#D93A55` | `#A8243C` | `#FF9FB0` |

Cộng hưởng và Xung khắc không chỉ khác màu mà còn khác **dấu và icon**: `+3`, `−3`, song sắt tù.

---

## 4. Từng phần giao diện (theo board trên canvas)

### 4.1 Công bố cặp đầu ván — board 01

- **Khi nào:** ngay sau khi pop-up Bốc thẻ chọn lượt đóng, trước lượt đầu tiên. Màn Hướng dẫn thì không có.
- **Bố cục:**
  - phủ tối toàn màn;
  - tiêu đề `CẶP BẢO VẬT VÁN NÀY`;
  - dòng phụ `Gom đủ 2 bảo vật của một cặp là kích hoạt ngay. Cả bàn nhìn thấy cặp của nhau.`
- **Bảng:**
  - hàng đầu là 3 nhãn cột: `CỘNG HƯỞNG · +3 xu`, `XUNG KHẮC · −3 xu`, `XUNG KHẮC · Đi tù 1 vòng`;
  - mỗi người một hàng: avatar, tên, 3 ô cặp (2 số tròn nối bằng dấu `+`);
  - hàng của mình nằm đầu, nền và viền cam, có nhãn `BẠN`.
- **Đóng:** thanh thời gian 8 s, nút `ĐÃ NHỚ`, dòng nhắc `Chạm dải cặp cạnh bảng người chơi để xem lại bất cứ lúc nào.`

### 4.2 Dải 3 cặp thường trực — board 02

- Mỗi bảng góc có một dải 3 chip, xếp theo thứ tự: Cộng hưởng, Xung khắc xu, Xung khắc tù.
  - Bảng phía trên: dải nằm **dưới** bảng (y 160).
  - Bảng phía dưới: dải nằm **trên** bảng (y 754).
  - Dải căn theo mép ngoài màn hình như bảng góc.
- **Chip** (cao 54): icon tròn (`+3` / `−3` / song sắt), rồi 2 ô số 34px.
  - Số đã có: ô tô màu loại cặp.
  - Số chưa có: ô xám viền đứt.
  - **Đủ cặp:** cả chip đổi sang nền màu đậm, viền trắng, phát sáng.
- **Cảnh báo, chỉ trên dải của mình:** cặp Xung khắc đã có 1 món thì ô số còn thiếu nhấp nháy viền đỏ.
- **Nhãn trạng thái của bảng góc** (`SẼ ĐI TÙ VÒNG SAU`, …) chuyển lên **trên dải cặp** (bảng phía dưới: y ≈ 700). Trong game hiện tại nhãn nằm đúng chỗ dải cặp mới.
- Cả dải là một nút: chạm thì mở bảng chi tiết (4.3). Đang mở thì dải có viền xanh `#6EC6FF`.

### 4.3 Bảng chi tiết khi chạm dải cặp — board 03

- **Bảng:** rộng 580, nền navy viền xanh, nằm sát bảng góc của người đó.
  - Tiêu đề: avatar + `Cặp bảo vật của <tên>`, thêm `(Bạn)` nếu là mình.
  - Nút đóng.
- **3 dòng, mỗi dòng một nút.** Mỗi dòng có: icon, `CỘNG HƯỞNG · +3 xu`, trạng thái, 2 ô số. Trạng thái là một trong ba câu:
  - `Đã đủ cặp · đã kích hoạt`
  - `Có #3 · nhận thêm #1 là kích hoạt`
  - `Chưa có món nào`
- **Chân bảng:** `Gom đủ cặp là kích hoạt ngay. Mất 1 món rồi gom lại đủ thì kích hoạt lần nữa. Chạm từng dòng để xem 2 ô trên khay.`
- **Số trên khay 3D** (phần mới): khi bảng mở, 6 ô số hiện cạnh 6 ô khay của người đó.
  - Viền theo màu cặp chứa số đó; số đã có thì tô đặc.
  - Chạm một dòng: 2 ô của cặp đó phóng to và sáng vàng, các ô khác mờ đi.
  - Lý do: tượng trên khay là mô hình ngẫu nhiên, không có số, người chơi khó biết ô nào là bảo vật số mấy.
  - Ô số bám theo vị trí ô khay chiếu lên màn hình, giống `TraySelectView`.

### 4.4 Khoảnh khắc kích hoạt — board 04, 05, 06

- **Khung:** phủ tối nhẹ, bảng lớn giữa sân (rộng 880, từ y 228), nền theo màu loại cặp, viền trắng.
- **Nội dung, từ trên xuống:**
  1. `XUNG KHẮC!` hoặc `CỘNG HƯỞNG!`;
  2. 2 số lớn, ở giữa là tia sét (Xung khắc) hoặc 2 vòng nối nhau (Cộng hưởng);
  3. dòng `<tên> gom đủ #1 + #3`. Lần lặp lại: `<tên> gom lại đủ #1 + #6 · kích hoạt lần nữa`;
  4. nhãn hiệu ứng `−3 XU` / `+3 XU` / `ĐI TÙ VÒNG SAU`.
- Chip tương ứng trên dải nảy 4 nhịp.
- Khoảng 2,4 s sau mới áp hiệu ứng:
  - xu chạy số, chữ `−2` / `+3` bay lên như hiện nay;
  - hoặc hiện nhãn `SẼ ĐI TÙ VÒNG SAU`.

  Kèm theo là dòng bảng tin (4.6).
- Khi không đủ xu, nhãn trên bảng vẫn ghi `−3 XU`, còn số thực trừ nằm ở bảng tin và chữ bay. Có nên ghi đúng số thực trừ trên bảng không: hỏi người dùng (mục 5).

### 4.5 Gợi ý khi chọn bảo vật trên khay — board 07, 08

Đây là `TraySelectView` hiện có. Các ô số đặt trên khay, thêm **huy hiệu tròn** ở góc trên-phải (36px, màu loại cặp, viền trắng, ghi `+3` / `−3` / song sắt). Bảng gợi ý dưới đáy có thêm một hàng chú thích, mỗi mục một chấm màu.

**Máy gắp** (khay của mình): huy hiệu đặt trên số mà **chọn vào là đủ cặp**.
- Chú thích: `#1 đủ cặp với #3 → Xung khắc, mất 3 xu`.
- Các số còn lại: `#4, #6: chưa đủ cặp, không kích hoạt`.

**Huỷ giao dịch** (khay đối thủ): huy hiệu đặt trên món thuộc cặp **đang đủ** của họ. Ý nghĩa: họ lấy lại sẽ kích hoạt lần nữa.
- `Huỷ #2 hoặc #5: Khôi lấy lại sẽ mất 3 xu lần nữa`
- `Huỷ #1 hoặc #6: Khôi lấy lại sẽ được +3 xu lần nữa`

### 4.6 Chữ bảng tin (và nhật ký)

```text
[XUNG KHẮC] Bé Thử gom đủ #1 + #3 → mất 3 xu!
[XUNG KHẮC] Bé Thử gom đủ #1 + #3 → mất 2 xu (hết sạch)!
[XUNG KHẮC] Bé Thử gom đủ #4 + #6 → đi tù vòng sau!
[CỘNG HƯỞNG] Khôi gom đủ #1 + #6 → nhận 3 xu!
```

- Lần lặp lại dùng cùng câu. Bảng lớn đã ghi "kích hoạt lần nữa".
- Đã có án tù vòng sau: chưa có câu riêng, cần chốt (mục 5). Đề xuất: `[XUNG KHẮC] … → đã có án tù vòng sau, không cộng thêm.`
- Màu nhãn: Xung khắc `#FF9FB0`, Cộng hưởng `#8BE8AE`.

---

## 5. Còn mở — người dùng sẽ xem lại (mai)

1. Con số N và M (đang để 3 / 3).
2. **Chiều đánh số ô khay:** mockup giả định ô thứ i (khay gần: trái → phải) là bảo vật i+1. Cần agent kiểm `Player3DStation` / `relicCells` rồi báo lại người dùng, nhất là khay cạnh xa và hai khay chéo.
3. Thời gian màn công bố cặp (8 s). Online: bấm ĐÃ NHỚ chỉ đóng phía mình hay cả bàn chờ đủ 8 s?
4. Cảnh báo nhấp nháy chỉ trên dải của mình, hay cả dải người khác?
5. Bảng kích hoạt khi không đủ xu: ghi `−3 XU` hay số thực trừ.
6. Câu bảng tin khi án tù không cộng dồn.
7. Có giới thiệu cơ chế trong một màn Hướng dẫn không, màn nào.
8. Bot có cần nhắm mục tiêu theo cặp (Phá két / Cướp kho bạc) không.
9. Dải cặp có che gì khi Nhật ký mở không: dải trên-phải nằm sát mép trên Nhật ký, dải dưới-phải sát mép dưới. Kiểm trên máy thật.

---

## 6. Mockup trong `Docs/xung-khac-mockup/`

| File | Nội dung |
|---|---|
| `Main.dc.html` | Toàn bộ giao diện + logic. Prop `screen` chọn màn. `play` = chạy thử cả luồng, có nút mô phỏng (các nút này **chỉ có trong mockup**) |
| `B01_CongBoCap` … `B08_HuyGiaoDich` | Mỗi board nhúng `Main` với một giá trị `screen` cố định (`intro`, `board`, `detail`, `trig_coin`, `trig_jail`, `trig_plus`, `claw`, `cancel`) |
| `canvas.json` | Vị trí board và ghi chú trên canvas |

- Nền là ảnh chụp thật `Coinpybara_ChupManHinh/test_29-11_02-11/057_ONLINE4_DangChoi.png`. Vì vậy tượng trên khay và chữ trong Nhật ký đứng yên khi mô phỏng; chỉ dải cặp, số xu, bảng tin và nhãn tù thay đổi.
- Dữ liệu mẫu:

| Ghế | Cộng hưởng | Xung khắc xu | Xung khắc tù | Đang có |
|---|---|---|---|---|
| 0 Bé Thử | 2-5 | 1-3 | 4-6 | 2, 3, 5 |
| 1 Nam | 1-2 | 3-5 | 4-6 | 1, 2, 3, 6 |
| 2 Khôi | 1-6 | 2-5 | 3-4 | 1, 2, 5, 6 |
| 3 Bảo Ngọc | 5-6 | 2-3 | 1-4 | 1, 3, 5, 6 |
