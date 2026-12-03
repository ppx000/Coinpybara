# Bàn giao: pop-up Cài đặt — Coinpybara

> **Ghi chú 03/12/2026:** tài liệu thiết kế cũ. Các chỗ nhắc bản giả `LocalAccountService` (mục về tài khoản, bảng file) không còn đúng: bản giả đã xoá 02/12, tài khoản chạy thật qua `FirebaseAccountService` + máy chủ (Phụ lục 65–68). Khung âm thanh `MainMixer.mixer` cũng đã bỏ, âm thanh chạy trên FMOD (Phụ lục 71).

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User đã chốt mockup tương tác: https://claude.ai/artifact/5Bv8wvgieEvV1wFgHZdSM2
> Mã nguồn mockup chép kèm ở `Docs/settings-popup-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ, màu, icon (path SVG trong hàm `icons()`) và logic trạng thái chính xác. Các link `/_blob/...` không mở được ngoài Claude.
>
> **Riêng mockup:**
> - Khung mockup là ảnh chụp màn hình 20:9, tức 2145×965 đơn vị Canvas. Pop-up nằm giữa. Trong Unity dùng toạ độ ở mục 3 (Canvas 1920×1080, tính từ góc pop-up).
> - Pill "Mockup · mở từ: Màn hình chính / Trong ván" ở góc trên-trái chỉ để xem hai biến thể, **không làm trong game**.
> - Tên người chơi, ID, email đăng nhập, phiên bản là dữ liệu giả.
> - Trên mockup, phần "độ dày" của nút vẽ bằng drop-shadow. Trong Unity làm như các nút khác của project (sprite có sẵn độ dày, `ShopSkin` / `UIKit`), không cần bắt chước cách vẽ CSS.

---

## 1. Phạm vi

1. **Một pop-up Cài đặt dùng chung** cho hai nơi:
   - **Màn hình chính:** nút `SettingsButton` ở góc trên-phải. Nút này hiện còn nằm trong `comingSoonButtons`.
   - **Trong ván:** thay pop-up CÀI ĐẶT trống hiện có trong prefab `InGameMenu` (khung 1120×780, ghi "Các mục cài đặt sẽ bổ sung sau").
2. **4 tab:** Âm thanh, Đồ họa, Chung, Tài khoản. Trong ván ẩn tab Tài khoản và vài dòng (mục 4).
3. **Các hộp phụ:** Đổi tên, Hỗ trợ và góp ý, Chọn ngôn ngữ, và hộp hỏi (Đăng xuất, Xoá tài khoản, Rời trận).
4. **Lưu và áp dụng** mọi cài đặt, kể cả lúc mở game.

**Hướng game (user chốt 24/11):** game sẽ **chơi trực tuyến là chính** và **bắt buộc đăng ký / đăng nhập** mới vào được game. Hiện project chưa có máy chủ, đăng nhập hay âm thanh, nên một số mục làm phần giao diện + lưu cài đặt trước, phần kết nối để sẵn chỗ (mục 7).

---

## 2. Kiến trúc đề xuất

| Việc | Cách làm |
|---|---|
| Pop-up | Một prefab `SettingsPopup` dựng bằng builder (`Editor/SettingsPopupBuilder`, hoặc một hàm trong `MainMenuBuilder` như phần `InGameMenu`). Có cờ `inGame` để ẩn tab / dòng. Màn hình chính và `InGameMenu` cùng dùng prefab này. Canvas sort cao hơn các lớp phủ của màn tương ứng |
| Trong ván | **Giữ nguyên quyết định ở Phụ lục 31:** mở Cài đặt **không dừng ván**, vì chơi trực tuyến. Nút RỜI TRẬN và hộp hỏi "Về màn hình chính?" giữ như hiện tại, chỉ chuyển vào pop-up mới |
| Lưu | Class tĩnh `SettingsService`, PlayerPrefs tiền tố `coinpybara.set.*` (mục 6). Có sự kiện `Changed` để các nơi khác (âm thanh, đồ họa) nghe |
| Áp dụng lúc mở game | Một bước trong màn Loading (`ILoadStep`) đọc `SettingsService` và áp dụng chất lượng, khung hình, âm lượng **trước** khi vào màn hình chính |
| Âm thanh | Project **chưa có âm thanh nào**. Làm `AudioService` (giữ qua các scene) với một AudioMixer có 2 nhóm `Music` và `SFX`, để sau này thêm nhạc / hiệu ứng là chạy ngay theo cài đặt |
| Rung | Class tĩnh `Haptics.Light()` (mục 5.1) |
| Dữ liệu `ResetAll` | Cài đặt là của **máy**, không phải của tài khoản: `PlayerProfile.ResetAll` **không** xoá `coinpybara.set.*` |

---

## 3. Bố cục

Canvas 1920×1080. Pop-up **1240×800**, nằm giữa, tức ở `(340, 140)`. Toạ độ dưới đây tính từ góc trên-trái của pop-up.

- **Nền tối** phủ toàn màn hình: `rgba(10,20,46,0.55)`.
- **Panel:** như pop-up Nhiệm vụ: panel kem (`ShopSkin.Cream`, trắng → `#FFF9EF` → `#F5EFE8`), bo 44, viền 4 `#A9BCD0` 80%, độ dày 10 navy 35%.
- **Font:** Baloo 2. Chữ tiêu đề trắng viền navy `#1E3A5F` dày 7, chữ trên nút viền 5.

