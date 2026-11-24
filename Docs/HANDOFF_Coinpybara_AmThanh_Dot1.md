# Bàn giao: âm thanh đợt 1 (15 âm) — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User chọn 15 âm trên trang "Âm thanh & rung" (https://claude.ai/artifact/XKWRtYCQ57QVnRhTM1VU8r, các mục có tick **Đưa vào game**) để **gắn vào game chơi thử trước**. Trang đó có đủ 66 mục, đề xuất chỗ phát, kỹ thuật trộn và rung. Đợt này chỉ làm 15 mục dưới đây.
>
> Nền tảng đã có (Phụ lục 32): `AudioService` (DontDestroyOnLoad, `PlayMusic` / `PlaySfx`), `Assets/Audio/MainMixer.mixer` (nhóm Music, SFX), `SettingsService`, `Haptics`. Dùng lại, không làm mới.

---

## 1. File âm thanh (đã chép sẵn vào project)

Tất cả là WAV mono 44,1 kHz, đặt tên đúng mã của mục.

| Mã | File | Dài | Nguồn |
|---|---|---|---|
| `mus_menu` | `Assets/Audio/Music/mus_menu.wav` | 175,9 s, stereo | Của user: bài "Golden Orchard Afternoon" |
| `mus_game_base` | `Assets/Audio/Music/mus_game_base.wav` | 176,8 s, stereo | Của user: bài "Capybara at the Orchard" |
| `mus_minigame` | `Assets/Audio/Music/mus_minigame.wav` | 14,8 s, lặp | Claude tạo (synth, bản tạm) |
| `ui_tap` | `Assets/Audio/SFX/ui_tap.wav` | 0,06 s | Của user |
| `ui_back` | `Assets/Audio/SFX/ui_back.wav` | 0,17 s | Của user |
| `card_draw` | `Assets/Audio/SFX/card_draw.wav` | 0,19 s | Claude tạo |
| `turn_you` | `Assets/Audio/Voice/turn_you.wav` | 0,73 s | Của user: giọng đọc **"Tới lượt bạn!"** |
| `vo_dice_1` … `vo_dice_6` | `Assets/Audio/Voice/vo_dice_N.wav` | 0,32–0,58 s | Của user: giọng đọc "Một!" … "Sáu!" |
| `vo_coin_sap` | `Assets/Audio/Voice/vo_coin_sap.wav` | 0,40 s | Của user: "Sấp!" |
| `vo_coin_ngua` | `Assets/Audio/Voice/vo_coin_ngua.wav` | 0,51 s | Của user: "Ngửa!" |

**Import settings:**

| Thư mục | Load Type | Compression | Ghi chú |
|---|---|---|---|
| Music | Streaming | Vorbis, Quality 70 | Giữ stereo (không Force To Mono) |
| SFX, Voice | Decompress On Load | ADPCM | Force To Mono |

**Lặp nhạc:**
- `mus_minigame` (Claude tạo) là đoạn lặp liền mạch: phát `loop = true`.
- `mus_menu` và `mus_game_base` là **bài hoàn chỉnh của user (~3 phút), có đoạn kết nhỏ dần**, không phải đoạn lặp liền mạch. Không dùng `loop = true`. Khi còn 2 s là hết bài, dùng `PlayScheduled` cho nguồn nhạc thứ hai phát lại từ đầu, rồi crossfade 2 s, để nối bài không bị khoảng lặng hay tiếng "tách".
- Claude đã cắt sẵn phần lặng đầu và cuối của hai bài này: bỏ 0,1 s và 1,1 s ở đầu, 1,7 s và 2,5 s ở cuối.

**Đã cắt khoảng lặng (Claude làm trước khi chép):**
- **SFX và Voice:** bỏ phần lặng ở đầu file, chỉ chừa 3 ms (trước đây có file trễ tới 136 ms, như `vo_dice_1`, `turn_you`, `ui_tap`). Cuối file bỏ phần lặng / đuôi vang dưới −34 dB so với đỉnh, chừa 40 ms và fade out 15 ms để không có tiếng "tách".
- **Nhạc:** không cắt, vì là đoạn lặp.

---

## 1b. Âm phát đúng thời điểm, không lệch (user yêu cầu)

