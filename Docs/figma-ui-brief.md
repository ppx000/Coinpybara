# Brief: tạo asset giao diện Coinpybara bằng Figma AI

> Tài liệu này dành cho **Claude in Chrome** (tiện ích Chrome), làm việc trong Figma trên trình duyệt của người dùng. Bạn không truy cập được project Unity. Việc của bạn là tạo ảnh trong Figma để người dùng xuất ra PNG và đưa vào Unity.

---

## 1. Tình trạng hiện tại (21/10/2026)

**Coinpybara** là game board game capybara 2–4 người, làm bằng Unity:
- **Luật chơi:** đấu giá thẻ, tung xúc xắc, gom đủ 6 bảo vật để thắng.
- **Giao diện:** màn hình ngang, Canvas tham chiếu **1920×1080**, chữ tiếng Việt.
- **Tiền trong game:** **Quýt** (quả quýt).

**Màn hình chính đã dựng xong bằng code**, theo bố cục kiểu sảnh game mobile:
- Giữa màn hình là capy 3D ngồi trên đám mây trắng, đặt trên bệ tròn.
- Xung quanh là các nút và bảng 2D (vị trí ở mục 5).

**Ảnh hiện tại chỉ là đồ tạm.** Khung, nút và tông màu đang dùng bộ vàng–nâu tối mượn từ project khác. Người dùng muốn đổi sang **phong cách tươi sáng**, giống ảnh sảnh game họ gửi kèm.

**Unity đã chờ sẵn ảnh.** Builder đọc ảnh theo **đúng tên file** ở mục 4. Thiếu ảnh nào thì phần đó tạm hiện chữ. Có ảnh rồi, người dùng bỏ vào thư mục và chạy lại menu dựng là ảnh hiện lên.

**Những việc nằm ngoài phạm vi của bạn** (Claude Code sẽ làm trong Unity sau khi có ảnh):
- Đặt thông số 9-slice cho từng khung.
- Đổi màu chữ sang trắng viền xanh đậm cho hợp nền sáng.
- Đổi tên file trong builder sang bộ nút mới.

---

## 2. Việc cần làm

1. Mở file Figma người dùng chỉ định. Chưa có file thì hỏi người dùng trước khi tạo mới.
2. Tạo page tên **`Coinpybara UI Assets`**. Không sửa và không xoá page khác.
3. Với mỗi ảnh trong mục 4:
   1. Tạo một **frame có đúng kích thước** ghi trong bảng, đặt tên frame **đúng tên file** (không có `.png`).
   2. Tạo ảnh bằng tính năng tạo ảnh của Figma AI (menu Actions, mục tạo ảnh từ prompt). Dùng đoạn style ở mục 3 cộng với dòng mô tả riêng của ảnh đó.
   3. Ảnh cần nền trong suốt thì dùng tính năng **xoá nền** của Figma (Remove background). Kiểm tra mép ảnh không còn viền màu nền.
   4. Đặt ảnh vừa khung, căn giữa, chừa lề trong như bảng yêu cầu.
   5. Bật Export cho frame: **PNG, 1x**, nền trong suốt (trừ hình nền).
4. Nếu Figma có tính năng tạo bố cục bằng AI (kiểu First Draft), tạo thêm một frame **`MainMenu_Mockup` 1920×1080**: ghép các asset vào đúng vị trí ở mục 5 để người dùng xem tổng thể.
5. Xong thì báo lại cho người dùng:
   - Danh sách frame đã tạo.
   - Ảnh nào chưa đạt và vì sao.
   - **Với các khung 9-slice: độ dày viền tính bằng pixel ở 4 cạnh** (trái, dưới, phải, trên), đo từ ảnh thật.

Tên menu hay nút trong Figma có thể khác với mô tả ở đây. Hãy tìm tính năng tương đương, không đoán bừa. Figma đòi quyền, đòi trả phí, hay có hộp thoại xác nhận thì **dừng lại hỏi người dùng**.

---

## 3. Phong cách

**Tham khảo:** ảnh sảnh game người dùng gửi. **Chỉ lấy phong cách, không chép nhân vật, logo hay chữ của game đó.**

