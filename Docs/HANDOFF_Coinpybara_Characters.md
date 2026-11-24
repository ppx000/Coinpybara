# Bàn giao: màn Nhân vật — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 23/11/2026. Thiết kế đã được user duyệt qua mockup tương tác trên Claude Design: https://claude.ai/artifact/PVrayFgCUT6USw6T5vYf3Z
> File nguồn của mockup chép kèm ở `Docs/character-screen-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ và màu chính xác. Các link `/_blob/...` trong đó không mở được ngoài Claude, ảnh thật là các file nêu ở mục 4.

---

## 1. Mục tiêu

Nút **Nhân vật** ở thanh dưới màn hình chính hiện chỉ báo "sắp ra mắt". Việc cần làm là thay nó bằng một màn để:

- xem cả 6 capy, gồm con đã có và con chưa có;
- xoay xem mô hình 3D;
- **trang bị** nhân vật. Hiện chỉ làm được việc này trong Cửa hàng;
- biết **cách nhận** con chưa có, rồi bấm một nút là tới đúng nơi lấy được nó.

Nhân vật **chỉ để trang trí, không có chỉ số.** Không thêm sức mạnh, cấp độ hay nâng cấp.

Phân vai với **Kho đồ**: màn Nhân vật chỉ chứa capy và Trang phục. Xúc xắc, lưng thẻ và mặt thẻ để dành cho Kho đồ, làm sau.

---

## 2. Kiến trúc đề xuất

Đi theo cách đã làm với Cửa hàng (Phụ lục 24 trong `walkthrough.md`).

| Việc | Cách làm |
|---|---|
| Scene | Scene mới `Characters`, **tải chồng (Additive)** lên MainMenu. Khi mở thì tắt các gốc của MainMenu y như `MainMenuController.OpenShop()`. Khi đóng thì gỡ scene, gọi `Resources.UnloadUnusedAssets()` và `Refresh()` màn chính |
| Mở / đóng | `CharacterScene.Open(Action closed)` / `Close(string menuScene)`, viết giống `ShopScene`. Mở thẳng scene trong Editor thì nút ← nạp hẳn MainMenu |
| Dữ liệu | Không tạo danh mục mới. Lấy các món `category == Character` trong `Assets/Data/ShopCatalog.asset`, theo đúng thứ tự trong danh mục |
| Trạng thái | `ShopService.State / Owns / Buy / Equip`, `PlayerProfile` |
| Mô hình 3D | `CharacterModelLibrary.Load().TryGet(id)` |
| Dựng scene | Editor script `Editor/CharacterBuilder.cs`, menu **Coinpybara ▸ Dựng màn Nhân vật**. Dùng lại `GS`, `FigmaSkin` và `ShopSkin` (bảng màu ở mục 5). Scene là đồ sinh ra, không chỉnh tay |
| Build | Thêm `Characters` vào `SceneOrder`, đặt sau Shop |

**Sân khấu giữa:** dùng lại rig "capy trên mây" của `MainMenuBuilder` (mây + `Rider` + `CapyCloudRider` + `MenuCapySpin`), đặt trên bệ gỗ của ảnh nền `BG_SanhMo`. Trong ván, capy cũng cưỡi mây, nên người chơi thấy đúng thứ sẽ hiện trên bàn. Đổi nhân vật thì thay con `Rider/Model` theo cách `EquippedCharacter.OnSceneLoaded` đang làm. Nhớ dựng lại hộp va chạm của `MenuCapySpin` theo model mới, vì builder đang tính hộp này từ renderer lúc dựng.

---

## 3. Bố cục (Canvas tham chiếu 1920×1080, toạ độ tính từ góc trên-trái)

Font **Baloo 2**. Chữ trắng viền xanh đậm dùng material chung `Coinpybara SDF - Navy Outline.mat`.

### 3.1 Thanh trên: một hàng, mọi khối cùng tâm dọc

Hàng bắt đầu ở `x 40, y 28`, cao `92`, rộng `1840`, các khối cách nhau `28`. Thứ tự từ trái sang:

| Khối | Cỡ | Ghi chú |
|---|---|---|
| Nút ← | 92×92, bo 26 | Navy (`ShopSkin.Navy`), mũi tên trắng |
| Tiêu đề "Nhân vật" | chữ 64, đậm 800 | Trắng viền navy |
| Ô **Bộ sưu tập** | 340×58, bo 29, nền navy | Chữ "Bộ sưu tập" 24 trắng, thanh tiến độ cao 16 (`#7EE0B5 → #4FC896`), số "2/6" 28 vàng `#FFD54A` |
| (khoảng trống co giãn) | | |
| Ô **Quýt** | 248×58, bo 29, nền navy | Sát mép phải (x 1880). Icon `Icon_Quyt` 64×64 đặt ở `(-2, -7)` so với ô. **Căn theo phần quả, không căn theo khung ảnh:** ảnh có lá vươn lên trên nên quả nằm thấp hơn tâm ảnh. Số 29 trắng, lề trái 58, lề phải 16 |