### 3.1 Đầu pop-up

| Phần | Vị trí / cỡ | Ghi chú |
|---|---|---|
| Tiêu đề | Giữa pop-up, y 20, cao 76 | `Icon_Settings` 68, cách chữ 12. Chữ **CÀI ĐẶT** 54 |
| Nút đóng × | `(1140, 20)`, tròn 76 | `ShopSkin.Pink`, viền 4 `#C2405E`, độ dày 6. Chạm ra ngoài pop-up cũng đóng |

### 3.2 Cột tab bên trái

Cột ở `(36, 116)`, rộng 284. Mỗi tab cao 84, cách nhau 14, bo 26, lề ngang 24. Trong tab: icon nét 36 (nét 2,4) + tên tab chữ 30, cách 16.

| Trạng thái | Kiểu |
|---|---|
| Đang chọn | Cam như tab Nhiệm vụ (`#FFE36A` → `#FFB12E` → `#F08A12`, viền 3 `#C25E00`, độ dày 5). Chữ trắng viền `#A34E00`, icon trắng. **Dịch phải 8** |
| Không chọn | Kem (`#FFFFFF` → `#FFF8EC` → `#FFEFD6`, viền 3 `#A9B9CC`, độ dày 5). Chữ và icon navy |

| Tab | Icon (khoá trong `icons()`) |
|---|---|
| Âm thanh | `sound` (loa) |
| Đồ họa | `image` (khung ảnh có núi) |
| Chung | `sliders` (3 thanh trượt) |
| Tài khoản | `user` (chỉ ở màn hình chính) |

**Chân cột trái:**
- **Màn hình chính:** ở y 690, căn giữa cột, chữ 18 `#8FA4BC`:
  - "Phiên bản " + `Application.version`.
  - Dưới đó hai link gạch chân **Điều khoản** · **Bảo mật**, chữ 18 `#5A7391`. Bấm thì `Application.OpenURL` (URL để trống trong một hằng, user điền sau).
- **Trong ván:** nút **RỜI TRẬN** ở `(36, 678)`, 284×80, bo 26, đỏ (`#FFB0A8` → `#F25C5C` → `#D93B3B`, viền 4 `#A82626`, độ dày 7), icon cửa + mũi tên ra, chữ 32. Bấm thì hiện hộp hỏi "Về màn hình chính?" (mục 3.6).

### 3.3 Khung nội dung

`(344, 116)`, 860×644, bo 30, nền `#EAF2FA`, viền 2 `#C9D8E8`, padding 20. Các dòng xếp dọc cách 14. Dưới các dòng có thể có **một dòng ghi chú** chữ 19 `#5A7391`.

