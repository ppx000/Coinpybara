# Coinpybara — Phương án chơi online (chốt 25/11/2026)

Trạng thái: **đã chốt phương án, chưa code.**

## 1. Quyết định đã chốt

| Mục | Chốt | Ghi chú |
|---|---|---|
| Mạng | **Firebase Cloud Functions** | Máy chủ quyết định mọi thứ: xáo bài, xúc xắc, đồng xu, đấu giá, đồng hồ. Máy người chơi chỉ gửi lệnh và phát hoạt ảnh. |
| Lưu trạng thái ván | **Realtime Database** | Tính tiền theo dung lượng tải về, không theo số lần ghi; có sẵn cơ chế biết ai rớt mạng (`onDisconnect`). |
| Phần thưởng | **Đợt đầu ván online chưa có thưởng** | Ví (Quýt, Ngọc…) hiện ở `PlayerPrefs` trên máy ([PlayerProfile.cs](../Assets/Scripts/Tutorial/PlayerProfile.cs)). Chuyển ví lên máy chủ là đợt riêng sau. |
| Vào phòng | **Phòng mã 6 số + Ghép nhanh** | Chờ lâu không đủ người thì bot vào thay. 2–4 người. |
| Rớt mạng / thoát | **Bot đánh thay, vào lại được** | Mở lại game khi ván còn chạy thì tự vào lại đúng ghế, lấy lại quyền điều khiển. |
| Giao diện online | **User làm Figma/HANDOFF** | Agent làm máy chủ + logic trước; giao diện đợi bản thiết kế. |
| Dừng ván | **Không dừng** | Mở pop-up trong ván không dừng thời gian (quy tắc đã có). |

Các phương án đã cân nhắc và bỏ:
- Photon Fusion: miễn phí đến 100 người cùng lúc, nhưng chủ phòng có thể gian lận.
- Máy chủ .NET riêng: phải tự vận hành máy chủ.

## 2. Kiến trúc

```
Máy người chơi (Unity)                    Firebase
──────────────────────                    ───────────────────────────────
Bấm Đặt giá / Pass / Chọn mục tiêu ──▶   Cloud Function (TypeScript)
                                            ├ kiểm lệnh có hợp lệ không
                                            ├ chạy luật, bốc ngẫu nhiên
                                            └ ghi sự kiện vào Realtime DB
Phát hoạt ảnh theo sự kiện  ◀──────────   /matches/{id}/events, /state
```

- **Lệnh vào:** `Bid`, `Pass`, `ChooseTarget`, `Roll`, `ClaimTimeout`.
- **Sự kiện ra:** `CardDrawn`, `BidPlaced`, `Passed`, `AuctionEnded`, `DiceRolled`, `CoinFlipped`, `TurnStarted`, `GameWon`…
- **Đồng hồ:** Functions không tự đếm giờ được. Máy chủ ghi **hạn chót** vào trạng thái ván. Hết giờ thì máy nào trong phòng cũng gửi được `ClaimTimeout`; máy chủ kiểm lại giờ rồi mới cho Pass hoặc chọn thay. Có thêm một hàm chạy định kỳ để dọn những ván mà mọi máy đều đã rời.
- **Hoạt ảnh:** mỗi máy tự phát. Máy chủ chỉ cho một khoảng chờ cố định giữa các bước, không chờ từng máy.
- **Bot:** máy chủ chạy AI bot cho ghế trống và ghế rớt mạng.

### Hai bộ luật
- **Bản C#:** dùng cho chơi offline với bot và màn Hướng dẫn (bộ bài và nước đi bot đã soạn sẵn).
- **Bản TypeScript:** dùng cho online.

Để hai bản không lệch nhau, cả hai dùng chung **bộ ván mẫu**: cùng hạt giống và cùng chuỗi lệnh thì phải ra cùng chuỗi sự kiện. Sửa luật ở một bên thì bộ ván mẫu phải qua ở cả hai bên.

## 3. Code hiện tại cần đổi

| Hiện trạng | Đổi thành |
|---|---|
| Luật nằm trong singleton MonoBehaviour và coroutine (`GameManager`, `AuctionManager`, `CardResolver`, `TurnManager`) | Lõi luật C# thuần (không dùng MonoBehaviour): nhận lệnh, trả sự kiện |
| Lượt sau phải chờ hoạt ảnh xong (`WaitForPresentation`, `PresentationGate`) | Lõi không chờ hoạt ảnh; phần hình ảnh đọc sự kiện rồi tự phát |
| Bốc ngẫu nhiên rải ở 6 chỗ: `DeckManager` (xáo bài), `DiceManager`, `CoinFlipManager`, `CardResolver` (2 chỗ), `PlayerController` | Một máy ngẫu nhiên chung, có hạt giống |
| Ghế 0 mặc định là người thật (`ai: i > 0`) | Ghế nào cũng có thể là người thật, bot hoặc người ở máy khác |

## 4. Thứ tự làm

1. **Tách lõi luật C#** và gom về một máy ngẫu nhiên có hạt giống. Chưa đụng tới mạng. Chơi offline với bot và màn Hướng dẫn phải chạy y như cũ, nên user phải chạy thử Unity xong mới sang đợt 2.
2. **Luật bản TypeScript** trong Cloud Functions, kèm bộ ván mẫu so khớp với bản C#.
3. **Phòng:** tạo phòng có mã, Ghép nhanh, bot vào thay khi thiếu người, đồng hồ hạn chót, bot đánh thay khi rớt mạng, vào lại ván.
4. **Phía máy người chơi:** gửi lệnh lên, nhận sự kiện về rồi phát hoạt ảnh bằng hình ảnh đang có.
5. **Giao diện online** theo HANDOFF của user: nút vào online ở màn hình chính, ô nhập mã phòng, phòng chờ, chỉ báo mạng trong ván.
6. *(Đợt riêng, sau này)* Chuyển ví lên máy chủ, cộng thưởng cho ván online.

## 5. User tự làm trên Firebase (trước đợt 3)

- [ ] Nâng dự án lên **gói Blaze** (phải gắn thẻ thanh toán). Phần miễn phí vẫn giữ: khoảng 2 triệu lần gọi hàm mỗi tháng; vượt mức thì **bị tính tiền chứ không bị tắt**.
- [ ] Đặt **Budget alert** trong Google Cloud Billing (ví dụ 1 USD). Alert chỉ gửi email, **không tự chặn chi tiêu**.
- [ ] Bật **Realtime Database**.
- [ ] Cài **Node.js** và **Firebase CLI** trên máy. Agent sẽ viết hướng dẫn từng bước khi tới lúc.

Giá và quota có thể thay đổi; xem lại trên <https://firebase.google.com/pricing> trước khi nâng gói.
