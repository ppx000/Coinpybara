# Kế hoạch: cấu hình trên máy chủ + thống kê người chơi

Mục tiêu: chỉnh số liệu game trên máy chủ **không build lại app, không deploy**; sau đó xem thống kê người chơi. Bắt đầu 04/12/2026 (sau ChotLoi_04-12). **Trạng thái (04/12): Đợt 1 ✅ (f91800a) · Đợt 2 ✅ (1695068) · Đợt 3 ✅ (f91800a, chưa chạy Unity) · Đợt 4: đã deploy 9e952568 + KV; chờ user đặt ADMIN_PASSWORD, xuất cấu hình từ Unity (tên), thử, build APK — Phụ lục 76 walkthrough. Số bản app giữ 0.2.0 (user chốt).**

## Quyết định đã chốt (hỏi từng câu, 04/12)
1. **Phạm vi chỉnh được:**
   - Cả bảng Cửa hàng: giá món, ưu đãi, Rung Cây (tỉ lệ, ngày, giá 1/10 lượt, bảo hiểm, quy đổi trùng), quà 7 ngày, gói Nạp.
   - Nhiệm vụ + thành tựu: thưởng, mốc.
   - Thêm (user chọn từ đề xuất): quà thư chào mừng / liên kết (số Ngọc + chữ thư); thưởng Quýt màn Hướng dẫn; ghép bàn — chờ bao lâu thì thêm máy (đang 30 s); bật/tắt bảo trì + bản app thấp nhất (đang là biến môi trường, phải deploy).
   - Ý tưởng chưa chọn: gửi thư + quà cho mọi người (tính năng mới); đọc hộp Góp ý trên trang quản trị (đang đọc bằng `npm run feedback`).
2. **Chỉnh bằng: trang web quản trị có mật khẩu** (user đổi từ "sửa trên trang Cloudflare" sang web, 04/12) — chung trang với thống kê. Bên dưới vẫn lưu ở Cloudflare Workers KV: lúc gấp vẫn sửa thẳng trên trang Cloudflare được, máy chủ vẫn tự kiểm (sai thì chạy tiếp bản đúng gần nhất + ghi lỗi).
3. **Có hiệu lực:** máy chủ áp sau 1–2 phút; app tải lúc vào game + mỗi lần mở Cửa hàng / Rung Cây / Nhiệm vụ (không đổi thì không tải lại). Mua đúng lúc đổi giá → "Giá món này vừa đổi" rồi hiện giá mới.
4. **Món mới hoàn toàn vẫn phải build app** — thêm cờ ẩn/hiện để cài sẵn món vào app rồi bật sau.
5. **Lịch sử:** máy chủ tự cất bản cũ mỗi lần đổi (30 bản gần nhất), trang web có nút KHÔI PHỤC.
6. **Thống kê: làm cả hai** — Firebase Analytics trong app (người chơi mỗi ngày, giữ chân 1/7/30 ngày, quốc gia, máy, bỏ ở màn nào) + máy chủ Cloudflare ghi số kinh tế / ván đấu chính xác, xem ở **mục thống kê của trang quản trị** (chỉ xem). Phải khai báo thu thập dữ liệu trên Google Play.
7. **Thứ tự: cấu hình trước**, thống kê sau.
8. **Thêm vào đợt này (user 04/12): Cửa hàng mở khi thắng màn 3 Hướng dẫn** (trước: thắng màn 10 / thua màn 10 đủ 3 lần — giữ nguyên ở màn 10). Level_03.asset + tutorialLevels.json; máy chủ mở bù cho tài khoản đã thắng màn 3 trước đó. Nhắc liên kết vẫn theo lúc mở Xếp hạng (như cũ).
9. **Món ẩn chưa có: giấu hẳn** ở màn Nhân vật / Kho đồ (user chốt 04/12, không hiện "Sắp ra mắt").

## Khi xong, người chỉnh thấy gì
Trang `https://coinpybara.coinpybara.workers.dev/admin` (mở được trên điện thoại) → nhập mật khẩu → các mục:

| Mục | Chỉnh gì |
|---|---|
| Cửa hàng | bảng món: tên, giá, ẩn/hiện; ưu đãi (chọn món, ngày bắt đầu trên lịch, chu kỳ); quà 7 ngày; gói Nạp (số Ngọc, x2 lần đầu) |
| Rung Cây | ngày mở + số ngày (hiện luôn ngày đóng), giá 1 / 10 lượt, món giới hạn + món thường + các mức Quýt với trọng số → **hiện % tự tính**, bảo hiểm, Quýt quy đổi trùng |
| Nhiệm vụ | mốc + thưởng từng nhiệm vụ Hằng ngày / Hành trình, rương điểm |
| Thành tựu | mốc + thưởng từng bậc |
| Phần thưởng | Quýt thắng từng màn Hướng dẫn; quà thư chào mừng / liên kết (Ngọc, tiêu đề, nội dung) |
| Ghép bàn | số giây chờ trước khi thêm máy |
| Bảo trì | nút BẬT/TẮT + dự kiến xong lúc; bản app thấp nhất |
| Lịch sử | bản cũ từng mục kèm giờ đổi, nút KHÔI PHỤC |
| Thống kê | (đợt sau) |

Bấm LƯU → máy chủ kiểm, sai thì tô đỏ đúng ô + câu tiếng Việt, không lưu.

Bên dưới (KV `coinpybara-config`): khoá `config` chứa mọi mục (chỉ số / chữ chỉnh được — món nào tồn tại, loại nhiệm vụ, luật Hướng dẫn… vẫn nằm trong code); `good` bản đúng gần nhất; `history:<mục>:<giờ>` bản cũ. Sửa khẩn trên trang Cloudflare = sửa khoá `config`; sai thì máy chủ chạy theo `good` và trang quản trị hiện dải đỏ.

## Các đợt
### Rà kế hoạch 04/12 — đã sửa so với bản user xem
- **Gói Cloudflare Free** (100.000 lượt đọc KV / ngày, 1.000 lượt ghi / ngày, CPU 10 ms / lượt): gộp mọi mục vào **MỘT khoá** `config` (mỗi máy chủ đọc 1 lần / phút thay vì 7); không để máy chủ tự ghi `_status` khi đọc (nhiều máy chủ ghi cùng lúc tốn lượt ghi) — trang quản trị tự kiểm và hiện dải đỏ nếu bản trên Cloudflare đang lỗi; không băm mật khẩu kiểu chậm (vượt 10 ms).
- **Bỏ `npm run config:seed`**: KV trống = chạy đúng số trong code (Unity xuất) như hiện nay; mục nào đã lưu trên web thì số trên web thắng. Món mới của bản app sau tự có giá Unity cho tới khi chỉnh trên web. Ghi rõ trong tài liệu bàn giao: **đã chỉnh trên web thì đổi số đó trong Unity không còn tác dụng**.
- **Cờ ẩn/hiện có giá trị gốc từ Unity** (ô "Ẩn" trong ShopCatalog) — cài sẵn món ẩn vào app, bật trên web khi tới sự kiện; không thì món mới lộ ra ngay lúc deploy.
- **Tên món / nhiệm vụ / thành tựu** cho trang quản trị: Unity xuất thêm `name` (máy chủ chưa có tên thì trang hiện mã).
- **Chặn đoán mật khẩu** bằng một Durable Object nhỏ (`AdminGuardDO`) — đếm chung mọi máy chủ.
- Thời gian có hiệu lực: **1–2 phút** (nhớ đệm máy chủ + KV lan ra các vùng).
- Đợt 3 thêm việc: chữ nhiệm vụ / thành tựu có số viết cứng ("Chơi 2 ván") → đổi sang lấy số từ cấu hình.
- Đợt 3 (app) chạy SONG SONG Đợt 1 theo đặc tả `GET /v1/config` ở Phụ lục.

### Đợt 1 — Máy chủ đọc cấu hình từ Cloudflare KV ✅
- Tạo KV `coinpybara-config` (binding `CONFIG`), gắn vào worker (Durable Object dùng chung `env`).
- Đọc khoá `config` (nhớ đệm 60 s mỗi máy chủ), ghép với bản gốc trong code, kiểm hợp lệ (Phụ lục). Sai (sửa tay trên trang Cloudflare) → dùng `good` (bản đúng gần nhất, ghi lúc lưu trên web) + log lỗi.
- Mỗi lần lưu → cất bản cũ của mục vào `history:<mục>:<giờ>`, giữ 30 bản mỗi mục.
- Chuyển vào cấu hình: cờ `hidden` của món; quà thư (`GIFT_NGOC` + chữ thư); thưởng Quýt Hướng dẫn; `BOT_AFTER_MS`; bảo trì + bản thấp nhất (bỏ biến môi trường `MAINTENANCE_UNTIL`, `MIN_APP_VERSION`; gốc ở `config/gate.json`).
- `GET /v1/config`: phần app cần + ETag.
- API quản trị `/admin/api/…` + `AdminGuardDO`; `/admin` trả trang (Đợt 2 làm nội dung).
- Test (`npm test`) + e2e.

