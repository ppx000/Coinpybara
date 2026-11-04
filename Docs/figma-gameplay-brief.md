# Brief: dựng giao diện ván đấu Coinpybara trên Figma

> Tài liệu này dành cho **Claude in Chrome** (tiện ích Chrome), làm việc trong Figma trên trình duyệt của người dùng. Bạn không truy cập được project Unity.
>
> Tài liệu chỉ nói **cần có những gì, nằm ở đâu, để làm gì**. **Phong cách hình ảnh do bạn tự quyết**: màu, font, hình khối, icon, khung, hiệu ứng. Ở đâu tài liệu có nhắc tới màu thì đó là dữ liệu của game, không phải gợi ý phong cách.

---

## 1. Bối cảnh

**Coinpybara** là board game capybara 2–4 người, làm bằng Unity, chạy trên Android, màn hình ngang. Chữ trong game là tiếng Việt có dấu, nên font bạn chọn phải đủ dấu tiếng Việt.

**Màn hình ván đấu có hai lớp:**
- **Lớp dưới:** sân đấu 3D do Unity dựng: mặt sân, 4 gờ, khay bảo vật, chồng bài, lá bài giữa sân, 4 con capybara đi lại.
- **Lớp trên:** giao diện 2D phủ lên sân. Đây là phần bạn dựng.

**Luật chơi, tóm tắt đủ để hiểu giao diện:**
1. Đầu mỗi vòng, mọi người nhận +2 xu. Tiền trong ván gọi là **xu**, khác với Quýt ở sảnh. Ván thường bắt đầu với 0 xu.
2. Lần lượt từng người rút lá trên cùng của chồng bài. Lá bài được đặt giữa sân.
3. Thẻ **Bảo vật**, **Cơ hội**, **Huyền bí** thì cả bàn đấu giá: lần lượt nâng giá hoặc bỏ cuộc, ai trả cao nhất thì mua. Thẻ Huyền bí úp mặt suốt phiên đấu giá, có người mua rồi mới lật. Thẻ **Minigame** thì không đấu giá, cả bàn cùng chơi.
4. Người mua trả xu, lá bài bay về phía họ, rồi hiệu ứng của lá bài xảy ra:
   - Thẻ Bảo vật cho vài lượt tung xúc xắc: ra số nào thì nhận bảo vật số đó (1–6). Trùng số đã có thì hụt.
   - Thẻ Cơ hội có hiệu ứng riêng: cướp xu, bỏ tù đối thủ, đóng băng lương, cướp hoặc phá bảo vật…
   - Có lá bắt chọn mục tiêu, có lá bắt tung xúc xắc hoặc tung đồng xu.
5. Ai gom đủ **6 bảo vật** (số 1 đến 6) trước thì thắng.
6. Người ở tù mất lượt, không nhận lương, không được đấu giá.

**4 ghế ngồi:**

| Ghế | Tên | Bảng thông tin ở góc màn hình | Khay bảo vật 3D ở cạnh sân | Màu nhận diện (dữ liệu game) |
| :---: | :--- | :--- | :--- | :--- |
| 0 | **Capy Cam** (người chơi thật, "Bạn") | Dưới-trái | Cạnh gần | Đỏ `#E5484D` |
| 1 | Capy Xù (bot) | Trên-trái | Cạnh trái | Xanh dương `#3E8EDE` |
| 2 | Capy Quý Phái (bot) | Trên-phải | Cạnh xa | Xanh lá `#46B85A` |
| 3 | Capy Đại Gia (bot) | Dưới-phải | Cạnh phải | Vàng `#F2C230` |

- Màu nhận diện được dùng chung cho capy, khay 3D và giao diện, để người chơi nối được bảng góc với nhân vật trên sân. Giao diện cần có chỗ thể hiện màu này ở bảng góc.
- Ván ít người hơn thì bảng thừa bị ẩn. Chế độ Hướng dẫn chỉ có 1 bot ngồi ghế 2, nên chỉ có bảng dưới-trái và trên-phải.

---

## 2. Việc cần làm

1. Mở file Figma người dùng chỉ định. Chưa có file thì hỏi người dùng trước khi tạo mới.
2. Tạo page tên **`Coinpybara Gameplay UI`**. Không sửa và không xoá page khác, kể cả page `Coinpybara UI Assets` đã có.
3. Dựng mỗi trạng thái ở **mục 9** thành một frame **1920×1080**, đặt tên frame đúng như bảng.
4. Trong mỗi frame, đặt dưới cùng một lớp giữ chỗ tên **`Sân 3D (Unity dựng)`** theo hình và toạ độ ở mục 3. Lớp này chỉ để nhìn xem giao diện có che sân hay không. Lá bài, khay, capy vẽ dạng ô ghi chú là được.
5. Chữ trên mockup dùng chữ mẫu trong tài liệu. Đó là chữ thật của game, viết tiếng Việt có dấu.
6. Xong thì báo lại cho người dùng:
   - Danh sách frame đã tạo.
   - **Những phần tử bạn đã dời khỏi toạ độ gốc hoặc đổi cỡ, và lý do.**
   - Chỗ nào chữ mẫu dài không vừa ô.

