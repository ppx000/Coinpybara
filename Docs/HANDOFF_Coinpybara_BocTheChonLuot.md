# Bàn giao: Bốc thẻ chọn lượt đầu ván — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 29/11/2026. Cách làm việc với user, các bẫy kỹ thuật và cách kiểm biên dịch: xem `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md` mục 1 (đề xuất trước làm sau, hỏi từng câu, không tự thêm thứ không được yêu cầu, user tự bấm menu dựng scene, báo "chưa chạy thử trong Unity"…).
>
> Canvas mockup user đã chốt: https://claude.ai/artifact/DVZge4nnV5nJ4ErdJgi6NJ
> Mã nguồn bản cuối chép ở **`Docs/boc-the-mockup/`** (6 file `.dc.html` + `canvas.json`).
>
> **Đọc mockup thế nào:**
> - Khung 2145×965 đơn vị Canvas (màn 20:9), như các mockup trước.
> - `Main.dc.html` chạy được cả luồng (có hẹn giờ, bot chọn thẻ, chọn hộ, lật, đóng). Đây là nguồn đúng cho **nhịp thời gian và hiệu ứng**.
> - `B01`, `B02`, `B03`, `B05`, `B06` là màn tĩnh từng trạng thái, user đã tự sửa trên đó. Đây là nguồn đúng cho **bố cục và chữ**. Hai nguồn đang khớp nhau.
> - Nền là **ảnh chụp** bàn chơi 4 người (chỉ minh hoạ, trong game là scene thật). Tên người, avatar, số trên thẻ là dữ liệu giả.
> - Không làm trong game: nút "Xem lại (chỉ trong mockup)" và panel Tweaks (`players`, `afk`) của `Main.dc.html`.
> - Link `/_blob/...` không mở được ngoài Claude. Bảng đổi ở mục 7.

---

## 1. Việc cần làm

Ván vừa vào (ghép trận xong, Loading xong) thì hiện **pop-up bốc thẻ**: n thẻ úp, n = số người trong ván. Mỗi người chọn một thẻ. Người bốc được **số 1** (nhỏ nhất) đi lượt đầu, sau đó đi **theo vòng bàn** như hiện nay. Hết giờ mà ai chưa chọn thì hệ thống chọn hộ.

## 2. User đã chốt

| Việc | Chốt |
|---|---|
| Số thẻ | Bằng số người trong ván (2 / 3 / 4). Thẻ đánh số **1 … n**, xáo ngẫu nhiên, không trùng |
| Chọn thẻ | **Mọi người chọn cùng lúc**, chung một đồng hồ. Mỗi người chọn đúng 1 thẻ, thẻ đã có người chọn thì người khác không chọn được |
| Thời gian chọn | **5 giây** |
| Đã chọn nhưng chưa lật | Thẻ **vẫn úp**, nhô lên 14, có viền màu (mình cam, người khác xanh). Dưới thẻ hiện avatar + tên người chọn. Mọi người thấy ai đã chọn thẻ nào, **không ai thấy số** |
| Khi nào lật | **Chỉ khi cả bàn đã chọn xong, hoặc hết 5 giây.** Lật **tất cả cùng lúc** |
| Hết giờ | Ai chưa chọn thì hệ thống chọn ngẫu nhiên một thẻ còn lại cho người đó, rồi lật cùng lúc với mọi thẻ. **Không** có chữ "chọn hộ" (user đã xoá) |
| Kết quả | Lật ra là **highlight người số 1 ngay**: thẻ số 1 sáng vàng + nhãn "ĐI TRƯỚC", các thẻ khác mờ, tiêu đề đổi thành tên người đi trước |
| Đóng pop-up | Giữ **1 giây** sau khi lật, rồi chạy hiệu ứng đóng (~0,55 giây) |
| Thứ tự lượt | Người số 1 đi đầu, rồi **theo vòng bàn** (thứ tự ghế hiện nay), **không** theo các số 2, 3, 4. Áp dụng cho **mọi vòng** của ván |
| Đã bỏ (user xoá trên mockup) | Dòng chữ phụ dưới tiêu đề; ô "Còn x giây" (chỉ giữ thanh thời gian); chữ "Hết giờ · chọn hộ"; dải "THỨ TỰ LƯỢT"; số thứ tự lượt gắn cạnh bảng tên trên bàn |

## 3. Nhịp thời gian (theo `Main.dc.html`)

