# Bàn giao 03/12/2026

Viết cho phiên làm tiếp (người hoặc Claude). Đọc kèm: `Docs/ChotLoi_02-12.md` (danh sách lỗi + quyết định), `Docs/KeHoach_MayChuGiuDuLieu.md` (kế hoạch 8 đợt + 14 câu chốt + phụ lục kỹ thuật), `Docs/walkthrough.md` Phụ lục 72–73.

## Trạng thái

| Việc | Trạng thái | Commit |
|---|---|---|
| Rà lỗi 02/12 — Đợt A, B, C | Xong 02/12 (Phụ lục 69–71) | 26d3ab2 |
| Đợt D — công cụ Editor (Bake texture 8 lỗi, FigmaSkin .meta, log đo nhịp `[Nhip]`) | Code xong, chưa chạy Unity (Phụ lục 72) | 34fbf71 |
| Đợt E — tài liệu (26 chỗ), chú thích code "bản giả" | Xong | 34fbf71 |
| Đợt F — tên không trùng, góp ý lên máy chủ, Lịch sử đấu | Code xong, **đã deploy** (bản 7041e287), chưa chạy Unity (Phụ lục 73) | 34fbf71, 5e29ad2 |
| Sửa danh mục Cửa hàng (Bạc Hà chỉ là quà màn 5; Rung Cây bỏ Capy Cá + Capy Gà) | Xong, chưa chạy Unity | 97e5f32 |
| Máy chủ giữ dữ liệu — Đợt 0, 1, 2 | Code xong, **đã deploy 04/12** (d3d04ae3) | e87717c, 97e5f32 |
| Máy chủ giữ dữ liệu — Đợt 3 | Code xong, **đã deploy 04/12** (d3d04ae3) — xem mục Đợt 3 | 89aab55 |
| Máy chủ giữ dữ liệu — Đợt 4 | Code xong, **đã deploy 04/12** (d3d04ae3) — xem mục Đợt 4 | 9f49259 |
| Máy chủ giữ dữ liệu — Đợt 5 + 6 (gộp) | Code xong 04/12, biên dịch 0 lỗi, **chưa chạy Unity** — Phụ lục 74; máy chủ sửa chốt ván HD 1–3, đã deploy `6e7b9a19` | (commit này) |
| Máy chủ giữ dữ liệu — Đợt 7 | Code xong 04/12 (npm test 359 qua, C# 0 lỗi), **chưa deploy, chưa chạy Unity** — Phụ lục 75; đổi bản ngay 04/12 (`MIN_APP_VERSION` 0.2.0) | |

## Máy chủ giữ dữ liệu — đã có gì (Đợt 0–3, trong `Server/worker/src/game/economy/`)

`npm test` 337/337; e2e (`e2e/run.mjs`, `wrangler dev` + vé `dev:`, không cần Firebase) qua cả kịch bản 8, 9 mới.

- **Khung**: `GET /v1/state` (lần đầu mỗi ngày VN ghi ngày ghé + làm mới nhiệm vụ ngày), `POST /v1/account/init`, `POST /v1/cmd/<op>` có `reqId` chống gửi trùng (32 lệnh gần nhất), 20 lệnh / 10 s, dấu tài khoản đã xoá 2 giờ. Đọc–ghi một lần trong `stateService.ts`. Lệnh làm tiền vượt `MONEY_MAX` → 409 `limit`.
- **Lệnh đã có**: `seen`, `equip` (+ `ach.fullset`, `EquippedOtherCharacter`), `buy` (kèm `expect` giá → `priceChanged`), `daily`, `spin` (RNG máy chủ, pity 50), `topup` (chỉ khi `TOPUP_FREE="1"` — **phát hành phải đặt "0"**), `questChest {index}`, `questClaim {id}`, `achClaim {id, tier}` (đúng bậc kế tiếp), `tutorialComplete {level, matchId}`, lệnh thư (Đợt 4 — xem dưới).
- **Cuối ván** (`MatchDO.recordHistory` → `matchSettlements` → `PlayerDO.creditMatch`): `matchStats.computeSeatStats` đếm như `QuestGameTracker`; cộng nhiệm vụ / thành tựu / 5 hạng gần nhất / `stats`; chống cộng lặp theo matchId (20 gần nhất). Chơi với máy được tính, Hướng dẫn không. Tài khoản chưa có `state` (app hiện tại) bị **bỏ qua**, không lỗi.
- **Hướng dẫn**: ván HD xong, MatchDO phán `tutorialVerdict` (màn 1–9: có `DeckExhausted` + ghế 0 đã mua mọi lá `PlayerMustBuy`; màn 10: ghế 0 thắng) rồi gửi `PlayerDO.tutorialResult`; lệnh `tutorialComplete` chỉ tra kết quả đó — chưa có thì 409 `notReady` (**app phải thử lại vài trăm ms sau tin `over`**). Thua màn 10 tự ghi, đủ lần thì mở tính năng.
- **Chặn online** (câu 13): `/v1/mm`, `/v1/rooms/new`, `/v1/rooms/{mã}` trả 403 `tutorialRequired` (WebSocket: tin `tutorialRequired` rồi đóng mã 4424) khi `state` có mà chưa xong HD 1–3. Chưa có `state` thì cho qua.

**Agent tự quyết trong Đợt 3 — cần user duyệt khi tiện:**
- Người Rời ván chỉ được tính `played` nếu rời sau khi ván đã có sự kiện (rời lúc chờ load / bốc thẻ thì không tính gì — chặn mẹo thoát ngay để làm nhiệm vụ "chơi N ván"). App cũ không tính ván nào cho người rời.
- Người Rời ván mà máy đánh thay về nhất: không tính thắng, nhưng 5 hạng gần nhất ghi hạng thật (theo chú thích cũ của `RecordRecentRank`).
- Máy chủ không bắt xong màn N−1 mới nhận thưởng màn N (app có `IsLevelUnlocked`).

## Đợt 4 (04/12) — đã có gì

`npm test` 365/365; e2e 136 ✔ (kịch bản 10 mới). File mới: `economy/mail.ts`, `economy/card.ts`.

- **Vé mang cách đăng nhập**: `auth.ts verifyIdTokenClaims` đọc `firebase.identities` (khách = rỗng). Vé chạy thử: `dev:<uid>@google|facebook|apple|email`.
- **Hộp thư**: khoá riêng `mail` (≤ 100 thư, chữ do máy chủ viết — chép từ `LocalMailService.AddGift`). `GET /v1/mail`; lệnh `mailRead|mailClaim|mailDelete|mailPopupShown {reqId, id}` ghi state + mail trong MỘT lần, trả kèm `mail` = hộp hiện tại. Xoá thư còn quà → `locked` reason `unclaimedGift`.
- **Quà một lần mỗi tài khoản** (`giftGiven`): chào mừng ở `/v1/account/init` khi vé có cách đăng nhập thật; `POST /v1/account/linked` (khách liên kết Google/Facebook rồi làm mới vé); gắn email xong cho khách → tặng ngay ở `/v1/account/email/finish` (#7; tặng hỏng chỉ ghi log).
- **Hồ sơ người khác**: `GET /v1/players/{id}/card` → `{ ok, card }`; bot / chưa có state / vừa xoá → `card: null`. Tên lấy từ danh bạ (`NameRegistryDO.nameOf`).
- **Nhân vật trong ván**: có state thì `/v1/solo`, `/v1/rooms/new`, `/v1/rooms/{mã}`, `/v1/mm` lấy `equipped.Character`, bỏ `?char=`.
- **`POST /v1/dev/reset`**: chỉ khi `DEV_AUTH=1` hoặc header `X-Admin-Token`; xoá state + thư rồi init lại.
- e2e: kịch bản 9 đổi uid thành `cr_${run}` (trùng "người thứ ba" của kịch bản 2). Kịch bản 4: dấu kiểm `khoá còn 5.00 phút` thỉnh thoảng hỏng vì đồng hồ lệch vài ms — đã sửa 04/12 (cho lệch 0,01 phút).

**Cho Đợt 5–6 (Unity) nhớ:** gọi `/v1/account/linked` sau khi liên kết + `TokenAsync(true)`, và gọi dự phòng cả sau khi gắn email; `card: null` → `PlayerCard.unknown = true`; `areaDone/areaTotal` trả mọi khu (app lấy 3 khu đầu); provider trong thư là `Google|Facebook|Apple|Email` (trùng enum `AuthProvider`); menu xoá tiến trình gọi `/v1/dev/reset`.

## Máy chủ đang chạy

- Bản `d3d04ae3` (04/12, = commit 9f49259): Đợt A, B, F + máy chủ giữ dữ liệu Đợt 0–4 (`/v1/state`, `/v1/cmd/*`, `/v1/mail`, `/v1/account/linked`, `/v1/players/{id}/card`). App hiện tại chưa gọi tới các đường mới (Đợt 5–6 mới dùng).
- Migration Durable Object đã tới **v5**. Tag mới tiếp theo: **v6**.
- Secret: `FIREBASE_SERVICE_ACCOUNT`, `ADMIN_TOKEN` (mã nằm trong `Server/worker/.admin.env`, không lên git). Còn sót `ADMIN_KEY` của bản thử — không dùng, xoá được bằng `npx wrangler secret delete ADMIN_KEY` (lệnh này bị bộ lọc quyền chặn khi agent chạy).
- Deploy: agent được phép chạy `npm run deploy` và `npx wrangler secret put ADMIN_TOKEN` (`.claude/settings.local.json`, chỉ máy này). Đặt secret bằng `cmd /c "npx wrangler secret put TÊN < file"` — pipe từ PowerShell gắn thêm xuống dòng vào giá trị.
- Các đường mới chỉ **thêm**, app hiện tại không dùng tới; tài khoản chưa có `state` được bỏ qua (không chặn, không cộng). Mỗi lần deploy đẩy mọi người ra khỏi ván (K36). `TOPUP_FREE` đang "1" trong `wrangler.jsonc` (bản thử — phát hành đặt "0").

## Sự cố hai máy (03/12)

Sáng 03/12 máy kia (DESKTOP-7CNBI3R) làm một bản Đợt F khác (NameDO, FeedbackDO, ADMIN_KEY, trang web đọc góp ý), deploy rồi **quên push**. Phiên này làm lại Đợt F, user chốt **bỏ bản máy kia**: migration v3/v4 chép lại cho khớp Cloudflare, v5 xoá hai kho thử. Lần tới dùng máy kia: **không push phần cũ** — xem `git status`, rồi về `origin/main` (`git fetch` + `git reset --hard origin/main`).

## Quyết định user chốt 03/12 (ngoài file kế hoạch)

- Tên trùng: **giống hệt từng chữ** mới là trùng (hoa/thường, dấu khác là tên khác).
- Đọc góp ý bằng `npm run feedback` (trong `Server/worker`).
- Lịch sử đấu: giữ hộp VÁN ĐÃ KẾT THÚC; thêm Hồ sơ ▸ LỊCH SỬ ĐẤU (20 ván), không chấm đỏ.
- Dự án máy chủ giữ dữ liệu: 13/14 câu đã chốt trong `Docs/KeHoach_MayChuGiuDuLieu.md` (khác đề xuất: câu 2 **xoá sạch** dữ liệu cũ, câu 6 **chữ thư trên máy chủ**, câu 9 hồ sơ máy giấu kín **hiện trống**). Câu 14 (ngày đổi bản) hỏi khi xong Đợt 6.
- Bộ lưng Bạc Hà (`cardback_1`) chỉ là quà màn 5; Rung Cây nhóm thường chỉ còn Capy Cá Sấu (tỉ lệ nhóm 13 giữ nguyên). Ưu đãi còn 3 món, ô 4 tự ẩn.

## Việc của user (chưa làm)

Trong Unity, theo thứ tự:
1. **Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build** (Đợt C).
2. **Coinpybara ▸ Dựng giao diện online** (Đợt B + nút LỊCH SỬ ĐẤU — chưa chạy thì mở Hồ sơ báo lỗi).
3. **Coinpybara ▸ Dựng màn Loading + Đăng nhập** (Đợt A).
4. **Coinpybara ▸ Công cụ lẻ ▸ Xuất cấu hình cho máy chủ** — so `git diff` các JSON trong `Server/worker/src/game/config/` và `tutorialLevels.json` (JSON hiện tại do agent sinh tay từ `.asset`).
5. **Coinpybara ▸ Công cụ lẻ ▸ Bake lại texture mô hình nhân vật** (mong đợi "Bake lại 6 mô hình") rồi **Gắn mô hình capy**; commit `*_texture_baked.png`, `*.uvhash`, `.meta`, `Material.001.mat`.
6. Thử: đặt tên trùng bằng hai tài khoản, gửi góp ý rồi `npm run feedback`, chơi một ván rồi xem Lịch sử đấu.
7. Chơi vài ván online có log `[Nhip]` và gửi log (K29) để chỉnh `Server/worker/src/game/pacing.ts`.

Ngoài Unity: sửa mẫu thư xác minh trên Firebase Console (#27, chữ có sẵn ở Phụ lục 69).

## Làm tiếp (cho agent)

1. ~~Đợt 4~~ — xong 04/12 (mục Đợt 4 ở trên).
2. Đợt 5, 6 (Unity) — sau Đợt 6 hỏi user câu 14 (ngày đổi bản). Nhớ: gọi `tutorialComplete` sau tin `over` và thử lại khi `notReady`; nút "NHẬN TẤT CẢ" thành tựu gửi nhiều lệnh `achClaim` lần lượt; xử lý `tutorialRequired` / mã đóng 4424 ở ghép bàn / phòng chờ.
3. ~~Đợt 7~~ — code xong 04/12 (Phụ lục 75); còn deploy + việc của user.

Cách làm đã dùng 03/12: giao từng đợt cho trợ lý phụ (Sonnet, mức cao cho đợt nhiều file; Haiku cho sửa chữ), tự rà chỗ rủi ro + `npm test` + kiểm biên dịch C# (Roslyn, xem memory `coinpybara-build-check`) rồi mới commit + push.
