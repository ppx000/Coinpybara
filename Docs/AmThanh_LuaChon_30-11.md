# Âm thanh — lựa chọn của user (30/11/2026)

User nghe và chọn trên trang https://claude.ai/artifact/9BZ2n5sq85gv2hWmwj4pAP (lựa chọn lưu ở `picks/main` trong cơ sở dữ liệu của trang).
Ứng viên lấy từ các dự án trong `D:\PlayableAds`.

**Trạng thái (cập nhật 30/11/2026, tối):** 24 file đã chép vào `Assets/Audio/SFX/` và **đã gắn vào game** (code), xem mục 6 và walkthrough Phụ lục 61. Thêm vào `SoundCatalog`, đổi .ogg / .mp3 sang .wav, đặt âm lượng ban đầu: **đã chạy** menu Dựng danh mục âm thanh và Cắt khoảng lặng (commit 7983072, 02/12); từ đó âm thanh chạy trên FMOD (Phụ lục 62, 71).

## 1. Âm đã chọn file — đã chép vào project

| Mã | File trong project | Gắn ở (dự kiến) | Nguồn trong `D:\PlayableAds` |
|---|---|---|---|
| quyt_gain | `quyt_gain.wav` | PlayerProfile cộng Quýt | `mgif-fruitdom/Fruitdom-MGIF/Assets/TripleHarvest/Data/Sounds/collect.wav` |
| gem_fly | `gem_fly.ogg` | GemFlyView: mỗi viên chạm ô Ngọc | `sunleaf-aquamatch/Assets/Game.Functions/Sound/Sound/star_sound.ogg` |
| shop_buy | `shop_buy.ogg` | ShopReceivedPopup | `teamone-think-outside/Assets/_Project/Sounds/Share/cha-ching.ogg` |
| gacha_shake | `gacha_shake.mp3` | GachaTree: lắc cây | `bbold-cakery/Assets/_GAME/Sounds/treeRustling.mp3` |
| gacha_drop | `gacha_drop.mp3` | GachaTree: quả chạm đất | `falcon-1945-good-sort/Assets/_Games/Sounds/UI/SFX_UI_SmoothDrop.mp3` |
| gacha_rare | `gacha_rare.mp3` | GachaResultCard: Hiếm / Sử thi | `falcon-1945-good-sort/Assets/_Games/Sounds/Collection/SFX_Collection_SpecialCard.mp3` |
| gacha_legend | `gacha_legend.wav` | GachaResultCard: Huyền thoại | `titan-aqua-twist/Assets/Puzzle_Game/Achievement/Puzzle_Game_Achievement_Chime_03.wav` |
| chest_open | `chest_open.wav` | QuestChest | `mgif-fruitdom/Fruitdom-MGIF/Assets/TripleHarvest/Data/Sounds/open chest.wav` |
| medal | `medal.wav` | AchievementCard nhận bậc | `galaxiga-gameclient-mkt/Assets/Audio/CarrerRankSFX/Packed_4to4.1.wav` |
| dice_throw | `dice_throw.wav` | DiceRolled, xúc xắc rời tay | `galaxiga-gameclient-mkt/Assets/Game/14_Duc/Events/Dice_2/Sounds/dice_roll.wav` |
| coin_flip | `coin_flip.wav` | CoinFlipped, xu bật lên | `csc-cutopia-rope-puzzle/Assets/Feel/NiceVibrations/HapticSamples/Objects/Coin1.wav` |
| auction_open | `auction_open.wav` | AuctionStarted | `csc-cutopia-rope-puzzle/Assets/Feel/NiceVibrations/HapticSamples/Objects/Hammer1.wav` |
| bid_place | `bid_place.wav` | BidPlaced | `csc-cutopia-rope-puzzle/Assets/Feel/NiceVibrations/HapticSamples/Objects/Coins2.wav` |
| bid_tick | `bid_tick.ogg` | BidTimerView, mỗi giây | `teamone-think-outside/Assets/_Project/Sounds/Clock_het_gio.ogg` |
| coin_gain | `coin_gain.wav` | CoinsChanged delta > 0 | `galaxiga-gameclient-mkt/Assets/Game/5_Tuan/Sound/Suond_InGame/collect_coin.wav` |
| coin_lose | `coin_lose.wav` | CoinsChanged delta < 0 | `team-one-creppy-behind-annoying-puzzle/Assets/_Project/Sound/Level001/coin.wav` |
| relic_gain | `relic_gain.ogg` | RelicChanged, gained | `sunleaf-aquamatch/Assets/Game.Functions/Sound/Sound/sound_reward.ogg` |
| relic_lose | `relic_lose.wav` | RelicStolen, from = mình | `galaxiga-gameclient-mkt/Assets/Game/14_Duc/Events/Dice_2/Sounds/loss_cell.wav` |
| claw | `claw.wav` | Notice ClawHit / ClawFull | `titan-aqua-twist/Assets/Puzzle_Game/Effect/Puzzle_Game_Effect_Mechanical_Reverse_01.wav` |
| freeze | `freeze.mp3` | IncomeFrozenApplied | `titan-aqua-twist/Assets/SFX FILE/iceFixBreak.mp3` |
| jail_in | `jail_in.wav` | JailCageView: lồng sập | `team-one-creppy-behind-annoying-puzzle/Assets/_Project/Sound/door_close_slam.wav` |
| mini_lose | `mini_lose.wav` | Notice thua minigame | `bbold-cakery/Assets/_GAME/Sounds/losePacman.wav` |
| game_win | `game_win.mp3` | GameWon, player = mình | `gplay-crowd-flow/Assets/Audio/Download/level-win-6416.mp3` |
| podium_step | `podium_step.wav` | VictoryPodiumView: mỗi bậc hiện | `sunleaf-aquamatch/Assets/Game.Functions/Sound/Sound/jump_sound.wav` |