**Về vị trí:** toạ độ trong tài liệu là vị trí **đang dùng trong game**, tính từ góc **trên-trái** của khung 1920×1080. Cột "Vị trí" là góc trên-trái của phần tử. Bạn **được xê dịch và đổi cỡ** cho hợp thiết kế, miễn là:
- Giữ đúng vùng neo ghi trong bảng (ví dụ bảng góc vẫn ở góc, thanh đấu giá vẫn ở giữa đáy).
- Không làm phần tử che mất những thứ quan trọng trên sân (mục 3.2).
- Ghi lại mọi chỗ đã dời.

Cột **"Neo"** cho biết phần tử bám vào cạnh hay góc nào khi màn hình điện thoại khác tỉ lệ 16:9. Ví dụ "Dưới-giữa" nghĩa là luôn cách mép đáy một khoảng cố định và nằm giữa theo chiều ngang.

Tên menu hay nút trong Figma có thể khác với mô tả ở đây. Hãy tìm tính năng tương đương, không đoán bừa. Figma đòi quyền, đòi trả phí hay có hộp thoại xác nhận thì **dừng lại hỏi người dùng**.

Lần này chỉ cần dựng giao diện trong Figma. Xuất ảnh hay cắt asset cho Unity không nằm trong yêu cầu.

---

## 3. Khung màn hình và sân 3D

### 3.1 Hình của sân trên màn hình

Camera nhìn chéo từ trên xuống nên sân hiện ra hình **thang**, cạnh xa hẹp, cạnh gần rộng. Bốn góc ngoài của sân, tính cả gờ:

| Góc sân | Toạ độ màn hình |
| :--- | :--- |
| Xa-trái | (543, 151) |
| Xa-phải | (1377, 151) |
| Gần-phải | (1528, 880) |
| Gần-trái | (392, 880) |

Phần còn trống ngoài sân:
- **Đỉnh:** y 0–151.
- **Đáy:** y 880–1080.
- **Hai bên:** ở đáy rộng khoảng 392px mỗi bên, lên đỉnh rộng khoảng 543px.

### 3.2 Những thứ trên sân mà giao diện thường trực không được che

| Vật 3D | Vị trí trên màn hình | Vì sao quan trọng |
| :--- | :--- | :--- |
| Lá bài đang đấu giá (giữa sân) | x 887–1033, y 394–569 | Người chơi chạm vào để phóng to đọc |
| Chồng bài rút | khoảng x 726–831, y 391–509 | Người chơi thấy mặt lưng lá kế tiếp |
| Khay 6 ô của Capy Cam (cạnh gần) | hàng ngang y ≈ 821, x 735–1185 | Tiến độ bảo vật |
| Khay của Capy Quý Phái (cạnh xa) | hàng ngang y ≈ 179, x 789–1131 | Tiến độ bảo vật |
| Khay của Capy Xù (cạnh trái) | chéo từ (559, 321) tới (506, 610) | Tiến độ bảo vật |
| Khay của Capy Đại Gia (cạnh phải) | chéo từ (1361, 321) tới (1414, 610) | Tiến độ bảo vật |
| 4 capybara | đi lại khắp sân, mỗi con cao khoảng 125–132px | Nhân vật của người chơi |
| "Ngân hàng" | tâm sân (960, 479) | Điểm xu bay ra hoặc bay về (mục 7) |

Bảng bật lên tạm thời có nền phủ tối (mục 6) thì được phủ lên cả sân.

### 3.3 Chỗ bố cục hiện tại đang chạm vào sân

Đây là thực trạng của game, ghi ra để bạn biết khi giữ toạ độ gốc:
- **Bảng tin sự kiện** (mục 4.2): khi đủ 3 dòng thì dòng thứ ba chạm cạnh xa của sân và khay của Capy Quý Phái.
- **Đồng hồ đặt giá** (mục 5.2): nằm trên mặt sân, giữa capy của Bạn và khay của Bạn.
- **Thanh đấu giá** và **bảng mời tung** (mục 5): dòng chữ trên cùng nằm đè lên gờ gần.
- **Bảng kết quả đồng xu** (mục 6.1): che khay của Capy Cam trong khoảng 1,8 giây.
- **Nhật ký ván đấu** (mục 4.3): mép trái chạm gờ phải ở phần dưới.

---

## 4. Thành phần thường trực

### 4.1 Bảng người chơi ở 4 góc (×4)

Mỗi người một bảng, cỡ **356×125**, cách hai mép màn hình 26px.

| Bảng | Vị trí | Neo |
| :--- | :--- | :--- |
| Capy Cam (Bạn) | 26, 929 | Dưới-trái |
| Capy Xù | 26, 26 | Trên-trái |
| Capy Quý Phái | 1538, 26 | Trên-phải |
| Capy Đại Gia | 1538, 929 | Dưới-phải |