- **Không khí:** tươi sáng, vui, kiểu đồ chơi 3D bóng như kẹo, hình khối tròn mập, ánh sáng mềm từ trên-trái, có điểm sáng bóng.
- **Bảng màu:**

  | Màu | Mã |
  | :--- | :--- |
  | Xanh trời | `#6EC6FF` |
  | Xanh đậm (viền, chữ) | `#1E3A5F` |
  | Trắng kem | `#FFF9EF` |
  | Cam quýt | `#FF9F2E` |
  | Vàng nắng | `#FFD54A` |
  | Xanh bạc hà | `#7EE0B5` |
  | Tím lilac | `#B58CFF` |
  | Hồng đào | `#FF8FA3` |

- **Nhân vật capybara:** nâu caramel, mặt hiền, mắt lim dim, mõm nâu đậm, tai nhỏ tròn, giống ảnh capy người dùng gửi kèm. Chibi, mập tròn.
- **Không có chữ** trong bất kỳ ảnh nào (chữ tiếng Việt do Unity vẽ). Không watermark.
- **Ảnh nhiều hình nhỏ thì tạo từng ảnh một**, không tạo cả tờ nhiều icon rồi cắt.

**Đoạn style dán đầu mọi prompt** (trừ hình nền):
```text
Bright cheerful mobile game UI asset. Glossy 3D candy-toy style, chunky rounded shapes, soft top-left lighting with shiny highlights, clean and readable at small size. Palette: sky blue #6EC6FF, deep navy #1E3A5F, cream white #FFF9EF, tangerine orange #FF9F2E, sunny yellow #FFD54A, mint #7EE0B5, lilac #B58CFF, peach pink #FF8FA3. One single object, centered, front view, no perspective tilt. No text, no letters, no numbers, no watermark. Plain flat solid background for easy removal.
```

---

## 4. Danh sách asset

### 4.1 Khung và nút 9-slice

Unity kéo giãn các ảnh này bằng 9-slice: giữ nguyên 4 góc, kéo dãn cạnh và ruột. Vì vậy bắt buộc:
- Viền **dày đều** ở cả 4 cạnh, góc bo tròn.
- **Không có họa tiết giữa các cạnh** và không có họa tiết ở ruột. Ruột phải là màu trơn hoặc gradient dọc nhẹ.
- Nhìn thẳng, không phối cảnh. Bóng đổ nếu có thì chỉ nằm trong phạm vi viền.

Thư mục Unity: `Assets/Sprites/UI/Frames/`

| Tên file | Cỡ (px) | Mô tả thêm vào prompt | Dùng ở |
| :--- | :--- | :--- | :--- |
| `Frame_Panel` | 256×256 | `A rounded-square UI panel: cream white #FFF9EF fill, thick sky-blue #6EC6FF border with a thin navy outline, soft inner highlight on top edge. Plain flat center.` | Khung avatar, thẻ màn kế, nút vuông |
| `Frame_Pill` | 512×128 | `A horizontal capsule (pill) bar: solid deep navy #1E3A5F fill, thin light-blue rim, subtle glossy highlight along the top. Plain flat center.` | Thanh Quýt, chat thế giới, bảng tên, thanh dưới (Unity làm nó hơi trong suốt) |
| `Button_Orange` | 256×160 | `A big rounded rectangle game button: tangerine orange #FF9F2E with a lighter top half and darker bottom edge (3D pressed-button look), thin navy outline.` | Nút chính: Chế độ Thường, CHƠI, Gửi |
| `Button_Blue` | 256×160 | Như trên nhưng màu `sky blue #6EC6FF` | Nút Hướng dẫn |
| `Button_Purple` | 256×160 | Như trên nhưng màu `lilac #B58CFF` (khi xoá nền dùng nền xanh lá) | Nút Xếp hạng |
| `Button_Gray` | 256×160 | Như trên nhưng màu `soft blue-gray #A9B8C9` | Nút phụ: Quay lại |

### 4.2 Icon

256×256, nền trong suốt. Hình chiếm khoảng 80% khung, chừa lề đều 4 phía. Thêm `thin white rim outline` để icon nổi được trên mọi nền.

Thư mục Unity: `Assets/Sprites/UI/MainMenu/`

