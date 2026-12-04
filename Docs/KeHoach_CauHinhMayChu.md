# Kế hoạch: cấu hình trên máy chủ + thống kê người chơi

Mục tiêu: chỉnh số liệu game trên máy chủ **không build lại app, không deploy**; sau đó xem thống kê người chơi. Bắt đầu 04/12/2026 (sau ChotLoi_04-12). **Trạng thái: chờ user duyệt kế hoạch.**

## Quyết định đã chốt (hỏi từng câu, 04/12)
1. **Phạm vi chỉnh được:**
   - Cả bảng Cửa hàng: giá món, ưu đãi, Rung Cây (tỉ lệ, ngày, giá 1/10 lượt, bảo hiểm, quy đổi trùng), quà 7 ngày, gói Nạp.
   - Nhiệm vụ + thành tựu: thưởng, mốc.
   - Thêm (user chọn từ đề xuất): quà thư chào mừng / liên kết (số Ngọc + chữ thư); thưởng Quýt màn Hướng dẫn; ghép bàn — chờ bao lâu thì thêm máy (đang 30 s); bật/tắt bảo trì + bản app thấp nhất (đang là biến môi trường, phải deploy).
   - Ý tưởng chưa chọn: gửi thư + quà cho mọi người (tính năng mới).
2. **Chỉnh bằng: sửa thẳng trên trang Cloudflare** (Workers KV). Máy chủ tự kiểm — sai thì không dùng, chạy tiếp bản đúng gần nhất và báo lỗi.
3. **Có hiệu lực:** máy chủ áp sau ~1 phút; app tải lúc vào game + mỗi lần mở Cửa hàng / Rung Cây / Nhiệm vụ (không đổi thì không tải lại). Mua đúng lúc đổi giá → "Giá món này vừa đổi" rồi hiện giá mới.
4. **Món mới hoàn toàn vẫn phải build app** — thêm cờ ẩn/hiện để cài sẵn món vào app rồi bật sau.
5. **Lịch sử:** máy chủ tự cất bản cũ mỗi lần đổi (30 bản gần nhất).
6. **Thống kê: làm cả hai** — Firebase Analytics trong app (người chơi mỗi ngày, giữ chân 1/7/30 ngày, quốc gia, máy, bỏ ở màn nào) + máy chủ Cloudflare ghi số kinh tế / ván đấu chính xác, xem ở **trang thống kê riêng có mật khẩu** (chỉ xem). Phải khai báo thu thập dữ liệu trên Google Play.
7. **Thứ tự: cấu hình trước**, thống kê sau.

## Cách dùng khi xong (người chỉnh thấy gì)
Trang Cloudflare ▸ Workers KV ▸ `coinpybara-config` có các khoá, mỗi khoá một đoạn JSON **chỉ chứa số / chữ chỉnh được** (món nào tồn tại, loại nhiệm vụ, luật Hướng dẫn… vẫn nằm trong code):

| Khoá | Chỉnh gì |
|---|---|
| `shop` | giá từng món, ẩn/hiện món, ưu đãi (món nào, ngày bắt đầu, chu kỳ), quà 7 ngày, gói Nạp (số Ngọc, x2 lần đầu) |
| `gacha` | ngày mở, số ngày, giá 1 / 10 lượt, món giới hạn + món thường + Quýt và tỉ lệ từng loại, bảo hiểm, Quýt quy đổi trùng |
| `quests` | mốc + thưởng nhiệm vụ Hằng ngày / Hành trình, rương điểm |
| `achievements` | mốc + thưởng từng thành tựu |
| `rewards` | Quýt thắng từng màn Hướng dẫn; quà thư chào mừng / liên kết (Ngọc, tiêu đề, nội dung) |
| `matchmaking` | số giây chờ trước khi thêm máy |
| `maintenance` | bảo trì tới lúc nào (trống = không bảo trì), bản app thấp nhất |
| `_status` | **máy chủ ghi** — "Đang áp bản lúc …" hoặc lỗi tiếng Việt chỉ đúng chỗ sai (vd `shop: giá dice_bac_ha âm`) |
| `_history:…` | **máy chủ ghi** — bản cũ kèm giờ, 30 bản mỗi khoá; muốn quay lại thì chép dán vào khoá chính |