**Một dòng cài đặt:**
- Cao tối thiểu 112, lề `14 / 22`, bo 24, nền trắng, viền 2 `#DCE5EF`, độ dày 4 navy 10%. Các phần cách 20.
- Từ trái sang:
  1. **Vòng icon Ø68**, màu theo dòng, bóng trong dưới `0 −5 0` đen 14%. Icon trắng 36, nét 2,3.
  2. **Cột chữ:** tên dòng chữ 27 đậm, một dòng; dưới là mô tả chữ 18 `#5A7391`, tối đa 2 dòng.
  3. **Điều khiển** ở bên phải (mục 3.4).
- Với các dòng có icon bật/tắt (mục 4): **vòng icon là một nút**. Khi tắt thì đổi sang icon có gạch chéo, vòng chuyển xám (grayscale) và alpha 0,55.

### 3.4 Các điều khiển

| Điều khiển | Kiểu |
|---|---|
| **Thanh trượt** | Ray 300×18, bo 9, nền `#D3E0EE`. Phần đã kéo vàng `#FFD54A` → cam `#FF9F2E`. Núm Ø40, trắng → `#F1F4F8`, viền 4 `#F08A12` (bằng 0 thì `#AEBBCA`), độ dày 3. Bên phải là **con số 0–100, không có ký hiệu %**, chữ 24, rộng 76, căn phải (bằng 0 thì màu `#8FA4BC`). **Kéo được, bước 1, từ 0 đến 100.** Bấm vào một chỗ trên ray thì nhảy tới đó. Dùng `Slider` của Unity: min 0, max 100, `wholeNumbers` |
| **Công tắc** | 132×60, bo 30, viền 4. **BẬT:** nền xanh `#7EE0B5` → `#4FC896`, viền `#2F9C6C`, chữ "BẬT" trắng 20 bên trái, núm bên phải. **TẮT:** nền `#D3DCE6`, viền `#AEBBCA`, chữ "TẮT" `#5A7391` bên phải, núm bên trái. Núm Ø44 trắng. Đổi trạng thái có thể trượt núm 0,15 giây |
| **Chọn một** | Hộp cao 60, padding 4, bo 30, nền `#D3E0EE`. Mỗi lựa chọn rộng tối thiểu 104, cao 52, bo 26, chữ 22. Đang chọn: kiểu cam như tab đang chọn (độ dày 4). Không chọn: trong suốt, chữ `#3B5675` |
| **Nút** | Cao 60, rộng tối thiểu 150, lề ngang 22, bo 22, viền 4, độ dày 6, chữ 24 trắng viền navy. Xanh `Blue` (`#9ED8FF` → `#5BBAF7` → `#3A9BE0`, viền `#2A6FA8`) hoặc đỏ (`#FFB0A8` → `#F25C5C` → `#D93B3B`, viền `#A82626`) |
| **Ô chọn** (Ngôn ngữ) | Cao 60, lề `0 16 0 24`, bo 22, nền trắng, viền 3 `#A9BCD0`, độ dày 4. Chữ 24 đậm + mũi tên phải `›`. Bấm mở danh sách (mục 3.6) |

### 3.5 Thẻ hồ sơ (đầu tab Tài khoản)

Nằm trên cùng khung nội dung, trước các dòng. Cao 150, bo 26, nền chéo 135° `#8C5BEA` → `#6B44C2`, độ dày 5 `#4A2A9A`, lề ngang 24, các phần cách 22:
1. **Ảnh đại diện** Ø104, viền 5 trắng. Dùng cùng ảnh đại diện ở góc trên-trái màn hình chính.
2. **Cột chữ:**
   - **Tên người chơi** chữ 40, trắng viền `#3A1F7A` dày 7. Một dòng, dài thì "…".
   - **Lưu ý (lỗi đã gặp ở mockup):** viền chữ loe ra ngoài chữ vài pixel. Ô chứa tên phải chừa chỗ (lề hoặc khoảng cách đủ), đừng cắt mất mép trái chữ cái đầu hay chân chữ "p", "y".
   - Dưới tên, cách 6: "ID: 1024-8873" chữ 22 `#EDE4FF` + nút **sao chép** vuông 44 (bo 14, viền 2 trắng 70%, nền trắng 18%, icon hai tờ giấy). Bấm thì chép ID vào clipboard (`GUIUtility.systemCopyBuffer`) và báo "Đã sao chép ID: …".
