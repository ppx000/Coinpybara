# Kế hoạch: thống kê người chơi

Tiếp nối `Docs/KeHoach_CauHinhMayChu.md` (Đợt 1–4 xong, deploy be0707be). Bắt đầu 04/12/2026. **Trạng thái: user duyệt 04/12 ("cứ làm theo kế hoạch, lỗi sửa sau") — Đợt 5–7 code xong (b8d7acf, 0b5c046; npm test 516/516), ĐÃ DEPLOY 702b015e (04/12). Việc của user: walkthrough Phụ lục 78.**

## Quyết định đã chốt
Từ 04/12, hỏi từng câu:
1. **Làm cả hai nguồn.**
   - Firebase Analytics trong app: người chơi mỗi ngày, giữ chân 1/7/30 ngày, quốc gia, máy.
   - Máy chủ Cloudflare ghi số chính xác, xem ở **mục Thống kê của trang quản trị** (chỉ xem; theo ngày, 7 hoặc 30 ngày).
   - Mỗi số kèm bản cấu hình đang áp, để so trước/sau khi đổi giá.
2. **Đếm 8 nhóm:**
   - Tiền trong game.
   - Ván đấu.
   - Hướng dẫn.
   - Người chơi mới.
   - Cân bằng thẻ bài.
   - Nhiệm vụ / Thành tựu / Quà.
   - Phễu người mới + liên kết.
   - Sức khoẻ kỹ thuật (thêm Firebase Crashlytics).
   - User chọn từ đề xuất "game khác đếm gì".
3. **Số liệu thử tách riêng, ẩn mặc định.** Vẫn ghi nhưng gắn nhãn THỬ; biểu đồ mặc định chỉ tính người chơi thật, có công tắc xem cả số thử. Firebase tắt ở Editor / bản Windows.
4. **Để sau:** doanh thu / người, % người trả tiền. Nạp Ngọc đang miễn phí (TOPUP_FREE); khi có thanh toán thật thì dùng lại khung của nhóm Tiền.

## Đếm gì (máy chủ)
Mỗi dòng = một biểu đồ theo ngày.

| Nhóm | Số |
|---|---|
| Người chơi mới | Tài khoản mới theo cách đăng nhập (khách / Google / Facebook / Email / Apple) · người vào game mỗi ngày (mỗi người 1 lần/ngày) |
| Tiền | Quýt / Ngọc **vào** theo nguồn: ván thường, Hướng dẫn, nhiệm vụ, rương, thành tựu, quà 7 ngày, thư, quy đổi trùng Rung Cây, Nạp |
| | Quýt / Ngọc **ra** theo chỗ tiêu: mua món, Rung Cây |
| | Món bán chạy · gói Nạp · số dư trung bình của người vào game hôm đó (tiền có bị "lạm phát" không) |
| Ván đấu | Số ván theo kiểu (Ghép nhanh, phòng, chơi với máy, Hướng dẫn) · số người thật / máy mỗi ván |
| | Chờ ghép bàn: trung bình và mức 90% · % ván phải thêm máy · người rời ván giữa chừng · độ dài ván |
| Hướng dẫn | Mỗi màn 1–10: lượt vào, thắng, thua · số người đã qua tới màn n |
| | Từng bước trong màn: Firebase, chỉ app biết |
| Cân bằng thẻ | Mỗi thẻ: số lần ra đấu giá, số lần không ai mua (huỷ), giá thắng trung bình, % người về nhất có mua thẻ đó |
| Nhiệm vụ / Thành tựu / Quà | % người vào game làm xong từng nhiệm vụ hằng ngày · lượt nhận từng bậc thành tựu · quà 7 ngày nhận tới ngày mấy |
| | Rung Cây: lượt 1 / 10, bảo hiểm nổ, trúng món giới hạn |
| Phễu người mới | Theo ngày tạo tài khoản: % qua màn 3, % qua màn 10, % chơi ván online đầu, % mua món đầu, % liên kết tài khoản khách |
| Sức khoẻ kỹ thuật | Bản app đang dùng · mất kết nối / vào lại giữa ván · lỗi máy chủ (500) theo đường gọi |
| | App bị văng: Crashlytics, xem ở trang Firebase |

## Các đợt
Thứ tự: 6 → 7, còn 5 làm song song. Máy chủ đếm từ lúc deploy, nên làm Đợt 6 trước cho có dữ liệu sớm.