**Bên trong một bảng** (toạ độ tính từ góc trên-trái của bảng, áp cho hai bảng bên trái):

| Phần | Vị trí | Cỡ | Nội dung | Công năng |
| :--- | :--- | :--- | :--- | :--- |
| Avatar | 21, 24 | 78×78 | Ảnh mặt capy của người đó, đặt trên nền màu nhận diện | Nhận ra ai. Game đã có sẵn 4 ảnh mặt, mockup dùng ô giữ chỗ |
| Tên | 105, 27 | 235×40 | `Capy Cam` | |
| Số xu | 105, 67 | 235×36 | `12 xu` | Số xu hiện có |

- **Hai bảng bên phải là bản soi gương:** avatar ở sát mép phải (257, 24), tên và số xu căn phải trong vùng x 16–251. Mục đích là **avatar luôn nằm về phía mép màn hình**.
- Bảng góc còn là **chỗ xúc xắc và đồng xu 3D bay ra**: khi một người tung, khối 3D xuất hiện từ phía sau bảng góc của người đó rồi rơi xuống sân.

**Các trạng thái của bảng** (cần thể hiện hết trong frame `Gameplay_PlayerStates`):

| Trạng thái | Khi nào | Hiện thế nào trong game hiện tại |
| :--- | :--- | :--- |
| Bình thường | | |
| **Đang được chiếu đèn** | Người này đang rút bài, đang đặt giá, đang tung xúc xắc hoặc đang được hỏi mua. Mỗi lúc chỉ đúng một bảng sáng | Viền sáng theo màu nhận diện, bao quanh bảng, phình ra 6px mỗi phía (368×137) |
| **Sắp đi tù** | Bị thẻ bài bắt đi tù từ vòng sau | Bảng chuyển sang dạng cảnh báo |
| **Đang ở tù** | Vòng này người đó bị nhốt | Cả bảng xám tối, avatar mất màu, chữ mờ. Không bao giờ có viền sáng. Chuyển qua lại từ từ trong 0,45 giây |

**Nhãn trạng thái (phần mới, game chưa hiện):** code đã có sẵn nội dung, nhưng chưa có chỗ trên bảng. Bạn chọn chỗ đặt, gắn với bảng góc, không che avatar, tên, số xu và không chạm sân. Mỗi lúc chỉ hiện **một** nhãn, theo thứ tự ưu tiên từ trên xuống. Không thuộc trường hợp nào thì ẩn.

| Ưu tiên | Trường hợp | Chữ |
| :---: | :--- | :--- |
| 1 | Đang ở tù | `Ở TÙ — CÒN 2 VÒNG` hoặc, ở vòng cuối, `ĐANG Ở TÙ — 0 XU` |
| 2 | Sắp đi tù | `SẼ ĐI TÙ 2 VÒNG` hoặc `SẼ ĐI TÙ VÒNG SAU` |
| 3 | Bị đóng băng lương vòng sau | `ĐÓNG BĂNG LƯƠNG` |
| 4 | Đang được cộng lương thêm | `+2 xu (3 vòng)`: số xu mỗi vòng, số vòng còn lại |

Trong code các nhãn đang bọc ngoặc vuông và có màu riêng. Đó là định dạng tạm, không bắt buộc.

**Hoạt ảnh số xu:** khi xu đổi, con số chạy từ số cũ tới số mới và nảy một nhịp. Cạnh ô số xu hiện chữ `+3` (được cộng) hoặc `-3` (bị trừ), bay lên khoảng 56px rồi mờ dần trong 1 giây. Được cộng thì đợi đồng xu bay tới (mục 7) rồi mới đếm.

### 4.2 Bảng tin sự kiện

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 360, 64 | 1200×132 | Trên-giữa |

**Công năng:** báo ngay chuyện vừa xảy ra trong ván.
- Hiện tối đa **3 dòng**. Dòng mới nhất nằm dưới cùng, chữ xếp từ trên xuống.
- Mỗi dòng sống 5 giây, mờ dần trong 1,2 giây cuối. Dòng cũ mờ hơn dòng mới nhất.
- Dòng mới hiện ngay lúc sự kiện xảy ra, không xếp hàng chờ dòng trước.
- Mỗi dòng mở đầu bằng một nhãn trong ngoặc vuông. Dòng có thể dài và xuống hàng.

Chữ mẫu:
```text
[LƯỢT] Tới lượt Capy Cam (BẠN) rút bài.
[ĐẤU GIÁ] Capy Xù nâng giá lên 5 xu!
[BẢO VẬT] Capy Cam đổ trúng 4 → nhận Bảo Vật #4 (3/6)!
[VÒNG 3] Bắt đầu vòng mới — tất cả nhận +2 xu.
[SẮP THẮNG] Capy Đại Gia đã có 5/6 bảo vật — chỉ còn 1 lá nữa!
[ĐẤU GIÁ] Capy Quý Phái hết giờ suy nghĩ → tự động bỏ cuộc.
```

