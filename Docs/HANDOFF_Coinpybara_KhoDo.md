# Bàn giao: màn Kho đồ + xem cả bộ thẻ + chấm "MỚI" — Coinpybara

> Tài liệu cho **Claude Code**, làm việc trong project Unity `C:\Unity\Coinpybara`.
> Ngày 24/11/2026. User đã duyệt mockup tương tác: https://claude.ai/artifact/6CJoq1JpLxa3nGXYBkbaq3
> Mã nguồn mockup chép kèm ở `Docs/inventory-screen-mockup.dc.html`. Đây là HTML tham khảo, có toạ độ, màu và logic trạng thái chính xác. Các link `/_blob/...` trong đó không mở được ngoài Claude.
> Màn này **đi theo đúng khuôn của màn Nhân vật** (Phụ lục 26 trong `walkthrough.md`, `Docs/HANDOFF_Coinpybara_Characters.md`). Chỗ nào bên dưới không nói khác thì làm như màn Nhân vật.

---

## 1. Phạm vi

1. **Màn Kho đồ:** xem, mua và trang bị **Xúc xắc · Lưng thẻ · Mặt thẻ**. Mở từ nút Kho đồ ở thanh dưới màn hình chính. Nút này hiện đang báo "sắp ra mắt".
2. **Xem cả bộ thẻ:** lớp phủ hiện mọi lá trong một bộ mặt thẻ, có lọc theo loại thẻ và phóng to từng lá.
3. **Món đã trang bị phải hiện trong ván** (user chốt). Trước đây chỉ nhân vật được áp vào ván; xúc xắc và lưng thẻ chỉ lưu trạng thái (quyết định ngày 11/11, nay **bỏ**).
4. **Hai món mặc định mới** trong danh mục: một bộ lưng và một bộ mặt thẻ.
5. **Đổi nghĩa chữ MỚI** và **số đỏ trên màn chính**, áp cho **cả màn Nhân vật lẫn Kho đồ**.

---

## 2. Kiến trúc

Làm giống màn Nhân vật:
- Scene mới `Inventory`, tải chồng (Additive) lên MainMenu.
- `InventoryScene.Open/Close`, viết như `CharacterScene`.
- Builder `Editor/InventoryBuilder.cs`, menu **Coinpybara ▸ Dựng màn Kho đồ**.
- Thêm `Inventory` vào `SceneOrder`.

| Việc | Cách làm |
|---|---|
| Dữ liệu | Các món `Dice`, `CardBack`, `CardFace` trong `ShopCatalog.asset`, theo thứ tự danh mục. Không tạo danh mục mới |
| Trạng thái | `ShopService.State / Owns / Buy / Equip`, `PlayerProfile` |
| Mua | Mở popup Xác nhận mua (`ShopConfirmPopup`) như màn Nhân vật |
| Khung UI | Trải hết vùng an toàn như màn Nhân vật (đã sửa sau lần chạy đầu): cột trái bám mép trái, cột phải bám mép phải, phần giữa bám giữa |

Tab `CardFace` của Cửa hàng hiện còn báo "sắp ra mắt". Việc này không thuộc bàn giao này, cứ để nguyên.

---

## 3. Bố cục (Canvas 1920×1080, toạ độ tính từ góc trên-trái)

### 3.1 Thanh trên

Giống hệt màn Nhân vật: nút ←, tiêu đề **"Kho đồ"**, ô tiến độ 340×58, ô Quýt 248×58.
- Ô tiến độ ghi **"Đã có x/y"**, x/y tính theo **tab đang mở**.
- Thanh tiến độ trong ô cũng chạy theo tỉ lệ x/y.

### 3.2 Cột trái

Panel kem tại `(40, 150)`, cỡ 560×890, lề trong 24. Bên trong xếp dọc, cách nhau 22.

**Ba tab loại** (chia đều 3 cột, cách nhau 12, cao 112, bo 24):
- Thứ tự: **Xúc xắc · Lưng thẻ · Mặt thẻ**.
- Mỗi tab có icon cao 58 và chữ 22 ở dưới.
  - Icon Xúc xắc: `Dice_CapyCam`.
  - Icon Lưng thẻ: lưng thẻ mặc định.
  - Icon Mặt thẻ: `Icon_MatThe`.