### Đợt 2 — Trang web quản trị (chỉnh cấu hình) ✅
- Máy chủ phục vụ trang `/admin` (một trang HTML, không cần nơi chứa khác). Đăng nhập, các mục ở bảng trên, ô nhập theo loại (số, ngày bằng lịch, bật/tắt), % Rung Cây tự tính, báo lỗi tại ô, lịch sử + KHÔI PHỤC. Dùng tốt trên điện thoại.

### Đợt 3 — App dùng cấu hình tải về ✅ (chưa chạy Unity)
- Bước Loading tải `/v1/config`; lỗi → MẤT KẾT NỐI + THỬ LẠI (như tải state) — không dùng số nằm trong app.
- Cửa hàng, ưu đãi, Rung Cây (giá lượt, mở/đóng, đếm ngược, bảng tỉ lệ), quà 7 ngày, gói Nạp, Nhiệm vụ, Thành tựu đọc số từ bản tải về; hình + tên vẫn trong app. Áp vào bản sao trong bộ nhớ (không ghi đè file asset khi chạy trong Editor).
- Mở Cửa hàng / Rung Cây / Nhiệm vụ / Thành tựu → hỏi máy chủ có bản mới không; có thì vẽ lại.
- Mua đúng lúc đổi giá → "Giá món này vừa đổi" + tải lại + vẽ giá mới (thay câu "hãy cập nhật game").
- Món máy chủ có mà app chưa có hình → không hiện (ghi log).
- Unity: ô "Ẩn" cho món trong ShopCatalog; menu Xuất cấu hình cho máy chủ ghi thêm `hidden` + `name` (món, nhiệm vụ, thành tựu).
- Chữ nhiệm vụ / thành tựu có số viết cứng → lấy số từ cấu hình.
- Biên dịch kiểm (Roslyn).

### Đợt 4 — Deploy + bàn giao
- User đặt mật khẩu quản trị (gõ trong lệnh, không gửi qua chat). Deploy, đưa bản đầu lên KV, thử đổi một giá trên web → app thấy.
- Tài liệu từng bước: đổi giá, mở sự kiện, bật bảo trì, khôi phục bản cũ, sửa khẩn trên trang Cloudflare.
- ~~Bản app mới bắt buộc~~ — user chốt 04/12: **giữ số bản 0.2.0**, không ép cập nhật.

### Sau đó — Thống kê (dự án riêng) → kế hoạch chi tiết: `Docs/KeHoach_ThongKe.md` (04/12)
- Đợt 5: Firebase Analytics trong app.
- Đợt 6: máy chủ ghi sự kiện (Workers Analytics Engine) kèm bản cấu hình đang áp → so được trước/sau khi đổi giá. Gói miễn phí: 100.000 điểm ghi + 10.000 lần đọc mỗi ngày (developers.cloudflare.com/analytics/analytics-engine/pricing — trang giá đang ghi hai cách khác nhau, kiểm lại lúc làm).
- Đợt 7: mục Thống kê trong trang quản trị (biểu đồ theo ngày, chọn 7 / 30 ngày).

---
## Phụ lục kỹ thuật (đặc tả — máy chủ và app phải khớp)

### A. KV `coinpybara-config` (binding `CONFIG`)
- `config`: `{ "version": <ms lúc lưu>, "sections": { "shop"?, "gacha"?, "quests"?, "achievements"?, "rewards"?, "matchmaking"?, "maintenance"? } }`. Mục vắng = dùng gốc trong code. Lưu trên web luôn ghi CẢ mục (đủ trường).
- `good`: bản `config` hợp lệ gần nhất (ghi cùng lúc lưu trên web).
- `history:<mục>:<savedAt 13 chữ số>`: `{ savedAt, value }` — value là mục TRƯỚC khi lưu (null = trước đó đang dùng gốc). Giữ 30 bản mới nhất mỗi mục.