### 4.3 Nhật ký ván đấu

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 1514, 280 | 380×520 | Phải-giữa |

**Công năng:** giữ **toàn bộ** lịch sử bảng tin từ đầu ván, để người chơi xem lại chuyện đã trôi khỏi bảng tin.

Gồm:
- **Tiêu đề:** `NHẬT KÝ VÁN ĐẤU`.
- **Danh sách dòng cuộn dọc.** Dòng mới nhất ở dưới cùng.
- **Thanh cuộn**, tự ẩn khi không cần.

Hành vi:
- Có dòng mới thì tự cuộn xuống đáy, **trừ khi** người chơi đang kéo lên đọc.
- Phần nhãn `[...]` ở đầu dòng được tô khác phần còn lại, để mắt lướt nhanh.

### 4.4 Nút MENU

| Vị trí | Cỡ | Neo | Chữ |
| :--- | :--- | :--- | :--- |
| 26, 512 | 150×56 | Trái-giữa | `MENU` |

**Công năng:** mở hộp hỏi thoát (mục 6.6). Có ở cả ván thường lẫn chế độ Hướng dẫn. Luôn nằm trên cùng, kể cả trên lớp phủ Hướng dẫn.

---

## 5. Dải giữa đáy: đấu giá và tung xúc xắc

Thanh đấu giá và bảng mời tung dùng chung dải giữa đáy và **thay phiên nhau**: bảng mời tung hay bảng Chợ đen hiện lên thì thanh đấu giá tạm ẩn. Nhờ vậy, mỗi lúc trên màn hình chỉ có một cụm nút.

### 5.1 Thanh đấu giá

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 630, 840 | 660×220 | Dưới-giữa |

**Công năng:** điều khiển và theo dõi phiên đấu giá. Hiện từ lúc lá bài được rút cho tới khi có người mua hoặc lá bị bỏ. Hiện suốt phiên, kể cả khi Bạn đang ở tù và không được đấu giá.

| Phần | Vị trí | Cỡ | Khi nào hiện | Nội dung mẫu |
| :--- | :--- | :--- | :--- | :--- |
| Dòng lượt | 640, 840 | 640×32 | Luôn | Lượt bot: `Đang chờ: Capy Xù đang suy nghĩ...` · Lượt bạn: `ĐẾN LƯỢT BẠN (Capy Cam)` |
| Ô thông tin giá | 750, 874 | 420×44 | Luôn | Nửa trái: `Giá hiện tại: 4 xu`. Nửa phải: `Trả cao nhất: Capy Xù`, hoặc `Chưa ai đặt giá` |
| Cụm điều khiển | 650, 920 | 620×140 | **Chỉ khi tới lượt Bạn** | Gồm ba phần ngay dưới |
| └ Thanh kéo chọn giá | 680, 935 | 410×26 | Lượt Bạn | Xem cách hoạt động bên dưới |
| └ Chữ mức nâng | 1110, 931 | 130×34 | Lượt Bạn, căn phải | `+2 xu`, hoặc `Giá sàn` ở lượt đặt đầu tiên |
| └ Nút Đặt giá | 708, 975 | 240×68 | Lượt Bạn | `Đặt 7 xu`: tổng số xu sẽ trả |
| └ Nút Bỏ cuộc | 972, 975 | 240×68 | Lượt Bạn | `Bỏ cuộc` |

**Thanh kéo chọn giá:**
- Thanh trải theo **cả túi tiền**, từ 0 tới số xu Bạn đang có.
- Đoạn từ 0 tới giá hiện tại bị **khoá**: vẫn thấy được nhưng phải phân biệt rõ là không chọn được.
- Núm đứng sẵn ở **mức tối thiểu**. Mức tối thiểu là giá hiện tại +1, hoặc đúng giá sàn nếu chưa ai đặt.
- Kéo sang phải được tới hết số xu. Kéo xuống dưới mức tối thiểu thì núm dội lại.
- Mỗi lượt, núm về lại mức tối thiểu.
- Chỉ có đúng một mức giá khả dĩ thì thanh vẫn hiện nhưng bị khoá.

**Không đủ xu cho mức tối thiểu:** ẩn thanh kéo, chữ mức nâng và nút Đặt giá. Chỉ còn nút Bỏ cuộc, dạt vào giữa (840, 975).

**Lượt đặt giá:** người vừa rút lá được đặt trước, sau đó lần lượt theo vòng. Bot nghĩ 3–5 giây mỗi lượt. Phiên kết thúc khi những người khác đều bỏ cuộc.

### 5.2 Đồng hồ đặt giá

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 840, 742 | 240×80 | Dưới-giữa (ngay trên thanh đấu giá) |