- Tab đang chọn dùng `OrangeSoft`, chữ trắng viền cam đậm. Tab không chọn dùng `TabDefault`, chữ navy.
- Tab nào có món MỚI thì có **chấm hồng** Ø26 ở góc trên-phải, lệch (−6, −6) so với góc, viền trắng 3.

**Lưới 2 cột** (cách nhau 16), hiện **mọi món** của loại đó:
- **Món đã có xếp lên trước**, món chưa có xếp sau. Trong mỗi nhóm giữ thứ tự danh mục. Mua xong thì món nhảy lên nhóm trên.
- Thẻ cao **214**, bo 30, nền gradient theo độ hiếm (bảng màu như màn Nhân vật).
- Ảnh nằm trong vùng cao 150 ở trên cùng:
  - Xúc xắc: 150×150.
  - Lưng thẻ / mặt thẻ dạng lá: 92×144, bo 10.
  - Ảnh bộ thẻ vuông (`CardSet_*`): 150×150.
- Nhãn độ hiếm ở góc trên-phải. **MỚI** ở góc trên-trái. **✓ ĐANG DÙNG** ở góc dưới-trái, ngay trên dải tên (bottom 64).
- Dải tên cao 54, nền navy 92%, chữ 23. Món bị khoá có thêm ổ khoá 34 ở phía phải dải.
- **Không hiện giá** trên thẻ.
- Thẻ đang chọn: viền cam 6, vòng trắng 4 bên ngoài, nhô lên 4px (như màn Nhân vật).
- 6 xúc xắc chiếm 3 hàng, vừa panel. Vẫn bọc ScrollRect để sau này thêm món.

### 3.3 Giữa: phần xem trước

- Quầng sáng theo độ hiếm: 700×560 tại `(610, 220)`.
- Bảng tên tại `(700, 872)`, cỡ 520×78, chữ 38.
- **Không có** dòng gợi ý dưới bảng tên (user đã bỏ).

| Loại | Hiển thị |
|---|---|
| Xúc xắc | Ảnh `Dice_*.png` 520×520 tại `(700, 250)` |
| Lưng thẻ | **Hai lá cạnh nhau** trong khung 560 rộng tại `(680, 236)`, cách nhau 44. Lá trái là mặt lưng thường, xoay −5° (theo cách viết web), pill "Thẻ thường" navy. Lá phải là mặt lưng Huyền Bí, xoay +5°, pill "Thẻ Huyền Bí" tím `#8C5BEA → #6B44C2`. Mỗi lá 240×360, pill cao 40, cách lá 18 |
| Mặt thẻ, bộ gốc | **Xoè 3 lá mẫu** 228×380 (`ART_01`, `OPP_03`, `MYS_02`), xoay −13° / 0° / +13° quanh **mép dưới-giữa** của lá. Lá giữa nằm trên cùng. Bấm vào xấp lá thì mở **Xem cả bộ** |
| Mặt thẻ, bộ có ảnh đại diện | Ảnh `CardSet_*` 520×520, như xúc xắc |

**Về góc xoay:** mọi góc trong tài liệu này viết theo cách của web, tức **dương là quay xuôi chiều kim đồng hồ**. Trong Unity, góc Z dương là **ngược** chiều kim đồng hồ, nên phải **đổi dấu**.

### 3.4 Cột phải