## 2. Dùng lại âm đã có (không chép file mới)

| Mã | Dùng file | Ghi chú của user |
|---|---|---|
| ui_tab | `ui_tap.wav` | dùng chung với bấm nút |
| ui_popup | `ui_tap.wav` | dùng chung với bấm nút |
| ui_toggle | `ui_tap.wav` | **dùng tạm** âm bấm nút |
| auction_none | `card_draw.wav` | dùng tiếng rút thẻ |

## 3. Bỏ

| Mã | Lý do |
|---|---|
| dice_result | Đã có giọng đọc số `vo_dice_1…6` |

## 4. Còn thiếu — chưa có âm

- **tut_clear**: user muốn "một tiếng chiến thắng nào đó", chưa chốt file.
- Không cái nào hợp: ui_slider, ui_error, equip, turn_other, round_start, dice_hit, bid_outbid, bid_pass, auction_won, card_flip, card_mystery, card_effect, deck_shuffle, jail_out, mini_tick, mini_win, tut_step.
- Chưa chọn trên trang: mus_game_tense, amb_garden, mini_start, game_lose, và bản thay cho mus_minigame / card_draw (đang dùng bản tạm).

## 5. Lưu ý trước khi gắn vào game

- **(Đã xử lý, giữ làm tư liệu)** Lúc viết có **9 file không phải .wav**: `gem_fly`, `shop_buy`, `bid_tick`, `relic_gain` là .ogg; `gacha_shake`, `gacha_drop`, `gacha_rare`, `freeze`, `game_win` là .mp3. Menu **Âm thanh ▸ Dựng danh mục âm thanh** và **Cắt khoảng lặng** chỉ quét `*.wav`, nên các file này chưa được đặt import SFX. Nay đã đổi hết sang .wav: `Assets/Audio/SFX/` chỉ còn 27 file .wav (commit 7983072).
- **Giấy phép:** các file từ `Feel/NiceVibrations` (coin_flip, auction_open, bid_place) và `Puzzle_Game` (gacha_legend, claw) thuộc gói mua trên Asset Store cho dự án khác; `level-win-6416.mp3` (game_win) có vẻ từ Pixabay. Các file còn lại chưa rõ nguồn. Kiểm giấy phép trước khi phát hành.
- `gacha_legend.wav` (819 KB) và `claw.wav` (485 KB) khá dài so với âm hiệu ứng; nên xem lại độ dài khi gắn.

