# Bàn giao — Coinpybara: mọi ván chạy luật trên máy chủ (29/11/2026)

> Dành cho Claude Code làm trong project `C:\Unity\Coinpybara`.
> Cách làm việc với người dùng: xem mục 1 của `Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md`. Tóm tắt: viết tiếng Việt có dấu, đề xuất trước rồi mới làm, hỏi từng câu một, không tự thêm thứ không được yêu cầu.
> Tài liệu liên quan:
> - `Docs/PhuongAn_ChoiOnline.md`
> - `Server/README.md`
> - `Server/golden/README.md`
> - Phụ lục mới nhất của `Docs/walkthrough.md` (đang tới **Phụ lục 48**)

---

## 0. Việc đầu tiên: ĐÁNH GIÁ KHẢ THI, chưa code

Người dùng muốn biết hướng này có làm được không **trước khi** bắt tay vào. Vậy nên:

1. Đọc code theo mục 2 và mục 4.
2. Trả lời từng câu hỏi ở **mục 5**. Câu nào đo được thì đo: chạy `npm run dev` + `npm run e2e`, đo thời gian CPU, đếm lượt gọi trên một ván.
3. Báo người dùng kết luận ngắn:
   - làm được / làm được nhưng có điều kiện / không nên làm;
   - các rủi ro lớn nhất;
   - ước số đợt việc;
   - các điểm cần người dùng chốt (mục 6). Hỏi lần lượt từng câu.
4. Người dùng đồng ý thì mới làm, theo thứ tự ở mục 7.

---

## 1. Quyết định của người dùng (29/11/2026)

**Bỏ hẳn bộ luật C#. Mọi ván đều do máy chủ (bản TypeScript) chạy luật:**
- Chơi với máy (2–4 người, các ghế khác là bot);
- 10 màn Hướng dẫn;
- ván online (đã làm ở đợt 3).

Unity không còn lõi luật. Việc của Unity chỉ còn:
- **gửi lệnh** (`Command`) lên máy chủ;
- **nhận sự kiện** (`MatchEvent`) và phát hoạt ảnh như bây giờ.