Panel kem tại `(1320, 150)`, cỡ 560×890, lề trong 30/32/34. Các khối xếp dọc, cách nhau 14:
1. Nhãn độ hiếm (cao 38). Nếu đang dùng thì thêm chip "Đang dùng trong ván".
2. Tên, chữ 54, đậm 800.
3. Dòng loại, chữ 23 `#5A7391`, lùi lên 6. Ví dụ "Xúc xắc", "Lưng thẻ · 2 mặt", "Mặt thẻ · 35 mẫu, 88 lá" (dòng mặt thẻ đếm từ dữ liệu bộ thẻ).
4. Mô tả, chữ 25 `#3B5675`.
5. **Không có** khối Nguồn / Cách nhận (user đã bỏ ở màn này).
6. Ghim ở đáy panel, từ trên xuống:
   - **Chỉ ở tab Mặt thẻ:** nút **XEM BỘ THẺ**. Rộng hết panel, cao 96, bo 30, màu `Blue` của `ShopSkin` (`#A8E4FF → #5BBAF7 → #2F8FE0`, viền `#1F6FB5`, bóng đặc 9). Icon lưới 4 ô trắng viền navy cỡ 40, chữ 36 trắng viền navy. Cách nút chính 18.
   - **Nút chính** cao 116, rồi dòng phụ chữ 20 `#5A7391`.

### 3.5 Nút chính: cùng bộ trạng thái với màn Nhân vật

| Trạng thái | Nút | Dòng phụ |
|---|---|---|
| Đang dùng | `Gray` "ĐANG DÙNG", không bấm được | Món này đang dùng trong ván |
| Đã có | `Green` "TRANG BỊ" → `ShopService.Equip`, toast "Đã trang bị {tên}!" | — |
| Mua được | `Orange`, icon Quýt + "MUA 1.200" → popup Xác nhận mua | — |
| Thiếu Quýt | `Gray`, icon Quýt + giá, không bấm được | Thiếu {N} Quýt |
| Khoá: Hướng dẫn | `Blue` "ĐẾN HƯỚNG DẪN" | Còn {N} màn nữa (tìm màn có `reward.unlockItemId` khớp, như màn Nhân vật) |
| Khoá: Xếp hạng | `Navy`, ổ khoá + "Đạt Hạng {tên hạng}", ví dụ "Đạt Hạng Kim Cương" cho xúc xắc Hoàng Kim | Bấm để xem Xếp hạng (tạm toast "Xếp hạng — sắp ra mắt!") |

Dùng `ShopItem.unlockSource`. Các món không phải nhân vật đang để `Default (0)` trong asset, nên phải điền lại:

| Món | `unlockSource` |
|---|---|
| `dice_wood` | Tutorial |
| `dice_hoang_kim` | Ranked |
| Các món có giá | Shop |
| Hai món mặc định mới | Default |

---

## 4. Xem cả bộ thẻ (lớp phủ)

- **Nền tối:** `rgba(10,20,46,0.62)` phủ toàn màn hình.
- **Panel kem:** 1720×968 tại `(100, 56)`, bo 44, viền 4 `#A9BCD0` 80%, bóng đặc `0 10 0` `#0A142E` 35%.
- **Đầu panel:**
  - Tên bộ: chữ 50 đậm, tại `(44, 26)`.
  - Ngay sau tên: dòng **"35 mẫu · 88 lá"**, chữ 26 `#5A7391`. Hai con số **đếm từ dữ liệu**, không viết cứng.
  - Nút đóng × tròn 76 màu hồng (`ShopSkin.Pink`), cách mép phải 28, cách mép trên 22.
- **Hàng nút lọc** tại `(44, 118)`, cao 58, cách nhau 12, kiểu giống tab lọc màn Nhân vật:
  - **Tất cả · 35 · Bảo vật · 5 · Cơ hội · 12 · Huyền Bí · 11 · Minigame · 7**.
  - Tên nhóm lấy theo `CardType` trong `CardDatabase`: Artifact = Bảo vật, Opportunity = Cơ hội, Mystery = Huyền Bí, Minigame = Minigame.
