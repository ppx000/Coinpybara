# Bàn giao: Nhật ký ván đấu thu gọn + nút cài đặt cố định — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 23/11/2026. User đã chốt **bản B** trên mockup tương tác: https://claude.ai/artifact/5daEdYzWDvY7nt3We6Aj5t (khung "B · Dải hẹp có chữ NHẬT KÝ").
> Mã nguồn mockup chép kèm ở `Docs/log-drawer-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ, màu và nhịp chuyển động chính xác. Các link `/_blob/...` trong đó không mở được ngoài Claude.
> Nền của mockup là ảnh chụp thật `Coinpybara_ChupManHinh/2026-11-17_1104/303_F_VanDau_Chung.png`. Trên ảnh, chỗ nhật ký cũ đã được lấp bằng phần sân bên trái lật ngang, và nút bánh răng cũ đã bị xoá.

---

## 1. Mục tiêu

- **Nhật ký ván đấu** (`ChatLogPanel`, 356×520, neo phải-giữa) che mất góc phải của sân. Cần cho phép thu nó lại và mở ra khi cần.
- **Nút cài đặt** thôi kéo thả được. Nó đổi sang ô vuông bo góc, cùng kiểu với dải mở nhật ký, và đứng cố định ngay trên dải đó.

Nội dung và hành vi bên trong nhật ký (`ChatLogView`: giữ 150 dòng, tự bám đáy, màu nhãn) **giữ nguyên**.

---

## 2. Đơn vị và neo

Toạ độ trong mockup tính theo **đơn vị Canvas** trên màn 20:9. Ảnh chụp 1600×720 ứng với 2145×965 đơn vị, tức Canvas đang co theo cả hai chiều, khoảng 0,745 pixel ảnh cho mỗi đơn vị. Vì vậy trong Unity, **mọi thứ neo theo mép phải và tâm dọc của vùng an toàn**, không dùng toạ độ tuyệt đối.

Quy ước bên dưới:
- **R** là mép phải vùng an toàn. "R − 26" nghĩa là cách R 26 đơn vị vào trong.
- **C** là tâm dọc màn hình.

Nhật ký hiện đã neo phải-giữa, cách R 26. Bảng góc phải cũng cách R 26, nên mép phải của nhật ký và của hai bảng góc phải thẳng một hàng.

---

## 3. Thành phần

### 3.1 Bảng nhật ký (đã có, chỉ thêm trạng thái thu)

| Trạng thái | Vị trí | Hiển thị |
|---|---|---|
| Mở | Như hiện tại: neo phải-giữa, mép phải tại R − 26, 356×520 | alpha 1, nhận chạm |
| Thu | Trượt sang phải tới khi ra hẳn khỏi màn hình. Mockup trượt +490, tức quá cả vùng tai thỏ | alpha 0 (dùng `CanvasGroup`), `blocksRaycasts = false` |

### 3.2 Cột điều khiển: nút cài đặt + dải NHẬT KÝ

Cột rộng **72**, cao **348**, gồm từ trên xuống: nút cài đặt 72×72, khoảng hở 12, rồi dải 72×264. **Tâm dọc của cột trùng C**, cũng là tâm của bảng nhật ký. Hai nút luôn **đi cùng nhau**.

| Trạng thái | Mép phải của cột | Ghi chú |
|---|---|---|
| Bảng mở | R − 394, tức 26 + 356 + 12 | Cột đứng bên trái bảng, cách 12 |
| Bảng thu | R − 26 | Thẳng hàng mép phải của bảng góc |

Cột cao 348 nên trải từ C − 174 tới C + 174, không chạm hai bảng góc phải. Mockup đã kiểm tra ở màn 20:9.

**Kiểu dáng chung của hai nút.** Lấy theo `GameplaySkin.NavyPanel`, chỉ khác bán kính bo:
- Nền gradient dọc `#2A4E7F → #1E3A5F`, alpha 0,92.
- Viền trong 3px `#8FD3FF`.
- Bóng đặc `0 8 0`, màu `#0A142E` 28%. Riêng nút cài đặt dùng `0 6 0`.
- Bo góc: nút cài đặt **22**, dải **26**.