## 6. Đã gắn (30/11/2026)

| Mã | Phát lúc | Ghi chú |
|---|---|---|
| dice_throw, coin_flip | Xúc xắc / đồng xu rời tay (`Dice3DView`, `CoinFlip3DView.BeforeThrow`) | Ghế khác nhỏ hơn 6 dB |
| coin_lose / coin_gain | Luồng xu rời bảng góc / mỗi đồng xu bay tới bảng góc (`CoinFlowView`) | Phía ngân hàng giữa sân không kêu; ghế khác −6 dB |
| auction_open, auction_none | `AuctionStarted`, `AuctionCancelled` | |
| bid_place | `BidPlaced` | Người khác −4 dB; giá cao hơn giá sàn bao nhiêu thì cao bấy nhiêu nửa cung, tối đa +4 |
| bid_tick | Đồng hồ đặt giá sang giây mới (`BidTimerView`), **chỉ 5 giây cuối lượt của mình**; lượt đối thủ im (user chốt 30/11/2026) | 3 giây cuối cao dần |
| relic_gain / relic_lose | `RelicChanged` có thêm / `RelicStolen` từ mình | Ghế khác −6 dB (relic_gain) |
| freeze, claw | `IncomeFrozenApplied`; bảng tin Máy gắp (`ClawHit`, `ClawFull`) | |
| jail_in | Lồng sập xuống (`JailCageView`, cùng khung bụi tung) | Ghế khác −6 dB |
| mini_lose | Hết minigame mà xu và bảo vật của mình không tăng | Luật tự đặt |
| podium_step, game_win | Bục trao giải hiện: mỗi bậc một tiếng, hạng thấp trước, cao dần 2 nửa cung; mình về nhất thì game_win sau 0,6 s (lúc nhạc ván tắt xong) | |
| gem_fly | Mỗi viên Ngọc chạm ô Ngọc (`GemFlyView`) | Viên sau cao nửa cung, tối đa 7 nửa cung, 6 tiếng chồng |
| shop_buy | `ShopReceivedPopup` hiện | |
| gacha_shake, gacha_drop | Cây bắt đầu lắc; mỗi quả chạm cỏ (`GachaTree`) | |
| gacha_legend / gacha_rare / quyt_gain | Màn Kết quả Rung Cây, theo món quý nhất: nhân vật giới hạn / nhân vật thường / chỉ Quýt | |
| chest_open | Mở hộp quà Nhiệm vụ (`QuestPopup.OpenChest`) | |
| medal | Nhận bậc Thành tựu (`AchievementScreen`) | Cao độ 0,9 / 1,0 / 1,12 theo đồng / bạc / vàng; Nhận tất cả: một tiếng theo huy chương cao nhất |
| quyt_gain | Nhận Quà mỗi ngày; bảng kết quả Hướng dẫn có thưởng Quýt | Chưa có chỗ "bán đồ" trong game |
| ui_tab, ui_toggle | Nút tab (lựa chọn Cài đặt, tab Cửa hàng, khu Thành tựu) / công tắc Cài đặt (`UiClickSound`) | Cùng file ui_tap; mã riêng để sau đổi file |

**Không gắn:** `ui_popup`. Pop-up nào cũng mở bằng một lần bấm nút, nút đã kêu `ui_tap`; thêm `ui_popup` cùng file thì thành hai tiếng chồng nhau. Khi có file riêng cho pop-up thì gắn.

**Âm lượng ban đầu** (builder tự đặt khi thêm mục, chỉnh tiếp trong Inspector): đo độ to từng file (RMS lớn nhất trên cửa sổ 50 ms), đặt cho bằng tiếng rút thẻ cộng một mức tương đối (khoảnh khắc lớn bằng tiếng rút thẻ, xu / Ngọc / tích tắc nhỏ hơn 6–9 dB). File quá nhỏ (podium_step, coin_flip, auction_open, bid_place, relic_lose, mini_lose, gacha_legend) được khuếch đại thẳng vào file, giữ đỉnh ≤ −1 dBFS.