- **Vùng cuộn dọc** tại `(44, 200)`, cỡ 1632×736:
  - Mỗi nhóm có tiêu đề: tên nhóm chữ 28 đậm, kèm "{số mẫu} mẫu · {số lá} lá" chữ 22. Cách nhóm trên 6, cách lưới 14.
  - Thẻ dọc: lưới **8 cột**, cách nhau 20, tỉ lệ 3:5 (khoảng 185×308).
  - **Thẻ Minigame nằm ngang**, giống lúc phóng to trong ván: lưới **4 cột**, ô cao 233. Ảnh dọc được xoay để nằm ngang:
    - Trên web là **90° xuôi chiều kim đồng hồ**.
    - Trong Unity là **−90° quanh trục Z**, cùng chiều `CardZoomView` đang xoay ảnh Minigame.
  - Góc dưới-phải mỗi lá có nhãn **×N**: số bản của lá đó trong bộ, lấy từ `AddCopies` của `CardDatabase` (ví dụ Bảo vật Tiểu học ×10, Bảo vật Đi làm ×1, các lá còn lại ×2). Nhãn cao 32, nền navy 92%, viền 2 `#8FD3FF`, chữ 18.
- **Chạm một lá:** phủ thêm một lớp tối `rgba(10,20,46,0.72)`.
  - Lá phóng to 456×760 ở giữa, nằm trong khung tại `(732, 70)`. Lá Minigame vẫn xoay nằm ngang.
  - Dưới lá là pill "{N} lá như thế này trong bộ", 400×56, tại `(760, 860)`.
  - Có dòng nhỏ "Chạm bất kỳ đâu để thu nhỏ". **Chạm chỗ nào cũng đóng.**
- **Ảnh lá:**
  - Bộ gốc lấy `Resources/CardsRounded/<cardId>`, như `CardDatabase` đang làm.
  - Bộ khác cần ảnh của chính bộ đó cho từng `cardId` (mục 6.3).
  - **Bộ chưa có đủ ảnh thì ẩn nút XEM BỘ THẺ**, và bấm vào phần xem trước cũng không mở.
- **Mở được cả với bộ chưa sở hữu**, để người chơi xem trước khi mua.

---

## 5. Danh mục: thêm, sửa

### 5.1 Hai món mặc định mới

Cả hai: `ownedByDefault = true`, độ hiếm Thường, giá 0, `unlockSource = Default`.

| ID | Tên | Loại | Ảnh | Mô tả |
|---|---|---|---|---|
| `back_capycoin` | **Bộ lưng Capycoin** | CardBack | ảnh chính `BACK_Normal`, `imageAlt` là `BACK_Mystery` (bản trong `Assets/Sprites/Cards/`) | Lưng gốc của Coinpybara: đồng Capycoin trên nền tối. Lưng Huyền Bí thay đồng xu bằng dấu hỏi. |
| `face_nguyen_ban` | **Capy Nguyên Bản** | CardFace | Tạm dùng `CardsRounded/OPP_03` cho ô lưới. Sau này nên có ảnh xoè `CardSet_NguyenBan` cùng kiểu với `CardSet_CapyQuyt` | Bộ thẻ gốc của Coinpybara, chuyển từ bản board game giấy. |

Thêm hằng vào `ShopIds`. Đặt mỗi món **đầu** loại của nó trong danh mục, để `DefaultFor()` trả về đúng món.

Cửa hàng hiện các món `ownedByDefault` như Capy Cá (Đã có / Đang dùng), không cần làm gì thêm.

### 5.2 Sửa phụ đề

Phụ đề hiện ghi `"Mặt thẻ · 36 lá"`, sai. Bộ gốc có **35 mẫu, 88 lá** (5 + 12 + 11 + 7 mẫu; 28 + 24 + 22 + 14 lá).
- Sửa thành **"Mặt thẻ · 35 mẫu"**.
- Sửa cả trong `ShopCatalog.asset` lẫn `ShopBuilder`.

### 5.3 Mô tả tạm

User cho điền trước, giống màn Nhân vật. Ghi vào cả asset lẫn các lệnh `Add(...)` của `ShopBuilder`. Món nào đã có mô tả thì giữ nguyên.

