# Kế hoạch: máy chủ giữ dữ liệu (bỏ "Lưu hộ")

> **Tiến độ 04/12/2026:** Đợt 0–4 ✅ (máy chủ, đã deploy). Đợt 5 + 6 ✅ code xong GỘP một lượt, biên dịch 0 lỗi — Phụ lục 74 walkthrough. **Đợt 7 ✅ code xong 04/12** (đổi bản ngay hôm nay: `MIN_APP_VERSION` 0.2.0, bỏ hẳn Lưu hộ, menu Xoá tiến trình gọi máy chủ, dọn khoá PlayerPrefs cũ) — Phụ lục 75; `npm test` qua, C# biên dịch 0 lỗi, **chưa deploy, chưa chạy thử Unity**. Chi tiết: `Docs/BanGiao_03-12.md`.

Soạn 03/12/2026 từ khảo sát code (chưa sửa gì). Mục tiêu do user chốt ở `Docs/ChotLoi_02-12.md` (mục "Dự án máy chủ giữ dữ liệu"): mọi việc đụng tới tiền, đồ, tiến trình thành **lệnh gửi máy chủ**; app chỉ hiển thị. Gồm luôn #2, #3, #20–#23, #7, K16, K17, K21, K27, K32, K38. Nạp Ngọc thật (K40) làm sau dự án này.

## Hiện trạng

- Lưu hộ: app giữ toàn bộ hồ sơ (PlayerPrefs, `Tutorial/PlayerProfile.cs`), gửi nguyên khối lên `PUT /v1/profile` (`Account/CloudSave.cs`, `PlayerProfile.Cloud.cs`); máy chủ (`game/profile.ts`, `do/playerDO.ts`) chỉ kiểm "mức 1".
- Chỗ đổi dữ liệu trên app: `Shop/ShopService.cs`, `Shop/GachaService.cs` (quay bằng `UnityEngine.Random`), `Quests/QuestService.cs` + `QuestGameTracker.cs` (cộng nhiệm vụ từ sự kiện ván), `Achievements/AchievementService.cs`, `Mail/LocalMailService.cs` (app tự tạo thư quà), `Tutorial/TutorialManager.cs` (thưởng màn, mở tính năng).
- Có sẵn để dùng lại: chặn phiên `guardedBySession()`, chặn bảo trì/app cũ `gate.ts`, chốt tốc độ `slidingAllow`, `Net/ServerHttp.cs`, và móc cuối ván `MatchDO.recordHistory()` (vừa làm cho Lịch sử đấu — ghi cho mọi người thật kể cả người vắng).
- Danh mục: Cửa hàng / nhiệm vụ / thành tựu / Hướng dẫn có hình và UI nên **Unity là bản gốc**, xuất JSON sang máy chủ (như `ProfileServerExport.cs`, `TutorialServerExport.cs` đang làm).

## Kiến trúc đích