1. **Kiểm tra lại khoảng lặng:** sau khi import, kiểm tra lại từng clip. Nếu file nào vẫn còn lặng ở đầu trên 10 ms (ví dụ user thay file mới) thì cắt đi. Có thể làm một menu Editor `Coinpybara ▸ Âm thanh ▸ Cắt khoảng lặng`: đọc `AudioClip.GetData`, tìm mẫu đầu tiên vượt −40 dB so với đỉnh, ghi lại WAV. **Không cắt nhạc.**
2. **Độ trễ thấp:** `Project Settings ▸ Audio ▸ DSP Buffer Size = Best latency`.
   - SFX / Voice để `Decompress On Load` + `Preload Audio Data` để lần phát đầu không bị khựng do nạp.
   - Gọi `AudioClip.LoadAudioData()` cho cả danh mục lúc Loading.
3. **Gắn vào đúng sự kiện thật, không đoán bằng thời gian:**
   - Giọng đọc số phát khi **xúc xắc đã nằm yên và hiện số** (sự kiện kết quả), không phát lúc bắt đầu tung.
   - Đồng xu tương tự.
   - `card_draw` phát cùng khung với lúc thẻ bắt đầu bay khỏi chồng bài.
   - Kiểm tra trong code xem sự kiện có bắn trước hoạt ảnh hay không. Nếu sự kiện bắn sớm hơn hoạt ảnh thật thì nghe theo lúc hoạt ảnh xong (callback / coroutine của view), không dùng thời gian chờ cứng.
4. **Độ trễ cố ý duy nhất:** giọng đọc sau âm kết quả 0,1 s. Đặt bằng `AudioSource.PlayScheduled(AudioSettings.dspTime + 0.1)` để chính xác theo đồng hồ âm thanh, không dùng `Invoke` / `WaitForSeconds`. Đợt này chưa có âm "ting" kết quả, nên phát giọng đọc **ngay** (độ trễ 0).
5. **Không lệch khi ván đang chạy nhanh:** âm dùng thời gian thật (`unscaled`), không phụ thuộc `Time.timeScale`. Không gộp hay trễ âm vào khung sau.
6. **Crossfade nhạc** dùng `PlayScheduled` cho nguồn nhạc mới để hai bài khớp đúng thời điểm.

---

## 2. Danh mục âm (để sau thêm mục mới dễ)

ScriptableObject `Assets/Data/SoundCatalog.asset` (builder tạo lần đầu, chạy lại không ghi đè, như `ShopCatalog`). Mỗi dòng gồm:
- `id`, `clips[]`, nhóm (`Music` / `SFX`; giọng đọc đi nhóm SFX);
- `volume` (dB);
- `pitchJitter` (±%);
- `cooldown` (giây);
- `maxInstances`.

Gọi theo mã: `AudioService.Play("card_draw")`, `AudioService.PlayMusic("mus_menu", fade)`.

| Mã | Âm lượng | pitchJitter | cooldown | maxInstances |
|---|---|---|---|---|
| `ui_tap` | −6 dB | ±4% | 0,05 s | 1 |
| `ui_back` | −6 dB | ±3% | 0,05 s | 1 |
| `card_draw` | −3 dB | ±4% | 0,05 s | 2 |
| `turn_you` | 0 dB | 0 | 0,5 s | 1 |
| `vo_*` | 0 dB | ±2% | 0 | 1 (câu mới thì dừng câu đang đọc) |
| nhạc | −8 dB | — | — | — |

Không phát lại đúng một âm trong khoảng `cooldown`. Giọng đọc dùng **một AudioSource riêng** (vẫn ra nhóm SFX) để câu mới dừng được câu cũ.

---

## 3. Phát ở đâu