| ID | Mô tả |
|---|---|
| `dice_capy_cam` | Cam bóng như quả quýt, mặt 1 là gương mặt capy đang cười. |
| `dice_wood` | Gỗ sồi đánh bóng, chấm nâu khắc chìm, cầm lên nghe ấm tay. |
| `dice_bac_ha` | Xanh bạc hà mát mắt, chấm xanh đậm nổi bật trên bàn cỏ. |
| `dice_dem_sao` | Bầu trời đêm xoáy đầy sao, chấm vàng sáng như trăng tròn. |
| `dice_hoang_kim` | Vàng ròng lấp lánh, chấm đá tím. Phần thưởng của người lên Kim Cương. |
| `back_to_ong` | Mật ong chảy tràn mép thẻ, đồng xu capy nằm giữa tổ. Lưng Huyền Bí là dấu hỏi nâu mật. |
| `face_capy_quyt` | Cả bộ vẽ lại kiểu bài tây, capy nào cũng đội quả quýt trên đầu. |

---

## 6. Món đã trang bị hiện trong ván

Giống nhân vật:
- Chỉ áp cho **người chơi (ghế 0)** và **chỉ trên máy của họ**. Bot giữ mặc định.
- Thiếu tài nguyên thì **tự dùng món mặc định**: ghi `Debug.LogWarning`, không báo lỗi chặn ván.

### 6.1 Xúc xắc

Hiện chỉ có texture 3D của Capy Cam (`Textures/Dice/Dice_Atlas.png` + `Dice_Height.png`, `ThrowPieceSkin`). Ảnh `Dice_*.png` trong Cửa hàng là ảnh 2D, không dán lên khối được.
- Tạo bảng tra `DiceSkinLibrary` (ScriptableObject trong `Resources`, cùng kiểu `CharacterModelLibrary`): id → material, gồm atlas + height theo đúng bố cục atlas hiện tại.
- Khi ghế 0 tung, `Dice3DView` dùng material của xúc xắc đang trang bị. Ba ghế còn lại dùng Capy Cam.
- Đồng xu không đổi.
- **Cần vẽ thêm atlas cho 5 xúc xắc còn lại.** Ghi rõ danh sách trong phụ lục để user đặt vẽ. Trong lúc chờ, cả 5 rơi về Capy Cam.

### 6.2 Lưng thẻ

Chồng bài và lá bài trên bàn dùng chung cho cả bàn, nên **cả bàn hiện lưng mà người chơi đã chọn** (trên máy họ).

Cần thay lưng ở ba chỗ:
- `DeckPileView`: `backNormal`, `backMystery`.
- `Card3DView`: `backNormalSprite` và lưng Huyền Bí.
- `CardZoomView`: `mysteryBack`.

Lấy ảnh từ món đang trang bị (ảnh chính là lưng thường, `imageAlt` là lưng Huyền Bí). Lưu ý: `Back_*.png` trong Cửa hàng chỉ 400×600, trong khi `BACK_Normal` là 1620×2700. Lên bàn có thể bị mờ, nên **ghi vào phụ lục là cần ảnh lưng độ phân giải cao**.

### 6.3 Mặt thẻ

Tạo bảng tra `CardFaceSet` (ScriptableObject): id bộ → sprite cho từng `cardId`. Bộ gốc trỏ vào `CardsRounded`.
- `CardDatabase.CreateCard` nạp mặt thẻ từ bộ đang trang bị. Lá nào bộ đó thiếu ảnh thì lấy ảnh bộ gốc.
- **Capy Quýt chưa có ảnh từng lá** (mới có `CardSet_CapyQuyt`), nên khi trang bị, ván vẫn hiện bộ gốc, và nút XEM BỘ THẺ của Capy Quýt bị ẩn (mục 4). Ghi vào phụ lục là cần 35 ảnh.

---

## 7. Chữ MỚI và số đỏ (cả màn Nhân vật lẫn Kho đồ)

**Nghĩa mới của MỚI:** món **vừa nhận mà chưa bấm xem**. Nghĩa cũ là "món mới lên kệ, chưa có", theo `isNew` của danh mục. Nghĩa cũ **chỉ còn dùng trong Cửa hàng**.

### 7.1 PlayerProfile

