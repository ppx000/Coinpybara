# Âm thanh — lựa chọn của user (30/11/2026)

User nghe và chọn trên trang https://claude.ai/artifact/9BZ2n5sq85gv2hWmwj4pAP (lựa chọn lưu ở `picks/main` trong cơ sở dữ liệu của trang).
Ứng viên lấy từ các dự án trong `D:\PlayableAds`.

**Trạng thái:** 24 file đã chép vào `Assets/Audio/SFX/`, đặt tên theo mã âm. **Chưa** thêm vào `SoundCatalog`, **chưa** gắn vào sự kiện nào trong game, **chưa** cắt lặng đầu, **chưa** chuẩn độ to.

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

- **9 file không phải .wav**: `gem_fly`, `shop_buy`, `bid_tick`, `relic_gain` là .ogg; `gacha_shake`, `gacha_drop`, `gacha_rare`, `freeze`, `game_win` là .mp3. Menu **Âm thanh ▸ Dựng danh mục âm thanh** và **Cắt khoảng lặng** hiện chỉ quét `*.wav`, nên các file này chưa được đặt import SFX (Decompress On Load, ADPCM, mono) và chưa được cắt lặng đầu. Cần đổi sang .wav hoặc mở rộng builder.
- **Giấy phép:** các file từ `Feel/NiceVibrations` (coin_flip, auction_open, bid_place) và `Puzzle_Game` (gacha_legend, claw) thuộc gói mua trên Asset Store cho dự án khác; `level-win-6416.mp3` (game_win) có vẻ từ Pixabay. Các file còn lại chưa rõ nguồn. Kiểm giấy phép trước khi phát hành.
- `gacha_legend.wav` (819 KB) và `claw.wav` (485 KB) khá dài so với âm hiệu ứng; nên xem lại độ dài khi gắn.