User đã duyệt riêng hai điều: ô Bộ sưu tập và ô Quýt **cao bằng nhau (58)**, và ô Quýt **nhỏ** như trên.

### 3.2 Cột trái: lưới nhân vật

- Panel kem (`ShopSkin.Cream`): `(40, 150)`, cỡ 560×890, bo 40, lề trong 24.
- **3 tab lọc** Tất cả / Đã có / Chưa có: chia đều 3 cột, cách nhau 12, cao 58, bo 22.
  - Tab đang chọn dùng `OrangeSoft`, chữ trắng viền cam đậm.
  - Tab không chọn dùng `TabDefault`, chữ navy.
- **Lưới 2 cột**, cách nhau 20. Thẻ cao 240, bo 30. Có 6 thẻ nên chưa cần cuộn, nhưng vẫn bọc ScrollRect để sau này thêm nhân vật.

**Một thẻ:**

| Phần | Vị trí / cỡ |
|---|---|
| Nền | Gradient dọc theo độ hiếm (mục 5), viền trắng 4, bóng đặc phía dưới cao 6 màu viền của độ hiếm |
| Ảnh `Char_*.png` | 184×184 tại `(34, 4)` |
| Nhãn độ hiếm | Góc trên-phải, cách mép 10, cao 30, chữ 15 navy |
| Nhãn **MỚI** | Góc trên-trái, cách mép 10, màu hồng (`ShopSkin.Pink`). Chỉ hiện khi `isNew` và chưa có |
| Nhãn **✓ ĐANG DÙNG** | **Góc dưới-trái, ngay trên dải tên** (left 10, bottom 68), cao 34, xanh lá. Đã dời khỏi góc trên vì từng đè lên nhãn độ hiếm |
| Dải tên | Đáy thẻ, cao 58, navy 92% |
| Tên | Chữ 25 trắng |
| Ổ khoá | `Icon_OKhoa` 36, sát phải trong dải tên, chỉ hiện với món bị khoá |
| **Giá** | **Không hiện trên thẻ** (user chốt). Giá chỉ hiện ở nút MUA và mục Cách nhận |

**Thẻ đang chọn:** viền cam `#FF9F2E` dày 6, thêm vòng trắng 4 bên ngoài, bóng `#C25E00`, nhô lên 4px.

### 3.3 Giữa: sân khấu

- Quầng sáng toả tròn 700×560 tại `(610, 200)`, màu theo độ hiếm:
  - Thường: `rgba(126,224,181,.55)`
  - Hiếm: `rgba(110,198,255,.55)`
  - Sử thi: `rgba(181,140,255,.55)`
  - Huyền thoại: `rgba(255,213,74,.65)`
- Capy 3D đứng giữa bệ, chiếm khoảng hộp 600×600 tại `(660, 180)`. Chỉnh `CamDistance` / `CamLookY` cho khớp.
- **Hai mũi tên chuyển nhân vật** tại `(640, 418)` và `(1200, 418)`, vùng bấm 80×120.
  - **Không có nút tròn nền** (user chốt).
  - Chỉ có hình chevron trắng viền navy, nét trắng 3,2 và nét navy 6,2 trên khung 16×24, bóng đổ `0 4 0` navy 35%.
  - Mũi tên chỉ chạy trong danh sách của tab lọc đang chọn, đi hết thì quay vòng.
- Bảng tên `(730, 872)`, cỡ 460×78, bo 39, nền navy, viền `#6EC6FF` dày 4, tên chữ 40 trắng.
- Dòng gợi ý "↻ Kéo để xoay" ở y 962, chữ 26 trắng viền navy.

### 3.4 Cột phải: thông tin

Panel kem `(1320, 150)`, cỡ 560×890, lề trong 30/32/34. Các khối xếp dọc, cách nhau 14:

1. Nhãn độ hiếm (cao 38). Nếu đang dùng thì có thêm chip xanh nhạt "Đang dùng trong ván".
2. Tên, chữ 56, đậm 800, navy.
3. Mô tả, chữ 25 `#3B5675`, cao tối thiểu 68 (mục 6).
4. Nhãn **CÁCH NHẬN** (chữ 22 `#5A7391`). Dưới nó là hộp `#EAF2FA` viền `#C9D8E8`, cao tối thiểu 64, chứa chấm tròn màu độ hiếm và dòng nguồn (mục 7).
5. Nhãn **TRANG PHỤC**, bên phải ghi "Sắp ra mắt". Dưới là 3 ô viền nét đứt `#B7C7D8`, cao 112, mỗi ô có `Icon_Shirt` mờ 40%.
6. Hai ô thống kê "Ván đã chơi cùng" và "Lần về nhất", cao 78. **Chưa chốt, xem mục 9.**
7. **Nút chính** ghim ở đáy panel: rộng hết panel, cao 116, bo 34, chữ 40. Dưới nút là một dòng phụ chữ 20 `#5A7391`.