**Công năng:** đếm số giây còn lại trong lượt đặt giá của Bạn.
- **Chỉ hiện khi tới lượt Bạn.** Mỗi lượt có 18 giây.
- Hiện tại chỉ có con số. Code có sẵn chỗ cho một vòng tròn chạy theo thời gian, nhưng chưa dùng.
- Còn 3 giây thì chuyển sang trạng thái gấp và đập nhịp.
- Hết giờ thì game tự bấm Bỏ cuộc hộ, và bảng tin báo "hết giờ suy nghĩ".
- Màn Hướng dẫn có dẫn dắt: đồng hồ hiện nhưng đứng yên.

### 5.3 Bảng mời tung xúc xắc / đồng xu

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 630, 860 | 660×200 | Dưới-giữa |

**Công năng:** biến mỗi lượt tung thành một khoảnh khắc riêng. Bảng hiện trước **mỗi** lượt tung:
- tung tìm bảo vật,
- tung theo hiệu ứng thẻ Cơ hội,
- tung trong minigame, khi từng người lần lượt tung.

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Ai tung | 640, 860 | 640×44 | `Lượt tung của Capy Cam` |
| Đếm ngược | 860, 904 | 200×60 | `5` → `1`. Chỉ ở lượt Bạn |
| Nút tung | 780, 968 | 360×76 | `TUNG XÚC XẮC` hoặc `TUNG ĐỒNG XU`. Chỉ ở lượt Bạn |

- **Lượt Bạn:** có 5 giây để bấm, hết giờ thì game tự tung. Màn Hướng dẫn có dẫn dắt thì không đếm, chờ bấm.
- **Lượt bot:** chỉ hiện dòng "Lượt tung của …", không có nút và không đếm. Bảng dừng một nhịp ngắn rồi bot tự tung.
- Bấm xong, khối 3D bay ra từ sau bảng góc của người tung, lăn trên sân rồi nằm yên. **Kết quả xúc xắc đọc trên mặt khối 3D, không có bảng số.**

---

## 6. Bảng bật lên tạm thời

### 6.1 Kết quả tung đồng xu

| Vị trí | Cỡ | Neo |
| :--- | :--- | :--- |
| 730, 785 | 460×170 | Giữa (lệch xuống dưới) |

**Công năng:** báo SẤP hay NGỬA. Bảng hiện sau khi đồng xu 3D đã nằm yên (khoảng 2 giây sau khi tung), bật ra rồi giữ 1,8 giây.

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Tên người tung | 740, 786 | 440×38 | `Capy Xù` |
| Ô kết quả | 744, 824 | 92×92 | `SẤP` hoặc `NGỬA` |
| Dòng mô tả | 801, 907 | 370×44 | `Tung đồng xu` |

Mặt NGỬA của đồng xu 3D in hình capy, mặt SẤP in quả quýt. Bảng này hiện **chỉ dùng cho đồng xu**. Code còn chế độ hiện số xúc xắc nhưng đang tắt.

### 6.2 Phóng to lá bài

**Công năng:** lá bài nằm trên sân chỉ khoảng 146×175px, không đọc nổi phần mô tả hiệu ứng, nên cần phóng to.

**Khi nào mở:**
- Người chơi chạm vào lá bài giữa sân.
- Tự mở 3 giây khi thẻ Huyền bí vừa được lật sau đấu giá.

**Đóng:** chạm ra ngoài, hoặc phím Esc. Bảng bung ra khi mở và thu về khi đóng.

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Vùng bắt chạm | toàn màn hình | 1920×1080 | Chạm vào là đóng. Hiện tại **không** phủ tối, ván vẫn chạy phía sau |
| Lá bài phóng to | 690, 90 | 540×900 | Ảnh mặt thẻ (tỉ lệ 0,6, ảnh gốc 1620×2700). Mockup dùng ô giữ chỗ |
| Gợi ý | 700, 1008 | 520×40 | `Bấm ra ngoài để đóng` |

- Đang đấu giá thẻ Huyền bí thì hiện **mặt lưng**, vì mặt trước còn giấu.
- Ảnh thẻ Minigame vẽ nằm ngang, nên lá được xoay 90° khi phóng to.
- Thẻ chưa có ảnh (hiện còn 1 lá) thì hiện bằng chữ: loại thẻ (`THẺ CƠ HỘI`), tên, mô tả, giá (`Giá sàn: 4 xu`, hoặc `KÍCH HOẠT NGAY` với Minigame).

### 6.3 Chợ đen: hỏi mua riêng

**Công năng:** thẻ Cơ hội "Chợ đen" cho người mua quyền bốc thêm một lá và mua riêng lá đó với giá sàn. Đây là **quyền, không phải nghĩa vụ**, nên game phải hỏi.

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối, chặn chạm xuống sân |
| Tiêu đề | 360, 85 | 1200×50 | `CHỢ ĐEN — Capy Cam được quyền mua riêng` |
| Ảnh lá được chào | 798, 200 | 324×540 | Ảnh mặt thẻ, tỉ lệ 0,6 |
| Dòng chi tiết | 460, 758 | 1000×44 | `Phá két  •  Giá sàn 3 xu  (bạn có 9 xu)`. Không đủ xu thì: `Phá két  •  Giá sàn 3 xu  —  bạn chỉ có 2 xu` |
| Đếm ngược | 860, 804 | 200×56 | `12` → `1`. Còn 3 giây thì chuyển trạng thái gấp |
| Nút Mua | 670, 875 | 280×74 | `MUA — 3 XU`. Không đủ xu thì ghi `KHÔNG ĐỦ XU` và không bấm được |
| Nút Bỏ qua | 970, 875 | 280×74 | `BỎ QUA` |