| Mã | Khi nào | Cách phát |
|---|---|---|
| `ui_tap` | Bấm mọi nút thường | Không sửa từng nút: một component gắn vào các Canvas UI, tự đăng ký `onClick` của mọi `Button` con lúc bật (kể cả nút sinh sau, ví dụ thẻ trong danh sách). Nút bị khoá (`interactable = false`) không phát |
| `ui_back` | Nút đóng ×, nút quay lại, nút HUỶ / Ở LẠI trên hộp hỏi | Cùng component trên, nhận diện theo tên GameObject (`CloseButton`, `BackButton`, `Cancel…`, `Stay…`) hoặc một marker component `BackSound`. Nút này phát `ui_back` thay cho `ui_tap` |
| `card_draw` | Rút thẻ | `DeckManager.OnCardDrawn` |
| `turn_you` | Bắt đầu lượt của **ghế 0** | `TurnManager.OnTurnStarted` với `playerId == 0`. Lượt của người khác không phát |
| `vo_dice_N` | Xúc xắc tung **một viên** dừng ở mặt N | `DiceManager.OnSingleDiceResult(player, value, …)`. Phát sau 0,1 s. Ghế khác ghế 0: nhỏ hơn 6 dB. **Tung nhiều viên cùng lúc (batch) thì không đọc** |
| `vo_coin_sap` / `vo_coin_ngua` | Đồng xu nằm yên | `OnCoinFlipResult(player, CoinSide)`, ánh xạ `CoinSide` sang Sấp / Ngửa. Ghế khác: nhỏ hơn 6 dB |
| `mus_menu` | Màn hình chính | Bắt đầu khi vào MainMenu. Fade in 1 s. Mở Cửa hàng / Nhân vật / Kho đồ / Thành tựu (scene additive) thì **giữ nguyên**, không phát lại từ đầu |
| `mus_game_base` | Trong ván (Thường và Hướng dẫn) | Vào ván: crossfade từ `mus_menu` 1,5 s. Hết ván (màn kết quả): fade out 0,6 s. Về menu: `mus_menu` fade in 1 s |
| `mus_minigame` | Từ lúc minigame bắt đầu đến khi xong | `OnMinigameStarted`: lưu `time` của nhạc ván, crossfade 0,5 s sang `mus_minigame`. `OnMinigameFinished`: crossfade 0,5 s về nhạc ván, **phát tiếp từ chỗ đã lưu** |

**Crossfade:** dùng 2 AudioSource nhạc luân phiên trong `AudioService`, fade bằng coroutine theo `Time.unscaledDeltaTime`. Đường cong equal-power: `sin` / `cos`.

**Hạ nhạc khi đọc:** khi một câu giọng đọc đang phát, nhạc giảm 4 dB (vào 0,1 s, trả lại 0,5 s sau khi câu kết thúc). Làm bằng một hệ số nhân trên nguồn nhạc, không cần Duck Volume của mixer ở đợt này.

**Âm lượng và tắt tiếng:** đã theo `SettingsService` qua mixer: thanh Nhạc nền điều khiển nhóm Music, thanh Hiệu ứng âm thanh điều khiển nhóm SFX (kể cả giọng đọc).

---

## 4. Rung (theo `Haptics.Light()` đã có)

Đợt này không thêm chỗ rung mới. Giữ các chỗ đã gọi ở Phụ lục 32. Âm và rung độc lập: tắt Rung không ảnh hưởng âm, tắt tiếng không ảnh hưởng rung.

---

## 5. Kiểm tra khi làm xong

- [ ] Mở game: nhạc menu vào êm, lặp không có tiếng "tách" ở điểm nối.
- [ ] Bấm nút thường: `ui_tap`. Bấm ×, quay lại, HUỶ: `ui_back`. Không bao giờ phát cả hai cho cùng một lần bấm.
- [ ] Vào ván: nhạc chuyển êm. Tới lượt mình: nghe "Tới lượt bạn!". Tới lượt máy: không đọc.
- [ ] Tung một xúc xắc: nghe đọc đúng số, **ngay lúc số hiện lên** (không sớm, không trễ thấy được). Tung nhiều viên: không đọc.
- [ ] Bấm nút: tiếng "póc" khớp đúng lúc chạm, không trễ.
- [ ] Tung xu: nghe đúng "Sấp" / "Ngửa".
- [ ] Minigame: nhạc minigame, xong thì nhạc ván phát tiếp đúng chỗ cũ.
- [ ] Kéo thanh âm lượng trong Cài đặt: nhạc và hiệu ứng đổi theo; về 0 thì im.

---

## 6. Quy ước

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Làm xong thì thêm phụ lục mới vào `Docs/walkthrough.md` (đánh số tiếp sau phụ lục cuối), ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - chỗ gọi từng âm (file, hàm);
  - cách nhận diện nút "quay lại";
  - "chưa chạy thử trong Unity" nếu chưa chạy.