---

## 4. Ảnh dùng lại

Tất cả đã có sẵn trong project:

- `Assets/Sprites/UI/Shop/BG_SanhMo.png`: nền có bệ gỗ ở giữa.
- `Assets/Sprites/UI/Shop/Char_*.png`: ảnh thẻ của 6 nhân vật.
- `Icon_Quyt`, `Icon_OKhoa`, `Icon_Shirt` trong `Assets/Sprites/UI/Shop/`.
- Panel, nút và nhãn vẽ bằng `ShopSkin`.

---

## 5. Màu

**Nút:** dùng đúng các bảng màu có sẵn trong `ShopSkin`: `Orange`, `Green`, `Gray`, `Purple`, `Blue`, `Navy`.

**Nhãn độ hiếm:** dùng `ShopSkin.RarityTag[0..3]`.

**Nền thẻ** (gradient dọc, từ trên xuống):

| Độ hiếm | Màu |
|---|---|
| Thường | `#EAFBF3 → #A6EACB` |
| Hiếm | `#E6F5FF → #A6DAFF` |
| Sử thi | `#F1E9FF → #CDB2FF` |
| Huyền thoại | `#FFF7D6 → #FFD95E` |

---

## 6. Mô tả nhân vật

Đây là mô tả tạm, user bảo điền trước. Ghi vào trường `description` trong `ShopCatalog.asset` để Cửa hàng hiện cùng nội dung. Sửa cả các lệnh `Add(...)` trong `ShopBuilder` để lần dựng danh mục mới cũng có mô tả.

| ID | Mô tả |
|---|---|
| `char_capy_ca` | Lúc nào cũng ôm khư khư chú cá xanh, ai hỏi mượn cũng lắc đầu. |
| `capy_new_1` (Capy Gà) | Đội mũ gà con cho ấm đầu, má ửng hồng mỗi lần thắng đấu giá. |
| `char_capy_ca_sau` | *(giữ nguyên câu đang có)* |
| `char_vit` | Bạn vịt mỏ to nhất hồ, há mỏ một cái là nuốt trọn cả đồng xu. |
| `char_capy_vit` | Capy lim dim ôm chặt bạn vịt nhỏ, hai đứa chưa rời nhau nửa bước. |
| `char_bumblebara` | Ong béo béo cực dễ thương. Áo len sọc ong vàng nâu, đôi cánh xanh nhỏ xíu. Vỗ cánh bay vo ve khi đi trên bàn. *(ghép 3 dòng `bannerLines` của banner Rung Cây)* |

---

## 7. Nút chính và dòng "Cách nhận": 7 trạng thái

Hiện nguồn nhận chỉ suy ra được từ `lockLabel` ("Hướng dẫn", "Hạng Vàng", "Giới hạn"), mà so chuỗi thì dễ vỡ. **Đề xuất:** thêm vào `ShopItem` một trường enum `unlockSource` với các giá trị `Default | Shop | Tutorial | Ranked | Gacha`, rồi điền cho 6 nhân vật.

| Trạng thái | Nút | Dòng phụ dưới nút | Bấm |
|---|---|---|---|
| Đang dùng | `Gray`, "ĐANG DÙNG", không bấm được | Capy này sẽ cưỡi mây trong ván kế tiếp | — |
| Đã có | `Green`, "TRANG BỊ" | (trống) | `ShopService.Equip`, làm mới thẻ và panel, toast "Đã trang bị {tên}!" |
| Mua được | `Orange`, icon Quýt + "MUA 1.000" | (trống) | Mở popup Xác nhận mua (dùng lại `ShopConfirmPopup`), xong gọi `ShopService.Buy`, rồi làm mới cả số Quýt trên header. Toast "Đã nhận {tên}! Bấm TRANG BỊ để dùng." |
| Thiếu Quýt | `Gray`, icon Quýt + "MUA 1.500", không bấm được | Thiếu {N} Quýt | — |
| Khoá: Hướng dẫn | `Blue`, "ĐẾN HƯỚNG DẪN" | Còn {N} màn nữa | Đóng màn Nhân vật, gọi `ShowLevels(true)` của MainMenu |
| Khoá: Xếp hạng | `Navy`, ổ khoá + "Đạt Hạng Vàng" | Bấm để xem Xếp hạng | Xếp hạng chưa có nên tạm hiện toast "Xếp hạng — sắp ra mắt!", giống nút Xếp hạng ở màn chính |
| Gacha | `Purple`, "ĐẾN RUNG CÂY" | Mở Cửa hàng ở tab Giới hạn | Đóng màn Nhân vật rồi mở Cửa hàng **ở tab Giới hạn**. Cần thêm cách truyền tab cho `ShopScene.Open` (vd. thêm tham số, hoặc một biến tĩnh mà `ShopController` đọc thay cho `startTab`) |