3. Nút **ĐỔI TÊN** xanh, cao 60 → mở hộp Đổi tên (mục 3.6).

### 3.6 Các hộp phụ

Cả 4 hộp có nền tối `rgba(10,20,46,0.55)` phủ toàn màn hình, panel kem như pop-up (bo 40, viền 4, độ dày 10), lề `30 / 40`, các phần cách 16, căn giữa màn hình. Tiêu đề chữ 46 kiểu viền navy. Hai nút dưới cùng mỗi nút 260×76, bo 26, độ dày 7, chữ 30, cách nhau 28.

**a) ĐỔI TÊN**, 760×440:
- Dòng phụ chữ 22 `#3B5675`: "Tên hiện ở hồ sơ, màn hình chính và trong ván".
- Ô nhập cao 76, bo 24, nền trắng, viền 3 `#A9BCD0` (lỗi thì `#E5485F`), chữ 32 đậm. Có sẵn tên hiện tại. Đếm ký tự "8/12" chữ 22 `#8FA4BC` ở mép phải trong ô. **Tối đa 12 ký tự** (`characterLimit`).
- Dòng báo, chữ 21, căn giữa, cập nhật theo từng ký tự gõ:

| Điều kiện (xét theo thứ tự, trên tên đã bỏ khoảng trắng đầu/cuối) | Dòng báo | Màu | LƯU |
|---|---|---|---|
| Ô trống | "Từ 3 đến 12 ký tự: chữ, số và khoảng trắng" | `#5A7391` | khoá |
| Dưới 3 ký tự | "Tên cần ít nhất 3 ký tự" | đỏ `#D93B3B` | khoá |
| Có ký tự không phải chữ (kể cả chữ có dấu), số, khoảng trắng | "Chỉ dùng chữ, số và khoảng trắng" | đỏ | khoá |
| Có 2 khoảng trắng liền nhau | "Không dùng hai khoảng trắng liền nhau" | đỏ | khoá |
| Trùng tên hiện tại | "Đây là tên hiện tại của bạn" | `#5A7391` | khoá |
| Máy chủ báo trùng tên người khác | "Tên này đã có người dùng" | đỏ | khoá |
| Hợp lệ | "✓ Dùng được tên này" | xanh `#2F9C6C` | mở |

- Nút **HUỶ** (xám) và **LƯU** (`Green`, khoá thì xám + alpha 0,5). Lưu xong đóng hộp, tên ở thẻ hồ sơ và màn hình chính đổi theo, báo "Đã đổi tên thành X".
- Mockup giả lập "trùng tên" khi gõ "Capy". Trong game, kiểm tra trùng là việc của máy chủ (mục 7); hiện chưa có máy chủ thì bỏ qua bước này.

**b) HỖ TRỢ VÀ GÓP Ý**, 1000×740:
- Hàng **Loại**: nhãn chữ 24 rộng 130 + ô chọn một **Báo lỗi / Góp ý / Khác** (mỗi lựa chọn rộng tối thiểu 140). Mặc định Báo lỗi.
- **Nội dung:** nhãn chữ 24 + bên phải là dòng đếm chữ 20. Ô nhập nhiều dòng cao 190, bo 22, viền 3 `#C9D8E8`, chữ 22, **tối đa 500 ký tự**. Chữ gợi ý (placeholder) đổi theo loại:
  - Báo lỗi: "Bạn gặp lỗi gì? Lỗi xảy ra lúc nào, ở màn nào?"
  - Góp ý: "Bạn muốn game thêm hoặc sửa điều gì?"
  - Khác: "Bạn muốn nói gì với nhóm làm game?"