```
Mở pop-up ── 0 → 5 s: chọn thẻ (thanh thời gian co dần; còn ≤ 3 s thì đỏ)
          │   cả bàn chọn xong trước 5 s → kết thúc sớm
          ▼
Lật tất cả thẻ (0,6 s) + highlight số 1 NGAY lúc bắt đầu lật, tiêu đề đổi
          │   giữ 1 s (tính từ lúc lật)
          ▼
Hiệu ứng đóng ~0,55 s ──► thông báo "{tên} đi lượt đầu tiên!" ──► ván chạy (xáo bài, vòng 1…)
```

Từ lúc lật tới lúc pop-up tắt hẳn ≈ **1,55 giây**.

## 4. Bố cục và hình

Mọi thứ nằm trên **lớp tối** `rgba(10,20,46,0.64)` phủ cả màn. Cả khối (tiêu đề → thanh → hàng thẻ) **căn giữa theo chiều dọc và ngang**. Các màn không có thanh thời gian (lúc lật) vẫn **giữ chỗ trống** đúng bằng thanh, để hàng thẻ không nhảy lên xuống.

### 4.1 Tiêu đề
- Font Baloo 2, 76px, đậm 800, chữ trắng viền `#1E3A5F` 7 (kiểu `.ol` như các màn trước), cách chữ 1.
- Đang chọn: **BỐC THẺ CHỌN LƯỢT**.
- Đã lật: **{TÊN NGƯỜI SỐ 1 IN HOA} ĐI TRƯỚC!** (vd. "CAPY XÙ ĐI TRƯỚC!"). Mình bốc số 1 thì **BẠN ĐI TRƯỚC!**

### 4.2 Thanh thời gian
- Cách tiêu đề 24. Rộng 560, cao 18, bo 9. Rãnh trắng 22%.
- Phần còn lại: gradient ngang `#FFD54A → #FF9F2E`; còn ≤ 3 giây đổi `#FF8FA3 → #E5485F`. Co dần theo thời gian còn lại.
- Không có số giây, không có icon.

### 4.3 Hàng thẻ
- Cách thanh 50. Thẻ **250×416**, bo 22, cách nhau 60, căn giữa. Bóng đặc `0 10 0 rgba(10,20,46,0.5)`.
- **Mặt lưng:** ảnh `Assets/Resources/CardsRounded/BACK_Normal.png` (lưng thẻ thường, nên dùng mặt lưng người chơi đang diện nếu có sẵn hàm lấy — **hỏi user**, mục 6).
- **Đã có người chọn (chưa lật):** nhô lên 14, viền 7 quanh thẻ: mình `#FF9F2E`, người khác `#6EC6FF`.
- **Mặt số** (chưa có asset, vẽ bằng UI hoặc làm texture):
  - nền gradient dọc `#FFFFFF → #FFF4DE (60%) → #FFE7BD`, viền 6 trắng (thẻ của mình viền `#FFB547`);
  - số giữa 220px đậm 800 màu `#FF9F2E` viền `#1E3A5F` 12;
  - số nhỏ ở góc trên trái (cách 20, 10) và góc dưới phải xoay 180°, 44px đậm 800 `#1E3A5F`.
- **Lật:** xoay quanh trục Y 0,6 giây, đường cong `cubic-bezier(.3,1.35,.5,1)` (hơi nảy). Tất cả thẻ lật cùng lúc.
- **Thẻ số 1:** phóng 1,06, viền `#FFD54A`, quầng sáng vàng `0 0 60 16 rgba(255,213,74,0.7)`. Nhãn **ĐI TRƯỚC** đè mép trên thẻ (top −34): viên gradient `#FFE27A → #FFC21A`, viền 4 + độ dày 5 `#C98400`, chữ 28px đậm `#1E3A5F`.
- **Các thẻ khác khi đã có kết quả:** mờ 45%, giảm bão hoà màu 50%.

### 4.4 Ô tên dưới thẻ (cách thẻ 22)
- **Chưa ai chọn:** viên 230×66, bo 33, viền đứt 3 trắng 45%, chữ **"Chưa ai chọn"** 24px đậm 700 trắng 75%.
- **Đã có người chọn:** viên cao 66, bo 33, đệm trái 6 phải 22, độ dày `0 5 0 rgba(10,20,46,0.4)`. Avatar tròn 54 viền trắng 3 + tên 26px đậm 800 trắng.
  - Của **mình**: nền cam `#FFD27A → #FF9F2E → #F28A12`, viền 3 `#C96A0C`, **tên thật** (không ghi "Bạn").
  - Người khác: nền xanh đậm `#24477A → #1E3A5F`, viền 3 `#6EC6FF`.
  - Bot giấu kín hiện y như người.