**Cách tính "Còn N màn":** tìm trong `Assets/Tutorial/Levels` màn có `unlockItemId == capy_new_1` (hiện là màn 7). Lấy số thứ tự màn đó trừ số màn đã xong theo `PlayerProfile.IsLevelCompleted`. Không viết cứng số 7.

**Dòng Cách nhận** ghép từ dữ liệu:

| Nhân vật | Dòng hiện |
|---|---|
| Capy Cá | Có sẵn từ đầu |
| Capy Gà | Thưởng khi hoàn thành Hướng dẫn màn 7 |
| Capy Cá Sấu | Cửa hàng · 1.000 Quýt |
| Vịt | Cửa hàng · 1.500 Quýt |
| Capy Vịt | Phần thưởng khi đạt Hạng Vàng ở Xếp hạng |
| Bumblebara | Rung Cây (sự kiện giới hạn) · chắc chắn ra ở lượt thứ 50 |

Số 50 lấy từ `catalog.gachaPity`, giá lấy từ `price`.

---

## 8. Hành vi khác

- **Mở màn:** chọn sẵn nhân vật đang dùng, tab Tất cả.
- **Đổi tab lọc:** nếu nhân vật đang chọn không còn trong danh sách thì chọn con đầu tiên của tab mới.
- **Bấm thẻ:** đổi model giữa sân khấu và đổi panel phải.
- **Toast:** dùng một ô navy viền `#6EC6FF` ở `(660, 132)`, cỡ 600×64, tự ẩn sau khoảng 2,2 giây.
- **Bộ sưu tập x/6:** đếm các món `ShopService.Owns` trong nhóm Character.

### 8.1 Sửa ở màn hình chính

1. Bỏ nút Nhân vật khỏi danh sách `comingSoonButtons`. Thêm field `charactersButton`, bấm vào thì `OpenCharacters()`, viết y như `OpenShop()` / `OnShopClosed()`.
2. **Lỗi đang có:** capy trên mây ở màn chính bị gắn cứng `HeroModelPath = CapyModel_Capybara_Fish`, nên trang bị nhân vật khác thì màn chính không đổi theo. Cần sửa: lúc chạy (trong `Start`, và sau khi đóng Shop hoặc màn Nhân vật) thay `Rider/Model` bằng model của `EquippedCharacter.CurrentId`. Chuỗi rỗng nghĩa là giữ Capy Cá. Nhớ dựng lại hộp bấm của `MenuCapySpin` theo model mới.

---

## 9. Chưa chốt: hỏi user trước khi làm

1. **Ô thống kê "Ván đã chơi cùng / Lần về nhất".** Muốn có thì phải thêm khoá lưu theo từng nhân vật trong `PlayerProfile` và đếm lúc kết thúc ván. Mockup đang để "—". Hỏi user giữ hay bỏ. Nếu chưa trả lời thì **không dựng**: để khoảng trống, giữ nút chính ghim đáy.
2. **Bumblebara khi hết sự kiện.** Đề xuất: vẫn hiện thẻ, nút `Gray` "ĐÃ HẾT SỰ KIỆN" không bấm được. Dòng Cách nhận đổi thành "Rung Cây (sự kiện giới hạn) · đã kết thúc". Kiểm tra bằng `GachaService.IsActive(catalog)`.
3. **Trang phục:** chỉ dựng 3 ô trống "Sắp ra mắt", chưa có logic.

---

## 10. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`** (xem Phụ lục 3 của walkthrough).
- Builder không ghi đè `ShopCatalog.asset` nếu asset đã có, nên phải sửa thẳng trong asset.
- Làm xong thì thêm **Phụ lục 26: màn Nhân vật** vào `Docs/walkthrough.md`: thứ tự menu cần chạy, file mới, chỗ tự quyết, và ghi rõ "chưa chạy thử trong Unity" nếu chưa chạy.
- **Thứ tự chạy dự kiến:**
  1. Dựng sân đấu (hoặc Gắn mô hình capy)
  2. Dựng màn Cửa hàng
  3. Dựng màn Nhân vật
  4. Dựng màn hình chính