### Đợt 6 — Máy chủ ghi sự kiện (Workers Analytics Engine) — ✅ code xong 04/12 (b8d7acf), deploy 702b015e
- Binding `STATS` (dataset `coinpybara_stats`) trong `wrangler.jsonc`.
- `src/game/stats.ts` là chỗ ghi duy nhất, theo một khuôn cố định.
  - Mỗi điểm có: loại sự kiện, nhãn THỬ, bản cấu hình (`config.version`), bản app.
  - Ghi không chờ (`writeDataPoint`), lỗi ghi không làm hỏng lệnh của người chơi.
- Gắn vào:
  - `account/init`, liên kết.
  - Lần vào game đầu tiên trong ngày (`recordVisit`), kèm số dư.
  - `executeCommand` / `executeMailCommand`: chênh lệch tiền trước/sau, theo lệnh.
  - `creditMatch`, kết quả Hướng dẫn.
  - MatchmakerDO: thời gian chờ, số máy thêm.
  - MatchDO lúc chốt ván: kiểu, độ dài, người rời, và tổng hợp từng thẻ từ chuỗi sự kiện. Hàm thuần như `matchStats.ts`.
  - Vào lại ván.
  - Lỗi 500 ở `index.ts`.
- Mốc phễu (ván online đầu, mua món đầu, qua màn 3/10, liên kết) ghi **một lần** mỗi người. State giữ cờ đã ghi, kèm ngày tạo tài khoản.
- **Nhãn THỬ** khi có một trong hai:
  - App gửi header `X-Coinpybara-Platform` = Editor / Windows (thêm vào `ServerHttp`, không đổi số bản app).
  - ID nằm trong danh sách **Người thử**: mục mới trên trang quản trị, dán ID người chơi (xem ở Cài đặt), dùng cho BlueStacks / máy thật của user.
- Test: khuôn ghi, chênh lệch tiền từng lệnh, tổng hợp thẻ từ ván mẫu, nhãn THỬ.
- Gói miễn phí: ghi 100.000 điểm/ngày.
  - Ước khoảng 30 điểm mỗi người mỗi ngày, cộng khoảng 30 điểm mỗi ván cho bảng thẻ. Đủ cho khoảng 2.000 người chơi/ngày.
  - Kiểm lại trang giá lúc làm.
  - Dữ liệu giữ khoảng 3 tháng.

### Đợt 7 — Mục Thống kê trên trang quản trị — ✅ code xong 04/12 (0b5c046), deploy 702b015e, CF_API_TOKEN đã đặt 04/12 (token coinpybara-thong-ke, Account Analytics: Read, không hết hạn)
- Thẻ **Thống kê**: 8 mục như bảng trên.
  - Biểu đồ theo ngày, chọn 7 / 30 ngày.
  - Công tắc "Gồm số thử".
  - Vạch đánh dấu ngày đổi cấu hình (từ lịch sử cấu hình đã có).
  - Bảng thẻ xếp được theo cột.
- Máy chủ hỏi Analytics Engine qua SQL API.
  - Cần **khoá API Cloudflare chỉ đọc thống kê**. User tạo một lần, agent hướng dẫn từng bước, rồi `npx.cmd wrangler secret put CF_API_TOKEN`.
  - Gói miễn phí: 10.000 lần hỏi/ngày. Kết quả nhớ 10 phút để mở trang nhiều lần không tốn.
- Chạy được trên điện thoại (360 px) như các thẻ cấu hình.

### Đợt 5 — Firebase Analytics + Crashlytics (app) — ✅ code xong 04/12 (b8d7acf), chưa chạy Unity / build APK
- ✅ (04/12, a1d403e) **User:** nhập 2 gói vào Unity từ `Downloads\firebase_unity_sdk_14.2.0`: `FirebaseAnalytics.unitypackage`, `FirebaseCrashlytics.unitypackage`.
  - Cùng bản 14.2.0 với Auth đang dùng.
  - Bật Crashlytics trên trang Firebase.
- **App:** khởi động Analytics + Crashlytics chỉ trên Android / iOS; tắt ở Editor / Windows.
  - `screen_view` cho từng màn.
  - Sự kiện bước Hướng dẫn (màn, bước) để thấy người chơi bỏ ở bước nào trong màn.
  - Gắn ID người chơi (để Crashlytics biết ai bị văng).
- Số chỉ có từ APK chạy trên máy thật / BlueStacks. Cần build APK để thấy.

### Trước khi phát hành (không thuộc dự án này, ghi lại để khỏi quên)
- Google Play ▸ An toàn dữ liệu: khai báo thu thập phân tích + báo lỗi.
- Cần trang **Chính sách bảo mật** (`LegalLinks` đang trống).
