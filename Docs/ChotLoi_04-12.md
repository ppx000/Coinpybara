# Chốt sửa lỗi — rà Đợt 5–7 (04/12/2026)

Rà chỉ đọc sau khi code xong dự án máy chủ giữ dữ liệu (a9bce86, 70177c9). Dữ liệu app ↔ máy chủ khớp đủ 14 lệnh. User chốt **sửa cả 4 nhóm** + kéo dài Rung Cây; CHƯA sửa (hết token) — phiên sau làm theo đây, rồi biên dịch (script Roslyn, xem memory coinpybara-build-check) và ✅.

## ✅ Gấp: Rung Cây kéo dài 30 ngày — xong 04/12 (deploy 94d81686)
Sự kiện đóng 0 giờ **06/12/2026** (gachaStart 2026-11-24, gachaDays 12). User chốt kéo thêm 30 ngày → **gachaDays 42** (đóng 05/01/2027). Sửa `ShopCatalog.asset` (Unity, gachaDays) + `Server/worker/src/game/config/shop.json` (`gacha.days`) cho khớp, `npm test`, deploy. Phải xong trước 06/12.

## Nhóm A — treo / mất tài khoản
1. **(Nặng) Hộp báo + vòng chờ bị ẩn trong màn chồng.** `NoticeDialog.Instance` (`UI/NoticeDialog.cs:57-68`) và `WaitCover.Instance` (`UI/WaitCover.cs:29-44`) Instantiate vào scene MainMenu, không `DontDestroyOnLoad`; `MainMenuController.OnOverlayLoaded` (`Menu/MainMenuController.cs:602`) tắt mọi root → Cửa hàng / Nhân vật / Kho đồ: không vòng chờ, không toast, mất mạng thì hộp ẩn + `Busy` kẹt. Sửa: `DontDestroyOnLoad` hai object (hoặc bỏ qua chúng khi tắt root).
2. **Mọi 401 → đăng xuất** (`Net/CommandRunner.cs:157-163`, `Account/ServerState.cs:122-127`, `Mail/ServerMailService.cs:66` → `ServerState.Gone`). Máy chủ trả 401 `unauthorized` cả khi tải khoá Google lỗi (`Server/worker/src/game/auth.ts` getKeys trong try) / vé hết hạn → khách mất tài khoản. Sửa: chỉ `Gone()` khi `Code == "deleted"`; còn lại coi như Offline (hộp MẤT KẾT NỐI + THỬ LẠI).
3. **503/426 lạ bị nuốt** (`Net/GameApi.cs:33` Global không xét Code; `ServerRefusal.Handle` chỉ xử lý maintenance/update) → nút im, Loading đứng (`Loading/ServerStateStep.cs` dừng im khi Refused). Sửa: Global chỉ khi Code là `maintenance`/`update` (403 kicked/banned/tutorialRequired giữ nguyên); 503/426 khác → Offline.
4. **`Busy` kẹt khi bị đẩy ra lúc hộp MẤT KẾT NỐI đang mở** (`CommandRunner.Offer`, `Busy` static chỉ hạ ở `Finish`). Sửa: lưu `ServerState.Epoch` lúc Run; Run mới gặp Busy mà epoch đã đổi → hạ Busy + WaitCover.

## Nhóm B — Hướng dẫn + quà
5. **Máy chủ không công nhận thắng mà vẫn hiện HOÀN THÀNH** (`Tutorial/TutorialManager.cs:473-476` `withReward(null)` rồi bảng thắng). Sửa (user chốt): lệnh lỗi thật (không Global/Stale) → hiện **bảng thua có sẵn (CHƠI LẠI)** + báo "Có lỗi xảy ra, thử lại sau nhé".
6. **Quà liên kết mất nếu `/v1/account/linked` hỏng** (`Account/FirebaseAccountService.cs:959-980` chỉ log). Sửa: `PlayerState` đọc thêm `giftGiven`; ở `ServerStateStep`, tài khoản KHÔNG phải khách mà `giftGiven == false` → gọi `GameApi.Linked` một lần (máy chủ chỉ tặng một lần).

## Nhóm C — lỗi nhẹ
7. `CommandRunner.Send`: `Apply(r)` ném lỗi thì `Finish()` không chạy → bọc try/finally.
8. Lệnh thư lỗi nghiệp vụ (alreadyClaimed, invalid mailId) chỉ `RefreshQuiet` state, không tải lại thư → gọi thêm `ServerMailService.Load`.
9. `Mail/ServerMailService.cs:141` bỏ `pendingShown` cả khi `mailPopupShown` hỏng → pop-up quà hiện lại; chỉ bỏ khi ok.
10. Console lỗi giả "Chưa tải state": `Net/ServerConfig.cs:72-78 ProfileQuery` đọc nhân vật trước khi có bản chụp → `!ServerState.Has` thì bỏ phần nhân vật (máy chủ lấy từ state).
11. `Tutorial/PlayerProfile.cs:101` `InOnboarding` chỉ xét màn 3, máy chủ đòi đủ 1–3 (`tutorialProgress.ts onboardingDone`) → `InOnboarding = NextOnboardingLevel() != -1`.

## Nhóm D — lỗi cũ
12. `Menu/LinkReminder.cs:18-19`: cờ "đã nhắc liên kết" lưu theo máy → gắn uid tài khoản vào khoá.

## Đã hỏi 04/12 (phiên sau)
- 1(f): **sửa 12 lỗi trước**, dự án cấu hình trên máy chủ làm sau (câu 1a–e hỏi khi bắt đầu dự án đó).
- 2: **sửa luôn cả 5 mục Nghi ngờ** cùng đợt.
- 3: **giữ `TOPUP_FREE` = 1 tới khi phát hành** (việc trước phát hành: tắt).