### B. Hình dạng từng mục (chỉ phần chỉnh được)
- `shop`: `{ items: { <id>: { price: int ≥ 0, hidden: bool } }, offers: { ids: string[], start: "yyyy-MM-dd", periodDays: int ≥ 1 }, dailyQuyt: int[7] (≥ 0), topUps: { <id>: { ngoc: int > 0, firstTimeDouble: bool } } }` — `items` / `topUps`: chỉ id CÓ trong gốc; id gốc vắng trong mục = giữ số gốc (món của bản sau). Ưu đãi: id có thật, bán được (price > 0, không locked, không hidden), không trùng.
- `gacha`: `{ start, days (≥ 0), costOne (> 0), costTen (> 0), limited: { id, weight }, common: { ids, weight }, quyt: [{ amount > 0, weight }], pity (≥ 1), duplicateQuyt, limitedOwnedQuyt }` (≥ 0; `historyMax` giữ trong code). Id có thật; trọng số ≥ 0, tổng > 0; ngày đúng dạng.
- `quests`: `{ dailyPointsMax, chests: [{ points, ngoc }] (đúng số rương gốc, points tăng dần, ≤ dailyPointsMax), daily: { <id>: { target ≥ 1, reward ≥ 0 } }, journey: { <id>: { target, reward } } }`.
- `achievements`: `{ <id>: { targets: int[] (tăng dần, ≥ 1), rewards: int[] (≥ 0) } }` — số bậc = số bậc gốc.
- `rewards`: `{ tutorialQuyt: { "<level>": int ≥ 0 }, gift: { ngoc: int ≥ 0, welcome: { subject, paragraphs: string[] }, link: { subject, paragraphs } } }` — trong chữ thư `{cach}` = cách đăng nhập (Google / Facebook / Apple / Email), `{ngoc}` = số Ngọc. Gốc = chữ hiện tại trong `mail.ts`.
- `matchmaking`: `{ botAfterSeconds: int 5..300 }` (gốc 30).
- `maintenance`: `{ until: string ("" = không bảo trì), minAppVersion: "x.y.z" }` (gốc `config/gate.json`: "" + "0.2.0").
- Lỗi kiểm trả `[{ path: "shop.items.dice_bac_ha.price", message: "Giá phải là số nguyên ≥ 0" }]` (tiếng Việt, path theo hình dạng trên).

### C. `GET /v1/config` (không cần vé; qua chốt bảo trì / phiên bản như đường app khác)
```
{ ok: true, version: "<chuỗi băm>",
  shop: { items: [{ id, price, hidden }], offers: { ids, start, periodDays }, dailyQuyt: [7], topUps: [{ id, ngoc, firstTimeDouble }] },
  gacha: { start, days, costOne, costTen, limited: { id, weight }, common: { ids, weight }, quyt: [{ amount, weight }], pity, duplicateQuyt, limitedOwnedQuyt },
  quests: { dailyPointsMax, chests: [{ points, ngoc }], daily: [{ id, target, reward }], journey: [{ id, target, reward }] },
  achievements: [{ id, targets, rewards }],
  tutorialQuyt: [{ level, quyt }] }
```
`ETag: "<version>"`; gửi `If-None-Match` trùng → 304 không thân. `Cache-Control: no-cache`.
Món `hidden`: không hiện trong Cửa hàng, mua → `notActive` (app tải lại cấu hình rồi vẽ lại). Món trong Rung Cây vẫn quay ra được dù ẩn.

### D. Quản trị (đứng trước chốt bảo trì / phiên bản; chưa đặt secret `ADMIN_PASSWORD` → 404)
- `GET /admin` → trang HTML (Đợt 2). Mọi `POST` / `PUT` cần header `X-Admin: 1`.
- `POST /admin/api/login { password }` → cookie `cpb_admin=<hết hạn>.<HMAC>` (HttpOnly, Secure, SameSite=Strict, Path=/admin, 12 giờ; khoá HMAC suy từ mật khẩu — đổi mật khẩu là mọi phiên mất). Sai → 401 `wrongPassword`. `AdminGuardDO`: 5 lần sai / 15 phút mỗi IP → khoá IP 15 phút; 30 lần sai / giờ toàn bộ → khoá hết 1 giờ → 429 `{ error: "locked", retryAfterMs }`.
- `POST /admin/api/logout`.
- `GET /admin/api/config` → `{ version, sections: { <mục>: { base, live, overridden: bool } }, names: { items, quests, achievements }, kvError?: [lỗi] }` (`base`, `live` cùng hình dạng mục B; `kvError` = khoá `config` trên Cloudflare đang sai, máy chủ đang chạy theo `good`).
- `PUT /admin/api/config/<mục> { baseVersion, value }` — value null = về gốc. Sai → 400 `{ errors }`; `baseVersion` khác bản đang lưu → 409; ok → ghi history + `config` + `good`, trả như GET.
- `GET /admin/api/history/<mục>` → `[{ savedAt, value }]` mới → cũ. Khôi phục = PUT với value của bản cũ.