- **PlayerDO giữ một khối `state`**: Quýt, Ngọc, đồ, MỚI, trang bị, Hướng dẫn, quà 7 ngày, ưu đãi, Rung Cây (pity, lịch sử), nạp, nhiệm vụ, thành tựu, hạng gần đây, số liệu hồ sơ; hộp thư khoá riêng.
- **Lệnh HTTP**: `GET /v1/state`; `POST /v1/cmd/<lệnh>` (`buy`, `equip`, `seen`, `daily`, `spin`, `topup`, `questChest`, `questClaim`, `achClaim`, `tutorialComplete`, `mailRead`, `mailClaim`, `mailDelete`, …). Mọi lệnh trả lại `state` mới → app vẽ lại ngay (hết K16).
- **Không bị tính hai lần**: mỗi lần bấm có mã riêng; mất mạng gửi lại cùng mã thì máy chủ trả đúng kết quả cũ (hết #2; Rung Cây không quay lần hai).
- **Chống lệch giá**: lệnh mua gửi kèm giá app đang hiện; lệch (quên deploy) thì máy chủ từ chối, không trừ sai.
- **Ván → nhiệm vụ / thành tựu / hạng**: máy chủ tự tính từ sự kiện ván lúc ván xong (cùng chỗ ghi Lịch sử đấu).
- **Hướng dẫn**: app báo xong màn, máy chủ kiểm ván Hướng dẫn đó rồi mới phát thưởng.
- **Thư + quà**: máy chủ tạo (quà chào mừng, quà liên kết — gắn quà ngay lúc gắn email thành công, hết #7); thêm xoá thư (K32).
- **Hồ sơ người khác (K27)**: `GET /v1/players/{id}/card` số liệu thật.
- **Hồ sơ cũ**: xoá sạch lúc đổi sang bản mới (câu 2); app cũ bị buộc cập nhật (`MIN_APP_VERSION`).

## Các đợt

Đợt 0–4 chỉ máy chủ, thêm vào không phá app cũ, deploy dần. Đợt 5–7 phía Unity, ra chung một APK.

| Đợt | Nội dung | Việc của user |
|---|---|---|
| 0 | Xuất cấu hình Unity → máy chủ; khung `state` (không chuyển hồ sơ cũ — câu 2: xoá sạch) | Chạy menu xuất cấu hình một lần |
| 1 | PlayerDO `state` + khung lệnh, chống gửi trùng, tài khoản đã xoá | — |
| 2 | Mua, trang bị, quà 7 ngày, ưu đãi, Rung Cây trên máy chủ, nạp thử | — |
| 3 | Ván → nhiệm vụ, thành tựu, hạng; Hướng dẫn | — |
| 4 | Thư, quà, tài khoản, hồ sơ người khác, nhân vật trong ván lấy từ máy chủ | — |
| 5 | Unity: Cửa hàng, Rung Cây, quà ngày, trang bị, nạp qua lệnh; vòng chờ khi bấm | Thử trong Editor |
| 6 | Unity: nhiệm vụ, thành tựu, thư (nút xoá), Hướng dẫn, hồ sơ | Chạy lại menu Hộp thư, thử |
| 7 | Dọn lưu hộ, nâng `MIN_APP_VERSION`, tài liệu, deploy | Đổi version, build APK, cài lại máy thử |

## Quyết định

User chốt từng câu ngày 03/12/2026.

| # | Câu hỏi | Đề xuất | Chốt |
|---|---|---|---|
| 1 | Mất mạng có dùng Cửa hàng / nhận thưởng được không? | Không — chỉ xem; game vốn cần máy chủ | Không — chỉ xem (bấm mua/quay/nhận lúc mất mạng: hộp mất kết nối + THỬ LẠI) |
| 2 | Dữ liệu tài khoản thử hiện có | Tự chuyển sang, giữ đồ/tiền | **XOÁ SẠCH** — mọi tài khoản chơi lại từ đầu (giữ tên, cách đăng nhập); KHÔNG làm chuyển hồ sơ cũ |
| 3 | Nhiệm vụ, thành tựu tính hẳn trên máy chủ (số chỉ nhảy sau khi ván xong) | Có; người Rời ván tính tới lúc rời | Có; Rời ván tính tới lúc rời (không tính thắng) |
| 4 | Hướng dẫn 1–9 kiểm chặt đến đâu | Kiểm kịch bản đã chạy hết + lá bắt buộc đã mua | Kiểm kịch bản đã chạy hết + lá bắt buộc đã mua |
| 5 | Ưu đãi Cửa hàng 14 ngày | Một mốc chung cho mọi người (bỏ tính từ lần đầu mở) | Một mốc chung trong cấu hình |
| 6 | Chữ thư | Máy chủ lưu loại thư + số Ngọc, app dựng chữ | **Chữ trên máy chủ** — máy chủ gửi nguyên tiêu đề + nội dung thư |
| 7 | Nạp Ngọc trước khi có thanh toán thật | Bản thử tặng miễn phí qua cờ máy chủ, bản phát hành tắt | Bản thử tặng miễn phí, công tắc máy chủ, phát hành tắt |
| 8 | Khách xoá game mất dữ liệu (K17) | Giữ cảnh báo + khách không được nạp tiền thật | Khách không được nạp tiền thật (nhắc liên kết trước); giữ cảnh báo |
| 9 | Hồ sơ của máy giấu kín ở Ghép nhanh | Máy chủ trả số liệu giả ổn định | **Hiện trống** (chấp nhận người tinh ý đoán ra là máy) |
| 10 | Nhân vật trong ván lấy từ máy chủ (không tin app khai) | Có | Có, máy chủ tự lấy |
| 11 | Chơi với máy vẫn tính nhiệm vụ | Giữ, kèm chốt 10 ván / 10 phút sẵn có | Giữ, vẫn tính |
| 12 | Ngày ghé (chuỗi ngày) ghi ở lần tải đầu mỗi ngày | Có | Lần vào game đầu tiên trong ngày (giờ VN) |
| 13 | Máy chủ chặn chơi online khi chưa xong Hướng dẫn 1–3 | Có | Có, máy chủ chặn |
| 14 | Ngày đổi sang bản mới (máy thử phải cài APK mới) | Chốt khi xong Đợt 6 | **Chốt (04/12/2026): đổi bản NGAY 04/12/2026 (`MIN_APP_VERSION` 0.2.0)** |

---

## Phụ lục kỹ thuật (cho người làm)

Đọc kèm bảng Quyết định ở trên — quyết định của user THẮNG mọi chỗ dưới đây (đặc biệt: câu 2 xoá sạch → KHÔNG có migrate.ts; câu 6 chữ thư trên máy chủ; câu 9 bot hiện trống).

### A. Kiểm kê dữ liệu (PlayerPrefs, khoá do `PlayerProfile.cs` đặt)

| Mảng | Khoá | Chỗ ghi hiện nay | Cấu hình máy chủ cần |
|---|---|---|---|
| Quýt, Ngọc | `coinpybara.quyt` / `.ngoc` | `PlayerProfile.AddQuyt/AddNgoc/TrySpend*` ← ShopService (Buy, ClaimDaily), GachaService (Spin, TopUpService), QuestService (OpenChest, Claim), AchievementService (Claim), LocalMailService (Claim), TutorialManager | — |
| Đồ, MỚI | `unlockedItems`, `unseenItems` | `UnlockItem` (Buy, Gacha, Tutorial); `MarkSeen` ← CharacterScreen, InventoryScreen | ShopCatalog.asset: id, category, rarity, price, ownedByDefault, lockLabel/unlockSource |
| Trang bị | `equipped.<slot>` | ShopService.Equip (+ AchievementService.CheckFullSet) | slot theo category |
| Quà 7 ngày, ưu đãi | `daily.count`, `daily.last`, `offers.start` | ShopService.ClaimDaily, OfferDaysLeft | dailyQuyt[7], mốc ưu đãi CHUNG (câu 5), offerIds; ngày theo giờ VN UTC+7 (`ShopClock`) |
| Rung Cây | `gacha.pity/spins/history` | GachaService.Spin (`UnityEngine.Random`) | gachaStart/Days, giá 1 & 10 lượt, trọng số limited/common/quyt[], id nhân vật, gachaPity, quy đổi trùng 300/1000, gachaHistoryMax |
| Nạp Ngọc | `topup.done` | TopUpService.Purchase (cộng thẳng) | topUpPacks: id `ngoc_<n>`, ngoc, firstTimeDouble |
| Nhiệm vụ | `quest.{day,daily,total,chests,dailyCounted,claimed,migrated}` | QuestService (Add ← QuestEvents.Report, rollover, OpenChest, Claim) | QuestCatalog.asset: daily/journey (id, stat, target, reward), dailyPointsMax, chests[points,ngoc]. `QuestStat` lưu theo số thứ tự → exporter ghi TÊN enum |
| Thành tựu | `ach.{tiers,recent,coinsMax,streak,streakBest,lastDay,fullset}` | AchievementService (Claim, RecordVisit, ReportCoinsHeld, CheckFullSet) | AchievementCatalog.asset: areas, achievements (id, counter, targets[], rewards[], secret, lockLabel) |
| Hạng gần đây | `recentRanks` | PlayerProfile.RecordRecentRank ← QuestGameTracker | — |
| Hộp thư | `mail.items`, `mail.giftSent` | LocalMailService (AddGift ← FirebaseAccountService nhiều chỗ; Claim; Mark*) | Chữ thư chuyển lên máy chủ (câu 6) |
| Tính năng mở | `unlockedFeatures` | TutorialManager (thắng / thua đủ N lần) | unlocksOnWin, unlockFeaturesAfterLosses mỗi màn |
| Hướng dẫn | `levelsCompleted`, `losses.levelN` | TutorialManager.MarkLevelCompleted, RecordLoss; đọc ở LoadingScreenController, GameManager | winCondition, reward, unlocksOnWin, unlockFeaturesAfterLosses, winRelics |

Tác dụng phụ ẩn phải chuyển lên máy chủ: ShopService.Buy báo `QuestStat.ShopPurchase`; QuestService.Sync đặt `EquippedOtherCharacter`; AchievementService.RecordVisit (chuỗi ngày); Daily() tự sửa ngày nhận khi ngày lưu > hôm nay.

Nhiệm vụ cộng từ sự kiện ván (`Quests/QuestGameTracker.cs` nghe `MatchFeed`): GameWon, AuctionWon, DiceRolled (mục đích Relic), RelicChanged (gained), MinigameStarted (người chơi không ở tù), CoinsChanged (xu lớn nhất), StatusChanged (từng vào tù). Máy chủ có đủ trong `rules/matchEvents.ts`.

Hướng dẫn: hiện app quyết thắng (`TutorialManager.Win/Lose/GrantWinRewards`): màn 1–3 `AllStepsDone`, 4–9 `ScriptedDeckExhausted`, 10 `FinishFirst`. Thưởng trong `Level_xx.asset`; `tutorialLevels.json` hiện chỉ mang `winRelics`.

Cấu hình: Unity là bản gốc. Mở rộng `Assets/Editor/ProfileServerExport.cs` + `TutorialServerExport.cs` (tự xuất khi lưu asset) ghi JSON vào `Server/worker/src/game/config/` (shop, gacha, topups, quests, achievements, tutorial). `npm test` kiểm chéo cấu hình (id gacha có trong danh sách đồ, id nhiệm vụ không trùng, mọi counter/stat có bộ tính). Lệnh mua gửi kèm giá app đang hiện (`expect`); lệch → 409 `priceChanged`.

### B. Kiến trúc

- **PlayerDO khoá `state`** (một lần ghi mỗi lệnh, < 128 KB): `{v:2, rev, createdAt, quyt, ngoc, items[], unseen[], features[], equipped{slot:id}, tutorial{completed[], losses{}}, daily{count,last}, gacha{pity,spins,history[≤100]}, topUps[], quest{day,daily{},total{},chests[],dailyCounted[],claimed[]}, ach{tiers{},recent[],coinsMax,streak,streakBest,lastDay,fullset}, recentRanks[], stats{played,wins,relics,auctions}, giftGiven, idem[{reqId,resp}] (32 gần nhất)}`. Khoá `mail` riêng (≤100 thư, có tiêu đề + nội dung — câu 6). `history` đã có (K33).
- **HTTP**: `GET /v1/state` → `{rev, state, serverTime}`; `POST /v1/cmd/<op>` thân `{reqId, ...}`; op: buy, equip, seen, daily, spin, topup, questChest, questClaim, achClaim, tutorialComplete, mailRead, mailClaim, mailDelete, mailPopupShown. Thêm vào `guardedBySession()`. Trả `{ok, rev, state, result?}` hoặc `{ok:false, code}` (insufficient, owned, locked, notActive, priceChanged, alreadyClaimed, notReady, invalid, tooMany).
- **Lõi hàm thuần** `Server/worker/src/game/economy/`: state.ts, config.ts, shop.ts, gacha.ts, daily.ts, quests.ts, achievements.ts, mail.ts, tutorialProgress.ts, matchStats.ts, commands.ts. Chữ ký `(state, args, ctx{now, rng, config, uid}) → {state', result} | {error}`. `PlayerDO.command(op,args,reqId)`: đọc → kiểm reqId (có → trả lời cũ) → hàm thuần → ghi một lần; không `await` ra ngoài giữa đọc và ghi.
- **reqId**: app sinh GUID mỗi hành động, thử lại cùng reqId. Rung Cây: kết quả nằm trong trả lời cất sẵn. RNG `crypto.getRandomValues` (test: `rules/rng.ts` có hạt giống). App khoá nút + vòng chờ khi chờ; không cập nhật trước, trừ `seen`.
- **Ván → nhiệm vụ**: `matchStats.computeSeatStats(events, seat, cardCatalog, leftAtEventIdx?)` → played, won, auctionWon, mysteryBought, relicDiceRolled, relicGained, minigamePlayed, coinsHeldMax, jailWinner, rank. `MatchDO.recordHistory` gọi thêm `PlayerDO.creditMatch(matchId, stats)` (chống cộng lặp theo matchId). Chỉ khi `rec.tutorial == null`. Rời ván: tính tới chỉ số sự kiện lúc rời, không tính thắng (câu 3). Nhiệm vụ ngày reset theo ngày VN. `DailyQuestsDone`, `EquippedOtherCharacter`, `TutorialLevelsDone` máy chủ tự tính. Chuỗi ngày ghé: lần `GET /v1/state` đầu mỗi ngày VN (câu 12). Chơi với máy vẫn tính (câu 11).
- **Hướng dẫn**: `tutorialComplete {level, matchId}` — máy chủ kiểm ván HD đúng màn, của uid này, chồng kịch bản đã xử lý hết + đã mua lá `PlayerMustBuy`; màn 10 người thắng là ghế 0. Rồi phát Quýt / đồ / tính năng một lần. Thua màn 10 máy chủ tự ghi; đủ `unlockFeaturesAfterLosses` thì mở. Máy chủ chặn ghép bàn / phòng khi chưa xong màn 1–3 (câu 13).
- **Thư + quà**: máy chủ tạo thư (tiêu đề + nội dung tiếng Việt lấy từ `LocalMailService.AddGift` hiện nay). `auth.ts` thêm claim `firebase.sign_in_provider` vào Identity. Quà liên kết email: trong `emailLink.ts` bước finish thành công (khách, chưa nhận) chèn thư cùng lúc (#7). Google/Facebook: `POST /v1/account/linked` sau khi lấy ID token mới → máy chủ đọc provider → quà một lần (`giftGiven`). Tài khoản mới: quà chào mừng ở `POST /v1/account/init` (sau màn Đặt tên; tạo `state`). Xoá thư (K32): chỉ thư không có quà hoặc đã nhận.
- **Hồ sơ người khác (K27)**: `GET /v1/players/{id}/card` → tên, nhân vật / xúc xắc / lưng thẻ đang dùng, played/wins/relics/auctions, chuỗi ngày, recentRanks, số thành tựu xong mỗi khu. Không uid/email. Bot: trả trống (câu 9).
- **Nhân vật trong ván** lấy từ `equipped` (bỏ `?char=` app khai — câu 10).
- **#23**: `state` chỉ tạo ở `/v1/account/init`; `wipe()` để cờ `deleted` sống 2 giờ → lệnh đến muộn bị 401. **#20**: menu Editor xoá tiến trình → `POST /v1/dev/reset` (chỉ khi `DEV_AUTH=1` hoặc `ADMIN_TOKEN`). **#3**: trả lời `GET /v1/state` về muộn phải kiểm lượt đăng nhập + uid trước khi áp.
- **Nạp**: `topup {packId, reqId}`, luật lần đầu ×2; chỉ mở khi biến `TOPUP_FREE=1`; sổ `purchases` khoá theo mã đơn để K40 thêm `POST /v1/iap/verify`. Khách (provider `anonymous`) không được nạp tiền thật (câu 8 — áp ở K40; giờ ghi sẵn kiểm).
- **Đổi sang bản mới (câu 2)**: không chuyển hồ sơ cũ — ở bản mới, tài khoản chưa có `state` được tạo mới qua `/v1/account/init`; xoá khoá `profile` cũ. `PUT /v1/profile` bỏ khi dọn (Đợt 7). Nâng `MIN_APP_VERSION`.

### C. Việc theo đợt

- **Đợt 0** — Unity Editor: exporter cấu hình (shop, gacha, topups, quests, achievements, tutorial mở rộng). Máy chủ: `economy/config.ts`, `economy/state.ts`, `game/config/*.json`, `config.test.ts`. User: chạy menu xuất cấu hình, commit.
- **Đợt 1** — `playerDO.ts` (getState, command, deleted, idem), `index.ts` (`/v1/state`, `/v1/cmd/*`, `/v1/account/init`, chặn tốc độ lệnh), `economy/commands.ts`; test: reqId trùng trả lời cũ, sai phiên 403, uid đã xoá bị từ chối, song song không vượt số dư.
- **Đợt 2** — shop, daily (mốc ưu đãi chung), gacha (RNG máy chủ, pity, đổi trùng, lịch sử), topup (`TOPUP_FREE`), `expect`; test tỉ lệ / pity lượt 50 / quay 10 thử lại cùng trả lời / chuỗi 7 ngày / qua 0 giờ VN.
- **Đợt 3** — matchStats, quests, achievements, tutorialProgress; `matchDO.ts` creditMatch, `matchHost.ts` lưu chỉ số sự kiện lúc rời; chặn online khi chưa xong HD 1–3; test trên ván mẫu `Server/golden`; e2e chơi một ván rồi kiểm nhiệm vụ.
- ✅ **Đợt 4** (04/12) — mail (chữ trên máy chủ), provider trong auth, quà liên kết email (#7), `/v1/account/linked`, `/v1/players/{id}/card` (bot trống), nhân vật lấy từ `equipped`, `/v1/dev/reset`.
- ✅ **Đợt 5** (04/12, gộp với 6) — Unity: `Net/GameApi.cs` (POST /v1/cmd/*, reqId, thử lại), `Account/ServerState.cs` (bản chụp, kiểm lượt đăng nhập, phát `ProfileChanged`), PlayerProfile chỉ đọc, bước tải state ở Loading thay CloudSaveStep, Shop/Gacha/Daily/Equip/TopUp qua lệnh, vòng chờ, MainMenu vẽ lại khi `ProfileChanged` (K16).
- ✅ **Đợt 6** (04/12, gộp với 5) — Unity: Quest/Achievement chỉ đọc + lệnh nhận; ServerMailService (thư có chữ từ máy chủ, nút xoá — MailPopupBuilder); TutorialManager gửi tutorialComplete; Loading/GameManager đọc onboarding từ state; NetProfileService + ProfilePopup (K27); FirebaseAccountService bỏ AddGift, gọi init/linked.
- ✅ **Đợt 7** (04/12) — bỏ hẳn Lưu hộ (`/v1/profile`, `profile.ts`, `profileCatalog.json`, `ProfileServerExport.cs`, test), `initState` xoá khoá `profile` cũ, menu Xoá tiến trình gọi `/v1/dev/reset` (`DevResetProgress.cs`), `LegacyPrefsCleanup.cs` dọn khoá PlayerPrefs cũ (một lần ở Loading), `MIN_APP_VERSION` 0.2.0, README + Phụ lục 75, ✅ ChotLoi.