- **Dòng đếm:** chưa đủ 10 ký tự thì ghi "Viết ít nhất 10 ký tự · 3/500" (đỏ khi đã gõ mà chưa đủ, xám khi ô trống). Đủ thì chỉ còn "123/500".
- **Ô tích** 38×38 bo 10 (tích: nền `#4FC896` viền `#2F9C6C` dấu ✓ trắng; bỏ tích: nền trắng viền `#A9BCD0`) + chữ 21: "Gửi kèm thông tin máy (phiên bản game, loại máy) để nhóm dễ tìm lỗi". Mặc định tích.
- Ghi chú chữ 20 `#5A7391`: "Nhóm làm game sẽ trả lời bạn qua Hộp thư trong game."
- Nút **HUỶ** và **GỬI** (`Green`). **GỬI luôn bấm được** (user yêu cầu): chưa đủ 10 ký tự thì nút xám mờ, bấm vào báo "Viết ít nhất 10 ký tự rồi gửi nhé". Đủ thì gửi, đóng hộp, báo "Đã gửi. Cảm ơn bạn đã góp ý!".

**c) NGÔN NGỮ**, 640×500:
- Danh sách, mỗi dòng cao 84, bo 24, lề ngang 24, cách 12: tên ngôn ngữ chữ 28 + dòng phụ chữ 18; bên phải là vòng chọn Ø42.
  - **Tiếng Việt**, dòng phụ "Đang dùng": nền `#F2FCF7`, viền 3 `#4FC896`, độ dày 4, vòng xanh có ✓.
  - **English**, dòng phụ "Sắp có": nền trắng, viền 2 `#DCE5EF`, alpha 0,55, **không bấm được**.
- Ghi chú chữ 20: "Đổi ngôn ngữ có tác dụng ngay, không cần mở lại game."
- Nút **XONG** (`Blue`) ở giữa.
- Hiện chỉ có tiếng Việt, nhưng user muốn **có sẵn khả năng đổi ngôn ngữ**: lưu mã ngôn ngữ (`vi`), danh sách ngôn ngữ lấy từ một mảng để sau thêm dễ. Chưa cần làm hệ thống dịch.

**d) Hộp hỏi**, 720×340: tiêu đề chữ 46, nội dung chữ 24 `#3B5675` căn giữa, nút trái xanh (`Blue`) và nút phải đỏ.

| Hộp | Tiêu đề | Nội dung | Nút trái | Nút phải |
|---|---|---|---|---|
| Rời trận (trong ván) | Về màn hình chính? | Ván đang chơi sẽ không được lưu. | Ở LẠI | VỀ MENU |
| Đăng xuất | Đăng xuất? | Lần sau bạn cần đăng nhập lại mới vào được game. | HUỶ | ĐĂNG XUẤT |
| Xoá tài khoản | Xoá tài khoản? | Tài khoản, Quýt, Ngọc, vật phẩm và bạn bè sẽ mất hết, không lấy lại được. | HUỶ | XOÁ |

Hộp hỏi Rời trận hiện đang dùng nút Ở LẠI cam / VỀ MENU xám. Đổi sang cặp màu như bảng trên cho đồng bộ.

### 3.7 Thông báo nhanh

Pill rộng 700, cao tối thiểu 64, ở đầu màn hình (trên pop-up), nền navy 95%, viền 3 `#FFD54A`, chữ 24 trắng. Tự ẩn sau 2 giây. Nằm trên mọi hộp.

---

## 4. Nội dung từng tab

Tên dòng, mô tả và màu vòng icon dùng **đúng như dưới đây**.

### 4.1 Âm thanh

| Dòng | Mô tả | Màu vòng | Icon bật / tắt | Điều khiển | Mặc định |
|---|---|---|---|---|---|
| Nhạc nền | Nhạc ở màn hình chính và trong ván | `#B58CFF` | `music` / `musicOff` | Thanh trượt | 80 |
| Hiệu ứng âm thanh | Tung xúc xắc, đấu giá, nhận xu, bấm nút | `#5BBAF7` | `sound` / `soundOff` | Thanh trượt | 100 |
| Rung | Rung nhẹ khi tung xúc xắc, thắng đấu giá, tới lượt bạn | `#FF8FA3` | `vibrate` / `vibrateOff` | Công tắc | Bật |