## Câu cần hỏi user khi tiếp tục (hỏi từng câu bằng hộp hỏi, TRƯỚC khi sửa)
1. **Dự án mới "cấu hình trên máy chủ" (user muốn 04/12):** chỉnh trên máy chủ, KHÔNG build lại app: **giá món trong Cửa hàng, tỉ lệ vật phẩm Rung Cây, thời gian sự kiện** (Rung Cây; có thể cả ưu đãi). Hiện các số này nằm cả trong APK (`ShopCatalog.asset`, app tự tính giá / mở-đóng / đếm ngược — vd `Shop/GachaService.cs:58-78, 124`) lẫn `Server/worker/src/game/config/shop.json` (Unity xuất → đổi phải deploy). Hướng: máy chủ giữ bảng số (Durable Object), app tải lúc Loading (`GET /v1/config`) thay vì đọc APK; Unity vẫn giữ hình + tên món. Lên kế hoạch như `KeHoach_MayChuGiuDuLieu.md`, hỏi từng câu:
   - (a) Phạm vi: giá món, tỉ lệ Rung Cây, ngày sự kiện — thêm gì nữa? (quà 7 ngày, giá 1 / 10 lượt, pity, gói Nạp, thưởng nhiệm vụ / thành tựu, danh sách ưu đãi…)
   - (b) Chỉnh bằng gì: trang web quản trị (có mật khẩu) / lệnh `npm run …` sửa file rồi gửi / sửa trên trang Cloudflare.
   - (c) Có hiệu lực: ngay lập tức hay hẹn giờ; app đang mở thấy giá mới lúc nào (vào lại Loading?); người đang bấm mua đúng lúc đổi giá → `priceChanged` (đã có).
   - (d) Thêm món MỚI (cần hình) vẫn phải build app — chấp nhận?
   - (e) Ghi lịch sử thay đổi (ai đổi, lúc nào)?
   - (f) Làm trước hay sau đợt sửa 12 lỗi? (Rung Cây đóng 06/12 vẫn phải kéo tay trước.)
2. **Các mục "Nghi ngờ" dưới đây:** sửa luôn cùng đợt, hay chỉ sửa khi thử thấy lỗi.
3. **Khi nào tắt nạp Ngọc miễn phí** (`TOPUP_FREE` đang "1" — câu 7: phát hành phải tắt).

## Nghi ngờ (chưa chắc, không sửa nếu không thấy khi thử)
- `RefreshQuiet` / `Load` ghi đè không so rev — trả lời cũ về muộn có thể đè bản mới (tạm thời).
- HTTP 200 không phải JSON (wifi công cộng) → "Có lỗi xảy ra" thay vì MẤT KẾT NỐI.
- Lệnh `seen` không đổi gì trên máy chủ không tăng rev → nhãn MỚI có thể hiện lại tới lần tải sau.
- `MainMenuController.Refresh` dựng lại thẻ màn mỗi `ProfileChanged` — xem có giật khi đang mở bảng chọn màn.
- `GachaService` `FromEntry` không bắt `kind` lạ.

## ✅ Kết quả sửa (04/12, phiên sau) — biên dịch Roslyn 0 lỗi, CHƯA chạy Unity
- **1** `MainMenuController.OnOverlayLoaded`: bỏ qua gốc có NoticeDialog / WaitCover khi tắt root (không dùng DontDestroyOnLoad — giữ vòng đời theo scene như cũ).
- **2** `ApiReply.Deleted` (401 + `deleted`) là trường hợp DUY NHẤT đăng xuất (CommandRunner, ServerState, ServerMailService); 401 khác → `Offline`.
- **3** `ApiReply.Global` = 403 kicked/banned/tutorialRequired + 503/426 maintenance/update (khớp ServerRefusal); 503/426 khác → `Offline`.
- **4** CommandRunner giữ lệnh đang khoá (`active`) + epoch lúc bấm + hộp MẤT KẾT NỐI của nó; lệnh mới gặp khoá mà epoch đã đổi hoặc hộp đã mất/đóng → gỡ khoá. Trả lời muộn của lệnh đã gỡ bị bỏ.
- **5** TutorialManager: lệnh tutorialComplete lỗi thật → bảng thua có sẵn (nút THỬ LẠI), không phát thưởng; báo nhanh "Có lỗi xảy ra…" do CommandRunner (mã lạ), riêng `busy` tự báo.
- **6** `PlayerState.giftGiven`; ServerStateStep sau khi tải thư: không phải khách + `giftGiven == false` → `GameApi.Linked` một lần, không chờ.
- **7** try/finally quanh `Apply`.
- **8** ServerMailService `Claim` / `Delete` lỗi → tải lại hộp thư.
- **9** `mailPopupShown` chỉ bỏ cờ khi ok. **Thêm (user chốt sửa luôn):** `mailRead` cũng vậy.
- **10** `ProfileQuery` chưa có state → chỉ gửi `name`.
- **11** `InOnboarding = NextOnboardingLevel() != -1`.
- **12** Khoá LinkReminder gắn uid.
- Nghi ngờ 1: `RefreshQuiet` bỏ bản rev cũ hơn (Load vẫn ghi đè). 2: trả lời không phải JSON (`NotJson`) → `Offline`. 3: **không phải lỗi** (seen không đổi gì thì state máy = máy chủ; có đổi thì rev tăng + app áp). 4: thẻ màn chỉ `Bind` lại khi đủ số, không dựng lại. 5: `kind` lạ — thêm `Enum.IsDefined`, Lịch sử bỏ riêng dòng lạ + LogError.
