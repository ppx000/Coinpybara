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
    wrangler.jsonc          cấu hình Cloudflare: tên Worker, 4 Durable Object, mã dự án Firebase
    src/index.ts            Worker: kiểm vé Firebase, chuyển yêu cầu tới Durable Object
    src/rules/              lõi luật — bản DUY NHẤT (Unity không còn luật)
    src/game/               logic máy chủ — TypeScript thuần, test bằng đồng hồ giả
      protocol.ts           TIN NHẮN giữa Unity và máy chủ (đợt 4 làm theo file này)
      matchHost.ts          một ván: phát sự kiện, hẹn giờ, bot thay, kết quả
      matchmaker.ts         ghép bàn: 30 s rồi thêm bot giấu kín, xác nhận 15 s, khoá ghép
      room.ts               phòng chờ: mã 6 số, ghế, bot, mời ra, chat, xuất phát
      pacing.ts             giờ suy nghĩ + ước thời gian hoạt ảnh (theo nhịp của GameManager)
      bans.ts               mức khoá 5/10/20/30 phút
      auth.ts               kiểm vé đăng nhập Firebase (JWT RS256, WebCrypto)
    src/do/                 Durable Object: bọc logic trên vào WebSocket, lưu trữ, hẹn giờ
    tools/golden.ts         sinh ván mẫu, xuất bảng thẻ cho Unity, tự đánh kiểm lõi (npm run golden / catalog / sim / dump)
    test/                   test Node (npm test)
    e2e/run.mjs             chạy thử đầu-cuối với máy chủ đang chạy trên máy