Ghi chú dưới: "Bấm vào biểu tượng tròn để bật / tắt nhanh từng mục."

**Bấm vòng icon:**
- **Nhạc nền / Hiệu ứng:** bật/tắt tiếng (cờ `muted` riêng), **giữ nguyên con số âm lượng**. Khi đang tắt tiếng, thanh hiện như bằng 0 (ray rỗng, số "0", núm xám). Mở lại thì về số cũ; nếu số cũ là 0 thì đặt 60.
- **Kéo thanh** thì tự bỏ tắt tiếng. Kéo về 0 thì icon cũng đổi sang loa gạch chéo.
- **Rung:** vòng icon và công tắc cùng đổi một trạng thái.

### 4.2 Đồ họa

| Dòng | Mô tả | Màu vòng | Icon | Điều khiển |
|---|---|---|---|---|
| Chất lượng | (đổi theo mức đang chọn, bảng dưới) | `#4FC896` | `image` | Chọn một: Thấp / Vừa / Cao |
| Khung hình | 60 hình/giây mượt hơn nhưng tốn pin hơn | `#5BBAF7` | `gauge` | Chọn một: 30 / 60 |

Ghi chú dưới: "Lần đầu mở game, Chất lượng được chọn sẵn theo cấu hình máy."

| Mức | Mô tả hiện ở dòng | Áp dụng |
|---|---|---|
| Thấp | Thấp: nhẹ máy, ít bóng đổ, hình hơi mờ | `QualitySettings.SetQualityLevel(0, true)` — Performant |
| Vừa | Vừa: cân bằng giữa đẹp và mượt (khuyên dùng) | mức 1 — Balanced |
| Cao | Cao: bóng đổ mềm, viền mịn, hình nét nhất | mức 2 — High Fidelity |

- Kiểm tra lại thứ tự 3 mức trong `ProjectSettings/QualitySettings.asset` (hiện: Performant, Balanced, High Fidelity).
- **Khung hình:** `QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30 / 60`. Mặc định 60.
- **Chọn sẵn lần đầu (tự quyết):** theo `SystemInfo.systemMemorySize`: dưới 3 GB → Thấp, dưới 6 GB → Vừa, còn lại → Cao. Trên Editor và PC thì Cao.

### 4.3 Chung

| Dòng | Mô tả | Màu vòng | Icon | Điều khiển | Ở trong ván |
|---|---|---|---|---|---|
| Ngôn ngữ | Ngôn ngữ của chữ trong game | `#4FC896` | `globe` | Ô chọn "Tiếng Việt ›" → hộp Ngôn ngữ | Có |
| Thông báo | Lời mời kết bạn, lời mời vào ván, quà hằng ngày | `#FFB12E` | `bell` / `bellOff` (vòng icon bấm được như Rung) | Công tắc, mặc định Bật | Có |
| Hướng dẫn chơi | Mở lại danh sách 10 màn Hướng dẫn | `#5BBAF7` | `book` | Nút xanh **XEM LẠI**: đóng pop-up rồi mở bảng chọn màn (`ShowLevels(true)` trong `MainMenuController`) | Không |
| Hỗ trợ và góp ý | Báo lỗi hoặc gửi ý kiến cho nhóm làm game | `#4FC896` | `chat` | Nút xanh **GỬI** → hộp Góp ý | Không |

### 4.4 Tài khoản (chỉ ở màn hình chính)

Thẻ hồ sơ (mục 3.5), rồi:

| Dòng | Mô tả | Màu vòng | Icon | Điều khiển |
|---|---|---|---|---|
| Đăng nhập bằng | Dùng tài khoản này để vào game trên máy khác | `#5BBAF7` | `key` (chìa khoá kiểu đầu tròn, user đã duyệt) | Nhãn không bấm được: "Google · capy•••@gmail.com" (tên nhà cung cấp + email che giữa) |
| Đăng xuất | Lần sau cần đăng nhập lại mới vào được game | `#8FA4BC` | `logout` | Nút xanh **ĐĂNG XUẤT** → hộp hỏi |
| Xoá tài khoản | Xoá vĩnh viễn tài khoản cùng Quýt, Ngọc và vật phẩm | `#F25C5C` | `trash` | Nút đỏ **XOÁ** → hộp hỏi |

