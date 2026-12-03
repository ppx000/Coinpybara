# Máy chủ Coinpybara

Chạy trên **Cloudflare Workers + Durable Objects**, gói Free: không thu phí, không gắn thẻ. Đăng nhập vẫn dùng Firebase Auth. Phương án: [Docs/PhuongAn_ChoiOnline.md](../Docs/PhuongAn_ChoiOnline.md).

| Đợt | Nội dung | Trạng thái |
|---|---|---|
| 2 | Lõi luật TypeScript `worker/src/rules/` + bộ ván mẫu so khớp với C# | xong 28/11/2026 |
| 3 | Phòng chờ, Ghép nhanh, ván online (đồng hồ, bot thay, rớt mạng, vào lại, rời ván), khoá ghép trận | xong 28/11/2026, đã deploy 29/11/2026 |
| 4 | Unity nối máy chủ thật; mọi ván (Chơi với máy, Hướng dẫn, online) chạy luật trên máy chủ; bỏ luật C# + bản giả | xong 29/11/2026, **đã deploy 29/11/2026** |

## Cấu trúc

```
Server/
  golden/                   ván mẫu do chính bản TS sinh (npm run golden) — bắt đổi luật ngoài ý muốn
  worker/
    wrangler.jsonc          cấu hình Cloudflare: tên Worker, 5 Durable Object, mã dự án Firebase, mã bản deploy
    src/index.ts            Worker: kiểm vé Firebase, chuyển yêu cầu tới Durable Object
    src/rules/              lõi luật — bản DUY NHẤT (Unity không còn luật)
    src/game/               logic máy chủ — TypeScript thuần, test bằng đồng hồ giả
      protocol.ts           TIN NHẮN giữa Unity và máy chủ (đợt 4 làm theo file này)
      matchHost.ts          một ván: phát sự kiện, hẹn giờ, bot thay, kết quả
      matchmaker.ts         ghép bàn: 30 s rồi thêm bot giấu kín, xác nhận 15 s, khoá ghép
      room.ts               phòng chờ: mã 6 số, ghế, bot, mời ra, chat, xuất phát, giữ ghế khi rớt mạng
      deploy.ts             mã bản deploy: đổi mã thì phòng / vé ghép / ván đang chơi bị xoá
      pacing.ts             giờ suy nghĩ + ước thời gian hoạt ảnh (theo nhịp của GameManager)
      bans.ts               mức khoá 5/10/20/30 phút
      auth.ts               kiểm vé đăng nhập Firebase (JWT RS256, WebCrypto); kid lạ thì tải lại khoá Google
      firebaseAdmin.ts      quyền quản trị Firebase (service account): xoá tài khoản (POST /v1/account/delete), gắn email (emailLink.ts), hỏi tài khoản có bị khoá không (K22)
      emailLink.ts          gắn email chỉ sau khi xác minh (tài khoản tạm + thư của Firebase): /v1/account/email/*
      rateLimit.ts          chốt tốc độ: xô token tin WebSocket, đếm số lần mở ván / phòng
      saveGate.ts           chỉ ghi bộ nhớ khi bản lưu thật sự đổi
      status.ts             GET /v1/health: giờ máy chủ, bảo trì, bản app tối thiểu, email hỗ trợ
      gate.ts               chốt chặn ở worker trước khi tới Durable Object: bảo trì, bắt cập nhật
      session.ts            mỗi tài khoản một máy: mã phiên, đẩy máy cũ ra
      profile.ts            hồ sơ lưu hộ: dạng hồ sơ + kiểm mức 1
      solo.ts               ván một người (Chơi với máy, Hướng dẫn): POST /v1/solo
      tutorial.ts           kịch bản 10 màn Hướng dẫn trên máy chủ (đọc tutorialLevels.json)
      worldChat.ts          chat Thế giới (ChatDO bọc lại)
      chatFilter.ts         làm sạch + lọc từ cấm cho chat và tên
    src/do/                 Durable Object: bọc logic trên vào WebSocket, lưu trữ, hẹn giờ
    tools/golden.ts         sinh ván mẫu, xuất bảng thẻ cho Unity, tự đánh kiểm lõi (npm run golden / catalog / sim / dump)
    test/                   test Node (npm test)
    e2e/run.mjs             chạy thử đầu-cuối với máy chủ đang chạy trên máy
```

## Durable Object

| Tên | Mỗi cái là | Giữ gì |
|---|---|---|
| `PlayerDO` | một tài khoản | Khoá ghép trận; ván đang chơi (để mở lại game thì vào lại, hoặc biết ván đã xong khi mình vắng); hồ sơ người chơi lưu hộ (khoá `profile`, mục "Hồ sơ lưu hộ"); phiên máy đang dùng tài khoản (khoá `session` + kết nối WS, mục "Mỗi tài khoản một máy"); lượt gắn email đang chờ xác minh (khoá `emailLink` + hẹn giờ dọn tài khoản tạm sau 30 phút, mục "Gắn email"); số lần gửi thư xác minh trong 1 giờ gần nhất (khoá `emailSends`). Trong bộ nhớ (không lưu): số lần mở ván một người / phòng gần đây, lần hỏi Firebase "tài khoản có bị khoá không" gần nhất. Xoá tài khoản thì xoá sạch |
| `RoomDO` | một mã phòng | Ghế, chủ phòng, ai sẵn sàng, ai đang rớt mạng, danh sách bị mời ra; tự đóng sau 10 phút chưa xuất phát |
| `MatchmakerDO` | một cái chung (`global`) | Các vé ghép (một người, hoặc cả nhóm từ phòng) và các bàn đang ghép (khoá `mm`); kết quả vé vừa xong, giữ 10 phút (mỗi vé một khoá `r:<ticketId>`) |
| `MatchDO` | một ván | Hạt giống + chuỗi lệnh. Thức dậy thì phát lại để dựng ván. Ván xong giữ thêm 24 giờ cho người vắng lúc ván xong |
| `ChatDO` | một cái chung (`world`) | Chat Thế giới: 20 tin gần nhất (mỗi tin một lần ghi), bọc `worker/src/game/worldChat.ts` |

Kết nối WebSocket dùng kiểu "ngủ đông" (hibernation): lúc không ai gửi gì thì Durable Object không tốn thời gian chạy.

**Mỗi lần deploy dọn sạch (user chốt 30/11/2026, bản demo thử nghiệm):** `RoomDO`, `MatchmakerDO`, `MatchDO` lưu kèm mã bản deploy (`env.CF_VERSION_METADATA.id`, binding `version_metadata` trong `wrangler.jsonc`, xem `worker/src/game/deploy.ts`). Lần đầu đụng tới sau deploy mà mã khác thì:
- `MatchDO`: gửi `{ t: "error", code: "outdated" }`, gỡ "ván đang chơi" của mọi ghế, xoá ván (cả ván một người). Không tính kết quả cho ai. `/resume` ván đó trả 404 và cũng gỡ con trỏ.
- `RoomDO`: người có ghế nhận `{ t: "closed", reason: "Update" }`, phòng bị xoá.
- `MatchmakerDO`: xoá mọi vé đang tìm / xác nhận và mọi kết quả vé `r:`; ai đang nối nhận `{ t: "cancelled", reason: "update" }`.
- `PlayerDO` (khoá ghép trận, con trỏ ván, hồ sơ lưu hộ), `ChatDO`: giữ nguyên.

