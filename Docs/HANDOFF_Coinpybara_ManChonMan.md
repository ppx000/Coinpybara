# Bàn giao — Coinpybara: Hướng dẫn — màn chọn màn + 10 bảng mở đầu màn (08/12/2026)

> Hai phần:
>
> - **Phần A (mục 1–9)** — màn chọn màn. Người dùng đã duyệt **phương án B7** ngày 08/12/2026.
> - **Phần B (mục 10–13)** — 10 bảng mở đầu màn (`Chot_Man01`–`Chot_Man10`). Thiết kế đã chốt từ trước, nay mới viết thành bàn giao.
>
> - Cách làm việc với người dùng: mục 1 của `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md`.
> - Mockup: `Docs/chon-man-mockup/` (bản gốc trên canvas: https://claude.ai/artifact/PJoUx8fwxXVJBd3qQjzxLr). Xem mục 9.
> - **Board chuẩn là `Sel_B7_QuangXoayRo.dc.html`.** Các board `Sel_A`, `Sel_B`, `Sel_B0`, `Sel_B2`, `Sel_B3`–`Sel_B6` trên canvas là phương án đã loại, **không làm theo** (mục 7).
> - Số đo tính trên khung **1200×540**. Canvas 1920×1080 thì nhân 1.6; các số dưới đây là tỉ lệ tương đối, không phải px tuyệt đối của Unity.
> - Bấm BẮT ĐẦU trên một thẻ ở phần A sẽ mở bảng mở đầu màn tương ứng ở phần B.

---

## 1. Màn này là gì

Màn chọn màn của chế độ **Hướng dẫn**: một băng thẻ lớn cuộn ngang, mỗi thẻ là một trong 10 màn. Thẻ ở giữa là màn người chơi đang tới, phóng to và có hiệu ứng lấp lánh; các thẻ hai bên nhỏ dần theo khoảng cách.

Vào từ nút **Hướng dẫn** ở Main Menu. Thoát bằng nút quay lại góc trái trên.

---

## 2. Bố cục khung 1200×540

| Vùng | Toạ độ | Kích thước |
|---|---|---|
| Nền | 0, 0 | 1200×540 |
| Thanh đầu màn | 64, 22 | 1072×60 |
| Băng thẻ | 64, 122 | 1072×290 |
| Mốc "Bạn đang ở đây" | 676, 86 | 64×64 |
| Thanh phân trang | 64, 456 | 1072×44 |

**Lề trái/phải 64**, dùng chung cho cả ba hàng — đừng phá lề này.

### 2.1 Nền

- Gradient chéo `135deg`: `#86CFFF` 0% → `#3FA9F0` 48% → `#2A82CC` 100%.
- Lớp hoạ tiết lặp (thẻ bài + xúc xắc mờ) phủ toàn khung, **opacity 0.14**, trôi chéo 120px mỗi 7s. Đây là nền động số 5, giống bản chốt của loạt `Chot_Man*`.
- Lớp sáng toả giữa: radial từ 50% 55%, `rgba(255,255,255,0.22)` → trong suốt ở 60%.

### 2.2 Thanh đầu màn

- **Nút quay lại**: 56×56, bo 17, viền 3px `#ffffff`, nền `#FFFFFF`→`#DCE6F1`, bóng khối `0 4px 0 #174F87` + `0 8px 14px rgba(0,0,0,0.3)`. Mũi tên stroke 3.6px màu `#2A7AC0`.
- **Tiêu đề "Hướng dẫn"**: 40px, weight 800, trắng, viền chữ `#174F87` (xem 2.5).
- **Ví Quýt** (đẩy sát phải): cao 46, bo 16, viền 3px `#FFD54A`, nền `#FFFFFF`→`#FFF3D2`, bóng `0 4px 0 #174F87`. Icon Quýt 30×30, số 22px weight 800 màu `#A34E00`.
- Khoảng cách giữa các phần tử: 16.

### 2.3 Băng thẻ

- `justify-content: center`, **khoảng cách giữa các thẻ 24**.
- **Quan trọng:** 24 là con số đã chốt sau khi người dùng phản hồi. Trước đó thẻ bị dàn cho vừa khít 1072 nên khoảng cách thành 39 và nhìn quá rỗng. Đừng quay lại kiểu dàn đều.
- Vì dãy thẻ đối xứng (148-188-244-188-148) nên **thẻ giữa luôn nằm đúng tâm khung** bất kể khoảng cách bao nhiêu — mốc "Bạn đang ở đây" bám theo tâm đó.

### 2.4 Thanh phân trang

- Nút trước/sau: 44×44 tròn, viền 3px trắng, nền `#FFFFFF`→`#DCE6F1`, bóng `0 3px 0 #174F87`.
- 10 chấm, khoảng cách 8: đã qua và hiện tại màu trắng đặc, chưa tới `rgba(255,255,255,0.35)`.
- Chấm của màn đang chọn kéo dài thành **34×12**, có quầng `0 0 0 3px rgba(255,255,255,0.35)`.
- Khoảng cách giữa nút và dãy chấm: 18.

### 2.5 Chữ

- Font **Baloo 2**, weight 800 cho hầu hết chữ trên màn này.
- Kiểu viền chữ: chồng nhiều `text-shadow` theo màu đậm của nền bên dưới, lệch 1px (chữ nhỏ) hoặc 2px (chữ lớn) theo 6 hướng, cộng một bóng đổ xuống 2–3px. Trong Unity dùng **outline của TextMeshPro** thay cho mẹo này, cùng màu đậm tương ứng.

---

## 3. Thẻ màn chơi

### 3.1 Ba cỡ theo khoảng cách tới tâm

| Vị trí | Kích thước | Padding | Ảnh bài bên trong |
|---|---|---|---|
| Cách tâm 2 ô | 148×176 | 10 / 10 / 12 | cao 84 |
| Cách tâm 1 ô | 188×224 | 12 | cao 108 |
| Ở tâm (đang chọn) | 244×290 | 12 / 14 / 14 | cao 102, xoè 5 lá |

Tỉ lệ ba cỡ đều xấp xỉ **0.84** (rộng/cao) — giữ tỉ lệ này nếu đổi kích thước.

Chung cho mọi thẻ: bo **22**, viền **3px `#ffffff`**, highlight trong `inset 0 3px 0 rgba(255,255,255,0.4)`, bóng khối `0 5px 0 <màu đậm>` + `0 10px 18px rgba(0,0,0,0.18)`, `overflow: hidden`.

### 3.2 Màu theo loại màn

| Màn | Gradient (0% / 45% / 100%) | Màu đậm (bóng + viền chữ) |
|---|---|---|
| Bảo vật — cấp thấp | `#FFC062` `#FF9F2E` `#E37A0C` | `#9E4A00` |
| Bảo vật — cấp cao | `#FF9DB0` `#F06A84` `#D14467` | `#93284A` |
| Thẻ Cơ Hội | `#72E2AC` `#3FBF86` `#28996A` | `#17654A` |
| Thẻ Huyền Bí | `#BC98FF` `#9A6CF2` `#784BD8` | `#4E2C99` |
| Minigame | `#86CFFF` `#3FA9F0` `#2A82CC` | `#174F87` |
| Tốt nghiệp | `#FFE47A` `#F7C21A` `#DE9E00` | `#8F5F00` |

Màu gắn với **loại nội dung của màn**, không gắn với số thứ tự. Bảng này khớp với nền của 10 bảng mở đầu màn (mục 10.2) — thẻ và bảng của cùng một màn phải cùng tông.

### 3.3 Bốn trạng thái

1. **Đã xong** — thẻ bình thường, đủ màu.
2. **Đang tới** (chỉ một thẻ, luôn ở tâm) — cỡ lớn nhất, thêm vành trắng `0 0 0 5px rgba(255,255,255,0.5)` và quầng `0 0 28px rgba(255,255,255,0.75)`, **bỏ bóng mờ 10px** của thẻ thường. Chỉ thẻ này có hiệu ứng lấp lánh (mục 4) và nút BẮT ĐẦU.
2. **Khoá** — phủ `rgba(28,38,66,0.5)` lên toàn thẻ, nằm trên mọi thứ trong thẻ.
3. **Chưa mở hẳn** — chưa dùng trong mockup.

### 3.4 Ruột thẻ đang chọn (244×290), xếp từ trên xuống

1. **Huy hiệu thưởng** cao 30, bo 16, viền 3px `#FFD54A`, nền `#FFFFFF`→`#FFF3D2`, bóng `0 4px 0 #17654A`. Icon Quýt 22×22, chữ 15px weight 800 màu `#A34E00`. Nội dung ví dụ: "+150 Quýt".
2. **Khu ảnh** (co giãn): quầng sáng ellipse 210×130 ở giữa, `rgba(255,255,255,0.45)` → trong suốt ở 70%. Trên đó là 5 lá bài xoè: mỗi lá cao 102, **lá sau đè lá trước -38**, xoay lần lượt **-10°, -5°, 0°, +5°, +10°**, bóng `drop-shadow(0 6px 8px rgba(0,0,0,0.45))`.
3. **Nhãn**: dòng "MÀN n" 13px / line-height 14, rồi tên màn 22px / line-height 28, canh giữa, `text-wrap: balance`.
4. **Nút BẮT ĐẦU**: 210×44, bo 16, nền `#ffffff`→`#E6EEF7`, bóng `inset 0 -3px 0 rgba(0,0,0,0.06)` + `0 4px 0 #17654A`, chữ 20px weight 800 màu `#22875C`.

Thẻ cỡ trung chỉ có ảnh + "MÀN n" + tên màn (16px, khối cao 38). Thẻ cỡ nhỏ chỉ có ảnh + "MÀN n".

---

## 4. Hiệu ứng lấp lánh trên thẻ đang chọn

Đây là phần người dùng lặp nhiều vòng nhất. **Đọc hết mục này trước khi làm**, nhất là 4.3.

### 4.1 Thứ tự lớp (quan trọng nhất)

Từ dưới lên:

1. Nền gradient của thẻ
2. **Quầng cầu vồng xoay**
3. **Dải cầu vồng chính**
4. **Dải cầu vồng chéo**
5. Nội dung thẻ: huy hiệu, ảnh bài, nhãn, nút
5. **Vệt sáng quét**

Nguyên tắc: **ánh sáng nằm dưới chữ và ảnh**, chỉ vệt quét mỏng ở trên. Lúc đầu làm ngược lại (ánh sáng phủ lên tất cả) và người dùng báo "mờ, chữ ảnh nhìn không rõ" hai lần. Đừng lặp lại.

### 4.2 Thông số từng lớp trong mockup

| Lớp | Thông số |
|---|---|
| Quầng xoay | Conic 6 chặng hồng→vàng→lục→lam→tím→hồng, alpha .5. Hình tròn 420×420 đặt giữa thẻ. Blur 30px, blend **color-dodge**, opacity **0.26**. Quay 360° trong **14s** tuyến tính |
| Dải chính | Linear `118deg`, 7 chặng cầu vồng alpha .62, kích thước nền 220%. Blur 9px, bão hoà ×1.5, blend **color-dodge**, opacity **0.44**. Chạy vị trí nền 0%→100%→0% trong **6s** ease-in-out |
| Dải chéo | Linear `-54deg`, 6 chặng lục→lam→hồng→vàng alpha .45, kích thước nền 260%. Blur 20px, bão hoà ×1.4, blend **screen**, opacity **0.34**. Chạy 100%→0%→100% trong **9s** |
| Vệt quét | Dải trắng rộng 38% thẻ, cao 160%, nghiêng `skewX(-16deg)`, alpha đỉnh **0.28**, blur 5px. Quét từ -130% sang 300% trong **6s**, có quãng nghỉ (chạy ở 38%–78% của chu kỳ) |

Hai dải chạy **6s và 9s** — lệch chu kỳ cố ý, để chỗ giao nhau liên tục đổi màu. Đó là phần tạo cảm giác tán xạ. Giữ nguyên tỉ lệ lệch này.

Ba lớp ánh sáng được nới **ra ngoài mép thẻ 24px** rồi để `overflow: hidden` cắt — tránh bốn góc bị nhạt do blur.

### 4.3 Làm trong Unity: dùng shader, đừng chồng lớp

**Không bê 4 lớp Image chồng nhau vào Unity.** Mockup phải làm vậy vì CSS không có cách khác. Trong Unity:

- Một **material/shader riêng** cho ảnh nền thẻ đang chọn: lấy mẫu một texture gradient cầu vồng, cuộn UV theo `_Time` ở hai tốc độ khác nhau, cộng vào màu nền theo kiểu additive, nhân với một **mask** quy định vùng nào được lấp lánh (để chừa vùng chữ và nút).
- Nhẹ hơn nhiều so với 4 lớp overlay, và quan trọng hơn: **góc ánh sáng gắn được với độ nghiêng thật của thẻ** — thứ CSS không làm được. Nếu sau này muốn foil phản ứng theo con quay hồi chuyển thì chỉ cần đẩy góc nghiêng vào shader.
- Chữ và nút vẫn là UI bình thường, vẽ sau, không đi qua shader đó.

### 4.4 Thẻ nghiêng qua lại

- Mockup: `rotateY` ±9°, `rotateX` ±3°, chu kỳ **6s** ease-in-out, `perspective: 900px`, tâm xoay `50% 62%`.
- Trong Unity cần Canvas ở **Screen Space - Camera** hoặc World Space. `Screen Space - Overlay` không có phối cảnh, xoay sẽ ra hình méo dẹt chứ không phải nghiêng.
- **Ảnh bài trong mockup bị mềm nét khi thẻ nghiêng. Đó là lỗi của trình duyệt, không phải yêu cầu thiết kế.** Trình duyệt raster hoá phần tử ở đúng kích thước layout rồi mới xoay cái ảnh đã raster. Unity lấy mẫu trực tiếp từ texture mỗi khung hình nên không bị. Người dùng đã hỏi và đã xác nhận giữ độ nghiêng.

### 4.5 Tắt chuyển động

Toàn bộ 4 lớp ánh sáng + độ nghiêng + nền động phải tắt được khi người chơi bật "giảm chuyển động" trong Cài đặt. Mockup đã gắn `prefers-reduced-motion`.

---

## 5. Cài đặt import ảnh — để không vỡ nét

Người dùng rất để ý chuyện này. Áp cho mọi sprite trên màn:

| Mục | Giá trị |
|---|---|
| Max Size | ≥ 2× kích thước hiển thị thực tế. Thẻ hiện 244px trên màn 3x cần tối thiểu **768** |
| Generate Mip Maps | **Tắt** cho sprite UI. Bật thì thẻ nghiêng hoặc thu nhỏ sẽ nhảy mip và mờ |
| Compression | Mobile: **ASTC 6×6** trở lên. Nền pastel chuyển màu mượt rất dễ lộ vệt; ảnh lá bài có thể để RGBA32 |
| Filter Mode | Bilinear |
| Canvas Scaler | Scale With Screen Size, Reference Resolution khớp bội số của 1200×540 |

---

## 6. Hành vi

- Vuốt ngang hoặc bấm nút trước/sau để đổi thẻ ở tâm.
- Khi đổi, ba cỡ thẻ chuyển mượt (148 ↔ 188 ↔ 244) chứ không nhảy.
- Chỉ bấm được **BẮT ĐẦU** trên thẻ đang tới. Thẻ đã xong bấm vào thì chơi lại; thẻ khoá không bấm được.
- Vùng chạm tối thiểu 44px cho mọi nút.

---

## 7. Đã bỏ — không làm

- **Phương án A (bản đồ hành trình)** và **phương án C (danh sách + xem trước)**: loại, giữ trên canvas để tham khảo.
- **`Sel_B3`** — foil có **lớp vân sọc** (`repeating-linear-gradient` sọc 2px). Người dùng loại: ở kích thước này nó thành sọc rõ rệt chứ không ra chất nhũ.
- **`Sel_B4`** — bản mịn một lớp: loại vì quá nhạt, mất cảm giác tán xạ.
- **`Sel_B5`** — có thêm **16 đốm nhũ nhấp nháy**. Người dùng loại: "bỏ cái chấm chấm đi". Đừng thêm hạt sáng lại.
- **`Sel_B6`** — giống B7 nhưng ánh sáng phủ **lên trên** chữ và ảnh. Loại vì mờ. Giữ lại chỉ để đối chiếu.
- **Khoảng cách thẻ dàn đều cho vừa khít băng** (ra 39px): loại.
- **Dấu tick và ổ khoá trên thẻ**: người dùng chốt không dùng (08/12). Trạng thái đã xong để thẻ bình thường, trạng thái khoá chỉ báo bằng lớp phủ tối như mục 3.3.

---

## 8. Còn mở — hỏi người dùng khi tới

1. **Hai thẻ ở mép có ló một phần hay không.** Hiện băng thẻ canh giữa, thẻ ngoài cùng cách lề ~30px nên nhìn như một cụm đóng, tín hiệu "cuộn ngang" hơi yếu. Phương án đã nêu với người dùng nhưng chưa làm: cho ló một phần thẻ trước và sau ở hai mép khung.
2. **Thẻ nghiêng liên tục hay chỉ nghiêng khi chạm.** Hiện là liên tục. Đã gợi ý "chỉ nghiêng khi chạm" nhưng người dùng chưa chọn.
3. **Số trên ví ở thanh đầu màn** (đang là 200) chỉ là số mẫu.

---

## 9. Kiểm khi làm xong

- [ ] Thẻ giữa nằm đúng tâm khung, mốc "Bạn đang ở đây" khớp với nó ở mọi kích thước màn.
- [ ] Lề trái/phải 64 (tỉ lệ) thẳng hàng giữa thanh đầu màn, băng thẻ và thanh phân trang.
- [ ] Chữ, huy hiệu Quýt và nút BẮT ĐẦU **không bị lớp sáng nào phủ lên** — so trực tiếp với thẻ không hiệu ứng bên cạnh.
- [ ] Ảnh lá bài trên thẻ đang chọn sắc nét ngang với thẻ thường, kể cả lúc thẻ đang nghiêng.
- [ ] Bật "giảm chuyển động": đứng yên hoàn toàn, màn vẫn đọc được bình thường.
- [ ] Tỉ lệ 20:9 và 16:9 đều không cắt mất thẻ ngoài cùng hay dãy chấm.
- [ ] 10 chấm khớp với 10 màn, chấm dài đúng màn đang chọn.

---

---

# PHẦN B — 10 bảng mở đầu màn

Bảng hiện ra sau khi bấm BẮT ĐẦU ở phần A, trước khi vào ván. Toàn màn hình, không phải pop-up. Board: `Chot_Man01`–`Chot_Man10`.

---

## 10. Khung chung của cả 10 bảng

Mười bảng dùng **chung một khuôn**, chỉ khác màu nền, chữ và ảnh. Dựng **một prefab**, đổ dữ liệu từ bảng ở mục 11 — đừng dựng 10 scene.

### 10.1 Nền

- Gradient toả tròn, tâm ở **73% 47%**, 3 chặng màu theo mục 10.2.
- Lớp hoạ tiết lặp (thẻ bài + xúc xắc), **opacity 0.14**, trôi chéo 120px mỗi 7s — cùng lớp với phần A.
- **Quầng sáng**: hình tròn 600×600 đặt ở `left 578, top -48`, radial `rgba(255,250,220,0.5)` → `0.22` ở 30% → trong suốt ở 70%, blend **overlay**.
- **Tia toả xoay**: vòng 1600×1600 ở `left 78, top -548`, `repeating-conic-gradient` sáng 9° / trong 9° màu `rgba(255,250,225,0.4)`, mask radial mờ dần từ 6% tới 60%, blend **overlay**, **quay 360° trong 40s**.
- Viền trong khung: `inset 0 4px 0 rgba(255,255,255,0.4)` và `inset 0 -60px 80px -40px rgba(0,0,0,0.18)`.

### 10.2 Màu theo nhóm màn

| Màn | Nền (0% / 40% / 100%) | Màu đậm | Chữ nút & icon |
|---|---|---|---|
| 1, 2 — Bảo vật mở đầu | `#FFC062` `#FF9F2E` `#E37A0C` | `#9E4A00` | `#D46A00` |
| 3 — Thẻ Bảo Vật | `#FF9DB0` `#F06A84` `#D14467` | `#93284A` | `#D14467` |
| 4, 5 — Thẻ Cơ Hội | `#72E2AC` `#3FBF86` `#28996A` | `#17654A` | `#22875C` |
| 6, 7 — Thẻ Huyền Bí | `#BC98FF` `#9A6CF2` `#784BD8` | `#4E2C99` | `#784BD8` |
| 8, 9 — Minigame | `#86CFFF` `#3FA9F0` `#2A82CC` | `#174F87` | `#2A7AC0` |
| 10 — Tốt nghiệp | `#FFE47A` `#F7C21A` `#DE9E00` | `#8F5F00` | `#A86E00` |

Màu đậm dùng cho bóng khối `0 4px 0` và viền chữ. Cùng bảng với thẻ ở mục 3.2.

### 10.3 Bố cục

Khung nội dung: padding **28 trên/dưới, 72 trái/phải**, xếp dọc, khoảng cách **18**. Ba hàng, mỗi hàng chia **cột trái 520 / cột phải 500, cách nhau 36**.

| Hàng | Cao | Cột trái (520) | Cột phải (500) |
|---|---|---|---|
| 1 | 56 | Nút quay lại 56×56 | Thanh tiến độ |
| 2 | 300 | Nhãn + tiêu đề + mục tiêu + 2 ý | Khung kính chứa ảnh thẻ |
| 3 | 70 | Huy hiệu phần thưởng | Nút BẮT ĐẦU |

Mascot capybara 128×128 ở `right 62, top 6`, đè lên trên tất cả.

### 10.4 Thanh tiến độ

**Căn trái trong cột phải** — đây là điểm đã chốt, đừng căn giữa.

- Vỏ: cao 36, rộng 374, bo 18, nền `rgba(0,0,0,0.2)`, padding `0 16 0 12`, gap 12.
- Rãnh: 296×14, bo 7, nền `rgba(255,255,255,0.25)`, `inset 0 2px 2px rgba(0,0,0,0.15)`.
- Phần đã đi: bo 7, nền `#ffffff`→`#E3ECF6`, rộng **n×10%** (màn 1 = 10%, màn 10 = 100%).
- Chữ `n/10`: 20px weight 800, viền chữ màu đậm.
- `aria-label` dạng "Màn n trên 10".

### 10.5 Cột trái của hàng 2

Ba khối, dàn đều theo chiều dọc (`space-between`):

1. **Nhãn + tiêu đề**: "MÀN n" 18px / line-height 22; `<h1>` **40px / 46**, `white-space: nowrap` — tiêu đề dài nhất hiện nay là "Thẻ Bảo Vật và cách nhận bảo vật", đừng để xuống dòng.
2. **Thẻ mục tiêu**: cao 66, rộng 463, bo 16, **nền trắng đặc**, bóng `0 4px 0 <đậm>`, padding `0 26 0 18`, gap 14. Icon vòng ngắm 30×30 stroke 2.6 màu chữ-nút. Chữ **25px** weight 800 màu `#1E3A5F` (chữ sẫm trên nền trắng — khối duy nhất trên màn không dùng chữ trắng).
3. **Hai ý**: mỗi dòng cao 44, padding trái 13, gap 10. Icon 40×40 có `drop-shadow(0 2px 0 rgba(0,0,0,0.2))`. Chữ 23px weight 800 trắng, **từ khoá tô `#FFE36A`**.

### 10.6 Khung kính bên phải

Bo 22, viền **3px `rgba(255,255,255,0.75)`**, nền `rgba(255,255,255,0.2)`, `inset 0 2px 0 rgba(255,255,255,0.5)`, bóng `0 6px 16px rgba(0,0,0,0.12)`. Ảnh thẻ canh giữa, `drop-shadow(0 6px 8px rgba(0,0,0,0.45))`.

Chiều cao ảnh theo số lá: **1 lá 236**, **2–3 lá 222–230**, **4 lá 210**, **5 lá 196**. Nhiều lá thì xoè đè nhau như thẻ đang chọn ở mục 3.4.

### 10.7 Hàng 3

- **Huy hiệu phần thưởng**: cao 66, bo 18, viền 3px `#FFD54A`, nền `#FFFFFF`→`#FFF3D2`, bóng `0 4px 0 <đậm>`, gap 12. Mỗi mục = icon 40×40 + chữ 22px weight 800 màu `#A34E00`. Một huy hiệu chứa được nhiều mục (màn 10 có 3).
- **Nút BẮT ĐẦU**: 500×66, bo 18, nền `#ffffff`→`#E6EEF7`, bóng `inset 0 -3px 0 rgba(0,0,0,0.06)` + `0 4px 0 <đậm>`, chữ **30px** weight 800 màu chữ-nút.

---

## 11. Nội dung từng màn

| Màn | Tiêu đề | Mục tiêu | Hai ý (từ khoá vàng in đậm) | Ảnh trong khung kính |
|---|---|---|---|---|
| 1 | Làm quen bàn chơi | Dạo một vòng quanh bàn chơi | Gom đủ **6 bảo vật** trước để chiến thắng / Làm quen **chồng bài**, **khay bảo vật**, **bảng tin** | Bảo vật Mầm non |
| 2 | Cơ chế đấu giá | Giành lấy lá Bảo vật Mầm non | Trả giá cao hơn đối thủ để giành thẻ / Thẻ quá đắt? Bỏ cuộc để giữ xu | Bảo vật Đi làm, Bảo vật Mầm non |
| 3 | Thẻ Bảo Vật và cách nhận bảo vật | Tìm hiểu Thẻ Bảo Vật | Mỗi thẻ cho bạn vài lượt tung xúc xắc / Ra số nào, nhận ngay bảo vật số đó | Bảo vật Tiểu học, Bảo vật Mầm non |
| 4 | Thẻ Cơ Hội (1) | Tìm hiểu Thẻ Cơ Hội | Kiếm thêm xu từ ngân hàng và đối thủ / Chiêu đặc biệt: Chợ đen, Đầu tư | Gọi vốn, Thưởng tăng ca, Liều ăn nhiều, Chợ đen, Đầu tư |
| 5 | Thẻ Cơ Hội (2) | Tìm hiểu Thẻ Cơ Hội chơi xấu | Tống đối thủ vào nhà tù / Đóng băng tiền hoặc cướp bảo vật | Cảnh sát đây, Đóng băng tài khoản, Cướp kho bạc |
| 6 | Thẻ Huyền Bí (1) | Tìm hiểu Thẻ Huyền Bí | Thẻ úp kín suốt phiên đấu giá / Giá khởi điểm chỉ 1 xu | Thẻ Huyền Bí úp, Mưa tiền |
| 7 | Thẻ Huyền Bí (2) | Tìm hiểu Thẻ Huyền Bí có hại | Có lá là quà lớn cho người mua / Có lá là cái bẫy hại chính bạn | Thẻ Huyền Bí úp, Nghỉ dưỡng |
| 8 | Minigame (1) | Tìm hiểu Thẻ Minigame | Rút ra là chơi ngay, không đấu giá / Cả bàn lần lượt tung xúc xắc | Tài phú vô biên, Số bé thưởng to |
| 9 | Minigame (2) | Tìm hiểu Thẻ Minigame rủi ro | Gặp may: nhận thêm bảo vật / Gặp xui: mất sạch túi xu | Con số may mắn, Ranh giới định mệnh |
| 10 | Tốt nghiệp | Về nhất trong ván đấu thật | Đấu với 3 máy, bộ bài 88 lá / Mỗi lượt trả giá chỉ có 18 giây | Bảo vật Đi làm, Cảnh sát đây, Thẻ Huyền Bí úp, Tài phú vô biên |

**Màn 10 là điều kiện tốt nghiệp**: phải về **nhất** mới qua, khác 9 màn trước. Ván thật: 3 bot, bộ 88 lá, 18 giây mỗi lượt trả giá.

---

## 12. Phần thưởng

| Màn | Thưởng |
|---|---|
| 1 | +100 Quýt |
| 2 | +100 Quýt |
| 3 | Xúc xắc Gỗ Sồi **+ Mở Cửa hàng** |
| 4 | +150 Quýt |
| 5 | Lưng Bạc Hà |
| 6 | +150 Quýt |
| 7 | Capy Gà |
| 8 | +200 Quýt |
| 9 | +300 Quýt |
| 10 | +500 Quýt **+ Danh hiệu + Mở Xếp hạng** |

- **Tổng Quýt qua 10 màn: 1500.** Chủ ý là vừa đủ mua một nhân vật trong Cửa hàng — kiểm lại giá nhân vật trước khi chốt số.
- Ba màn 3, 5, 7 **không cho Quýt** mà cho vật phẩm: một kiểu xúc xắc, một lưng thẻ, một nhân vật. Đây là cách giới thiệu từng loại hàng trong Cửa hàng.
- **Hai mốc mở tính năng**: Cửa hàng mở sau màn 3, Xếp hạng mở sau màn 10. Trước đó hai nút này phải ở trạng thái khoá ở Main Menu — khớp với board `MainMenu_Mockup_RankingLocked` trong bộ asset cũ.

---

## 13. Phần B — còn mở và kiểm

### Còn mở

1. **Chuyện gì xảy ra khi chơi lại một màn đã xong** — có trả thưởng nữa không, bảng mở đầu có hiện lại không.
2. **Nút quay lại ở bảng mở đầu** đang trỏ về `Cu_Main` (bản cũ). Phải trỏ về màn chọn màn ở phần A.
3. **Chuyển cảnh** từ thẻ ở màn chọn màn sang bảng mở đầu chưa thiết kế.

### Kiểm khi làm xong

- [ ] 10 bảng dùng chung một prefab, chỉ khác dữ liệu.
- [ ] Thanh tiến độ căn trái, phần đã đi đúng n×10%, chữ `n/10` khớp.
- [ ] Tiêu đề màn 3 ("Thẻ Bảo Vật và cách nhận bảo vật") không xuống dòng, không bị cắt.
- [ ] Chữ trong thẻ mục tiêu là `#1E3A5F` trên nền trắng, không phải chữ trắng.
- [ ] Từ khoá trong hai ý tô `#FFE36A`, không tô cả câu.
- [ ] Huy hiệu màn 10 chứa đủ 3 mục mà không tràn cột 520.
- [ ] Tia toả xoay và nền động tắt khi bật "giảm chuyển động".
- [ ] Màu nền của bảng khớp màu thẻ cùng màn ở phần A.

---

## 14. Mockup trong `Docs/chon-man-mockup/`

| File | Nội dung |
|---|---|
| `Sel_B7_QuangXoayRo.dc.html` | **Bản chuẩn.** Màn chọn màn, thẻ MÀN 4 đang tới, MÀN 5 và 6 khoá |
| `Chot_Man01.dc.html` … `Chot_Man10.dc.html` | **Bản chuẩn** của 10 bảng mở đầu màn (phần B) |
| `canvas.json` | Vị trí board, ghi chú và đường gióng của cả canvas |

- **Ảnh nền, icon Quýt, ảnh lá bài và mốc "Bạn đang ở đây"** nằm trên canvas dưới dạng `/_blob/...`, **không có trong thư mục**. Mở board bằng đường dẫn canvas ở đầu tài liệu để xem đủ.
- Các board phương án đã loại (`Sel_A`, `Sel_B`, `Sel_B0`, `Sel_B2`, `Sel_B3`–`Sel_B6`) vẫn nằm trên canvas, **không sao chép vào đây** để tránh nhầm. Mục 7 nói rõ từng bản bị loại vì sao.