### 4.5 Hiệu ứng đóng (~0,55 giây)
- Cả khối: phóng nhẹ 1 → 1,04 (30% đầu), rồi thu về 0,7 và mờ hẳn; 0,45 giây, ease-in.
- Lớp tối: mờ dần 0,35 giây, **trễ 0,2 giây** sau khối, để bàn chơi hiện ra sau cùng.

### 4.6 Thông báo sau khi đóng (`B06_VaoVan`)
- Viên giữa màn hình: đệm 18×44, bo 30, nền `#24477A → #1E3A5F`, viền 4 `#6EC6FF`, độ dày `0 6 0 rgba(10,20,46,0.35)`. Chữ 34px đậm 800 trắng: **"{tên} đi lượt đầu tiên!"**, tên màu `#FFD54A`.
- Thời gian hiện và cách tắt: **chưa chốt** (mục 6).

## 5. Gợi ý kỹ thuật (đề xuất cho user trước khi làm — có thay đổi kiến trúc)

### 5.1 Đổi người đi đầu mà không đụng lõi luật
`MatchConfig.seats` (C# `MatchEngine` và TS `Server/worker/src/rules`) đã là "id ghế **theo thứ tự lượt**", vòng nào cũng đi từ `seats[0]`. Nên chỉ cần **xoay danh sách** để người số 1 đứng đầu, giữ nguyên vòng bàn:

```
seats gốc (vòng bàn) = [0, 1, 2, 3], người số 1 ngồi ghế 2  →  seats = [2, 3, 0, 1]
```

- Lõi luật không đổi → bộ ván mẫu C# ↔ TS (`Server/golden`) vẫn khớp.
- Luật "người đầu tiên theo thứ tự lượt đủ bảo vật thì thắng" cũng xoay theo, đúng với tinh thần "đi trước". Nêu cho user biết.
- **Phải kiểm chỗ ghép theo vị trí trong danh sách thay vì theo id.** Đã thấy:
  - `GameManager.StartOnlineMatch`: `list[i].playerName = match.players[i].name` ghép theo chỉ số → xoay seats là lệch tên/nhân vật. Đổi sang ghép theo id ghế.
  - `GameManager.StartNewMatch`: `ai: id > 0`, `Dice3DView` `playerId == 0`, `QuestGameTracker.HumanSeat` dùng **id** → không ảnh hưởng.
  - Còn chỗ nào khác thì rà thêm.

### 5.2 Ai quyết định số và lượt chọn
- **Máy chủ** (`MatchHost`) phải là bên chia số (theo `seed`, để lưu / dựng lại ván ra y hệt), nhận lượt chọn, xử người chọn trùng (ai tới trước được), tự chọn hộ khi hết giờ, rồi mới tạo lõi luật với `seats` đã xoay.
  - Hiện `MatchHost` tạo `MatchEngine` ngay trong constructor và `engine.start()` ngay ở `create()`. Cần dời việc tạo lõi luật xuống **sau** giai đoạn bốc thẻ, và lưu kết quả (người đi đầu / thứ tự) vào `MatchRecord` để `load()` phát lại đúng.
  - Giai đoạn bốc thẻ bắt đầu khi giờ chờ vào bàn kết thúc (mọi người thật đã kết nối, hoặc hết `START_GRACE_MS` 15 giây).
  - **Không gửi số trên thẻ cho máy khách trước lúc lật**, chỉ gửi "ghế X đã chọn thẻ Y". Gửi số sớm là lộ (đúng chuyện môn An toàn game).
  - Ghế bot / rớt mạng / chưa vào kịp: bot giấu kín nên chọn ở thời điểm ngẫu nhiên trong 5 giây như người (mockup: 1,4 / 2,9 / 4,4 giây xáo thứ tự); ghế không có ai thì chọn hộ lúc hết giờ. Cách chọn giờ cho bot **hỏi user**.
  - `pacing.ts`: cộng thời gian giai đoạn bốc thẻ (≤ 5 s + 1 s + 0,55 s) vào trước lượt đầu.
  - Thêm tin nhắn vào `protocol.ts` (bắt đầu bốc + hạn chót, ai đã chọn thẻ nào, kết quả lật + thứ tự). Tên tuỳ chọn.
- **Bản giả** (Unity chưa nối máy chủ — đợt 4): `GameManager.StartOnlineMatch` / `LocalMatchService` tự làm giai đoạn này trên máy (bot chọn ngẫu nhiên như mockup), xong mới `StartNewMatch` với `seats` đã xoay.

### 5.3 Giao diện
- Pop-up là Canvas riêng (prefab trong `Resources/Online/…`), dựng bằng builder + menu Editor như các màn online khác (`OnlineBuilder` / `OnlineKit`). Mỗi menu làm một việc.
- Màn hình cảm ứng không có hover: thẻ chọn được không cần hiệu ứng nhô khi rê (mockup có, chỉ cho chuột).

## 6. Chưa chốt — hỏi user từng câu trước khi làm

1. **Chơi với máy và Hướng dẫn** có màn bốc thẻ không? Mockup giả định **chỉ ván online**. Hướng dẫn có kịch bản cố định nên nhiều khả năng không.
2. **Thông báo "{tên} đi lượt đầu tiên!"** hiện bao lâu, tự mờ như thông báo nhỏ tự mờ (`FadeToast`, mục 4 HANDOFF Chơi online bản 2) hay kiểu khác? Có giữ không?
3. **Ngưỡng đỏ của thanh thời gian:** đang là ≤ 3 giây trên tổng 5 giây (đỏ hơn nửa thời gian). Đã hỏi user có muốn đổi thành 2 giây cuối không, user chưa trả lời.
4. **Mặt lưng thẻ:** lưng thẻ thường cố định, hay lưng thẻ người chơi đang diện (Shop có bán bộ lưng)?
5. **Bấm trúng thẻ người khác vừa lấy** (hai người bấm gần như cùng lúc): máy khách hiện thẻ nhô lên ngay rồi bị trả lại, hay chờ máy chủ xác nhận mới nhô? Có cần báo gì không?
6. **Rớt mạng / vào lại giữa lúc bốc thẻ:** vào lại thì thấy lại pop-up (nếu còn giờ) hay vào thẳng ván với kết quả đã có?
7. **Bot giấu kín chọn lúc nào** (mục 5.2).

## 7. Đổi link ảnh trong mockup sang file project

| Link trong mockup | File trong project |
|---|---|
| `/_blob/337e091a1d7ba01027d84df034c156dc` | Ảnh chụp bàn chơi 4 người — chỉ minh hoạ, trong game là scene thật |
| `/_blob/2624508f378131eb566175859bbd8918` | `Assets/Resources/CardsRounded/BACK_Normal.png` |
| `/_blob/80fe0968bff943838f630982d8f6f26c` | `Assets/Resources/Avatars/Avatar_char_char_capy_ca.png` (Capy Cam — mình) |
| `/_blob/3b7ae8fe139dc59c9a3acbb13571d076` | `Assets/Resources/Avatars/Avatar_char_char_bumblebara.png` (Capy Xù) |
| `/_blob/57752f5e5ae6cb7b5665f6a079c02ff0` | `Assets/Resources/Avatars/Avatar_char_char_capy_vit.png` (Capy Quý Phái) |
| `/_blob/53e88d10e9530f3883261e78ccaea225` | `Assets/Resources/Avatars/Avatar_char_char_capy_ca_sau.png` (Capy Đại Gia) |

Avatar trong game lấy theo nhân vật đang diện của từng người, như màn Ghép bàn.

## 8. Các màn trong `Docs/boc-the-mockup/`

| File | Màn |
|---|---|
| `Main.dc.html` | Chạy thử cả luồng (nhịp thời gian, hiệu ứng, chọn hộ) |
| `B01_MoiVao.dc.html` | 01 · Mới vào: n thẻ úp, thanh đầy |
| `B02_DangChon.dc.html` | 02 · Mình và Capy Xù đã chọn, thẻ vẫn úp, còn 4 giây |
| `B03_SapHetGio.dc.html` | 03 · Còn 2 giây, thanh đỏ, một người chưa chọn |
| `B05_KetQua.dc.html` | 04 · Đã lật: Capy Xù số 1 sáng, các thẻ khác mờ (giữ 1 giây rồi đóng) |
| `B06_VaoVan.dc.html` | 05 · Pop-up đã đóng, thông báo người đi đầu |

Xong việc thì thêm **Phụ lục** tiếp theo vào `Docs/walkthrough.md` (hiện tới Phụ lục 45).