```

## Durable Object

| Tên | Mỗi cái là | Giữ gì |
|---|---|---|
| `PlayerDO` | một tài khoản | Khoá ghép trận; ván đang chơi (để mở lại game thì vào lại) |
| `RoomDO` | một mã phòng | Ghế, chủ phòng, ai sẵn sàng, danh sách bị mời ra; tự đóng sau 10 phút chưa xuất phát |
| `MatchmakerDO` | một cái chung (`global`) | Các vé ghép (một người, hoặc cả nhóm từ phòng) và các bàn đang ghép |
| `MatchDO` | một ván | Hạt giống + chuỗi lệnh. Thức dậy thì phát lại để dựng ván. Ván xong giữ thêm 24 giờ cho màn Vào lại |

Kết nối WebSocket dùng kiểu "ngủ đông" (hibernation): lúc không ai gửi gì thì Durable Object không tốn thời gian chạy.

## Đường dẫn

| | Đường dẫn | Trả về |
|---|---|---|
| | `GET /v1/health` | `{ ok, time }` |
| | `GET /v1/me` | `{ uid, ban, matchId }` |
| | `POST /v1/rooms` | `{ code }`: mở phòng, mình là chủ |
| | `POST /v1/solo` | `{ matchId }`: ván một người (Chơi với máy / Hướng dẫn), xem mục dưới |
| WS | `/v1/rooms/{mã}` | phòng chờ |
| WS | `/v1/mm` | ghép bàn |
| WS | `/v1/matches/{id}` | ván đấu |
| | `GET /v1/matches/{id}/resume` | thông tin cho màn Vào lại |

- **Vé:** header `Authorization: Bearer <Firebase ID token>`, hoặc `?token=…`.
- **Tên và nhân vật:** `?name=…&char=…`.
- **Tin nhắn:** xem [worker/src/game/protocol.ts](worker/src/game/protocol.ts).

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
  - Ai gửi `pick` trước thì được thẻ, người sau bị `reject` "Thẻ này đã có người chọn.". Máy khách chờ `drawPick` của mình mới nhô thẻ.
  - Bot chọn ở thời điểm ngẫu nhiên trong 0,5–2,5 s. Hết giờ thì máy chủ chọn hộ người chưa chọn. Số trên thẻ chỉ gửi lúc lật (`drawReveal`).
  - Người bốc số 1 đi đầu, rồi theo **vòng bàn**: lõi luật tạo sau khi lật, `seats` xoay cho người đó đứng đầu. Luật "người đầu tiên theo thứ tự lượt đủ bảo vật thì thắng" cũng tính từ người này.
  - Sau lật 1,55 s (giữ 1 s + đóng 0,55 s) mới tới hoạt ảnh mở ván. Vào lại giữa lúc bốc: `state.draw` có các lượt chọn và hạn chót.
- **Rớt mạng:** tới lượt người đó thì bot làm hộ. Nối lại thì nhận toàn bộ sự kiện từ đầu ván để tua tới chỗ hiện tại, rồi tự đánh từ lượt sau.
- **Rời ván:** bot đánh thay tới hết, người rời xếp chót.
- **Xếp hạng:** người thắng, rồi nhiều bảo vật, rồi nhiều xu, rồi ghế nhỏ (như `VictoryPodiumView`). Người rời ván đứng cuối.
- **Ghép nhanh:** bàn tìm người thật 30 s. Chưa đủ thì bot giấu kín (tên người, không nhãn) vào từng ghế, cách nhau 1,5 s. Đủ người thì xác nhận 15 s.
- **Hết 15 s xác nhận:**
  - người chưa bấm bị khoá ghép (5 / 10 / 20 / 30 phút; 6 tiếng không vi phạm thì về 5);
  - người cùng nhóm với họ thì về (không bị khoá);
  - các nhóm khác ghép tiếp.
- **Huỷ ghép** chủ động không tính vi phạm. Bị đẩy ra ngoài ý muốn (`abandon`) thì luôn tính. Đang bị khoá thì không Ghép nhanh, không xuất phát từ phòng được.

## Ván một người: Chơi với máy, Hướng dẫn (đợt 1 chuyển luật lên máy chủ, 29/11/2026)

Theo Docs/HANDOFF_Coinpybara_LuatChayMayChu.md. Mở bằng `POST /v1/solo` với `{ "mode": "bots", "players": 2–4 }` hoặc `{ "mode": "tutorial", "level": 1–10 }`, nhận `{ matchId }`, rồi nối `/v1/matches/{id}` như ván online (cùng giao thức).

- **Bot quyết ngay:** máy chủ chạy lõi luật một mạch tới chỗ đầu tiên cần người chơi, gửi cả loạt sự kiện trong một tin `ev`. Không có hẹn giờ cho lượt bot.
- **Không hạn chót ở máy chủ:** đồng hồ đặt giá / tung / Chợ đen chạy ở Unity; hết giờ Unity gửi lệnh có `timeout: true`. Máy chủ cứ chờ, nên các chốt Hướng dẫn phía Unity giữ nguyên được.
- **Chơi với máy** bốc thẻ y như ván online: bot chọn thật ở 0,5–2,5 s, hết 5 s máy chủ chọn hộ (hẹn giờ chỉ trong lúc bốc, user chốt 29/11/2026). **Hướng dẫn** không bốc thẻ — mình đi trước. Không có bước chờ load 60 s.
- **Rớt mạng:** ván đứng chờ, nối lại thì nhận đủ sự kiện. Không ghi "ván đang chơi" (không có màn Vào lại), không tính khoá ghép.
- **Bỏ dở:** 1 giờ không có lệnh nào thì xoá (một hẹn giờ duy nhất, kiểm lại theo lệnh gần nhất). Rời ván = xoá ngay. Ván xong giữ 10 phút.
- **Kịch bản Hướng dẫn:** `worker/src/game/tutorialLevels.json`, do Unity xuất từ `Assets/Tutorial/Levels/Level_xx.asset` (Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ; **lưu một màn là tự xuất**). Đừng sửa tay. Bot đặt giá theo kịch bản ở `worker/src/game/tutorial.ts` (chỉ có ở máy chủ). Sửa màn xong phải deploy máy chủ.

## Phiên bản luật

`worker/src/game/version.ts` — `RULES_VERSION`. Mỗi ván ghi số này lúc tạo. Máy chủ dựng lại ván bằng cách phát lại chuỗi lệnh, nên ván dở mang phiên bản khác thì không phát lại được: máy khách nhận `{ t: "error", code: "outdated" }`, ván bị xoá. **Tăng số này** mỗi lần đổi luật làm khác kết quả (lõi luật, bot, kịch bản Hướng dẫn, chia số bốc thẻ), trước khi deploy.

## Hạn mức gói Free (đo 29/11/2026)

- Chỗ thắt: **100.000 dòng ghi bộ nhớ / ngày**. Ván một người ghi một dòng sau mỗi lệnh của mình (~50/ván) → ~1.800 ván/ngày. Ván online 4 người ~200 dòng/ván (hẹn giờ chỉ ghi khi đổi).
- CPU: bot chạy một mạch ≤ 2,5 ms, phát lại cả ván ≤ 1 ms — xa mức 10 ms.
- Ping: gửi chuỗi trần "ping" để Cloudflare tự trả "pong" (không tính lượt gọi).

## Chạy

Cần Node.js. Máy dev dùng Node 26 ở `%LOCALAPPDATA%\Programs\node-v26.13.1-win-x64`, đã thêm vào PATH người dùng.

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

Địa chỉ: `https://coinpybara.coinpybara.workers.dev` (deploy lần đầu 29/11/2026; máy dev đã đăng nhập Wrangler).

**Phải deploy lại** mỗi khi sửa code máy chủ, luật, bảng thẻ, hoặc màn Hướng dẫn (`tutorialLevels.json`). Bản build Unity luôn gọi máy chủ thật, nên chưa deploy thì người chơi vẫn chạy bản cũ. Đổi luật làm khác kết quả thì tăng `RULES_VERSION` trước khi deploy.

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