**Lý do.** Hiện có hai bộ luật (C# `Assets/Scripts/Rules/` và TS `Server/worker/src/rules/`), giữ khớp nhau bằng bộ ván mẫu. Mỗi lần đổi luật phải sửa hai chỗ, sinh lại ván mẫu rồi chạy test. Người dùng sắp thêm cơ chế mới (Xung khắc / Cộng hưởng của bảo vật, sẽ bàn giao riêng) và muốn từ giờ chỉ sửa luật **một chỗ**.

**Người dùng đã chấp nhận:**
- không có mạng thì không chơi được gì, kể cả Hướng dẫn (game vốn đã bắt buộc đăng nhập);
- ván với bot cũng tiêu hạn mức gói Free của Cloudflare;
- Hướng dẫn có độ trễ mạng nhẹ.

Các phương án đã cân nhắc và bỏ:
- máy chủ .NET riêng: phải tự vận hành, có thể tốn tiền;
- nhúng bộ chạy JavaScript (Jint, PuerTS…) vào Unity để chạy luật TS offline: thêm lớp nối, khó gỡ lỗi, rủi ro IL2CPP trên điện thoại.

---

## 2. Hiện trạng: luật C# đang được dùng ở đâu

Kết quả grep ngoài thư mục `Assets/Scripts/Rules/` (29/11/2026). Agent kiểm lại trước khi làm.

| File | Dùng gì | Sau khi chuyển |
|---|---|---|
| `Core/GameManager.cs` | `MatchEngine`, `MatchConfig`, `BotBrain`, `Rng` (botRng), `LocalTurnDraw`, `MatchOptions` | Thay nguồn sự kiện bằng máy chủ (mục 4.3). Bot do máy chủ quyết. |
| `Core/TurnDraw.cs` | `TurnDraw.Numbers(seed)`, `LocalTurnDraw` (chia số thẻ tại máy) | Đã có `ITurnDraw`. Thêm bản lấy từ máy chủ (tin `draw` / `drawPick` / `drawReveal`). |
| `UI/TurnDrawPopup.cs` | `TurnDraw.*` | Theo `ITurnDraw`, chắc ít phải sửa. |
| `Tutorial/TutorialManager.cs` | Dựng `MatchOptions` (bộ bài, xúc xắc, đồng xu, bảo vật có sẵn, bỏ lượt bot, mức thắng); `TryGetScriptedBotBid` (bot đặt giá theo kịch bản); `CardCatalog.Get` khi dựng bộ bài | Kịch bản màn chuyển lên máy chủ (mục 4.2). Bot theo kịch bản chạy ở máy chủ. |
| `Player/PlayerController.cs` | `Initialize(..., PlayerState start)`: xu và bảo vật ban đầu | Lấy giá trị ban đầu từ máy chủ. |
| `Cards/CardDatabase.cs`, `Core/MatchText.cs`, `Quests/QuestGameTracker.cs` | `CardCatalog` (tên, mô tả, giá, loại thẻ để hiển thị) | Là **dữ liệu**, không phải luật. Xem câu hỏi 5.8. |
| `UI/TargetSelectionUI.cs`, `Core/PresentationGate.cs` | Chỉ nhắc trong chú thích | Sửa chú thích. |

Phần trong `Rules/` **vẫn phải giữ** vì Unity cần để đọc tin nhắn:
- `MatchEvents.cs` (các lớp sự kiện, `NoticeCode`);
- `MatchIO.cs` (`Command`, `Pending`);
- các enum;
- có thể cả `CardCatalog.cs`, xem 5.8.

Phần **bỏ được**:
- `MatchEngine.cs`, `MatchEngine.Cards.cs`, `MatchEngine.Minigames.cs`;
- `BotBrain.cs`, `MatchState.cs` (sau khi `PlayerController` hết dùng `PlayerState`), `Rng.cs`;
- `Tools/RulesGolden/`;
- phần so khớp C# trong `Server/golden/` và `worker/test/golden.test.ts` (xem 5.9).

Các chốt Hướng dẫn phía Unity vẫn dùng được, vì chỉ đọc cờ của màn: `TutorialManager.WaitIfHeld`, `BidTimerFrozen`, `BidTimerDisabled`, `UntimedDiceRoll`, `SuppressAutoPeek`, `AllowHumanBid`, `AllowHumanPass`. Điều kiện thắng màn (`AllStepsDone`, `ScriptedDeckExhausted`, `FinishFirst`) cũng tính từ sự kiện như hiện nay (`DeckExhausted`, `GameWon`).

**Máy chủ hiện tại:**
- `MatchHost` (`Server/worker/src/game/matchHost.ts`) chỉ mở ván từ Phòng chờ hoặc Ghép nhanh. Cấu hình luôn là `matchConfig({ seed, seats })`, tức 0 xu, lương 2, cần 6 bảo vật, không kịch bản.
- Bot nghĩ và người thật hết giờ đều đi qua **alarm** của Durable Object, mỗi bước một lần.
- `flush()` ghi `storage.put` sau **mỗi** tin nhắn hoặc alarm.
- DO thức dậy thì `MatchHost.load` **phát lại toàn bộ chuỗi lệnh** để dựng lại ván.

---

## 3. Thứ không đổi

- Giao thức ván đấu `/v1/matches/{id}` (`protocol.ts`): `state`, `draw`, `drawPick`, `drawReveal`, `ev`, `over`, `reject`, `cmd`, `pick`, `loaded`, `leave`. Ván với máy và Hướng dẫn dùng **cùng** giao thức này, chỉ thêm cách mở ván (mục 4.1).
- Hoạt ảnh, nhịp chờ (`PresentationGate`, `ThrowSync`, `TurnSpotlight`), bảng tin, âm thanh, rung, nhiệm vụ, thành tựu: đều chạy từ `MatchFeed`, sự kiện giữ y hệt.
- Ví (Quýt, Ngọc), phần thưởng Hướng dẫn, nhiệm vụ: vẫn ở `PlayerPrefs` như bây giờ. Chuyển ví lên máy chủ là đợt riêng sau này.
- Luật chơi: **không đổi gì** trong đợt này. Cơ chế Xung khắc / Cộng hưởng làm sau, chỉ ở bản TS.

---

## 4. Thiết kế đề xuất (để đánh giá, chưa chốt)

### 4.1 Loại ván mới trên máy chủ: ván một người

Chơi với máy và Hướng dẫn đều có **đúng một người thật**. Không cần công bằng về thời gian giữa nhiều người, nên đề xuất chạy theo **nhịp của máy khách**:

- **Bot quyết định ngay** khi tới lượt, không hẹn alarm. Máy chủ chạy lõi luật một mạch tới chỗ đầu tiên cần người thật quyết định, rồi gửi cả loạt sự kiện trong một tin `ev`.
- **Không có hạn chót ở máy chủ.** Đồng hồ đặt giá (18 s), tung xúc xắc, Chợ đen vẫn chạy ở Unity như bản offline hiện nay. Hết giờ thì Unity tự gửi `Pass(timeout)` / `Roll` / `OfferBuy(false)`. Nhờ vậy các chốt Hướng dẫn (`WaitIfHeld`, đồng hồ đứng yên) giữ nguyên được, vì máy chủ cứ chờ.
- **Bốc thẻ chọn lượt** (chỉ Chơi với máy, Hướng dẫn không bốc): bot chọn ngay. Unity tự diễn bot chọn lần lượt 0,5–2,5 s như bây giờ. Agent đề xuất cách gọn nhất.
- **Rớt mạng:** không cần bot đánh thay. Ván đứng chờ, vào lại thì tiếp. Cần chốt ván bỏ dở bao lâu thì xoá (5.7).
- **Mở ván:** thêm đường dẫn, ví dụ `POST /v1/solo` với `{ mode: 'bots', players: 2..4 }` hoặc `{ mode: 'tutorial', level: 1..10 }`. Trả về `{ matchId }`, rồi nối WebSocket `/v1/matches/{id}` như ván online.
- Có thể dùng chung `MatchHost` với một cờ "một người", hoặc tách lớp riêng (`SoloHost`). Agent đề xuất sau khi đọc code. Phần dựng lại ván bằng cách phát lại lệnh vẫn dùng được.

Ước lượng: mỗi lệnh của người thật là **một** tin vào, cộng một lần ghi bộ nhớ. Không tốn alarm. Ít hơn hẳn ván online, nơi mỗi bước bot là một alarm. Phải **đo thật** ở câu 5.1.

### 4.2 Kịch bản Hướng dẫn lên máy chủ

Lõi luật cần phần cấu hình của màn:
- `startCoins`, `startRelics`, `winRelicCount`;
- `scriptedDeck`, `scriptedDice`, `scriptedCoins`;
- `skipBotTurns`, số bot;
- `botScript`, `cardRoles` (bot đặt giá theo kịch bản, hiện ở `TutorialManager.TryGetScriptedBotBid`).

Hai cách:
- **A (đề xuất):**
  - Viết menu Editor xuất 10 `Assets/Tutorial/Levels/Level_xx.asset` ra một file JSON trong `Server/worker/` (chỉ phần luật, không có lời thoại hay bước dắt tay).
  - Máy khách chỉ gửi số màn.
  - Logic bot theo kịch bản chuyển sang TS, đặt cạnh `BotBrain`.
  - Asset vẫn là nguồn duy nhất, JSON chỉ là bản xuất. Có test báo lỗi nếu JSON cũ hơn asset (hoặc ít nhất nhắc trong README).
  - Ưu: máy khách không tự đặt được bộ bài hay xúc xắc. Điều này quan trọng khi ví lên máy chủ.
  - Nhược: mỗi lần sửa màn phải bấm xuất lại và deploy máy chủ.
- **B:** máy khách gửi luôn cấu hình màn khi mở ván.
  - Ưu: sửa màn trong Inspector là chạy luôn.
  - Nhược: ai cũng tự chế được ván có xúc xắc toàn 6. Hiện chưa ảnh hưởng gì vì thưởng vẫn tính ở máy, nhưng sau này phải làm lại.

### 4.3 Phía Unity: một nguồn ván duy nhất

Đây cũng chính là **đợt 4** trong `PhuongAn_ChoiOnline.md` (thay `Local*Service` bằng bản nối máy chủ). Làm chung một lần, đừng làm hai lần.

- Tách phần "lấy sự kiện / gửi lệnh" của `GameManager` khỏi `MatchEngine`. Một lớp nối WebSocket nhận `ev` vào hàng đợi `queue`, `Decide` gửi `cmd`.
  - `RunMatch` vẫn phát từng sự kiện như bây giờ.
  - Chỗ chờ quyết định lấy từ `turn.pending` thay cho `engine.Pending`.
  - `SubmitHumanBid` / `SubmitHumanPass` kiểm theo `pending` của máy chủ.
- **Nhịp bot:**
  - Bây giờ `GameManager` cho bot nghĩ 3–5 s *trước khi* quyết.
  - Với ván một người, sự kiện của bot tới cùng lúc. Unity phải tự chèn khoảng nghĩ khi phát (ví dụ trước `BidPlaced` / `Passed` của ghế bot), để ván còn nhịp thở.
  - Ván online thì máy chủ đã giãn nhịp sẵn, không chèn thêm.
- `PlayerController.Initialize`: xu và bảo vật ban đầu lấy từ máy chủ (tin `state` hoặc thêm trường), không lấy từ `PlayerState` nữa.
- `TurnDraw`: thêm bản `ITurnDraw` chạy theo tin máy chủ, bỏ `LocalTurnDraw` và `TurnDraw.Numbers`.
- `TutorialManager.Begin`: mở ván qua máy chủ bằng số màn (cách A). Giữ overlay, bước dắt tay, chốt và phần thưởng như cũ.
- Màn Loading và Vào lại: ván một người bỏ dở có vào lại không? Xem 5.7.
- `LocalMatchService` và các bản giả online: thay bằng bản thật theo đợt 4. Giữ bản giả hay bỏ thì hỏi người dùng.

### 4.4 Dọn dẹp sau khi chuyển xong

- Xoá các file luật C# ở mục 2. Kiểm biên dịch bằng script ở mục 1 của `HANDOFF_Coinpybara_TiepTuc_25-11.md`.
- Bỏ `Tools/RulesGolden/` và phần so khớp C#. Có nên giữ ván mẫu dưới dạng ảnh chụp do chính bản TS sinh ra không: xem 5.9.
- Cập nhật `Server/README.md` (mục "Hai bộ luật", "Sửa luật thì làm gì"), `Docs/PhuongAn_ChoiOnline.md`, thêm Phụ lục mới vào `walkthrough.md`, theo nếp của project.

---

## 5. Câu hỏi khả thi: trả lời trước khi code

1. **Hạn mức gói Free.**
   - Một ván một người (Chơi với máy 4 người, và một màn Hướng dẫn) tốn bao nhiêu lượt gọi Worker, lượt gọi Durable Object (tin WebSocket, alarm), và bao nhiêu lần ghi bộ nhớ?
   - Từ đó gói Free chịu được khoảng **bao nhiêu ván mỗi ngày**? Tính cả ván online.
   - Đọc lại giới hạn hiện hành ở <https://developers.cloudflare.com/workers/platform/limits/> và trang giới hạn Durable Objects. Con số trong `PhuongAn_ChoiOnline.md` ghi ngày 28/11, có thể đã cũ.
   - Có cần gộp bớt lần ghi không (hiện `flush` ghi sau mỗi tin)?
2. **CPU 10 ms mỗi lượt.** Chạy một mạch nhiều lượt bot, và `MatchHost.load` phát lại cả ván khi DO thức dậy. Ván dài có vượt 10 ms không? Đo trên `wrangler dev` với ván dài nhất trong bộ ván mẫu. Nếu vượt thì cần lưu ảnh chụp trạng thái, hoặc giới hạn số bước chạy một mạch.
3. **Độ trễ cảm nhận.** Mỗi lần người chơi tung xúc xắc hay đặt giá phải chờ máy chủ trả sự kiện rồi mới có hoạt ảnh. Với ping khoảng 100–300 ms, có cần phát hoạt ảnh trước (ví dụ xúc xắc bắt đầu lăn ngay, kết quả tới thì mới dừng đúng mặt) không? Nêu cách và mức độ sửa.
4. **Chơi thử trong Editor.** Sau khi chuyển, mỗi lần bấm Play đều cần máy chủ: `npm run dev` trên máy, hoặc bản đã deploy. Đề xuất cách cho người dùng đỡ vướng, ví dụ một menu chọn máy chủ trên máy / máy chủ thật, hoặc Unity tự báo rõ khi máy chủ chưa chạy. Đây là thay đổi lớn với cách làm việc hằng ngày của người dùng, cần nói rõ.
5. **Mất mạng giữa ván / lúc vào màn.** Hiển thị gì? Dùng lại `NoticeDialog` mất mạng có sẵn được không?
6. **Màn Hướng dẫn 1 ngay sau khi tạo tài khoản.** Đường đi này có chỗ nào chạy trước khi có vé Firebase không?
7. **Ván một người bỏ dở.** Giữ bao lâu, có hiện màn Vào lại không, có tính vào khoá ghép trận (`PlayerDO`) không?
8. **Dữ liệu thẻ hai nơi.** `CardCatalog.cs` (Unity hiển thị) và `cardCatalog.ts` (luật) vẫn là hai bản. Sau khi bỏ ván mẫu thì ai kiểm hai bản khớp nhau? Đề xuất một cách, ví dụ:
   - Unity đọc `Server/golden/catalog.json` (hoặc file xuất từ TS);
   - hoặc giữ một test nhỏ so `catalog.json` với `CardCatalog.cs`.
9. **Ván mẫu sau khi bỏ C#.** Có nên giữ bộ ván mẫu do chính bản TS sinh (ảnh chụp) để bắt lỗi khi vô tình đổi luật không? Khi cố ý đổi luật (như Xung khắc) thì sinh lại. Nêu cái lợi và công sức.
10. **Thời gian chờ load / bốc thẻ / 60 s** của ván online có áp vào ván một người không, hay bỏ hết?

---

## 6. Điểm cần người dùng chốt (hỏi từng câu một)

- Cách đưa kịch bản Hướng dẫn lên máy chủ: **A** hay **B** (mục 4.2).
- Ván một người bỏ dở có vào lại được không, giữ bao lâu.
- Giữ hay bỏ các bản giả (`Local*Service`, `OnlineFakeConfig`) sau khi có máy chủ thật.
- Giữ ván mẫu dạng ảnh chụp từ TS hay bỏ hẳn (5.9).
- Cách chơi thử trong Editor (5.4).

---

## 7. Thứ tự làm đề xuất (sau khi người dùng đồng ý)

1. **Máy chủ: ván một người.**
   - Đường dẫn mở ván, bot quyết ngay, không hạn chót.
   - Cấu hình Hướng dẫn và bot theo kịch bản.
   - Test Node (đồng hồ giả) cho: Chơi với máy 2/3/4 người; đủ 10 màn Hướng dẫn chạy hết bằng bot đóng vai người chơi; vào lại giữa ván.
2. **Unity: nguồn ván từ máy chủ** (gộp với đợt 4).
   - Ván online thật trước, vì giao thức đã có sẵn.
   - Rồi Chơi với máy, rồi Hướng dẫn.
   - Người dùng chạy thử từng bước.
3. **Dọn dẹp** (mục 4.4) khi người dùng xác nhận cả ba loại ván đã chạy ổn.
4. Báo xong. **Sau đó** mới tới cơ chế Xung khắc / Cộng hưởng: bàn giao riêng, chỉ sửa bản TS.

Mỗi bước nhớ báo rõ "**chưa chạy thử trong Unity**" nếu chưa chạy.

---

## 8. Ngoài phạm vi

- Cơ chế Xung khắc / Cộng hưởng của bảo vật: đang thiết kế giao diện, sẽ có HANDOFF riêng.
- Chuyển ví và phần thưởng lên máy chủ.
- Deploy lên Cloudflare: làm khi người dùng yêu cầu, theo `Server/README.md`.
