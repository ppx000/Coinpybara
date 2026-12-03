# Bàn giao: chuyển âm thanh sang FMOD — Coinpybara

> Tài liệu cho **Claude Code** và user, dùng khi bắt đầu làm việc này. Project Unity ở `d:\Coinpybara` (Unity 2022.3.62f3, Android ngang).
> Viết ngày 30/11/2026 từ trang kế hoạch "Âm thanh Coinpybara" (https://claude.ai/artifact/9BZ2n5sq85gv2hWmwj4pAP, thẻ **Chuyển sang FMOD**), đã đối chiếu lại với code lúc viết.
>
> **Trạng thái (cập nhật 03/12/2026): user đã chốt chuyển sang FMOD ngày 30/11/2026 và việc chuyển đã làm xong** (Đợt 0–4, xem Phụ lục 62 và 71; còn chờ nghe thử trên Android). Các mục 1 và 8 bên dưới là bản viết trước khi làm, giữ lại làm tư liệu. Cách làm việc: đọc mục 1 của `HANDOFF_Coinpybara_TiepTuc_25-11.md` (file đó cũng đã cũ nhiều chỗ, xem Phụ lục 65–68).

---

## 1. Hiện trạng (30/11/2026)

Game phát âm bằng Unity Audio qua `Assets/Scripts/Audio/AudioService.cs` (360 dòng, Phụ lục 32 + `HANDOFF_Coinpybara_AmThanh_Dot1.md`):

- 2 nguồn nhạc luân phiên để crossfade, 10 nguồn hiệu ứng, 1 nguồn giọng đọc;
- mixer `Assets/Audio/MainMixer.mixer`, 2 nhóm `Music` / `SFX`, tham số `MusicVol` / `SfxVol` do `SettingsService` điều khiển;
- danh mục `Assets/Data/SoundCatalog.asset` (`SoundCatalog.cs`): mỗi mã có `clips[]`, `group`, `voice`, `volumeDb`, `pitchJitter`, `cooldown`, `maxInstances`, `endCrossfade`, `startOffset`;
- builder: `Editor/SoundBuilder.cs` (import, cắt lặng, tạo danh mục), `Editor/AudioMixerBuilder.cs` (tạo mixer).

**15 âm đang có trong game:** `mus_menu`, `mus_game_base`, `mus_minigame` (bản tạm), `ui_tap`, `ui_back`, `card_draw` (bản tạm), `turn_you`, `vo_dice_1…6`, `vo_coin_sap`, `vo_coin_ngua`.

**24 âm mới user đã chọn** (xem `Docs/AmThanh_LuaChon_30-11.md`, Phụ lục 59): lúc viết mục này chưa vào danh mục. Nay đã xong: 24 âm đã gắn vào game (commit aa4e4c2) và đã chạy Dựng danh mục + Cắt khoảng lặng (commit 7983072), `Assets/Audio/SFX/` chỉ còn 27 file .wav.

### Chỗ gọi âm thanh ngoài `AudioService` (giữ nguyên khi chuyển)

| File | Gọi |
|---|---|
| `Loading/SettingsApplyStep.cs:28,31` | `AudioService.Create(mixer, catalog)`, `PlayMusic("mus_menu", 1f)` |
| `Menu/MainMenuController.cs:177` | `PlayMusic("mus_menu", 1f)` |
| `Tutorial/TutorialManager.cs:521` | `StopMusic(...)` lúc bảng kết quả màn |
| `Audio/UiClickSound.cs:54` | `Play("ui_tap" / "ui_back")` theo onClick |
| `Audio/MatchAudio.cs` | `Play` (`card_draw`, `turn_you`, `vo_dice_n`, `vo_coin_*` kèm `extraDb` −6 cho ghế khác), `PlayMusic("mus_game_base")`, `StopMusic`, `PushMusic("mus_minigame")` / `PopMusic` |
| `Core/GameManager.cs:149`, `UI/Dice3DView.cs:55`, `UI/TabletopUIManager.cs:423` | gọi qua `MatchAudio` |

Chỉ `SettingsApplyStep` phải đổi (`Create` không còn nhận mixer). Các chỗ còn lại giữ nguyên tên hàm.

---

## 2. Vì sao cân nhắc FMOD

| Được | Mất / phải trả |
|---|---|
| Chỉnh âm lượng, biến thể, giới hạn số tiếng ngay trong FMOD Studio, không sửa code. Nghe thử trực tiếp trên máy đang chạy game (Live Update). | Thêm một công cụ phải cài và học (FMOD Studio). Ai sửa âm phải có công cụ này. |
| Làm được 3 kỹ thuật trong danh sách 24/11 mà code hiện tại chưa làm: nhạc nhiều lớp, lọc nhạc khi mở pop-up, hạ nhạc khi có âm quan trọng. | Phải hiện logo FMOD lúc mở game và ghi công (mục 3). APK nặng thêm khoảng 2–4 MB thư viện cho mỗi kiến trúc CPU (ước lượng, đo ở đợt 0). |
| Bỏ được phần lớn ruột `AudioService` tự viết (crossfade, nối bài, lưu vị trí nhạc, hạ nhạc khi đọc). | Menu dựng trong Unity không tạo được sự kiện FMOD. Thêm một bước dựng phía FMOD Studio, trái với thói quen "mọi thứ dựng bằng menu Editor". |
| Nhận .wav / .ogg / .mp3 như nhau, cắt lặng đầu và chỉnh độ to trên timeline, không sửa file gốc. | Repo thêm thư mục dự án FMOD và file bank. |

---

## 3. Giấy phép

Thông tin tra trên fmod.com ngày 30/11/2026. **Kiểm lại trước khi đăng ký**, điều khoản có thể đổi.

- Coinpybara là dự án cá nhân để học (user xác nhận 30/11): dùng FMOD miễn phí.
- Khi đưa game cho người khác chơi, vẫn phải: hiện logo FMOD lúc mở game, và ghi công "FMOD" + "Firelight Technologies Pty Ltd." trong phần giới thiệu.
- Nếu sau này phát hành có thu tiền (game đang có Nạp Ngọc): đăng ký game trên fmod.com theo gói **Indie**. Gói này miễn phí khi doanh thu dưới 200.000 USD/năm và ngân sách phát triển dưới 600.000 USD. Vượt mức đó là gói Basic, khoảng 6.000 USD mỗi game.

Nguồn: https://fmod.com/licensing, https://www.fmod.com/legal, https://www.fmod.com/attribution.

Giấy phép FMOD không thay cho giấy phép của từng file âm. Các file lấy từ `D:\PlayableAds` vẫn phải kiểm riêng (xem `AmThanh_LuaChon_30-11.md` mục 5).

---

## 4. Cấu trúc đích

```
Code game (các chỗ gọi ở mục 1, không đổi)
  └─ AudioService.Play / PlayMusic / StopMusic / PushMusic / PopMusic   ← giữ nguyên tên hàm
       └─ SoundCatalog: mã → sự kiện FMOD (EventReference)              ← thay AudioClip + thông số
            └─ FMOD RuntimeManager → bank trong StreamingAssets

Bus (đường trộn)                      VCA (thanh trong Cài đặt)
  Master ─┬─ Music      ─┐
          ├─ Ambience   ─┴──────────── "Nhạc nền"
          ├─ SFX        ─┐
          ├─ UI         ─┼──────────── "Hiệu ứng âm thanh"
          └─ Voice      ─┘
  Voice ──sidechain──▶ Music   (hạ nhạc khi đọc, thay DuckDb trong code)

Bank: Master · Music · SFX (gồm UI) · Voice_vi (tách riêng để sau thêm ngôn ngữ)
Dự án FMOD: Fmod/Coinpybara/Coinpybara.fspro (trong repo, ngoài thư mục Assets)
```

---

## 5. Mỗi việc code đang làm sẽ thành gì trong FMOD

| Hiện tại (`AudioService` / `SoundCatalog`) | Trong FMOD |
|---|---|
| Crossfade equal-power giữa 2 nguồn nhạc | Fade in / fade out của từng sự kiện nhạc (`STOP_MODE.ALLOWFADEOUT` + AHDSR) |
| Bài hoàn chỉnh `mus_menu`, `mus_game_base`: còn 2 s thì phát lại từ đầu trên nguồn thứ hai (`LoopSong`, `endCrossfade = 2`) | Vùng lặp + vùng chuyển có crossfade 2 s trên timeline |
| `startOffset = 6,6 s` của `mus_game_base` (đầu file gần như lặng) | Cắt đầu đoạn âm trên timeline, không sửa file gốc |
| `mus_minigame` `volumeDb = −0,4`, các bài nhạc của user `−8` | Âm lượng của sự kiện |
| `PushMusic` / `PopMusic`: lưu vị trí nhạc ván khi vào minigame | Tạm dừng sự kiện nhạc ván (`setPaused`), xong minigame chạy tiếp đúng chỗ |
| Hạ nhạc 4 dB khi giọng đọc phát (vào 0,1 s, ra 0,5 s) | Compressor sidechain trên bus Music nhận tín hiệu từ bus Voice |
| `pitchJitter`, `cooldown`, `maxInstances`, nhiều clip chọn ngẫu nhiên | Pitch ngẫu nhiên, Cooldown, Max Instances, Multi Instrument: đều là ô trong sự kiện |
| Giọng đọc: một nguồn riêng, câu mới dừng câu cũ | Bus Voice, các sự kiện giọng đọc Max Instances 1 + Stealing "Oldest" (hoặc gộp thành một sự kiện có tham số) |
| Giọng đọc có `delay` bằng `PlayScheduled` (hiện `VoiceDelay = 0`) | Nếu sau này có âm "ting" kết quả: một sự kiện, "ting" ở mốc 0, giọng đọc ở mốc 0,1 s, tham số `So` 1–6 chọn câu. User đã bỏ `dice_result` (30/11), nên tạm không cần |
| Ghế khác ghế 0 nhỏ hơn 6 dB (`extraDb`) | Tham số `GheMinh` 0/1 điều khiển âm lượng, hoặc `setVolume` trên instance |
| `LoadAudioData` lúc Loading | Nạp bank + `loadSampleData` ở bước Loading, chờ tới khi nạp xong |
| Thanh âm lượng → `AudioMixer.SetFloat` (dB, 0 = −80) | Thanh âm lượng → `VCA.setVolume` (tuyến tính 0–1) |
| `UiClickSound` tự gắn vào mọi Canvas gốc | Giữ nguyên, chỉ đổi ruột `Play` |
| Gọi lại đúng bài nhạc đang tắt dần (lỗi 7.1, user chốt 30/11/2026): phát lại từ đầu, không đứng im (`AudioService`: tắt nhạc hẳn thì `cur.id = null`, lần gọi sau không bị coi là "đang phát bài này") | Sự kiện nhạc đang `ALLOWFADEOUT` không được lấy lại: tạo instance mới, chạy từ đầu. Thử lại đúng tình huống này ở Đợt 1 |

Giá trị đang dùng cho 15 âm (từ `SoundBuilder.cs`, dùng để chép sang sự kiện FMOD ở đợt 1):

| Mã | dB | Pitch ± % | Cooldown (s) | Max | Ghi chú |
|---|---|---|---|---|---|
| mus_menu, mus_game_base | −8 | 0 | 0 | 1 | bài hoàn chỉnh, crossfade 2 s; game_base bắt đầu ở 6,6 s |
| mus_minigame | −0,4 | 0 | 0 | 1 | đoạn lặp liền mạch |
| ui_tap | −6 | 4 | 0,05 | 1 | |
| ui_back | −6 | 3 | 0,05 | 1 | |
| card_draw | −3 | 4 | 0,05 | 2 | |
| turn_you | 0 | 0 | 0,5 | 1 | giọng đọc |
| vo_dice_1…6, vo_coin_sap, vo_coin_ngua | 0 | 2 | 0 | 1 | giọng đọc |

Đọc lại `SoundCatalog.asset` trước khi chép: user có thể đã chỉnh tay trong Inspector.

---

## 6. Các đợt

> **Tiến độ 02/12/2026 (walkthrough Phụ lục 71, rà lỗi 02/12 Đợt C):** phần trộn đã DỜI HẲN sang FMOD — âm lượng, lệch cao
> độ, cooldown, số bản chồng nằm trong từng sự kiện; nhạc lên / tắt dần bằng AHDSR; hạ nhạc khi đọc bằng Sidechain (bus Voice,
> sau fader) → Compressor (bus Music); tham số Tension trên `mus_game_base`. Đợt 4 xong: bỏ `MainMixer.mixer` +
> `AudioMixerBuilder.cs` + ô mixer màn Loading, `SoundCatalog` chỉ còn đường dẫn file (APK không mang WAV), menu **FMOD: đồng bộ
> + build** (chạy `fmodstudiocl`, không cần mở FMOD Studio) và **Kiểm tra sự kiện FMOD**, tắt Unity Audio. User chốt KHÔNG làm
> snapshot `Popup` (không thêm hiệu ứng thừa); hạ nhạc cho âm lớn (stinger) chờ chơi thử; `amb_garden`, `mus_game_tense` chờ user
> chọn. Chưa thử trên Android.
>
> **Tiến độ 30/11/2026:** Đợt 0 chạy xong trong Editor (thử Android để sau), Đợt 1 code xong; user đã chạy Đợt 1 trong Editor 30/11 và nghe ổn — chi tiết
> walkthrough Phụ lục 62. Khác kế hoạch: Đợt 1 giữ thông số từng âm (âm lượng, cao độ, cooldown, số bản chồng, hạ nhạc khi
> đọc) trong `SoundCatalog` và áp lúc phát, FMOD chỉ lo phát / bus / VCA / bank — để chắc chắn "nghe y như cũ" và không phụ
> thuộc tên thuộc tính FMOD chưa kiểm. Đợt 3 chuyển dần phần trộn sang FMOD.

### Đợt 0 — Thử nghiệm nhỏ (khoảng nửa ngày)

Cài FMOD Studio 2.03 và gói FMOD for Unity 2.03 (hỗ trợ Unity 2022.3). Một sự kiện `ui_tap` phát được trong Editor, trên BlueStacks và trên một máy Android thật.

Đo và ghi lại:
- độ trễ từ lúc bấm nút tới lúc nghe, so với bản Unity Audio hiện tại;
- APK nặng thêm bao nhiêu;
- BlueStacks có chạy được thư viện FMOD không (có thể phải bật x86_64).

**Kết quả đo quyết định có làm tiếp hay không.** Báo user trước khi sang đợt 1.

### Đợt 1 — Thay ruột, nghe y như cũ (khoảng 2 ngày)

- Dự án FMOD `Fmod/Coinpybara/Coinpybara.fspro`, bus + VCA như mục 4, 15 âm đang có thành sự kiện với giá trị ở mục 5.
- Viết lại ruột `AudioService` trên FMOD, giữ nguyên tên hàm công khai.
- `SoundCatalog` đổi thành bảng mã → sự kiện. Builder tạo danh mục vẫn theo luật "chạy lại không ghi đè".
- Cài đặt điều khiển VCA. Bước Loading chờ bank nạp xong.
- Logo FMOD lúc mở game + dòng ghi công (mục 3).
- Xoá: `MainMixer.mixer`, `AudioMixerBuilder.cs`, phần import / cắt lặng trong `SoundBuilder.cs`. Giữ: `UiClickSound`, `MatchAudio`, `Haptics`.
- Kiểm bằng đúng 8 mục ở `HANDOFF_Coinpybara_AmThanh_Dot1.md` mục 5. Phải nghe giống hệt bản cũ.

### Đợt 2 — Thêm âm mới (theo từng nhóm)

Theo `Docs/AmThanh_LuaChon_30-11.md`: 24 file đã chép, 4 mã dùng lại âm có sẵn. Mỗi lần một nhóm, mỗi âm gắn vào đúng sự kiện thật của game (cột "Gắn ở"), không đoán bằng thời gian chờ:

1. Đấu giá: `auction_open`, `bid_place`, `bid_tick`, `auction_none` (dùng `card_draw`)
2. Xúc xắc và đồng xu: `dice_throw`, `coin_flip`
3. Xu và bảo vật: `coin_gain`, `coin_lose`, `relic_gain`, `relic_lose`, `claw`, `freeze`, `jail_in`
4. Cửa hàng và phần thưởng: `gem_fly`, `quyt_gain`, `shop_buy`, `gacha_shake`, `gacha_drop`, `gacha_rare`, `gacha_legend`, `chest_open`, `medal`
5. Kết thúc ván và minigame: `game_win`, `podium_step`, `mini_lose`
6. Giao diện: `ui_tab`, `ui_popup`, `ui_toggle` (đều dùng `ui_tap`)

Nếu user chọn gắn âm mới vào hệ thống hiện tại **trước** khi chuyển FMOD, đợt này đã xong một phần. Khi đó đợt 1 chỉ cần chuyển thêm các sự kiện mới, chỗ gọi `AudioService.Play("mã")` không đổi.

### Đợt 3 — Kỹ thuật trộn trong danh sách 24/11 (khoảng 1–2 ngày)

- Snapshot `Popup`: lọc nhạc khi mở pop-up.
- Hạ nhạc khi có âm quan trọng (stinger).
- Tham số `Tension` cho lớp nhạc căng (cần `mus_game_tense`, xem mục 9).
- Tham số đếm tăng dần cho Ngọc và xu (cao độ tăng theo số viên).
- Cao độ tiếng đặt giá theo mức giá (đã làm bằng code Unity ở `MatchAudio.cs`, chỗ phát `bid_place`, Phụ lục 61).
- Âm nền khu vườn `amb_garden` (chưa chọn file).

### Đợt 4 — Dọn dẹp (khoảng nửa ngày)

- Tắt Unity Audio trong Project Settings nếu không còn gì dùng.
- Xoá code cũ còn sót.
- Menu `Coinpybara ▸ Âm thanh ▸ Kiểm tra sự kiện FMOD`: mọi mã trong danh mục đều có sự kiện, mọi sự kiện đều có trong bank.
- Thêm Phụ lục mới vào `Docs/walkthrough.md`.

---

## 7. Rủi ro và cách xử lý

| Rủi ro | Cách xử lý |
|---|---|
| Lần phát đầu bị khựng trên Android | Nạp sẵn dữ liệu mẫu của bank SFX và Voice ở Loading. Đo ở đợt 0. |
| BlueStacks không chạy thư viện FMOD | Bật kiến trúc x86_64 cho bản thử. Kiểm ở đợt 0. |
| Người dựng scene không có FMOD Studio | Commit bank đã build vào repo. Chỉ người sửa âm mới cần FMOD Studio. |
| Sự kiện FMOD lệch với danh mục trong Unity | Menu kiểm tra ở đợt 4, chạy trước mỗi lần build. |
| File bank và file âm làm repo phình | Thêm `*.bank`, `*.wav` vào Git LFS. Bỏ thư mục `.cache` của FMOD khỏi git. |
| Nhạc ván không lặp liền (2 bài của user có đoạn kết nhỏ dần) | Vùng chuyển crossfade 2 s như hiện tại. Nếu vẫn nghe ra mối nối thì cần bản lặp riêng. |

---

## 8. Việc user cần làm

1. ~~Tạo tài khoản fmod.com, cài FMOD Studio 2.03 trên máy dựng.~~ Đã xong: user cài bản 2.03.15 và lưu dự án (Phụ lục 62).
2. Quyết `mus_game_tense`: lớp nhạc căng phải cùng tempo và giọng với bài nhạc ván của user, nên không lấy được từ dự án khác. Cần soạn riêng, hoặc bỏ mục này.
3. Chạy thử đợt 0 trên BlueStacks và máy thật (agent không chạy được Unity trên máy này).

---

## 9. Điểm cần hỏi user trước khi bắt đầu (hỏi từng câu một)

1. Có chuyển sang FMOD không, hay giữ Unity Audio. Nếu có: làm trước hay sau khi gắn 24 âm mới vào game.
   **Đã chốt 30/11/2026:** chuyển. Mục tiêu là **dùng AI để tích hợp FMOD**: tự động hoá cả phía FMOD Studio (sự kiện, bank, bus, VCA, build) bằng script / console từ xa của FMOD Studio, sinh từ `SoundCatalog`. User chỉ làm phần máy không làm được: tài khoản + tải, cài đặt, nhập gói Unity + wizard, chạy Unity, nghe thử. 24 âm đã gắn vào Unity Audio trước (Phụ lục 61), nên đợt 2 gần xong.
2. Dự án FMOD đặt ở `Fmod/` trong repo được không. **Đã chốt: được** (`Fmod/Coinpybara/Coinpybara.fspro`).
3. Có dùng Git LFS cho file âm và bank không. **Đã chốt: dùng LFS** cho file âm (`*.wav` trong `.gitattributes`).
4. Logo FMOD đặt ở đâu trong màn Loading. **Đã chốt 30/11/2026: góc dưới trái màn Loading** (Phụ lục 62).

---

## 10. Tài liệu tham khảo

- Tài liệu FMOD for Unity: https://www.fmod.com/docs/unity
- FMOD for Unity 2.03 trên Asset Store: https://assetstore.unity.com/packages/tools/audio/fmod-for-unity-2-03-311497
- Âm thanh đợt 1 (hệ thống hiện tại): `Docs/HANDOFF_Coinpybara_AmThanh_Dot1.md`, Phụ lục 32 trong `walkthrough.md`
- Lựa chọn âm 30/11: `Docs/AmThanh_LuaChon_30-11.md`, Phụ lục 59