- Hết giờ thì coi như **bỏ qua**. Game không bao giờ tự tiêu tiền của người chơi.
- Trong lúc hỏi, bảng góc của người được hỏi sáng viền, và thanh đấu giá tạm ẩn.
- **Bot được hỏi:** vẫn hiện bảng để người chơi theo dõi, nhưng không có nút và không đếm ngược.

### 6.4 Chọn mục tiêu

**Công năng:** một số thẻ Cơ hội bắt người mua chọn mục tiêu. Chỉ hiện khi người chọn là Bạn, bot thì tự chọn.

**Không có giới hạn thời gian và không có nút huỷ: phải chọn một.**

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối |
| Câu hỏi | 460, 390 | 1000×60 | 2 dòng: tên thẻ + yêu cầu. Ví dụ `CẢNH SÁT ĐÂY!` / `Chọn 1 đối thủ để bỏ tù ở vòng sau:` |
| Hàng lựa chọn | 480, 490 | 960×160 | Tối đa 6 nút, mỗi nút 140×150, cách nhau 16, căn giữa hàng |

Hai kiểu lựa chọn:
- **Chọn đối thủ** (tối đa 3 nút). Mỗi nút gồm tên, và dòng nhỏ bên dưới: `Capy Xù` / `2/6 bảo vật  •  7 xu`.
- **Chọn số bảo vật** (tối đa 6 nút). Mỗi nút: `Bảo vật #3`.

Câu hỏi của từng thẻ:

| Thẻ | Câu hỏi | Kiểu |
| :--- | :--- | :--- |
| Cảnh sát đây | `Chọn 1 đối thủ để bỏ tù ở vòng sau:` | Đối thủ |
| Mãi là bạn "tốt" | `Chọn 1 đối thủ để trừ 2 xu:` | Đối thủ |
| Phá két | `Chọn đối thủ để phá két (sau đó đổ xúc xắc):` | Đối thủ |
| Cướp kho bạc | `Chọn đối thủ để cướp (sau đó đổ xúc xắc):` | Đối thủ |
| Huỷ giao dịch | `Chọn đối thủ bị huỷ bảo vật:` rồi `Chọn bảo vật của Capy Xù để huỷ:` | Đối thủ, sau đó số bảo vật |
| Đóng băng tài khoản | `Chọn đối thủ bị chặn phát tiền vòng sau:` | Đối thủ |
| Máy gắp bảo vật | `Chọn 1 bảo vật bất kỳ để nhận ngay:` | Số bảo vật |
| Gán nợ | `Chọn đối thủ phải trả 6 xu thay bạn:` | Đối thủ |

Hiện ô câu hỏi chỉ cao 60px, không đủ cho 2 dòng.

### 6.5 Chiến thắng (ván thường)

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối |
| Lời chúc | 360, 420 | 1200×120 | 3 dòng: `CHIẾN THẮNG!` / `Capy Đại Gia` (tên người thắng, hiện bằng màu nhận diện của họ) / `Đã thu thập đủ 6 Bảo Vật!` |
| Nút Chơi lại | 840, 596 | 240×68 | `CHƠI LẠI`: mở ván mới 4 người |

- Ô lời chúc hiện chỉ cao 120px, không đủ cho 3 dòng.
- Chế độ Hướng dẫn **không** dùng bảng này mà dùng bảng kết quả riêng (mục 8.4).

### 6.6 Hỏi thoát (mở từ nút MENU)

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối |
| Hộp | 600, 375 | 720×330 | |
| Tiêu đề | 630, 415 | 660×60 | `Về màn hình chính?` |
| Giải thích | 630, 490 | 660×60 | `Ván đang chơi sẽ không được lưu.` |
| Nút Ở lại | 660, 597 | 280×72 | `Ở LẠI`: đóng hộp, chơi tiếp |
| Nút Về menu | 980, 597 | 280×72 | `VỀ MENU`: rời ván, về màn hình chính |

- Trong lúc hộp mở, ván đấu đứng yên.
- Đây là lớp trên cùng của màn hình.

---

## 7. Hoạt ảnh gắn với giao diện

Figma chỉ cần thể hiện một khoảnh khắc tĩnh của các hoạt ảnh này. Mục đích là chừa chỗ và có đủ hình cho chúng.