- Giữ mục **Xoá tài khoản** trong game: Google Play và App Store yêu cầu game có tài khoản phải cho người chơi tự xoá tài khoản ngay trong game.
- **Đã bỏ** (user chốt): Báo khi tới lượt, Tiết kiệm pin, Tốc độ đối thủ, Hỏi lại khi đặt giá, Lưu tiến độ trực tuyến, và mục Xoá dữ liệu chơi cũ.

---

## 5. Áp dụng cài đặt

### 5.1 Âm thanh và rung

- `AudioService` (DontDestroyOnLoad, tạo từ bước Loading): một AudioMixer có nhóm `Music` và `SFX`, tham số mở ra ngoài `MusicVol`, `SfxVol`.
  - Đổi số 0–100 sang dB: `v == 0 || muted ? -80 : 20 * log10(v / 100)`.
  - Hàm sẵn để dùng sau: `PlayMusic(clip)`, `PlaySfx(clip)`.
- Hiện chưa có file âm thanh nào. **Không cần tìm hay thêm nhạc**, chỉ dựng khung và nối với cài đặt.
- `Haptics.Light()`: Android dùng `VibrationEffect` thời lượng ngắn (khoảng 20 ms) qua `AndroidJavaObject`, nếu không được thì `Handheld.Vibrate()`; iOS / Editor bỏ qua hoặc `Handheld.Vibrate()`. Chỉ rung khi `SettingsService.Vibrate` bật.
  - Gọi ở: ghế 0 tung xúc xắc, ghế 0 thắng đấu giá, bắt đầu lượt của ghế 0. Tìm đúng chỗ phát sự kiện, chỉ ghế 0.

### 5.2 Đồ họa

Áp dụng ngay khi đổi và lúc mở game (bước Loading).

### 5.3 Thông báo và ngôn ngữ

Hiện chỉ lưu lựa chọn. Thông báo đẩy và hệ thống dịch làm sau.

---

## 6. Lưu (PlayerPrefs `coinpybara.set.*`)

| Khoá | Kiểu | Mặc định |
|---|---|---|
| `musicVol` | int 0–100 | 80 |
| `musicMuted` | bool | false |
| `sfxVol` | int 0–100 | 100 |
| `sfxMuted` | bool | false |
| `vibrate` | bool | true |
| `quality` | int 0–2 | chọn theo máy lần đầu (mục 4.2) |
| `fps` | int 30 / 60 | 60 |
| `notify` | bool | true |
| `lang` | string | `vi` |

Lưu ngay khi đổi (thanh trượt: lưu khi thả tay, áp dụng âm lượng liên tục trong lúc kéo).

---

## 7. Tài khoản, góp ý: phần chưa có máy chủ

Project chưa có máy chủ và đăng nhập. Làm theo hướng **giao diện đầy đủ, logic qua interface có bản giả**, để sau chỉ cần thay bản thật:

- `IAccountService`: `DisplayName`, `PlayerId`, `ProviderLabel`, `MaskedEmail`, `CheckName(name)` (bất đồng bộ, trả về trùng / không), `Rename(name)`, `Logout()`, `DeleteAccount()`.
- **Bản giả hiện tại (`LocalAccountService`):**
  - Tên lưu trong PlayerPrefs. Mặc định "Người chơi", như màn hình chính đang hiện.
  - ID sinh ngẫu nhiên một lần dạng `1234-5678` rồi lưu.
  - Nhà cung cấp và email: chưa có thì dòng "Đăng nhập bằng" ghi "Chưa liên kết".
  - `CheckName` luôn trả về không trùng.
  - **Đăng xuất:** sau hộp hỏi, báo "Đăng nhập sẽ có khi game lên mạng" và không làm gì thêm.
  - **Xoá tài khoản:** sau hộp hỏi, gọi `PlayerProfile.ResetAll` + xoá tên / ID, rồi về màn Loading.