**Nút cài đặt (72×72):**
- Icon bánh răng **trắng đặc**, cỡ 38. Hiện icon đang trắng mờ 72%, cần đổi.
- Bấm vào thì mở popup CÀI ĐẶT như hiện nay (`InGameMenu`).

**Dải NHẬT KÝ (72×264)**, từ trên xuống:
1. Ô mũi tên cao 92. Chevron trắng, nét 3,4, khung 30×40.
   - Bảng mở: mũi tên chỉ **sang phải** (›), nghĩa là đóng.
   - Bảng thu: mũi tên chỉ **sang trái** (‹), nghĩa là mở.
   - Xoay 180° cùng nhịp với chuyển động trượt.
2. Vạch ngang 44×2, màu `#8FD3FF` 55%.
3. Chữ dọc **"NHẬT KÝ"**: cách vạch 16, cỡ 22, đậm 800, trắng, giãn chữ 3, chữ xếp dọc từ trên xuống.

   TMP không có `writing-mode` dọc. Cách đơn giản là xếp từng ký tự thành một cột: `NHẬT` rồi `KÝ`, mỗi ký tự một dòng, căn giữa. Cũng có thể xoay khối chữ 90°. Chọn cách nào đọc ra giống mockup.
4. Bấm vào bất kỳ đâu trên dải đều mở hoặc đóng bảng.

**Vùng bấm:** mỗi nút có thêm **40 đơn vị vô hình về phía sân**. Vùng bấm thật là 112×72 với nút cài đặt và 112×264 với dải. Lý do: trên điện thoại, 72 đơn vị chỉ khoảng 4–5mm.

### 3.3 Chấm đếm tin chưa đọc

- Chỉ hiện **khi bảng đang thu** và có dòng nhật ký mới kể từ lúc thu.
- Số đếm là số dòng `AddLine` được gọi trong lúc thu. Quá 9 thì ghi `9+`. Mở bảng thì về 0 và ẩn.
- Hình dạng: viên thuốc cao 40, rộng tối thiểu 40, lề ngang 8.
  - Nền gradient `#FF8FA3 → #E5485F`, viền trắng 3, bóng `0 3 0` `#0A142E` 30%.
  - Số trắng, cỡ 21, đậm 800.
- Vị trí: góc trên-trái của dải, lệch **−20 theo chiều ngang, +8 theo chiều dọc** so với góc trên-trái của dải. Không đặt cao hơn, vì sẽ đè lên nút cài đặt.

---

## 4. Chuyển động

- **Thời gian:** 0,28 giây, đường cong ease-out (mockup dùng `cubic-bezier(0.2, 0.8, 0.2, 1)`).
- **Bảng:** trượt và đổi alpha cùng lúc. Alpha chạy nhanh hơn, khoảng 0,2 giây.
- **Cột:** trượt giữa R − 394 và R − 26.
- **Mũi tên:** xoay 0° ↔ 180°.
- Trong lúc đang trượt thì vẫn bấm được. Bấm lúc đó thì đảo chiều từ vị trí đang có, không nhảy về đầu.

---

## 5. Hành vi (user đã chốt)

1. **Nhớ trạng thái giữa các ván.**
   - Lưu vào PlayerPrefs, khoá `coinpybara.logOpen` (1 = mở, 0 = thu), theo tiền tố của `PlayerProfile`.
   - Chưa có khoá (lần đầu chơi) thì **mở**.
   - Vào ván thì đặt ngay trạng thái đã lưu, **không chạy hoạt ảnh**.
   - Không cần xoá khoá này trong `PlayerProfile.ResetAll`, vì đây là tuỳ chọn giao diện chứ không phải tiến trình. Nếu thấy nên xoá thì ghi rõ lý do trong phụ lục.
2. **Vuốt sang phải trên bảng để đóng** (cách phụ).
   - Kéo ngang sang phải quá khoảng 80 đơn vị, hoặc hất nhanh, thì đóng.
   - **Lưu ý ScrollRect:** bảng đang có ScrollRect cuộn dọc nằm ngay trên panel. Cần phân biệt hướng kéo: lúc bắt đầu kéo, nếu thành phần ngang lớn hơn thành phần dọc thì coi là vuốt đóng; ngược lại thì chuyển sự kiện cho ScrollRect. Không được làm hỏng cuộn dọc đang có.
   - Không làm vuốt sang trái để mở. Mở bằng cách bấm dải.