- **Xu bay.** Mỗi khi xu đổi chủ, các đồng xu nhỏ bay vòng cung:
  - Từ ô số xu của bảng góc người mất sang ô số xu của bảng góc người được.
  - Hoặc giữa bảng góc và **ngân hàng** ở tâm sân (960, 479): lương đầu vòng, trả tiền đấu giá, thẻ Mưa tiền.
  - Mỗi luồng tối đa 6 đồng.
  - Cần **một icon đồng xu nhỏ**. Game đang dùng tạm một ảnh mượn từ dự án khác.
- **Chữ +N / −N** cạnh ô số xu: xem mục 4.1.
- **Xúc xắc và đồng xu 3D** bay ra từ sau bảng góc của người tung: xem mục 5.3.

---

## 8. Lớp phủ Hướng dẫn (chỉ có ở chế độ Hướng dẫn)

Chế độ Hướng dẫn có 10 màn chơi với 1 bot. Ở các màn có dẫn dắt, lớp phủ này dắt người chơi từng bước.
- Lớp phủ nằm **trên mọi giao diện ván đấu**, chỉ dưới nút MENU và hộp hỏi thoát.
- Bên dưới vẫn là màn hình ván đấu bình thường, với 2 bảng góc: Bạn ở dưới-trái, bot ở trên-phải.

### 8.1 Nền tối khoét sáng

**Công năng:** chỉ cho người chơi đúng một chỗ.
- Phủ tối toàn màn hình, **trừ một ô chữ nhật** quanh đối tượng đang được nói tới. Ô này nới rộng 14px mỗi phía so với đối tượng.
- Quanh ô sáng có **khung nhấp nháy**, nằm ngoài ô 6px.
- Chỉ chạm được vào chỗ được chỉ.
- Ở bước chỉ cần bấm `TIẾP` thì chạm vào ô sáng cũng bị chặn, để khỏi bấm nhầm.
- Bước không chỉ vào đâu:
  - Nếu chờ bấm `TIẾP` thì phủ tối cả màn hình.
  - Nếu chờ một chuyện xảy ra (ví dụ bot đang nghĩ) thì không phủ tối, để người chơi còn xem ván.

Đối tượng có thể được khoét sáng:
- **Trên sân:** cả sân, capy của Bạn, khay của Bạn, chồng bài, lá bài giữa sân, capy của bot, khay của bot.
- **Giao diện ván đấu:** bảng góc của Bạn, ô số xu của Bạn, bảng góc của bot, bảng tin, nhật ký, đồng hồ đặt giá, thanh đấu giá, cụm điều khiển đấu giá, thanh kéo, nút Đặt giá, nút Bỏ cuộc, nút tung xúc xắc.

### 8.2 Bàn tay chỉ

| Cỡ | Công năng |
| :--- | :--- |
| 96×120 | Đầu ngón tay chạm mép ô sáng, nhún lên xuống 14px |

Tay nằm giữa ô sáng và bong bóng lời thoại. Bong bóng ở phía trên ô sáng thì tay lật ngược, chỉ xuống. Có bước không hiện tay.

### 8.3 Bong bóng lời thoại

Cỡ **780×270**. **Vị trí thay đổi theo đối tượng:**
- Bong bóng nằm phía trên hoặc phía dưới ô sáng, bên nào còn nhiều chỗ hơn thì chọn bên đó.
- Theo chiều ngang, bong bóng căn giữa theo ô sáng, nhưng luôn cách mép màn hình ít nhất 16px.
- Đối tượng to quá (ví dụ cả sân) thì bong bóng đè lên mép trong của ô sáng.
- Không có đối tượng: bong bóng nằm giữa màn hình (570, 405) nếu chờ `TIẾP`, hoặc sát đỉnh (570, 40) nếu đang chờ chuyện xảy ra.

| Phần | Vị trí trong bong bóng | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Tiêu đề màn | 40, 11 | 720×30 | `MÀN 1 · GIỚI THIỆU CÁC THÀNH PHẦN` |
| Lời thoại | 40, 47 | 720×130 | `Khay 6 ô của bạn. Mỗi ô là một bảo vật, đánh số từ 1 đến 6. Lấp đầy cả 6 ô là thắng!`. Chữ tự co khi dài, tối đa khoảng 4 dòng |
| Lời nhắc khi làm sai | 30, 208 | 490×44 | `Chưa đúng rồi — kéo thanh lên 5 xu rồi bấm Đặt giá.` Hiện 3 giây, bong bóng lắc nhẹ |
| Nút Tiếp | 558, 192 | 200×60 | `TIẾP`. Chỉ có ở bước chờ bấm Tiếp. Bước chờ thao tác (đặt giá, tung…) thì ẩn |

### 8.4 Popup đầu màn

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối |
| Hộp | 500, 280 | 920×520 | |
| Tiêu đề | 530, 312 | 860×64 | `MÀN 2 · CƠ CHẾ ĐẤU GIÁ` |
| Nội dung | 540, 381 | 840×290 | `Mục tiêu màn này: hiểu cách đấu giá.` / `Bạn sẽ gặp một lá quá đắt — học cách Bỏ cuộc. Sau đó là một lá vừa túi tiền — học cách trả cao hơn Capy Quý Phái để giành lấy nó.` |
| Nút | 810, 696 | 300×72 | `BẮT ĐẦU` |