- `IFeedbackService.Send(type, text, attachDeviceInfo)`. Bản giả ghi vào `Debug.Log` và một file trong `Application.persistentDataPath`. Thông tin máy gồm `Application.version`, `SystemInfo.deviceModel`, `SystemInfo.operatingSystem`.
- **Màn Đăng nhập bắt buộc** khi mở game là việc sau, **không làm trong đợt này**.

---

## 8. Màn hình chính và trong ván

- **Màn hình chính:**
  - Bỏ `SettingsButton` khỏi `comingSoonButtons`, bấm mở pop-up.
  - Tên người chơi ở góc trên-trái đọc từ `IAccountService.DisplayName`, đổi tên xong thì cập nhật.
- **Trong ván (`InGameMenu`):**
  - Thay khung CÀI ĐẶT trống bằng prefab mới (`inGame = true`: ẩn tab Tài khoản, ẩn Hướng dẫn chơi và Hỗ trợ và góp ý, hiện RỜI TRẬN).
  - Giữ hộp hỏi Rời trận, đổi màu nút như mục 3.6 d.
  - **Không dừng ván** (Phụ lục 31).

---

## 9. Chỗ tự quyết / chưa chốt (ghi vào walkthrough)

1. Ngưỡng RAM để chọn sẵn chất lượng lần đầu (3 GB / 6 GB).
2. Rung ở ba thời điểm (tung xúc xắc, thắng đấu giá, tới lượt), cường độ khoảng 20 ms.
3. Cài đặt không bị xoá khi xoá tài khoản (thuộc về máy).
4. Bản giả tài khoản: tên mặc định, ID ngẫu nhiên, Đăng xuất chỉ báo, Xoá tài khoản = `ResetAll`.
5. URL Điều khoản / Bảo mật để trống, user điền sau.
6. Dòng English "Sắp có" trong danh sách ngôn ngữ: chỉ để thấy chỗ cho ngôn ngữ sau.

---

## 10. File dự kiến

| File | Việc |
|---|---|
| `Scripts/Settings/SettingsService` | Đọc / ghi / áp dụng cài đặt, sự kiện `Changed` |
| `Scripts/Settings/SettingsPopup`, `SettingsRow` (+ các điều khiển: thanh trượt, công tắc, chọn một, ô chọn) | Giao diện pop-up |
| `Scripts/Settings/RenameDialog`, `FeedbackDialog`, `LanguageDialog`, `ConfirmDialog` | Các hộp phụ |
| `Scripts/Audio/AudioService`, `Assets/Audio/MainMixer.mixer` | Khung âm thanh |
| `Scripts/Settings/Haptics` | Rung |
| `Scripts/Account/IAccountService`, `LocalAccountService`, `IFeedbackService`, `LocalFeedbackService` | Tài khoản, góp ý (bản giả) |
| `Scripts/Loading/…` | Bước áp dụng cài đặt lúc mở game |
| `Scripts/Menu/MainMenuController`, `Editor/MainMenuBuilder` | Nút Cài đặt, tên người chơi |
| `Scripts/Menu/InGameMenu` + phần dựng prefab `InGameMenu` | Dùng pop-up mới trong ván |
| `Editor/SettingsPopupBuilder` (hoặc trong `MainMenuBuilder`) | Dựng prefab |
| `Editor/ShopSkin` / `FigmaSkin` | Nướng icon nét trắng 128×128 cho các icon trong `icons()` của mockup |

---

## 11. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Chuỗi có số ghép với chữ ("8/12", "Viết ít nhất 10 ký tự · 3/500") thì **ghép thành một chuỗi rồi gán vào Text**.
- Chữ có viền dày (tên người chơi, tiêu đề) phải chừa chỗ cho viền, đừng để ô chứa cắt mất mép chữ.
- Làm xong thì thêm phụ lục mới vào `Docs/walkthrough.md`, đánh số tiếp sau phụ lục cuối, ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - chỗ gọi `Haptics.Light()`;
  - chỗ tự quyết ở mục 9;
  - "chưa chạy thử trong Unity" nếu chưa chạy.
