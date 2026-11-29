# Coinpybara — Phương án chơi online

Chốt 25/11/2026, **đổi chỗ chạy máy chủ sang Cloudflare ngày 28/11/2026**. Lý do: nâng Firebase lên gói Blaze đòi trả trước 800k; gói Cloudflare Workers Free không thu phí, không cần thẻ.

Trạng thái 29/11/2026:
- Đợt 1 xong: tách lõi luật C# (Phụ lục 43).
- Đợt 2 xong: lõi luật TypeScript + bộ ván mẫu so khớp (Phụ lục 44, [Server/README.md](../Server/README.md)).
- Đợt 3 xong: máy chủ Cloudflare chạy thử trên máy (Phụ lục 45, 46), **chưa deploy**.
- Đợt 4 xong: Unity nối máy chủ thật (Phụ lục 50).
- Giao diện online (đợt 5) đã có (Phụ lục 42), nay chạy trên máy chủ thật.
- 29/11/2026 user chốt **mọi ván chạy luật trên máy chủ**, kể cả Chơi với máy và Hướng dẫn (Docs/HANDOFF_Coinpybara_LuatChayMayChu.md, Phụ lục 49–52). Bản luật C# và các bản giả online đã bỏ.

## 1. Quyết định đã chốt

| Mục | Chốt | Ghi chú |
|---|---|---|
| Máy chủ | **Cloudflare Workers + Durable Objects, gói Free** (28/11) | Máy chủ quyết định mọi thứ: xáo bài, xúc xắc, đồng xu, đấu giá, đồng hồ, bot. Máy người chơi chỉ gửi lệnh và phát hoạt ảnh. Vượt hạn mức ngày thì yêu cầu bị từ chối, không bị tính tiền. Tài khoản: `coinpybara.workers.dev` |
| Đăng nhập | **Firebase Auth** (gói Spark miễn phí, đang chạy) | Máy chủ Cloudflare kiểm "vé" đăng nhập Firebase (ID token) |
| Lưu trạng thái ván | **Trong Durable Object của từng ván** | Lưu hạt giống, cấu hình và chuỗi lệnh; thức dậy thì phát lại để dựng ván |
| Phần thưởng | **Đợt đầu ván online chưa có thưởng** | Ví (Quýt, Ngọc…) vẫn ở `PlayerPrefs` trên máy. Chuyển ví lên máy chủ là đợt riêng sau |
| Vào phòng | **Phòng mã 6 số + Ghép nhanh** | Ghép nhanh tìm người thật **30 giây**, chưa đủ thì bot giấu kín (tên người, không nhãn) vào ghế trống. 2–4 người |
| Rớt mạng / thoát | **Bot đánh thay, vào lại được** | Kết nối lại cùng tài khoản thì lấy lại ghế |
| Đồng hồ | **Máy chủ tự hẹn giờ** | Đặt giá 18 s, tung 5 s, Chợ đen 12 s như offline. Online thêm: Chọn đối thủ / Chọn bảo vật **15 s** rồi máy chủ chọn hộ như bot |
| Giao diện online | User làm Figma/HANDOFF | Đã làm, chạy trên máy chủ thật |
| Dừng ván | **Không dừng** | Mở pop-up trong ván không dừng thời gian |

Các phương án đã cân nhắc và bỏ:
- Photon Fusion: chủ phòng có thể gian lận.
- Máy chủ .NET riêng: phải tự vận hành máy chủ.
- Firebase Cloud Functions + Realtime DB: phải lên gói Blaze, trả trước 800k (28/11).

## 2. Kiến trúc

```
Unity ──WebSocket──▶ Worker coinpybara.workers.dev
                       ├ kiểm vé đăng nhập Firebase
                       ├ Player   (Durable Object, mỗi tài khoản một cái): khoá ghép trận, ván đang chơi
                       ├ Room     (mỗi mã phòng một cái): ghế, sẵn sàng, chat, mời ra, thêm bot, hết hạn 10 phút
                       ├ Matchmaker (một cái chung): Ghép nhanh 2/3/4 người, chờ 30 s rồi thêm bot, xác nhận 15 s, khoá 5/10/20/30 phút
                       └ Match    (mỗi ván một cái): chạy lõi luật TS, phát sự kiện, hẹn giờ, bot thay
```

- **Lệnh vào:** đúng các `Command` của lõi luật (Bid, Pass, Roll, Flip, ChooseOpponent, ChooseRelic, OfferBuy).
- **Sự kiện ra:** đúng các `MatchEvent` của lõi luật, kèm số thứ tự để máy vào lại biết tua tới đâu.
- **Hoạt ảnh:** mỗi máy tự phát. Máy chủ ước thời gian hoạt ảnh của từng bước (giống các nhịp chờ của `GameManager`) rồi mới tính giờ cho người kế tiếp.
- **Bot:** máy chủ chạy BotBrain cho ghế bot, ghế rớt mạng và ghế đã rời ván.

### Một bộ luật (từ 29/11/2026)
- **Bản TypeScript** (`Server/worker/src/rules/`) chạy luật cho mọi ván: Chơi với máy, Hướng dẫn, online.
- Unity không còn luật, chỉ gửi lệnh và phát sự kiện. Bảng thẻ để hiển thị do máy chủ xuất ra (`npm run catalog`).
- **Bộ ván mẫu** `Server/golden/` do chính bản TS sinh, để bắt đổi luật ngoài ý muốn. Cố ý đổi luật thì sinh lại (xem Server/README.md).

## 3. Thứ tự làm

1. ✅ **Tách lõi luật C#** và gom về một máy ngẫu nhiên có hạt giống. (Bản C# đã bỏ ngày 29/11/2026.)
2. ✅ **Luật bản TypeScript**, kèm bộ ván mẫu so khớp với bản C#.
3. ✅ **Máy chủ Cloudflare:** phòng có mã, Ghép nhanh, bot vào thay khi thiếu người, đồng hồ, bot đánh thay khi rớt mạng, vào lại ván. Chạy thử trên máy bằng `wrangler dev`.
4. ✅ **Phía Unity:** thay các dịch vụ bản giả (`Local*Service`) bằng bản nối máy chủ; gửi lệnh lên, nhận sự kiện về rồi phát hoạt ảnh bằng hình ảnh đang có. Bản giả đã xoá.
5. ✅ **Giao diện online** theo HANDOFF.
6. *(Đợt riêng, sau này)* Chuyển ví lên máy chủ, cộng thưởng cho ván online; hồ sơ người khác lấy từ máy chủ.

## 4. Việc trên tài khoản

- [x] Tạo tài khoản Cloudflare, gói **Workers Free**, không gắn thẻ, bật xác thực 2 lớp, tên miền con `coinpybara.workers.dev` (28/11).
- [x] Cài **Node.js** (28/11, bản zip v26.13.1 trong `%LOCALAPPDATA%\Programs`).
- [ ] Đăng nhập Wrangler (`npx wrangler login`, mở trình duyệt để bấm cho phép) khi deploy lần đầu.

Hạn mức gói Free (28/11/2026):
- 100.000 lượt gọi mỗi ngày;
- 10 ms CPU mỗi lượt;
- Durable Objects 100.000 lượt mỗi ngày.

Hạn mức đặt lại lúc 7 giờ sáng giờ Việt Nam. Xem lại ở <https://developers.cloudflare.com/workers/platform/limits/>.