Cùng popup này còn dùng cho câu `KHÁM PHÁ HOÀN TẤT!` / `Bạn đã xem hết các lá bài của màn này.` với nút `TIẾP TỤC`.

### 8.5 Bảng kết quả màn

| Phần | Vị trí | Cỡ | Nội dung |
| :--- | :--- | :--- | :--- |
| Nền phủ | toàn màn hình | 1920×1080 | Phủ tối |
| Hộp | 530, 270 | 860×540 | |
| Tiêu đề | 560, 305 | 800×90 | Thắng: `HOÀN THÀNH!`. Thua: `CHƯA VỀ NHẤT` |
| Phụ đề | 570, 398 | 780×80 | `Màn 2 · Cơ chế đấu giá`. Thua thì thêm dòng `Capy Quý Phái đã về nhất.` |
| Thưởng / ghi chú | 580, 505 | 760×110 | Thắng: `+100 Quýt`, có màn thì thêm `Mở khoá: …`. Thua: `Lần thử thứ 2.` (màn cuối: `Lần thử thứ 2. Thắng để nhận phần thưởng tốt nghiệp.`). Không có thì ẩn |
| Nút chính | 980, 690 | 300×76 | Thắng: `MÀN TIẾP` (màn cuối thì `VỀ DANH SÁCH`). Thua: `THỬ LẠI` |
| Nút phụ | 640, 690 | 300×76 | `VỀ DANH SÁCH`. Ẩn khi thắng màn cuối |

---

## 9. Danh sách frame cần dựng

Mọi frame cỡ 1920×1080, có lớp `Sân 3D (Unity dựng)` dưới cùng (mục 2, bước 4). "Nền ván" nghĩa là đủ 4 bảng góc, bảng tin 2–3 dòng, nhật ký có khoảng 8 dòng và nút MENU.

| Frame | Nội dung |
| :--- | :--- |
| `Gameplay_BotBidding` | Nền ván, bảng Capy Xù sáng viền. Thanh đấu giá ở lượt bot: chỉ có dòng lượt và ô thông tin giá |
| `Gameplay_YourBid` | Nền ván, bảng Bạn sáng viền. Thanh đấu giá ở lượt Bạn đủ tiền: thanh kéo với đoạn khoá, chữ `+2 xu`, nút `Đặt 7 xu`, nút `Bỏ cuộc`. Đồng hồ đặt giá ở trạng thái gấp (`3`) |
| `Gameplay_YourBid_CantAfford` | Như trên nhưng không đủ xu: chỉ còn nút `Bỏ cuộc` ở giữa |
| `Gameplay_RollPrompt` | Nền ván, bảng mời tung ở lượt Bạn: tên, số đếm `5`, nút `TUNG XÚC XẮC`. Thanh đấu giá ẩn |
| `Gameplay_RollPrompt_Bot` | Bảng mời tung ở lượt bot: chỉ có dòng `Lượt tung của Capy Xù` |
| `Gameplay_CoinResult` | Nền ván, bảng kết quả đồng xu `NGỬA` |
| `Gameplay_PlayerStates` | Nền ván, 4 bảng góc ở 4 trạng thái khác nhau: bình thường; đang sáng viền; sắp đi tù kèm nhãn; đang ở tù kèm nhãn. Một bảng có chữ `+3` đang bay lên, vài đồng xu đang bay từ tâm sân về |
| `Gameplay_CardZoom` | Nền ván, lá bài phóng to và dòng gợi ý |
| `Gameplay_BlackMarket` | Bảng Chợ đen, Bạn được hỏi, đủ xu |
| `Gameplay_TargetOpponent` | Chọn mục tiêu: câu hỏi Cảnh sát đây, 3 nút đối thủ |
| `Gameplay_TargetRelic` | Chọn mục tiêu: câu hỏi Máy gắp bảo vật, 6 nút số bảo vật |
| `Gameplay_Victory` | Bảng chiến thắng |
| `Gameplay_MenuConfirm` | Hộp hỏi thoát |
| `Tutorial_Step` | Nền ván Hướng dẫn (2 bảng góc), thanh đấu giá lượt Bạn. Khoét sáng nút Đặt giá, có bàn tay chỉ và bong bóng có lời nhắc làm sai |
| `Tutorial_StepNext` | Khoét sáng khay của Bạn, bong bóng có nút `TIẾP` |
| `Tutorial_Popup` | Popup đầu màn 2 |
| `Tutorial_Result_Win` | Bảng kết quả thắng, có thưởng, 2 nút |
| `Tutorial_Result_Lose` | Bảng kết quả thua, nút `THỬ LẠI` và `VỀ DANH SÁCH` |