3. **Nút cài đặt cố định:**
   - Bỏ `DragToEdge` và quầng sáng `DragGlow` khỏi prefab `InGameMenu`.
   - Bỏ vị trí mặc định cũ (cạnh trên, bên phải bảng góc trên-trái).

---

## 6. Lưu ý khi làm

- **Nút cài đặt nằm ở Canvas khác.**
  - Nút ở prefab `InGameMenu` (`MainMenuBuilder.BuildInGameMenuPrefab`), Canvas riêng sort **600**, để nổi trên lớp phủ Hướng dẫn (500). Dải và bảng nhật ký thì ở `[Canvas_TabletopUI]`.
  - **Đề xuất:** giữ nút ở `InGameMenu` để không mất thứ tự vẽ, và cho script điều khiển ngăn kéo đẩy `anchoredPosition` của nút song song với cột.
  - Cả hai đều neo phải-giữa trong vùng an toàn của Canvas mình. Cần kiểm tra hai Canvas dùng cùng thiết lập `CanvasScaler` để cùng một số đơn vị ra cùng vị trí. Nếu khác thì quy đổi.
- **Hướng dẫn màn 1** có một bước khoanh sáng `TutorialTarget.ChatLog` (`Level_01.asset`). Tới bước đó mà bảng đang thu thì phải **mở ngay** (không hoạt ảnh) trước khi `TutorialTargetResolver` lấy khung. Nên khoá nút đóng trong suốt bước đó.
- `ChatLogView` cần báo cho ngăn kéo mỗi khi có dòng mới, để đếm số tin chưa đọc. Ví dụ thêm một event `LineAdded`.
- Ván đấu đang có một số lớp phủ tối (chọn mục tiêu, Chợ đen…). Cột điều khiển giữ nguyên thứ tự vẽ của nhật ký hiện nay, không cần nhấc lên trên lớp phủ.
- Dựng bằng `CanvasBuilder` và prefab InGameMenu như mọi thứ khác. Scene là đồ sinh ra, không chỉnh tay. Hình vẽ bằng `FigmaSkin` / `GameplaySkin`.

---

## 7. File dự kiến

| File | Việc |
|---|---|
| `Scripts/UI/ChatLogDrawer.cs` (mới) | Trạng thái mở/thu, hoạt ảnh, PlayerPrefs, đếm chưa đọc, vuốt đóng, đẩy vị trí nút cài đặt |
| `Scripts/UI/ChatLogView.cs` | Báo dòng mới cho ngăn kéo |
| `Editor/CanvasBuilder.cs` | Dựng dải NHẬT KÝ, chấm đếm, `CanvasGroup` cho panel, nối `ChatLogDrawer` |
| `Editor/MainMenuBuilder.cs` (`BuildInGameMenuPrefab`) | Nút cài đặt vuông bo 72×72, icon trắng, bỏ `DragToEdge` và `DragGlow`, neo phải-giữa |
| `Editor/GameplaySkin.cs` | Hình nút vuông bo 22 và dải bo 26 theo mục 3.2 |
| `Scripts/Tutorial/TutorialTargetResolver.cs` | Mở nhật ký trước khi khoanh `ChatLog` |
| `Scripts/Menu/DragToEdge.cs` | Không còn ai dùng. Có thể giữ file, ghi chú trong phụ lục |

---

## 8. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Làm xong thì thêm một phụ lục mới vào `Docs/walkthrough.md`, ghi: thứ tự menu cần chạy (Dựng Canvas UI, dựng lại prefab InGameMenu…), file mới, chỗ tự quyết, và "chưa chạy thử trong Unity" nếu chưa chạy.
- **Kiểm tra trên ít nhất hai tỉ lệ màn hình:**
  - 16:9: cột không chạm hai bảng góc phải.
  - 20:9: thử cả trường hợp có tai thỏ ở bên phải.