## Các đợt
### Đợt 1 — Máy chủ đọc cấu hình từ Cloudflare KV
- Tạo KV `coinpybara-config`, gắn vào worker + mọi Durable Object cần (PlayerDO, MatchDO, Matchmaker, chốt chặn).
- Đọc khoá (nhớ đệm ~60 s mỗi máy chủ), ghép với bản gốc trong code (`economyConfig()` thành bản đọc từ KV), kiểm hợp lệ: đủ trường, số không âm, tỉ lệ > 0, id món / nhiệm vụ có thật, ngày đúng dạng… Sai → giữ bản đúng gần nhất (cất ở KV) + ghi `_status`.
- Khoá đổi → cất bản cũ vào `_history`, giữ 30 bản.
- Chuyển vào cấu hình: cờ `hidden` của món; quà thư (`GIFT_NGOC` + chữ thư); thưởng Quýt Hướng dẫn; `BOT_AFTER_MS`; bảo trì + bản thấp nhất (bỏ biến môi trường `MAINTENANCE_UNTIL`, `MIN_APP_VERSION`).
- `npm run config:seed`: đưa bản đầu lên từ các file Unity xuất. Chạy lại khi bản app mới có món mới: **chỉ thêm món mới, giữ nguyên số đang chạy**.
- `GET /v1/config` (không cần đăng nhập): phần app cần + mã phiên bản để app hỏi "có đổi không".
- Test (`npm test`) + e2e.

### Đợt 2 — App dùng cấu hình tải về
- Bước Loading tải `/v1/config`; lỗi → MẤT KẾT NỐI + THỬ LẠI (như tải state) — không dùng số nằm trong app.
- Cửa hàng, ưu đãi, Rung Cây (giá lượt, mở/đóng, đếm ngược, bảng tỉ lệ), quà 7 ngày, gói Nạp, Nhiệm vụ, Thành tựu đọc số từ bản tải về; hình + tên vẫn trong app. Áp vào bản sao trong bộ nhớ (không ghi đè file asset khi chạy trong Editor).
- Mở Cửa hàng / Rung Cây / Nhiệm vụ / Thành tựu → hỏi máy chủ có bản mới không; có thì vẽ lại.
- Mua đúng lúc đổi giá → "Giá món này vừa đổi" + tải lại + vẽ giá mới (thay câu "hãy cập nhật game").
- Món máy chủ có mà app chưa có hình → không hiện (ghi log).
- Biên dịch kiểm (Roslyn).

### Đợt 3 — Deploy + bàn giao
- Deploy, đưa bản đầu lên KV, thử sửa một giá → app thấy.
- Tài liệu từng bước cho người chỉnh: đổi giá, mở sự kiện, bật bảo trì, đọc `_status`, khôi phục bản cũ.
- Bản app mới bắt buộc (app cũ vẫn hiện giá cũ trong app) — hỏi ngày đổi bản như lần trước.

### Sau đó — Thống kê (dự án riêng, hỏi chi tiết khi bắt đầu)
- Đợt 4: Firebase Analytics trong app.
- Đợt 5: máy chủ ghi sự kiện (Workers Analytics Engine) kèm bản cấu hình đang áp → so được trước/sau khi đổi giá. Gói miễn phí: 100.000 điểm ghi + 10.000 lần đọc mỗi ngày (developers.cloudflare.com/analytics/analytics-engine/pricing — trang giá đang ghi hai cách khác nhau, kiểm lại lúc làm).
- Đợt 6: trang thống kê có mật khẩu (chỉ xem, mở được trên điện thoại).
