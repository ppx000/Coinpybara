# Máy chủ Coinpybara

Chạy trên **Cloudflare Workers + Durable Objects**, gói Free: không thu phí, không gắn thẻ. Đăng nhập vẫn dùng Firebase Auth. Phương án: [Docs/PhuongAn_ChoiOnline.md](../Docs/PhuongAn_ChoiOnline.md).

| Đợt | Nội dung | Trạng thái |
|---|---|---|
| 2 | Lõi luật TypeScript `worker/src/rules/` + bộ ván mẫu so khớp với C# | xong 28/11/2026 |
| 3 | Phòng chờ, Ghép nhanh, ván online (đồng hồ, bot thay, rớt mạng, vào lại, rời ván), khoá ghép trận | xong 28/11/2026, chạy thử trên máy, **chưa deploy** |
| 4 | Unity nối máy chủ thật (thay các `Local*Service` bản giả) | chưa làm |

## Cấu trúc

```
Server/
  golden/                   ván mẫu sinh từ bản C# (Tools/RulesGolden) — bản TS phải khớp
  worker/
    wrangler.jsonc          cấu hình Cloudflare: tên Worker, 4 Durable Object, mã dự án Firebase
    src/index.ts            Worker: kiểm vé Firebase, chuyển yêu cầu tới Durable Object
    src/rules/              lõi luật TypeScript (dịch từng dòng từ Assets/Scripts/Rules)
    src/game/               logic máy chủ — TypeScript thuần, test bằng đồng hồ giả
      protocol.ts           TIN NHẮN giữa Unity và máy chủ (đợt 4 làm theo file này)
      matchHost.ts          một ván: phát sự kiện, hẹn giờ, bot thay, kết quả
      matchmaker.ts         ghép bàn: 30 s rồi thêm bot giấu kín, xác nhận 15 s, khoá ghép
      room.ts               phòng chờ: mã 6 số, ghế, bot, mời ra, chat, xuất phát
      pacing.ts             giờ suy nghĩ + ước thời gian hoạt ảnh (theo nhịp của GameManager)
      bans.ts               mức khoá 5/10/20/30 phút
      auth.ts               kiểm vé đăng nhập Firebase (JWT RS256, WebCrypto)
    src/do/                 Durable Object: bọc logic trên vào WebSocket, lưu trữ, hẹn giờ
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
  - n thẻ úp số 1..n, chia theo hạt giống ván (`drawNumbers`, khớp `TurnDraw.Numbers` phía Unity). Mọi người chọn cùng lúc trong 5 s.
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

## Deploy (khi làm đợt 4)

```
cd Server/worker
npx wrangler login     # mở trình duyệt, bạn bấm cho phép
npm run deploy
```

Địa chỉ sẽ là `https://coinpybara.coinpybara.workers.dev`.

## Hai bộ luật

| | Ở đâu | Dùng cho |
|---|---|---|
| C# | `Assets/Scripts/Rules/` | Chơi offline với bot, màn Hướng dẫn |
| TypeScript | `Server/worker/src/rules/` | Chơi online (máy chủ quyết định) |

Bản TS dịch **từng dòng** từ bản C#: cùng tên hàm, cùng thứ tự bốc số ngẫu nhiên, cùng sự kiện, cùng câu từ chối lệnh sai. Khác biệt cú pháp duy nhất: chỗ C# trả kết quả qua callback (`r => t = r`), bản TS trả qua giá trị của generator (`const t = yield* ...`).

Trong JSON, trường `type` (loại minigame) của sự kiện `MinigameStarted` đổi tên thành `minigameType`, vì `type` đã dùng để ghi tên sự kiện.

## Sửa luật thì làm gì

1. Sửa bản C# (`Assets/Scripts/Rules/`).
2. Sửa **đúng chỗ đó** trong bản TS (`Server/worker/src/rules/`).
3. Sinh lại ván mẫu: `powershell -ExecutionPolicy Bypass -File Tools\RulesGolden\run.ps1 golden`.
4. `cd Server/worker && npm test`: phải qua hết.
5. Commit cả ba thứ: code C#, code TS, `Server/golden/`.

Các lệnh khác của công cụ C#:
- `run.ps1 sim 3000`: tự đánh 3000 ván + 200 ván kịch bản để kiểm riêng bản C#.
- `run.ps1 dump random 12`: in một ván mẫu ra JSON dễ đọc.

Định dạng ván mẫu: [golden/README.md](golden/README.md).