- Thêm tập `coinpybara.unseenItems`.
- `UnlockItem(id)` trả `true` (tức là món mới nhận) thì thêm id vào tập này. Mua ở Cửa hàng, quay gacha và thưởng Hướng dẫn đều đi qua `UnlockItem`, nên cả ba tự được tính.
- Thêm hai hàm:
  - `IsUnseen(id)`
  - `MarkSeen(id)`
- `ResetAll` xoá luôn tập này.
- **Không** đánh dấu MỚI cho những món người chơi đã có từ trước bản cập nhật này.

### 7.2 Thẻ lưới

- **Màn Kho đồ:** thẻ hiện MỚI khi `Owns && IsUnseen`. Bấm chọn thẻ thì gọi `MarkSeen`, nhãn tắt và chấm trên tab cập nhật ngay.
- **Màn Nhân vật:** sửa `CharacterCard`, đổi `item.isNew && !owned` thành `owned && PlayerProfile.IsUnseen(item.id)`. Chọn thẻ thì `MarkSeen`.

### 7.3 Số đỏ ở thanh dưới màn chính

- **Kho đồ:** số món MỚI thuộc Xúc xắc + Lưng thẻ + Mặt thẻ. Bằng 0 thì ẩn.
  - Thay cho `CollectibleItemCount()` trong `MainMenuController.Refresh`. Giữ hàm cũ nếu còn chỗ khác dùng.
- **Nhân vật:** **thêm** số đỏ cùng kiểu cho nút Nhân vật, đếm số nhân vật MỚI.
- Cả hai làm mới mỗi khi đóng Cửa hàng, màn Nhân vật hoặc Kho đồ, và khi quay về từ ván (đã nhận thưởng Hướng dẫn).

---

## 8. Màn hình chính

- Bỏ nút Kho đồ khỏi `comingSoonButtons`.
- Thêm `OpenInventory()` viết như `OpenCharacters()` / `OpenShop()`.
- **ĐẾN HƯỚNG DẪN** trong Kho đồ: đóng Kho đồ rồi mở bảng chọn màn, giống màn Nhân vật.

---

## 9. File dự kiến

| File | Việc |
|---|---|
| `Scripts/Inventory/InventoryScene`, `InventoryScreen`, `InventoryCard` | Màn Kho đồ |
| `Scripts/Inventory/CardGalleryView` | Lớp phủ xem cả bộ |
| `Scripts/Cards/CardFaceSet` | Bảng tra ảnh mặt thẻ theo bộ |
| `Scripts/UI/DiceSkinLibrary` | Bảng tra material xúc xắc |
| `Scripts/Cards/CardDatabase`, `DeckPileView`, `Card3DView`, `UI/CardZoomView`, `UI/Dice3DView` | Dùng món đang trang bị |
| `Scripts/Shop/ShopTypes` (`ShopIds`), `Assets/Data/ShopCatalog.asset`, `Editor/ShopBuilder` | Hai món mặc định, phụ đề, mô tả, `unlockSource` |
| `Scripts/Tutorial/PlayerProfile` | Tập chưa xem |
| `Scripts/Characters/CharacterCard`, `CharacterScreen` | Nghĩa mới của MỚI, `MarkSeen` |
| `Scripts/Menu/MainMenuController`, `Editor/MainMenuBuilder` | Nút Kho đồ, hai số đỏ |
| `Editor/InventoryBuilder`, `Editor/SceneOrder` | Dựng scene, thêm vào Build Settings |

---

## 10. Quy ước của project (nhắc lại)

- Sửa file tiếng Việt bằng Edit/Write. **Không dùng `perl -pi`.**
- Builder không ghi đè `ShopCatalog.asset` nếu asset đã có, nên phải sửa thẳng trong asset.
- Làm xong thì thêm **Phụ lục 28: màn Kho đồ** vào `Docs/walkthrough.md`, ghi:
  - thứ tự menu cần chạy;
  - file mới;
  - chỗ tự quyết;
  - **danh sách ảnh còn thiếu** (atlas 5 xúc xắc, lưng thẻ độ phân giải cao, 35 lá Capy Quýt, ảnh xoè `CardSet_NguyenBan`);
  - "chưa chạy thử trong Unity" nếu chưa chạy.