| Tên file | Mô tả |
| :--- | :--- |
| `Icon_Quyt` | `one ripe tangerine, slightly squashed round, glossy orange peel, one green leaf on the stem` |
| `Icon_Settings` | `a chunky gear cog, sky blue with white highlights` |
| `Icon_Mail` | `a cream envelope with a peach-pink heart seal` |
| `Icon_WorldChat` | `a yellow megaphone tilted to the right with small sound waves` |
| `Icon_Send` | `a white paper airplane pointing to the upper right` |
| `Icon_Shop` | `a small market stall with an orange-and-white striped awning` |
| `Icon_Ranking` | `a golden trophy cup with two handles and a star` |
| `Icon_Achievement` | `a round golden medal with a star, hanging from a sky-blue ribbon` |
| `Icon_Quest` | `a half-open paper scroll with green checkmarks` |
| `Icon_Character` | `head of a chubby caramel-brown capybara, calm sleepy eyes, small round ears` |
| `Icon_Inventory` | `a cute backpack in tangerine orange with a cream pocket` |

### 4.3 Ảnh trên nút chế độ chơi

512×512, nền trong suốt. Ảnh đặt trên nút màu nên cần viền xanh đậm mảnh để tách nền.

Thư mục Unity: `Assets/Sprites/UI/MainMenu/`

| Tên file | Mô tả |
| :--- | :--- |
| `Mode_Normal` | `a chubby capybara happily hugging a big golden coin with a capybara face on it, a small wooden auction gavel and a white die beside it` |
| `Mode_Tutorial` | `a chubby capybara with round glasses and a red bow tie reading an open book, a small graduation cap floating above` |

### 4.4 Hình nền

`BG_MainMenu`: **1920×1080**, không cần nền trong suốt, không dùng đoạn style ở mục 3. Thư mục Unity: `Assets/Sprites/UI/MainMenu/`

```text
Bright cheerful background for the main lobby of a cute mobile board game about capybaras. Sunny sky blue with big soft white clouds, a floating island with a calm hot spring, round tangerine trees and pastel green bushes, distant soft hills. Glossy toy-like 3D style, gentle depth of field, slightly blurred so UI on top stays readable. Composition: keep the CENTER open (a 3D capybara sitting on a white cloud on a round platform will be placed there), keep the left and right sides simple and low-contrast for UI panels. No characters, no animals, no text, no UI, no logo. 16:9 landscape.
```

---

## 5. Bố cục màn hình chính (để ghép `MainMenu_Mockup`)

Toạ độ tính từ góc trên-trái, khung 1920×1080. Cột "Vị trí" là toạ độ góc trên-trái của từng ô.

| Vùng | Vị trí (x, y) | Cỡ | Asset |
| :--- | :--- | :--- | :--- |
| Avatar người chơi | 40, 32 | 140×140 | `Frame_Panel` + ảnh mặt capy |
| Tên người chơi | 196, 40 | 340×60 | `Frame_Pill` |
| Thanh tiến độ "Hướng dẫn 3/10" | 202, 116 | 380×36 | thanh màu |
| Chat thế giới | 680, 44 | 560×60 | `Frame_Pill` + `Icon_WorldChat` |
| Quýt | 1274, 41 | 300×64 | `Frame_Pill` + `Icon_Quyt` |
| Cài đặt | 1596, 36 | 74×74 | `Frame_Panel` + `Icon_Settings` |
| Hộp thư | 1686, 36 | 74×74 | `Frame_Panel` + `Icon_Mail` |
| Pin + wifi | 1780, 53 | 100×40 | Unity tự vẽ |
| Cửa hàng (hoặc thẻ "Màn tiếp theo" 460×170) | 40, 250 | 140×140 | `Frame_Panel` + `Icon_Shop` |
| Capy 3D trên mây | giữa màn hình | khoảng 600×560 | Unity dựng 3D, mockup dùng ảnh tạm |
| Bảng tên capy | 810, 851 | 300×58 | `Frame_Pill` |
| Chế độ Thường | 1350, 250 | 530×250 | `Button_Orange` + `Mode_Normal` |
| Hướng dẫn | 1350, 530 | 255×190 | `Button_Blue` + `Mode_Tutorial` |
| Xếp hạng | 1625, 530 | 255×190 | `Button_Purple` + `Icon_Ranking` |
| Hộp nhắn tin | 40, 880 | 540×168 | nền xanh đậm hơi trong |
| Thanh dưới: Thành tựu · Nhiệm vụ · Nhân vật · Kho đồ | 1160, 932 | 720×116 | `Frame_Pill` + 4 icon |

**Chữ trên mockup:**
- Màu trắng, viền xanh đậm `#1E3A5F`.
- Font tròn đậm có hỗ trợ tiếng Việt, ví dụ **Baloo 2** hoặc **Nunito**.