**Người nối lại sau cũng nhận đúng lý do (lỗi soát Unity #2, 30/11/2026).** Lần dọn chạy ở lần đầu có người nối tới (hoặc ở hẹn giờ cũ), nên trước đây chỉ người đó nhận lý do "cập nhật"; người tới sau nhận "không có phòng / ván" hoặc lỗi `ticket`. Nay:
- `RoomDO`, `MatchDO`: dọn xong ghi khoá `gone` (lúc dọn) và hẹn giờ xoá sau **10 phút** (`GONE_KEEP_MS`). Trong 10 phút đó, nối vào phòng được trả `closed Update` (đóng 4410) thay cho `joined NotFound`; nối vào ván được trả `error outdated` thay cho `notFound`. Mở phòng mới trùng mã thì bỏ dấu.
- `MatchmakerDO`: mỗi vé bị xoá được nhớ như một kết quả vé (`r:<ticketId>`, giữ 10 phút như mọi kết quả): `join` vé cũ nhận lại `cancelled update` thay cho lỗi `ticket`.

`wrangler dev` cấp mã mới mỗi lần chạy, nên chạy lại `npm run dev` (cùng thư mục lưu) cũng dọn như một lần deploy. Test Node không có binding: mã là hằng `local`.

## Đường dẫn

| | Đường dẫn | Trả về |
|---|---|---|
| | `GET /v1/health` | `{ ok, time, maintenanceUntil?, minAppVersion?, supportEmail? }` (không cần vé), xem mục "Bảo trì, bắt buộc cập nhật, email hỗ trợ" |
| | `GET /v1/me` | `{ uid, ban, matchId }` |
| WS | `/v1/rooms/new` | mở phòng + vào luôn (mã phòng trong tin `room`) |
| | `POST /v1/solo` | `{ matchId }`: ván một người (Chơi với máy / Hướng dẫn), xem mục dưới |
| WS | `/v1/rooms/{mã}` | phòng chờ |
| | `POST /v1/rooms/{mã}/leave` | `{ ok }`: rời phòng, không cần kết nối phòng còn sống (lỗi soát Unity #1). Không có phòng / ghế thì không làm gì, vẫn 200 |
| WS | `/v1/mm` | ghép bàn |
| | `POST /v1/mm/cancel` | `{ ok }`: HUỶ GHÉP, body `{ ticketId? }` (lỗi soát Unity #4). Có mã thì chỉ huỷ đúng vé đó, không có thì huỷ vé đang giữ. Sau lệnh huỷ, tin `queue` trên kết nối ghép mở TRƯỚC lần huỷ bị bỏ và kết nối đó bị đóng (rà lỗi 02/12 #16) |
| WS | `/v1/chat` | chat Thế giới |
| WS | `/v1/matches/{id}` | ván đấu |
| | `GET /v1/matches/{id}/resume` | thông tin cho màn Vào lại |
| | `POST /v1/matches/{id}/leave` | `{ ok }`: Rời ván không cần kết nối ván còn sống (rà lỗi 02/12 #41 — rời ván Chơi với máy lúc đang bắt tay) |
| | `POST /v1/account/delete` | `{ ok }`: xoá tài khoản Firebase của người gửi vé, xem mục "Xoá tài khoản" |
| | `POST /v1/account/email/start` | body `{ email }` → `{ ok, verified }`: gửi thư xác minh, CHƯA gắn email. Xem mục "Gắn email" |
| | `POST /v1/account/email/finish` | body `{ email, password }` → `{ ok }`: email đã xác minh thì gắn email + mật khẩu |
| WS | `/v1/session?sid=…&claim=1\|0` | phiên máy, xem mục "Mỗi tài khoản một máy" |
| | `GET /v1/profile` | `{ rev, profile }`: hồ sơ lưu hộ (`rev` 0, `profile` null = chưa có) |
| | `PUT /v1/profile` | body `{ baseRev, profile }` → `{ rev }`; 400 `{ error: "invalid", reason }`; 409 `{ error: "conflict", rev, profile }`. Xem mục "Hồ sơ lưu hộ" |

## Mỗi tài khoản một máy (user chốt 01/12/2026)

Đúng HANDOFF Đăng nhập: máy vào sau đẩy máy trước ra, máy trước được báo **ngay** (`worker/src/game/session.ts`, `PlayerDO`).
- Màn Loading (sau đăng nhập, trước khi tải hồ sơ) máy tạo mã phiên ngẫu nhiên (32 hex), mở WS `/v1/session?sid=…&claim=1`. `PlayerDO` ghi khoá `session` = mã đó, gửi `{ t: "session", ok: true }`, và gửi `{ t: "kicked" }` + đóng **4409** cho mọi kết nối phiên khác của tài khoản. Kết nối giữ suốt lần chơi; ping do Cloudflare tự trả lời nên rảnh thì không tốn.
- Rớt mạng nối lại với `claim=0`: còn đúng phiên thì nhận, không thì bị đẩy ra luôn.
- Máy gửi mã phiên ở header `X-Coinpybara-Session` với mọi yêu cầu. Lưu hồ sơ (PUT), mở ván một người, phòng (`/v1/rooms/new`, vào phòng), ghép bàn, nối ván, gắn email mà sai phiên **hoặc không gửi mã phiên** → **403 `{ error: "kicked" }`** (WebSocket: nhận rồi đóng **4409** kèm `{ t: "kicked" }`). Không gửi mã phiên chỉ được khi chạy máy chủ trên máy (`DEV_AUTH=1`, test e2e) — rà lỗi 02/12 K24 bỏ đường cho app cũ. Đọc (GET hồ sơ, `/v1/me`, `/resume`), chat, rời / huỷ không chặn.
- Phía Unity: `Assets/Scripts/Account/SessionLink.cs`. Bị đẩy ra (tin `kicked`, đóng 4409, hay bất kỳ lệnh nào trả 403 `kicked` — `ServerRefusal.cs`) thì **về thẳng màn Loading** (`SessionLostWatcher.Kicked`, rà lỗi 02/12 #4–#6): gỡ Phòng chờ / màn ghép gửi lệnh rời phòng / huỷ ghép (lúc đó máy vẫn còn đăng nhập nên lệnh đi được), ván online thôi giữ kết nối (không Rời ván). Màn Loading hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC; bấm ĐĂNG NHẬP LẠI mới đăng xuất → màn Đăng nhập; đăng nhập xong thì nhận phiên lại → máy kia bị đẩy ra.
- Nhận phiên (`claim=1`) thì máy chủ hỏi Firebase tài khoản có bị khoá (vô hiệu hoá) không; các lệnh cần phiên hỏi lại mỗi **10 phút** (`PlayerDO.accountDisabled`, nhớ trong bộ nhớ). Bị khoá → **403 `{ error: "banned" }`** (WebSocket: đóng **4423**) → app về màn Loading, hiện hộp TÀI KHOẢN BỊ KHOÁ (rà lỗi 02/12 K22). Google lỗi / chưa có secret thì coi như không khoá.

## Hồ sơ lưu hộ (user chốt 01/12/2026)

Mức **"Lưu hộ"**: máy vẫn tự tính Quýt, Ngọc, đồ, gacha, nhiệm vụ, thành tựu, Hướng dẫn, hộp thư (PlayerPrefs); máy chủ chỉ cất bản sao theo tài khoản (`PlayerDO`, khoá `profile`) để đổi máy / cài lại vẫn còn. Cài đặt máy, tên, phiên đăng nhập không nằm trong hồ sơ.

- **Kiểm mức 1** (`worker/src/game/profile.ts`): từ chối hồ sơ có số Quýt/Ngọc âm hoặc trên 10 triệu, đồ không có trong game, "MỚI" / trang bị món chưa có (món mặc định thì được), màn ngoài 1..số màn, ngày sai dạng, thiếu / thừa trường, thư hỏng, quá 64 KB. **Không** đối chiếu lý do cộng / trừ (mức 2, user không làm) — sửa số trong giới hạn vẫn lọt.
- **Danh sách đồ:** `worker/src/game/profileCatalog.json`, do Unity xuất từ `Assets/Data/ShopCatalog.asset` + món thưởng `Assets/Tutorial/Levels` (Coinpybara ▸ Công cụ lẻ ▸ Xuất danh sách đồ cho máy chủ; **lưu ShopCatalog hoặc một màn là tự xuất**). Đừng sửa tay. **Thêm đồ mới phải deploy**, không thì máy chủ từ chối hồ sơ của ai có món đó.
- **Hai máy cùng tài khoản:** mỗi lần ghi `rev` tăng 1; máy gửi với `baseRev` cũ thì nhận 409 kèm bản đang cất, máy đó lấy bản này, bỏ thay đổi chưa gửi.
- Xoá tài khoản (`/v1/account/delete`) xoá luôn hồ sơ. Deploy không đụng hồ sơ.
- Phía Unity: `Assets/Scripts/Account/CloudSave.cs` (tải lúc Loading, gửi gom 2 giây một lần), dạng JSON ở `Assets/Scripts/Tutorial/PlayerProfile.Cloud.cs` — đổi một bên phải đổi bên kia.

## Kết nối: vé, phiên bản, tên, tin nhắn

- **Vé:** header `Authorization: Bearer <Firebase ID token>` cho mọi đường, kể cả WebSocket (lỗi 6.6). `?token=…` chỉ nhận khi chạy máy chủ trên máy (`DEV_AUTH=1` — test e2e, vì WebSocket của Node không đặt được header); bản thật bỏ hẳn (rà lỗi 02/12 K24). Worker không chuyển vé xuống Durable Object, không ghi vé vào log.
- **Phiên bản app:** header `X-Coinpybara-Version` = `Application.version`, mọi yêu cầu (so với `MIN_APP_VERSION` — mục "Bảo trì, bắt buộc cập nhật").
- **Tên và nhân vật:** `?name=…&char=…`. Tên bị bỏ ký tự điều khiển, ký tự vô hình, dấu `<` `>`, tối đa 24 ký tự, rồi lọc từ cấm như chat (từ cấm thành `***`). Đây là tên mọi người khác thấy: chat Thế giới, Phòng chờ, bàn ghép, ván.
- **Tin nhắn:** xem [worker/src/game/protocol.ts](worker/src/game/protocol.ts).

## Chốt chặn (đợt 6, user chốt 30/11/2026)

Đếm trong bộ nhớ của Durable Object, không tốn dòng ghi. Ngưỡng là hằng số có chú thích ở `worker/src/game/rateLimit.ts` và `protocol.ts`.

| Chốt | Ngưỡng | Vượt thì |
|---|---|---|
| Tin WebSocket, theo uid trong từng Durable Object (gộp mọi kết nối của uid đó) | Xô token: dồn tối đa **20** tin, nạp lại **5 tin/giây** | Đóng mọi kết nối của người đó ở Durable Object đó, mã **4429**, lý do `too many messages (rate limit)`. Nối lại được ngay như rớt mạng |
| Mở ván một người (`POST /v1/solo`), đếm ở `PlayerDO` | **10** lần / **10 phút** | **429** `{ error: "tooMany", retryAfterMs }`, header `Retry-After` (giây) |
| Mở phòng (WS `/v1/rooms/new`), đếm riêng ở `PlayerDO` | **10** lần / **10 phút** | như trên (WS: bắt tay bị trả 429) |
| Gửi thư xác minh (`POST /v1/account/email/start`), đếm ở `PlayerDO` và **lưu lại** (khoá `emailSends`) | **5** lần / **1 giờ** mỗi tài khoản (rà lỗi 02/12 K4) | **429** `{ ok: false, code: "too_many" }`, header `Retry-After` |
| Tin máy khách gửi lên | **8 KB** (UTF-8) | Bỏ im lặng trước `JSON.parse`, như tin JSON hỏng. Chat còn bị cắt thô 2000 ký tự trước khi làm sạch |

- Chuỗi trần `"ping"` (Cloudflare tự trả lời) không tới Durable Object nên không tính. Người chơi thật không chạm ngưỡng: ping JSON kiểu cũ 1 tin / 4 s, chat Thế giới 1 tin / 3 s, lệnh trong ván theo nhịp hoạt ảnh.
- Bị đóng 4429 lúc ở phòng thì vẫn giữ ghế; ở màn ghép thì vẫn giữ vé (đợt 3: rớt mạng không mất ghế / vé).
- **Chỉ ghi khi đổi:** ván (`m`), phòng (`room`), ghép bàn (`mm`) chỉ `storage.put` khi bản lưu khác lần ghi trước (`saveGate.ts`). Lệnh bị từ chối, chat Phòng chờ, nối lại, bấm lại đúng trạng thái cũ không tốn dòng ghi.

## Xoá tài khoản (lỗi 4.3, user chốt 30/11/2026)

`POST /v1/account/delete`, header `Authorization: Bearer <Firebase ID token>` (chỉ nhận vé ở header, không nhận vé chạy thử `dev:`; thân tin bỏ qua). Máy chủ kiểm vé, rồi xoá đúng uid đó trên Firebase Auth bằng quyền quản trị (REST Identity Toolkit `projects/{dự án}/accounts:delete`, access token OAuth2 của service account, nhớ tới gần hết hạn). Không cần "vừa đăng nhập gần đây" như khi app tự xoá.

| Trả về | Nghĩa |
|---|---|
| `200 { ok: true }` | Đã xoá (hoặc tài khoản vốn không còn) và đã dọn dữ liệu máy chủ của uid: `PlayerDO` (`wipe()`: khoá ghép trận, con trỏ "ván đang chơi", hồ sơ lưu hộ, phiên máy, lượt gắn email đang chờ kèm tài khoản tạm) |
| `401 { ok: false, code: "unauthorized" }` | Thiếu vé / vé sai / hết hạn |
| `405 { ok: false, code: "method_not_allowed" }` | Không phải POST |
| `503 { ok: false, code: "not_configured" }` | Chưa đặt secret, khoá sai / bị thu hồi, khác dự án, hoặc service account thiếu quyền. Chưa xoá gì |
| `502 { ok: false, code: "upstream" }` | Google lỗi / không trả lời. Chưa dọn gì ở máy chủ, thử lại sau |

Firebase chưa xoá được thì máy chủ không dọn gì (không ai "xoá hỏng" để thoát khoá ghép). Không dọn (tự hết hạn): ghế trong phòng chờ (phòng tự đóng 10 phút), vé ghép bàn (xoá khi hết giờ xác nhận hoặc vắng 10 phút), bản ghi ván có tên + uid (xoá khi ván hết hạn giữ), tên trong 20 tin chat Thế giới gần nhất.

**Đặt khoá quản trị (secret `FIREBASE_SERVICE_ACCOUNT`, làm một lần):**

1. Mở Firebase Console, dự án `coinpybara-a7d66` ▸ bánh răng ▸ **Project settings** ▸ thẻ **Service accounts**.
2. Ở mục Firebase Admin SDK, bấm **Generate new private key** ▸ **Generate key**. Trình duyệt tải về một file JSON. File này là chìa khoá quản trị: không gửi ai, không để trong thư mục dự án, không commit.
3. Chép file đó vào một thư mục KHÔNG có dấu cách, ngoài dự án, ví dụ `C:\khoa\coinpybara-admin.json`.
4. Mở cửa sổ lệnh (cmd hoặc PowerShell), chạy:
   ```
   cd D:\Coinpybara\Server\worker
   cmd /c "npx wrangler secret put FIREBASE_SERVICE_ACCOUNT < C:\khoa\coinpybara-admin.json"
   ```
   Lệnh này đẩy nguyên nội dung file lên Cloudflare làm secret (cần đã `npx wrangler login`). Đừng dán tay vào ô hỏi của wrangler, vì file có nhiều dòng.
   **Lưu ý:** đặt / đổi secret tạo một phiên bản Worker mới, nên cơ chế "mỗi lần deploy dọn sạch" coi như một lần deploy: ván đang chơi, phòng chờ, vé ghép bàn bị xoá. Làm lúc vắng người, hoặc làm cùng đợt với `npm run deploy`.
5. Xoá `C:\khoa\coinpybara-admin.json` (hoặc cất vào chỗ an toàn).
6. Chưa deploy bản có lệnh xoá thì `npm run deploy`. Đặt secret trước hay sau deploy đều được.
7. Kiểm: `npx wrangler secret list` phải thấy `FIREBASE_SERVICE_ACCOUNT`. Trong game: tài khoản khách cũ bấm Đăng xuất / Xoá tài khoản phải thành công.

Đổi khoá: tạo khoá mới (bước 1–3), rồi xoá khoá cũ ở Google Cloud Console ▸ IAM ▸ Service accounts ▸ `firebase-adminsdk-…` ▸ Keys. Chạy trên máy (`npm run dev`) không có secret: lệnh xoá trả 503.

## Gắn email (lỗi 4.10, user chốt 02/12/2026: máy chủ gắn sau khi xác minh)

Trước đây app gắn email + mật khẩu vào tài khoản ngay rồi mới gửi thư xác minh. Trong lúc chờ, chủ thật của hộp thư (khách gõ nhầm email người khác) bấm Quên mật khẩu, hoặc Đăng nhập Google nếu là Gmail, là vào được tài khoản của khách. Nay email chỉ được gắn sau khi xác minh (`worker/src/game/emailLink.ts`, test `test/emailLink.test.ts`):

1. `POST /v1/account/email/start { email }`: máy chủ tạo một **tài khoản tạm** Firebase (uid `mailcheck_…`, mật khẩu ngẫu nhiên chỉ máy chủ biết) mang email đó, đăng nhập vào nó bằng mã khoá web, rồi nhờ Firebase gửi thư xác minh (mẫu thư tiếng Việt của dự án). Tài khoản người chơi chưa đổi gì. Gọi lại cùng email = gửi lại thư. `verified: true` = đã bấm link từ trước, không gửi thư, app gắn luôn.
2. Người chơi bấm link trong thư (tài khoản tạm thành "đã xác minh").
3. `POST /v1/account/email/finish { email, password }`: tài khoản tạm đã xác minh và **còn nguyên** thì máy chủ xoá nó, rồi gắn email (đã xác minh) + mật khẩu vào tài khoản người chơi bằng quyền quản trị (`accounts:update`). Mật khẩu đi qua máy chủ đúng một lần: không lưu, không ghi log. Đặt mật khẩu làm Firebase thu hồi phiên cũ, nên app đăng nhập lại ngay bằng email + mật khẩu (cùng tài khoản). Gọi lại khi đã gắn xong vẫn trả ok (app mất mạng trước khi kịp đăng nhập lại).

- **Còn nguyên** = chỉ có cách đăng nhập email / mật khẩu, không bị khoá, mật khẩu chưa đổi từ lúc tạo. Chủ thật của email mà đặt lại mật khẩu hay đăng nhập Google vào tài khoản tạm thì máy chủ không xoá nó (giờ là tài khoản của họ) và báo `taken`.
- Lượt chờ cất ở `PlayerDO` (khoá `emailLink`), sống **30 phút** tính từ lần gửi thư gần nhất (user chốt 02/12, trước là 24 giờ). Hẹn giờ (alarm) của `PlayerDO` xoá tài khoản tạm còn nguyên khi hết hạn. Tài khoản tạm quá hạn của người khác đang giữ đúng email đó cũng bị xoá khi có người bắt đầu với email này; "quá hạn" tính từ lần gửi thư gần nhất = `lastLoginAt` của tài khoản tạm (mỗi lần gửi thư máy chủ đăng nhập vào nó — rà lỗi 02/12 #30). Xoá tài khoản xoá luôn tài khoản tạm đang chờ.
- Lượt chờ chỉ ghi "đã xác minh" **sau khi** xoá xong tài khoản tạm; lần thử lại vẫn tra tài khoản tạm, còn mà không còn nguyên thì báo `taken`, không xoá (rà lỗi 02/12 #29).
- Mỗi tài khoản gửi tối đa 5 thư / giờ (mục "Chốt chặn").
- Tài khoản đã lỡ gắn email chưa xác minh từ bản cũ: gắn lại đúng email đó thì thư xác minh gửi thẳng cho tài khoản đó (bằng vé của người chơi), xác minh xong thì đặt mật khẩu. Gắn email khác thì email mới (đã xác minh) ghi đè.
- Chỉ nhận vé ở header, không nhận vé chạy thử `dev:`. Sai / thiếu mã phiên máy → 403 `{ error: "kicked" }`.
- Cần: secret `FIREBASE_SERVICE_ACCOUNT` (như Xoá tài khoản) và biến `FIREBASE_WEB_API_KEY` trong `wrangler.jsonc` (mã khoá web công khai, chính là `current_key` trong `google-services.json` của app, không phải bí mật). Thiếu một trong hai → 503 `not_configured`.

| Lỗi `{ ok: false, code }` | Nghĩa |
|---|---|
| `400 invalid_email` / `weak_password` | Email sai dạng (kể cả khi Firebase báo `INVALID_EMAIL` — rà lỗi 02/12 #28) / mật khẩu dưới 6 ký tự |
| `409 taken` | Email thuộc tài khoản khác, hoặc chủ thật của email đã chiếm tài khoản tạm |
| `409 unverified` | Chưa bấm link trong thư |
| `409 expired` | Quá 30 phút từ lần gửi thư gần nhất, hoặc chưa bắt đầu (gửi lại thư) |
| `429 too_many` | Quá 5 thư / giờ, hoặc Firebase chặn gửi thư dồn |
| `503 not_configured` / `502 upstream` | Như Xoá tài khoản |

## Quy tắc ván online (user chốt 28/11/2026)

| Việc | Giờ | Hết giờ thì |
|---|---|---|
| Đặt giá | 18 s | Bỏ cuộc (đánh dấu hết giờ) |
| Tung xúc xắc / đồng xu | 5 s | Máy chủ tung hộ |
| Chợ đen | 12 s | Bỏ qua (không tự tiêu tiền) |
| Chọn đối thủ / chọn bảo vật | 15 s | Chọn như bot |

- Giờ tính từ lúc **hoạt ảnh của bước trước ước chừng đã xong**. Máy chủ ước theo các nhịp chờ của `GameManager` ([pacing.ts](worker/src/game/pacing.ts)). Unity đổi nhịp thì sửa ở đó cho khớp.
- **Chờ load (user chốt 29/11/2026):** ván mới chờ mọi người thật báo `loaded` (thanh Loading của họ dừng ở 80%), tối đa **60 s**. Quá giờ thì bắt đầu luôn, kệ người chưa xong; vào sau vẫn lấy lại ghế. Bot không cần chờ.
- **Bốc thẻ chọn lượt** (Docs/HANDOFF_Coinpybara_BocTheChonLuot.md): tin `draw` mở pop-up.
  - n thẻ úp số 1..n, chia theo hạt giống ván (`drawNumbers`). Mọi người chọn cùng lúc trong 5 s.
  - **Đệm 1,5 s (user chốt 30/11/2026, `DRAW_LEAD_MS`):** ván online tính 5 s từ lúc gửi `draw` + 1,5 s, vì máy còn chạy nốt thanh Loading và vào sân rồi mới mở pop-up. Hạn chót = `draw` + 6,5 s. Ván một người không cộng.
  - Ai gửi `pick` trước thì được thẻ, người sau bị `reject` "Thẻ này đã có người chọn.". Máy khách chờ `drawPick` của mình mới nhô thẻ.
  - Bot chọn ở thời điểm ngẫu nhiên trong 0,5–2,5 s (ván online: sau đệm 1,5 s). Hết giờ thì máy chủ chọn hộ người chưa chọn. Số trên thẻ chỉ gửi lúc lật (`drawReveal`).
  - Người bốc số 1 đi đầu, rồi theo **vòng bàn**: lõi luật tạo sau khi lật, `seats` xoay cho người đó đứng đầu. Luật "người đầu tiên theo thứ tự lượt đủ bảo vật thì thắng" cũng tính từ người này.
  - Sau lật 1,55 s (giữ 1 s + đóng 0,55 s) mới tới hoạt ảnh mở ván. Vào lại giữa lúc bốc: `state.draw` có các lượt chọn và hạn chót.
- **Rớt mạng:** tới lượt người đó thì bot làm hộ. Nối lại thì nhận toàn bộ sự kiện từ đầu ván để tua tới chỗ hiện tại, rồi tự đánh từ lượt sau.
- **Rời ván:** bot đánh thay tới hết. Hạng tính như mọi người.
- **Xếp hạng (user chốt 30/11/2026):** y hệt bục thắng (`VictoryPodiumView.Rank`): người thắng, rồi nhiều bảo vật, rồi nhiều xu, rồi ghế nhỏ. **Bỏ luật "rời ván xếp chót"**: người rời ván xếp như mọi người, dòng hạng chỉ mang cờ `left`. Mỗi ghế đúng một dòng. **Khi làm Xếp hạng (user chốt 02/12/2026, K34):** người có cờ `left` mà thua thì vẫn bị trừ điểm, đáng ra thắng thì không được cộng; người còn lại tính điểm như thường (thay quyết định cũ "không tính điểm ván có người Rời ván").
- **Ván xong khi mình vắng (user chốt 30/11/2026):** hết ván thì chỉ gỡ "ván đang chơi" của người **đang kết nối thật**: socket còn ping tự trả lời trong 15 s gần nhất (`getWebSocketAutoResponseTimestamp`, máy khách gửi chuỗi "ping" 4 s một lần). Socket đã chết mà chưa đóng không tính. Người vắng (rớt mạng, tắt game) giữ lại, nên `/v1/me` vẫn trả `matchId`. Mở lại game: `GET /v1/matches/{id}/resume` trả `ended: true` (hoặc nối WS: `state.result` khác null) và máy chủ gỡ con trỏ của người đó. Không mở lại thì gỡ lúc ván hết hạn giữ 24 giờ.
- **Ghép nhanh:** bàn tìm người thật 30 s. Chưa đủ thì bot giấu kín (tên người, không nhãn) vào từng ghế, cách nhau 1,5 s. Đủ người thì xác nhận 15 s.
- **Cả bàn xác nhận xong:** máy chủ tạo ván TRƯỚC rồi mới gửi `match`. Tạo ván hỏng (thử 2 lần) thì cả bàn về tìm tiếp (`requeued`, đủ ghế thì xác nhận lại), vé còn nguyên, không khoá ai, không nhớ tin `match` của ván hỏng (rà lỗi 02/12 K35, lỗi 3.7 — trước đây mọi người vẫn được báo ghép xong rồi vào ván gặp `notFound`).
- **Ảnh chụp ván** (tin `state`) mang thêm `players[i].everJailed` (đã từng vào tù — thành tựu "Ra Tù Làm Vua" không mất khi dựng lại bàn, #47) và `auction.startBid` (giá sàn — cao độ tiếng đặt giá, #38).
- **Rớt mạng ở màn ghép (user chốt 30/11/2026):** KHÔNG mất vé, lúc đang tìm hay lúc xác nhận, đi một mình hay theo nhóm. Vé vẫn tìm, vẫn được xếp bàn; bàn quay lại tìm cũng không rút người rớt ra. Máy tự nối lại bằng `join(ticketId)`. Tới lượt xác nhận mà chưa về bấm SẴN SÀNG thì xử như hết giờ. Vé đang tìm có người mất kết nối quá **10 phút** thì xoá (không khoá; vé nhóm: `cancelled` reason `offline` + phòng mở lại).
- **Nối lại bằng vé cũ (user chốt 30/11/2026):** gửi `{ t: "join", ticketId }` (cả vé Ghép nhanh). Vé còn thì nhận `queued` + `seats`. Vé đã xong trong **10 phút** thì nhận lại **đúng tin** đã gửi lúc trước: `match` (bàn đủ người, mở ván) hoặc `expelled` (hết giờ / bị loại, kèm `ban`). Lần gửi trước hỏng giữa chừng thì vẫn gửi lại tin đã nhớ (`expelled` chưa kịp ghi khoá thì `ban: null`). Không có thì `{ t: "error", code: "ticket" }`.
- **Ghép nhanh lại khi vé cũ còn ở bàn đang xác nhận** (kể cả vé nhóm): không tạo vé mới — nhận `queued` mang **vé cũ** rồi `seats` (pha xác nhận, hạn chót còn lại, SẴN SÀNG đã bấm). Vé cũ đang tìm: vé một mình thì bỏ; vé nhóm thì cả nhóm bị huỷ (`cancelled`, `by` = mình).
- **Hết 15 s xác nhận:**
  - người chưa bấm bị khoá ghép (5 / 10 / 20 / 30 phút; 6 tiếng không vi phạm thì về 5);
  - người cùng nhóm với họ thì về (không bị khoá);
  - các nhóm khác ghép tiếp.
- **Huỷ ghép** chủ động không tính vi phạm; vé nhóm thì cả nhóm bị huỷ, mọi người nhận `{ t: "cancelled", by: <uid người bấm> }`, phòng mở lại. Bị đẩy ra ngoài ý muốn (`abandon`) thì luôn tính. Đang bị khoá thì không Ghép nhanh, không xuất phát từ phòng được.

## Phòng chờ (user chốt 30/11/2026)

- **Rớt mạng không rời phòng:** giữ ghế tới khi phòng tự đóng (10 phút). Tin `room` có `players[i].online` (máy cũ thiếu trường này thì coi là `true`). Khách rớt mạng bị bỏ Sẵn sàng, nên chủ phòng chưa XUẤT PHÁT được; chủ phòng vẫn mời họ ra được.
- **Chủ phòng rớt quá 60 s** mà còn người thật khác đang kết nối: vương miện sang người kế tiếp (tin `room` với `hostId` mới + dòng chat hệ thống "X mất kết nối. Y giờ là chủ phòng."). Chủ cũ quay lại vẫn đúng ghế, thành người thường. Mọi người đều rớt: phòng vẫn giữ tới hạn 10 phút.
- **Nối lại bằng mã:** nhận lại đúng ghế (theo uid), `online` = true, cả phòng nhận tin `room`. Kết nối **nối lại** (app gửi `?rejoin=1`) của người không còn ghế (vừa rời phòng bằng HTTP) → `joined: NotFound`, không thành ghế mới (rà lỗi 02/12 #49 — trước đây để lại "ghế ma").
- **Lỡ tin XUẤT PHÁT (rà lỗi 02/12 #15):** người có ghế nối lại lúc cả phòng đang ghép bàn thì được gửi lại `goMatchmaking` (kèm vé — phòng nhớ vé ở `ticket`). XUẤT PHÁT đủ ghế: phòng giữ thêm **60 s** (`GONE_MATCH_KEEP_MS`) để gửi lại `goMatch` đúng ghế cho người nối lại, rồi mới giải tán.
- **XUẤT PHÁT** chạy liền một mạch (`blockConcurrencyWhile`), cờ "đã xuất phát" đặt ngay: bấm hai lần không ra hai ván. Có người đang bị khoá ghép → `{ t: "error", code: "banned", message, uid, ban }`; app hiện ở Phòng chờ (là chính mình thì câu khoá kèm thời gian còn lại — #18).
- **Rời phòng lúc đã XUẤT PHÁT:** huỷ ghép cả nhóm — mọi người nhận `{ t: "cancelled", by, reason: "left" }` và phòng mở lại (`back`); người rời không bị khoá, không còn trong phòng. Bỏ qua nếu người đó còn kết nối ghép bàn đang mở (máy của họ tự gửi `cancel` / `abandon`).

## Ván một người: Chơi với máy, Hướng dẫn (đợt 1 chuyển luật lên máy chủ, 29/11/2026)

Theo Docs/HANDOFF_Coinpybara_LuatChayMayChu.md. Mở bằng `POST /v1/solo` với `{ "mode": "bots", "players": 2–4 }` hoặc `{ "mode": "tutorial", "level": 1–10 }`, nhận `{ matchId }`, rồi nối `/v1/matches/{id}` như ván online (cùng giao thức).

- **Bot quyết ngay:** máy chủ chạy lõi luật một mạch tới chỗ đầu tiên cần người chơi, gửi cả loạt sự kiện trong một tin `ev`. Không có hẹn giờ cho lượt bot.
- **Không hạn chót ở máy chủ:** đồng hồ đặt giá / tung / Chợ đen chạy ở Unity; hết giờ Unity gửi lệnh có `timeout: true`. Máy chủ cứ chờ, nên các chốt Hướng dẫn phía Unity giữ nguyên được.
- **Chơi với máy** bốc thẻ y như ván online: bot chọn thật ở 0,5–2,5 s, hết 5 s máy chủ chọn hộ (hẹn giờ chỉ trong lúc bốc, user chốt 29/11/2026). **Hướng dẫn** không bốc thẻ — mình đi trước. Có bước chờ load 60 s như ván online (từ Phụ lục 64): bốc thẻ khi app báo `loaded`, quá 60 s thì vào luôn.
- **Rớt mạng:** ván đứng chờ, nối lại thì nhận đủ sự kiện. Không ghi "ván đang chơi" (không có màn Vào lại), không tính khoá ghép.
- **Bỏ dở:** 1 giờ không có lệnh nào thì xoá (một hẹn giờ duy nhất, kiểm lại theo lệnh gần nhất). Rời ván = xoá ngay. Ván xong giữ 10 phút.
- **Kịch bản Hướng dẫn:** `worker/src/game/tutorialLevels.json`, do Unity xuất từ `Assets/Tutorial/Levels/Level_xx.asset` (Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ; **lưu một màn là tự xuất**). Đừng sửa tay. Bot đặt giá theo kịch bản ở `worker/src/game/tutorial.ts` (chỉ có ở máy chủ). Sửa màn xong phải deploy máy chủ.

## Phiên bản luật

`worker/src/game/version.ts` — `RULES_VERSION`. Mỗi ván ghi số này lúc tạo. Máy chủ dựng lại ván bằng cách phát lại chuỗi lệnh, nên ván dở mang phiên bản khác thì không phát lại được: máy khách nhận `{ t: "error", code: "outdated" }`, ván bị xoá. **Tăng số này** mỗi lần đổi luật làm khác kết quả (lõi luật, bot, kịch bản Hướng dẫn, chia số bốc thẻ), trước khi deploy.

Từ 30/11/2026 mọi lần deploy đều xoá ván đang chơi (mục "Mỗi lần deploy dọn sạch" ở trên), nên tạm thời số này không còn tác dụng riêng. Vẫn giữ quy ước tăng số để khi bỏ cơ chế dọn theo deploy thì không phải nhớ lại.

**Phát lại hỏng (lỗi 6.4):** bản lưu cùng phiên bản mà phát lại chuỗi lệnh bị lõi từ chối (vd đổi luật / kịch bản mà quên tăng số) thì `MatchDO` ghi `console.error` (matchId, phiên bản lúc tạo, `RULES_VERSION` đang chạy, số lệnh, lỗi) rồi xử như ván lỗi thời: gửi `outdated`, gỡ "ván đang chơi", xoá. Hẹn giờ và `/resume` không ném lỗi mãi nữa. Xem log: Cloudflare dashboard ▸ Workers ▸ coinpybara ▸ Logs.

## Hạn mức gói Free (đo 29/11/2026)

- Chỗ thắt: **100.000 dòng ghi bộ nhớ / ngày**. Ván một người ghi một dòng sau mỗi lệnh của mình (~50/ván) → ~1.800 ván/ngày. Ván online 4 người ~200 dòng/ván (hẹn giờ và bản lưu đều chỉ ghi khi đổi — mục "Chốt chặn").
- CPU: bot chạy một mạch ≤ 2,5 ms, phát lại cả ván ≤ 1 ms — xa mức 10 ms.
- Ping: gửi chuỗi trần "ping" để Cloudflare tự trả "pong" (không tính lượt gọi).

## Chạy

Cần Node.js 22 trở lên (máy dev: Node 24 ở `C:\Program Files\nodejs`). `npm test` chạy `node --test "lib/test/*.test.js"` (Node tự khớp mẫu tên file, chạy được cả cmd lẫn bash).

```
cd Server/worker
npm install            # lần đầu
npm test               # kiểm kiểu + toàn bộ test (ván mẫu, logic máy chủ, vé đăng nhập)
npm run dev            # chạy máy chủ trên máy: http://127.0.0.1:8787 (giả lập Cloudflare, không cần tài khoản)
npm run e2e            # (cửa sổ khác, khi dev đang chạy) giả vài người chơi qua WebSocket thật, ~1 phút
```

- `npm run dev` đọc file `worker/.dev.vars` (không commit). File này có `DEV_AUTH=1`, để chấp nhận vé chạy thử dạng `dev:<uid>`.
- Bản deploy **không có** biến đó, nên chỉ nhận vé Firebase thật.

## Deploy

```
cd Server/worker
npx wrangler login     # mở trình duyệt, bạn bấm cho phép
npm run deploy
```

### Bảo trì, bắt buộc cập nhật, email hỗ trợ (user chốt 02/12/2026)

Trước đây ba thứ này chỉ có trong cấu hình giả của app (`FakeAuthConfig`, đã bỏ). Nay máy chủ báo trong `GET /v1/health` (`worker/src/game/status.ts`). Màn Loading vốn hỏi `/v1/health` để lấy giờ. Đặt bằng biến trong `worker/wrangler.jsonc` ("vars"), sửa xong `npm run deploy`. Để trống là tắt.

| Biến | Có chữ thì |
|---|---|
| `MAINTENANCE_UNTIL` | Đang bảo trì. Chữ là giờ dự kiến xong, hiện nguyên văn: "Dự kiến xong lúc 15:00 hôm nay. Bạn quay lại sau nhé!" (dạng gì cũng được, kể cả `2026-12-03T15:00:00`). **Máy chủ từ chối mọi yêu cầu** trừ `/v1/health`: 503 `{ error: "maintenance", until }` (WebSocket: đóng **4503**) — `worker/src/game/gate.ts`. |
| `MIN_APP_VERSION` | App có phiên bản (Unity ▸ Player Settings ▸ Version, `Application.version`, gửi ở header `X-Coinpybara-Version`) thấp hơn số này, hoặc không gửi (app trước 02/12/2026) → máy chủ từ chối: 426 `{ error: "update", minAppVersion }` (WebSocket: đóng **4426**). Dạng số chấm, vd `0.2.0`. Sai dạng thì máy chủ bỏ qua và ghi lỗi. Dùng khi máy chủ đổi cách nói chuyện mà app cũ không theo được. |
| `SUPPORT_EMAIL` | Hộp TÀI KHOẢN BỊ KHOÁ thêm câu "Cần hỗ trợ, gửi email tới … kèm ID này.". Trống thì hộp bỏ câu đó. |

App (rà lỗi 02/12 #34, user chốt): nhận lời từ chối bảo trì / bắt cập nhật **ở bất kỳ đâu** (màn hình chính, giữa ván, Phòng chờ, nối lại) thì **về màn Loading, GIỮ đăng nhập** (`Assets/Scripts/Account/ServerRefusal.cs`); màn Loading hỏi lại `/v1/health` rồi hiện hộp MÁY CHỦ ĐANG BẢO TRÌ (THỬ LẠI hỏi lại máy chủ) hoặc CÓ BẢN MỚI. Không đăng xuất vì khách bị đăng xuất là mất hẳn tài khoản. Các nút ở màn Đăng nhập (kể cả Đăng ký, TÔI ĐÃ XÁC MINH, BẮT ĐẦU — rà lỗi 02/12 #32) cũng xét trước khi chạy. Không hỏi được `/v1/health` thì coi như mất mạng.

Địa chỉ: `https://coinpybara.coinpybara.workers.dev` (deploy lần đầu 29/11/2026; máy dev đã đăng nhập Wrangler).

**Phải deploy lại** mỗi khi sửa code máy chủ, luật, bảng thẻ, màn Hướng dẫn (`tutorialLevels.json`), hoặc danh sách đồ (`profileCatalog.json`). Bản build Unity luôn gọi máy chủ thật, nên chưa deploy thì người chơi vẫn chạy bản cũ. Đổi luật làm khác kết quả thì tăng `RULES_VERSION` trước khi deploy.

**Mỗi lần deploy đưa mọi người ra:** ván đang chơi, phòng chờ, vé ghép bàn đều bị xoá, không ghi nhận gì (xem mục Durable Object). Cơ chế này giả định mỗi lần deploy là một phiên bản thay hẳn bản cũ (`npm run deploy`); **không dùng deploy từng phần** (gradual deployment — user chốt 02/12/2026).

## Luật chỉ có một bản

Từ 29/11/2026 luật chỉ còn bản TypeScript `worker/src/rules/`. Unity chỉ gửi lệnh và phát sự kiện máy chủ gửi về. Phần Unity còn giữ trong `Assets/Scripts/Rules/` chỉ để đọc tin nhắn: `MatchEvents.cs` (sự kiện, phải trùng tên trường với `matchEvents.ts`), `MatchIO.cs` (`Command`, `Pending`), `CardCatalog.cs` (đọc bảng thẻ).

Trong JSON, trường `type` (loại minigame) của sự kiện `MinigameStarted` đổi tên thành `minigameType`, vì `type` đã dùng để ghi tên sự kiện.

## Bảng thẻ

Bản gốc: `worker/src/rules/cardCatalog.ts`. Unity hiển thị tên, mô tả, giá, loại thẻ từ `Assets/Resources/Rules/CardCatalog.json` do máy chủ xuất:

```
cd Server/worker
npm run catalog        # ghi lại Assets/Resources/Rules/CardCatalog.json
```

Sửa thẻ mà quên chạy lệnh này thì `npm test` báo lỗi.

## Sửa luật thì làm gì

0. Tăng `RULES_VERSION` (`worker/src/game/version.ts`).
1. Sửa luật trong `Server/worker/src/rules/`. Có thêm sự kiện mới thì thêm lớp cùng tên, cùng trường vào `Assets/Scripts/Rules/MatchEvents.cs` và cho `GameManager` phát nó.
2. Đổi thẻ thì `npm run catalog`.
3. Sinh lại ván mẫu: `npm run golden`. Lệnh này chạy lại 360 ván và kiểm lõi tự nhất quán trước khi ghi.
4. `npm test`: phải qua hết.
5. Commit cùng lúc: code TS, `Server/golden/`, `Assets/Resources/Rules/CardCatalog.json` (nếu đổi), `MatchEvents.cs` (nếu đổi).

**Không đổi luật** mà `npm test` báo lệch ván mẫu = vừa vô tình đổi luật. Đừng sinh lại ván mẫu; tìm chỗ sửa sai.

Các lệnh khác:
- `npm run sim -- 3000`: tự đánh 3000 ván + 200 ván kịch bản, kiểm lõi tự nhất quán (không treo, xu không âm, phát lại ra y hệt, lệnh sai bị từ chối).
- `npm run dump -- random 12`: in một ván mẫu ra JSON dễ đọc.

Định dạng ván mẫu: [golden/README.md](golden/README.md).

## Đã biết, chưa xử lý

- **Máy "giấu kín" chỉ giấu trên giao diện (lỗi 6.7, user chốt 30/11/2026: để nguyên).** Trên màn hình, máy ở Ghép nhanh không có nhãn, hồ sơ giống người. Nhưng ai đọc dữ liệu mạng vẫn nhận ra: id `bot_…`, ghế có `human = false` / `online = false`, lượt của máy có `turn.by = "bot"` và không có hạn chót, máy không bao giờ có tin `presence`. Thời điểm vào bàn (đúng 30 s, cách nhau 1,5 s, ngồi cuối) cũng lộ.
- **Tài khoản đã lỡ gắn email chưa xác minh từ bản cũ (lỗi 4.10, đã sửa cho lần gắn mới 02/12/2026 — mục "Gắn email").** Tài khoản nào gắn email theo cách cũ mà chưa bấm link thì email đó VẪN là cách đăng nhập, tới khi người chơi gắn lại (đúng email đó hoặc email khác). Không tự gỡ lúc mở game: gỡ email + mật khẩu bằng quyền quản trị có thể làm Firebase thu hồi phiên, mà khách thì không đăng nhập lại được.
- **Chốt chặn chưa chặn hết (lỗi 6.1):** `GET /v1/health` không cần vé, và kẻ phá có thể tạo nhiều tài khoản khách, nên vẫn đốt được hạn mức 100.000 lượt gọi / ngày của gói Free. Chặn hẳn cần tên miền riêng + luật WAF của Cloudflare, hoặc gói trả phí. Bộ đếm trong bộ nhớ quên khi Durable Object bị gỡ khỏi bộ nhớ (PlayerDO: khoảng 1–2 phút không ai gọi), nên đếm số lần mở chỉ chặn được người mở dồn dập. Tin `queue` ở Ghép bàn (mỗi tin ~2 dòng ghi) vẫn được tới 5 tin/giây mỗi người.
- **Kẽ hở còn lại của Gắn email (rà lỗi 02/12 #27, user chốt chấp nhận):** thư xác minh tới hộp thư của chủ thật email. Khách gõ nhầm email người khác mà người đó lỡ bấm link thì email vẫn gắn vào tài khoản khách, rồi người đó dùng Quên mật khẩu là vào được tài khoản khách. Bấm link là cách Firebase xác minh, không có chỗ sửa nhỏ; cách kín hẳn là xác minh bằng mã (cần dịch vụ gửi thư riêng). Giảm rủi ro: mẫu thư xác minh trên Firebase Console có câu "Nếu bạn không tự thêm email này vào Coinpybara, đừng bấm link".
- **Máy có dữ liệu bản trước 01/12/2026 mất dữ liệu ở lần đồng bộ đầu nếu đăng nhập ở màn Đăng nhập (rà lỗi 02/12 #1, user chốt không sửa):** chỉ đường "phiên có sẵn lúc mở game" mới đưa dữ liệu trên máy lên. Chỉ máy thử dính (game chưa phát hành); người chơi thật luôn có dấu chủ dữ liệu từ lần đồng bộ đầu.
- **Chơi với máy có bước chờ load 60 s** (từ Phụ lục 64): app build trước tối 30/11/2026 không gửi `loaded` nên đứng sân 60 s mới bốc thẻ (app cũ giờ cũng không qua được chốt phiên — K24).
- **Lọc từ cấm chưa bắt kiểu viết tách** "đ.m", "v l", "f.u.c.k" (lỗi 6.3, user chốt để sau). Tên bị lọc nhầm khi trùng chữ viết tắt trong danh sách (vd "VL Team" thành "** Team", "Dick" thành "****").
