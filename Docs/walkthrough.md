# Coinpybara — Hướng Dẫn Setup Scene (bản cập nhật 23/09/2026)

> **Đổi hướng ngày 23/09/2026:** bỏ bàn elip, chuyển sang **sân đấu vuông kiểu Đấu trường chân lý** — 4 gờ bảo vật quanh rìa, capybara đi lại tự do ở giữa, lá bài nằm trên đất.
> Lý do và số đo so sánh nằm ở **Phụ lục 4**. Công cụ chỉnh bố cục trực tiếp: <https://claude.ai/artifact/9LAZQxNZWt9myfZaMqrkrY>
>
> Camera đã chốt: `(0, 20.7, -18.4)`, rotation X `50`, **FOV `30`**.

---

## Dựng bằng script thay vì kéo tay

Hai menu trong Unity làm sẵn toàn bộ Phần 0–5. Phần còn lại của tài liệu là **tham chiếu để hiểu và chỉnh tay**, không phải bắt buộc làm từng bước.

| Menu | Làm gì |
| :--- | :--- |
| **Coinpybara ▸ Dựng sân đấu** | Mặt sân, 4 gờ, 4 khay 6 ô, 4 spawn, 4 capybara, phần thẻ bài, Main Camera. Tự xoá bàn elip cũ và 72 object khay cũ |
| **Coinpybara ▸ Dựng Canvas UI** | Toàn bộ `[Canvas_TabletopUI]`: 4 bảng góc, thanh đấu giá, đồng hồ đếm ngược, DicePanel, TargetPanel, CardZoomPanel, VictoryPanel — kéo thả sẵn mọi tham chiếu |
| **Coinpybara ▸ Đặt import settings cho ảnh thẻ** | 36 PNG → Sprite + mipmap + Max Size 1024 (menu "Dựng sân đấu" đã gọi sẵn) |
| **Coinpybara ▸ Áp dụng nhịp độ ván đấu** | Đồng hồ 18s mỗi lượt + bot suy nghĩ 7–12s (hai menu trên đã gọi sẵn) |

> ⚠️ **Sửa giá trị mặc định trong code KHÔNG ăn vào scene.** Field nào có `[SerializeField]` thì Unity đã lưu giá trị cũ trong file scene và luôn ưu tiên giá trị đó. Đây là lý do có menu "Áp dụng nhịp độ ván đấu" — nó ghi đè bằng `SerializedObject`. Quy tắc này áp dụng cho mọi field serialize khác.

### Ảnh thẻ nằm trong Resources

`Assets/Resources/Cards/` chứ không phải `Assets/Sprites/Cards/`. `CardDatabase.CreateCard` tạo `CardData` bằng `ScriptableObject.CreateInstance` lúc chạy nên không kéo thả Inspector được — phải nạp bằng `Resources.Load<Sprite>("Cards/" + id)`, mà `Resources.Load` chỉ thấy thư mục tên đúng `Resources`.

Tên file trùng khít `cardId` chính là thứ làm việc này chạy. Đổi tên file là hỏng liên kết.

### Xúc xắc 3D

Cục xúc xắc 6 mặt là **con của Main Camera**, đặt trước ống kính `4` đơn vị — nên luôn nằm giữa khung hình với đúng một kích thước, bất kể camera ngắm đâu. Ai tung ra số nào thì nó cũng hiện to lên, lăn khoảng `0.9s` rồi dừng đúng mặt đó, giữ `1.3s` rồi thu về.

`Dice3DView` nghe cả `OnSingleDiceResult` (tung tìm bảo vật) lẫn `OnUtilityDiceRolled` (thẻ Cơ hội, minigame). Chỉnh nhịp ở các ô `Tumble Duration` / `Settle Duration` / `Hold Seconds` trên `[Canvas_TabletopUI]`.

### Ngắt nhịp từng lượt tung — `DiceRollPrompt`

Trước **mỗi** lượt tung, game dừng lại và hiện một bảng ở đáy màn hình: tên người đang tới lượt, đồng hồ đếm ngược, và **đúng một nút**. Người chơi thật có `5` giây để bấm; hết giờ thì tự tung. Bot chỉ dừng `0.8–1.6s` cho người xem kịp theo dõi rồi tung luôn.

Trong lúc bảng này hiện, **thanh đấu giá bị ẩn** — trên màn hình chỉ còn một nút duy nhất, không bấm nhầm được. Bảng tắt thì thanh đấu giá tự hiện lại nếu trước đó nó đang mở.

Đi qua đây gồm:

| Chỗ tung | Qua hàm |
| :--- | :--- |
| Tung tìm bảo vật (`RollDiceForRelicRoutine`) | `DiceRollPrompt.WaitFor` trực tiếp |
| 5 minigame tung xúc xắc | `MinigameManager.PromptRoll` |
| 2 minigame tung đồng xu (*Sấp hay ngửa*, *Sao kê*) | `MinigameManager.PromptFlip` — nút đổi chữ thành `TUNG ĐỒNG XU` |

Nhờ vậy 4 người trong minigame **tung lần lượt** chứ không tung chồng lên nhau như trước.

> `DiceRollPrompt.WaitFor` là hàm static có null-check: không có prompt trong scene thì nó trả về ngay và game vẫn chạy bình thường, chỉ mất nhịp chờ. Nên xoá bảng này đi cũng không gãy gì.

### `PresentationGate` — chốt giữa logic và hình ảnh

Logic game chạy gần như tức thời, hình ảnh thì không. `DiceManager` tung xong 3 lượt trong chớp mắt rồi gọi sang lượt kế, trong khi cục xúc xắc còn đang lăn — kết quả là **thẻ mới được rút ra giữa lúc xúc xắc chưa dừng**.

`Assets/Scripts/Core/PresentationGate.cs` là một chốt đếm tĩnh. View nào đang trình diễn thứ người chơi cần xem xong thì `Acquire()`, xong thì `Release()`; `GameManager` đợi nhả hết chốt rồi mới `NextTurn()`.

Hiện có hai chỗ giữ chốt: `Dice3DView` (suốt cả chuỗi tung) và `CardZoomView` (lúc thẻ tự phóng to). Cả hai dùng `try/finally` nên coroutine bị huỷ giữa chừng vẫn nhả chốt, không kẹt.

> **Hai nhịp phải khớp nhau:** `DiceManager.Per Roll Delay` (`2.3s`) phải xấp xỉ tổng thời gian một lượt hoạt ảnh của `Dice3DView` (`~2.1s` + `0.4s` nghỉ). Lệch nhiều thì tượng bảo vật hiện lên trên khay trong khi cục xúc xắc còn đang lăn — vì `AddRelic` chạy ngay lúc logic tung, không đợi hình.
>
> `Max Presentation Wait` trên `[GameCore]` (`20s`) là chốt an toàn: chờ quá lâu thì đi tiếp và reset, để một hoạt ảnh lỗi không treo cả ván.

Cả hai chạy lại được nhiều lần và nằm gọn trong **một nhóm Undo** — Ctrl+Z một lần là về nguyên trạng.

**Muốn đổi bố cục:** sửa các hằng ở đầu `Assets/Editor/ArenaBuilder.cs` (`FieldSize`, `LedgeWidth`, `CamPitch`, `CamDist`, `CamPush`, `CamFov`, `CapyHeight`) rồi chạy lại — cả scene cập nhật theo. Dùng công cụ ở trên để tìm số trước, rồi chép vào.

> **Font tiếng Việt.** `CanvasBuilder` tự tạo `Assets/Fonts/Coinpybara SDF.asset` ở chế độ **Dynamic** từ `LiberationSans.ttf`, vì font asset stock của TMP chỉ nướng sẵn ASCII — để nguyên là mọi dấu tiếng Việt thành ô vuông.
>
> Nếu chạy xong vẫn thấy ô vuông: bỏ một file `.ttf` có đủ dấu tiếng Việt vào `Assets/Fonts/` (Be Vietnam Pro hoặc Baloo 2 trên Google Fonts đều đủ), **xoá `Coinpybara SDF.asset`**, rồi chạy lại menu Dựng Canvas UI. Script ưu tiên font nào có sẵn trong thư mục đó.

---

## Tình trạng hiện tại

| Khu vực | Trạng thái |
| :--- | :--- |
| `[GameCore]` — 9 manager logic | ✅ Xong |
| Bộ ảnh 36 thẻ bài | ✅ Đã import → Phần 0.9 |
| `[3D_Tabletop]` — bàn elip cũ | ❌ **Phải dỡ bỏ**, dựng lại thành sân đấu → Phần 0 |
| 4 trạm người chơi + khay bảo vật | ❌ Dời lên 4 gờ, khay thành thẳng → Phần 0 |
| `CardManager` — thẻ bài 3D | ⚠️ Giữ nguyên script, chỉ đổi vị trí + tỉ lệ → Phần 3 |
| Di chuyển nhân vật | ❌ Chưa có script → Phần 6 |
| `[Canvas_TabletopUI]` — HUD 2D | ❌ **Canvas đang rỗng hoàn toàn** → Phần 5 |

**Vì sao Phần 5 vẫn là thứ chặn nặng nhất:** `TabletopUIManager` có trong scene nhưng cả 22 ô Inspector đều trống. Không có nút Bid/Pass nào, nên khi tới lượt đấu giá của bạn (Capy Cam là người thật) vòng đấu giá sẽ **đứng im vĩnh viễn**. Sân đấu có đẹp tới đâu cũng không chơi được một ván trọn vẹn cho tới khi Phần 5 xong.

> **Thứ tự nên làm:** Phần 0 → Phần 1 → Phần 5 (để chơi thử được) → rồi mới Phần 6 (di chuyển).
> Di chuyển là thứ duy nhất cần code mới, và nó dễ làm nhất khi đã nhìn thấy sân thật.

---

## PHẦN 0: Dựng sân đấu

> Toàn bộ số trong phần này lấy từ bộ giá trị bạn chốt ngày 23/09/2026: sân `10`, gờ `1.5`, khoảng cách ô `1.05`, camera góc `50°` khoảng cách `27` đẩy sân lên `1`, FOV `30`, capybara cao `2.5`.

**0.1 — Dỡ bàn cũ.**

Xoá `CenterTable` (Cylinder bàn elip) khỏi `[3D_Tabletop]`. Giữ lại `DrawDeckPile` và `CardManager` — chỉ đổi vị trí ở Phần 3.

**0.2 — Mặt sân.**

Trong `[3D_Tabletop]` tạo **Cube** tên `ArenaFloor`:

| Ô | Giá trị |
| :--- | :--- |
| Position | `(0, 0, 0)` |
| Scale | **`(10, 0.2, 10)`** |
| Material | cỏ/nỉ xanh — mặt trên nằm ở `y = 0.1` |

**0.3 — 4 gờ bảo vật.** ⭐

Bốn Cube bao quanh mặt sân, cao hơn sân `0.4`. Gờ trên/dưới dài `13` để trùm luôn hai góc; gờ trái/phải dài `10` nên không chồng lên nhau.

| Tên | Position | Scale |
| :--- | :--- | :--- |
| `Ledge_Bottom` | `(0, 0.25, -5.75)` | `(13, 0.5, 1.5)` |
| `Ledge_Top` | `(0, 0.25, 5.75)` | `(13, 0.5, 1.5)` |
| `Ledge_Left` | `(-5.75, 0.25, 0)` | `(1.5, 0.5, 10)` |
| `Ledge_Right` | `(5.75, 0.25, 0)` | `(1.5, 0.5, 10)` |

Mặt trên gờ nằm ở **`y = 0.5`**. Mép trong gờ trùng khít mép sân (`±5.0`), mép ngoài ở `±6.5`.

**0.4 — Khay 6 ô trên mỗi gờ.** ⭐

Đây là chỗ **đơn giản hơn hẳn bản bàn elip**: gờ thẳng nên 6 ô xếp thẳng hàng, **`Rotation Y = 0` toàn bộ**, và **dùng chung một bảng toạ độ cho cả 4 người**. Hai bảng công thức parabol của bản cũ bỏ đi hoàn toàn.

Cấu trúc trong mỗi station:

```text
RelicTray            (Empty, Scale 1,1,1)   Pos (0, 0, 0)
├── Cell_1           (Empty, Scale 1,1,1)   Pos (-2.625, 0.56, 0)   Rot (0, 0, 0)
│   ├── CellBase     (Cube)    Pos (0, 0, 0)      Scale (0.90, 0.12, 0.84)   gỗ sẫm
│   ├── CellSocket   (Cube)    Pos (0, 0.07, 0)   Scale (0.62, 0.04, 0.58)   ô lõm — Renderer này sẽ sáng lên
│   └── Statue_1     (Capsule) Pos (0, 0.41, 0)   Scale (0.35, 0.35, 0.35)
├── Cell_2 … Cell_6  (chỉ khác Position X)
```

| Ô | Local Position | Rotation |
| :--- | :--- | :--- |
| `Cell_1` | `(-2.625, 0.56, 0)` | `(0, 0, 0)` |
| `Cell_2` | `(-1.575, 0.56, 0)` | `(0, 0, 0)` |
| `Cell_3` | `(-0.525, 0.56, 0)` | `(0, 0, 0)` |
| `Cell_4` | `( 0.525, 0.56, 0)` | `(0, 0, 0)` |
| `Cell_5` | `( 1.575, 0.56, 0)` | `(0, 0, 0)` |
| `Cell_6` | `( 2.625, 0.56, 0)` | `(0, 0, 0)` |

> **Mọi Empty phải giữ `Scale (1,1,1)`.** Đây đúng là cái bẫy bạn đã dính lần trước — đặt scale lên node cha thì tượng con bị bẹp theo.
>
> `0.56` là để đáy `CellBase` (dày `0.12`) nằm đúng trên mặt gờ `y = 0.5`. Station ở `y = 0` nên local y cũng là world y.

Dựng xong một `RelicTray` thì làm Prefab rồi thả vào 3 station còn lại — vì bốn khay giống hệt nhau.

Trên `Player3DStation` kéo thả:

| Ô Inspector | Kéo vào |
| :--- | :--- |
| `Relic Statues` (Size 6) | `Statue_1` … `Statue_6` |
| `Relic Cells` (Size 6) | **Renderer** của `CellSocket_1` … `CellSocket_6` |
| `Tray Renderer` | Renderer của một `CellBase` bất kỳ (hoặc để trống) |

**0.5 — 4 trạm người chơi.** Xem **Phần 4** để có bảng đầy đủ.

**0.6 — Chồng bài và lá bài.** Xem **Phần 3**.

**0.7 — Điểm spawn.** ⭐

Mỗi người xuất phát ở **một góc sân, và góc đó luôn chạm vào gờ của chính họ** — nên nhìn một cái là biết ai sở hữu khay nào.

| Người chơi | Điểm spawn |
| :--- | :--- |
| `PlayerBottom` (Bạn) | `(-3.8, 0, -3.8)` |
| `PlayerLeft` (Bot 1) | `(-3.8, 0, 3.8)` |
| `PlayerTop` (Bot 2) | `( 3.8, 0, 3.8)` |
| `PlayerRight` (Bot 3) | `( 3.8, 0, -3.8)` |

Tạo 4 Empty tên `Spawn_Bottom`, `Spawn_Left`, `Spawn_Top`, `Spawn_Right` ở các toạ độ trên, đặt trong `[3D_Tabletop]`. Phần 6 sẽ dùng tới.

**0.8 — Vùng đi lại.** Capybara bị kẹp trong khoảng `X ∈ [-4.5, 4.5]` và `Z ∈ [-4.5, 4.5]` — tức mặt sân trừ `0.5` lề mỗi bên để không cắm vào gờ. Sân phẳng, không vật cản, **nên không cần NavMesh**.

**0.9 — Bộ ảnh thẻ bài đã import.** *(làm hộ ngày 22/09/2026)*

36 ảnh gốc ở `C:\Boardgame\Coinpybara\Coinpybara` đã được **chép** (bản gốc giữ nguyên) và đổi tên theo đúng `cardId` vào `Assets/Sprites/Cards/`.

| Ảnh gốc | Tên mới | Thẻ | Ảnh gốc | Tên mới | Thẻ |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `24.png` | `ART_01` | Bảo vật Mầm non | `14.png` | `MYS_01` | "Nghỉ dưỡng" |
| `25.png` | `ART_02` | Bảo vật Tiểu học | `15.png` | `MYS_02` | Nhà từ thiện |
| `26.png` | `ART_03` | Bảo vật Trung học | `16.png` | `MYS_03` | Ủng hộ |
| `23.png` | `ART_04` | Bảo vật Đại học | `12.png` | `MYS_04` | Công tắc tự hủy |
| `27.png` | `ART_05` | Bảo vật Đi làm | `17.png` | `MYS_05` | Kho báu vô biên |
| `1.png` | `OPP_01` | Cảnh sát đây | `18.png` | `MYS_06` | Máy gắp bảo vật |
| `2.png` | `OPP_02` | Mãi là bạn "tốt" | `19.png` | `MYS_07` | Gán nợ |
| `4.png` | `OPP_03` | Liều ăn nhiều | `20.png` | `MYS_08` | Mưa tiền |
| `3.png` | `OPP_04` | Thưởng tăng ca | `21.png` | `MYS_09` | Thao túng thị trường |
| `7.png` | `OPP_05` | Chợ đen | `22.png` | `MYS_10` | Bùng lương |
| `5.png` | `OPP_06` | Phá két | `28.png` | `MYS_11` | Bảo vật thất nghiệp |
| `6.png` | `OPP_07` | Cướp kho bạc | `.png` | `MINI_01` | Số gì đây |
| `8.png` | `OPP_08` | Gọi vốn | `(2).png` | `MINI_02` | Số bé thưởng to |
| `9.png` | `OPP_09` | Hủy giao dịch | `33.png` | `MINI_03` | Tài phú vô biên |
| `11.png` | `OPP_10` | Đóng băng tài khoản | `34.png` | `MINI_04` | Sấp hay ngửa |
| `10.png` | `OPP_11` | Vận mệnh | `35.png` | `MINI_05` | Sao kê |
| `13.png` | `OPP_12` | Đầu tư | `36.png` | `MINI_06` | Con số may mắn |
| `29.png` | `BACK_Normal` | Mặt sau thẻ thường | `30.png` | `BACK_Mystery` | Mặt sau thẻ Huyền Bí |

**Thiếu `MINI_07` — "Ranh giới định mệnh".** Cần vẽ thêm 1 ảnh minigame nằm ngang. Tạm thời thẻ này tự rơi về kiểu vẽ bằng chữ, không crash.

**Import settings cho cả thư mục** (chọn hết 36 file → sửa một lần):

| Ô | Giá trị | Vì sao |
| :--- | :--- | :--- |
| `Texture Type` | `Sprite (2D and UI)` | |
| `Generate Mip Maps` | **Bật** | Thẻ nằm phẳng dưới camera chúc `50°` — không có mip thì chữ rỗ lấm tấm |
| `Max Size` | `1024` | Ảnh gốc 1620×2700; lúc phóng to chỉ cần ~1000px chiều cao |
| `Compression` | `High Quality` | Giữ nét chữ |

> Để nguyên 1620×2700 không nén thì 36 ảnh ngốn khoảng **600MB VRAM**. Với `Max Size 1024` + nén còn khoảng 20MB.

---

## PHẦN 1: Camera & Ánh sáng

⭐ **Camera đổi hoàn toàn** so với bản B: cao hơn, xa hơn, và **FOV hẹp `30`** thay vì `55`.

| Thành phần | Giá trị cần đặt |
| :--- | :--- |
| `Main Camera` | Position **`(0, 20.7, -18.4)`** · Rotation **`(50, 0, 0)`** · Projection `Perspective` · Field of View **`30`** |
| `Directional Light` | Rotation `(50, -30, 0)` · màu trắng ấm `#FFF8EE` · Intensity `1.2` |
| `Ground` | Position `(0, -0.25, 0)` · Scale `(100, 0.15, 100)` |

### Vì sao FOV 30 chứ không phải 55

FOV rộng làm vật ở gần to vọt lên so với vật ở xa. Với 4 khay đặt ở 4 cạnh sân, điều đó nghĩa là **khay của bạn to gấp rưỡi khay đối diện** — đọc tiến độ của bot xa thành ra rất khó.

| FOV | Khoảng cách cam | Ô khay của bạn | Ô khay xa nhất | Chênh |
| ---: | ---: | ---: | ---: | ---: |
| 55 | 15 | 83px | 51px | 1,62× |
| 45 | 19 | 78px | 53px | 1,46× |
| **30** | **27** | **77px** | **58px** | **1,31×** |
| ortho | — | 62px | 62px | 1,00× |

Đây chính là thủ thuật của Đấu trường chân lý: **vẫn phối cảnh, nhưng FOV hẹp và camera lùi xa** — kiểu ống kính tele. Nhân vật đi lại gần như không đổi cỡ.

**Không dùng camera trực giao**, dù nó cho chênh lệch bằng `1,00×`: gờ nổi `0.4` sẽ thôi trông như nổi, lá bài nằm trên đất trông như miếng dán, và mô hình nhân vật mất chiều sâu — mà đó lại đúng là thứ định bán. Ngoài ra Unity ortho dùng `orthographicSize` thay cho FOV nên mọi phép chiếu phải tính lại.

### Khung hình thu được

| | |
| :--- | ---: |
| Trống ở đỉnh | `156px` |
| Chỗ cho thanh đấu giá ở đáy | `196px` |
| Lề trống mỗi bên | `394px` — dành cho bảng 4 góc và hoạt ảnh sân |
| Capybara (cao `2.5`) | `125–132px`, bốn con chênh nhau `1,06×` |

> **`Position Z = -18.4` đã bao gồm "đẩy sân lên 1".** Camera ngắm vào điểm `(0, 0, -1)` thay vì tâm sân, nên sân trôi lên và đáy màn hình rộng ra cho hàng nút. Muốn chỉnh thêm thì **sửa Position Z, đừng sửa Rotation** — xoay camera là đổi luôn góc chúc và hỏng cả phối cảnh.

*Mẹo: muốn thử góc khác thì dùng công cụ ở đầu tài liệu, chỉnh xong bấm "Chép toàn bộ số Unity".*

---

## PHẦN 2: Logic Core `[GameCore]` *(đã xong)*

GameObject rỗng tên `[GameCore]`, gắn đủ 9 script:

`DeckManager` · `DiceManager` · `CoinFlipManager` · `AuctionManager` · `CardResolver` · `MinigameManager` · `TurnManager` · `GameManager` · `SceneSetup`

Cả 9 script đều tự tìm nhau qua singleton, **không cần kéo thả gì**.

> **Lưu ý:** vì scene đã có `SceneSetup`, script `TabletopUIBuilder` (bản dựng UI bằng code) sẽ **không chạy**. Đó là đúng ý đồ — từ giờ Canvas thủ công của bạn là bản chính thức.

---

## PHẦN 3: Thẻ bài 3D

Lá bài giờ nằm **trên mặt sân**, không còn bàn nữa. Script `Card3DView` không đổi gì — chỉ đổi vị trí và tỉ lệ.

```text
[3D_Tabletop]
├── ArenaFloor      (Cube)   Pos (0, 0, 0)           Scale (10, 0.2, 10)
├── Ledge_Bottom/Top/Left/Right                      → Phần 0.3
├── DrawDeckPile    (Cube)   Pos (-2.45, 0.28, 0.2)  Scale (1.3, 0.35, 1.9)  ⭐ đổi
└── CardManager     ← script Card3DView
    ├── CenterPoint (Empty)  Pos (0, 0.13, 0)        ⭐ đổi
    └── CardRoot    (lá bài 3D nằm phẳng & lật)
        ├── Card       (Cube dẹp + BoxCollider)      Scale (1.92, 0.04, 3.2)
        ├── FrontFace  (World Space Canvas)          Rot (90,0,0)  Scale 0.005  384×640
        │   ├── CardFaceImage  (Image — phủ kín)
        │   └── HeaderBg · CardType · CardName · CardDesc · CardPrice   (lớp dự phòng)
        └── BackFace   (World Space Canvas)          Rot (-90,0,0) Scale 0.005  384×640
            └── CardBackImage  (Image — phủ kín)
```

⭐ **Tỉ lệ lá bài phải khớp bộ ảnh.** Ảnh gốc `1620×2700` → tỉ lệ `0.6`. Nếu `Card` còn là `(2.2, 0.04, 3.2)` thì dán ảnh vào sẽ bè ngang, capy béo hơn thiết kế.

| Đối tượng | Giá trị |
| :--- | :--- |
| `Card` Scale | **`(1.92, 0.04, 3.2)`** |
| `FrontFace` / `BackFace` Canvas | **`384 × 640`**, giữ `Scale 0.005` |

**Hai Image mặt thẻ.** Trong mỗi Canvas thêm một `Image` **phủ kín**: Anchor `stretch-stretch`, `Left/Right/Top/Bottom = 0`, **tắt `Preserve Aspect`**. Đặt `CardFaceImage` **nằm dưới cùng** trong FrontFace để lớp chữ dự phòng vẽ đè lên được.

Lớp chữ cũ **giữ nguyên, đừng xoá** — thẻ nào có ảnh thì code tự xoá trắng lớp này, thẻ nào chưa có ảnh (hiện là `MINI_07`) thì vẫn vẽ bằng chữ. `Text "[ ? ] THẺ HUYỀN BÍ"` trong `BackFace` thì **xoá đi** vì `BACK_Mystery.png` đã có sẵn dấu `?`.

`Card3DView` trên `CardManager` — kiểm tra và kéo thả:

| Ô | Giá trị |
| :--- | :--- |
| `Card Face Image` | `CardFaceImage` |
| `Card Back Image` | `CardBackImage` |
| `Back Normal Sprite` | `Assets/Sprites/Cards/BACK_Normal` |
| `Back Mystery Sprite` | `Assets/Sprites/Cards/BACK_Mystery` |
| `Flip Sideways` | ✅ **bật** — lật NGANG: mép trái hất lên, vòng qua phải (quanh trục Z, tức cạnh dài của thẻ). Tắt thì lật DỌC: mép xa hất lên vòng về phía bạn (quanh trục X) |
| `Minigame Yaw Degrees` | `90` — thẻ Minigame xoay ngang sau khi lật. **Chữ ra ngược thì đổi thành `-90`** |
| `Minigame Yaw Duration` | `0.25` |
| `Normal Center Rotation` | **`(0, 0, 0)`** — thẻ nằm phẳng hẳn |
| `Hover Lift` | `0.07` |
| `Hover Scale` | `1.05` |
| `Hover Speed` | `8` |

**Vì sao thẻ Minigame xoay được mà không cần xuất lại ảnh:** 6 ảnh minigame vốn là thiết kế nằm ngang nhưng lưu trong khung dọc `1620×2700` với nội dung đã xoay sẵn. Lá bài lật ngửa xong tự quay `90°` quanh trục dọc là chữ đọc xuôi.

**Collider.** `Card` (Cube) của Unity đã sẵn `BoxCollider` — chỉ cần kiểm tra nó **chưa bị tắt** và **chưa bật `Is Trigger`**. `CardZoomView` tự raycast tìm nó.

### Hướng chữ trên thẻ

`CardRoot` ở rotation `(0,0,0)`, `FrontFace` ở rotation `(90,0,0)` → chiều "lên" của Canvas ánh xạ sang world `+Z`, tức hướng ra xa bạn. Chữ trên thẻ đọc xuôi từ phía người chơi ngồi dưới. Không cần chỉnh gì thêm.

---

## PHẦN 4: 4 Trạm người chơi 3D

Gốc toạ độ của mỗi Station đặt **ngay tâm gờ của người đó**, không phải tâm sân.

| Station | Position | Rotation | Target Player Id | Màu |
| :--- | :--- | :--- | :---: | :--- |
| `PlayerBottom` (Bạn — Capy Cam) | `(0, 0, -5.75)` ⭐ | `(0, 0, 0)` | `0` | Vàng `#E8B45E` |
| `PlayerLeft` (Bot 1 — Capy Xù) | `(-5.75, 0, 0)` ⭐ | `(0, 90, 0)` | `1` | Tím `#C48BD8` |
| `PlayerTop` (Bot 2 — Capy Quý Phái) | `(0, 0, 5.75)` ⭐ | `(0, 180, 0)` | `2` | Lục lam `#6FC2B0` |
| `PlayerRight` (Bot 3 — Capy Đại Gia) | `(5.75, 0, 0)` ⭐ | `(0, -90, 0)` | `3` | Cam `#E98F76` |

Mỗi station chứa **`RelicTray`** (khay 6 ô, Phần 0.4) — và **không còn `PlayerModel`**.

> ⭐ **Mô hình nhân vật tách khỏi station.** Trước đây `PlayerModel` là con của station nên nó đứng yên một chỗ. Giờ capybara đi lại tự do khắp sân, nên 4 mô hình phải là **GameObject độc lập** trong `[3D_Tabletop]`, đặt tên `Capy_0` … `Capy_3`, đặt tại điểm spawn tương ứng (Phần 0.7), cao `2.5`.
>
> Trên `Player3DStation` vẫn kéo mô hình đó vào ô `Player Model` để hiệu ứng sáng khi tới lượt hoạt động — script chỉ đọc Renderer của nó, không quan tâm nó nằm ở đâu trong Hierarchy.

Màu ở bảng trên phải **trùng với màu bảng góc ở Phần 5.1 và viền gờ**, để mỗi người chơi có một màu xuyên suốt: viền gờ, vòng dưới chân, và bảng thông tin ở góc màn hình.

> Script tự `SetActive(false)` cả 6 tượng lúc `Awake`, rồi bật lên kèm hiệu ứng nhún nảy khi người chơi tung trúng số tương ứng. Không cần tự tắt tượng trong Editor.

---

# PHẦN 5: Canvas UI 2D — PHẦN CÒN LẠI PHẢI LÀM

## 5.0 — Quy ước chung

Canvas `[Canvas_TabletopUI]` đã có sẵn và đã cấu hình đúng:
- **Render Mode**: `Screen Space - Overlay`
- **UI Scale Mode**: `Scale With Screen Size` · Reference Resolution `1920 × 1080` · Match `0.5`
- Đã gắn `TabletopUIManager`

**3 quy tắc quan trọng khi làm Phần 5:**

1. **Các script quản lý panel phải nằm trên `[Canvas_TabletopUI]`, KHÔNG nằm trên panel mà nó bật/tắt.** Lý do: script tự `SetActive(false)` chính GameObject của mình thì coroutine sẽ chết, và lần sau `StartCoroutine` trên object đang tắt sẽ báo lỗi. Áp dụng cho cả 5: `TabletopUIManager`, `DiceResultView`, `TargetSelectionUI`, `CardZoomView`, `BidTimerView`.
2. Mọi text đều dùng **TextMeshPro - Text (UI)**, không dùng Legacy Text.
3. Các panel (`AuctionBar`, `DicePanel`, `TargetPanel`, `VictoryPanel`) cứ **để bật** trong Editor cho dễ căn chỉnh — script sẽ tự tắt hết lúc `Start()`.

Cấu trúc cần dựng:

```text
[Canvas_TabletopUI]              ← TabletopUIManager + DiceResultView + TargetSelectionUI
├── HeaderBar
│   ├── RoundText
│   └── TurnStatusText
├── EventAnnouncementText
├── AuctionBar                    (giua duoi — hang nut ngang nhu mockup)
│   ├── CurBidderTurnText
│   ├── BidInfoPill
│   │   ├── CurrentBidText
│   │   └── HighestBidderText
│   └── ButtonRow  (Horizontal Layout Group)
│       ├── BidButton  → BidButtonText
│       └── PassButton → PassButtonText
├── Panel_Ban      ← PlayerSlotUI          (neo goc DUOI-TRAI)
├── Panel_BotTrai  ← PlayerSlotUI          (neo goc TREN-TRAI)
├── Panel_BotTren  ← PlayerSlotUI          (neo goc TREN-PHAI)
├── Panel_BotPhai  ← PlayerSlotUI          (neo goc DUOI-PHAI)
├── DicePanel
│   ├── ValueBg
│   ├── DiceOwnerText
│   ├── DiceValueText
│   └── DiceResultText
├── TargetPanel
│   ├── Dimmer
│   ├── TargetPrompt
│   └── OptionRow  (Horizontal Layout Group)
│       └── Option_1 … Option_6  (Button → Text)
└── VictoryPanel
    ├── WinnerText
    └── RestartBtn → Text
```

---

## 5.1 — 4 bảng thông tin ở 4 góc màn hình

Không có thanh HUD trên đỉnh. Thay vào đó mỗi người chơi có **một bảng ở một góc màn hình**, mang màu riêng, hiện **avatar · tên · số xu**.

### Chia góc

Mỗi người rơi vào đúng nửa màn hình ứng với cạnh sân của mình:

| Góc màn hình | Người chơi | Anchor | Pivot | Pos |
| :--- | :--- | :--- | :--- | :--- |
| Trên-trái | `Panel_BotTrai` (Bot 1) | Top-Left | `(0, 1)` | `( 26, -26)` |
| Trên-phải | `Panel_BotTren` (Bot 2) | Top-Right | `(1, 1)` | `(-26, -26)` |
| Dưới-trái | `Panel_Ban` (Bạn) | Bottom-Left | `(0, 0)` | `( 26, 26)` |
| Dưới-phải | `Panel_BotPhai` (Bot 3) | Bottom-Right | `(1, 0)` | `(-26, 26)` |

Không có cách nào ghép 4 cạnh sân vào 4 góc màn hình mà khớp tuyệt đối, nhưng cách này đảm bảo **không ai bị đặt sang nửa màn hình đối diện với chỗ ngồi của mình**.

> **Neo theo góc Canvas nên tự đúng ở mọi tỉ lệ màn hình** — không cần `PlayerHudFollow` như bản B, vì bảng không còn phải bám theo mô hình 3D nữa. Đây là một lợi ích phụ đáng kể: mô hình giờ đi lại tự do, HUD bám theo sẽ nhảy loạn.

### Dựng một bảng

Kích thước `356 × 125` (bộ giá trị đã chốt, `Cỡ bảng 1.15×`).

| Tên | Loại | Anchor | Pos X | Pos Y | W | H | Ghi chú |
| :--- | :--- | :--- | ---: | ---: | ---: | ---: | :--- |
| `PanelBg` | UI → Image | Stretch toàn bộ | — | — | — | — | Màu `#12100B` alpha `210`, bo góc `28` |
| `PanelBorder` | UI → Image | Stretch toàn bộ | — | — | — | — | Chỉ viền, dày `2.5`, **màu riêng của người chơi** |
| `TurnGlow` | UI → Image | Stretch, phình ra `6` mỗi phía | — | — | — | — | Viền dày `5` màu người chơi, alpha `165`. **Chỉ bật khi tới lượt** |
| `Avatar` | UI → Image | Middle - Left | `44` | `0` | `85` | `85` | Ảnh tròn mặt capy, viền `8` màu người chơi |
| `NameText` | TMP Text | Middle - Left | `103` | `12` | `220` | `38` | Font `34` **SemiBold**, màu `#F2EADA` |
| `CoinIcon` | UI → Image | Middle - Left | `110` | `-28` | `30` | `30` | Đồng xu vàng `#E8C45A` |
| `CoinText` | TMP Text | Middle - Left | `136` | `-28` | `180` | `34` | Font `32` **Bold**, màu `#E8C45A`, nội dung `14 xu` |

**Hai bảng bên phải phải lật ngược lại**: đổi Anchor của các phần tử con sang `Middle - Right`, đảo dấu `Pos X`, và đặt `Alignment` của TMP thành `Right`. Mục đích là **avatar luôn nằm về phía mép màn hình** — mắt quét từ ngoài vào trong ở cả bốn góc.

Dựng xong một bảng thì làm Prefab, thả 3 lần, rồi chỉ đổi màu + tên + ảnh avatar.

### Viền sáng khi tới lượt

`TurnGlow` bật/tắt theo người đang tới lượt — cùng cơ chế với hiệu ứng sáng trên mô hình 3D (`Player3DStation.SetActiveTurn`). Người chơi có **hai tín hiệu cùng lúc**: capybara của họ sáng lên giữa sân, và bảng góc của họ viền sáng.

### Thông báo sự kiện

Bỏ header là mất chỗ hiện *"Thao túng thị trường: mọi đối thủ bị hủy 1 bảo vật"*. Đặt `EventAnnouncementText` thành **một dòng chữ nổi không nền** ở Top-Center, `(0, -70)`, font `30` Bold, có viền đen `0.2` để đọc được trên nền sân sáng. Trống ở đỉnh còn `156px` nên vừa đủ.

> Để trống ô `Event Announcement Text` cũng được — code đã null-check, hiệu ứng thẻ sẽ chỉ hiện trong Console.

### Lề hai bên

Còn **`394px` mỗi bên** sau khi trừ bảng góc. Chưa quyết dùng làm gì — dự kiến hoạt ảnh sân đấu hoặc UI khác. Bỏ trống trước mắt cũng không sao vì bảng góc đã chiếm phần trên và dưới của dải này.

---

## 5.2 — AuctionBar (hàng nút đấu giá ở giữa dưới)

Không có panel hộp nào cả — chỉ một hàng nút ngang (`BID / PASS`) nằm giữa dưới, trong dải trống giữa mép sân và đáy màn hình.

### Vì sao đặt được ở giữa dưới

Chiếu toạ độ 3D lên Canvas 1920×1080 với camera đã chốt `(0, 20.7, −18.4)`, rot `50`, FOV `30`:

| Vật thể trong scene | Canvas Y |
| :--- | ---: |
| Đỉnh màn hình | `−540` |
| Mép ngoài gờ phía xa | `−384` |
| Lá bài giữa sân | `≈ 0` |
| **Mép ngoài gờ phía gần** | **`+344`** |
| Đáy màn hình | `+540` |

Còn **`196px`** giữa mép sân và đáy màn hình — vừa đủ cho hàng nút cao `130–150px`, và **không đè lên gì cả**. Đây là thứ bản B không có: hồi đó hàng nút phải đặt đè lên lưng capy tiền cảnh.

Hai bảng góc dưới chiếm `x ≈ ±(534…934)`, còn hàng nút rộng `660px` nằm trong `x ∈ [−330, 330]` — **cách nhau hơn 200px mỗi bên**, không đụng.

### Dựng

Chuột phải Canvas → **Create Empty**, tên `AuctionBar`:

| Thuộc tính | Giá trị |
| :--- | :--- |
| Anchor Preset | **Bottom - Center** |
| Pos X / Pos Y | `0` / `220` |
| Width × Height | `1100 × 260` |

*(Không cần Image nền — để trống cho thoáng đúng như mockup. Muốn có nền thì thêm Image màu `#11151C` alpha `120`.)*

Phần tử con (đều Anchor **Middle - Center**):

| Tên | Loại | Pos X | Pos Y | Width | Height | Font Size | Ghi chú |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `CurBidderTurnText` | TMP Text | `0` | `72` | `1100` | `40` | `24` | Center. `>>> DEN LUOT BAN <<<` |
| `BidInfoPill` | UI → Image | `0` | `30` | `540` | `46` | — | Màu `#1B2029` alpha `235` |
| `ButtonRow` | Create Empty | `0` | `-104` | `760` | `84` | — | Xem bên dưới |

Bên trong **`BidInfoPill`** — 2 TMP Text:

| Tên | Anchor | Pos X | Pos Y | Width | Height | Font Size | Alignment |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `CurrentBidText` | Middle - Left | `150` | `0` | `270` | `42` | `26` **Bold** | Left |
| `HighestBidderText` | Middle - Right | `-145` | `0` | `260` | `42` | `20` | Right |

Bên trong **`ButtonRow`** — gắn component **Horizontal Layout Group**:

| Thuộc tính | Giá trị |
| :--- | :--- |
| Spacing | `40` |
| Child Alignment | `Middle Center` |
| Child Control Size | Width ❌ · Height ❌ |
| Child Force Expand | Width ❌ · Height ❌ |

Rồi tạo 2 **UI → Button - TextMeshPro** bên trong:

| Tên | Width × Height | Image Color | Text con |
| :--- | :--- | :--- | :--- |
| `BidButton` | `300 × 80` | xanh `#2E8B57` | `BidButtonText` — size `24` **Bold** |
| `PassButton` | `260 × 80` | đỏ `#B03A3A` | `PassButtonText` — size `24` **Bold** |

> Dùng Horizontal Layout Group để 2 nút **tự căn giữa** — không phải tính tay Pos X, và nếu sau này bạn thêm nút thứ 3 (vd "Đặt giá cao") thì nó tự dãn ra.
>
> Nội dung chữ và trạng thái bật/tắt của 2 nút do `TabletopUIManager` tự set lúc chạy — gõ chữ gì lúc thiết kế cũng được.

### Đồng hồ đếm ngược lượt đặt giá

**Đặt ở đâu:** ngay **giữa, kẹp giữa dải giá và hàng nút**. Lý do: đó đúng là điểm mắt bạn dừng lại khi đang cân nhắc — nhìn giá, nhìn số giây, rồi bấm. Đặt ở góc màn hình thì phải liếc đi liếc lại, đặt trên thanh header thì quá xa chỗ bấm.

Bên trong `AuctionBar`, tạo **Create Empty** tên `BidTimerBadge`, Anchor **Middle - Center**, Pos `(0, -30)`, Width × Height `60 × 60`.

| Tên | Loại | Anchor | Pos | Size | Ghi chú |
| :--- | :--- | :--- | :---: | :---: | :--- |
| `TimerRingBg` | UI → Image | Stretch toàn bộ | — | — | Sprite `Knob` (tròn sẵn của Unity), script tự tô màu |
| `TimerRingFill` | UI → Image | Stretch toàn bộ | — | — | Sprite `Knob` · **Image Type = `Filled`** · Fill Method = `Radial 360` · Fill Origin = `Top` · **Clockwise = tắt** |
| `TimerSeconds` | TMP Text | Middle - Center | `(0, 0)` | `56 × 56` | Font `30` **Bold**, Center |

Gắn component **`BidTimerView` lên `[Canvas_TabletopUI]`** (không phải lên badge), rồi:

| Ô Inspector | Kéo vào / Giá trị |
| :--- | :--- |
| `Panel` | `BidTimerBadge` |
| `Seconds Text` | `TimerSeconds` |
| `Ring Background` | `TimerRingBg` |
| `Ring Fill` | `TimerRingFill` |
| `Urgent Threshold` | `3` — dưới 3 giây thì đổi sang đỏ |
| `Pulse When Urgent` | ✅ bật |

**Bật đồng hồ:** chọn `[GameCore]` → `AuctionManager` → **`Bid Timeout Seconds`**. Để `0` là tắt hẳn (chờ vô hạn như hiện tại); đặt `12` là mỗi lượt của bạn có 12 giây, hết giờ tự động Bỏ cuộc.

> Đồng hồ **chỉ chạy khi tới lượt bạn**. Bot vốn tự quyết trong khoảng 1 giây nên bấm giờ chúng là vô nghĩa — badge tự ẩn trong lượt bot.
>
> *Phương án thay thế nếu thấy chính giữa quá rối:* đặt `BidTimerBadge` ở `(330, 30)` — tức là ngay bên phải dải giá, cùng một hàng. Đổi mỗi ô Pos, không phải làm lại gì.

---

## 5.3 — Kéo thả `PlayerSlotUI` cho 4 bảng góc

Mục 5.3 của bản cũ (4 thanh HUD, trong đó 3 thanh bám theo nhân vật 3D bằng `PlayerHudFollow`) **đã bị thay bằng 4 bảng góc ở mục 5.1**. `PlayerHudFollow.cs` không còn dùng tới — giữ file lại cũng được, nó chỉ chạy khi có component trên scene.

Trên mỗi bảng góc gắn component **`PlayerSlotUI`** và kéo thả:

| Ô Inspector | Kéo vào |
| :--- | :--- |
| `Target Player Id` | `0` Bạn · `1` Bot Trái · `2` Bot Trên · `3` Bot Phải |
| `Name Text` | `NameText` |
| `Coins Text` | `CoinText` |
| `Relic Text` | **để trống** — tiến độ bảo vật đọc trên khay 3D |
| `Status Text` | `StatusText` nếu có dựng, không thì để trống |
| `Highlight Object` | `TurnGlow` |

> **Vì sao bỏ ô tiến độ bảo vật trên bảng góc:** khay 6 ô trên gờ 3D đã hiện đủ — ô sáng vàng kim khi có bảo vật, tối khi trống. Với FOV `30`, ô khay xa nhất vẫn đọc được ở `58px`, nên không cần lặp lại con số trên UI. Thêm vào chỉ làm bảng góc rối mà không cho biết gì mới.

---

## 5.4 — DicePanel (hiện kết quả xúc xắc)

Trước đây không có gì hiển thị số xúc xắc: bạn chỉ thấy tượng hiện lên, và khi tung trúng số đã có thì **không thấy gì cả**. Panel này hiện mọi lượt đổ — tìm bảo vật, hiệu ứng thẻ Cơ hội, và cả minigame.

Chuột phải Canvas → **UI → Image**, tên `DicePanel`.

| Thuộc tính | Giá trị |
| :--- | :--- |
| Anchor | Middle - Center |
| Pos X / Pos Y | `0` / `140` |
| Width × Height | `360 × 170` |
| Image Color | `#141922` alpha `230` |

> Vị trí `Y = 140` nằm chồng lên đúng chỗ lá bài (`+66` đến `+212`, xem bảng toạ độ ở mục 5.2). Đây là chủ ý: lúc đổ xúc xắc thì con số mới là tâm điểm, và panel chỉ bật 1.1 giây rồi tự tắt để trả lại lá bài.

Phần tử con (Anchor **Middle - Center**):

| Tên | Loại | Pos X | Pos Y | Width | Height | Font Size | Ghi chú |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `ValueBg` | UI → Image | `0` | `-6` | `104` | `104` | — | Màu bất kỳ, script sẽ tô lại |
| `DiceOwnerText` | TMP Text | `0` | `62` | `340` | `30` | `20` **Bold** | Tên người đang đổ |
| `DiceValueText` | TMP Text | `0` | `-6` | `150` | `100` | `72` **Bold** | Con số lớn — **đặt SAU `ValueBg`** trong Hierarchy để nằm trên |
| `DiceResultText` | TMP Text | `0` | `-64` | `340` | `30` | `18` | `NHAN BAO VAT #4!` |

Gắn component **`DiceResultView` lên `[Canvas_TabletopUI]`** (không phải lên `DicePanel`), rồi kéo thả:

| Ô Inspector | Kéo vào |
| :--- | :--- |
| `Panel` | `DicePanel` |
| `Pop Target` | `DicePanel` (RectTransform của chính nó) |
| `Value Background` | `ValueBg` |
| `Owner Text` | `DiceOwnerText` |
| `Value Text` | `DiceValueText` |
| `Result Text` | `DiceResultText` |
| `Hold Seconds` | `1.1` |
| `Pop Duration` | `0.18` |

4 ô màu (`New Relic Color` vàng kim / `Duplicate Color` xám / `Utility Color` xanh / `Coin Flip Color` tím) đã có giá trị mặc định hợp lý, chỉnh sau cũng được.

---

## 5.5 — CardZoomPanel (bấm vào thẻ để phóng to)

Thẻ nằm phẳng trên bàn chỉ chiếm **146 × 269px** — đủ thấy màu loại thẻ và tên, nhưng dòng mô tả hiệu ứng thì không đọc nổi. Bảng này giải quyết: bấm vào lá bài 3D → thẻ hiện to giữa màn hình; bấm ra ngoài hoặc `Esc` → trở về.

Chuột phải Canvas → **Create Empty**, tên `CardZoomPanel`, Anchor **Stretch toàn màn hình** (Left/Right/Top/Bottom = `0`).

**a) `ZoomDimmer`** — **UI → Button** (không phải Image thường), Anchor Stretch toàn bộ `CardZoomPanel`:

| Thuộc tính | Giá trị |
| :--- | :--- |
| Image Color | đen, alpha `190` |
| Transition | `None` |

Đây vừa là lớp mờ nền, vừa là vùng "bấm ra ngoài để đóng". **Phải là con đầu tiên** trong `CardZoomPanel` để nó nằm sau lá bài.

**Thứ tự con của `CardZoomPanel`** (thứ tự trong Hierarchy quyết định cái nào vẽ đè lên cái nào):

```text
CardZoomPanel
├── ZoomDimmer      (Button — nền mờ + bấm ra ngoài để đóng)
├── ZoomCard        (thẻ vẽ bằng chữ — lớp DỰ PHÒNG, thường bị tắt)
├── ZoomCardFace    (Image — ảnh thẻ phóng to)   ⭐ thêm
└── ZoomHint        (TMP — "Bấm ra ngoài để đóng")
```

**b) `ZoomCardFace`** ⭐ — UI → Image, Anchor **Middle - Center**, Pivot `(0.5, 0.5)`, Pos `(0, 0)`, Width × Height **`540 × 900`**, **tắt `Preserve Aspect`**.

Đây là ô hiện ảnh thẻ. `540 × 900` đúng tỉ lệ `0.6` của bộ ảnh `1620×2700`, và chừa `90px` trên/dưới trên canvas `1080`.

> Thẻ Minigame: script xoay ô này `-90°` và nó chiếm `900 × 540` trên màn hình — vẫn thừa chỗ trong khung `1920`. **Pivot phải là `(0.5, 0.5)`**, lệch pivot là thẻ xoay văng ra khỏi giữa màn hình.

**c) `ZoomCard`** — UI → Image, Anchor **Middle - Center**, Pos `(0, 0)`, Width × Height **`540 × 900`**, màu `#FDFAF2`, bo góc nếu có sprite.

Đây là **lớp dự phòng** cho thẻ chưa có ảnh (hiện chỉ còn `MINI_07`). Thẻ nào có ảnh thì script tự `SetActive(false)` cả cụm này. Vẫn nên dựng — không có nó thì `MINI_07` phóng to ra một ô trống.

Phần tử con của `ZoomCard`:

| Tên | Loại | Anchor | Pos X | Pos Y | Width | Height | Font | Ghi chú |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `ZoomHeaderBg` | UI → Image | Top - Stretch | `0` | `-66` | — (Left/Right = 0) | `132` | — | Script tự tô theo màu loại thẻ |
| `ZoomCardType` | TMP Text | Middle - Center | `0` | `384` | `480` | `60` | `44` **Bold** | Center, chữ đen |
| `ZoomCardName` | TMP Text | Middle - Center | `0` | `268` | `480` | `70` | `52` **Bold** | Center |
| `ZoomCardDesc` | TMP Text | Middle - Center | `0` | `118` | `460` | `220` | `32` | Center, bật **Wrapping** |
| `ZoomPriceBg` | UI → Image | Middle - Center | `0` | `-290` | `380` | `74` | — | Màu `#FBEFD2` |
| `ZoomCardPrice` | TMP Text | Middle - Center | `0` | `-290` | `360` | `60` | `36` **Bold** | Center, màu `#9A6B18` |

> Các số `Pos Y` trên đã tính lại theo chiều cao mới `900` (trước là `744`).

**`ZoomHint`** — TMP Text, nhưng là con **trực tiếp của `CardZoomPanel`**, không phải của `ZoomCard`: Anchor **Bottom - Center**, Pos `(0, 52)`, `520 × 40`, font `24`, Center, màu `#D8CDB4`, nội dung `Bấm ra ngoài để đóng`.

> Phải nằm ngoài `ZoomCard` vì cụm đó bị tắt khi thẻ có ảnh — để bên trong là dòng gợi ý biến mất với gần như mọi lá bài.

**d) `ZoomMysteryBack`** — UI → Image, con của `ZoomCard`, Anchor **Stretch toàn bộ `ZoomCard`**, màu tím `#3D1B5B`. Bên trong đặt một TMP Text `[ ? ]` + `THE HUYEN BI`, font `60` **Bold**, Center.

> Che kín thẻ khi người chơi bấm vào **Thẻ Huyền Bí chưa đấu giá xong**. Không có nó thì bấm một cái là đọc được luôn nội dung — hỏng cơ chế đấu giá mù.
>
> Giờ đã có `BACK_Mystery.png` nên lớp này **chỉ còn là dự phòng** — bình thường script hiện thẳng ảnh mặt sau vào `ZoomCardFace` và bỏ qua nó. Dựng cũng được, bỏ cũng được; cơ chế đấu giá mù vẫn an toàn vì `ApplySpriteFace` chỉ nhận `cardFace` khi thẻ đã lật ngửa.

### Kéo thả `CardZoomView`

Gắn component **`CardZoomView` lên `[Canvas_TabletopUI]`** (không phải lên `CardZoomPanel`), rồi:

| Ô Inspector | Kéo vào / Giá trị |
| :--- | :--- |
| `Panel` | `CardZoomPanel` |
| `Dismiss Button` | `ZoomDimmer` |
| `Card Face Image` | ⭐ `ZoomCardFace` |
| `Back Mystery Sprite` | ⭐ `Assets/Sprites/Cards/BACK_Mystery` |
| `Portrait Size` | ⭐ `540 × 900` |
| `Text Card Root` | ⭐ `ZoomCard` |
| `Header Background` | `ZoomHeaderBg` |
| `Card Type Text` | `ZoomCardType` |
| `Card Name Text` | `ZoomCardName` |
| `Card Desc Text` | `ZoomCardDesc` |
| `Card Price Text` | `ZoomCardPrice` |
| `Mystery Back` | `ZoomMysteryBack` |
| `Raycast Camera` | để trống (tự dùng `Camera.main`) |
| `Max Ray Distance` | `100` |
| `Auto Peek Seconds` | `0` = tắt · `1.5` = thẻ tự phóng to 1.5 giây mỗi lượt rồi tự thu về |
| `Close On Escape` | ✅ bật |

> **`Auto Peek Seconds`** đáng cân nhắc: mỗi lượt đều phải bấm để đọc thẻ thì khá mỏi tay. Đặt `1.5` là thẻ tự mở ra cho bạn đọc rồi tự đóng, mà vẫn bấm lại được bất cứ lúc nào. Thẻ Huyền Bí không bao giờ auto-peek.

> Script không cần gắn gì lên lá bài 3D — nó tự raycast từ camera và so với `Card3DView.CardRootTransform`. Chỉ cần `Card` (Cube) còn `BoxCollider` (xem Phần 0.7).

---

## 5.6 — TargetPanel (người chơi tự chọn mục tiêu)

Trước đây game **tự chọn hộ bạn** đối thủ cho 7 thẻ: Cảnh sát đây, Mãi là bạn "tốt", Phá két, Cướp kho bạc, Hủy giao dịch, Đóng băng tài khoản, Gán nợ — cộng với "Máy gắp bảo vật" thì luôn lấy bảo vật số nhỏ nhất. Panel này trả quyền chọn lại cho bạn. Bot vẫn tự chọn như cũ.

Chuột phải Canvas → **Create Empty**, tên `TargetPanel`, Anchor **Stretch toàn màn hình** (Left/Right/Top/Bottom = `0`).

Phần tử con:

**a) `Dimmer`** — UI → Image, Anchor Stretch toàn bộ `TargetPanel`, màu đen alpha `165`. Đây là lớp mờ nền, đồng thời chặn click ra ngoài.

**b) `TargetPrompt`** — TMP Text:

| Anchor | Pos X | Pos Y | Width | Height | Font Size | Alignment |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| Middle - Center | `0` | `140` | `900` | `110` | `32` | Center |

**c) `OptionRow`** — Create Empty, Anchor **Middle - Center**, Pos `(0, -30)`, Width × Height `960 × 160`.

Gắn vào `OptionRow` component **Horizontal Layout Group**:

| Thuộc tính | Giá trị |
| :--- | :--- |
| Spacing | `16` |
| Child Alignment | `Middle Center` |
| Child Control Size | Width ❌ · Height ❌ |
| Child Force Expand | Width ❌ · Height ❌ |

> Dùng Layout Group thay vì đặt tay 6 vị trí là có lý do: khi chỉ cần hiện 3 nút (3 đối thủ) thay vì 6 nút (6 bảo vật), Layout Group **tự căn giữa lại** giúp bạn.

**d) 6 nút.** Bên trong `OptionRow` tạo **UI → Button - TextMeshPro**, tên `Option_1`, Width × Height `140 × 150`, Image color `#2E3646`. Đổi tên Text con thành `Option_1_Label` (font size `20`, Alignment Center, bật Wrapping).

Duplicate thành `Option_2` … `Option_6` (nhớ đổi tên cả Text con tương ứng).

Gắn component **`TargetSelectionUI` lên `[Canvas_TabletopUI]`** (không phải lên `TargetPanel`), rồi kéo thả:

| Ô Inspector | Kéo vào |
| :--- | :--- |
| `Panel` | `TargetPanel` |
| `Prompt Text` | `TargetPrompt` |
| `Option Buttons` — Size `6` | Element 0→5: `Option_1` … `Option_6` |
| `Option Labels` — Size `6` | Element 0→5: `Option_1_Label` … `Option_6_Label` |
| `Timeout Seconds` | `0` = chờ bạn bấm vô hạn. Đặt `> 0` nếu muốn tự chọn sau N giây |

> Nếu bạn **không** làm panel này, game vẫn chạy bình thường — `CardResolver` phát hiện chưa có `TargetSelectionUI` và tự động chọn mục tiêu như trước.

---

## 5.7 — VictoryPanel

Chuột phải Canvas → **UI → Image**, tên `VictoryPanel`, Anchor **Stretch toàn màn hình**, màu đen alpha `220`.

| Tên | Loại | Anchor | Pos X | Pos Y | Width | Height | Font Size |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| `WinnerText` | TMP Text | Middle - Center | `0` | `60` | `1200` | `300` | `52` **Bold**, Center |
| `RestartBtn` | Button - TMP | Middle - Center | `0` | `-160` | `320` | `80` | `28` |

Đổi tên Text con của nút thành `RestartBtnText`, nội dung `CHOI LAI`.

---

## 5.8 — Bảng kéo thả tổng hợp cho `TabletopUIManager`

Chọn `[Canvas_TabletopUI]`, kéo thả vào component `TabletopUIManager`:

| Nhóm | Ô Inspector | Kéo vào |
| :--- | :--- | :--- |
| **Top Header HUD** | `Round Text` | để trống (hoặc chữ nhỏ ở góc, xem 5.1) |
| | `Turn Status Text` | **để trống** — lượt chơi báo bằng nhân vật sáng lên |
| | `Event Announcement Text` | `EventAnnouncementText` |
| **Card Center Area** | `Card Panel` | ⚠️ **Để trống toàn bộ 7 ô nhóm này** |
| | `Card Name/Type/Desc/Price Text` | *(trống)* |
| | `Card Header Background` | *(trống)* |
| | `Mystery Card Back` | *(trống)* |
| **Auction Controls** | `Auction Panel` | `AuctionBar` |
| | `Current Bid Text` | `CurrentBidText` |
| | `Highest Bidder Text` | `HighestBidderText` |
| | `Current Turn Bidder Text` | `CurBidderTurnText` |
| | `Bid Button` | `BidButton` |
| | `Pass Button` | `PassButton` |
| | `Bid Button Text` | `BidButtonText` |
| | `Pass Button Text` | `PassButtonText` |
| **Player Display Slots** | `Player Slots` — Size `4` | Element 0: `HUD_Bottom`<br>Element 1: `HUD_Left`<br>Element 2: `HUD_Top`<br>Element 3: `HUD_Right` |
| **Victory Screen** | `Victory Panel` | `VictoryPanel` |
| | `Winner Text` | `WinnerText` |
| | `Restart Button` | `RestartBtn` |

> ⚠️ **Vì sao phải để trống nhóm Card Center Area:** thẻ bài giờ do `Card3DView` lo (lá bài 3D bay ra giữa sân rồi lật 180°). Nếu bạn kéo `CardRoot` vào ô `Card Panel`, thì mỗi lần thẻ bị bỏ đi `TabletopUIManager` sẽ gọi `SetActive(false)` lên `CardRoot` và **đá nhau** với hiệu ứng bay ra của `Card3DView`. Để trống thì `TabletopUIManager` bỏ qua hoàn toàn nhóm này.
>
> **Thứ tự Player Slots rất quan trọng:** Element 0 phải là `HUD_Bottom` vì `playerSlots[0]` được bind với player id 0 (Capy Cam — bạn).

---

## 5.9 — Checklist kiểm tra sau khi làm xong

Bấm **Play** và soát theo thứ tự:

1. ☐ `EventSystem` có trong Hierarchy (Unity tự thêm khi bạn tạo UI đầu tiên). Không có nó thì **mọi nút đều bấm không được**.
2. ☐ **Không còn thanh HUD trên đỉnh.** Bốn bảng nằm đúng 4 góc màn hình, mỗi bảng một màu, hiện avatar + tên + xu. Kéo co cửa sổ Game cho méo tỉ lệ — bốn bảng phải **dính chặt vào góc**, không trôi.
3. ☐ Tới lượt ai thì **mô hình capybara và bảng góc của người đó cùng sáng lên**; lượt chuyển đi thì tối lại. Thử cả lượt rút bài lẫn lượt đặt giá.
4. ☐ **Khay 6 ô thẳng hàng trên cả 4 gờ**, không hở khỏi gờ, không cắm vào mặt sân. Ô đã có bảo vật sáng vàng kim, ô trống tối. Đếm được ô của bot đối diện mà không phải nheo mắt — nếu không thì kiểm tra FOV có đúng `30` chưa.
5. ☐ Màu của mỗi người **trùng nhau ở cả ba chỗ**: viền gờ, vòng dưới chân capybara, và bảng góc.
6. ☐ Lá bài 3D bay từ chồng bài ra giữa sân và lật 180°.
7. ☐ **Ảnh thẻ hiện đúng, không bị bè ngang.** So mặt capy trên bàn với file gốc trong `Assets/Sprites/Cards/` — méo là do quên sửa `Card` thành `Scale (1.92, 0.04, 3.2)`.
8. ☐ **Thẻ Minigame lật ngửa xong thì tự quay ngang** và chữ đọc xuôi. Chữ ngược đầu → đổi `Minigame Yaw Degrees` thành `-90`.
9. ☐ Thẻ úp mặt hiện `BACK_Normal`; **Thẻ Huyền Bí úp mặt hiện `BACK_Mystery`** (có dấu `?`).
10. ☐ Hàng nút hiện ở **giữa dưới, cân đối**, nằm gọn trong dải `196px` dưới mép sân và **không đè lên hai bảng góc dưới**. 2 nút **Bid / Pass sáng lên khi tới lượt bạn** và mờ đi khi đang chờ bot.
11. ☐ Bấm Bid vài lần, thắng 1 thẻ Bảo vật → `DicePanel` bật lên hiện số, tượng Capybara nhún nảy lên bệ tương ứng.
12. ☐ Tung trúng số đã có → `DicePanel` hiện `Da co Bao Vat #X - hut roi!` màu xám.
13. ☐ Thắng 1 thẻ Cơ hội cần mục tiêu (vd *Cảnh sát đây*) → `TargetPanel` bật, hiện 3 nút đối thủ kèm số bảo vật và số xu.
14. ☐ Thắng thẻ *Máy gắp bảo vật* → `TargetPanel` hiện các bảo vật bạn còn thiếu để chọn.
15. ☐ Thu đủ 6 bảo vật → `VictoryPanel` hiện, bấm `CHOI LAI` bắt đầu ván mới.
16. ☐ Rê chuột lên lá bài → thẻ **nhấc lên và to nhẹ**. Bấm vào → `CardZoomPanel` hiện thẻ to. Bấm ra ngoài hoặc `Esc` → đóng.
17. ☐ Bấm vào **Thẻ Huyền Bí** lúc đang đấu giá → chỉ hiện mặt lưng `[?]`, **không lộ nội dung**.
18. ☐ Đặt `Bid Timeout Seconds = 12` → tới lượt bạn thì badge đếm ngược hiện ra, dưới 3 giây đổi đỏ và nhịp đập, để hết giờ thì tự Bỏ cuộc. Trong lượt bot badge phải **ẩn**.

### Nếu có trục trặc

| Triệu chứng | Nguyên nhân thường gặp |
| :--- | :--- |
| Bấm nút không ăn | Thiếu `EventSystem`, hoặc có Image nào đó phủ lên trên còn bật `Raycast Target` |
| Bảng góc trôi khi co kéo cửa sổ Game | Anchor chưa đặt đúng góc, hoặc Pivot chưa khớp góc đó (xem bảng ở mục 5.1) |
| Bảng góc bám theo nhân vật | Lỡ gắn `PlayerHudFollow` lên bảng — gỡ component đó ra, bảng góc neo cố định vào Canvas |
| Khay bảo vật hở khỏi gờ hoặc cắm vào mặt sân | `Cell_N` sai `Local Position Y` — phải là `0.56`, và Empty cha phải giữ `Scale (1,1,1)` |
| 2 nút Bid/Pass dính sát nhau hoặc lệch | `ButtonRow` thiếu Horizontal Layout Group, hoặc bật nhầm `Child Control Size` / `Child Force Expand` |
| `DicePanel` / `TargetPanel` / `CardZoomPanel` không bao giờ hiện | Script đang nằm trên chính panel đó thay vì trên `[Canvas_TabletopUI]` (xem quy tắc 1 ở mục 5.0) |
| Bấm vào thẻ không phóng to | `Card` (Cube) mất `BoxCollider`, hoặc bật nhầm `Is Trigger`, hoặc `Main Camera` chưa gắn tag `MainCamera` |
| Badge đếm ngược không bao giờ hiện | `Bid Timeout Seconds` trên `AuctionManager` vẫn là `0` (mặc định tắt) |
| Game đứng im giữa phiên đấu giá | Chưa kéo `BidButton`/`PassButton` vào `TabletopUIManager` |
| Chữ tiếng Việt mất dấu | Font asset TMP chưa có bảng mã tiếng Việt — vào `Window → TextMeshPro → Font Asset Creator`, chọn font hệ thống (Segoe UI/Arial), Character Set `Unicode Range (Hex)` thêm dải `0020-024F,1EA0-1EF9` |

---

---

## PHẦN 6: Di chuyển nhân vật *(chưa làm — sau Phần 5)*

**Phạm vi đã chốt: di chuyển thuần trang trí.** Cơ chế đấu giá không quan tâm nhân vật đứng đâu. Mục đích là để sân có sự sống, để emote có chỗ diễn, và để người chơi nhìn thấy mô hình của mình.

Vì vậy **chưa cần NavMesh** — sân phẳng hình vuông, không vật cản, chỉ cần kẹp toạ độ:

```text
X ∈ [-4.5, 4.5]   Z ∈ [-4.5, 4.5]
```

Dự kiến cần:

| Việc | Ghi chú |
| :--- | :--- |
| `CapyMover.cs` | Bấm chuột xuống sân → raycast mặt phẳng `y=0` → đi tới. Kẹp trong vùng trên. Khoảng 150 dòng |
| `BotWander.cs` | 3 bot tự chọn điểm ngẫu nhiên trong vùng, dừng vài giây rồi đi tiếp |
| Animation | Đứng yên / đi / mừng. Emote là thứ bán được tiền ngang skin |
| Quay mặt | Nhân vật xoay theo hướng đi; lúc đứng yên thì quay về phía lá bài giữa sân |

Chưa viết dòng nào — làm sau khi Phần 5 xong và chơi thử được một ván.

---

## Phụ lục: những gì đã đổi trong code ngày 21/09/2026

| File | Thay đổi |
| :--- | :--- |
| `PlayerController.cs` | Thêm `PayOrDrain()` (trừ xu, thiếu thì vét sạch, trả về số thực lấy được) và `SetIncomeFrozen()` (bắn event để HUD cập nhật badge) |
| `CardResolver.cs` | Sửa lỗi "Chợ đen" làm mất thẻ khỏi bộ bài · sửa "Gán nợ"/"Mãi là bạn tốt" tạo xu từ hư không · thêm chọn mục tiêu cho 7 thẻ + 2 thẻ chọn bảo vật |
| `DiceManager.cs` | Thêm `RollD6For()` + event `OnUtilityDiceRolled` để mọi lượt đổ đều hiển thị được |
| `CoinFlipManager.cs` | Thêm `FlipCoinFor()` để tung xu cũng bắn event |
| `MinigameManager.cs` | 7 minigame chuyển sang dùng `RollD6For`/`FlipCoinFor` nên giờ đều hiện kết quả |
| `GameManager.cs` | Thêm `SetPhase()` để `GamePhase.TargetSelection` được dùng thật |
| **`UI/DiceResultView.cs`** | 🆕 Bảng hiện kết quả xúc xắc / tung xu |
| **`UI/TargetSelectionUI.cs`** | 🆕 Bảng cho người chơi chọn đối thủ / chọn bảo vật |
| **`UI/PlayerHudFollow.cs`** | 🆕 Giữ HUD bám đúng nhân vật 3D ở mọi tỉ lệ màn hình |

## Phụ lục 2: những gì đã đổi ngày 22/09/2026 (theo mockup bản B)

| File | Thay đổi |
| :--- | :--- |
| `Card3DView.cs` | Thẻ **nằm phẳng** trên bàn (`normalCenterRotation` mặc định `(0,0,0)`) · sửa lật thẻ sang **trục X** thay vì trục Y · thêm hiệu ứng **hover** (nhấc lên + phóng nhẹ) · mở `IsFaceUp`, `IsInteractable`, `CardRootTransform` cho script khác dùng |
| `AuctionManager.cs` | Thêm **đồng hồ đếm ngược** mỗi lượt đặt giá (`bidTimeoutSeconds`, mặc định `0` = tắt) · hết giờ tự động Bỏ cuộc · event `OnBidTimerTick` / `OnBidTimerStopped` · chỉ đếm giờ cho người chơi thật |
| **`UI/CardZoomView.cs`** | 🆕 Bấm vào thẻ 3D → phóng to; bấm ra ngoài / `Esc` → đóng. Chặn lộ nội dung Thẻ Huyền Bí. Có `Auto Peek Seconds` tuỳ chọn |
| **`UI/BidTimerView.cs`** | 🆕 Huy hiệu tròn hiện số giây còn lại, đổi đỏ + nhịp đập khi dưới 3 giây |
| `Player3DStation.cs` | Khay cong 6 ô: `relicCells` + `SetCellState` — ô sáng vàng kim khi có bảo vật, tối khi trống · **hiệu ứng sáng khi tới lượt**: mô hình + khay của người đang tới lượt pha màu vàng ấm và thở nhẹ, tự bắt cả lượt rút bài (`TurnManager.OnTurnStarted`) lẫn lượt đặt giá (`AuctionManager.OnNextBidderTurn`) |

---

## Phụ lục 3: bộ ảnh thẻ bài — 22/09/2026

### Đã làm

| Việc | Chi tiết |
| :--- | :--- |
| **Import 36 ảnh** | Chép từ `C:\Boardgame\Coinpybara\Coinpybara` vào `Assets/Sprites/Cards/`, đổi tên theo đúng `cardId`. Bản gốc giữ nguyên. Bảng tra ở **Phần 0.8** |
| `CardData.cs` | Thêm `public Sprite cardFace` — ảnh mặt trước của từng thẻ |
| `Card3DView.cs` | Thêm `cardFaceImage` / `cardBackImage` + 2 sprite mặt sau (`BACK_Normal`, `BACK_Mystery`) · **thẻ Minigame tự xoay ngang** sau khi lật (`minigameYawDegrees`, `minigameYawDuration`) · thẻ chưa có ảnh vẫn vẽ bằng chữ như cũ |
| `UI/CardZoomView.cs` | Phóng to bằng **ảnh thẻ** thay vì dựng lại bằng chữ · thẻ Minigame hiện nằm ngang · Thẻ Huyền Bí chưa lật thì hiện `BACK_Mystery` · thêm `textCardRoot` để tắt hẳn cụm chữ dự phòng |
| Tỉ lệ lá bài | `Card` `2.2 → 1.92` chiều rộng; Canvas `440×640 → 384×640` (**Phần 0.9** + **Phần 3**) |

Biên dịch sạch sau khi sửa (`EXITCODE=0`, chỉ còn cảnh báo `CS0649`/`CS0169` có sẵn của TextMesh Pro).

### Để đó làm sau

- **Thiếu ảnh `MINI_07` "Ranh giới định mệnh"** — bộ ảnh khuyết đúng 1 tấm (số 31, 32 cũng khuyết). Cần vẽ thêm 1 ảnh minigame nằm ngang. Tạm thời thẻ này tự rơi về kiểu vẽ bằng chữ, **không crash, không trống thẻ**.
- **3 thẻ lệch giá khởi điểm** giữa ảnh và code — con số trong vòng tròn góc phải điều khiển giá sàn đấu giá, không chỉ là chữ trang trí:

  | Thẻ | Ảnh ghi | `CardDatabase` |
  | :--- | :---: | :---: |
  | `OPP_09` Hủy giao dịch | `2` | `3` |
  | `OPP_10` Đóng băng tài khoản | `2` | `1` |
  | `OPP_12` Đầu tư | `1` | `2` |

  33 thẻ còn lại khớp giá. Người dùng sẽ tự rà lại.

- **Mô tả hiệu ứng trên ảnh lệch với code ở một số thẻ** — ví dụ `MYS_08` Mưa tiền: ảnh ghi *"cộng xu đến mức tối đa"*, code là `GainCoinsFromBank param1: 10`. Đây là khác biệt **luật chơi**, không phải lỗi chính tả. Chưa rà hết 35 thẻ.
- Chưa có **script Editor tự gán 36 sprite** vào `CardData` theo `cardId` (hiện `CardDatabase` tạo `CardData` bằng `ScriptableObject.CreateInstance` lúc chạy, nên phải nạp sprite bằng `Resources.Load` hoặc đổi sang asset `.asset` có sẵn).

### Lỗi đã mắc — để không lặp lại

| Lỗi | Nguyên nhân | Cách tránh |
| :--- | :--- | :--- |
| **Hỏng toàn bộ dấu tiếng Việt của `walkthrough.md`** | Dùng `perl -0pi -e` chèn đoạn văn đọc từ file qua `<:encoding(UTF-8)`. Perl trộn chuỗi ký tự rộng với nội dung cũ vốn là **byte**, rồi encode lại tất cả sang UTF-8 lần nữa → **double-encode** cả file. Dấu hiệu: cảnh báo `Wide character in print`, mojibake `Ã¢`, ký tự `NEL U+0085` | Sửa file tiếng Việt bằng **Edit/Write tool**, hoặc PowerShell `[IO.File]::ReadAllBytes` / `WriteAllBytes` với `UTF8Encoding($false)`. **Không dùng `perl -pi` cho file UTF-8.** Đã cứu được bằng cách đọc UTF-8 rồi ghi lại qua `Encoding.GetEncoding(28591)` để bóc lớp encode thừa |
| Đặt `AuctionPanel` ở góc phải dưới | Lo thừa chuyện che mất bệ bảo vật, trong khi dưới mép bàn còn trống `254px` | Chiếu toạ độ ra màn hình trước rồi mới quyết layout, đừng đoán |
| Khay bảo vật vẽ thành thanh thẳng | Mặt bàn là **elip `13×9.5`** chứ không phải hình tròn — cạnh dài và cạnh ngắn cong khác nhau | Cạnh dài dùng `z = 1.40 + 0.0694x²`, cạnh ngắn `z = 1.70 + 0.174x²` (Phần 0.2) |
| Lật thẻ quanh trục Y | Xoay quanh Y chỉ quay lá bài **tại chỗ**, không lật được mặt nào lên; chỉ "trông có vẻ đúng" nhờ thẻ đang nghiêng `30°` | Thẻ nằm phẳng thì lật quanh **trục X** |

### Còn tồn đọng (chưa sửa)

- `GameManager.StartNewMatch()` không destroy 4 `PlayerController` cũ → restart nhiều lần sẽ tích GameObject thừa trong Hierarchy.
- `TabletopUIManager.OnUserClickRestart()` hardcode `StartNewMatch(4)`, bỏ qua field `playerCount`.
- `GameManager.Start()` chạy `StartNewMatch` ngay trong `Start()` → `TabletopUIManager` có thể lỡ event `OnRoundStarted` đầu tiên, khiến chữ `VONG 1` không hiện cho tới vòng 2.
- `EventAnnouncementText` chỉ 1 dòng và bị ghi đè liên tục — trong minigame 4 người, 4 thông báo bắn cách nhau 0.6s nên chỉ đọc kịp dòng cuối.
- Chưa hiển thị số lá còn lại trong bộ bài (`DeckManager.DrawPileCount` đã có sẵn).
- `PlayerController.SendToJail(int rounds)` bỏ qua tham số `rounds`, luôn phạt đúng 1 vòng.

## Phụ lục 4: đổi hướng sang sân đấu — 23/09/2026

### Vì sao đổi

Bản B (bàn elip, camera `33°`) có ba vấn đề cùng một gốc: **capybara của người chơi nằm ở giữa dưới, quay lưng về phía camera**.

| | Bản B | Sân đấu |
| :--- | ---: | ---: |
| Capy của bạn | `339px` — **nhìn từ sau lưng, cụt chân, bị hàng nút đè lên** | `125px` — nhìn từ trên-chếch |
| Capy bot xa nhất | `149px` | `132px` |
| Chênh to–nhỏ giữa 4 người | `2,3×` | **`1,06×`** |
| Ô bảo vật — khay xa nhất | `~14px` | **`58px`** |
| Công thức khay cong | 2 bảng parabol | **không cần — gờ thẳng** |

Mục tiêu ban đầu là **bán được mô hình nhân vật**, mà bản B lại cho người chơi nhìn đúng cái mông của mình. Sân đấu đổi lại: nhân vật nhỏ hơn nhưng **nhìn được, đi lại được, và bốn người bằng nhau**.

> Nhân vật nhỏ không cản trở việc bán đồ trang trí. Linh Thú trong Đấu trường chân lý chỉ cao khoảng `110px` mà bán rất chạy — thứ bán được là **bóng dáng, màu, và animation**, không phải số pixel. Hệ quả cho khâu vẽ: skin phải thắng bằng khối và màu, vân bề mặt nhỏ thì đổ tiền vào cũng không ai thấy.

### Những gì bị loại bỏ

- Bàn elip `13 × 9.5` và toàn bộ hình học của nó
- Hai bảng công thức khay cong (`z = 1.40 + 0.0694x²` và `z = 1.70 + 0.174x²`)
- Camera bản B `(0, 4.3, -9.0)` rot `33` FOV `55`
- Kế hoạch dời capy tiền cảnh sang trái, xoay `135°`
- `PlayerHudFollow` cho 3 HUD bot — bảng góc neo theo Canvas thay thế

### Code không phải viết lại

Toàn bộ C# sống sót. `Player3DStation` không quan tâm 6 ô nằm trên khay cong hay trên gờ thẳng. `Card3DView` không quan tâm lá bài nằm trên bàn hay trên đất. `CardZoomView`, `AuctionManager`, `DiceResultView`, `TargetSelectionUI`, `BidTimerView` — không đụng gì. **Chỉ scene đổi.**

### Còn treo

- **Lề `394px` hai bên** dùng làm gì — hoạt ảnh sân đấu hay UI khác, quyết sau
- **Thiếu ảnh `MINI_07`**
- **3 thẻ lệch giá khởi điểm** giữa ảnh và code (`OPP_09`, `OPP_10`, `OPP_12`) — người dùng tự rà
- Mô tả hiệu ứng trên ảnh lệch với code ở một số thẻ, chưa rà hết 35 thẻ

### Công cụ

Bố cục chỉnh trực tiếp được — kéo nhân vật, chỉnh sân và camera, xuất thẳng số Unity:
<https://claude.ai/artifact/9LAZQxNZWt9myfZaMqrkrY>

Bộ giá trị đã chốt là **mặc định** của công cụ, nên nút "Về mặc định" luôn quay lại đúng cấu hình trong tài liệu này.


---

## Phụ lục 5: sửa nhịp trình bày và thẻ Chợ đen — 23/09/2026

### Viền sáng khi tới lượt

Trước đây tới lượt ai thì **sáng đúng một ô trên khay** người đó, trông rất kỳ. Hai lỗi chồng lên nhau:

1. `ArenaBuilder` chỉ nối Renderer của `Cell_1` vào ô `Tray Renderer`, nên "khay sáng lên" thành một ô sáng. Nay `Player3DStation` có thêm danh sách **`Tray Renderers`** và trình dựng nhét cả 6 đế vào.
2. `PlayerSlotUI` **không hề có** hiệu ứng tới lượt — `slotBackground` chỉ để đổi màu theo tù/buff, nên `TurnGlow` nối vào đó bị màu trạng thái sơn đè mỗi lần refresh. Nay có ô riêng **`turnHighlight`**, và `PlayerSlotUI` tự bắt `OnTurnStarted` / `OnNextBidderTurn` giống hệt `Player3DStation` — hai chỗ luôn sáng cùng nhau.

### Mọi lượt tung đều phải bấm nút

`DiceRollPrompt.WaitFor` có null-check: không thấy bảng trong scene thì trả về ngay và tung luôn. Đó là lý do một số thẻ "tự tung". Nay **không còn chỗ nào gọi thẳng** `RollD6For` / `FlipCoinFor`:

- `CardResolver` có `PromptRoll` / `PromptFlip`; 5 thẻ còn sót (Liều ăn nhiều, Phá két, Cướp kho bạc, Công tắc tự hủy, Vận mệnh) đã đi qua đó
- `MinigameManager` cũng vậy — cả 7 minigame

> Chạy lại **Coinpybara ▸ Dựng Canvas UI** thì `RollPromptPanel` mới có trong scene. Không có nó thì game vẫn chạy, chỉ là tung tự động.

### Chợ đen: hỏi trước khi mua

Thẻ ghi *"chỉ bạn được quyền mua"* — là một cái **quyền**, không phải nghĩa vụ. Code cũ tự trừ tiền rồi kích hoạt luôn, nên bốc trúng *Nghỉ dưỡng* hay *Công tắc tự hủy* là người thắng lãnh đủ mà không được nói một câu.

Nay có **`CardOfferPrompt`** (`CardOfferPanel` trên Canvas): hiện ảnh lá bài được chào, giá sàn, số xu đang có, hai nút **MUA / BỎ QUA** và đếm ngược 12 giây. **Hết giờ = bỏ qua** — không bao giờ tự tiêu tiền của người chơi. Bot cân nhắc theo cùng khẩu vị với lúc đấu giá: thẻ Bảo vật thì vét túi, thẻ khác chỉ chi tới nửa số xu và vẫn có lúc bỏ qua.

### Rút bài im lặng

Chợ đen bốc thêm một lá, mà `DrawCard()` bắn `OnCardDrawn` — lá phụ **giật chỗ** của thẻ Chợ đen đang nằm giữa sân. Người chơi thấy đúng cái mà họ mô tả: *"đang giải thẻ này thì tự nhiên hiện thẻ khác"*.

`DeckManager` nay có `DrawCard(bool announce)` và `Discard(CardData, bool announce)`. Chợ đen dùng bản im lặng; lá phụ được trình bày riêng trong bảng chào mua, không đụng vào lá bài giữa sân.

### Còn treo sau đợt này

- `SendToJail(int rounds)` bỏ qua tham số — luôn giam đúng 1 vòng
- Chưa rà hết "một vài lỗi khá rối và kì cục" người dùng còn thấy

---

## Phụ lục 6: nhịp lộ kết quả, tiêu điểm và bảng tin — 23/09/2026

### Xúc xắc dừng rồi mới được lộ kết quả

`RollDiceForRelicRoutine` cộng bảo vật **ngay lúc tung**, rồi mới chờ `diceShowSeconds`. Hệ quả: tượng nhô lên và bảng kết quả hô "NHẬN BẢO VẬT #3" đúng lúc cục xúc xắc **vừa bắt đầu lăn**. Cả hoạt ảnh xúc xắc thành thừa.

Tách làm hai mốc:

| Sự kiện | Lúc nào | Ai nghe |
|---|---|---|
| `OnDiceRollStarted(player, value)` | xúc xắc bắt đầu lăn | `Dice3DView` |
| `OnSingleDiceResult(player, value, isNew)` | xúc xắc đã dừng, bảo vật đã cộng | `DiceResultView`, `Player3DStation`, bảng tin |

`afterRevealDelay` (0.9s) giữ kết quả lại trước khi mời lượt tung tiếp.

### Ô khay loé đúng con số vừa tung

`Player3DStation.FlashCell` nhấp nháy ô ứng với số vừa tung — vàng nếu trúng bảo vật mới, **đỏ nếu hụt**. Trước đây tung hụt thì không có gì xảy ra cả, người chơi không biết mình vừa trượt ô nào, vì `OnRelicChanged` chỉ bắn khi trúng.

### `TurnSpotlight` — lượt đi ≠ tiêu điểm

A rút bài, B thắng đấu giá và ngồi tung xúc xắc. `PlayerSlotUI` và `Player3DStation` chỉ nghe `OnTurnStarted` / `OnNextBidderTurn`, nên suốt chuỗi tung của B màn hình vẫn sáng ở A — **sai người**.

`Coinpybara.Core.TurnSpotlight` là một chồng (stack) id, vì các khoảnh khắc lồng nhau được: giải thẻ của B, trong đó minigame bắt C tung. Đẩy vào lúc bắt đầu, lấy ra trong `finally` để coroutine chết giữa chừng không kẹt đèn.

Đẩy/lấy ở: `CardResolver.ResolveWithSpotlight` + `PromptRoll`/`PromptFlip`, `MinigameManager.PromptRoll`/`PromptFlip`, `DiceManager.RollDiceForRelicRoutine`, `CardOfferPrompt.Run`.

### Thẻ mua xong bay về phía người mua

`DiscardRoutine` trước đây bay `+up*1.5 +forward*2` rồi tan — không trả lời được "thẻ về tay ai". Nay `Card3DView` nhớ `buyerId` từ `OnAuctionEnded`, tra `Player3DStation.Find(id).HomeAnchor` và bay theo vòng cung về đó kèm xoay 360°. Không ai mua (đấu giá huỷ, minigame) thì mới dùng kiểu bay lên cũ.

### Bảng tin thay cho một dòng chữ bị ghi đè

`ShowAnnouncement` cũ **gán thẳng** vào ô chữ. Hai sự kiện trong cùng một frame thì chỉ cái sau được thấy — mà giải một lá bài thường bắn ra bốn năm dòng liền nhau. Dòng cũ cũng nằm lại vĩnh viễn tới lượt sau.

Đã thử hàng đợi giữ mỗi dòng 1.6s, nhưng như thế **chữ chạy chậm hơn sân đấu**: người chơi đang nhìn xúc xắc lượt sau mà chữ còn kể chuyện lượt trước. Nên làm bảng tin: 3 dòng gần nhất cùng nằm trên màn hình, dòng mới hiện ra **ngay**, dòng cũ mờ dần rồi tự rụng. Không mất dòng nào, không dòng nào bị trễ. Độ mờ dùng thẻ `<alpha=#XX>` của TMP nên vẫn chỉ cần **một** ô chữ.

### Thông báo mới thêm

`OnAuctionEnded` (ai thắng, giá bao nhiêu), `OnAuctionCancelled`, `OnPlayerPassed`, `OnSingleDiceResult` (nhận bảo vật / hụt, kèm k/6), `OnMinigameFinished`, và đầu mỗi vòng thì điểm danh ai đang ở tù / đang có buff.

### Ai ở tù thì bảng chuyển xám đen

`PlayerSlotUI` đổi nền sang xám đen, rút màu riêng khỏi avatar, làm mờ chữ, và **không bao giờ bật viền sáng tới lượt** — ở tù thì không đi lượt cũng không đấu giá.

### Lỗi còn treo

- `SendToJail(int rounds)` bỏ qua tham số — luôn giam đúng 1 vòng
- `isIncomeFrozenNextRound` **không được tiêu thụ** khi người chơi đang ở tù (`ProcessRoundStartIncome` chỉ xoá cờ trong nhánh `else if`), nên đóng băng lương kéo sang cả vòng sau — phạt hai lần
- Thiếu ảnh `MINI_07`; 3 thẻ lệch giá giữa ảnh và code (`OPP_09`, `OPP_10`, `OPP_12`)

---

## Phụ lục 7: sửa lỗi trạng thái, ô thoại lịch sử, tiếng Việt có dấu — 23/09/2026

### `SendToJail(int rounds)` giờ mới thật sự dùng tham số

Trước đây tham số bị bỏ qua hoàn toàn: thẻ ghi mấy vòng cũng chỉ giam đúng một. Nay `PlayerController` có `pendingJailRounds` (án đã tuyên, chưa ngồi) và `jailRoundsLeft` (còn phải ngồi mấy vòng). Đầu mỗi vòng: trừ một vòng đã ngồi → nhận án mới nếu có → `isCurrentlyInJail = jailRoundsLeft > 0`.

Đang có án mà bị tuyên tiếp thì lấy án **nặng hơn** chứ không cộng dồn — cộng dồn thì hai lá bài đen đủi liên tiếp là loại hẳn một người ra khỏi ván.

### Đóng băng lương không còn phạt hai lần

`isIncomeFrozenNextRound` chỉ được xoá trong nhánh `else if`, nên ai vừa bị đóng băng mà vòng đó lại đang ngồi tù thì cờ còn nguyên và trôi sang vòng sau. Nay cờ **luôn** bị tiêu thụ ở đầu vòng: đang ở tù thì vốn đã không có lương, án đóng băng coi như bị nuốt luôn.

### Ô thoại lịch sử ở lề phải

`ChatLogView` + `ChatLogPanel` (380×520, neo mép phải, nằm gọn giữa hai bảng góc phải). Dòng mới nhất nằm **dưới cùng**, kéo lên để xem lại chuyện cũ, có thanh cuộn tự ẩn.

Tự bám đáy khi có dòng mới, **trừ khi** người chơi đang kéo lên đọc — lúc đó không được giật màn hình xuống dưới chân họ. Kiểm tra vị trí phải làm **trước** khi đổi nội dung, vì sau khi thêm dòng thì chiều cao content đổi và `verticalNormalizedPosition` không còn nói lên người chơi đang đứng ở đâu nữa. Nhảy xuống đáy phải đợi `Canvas.ForceUpdateCanvases()` ở `LateUpdate`, nếu không thì nhảy theo chiều cao cũ và hụt đúng dòng vừa thêm.

Giới hạn 150 dòng — TMP có giới hạn đỉnh, để chạy tự do thì cuối ván dài là tụt khung hình.

Bảng tin trên đầu và ô thoại **cùng** nhận mọi thông báo: bảng tin để liếc, ô thoại để tra.

### Thông báo thêm đợt hai

**Tới lượt ai** — dòng quan trọng nhất của cả ván mà trước đây không hề được nói ra: `CanvasBuilder` để trống `turnStatusText` (không còn thanh HUD trên đỉnh) nên `UpdateTurnDisplay` ghi vào null, viền sáng bảng góc là manh mối duy nhất, và nhật ký thì đọc không ra ai làm gì.

Ngoài ra: mãn hạn tù, hết hạn buff, đóng băng lương lúc thi hành, hết giờ tự bỏ cuộc (tách khỏi bỏ cuộc chủ động qua `AuctionManager.LastPassWasTimeout`), xáo lại bộ bài, và mốc 5/6 bảo vật.

> Thông báo dùng **tên trơn**, không bọc `<color>`. Bảng tin mờ dần bằng thẻ `<alpha=#XX>`, mà một thẻ `<color>` lồng bên trong sẽ kéo alpha về `FF` — cả dòng nhạt đi còn mỗi cái tên sáng trưng ở giữa.

Ba sự kiện mới trên `PlayerController`: `OnJailReleased`, `OnIncomeFrozenApplied`, `OnIncomeBuffExpired`. `TabletopUIManager` gắn vào từng người chơi khi `OnPlayersSetup` bắn.

> `OnRelicChanged` không truyền người chơi kèm theo nên phải bọc qua closure. Phải **giữ lại đúng cái delegate đã đăng ký** thì ván sau mới gỡ ra được — lambda dựng lại là một object khác, trừ đi không ăn và handler cũ nằm lại vĩnh viễn.

### Toàn bộ text đã có dấu

Chuyển hết sang tiếng Việt có dấu: `CardResolver` (38 chuỗi), `MinigameManager` (21), `TabletopUIManager` (23), `PlayerSlotUI`, `DiceResultView`, `CardZoomView`, `Card3DView`. Font `Coinpybara SDF` ở chế độ Dynamic nên hiển thị dấu bình thường, không phải xuất lại atlas.

> Sửa file tiếng Việt bằng PowerShell thì đọc `ReadAllText` với `Encoding.UTF8` rồi ghi `WriteAllText` với `UTF8Encoding($false)`. Một lần trong đợt này, cú pháp `@{...} = @(@('a','b'))` trong PowerShell 5.1 làm phẳng mảng lồng nhau và nuốt mất ký tự `$` đầu chuỗi nội suy C#, đẻ ra `""Giá sàn: ..."`. Đổi chuỗi có `$"` thì dùng Edit tool cho chắc.

---

## Phụ lục 8: thẻ phóng to bung ra / thu về — 23/09/2026

`CardZoomView.Show()` / `Hide()` trước chỉ `SetActive` — thẻ hiện ra và biến mất tức thì. Nay bung ra từ 0.6× lên 1× trong 0.22s có nảy nhẹ (`EaseOutBack`), thu về trong 0.14s (nhanh hơn, vì không ai muốn ngồi chờ thẻ biến mất).

Phóng **`ZoomCardGroup`** chứ không phóng cả panel: panel còn có nút bấm-ra-ngoài phủ toàn màn hình (co lại theo là hụt vùng bấm) và dòng chữ gợi ý dưới đáy (sẽ nhảy vào giữa).

Ba chỗ phải cẩn thận:

- **`IsOpen` loại trừ lúc đang thu về**, để `AutoPeekRoutine` biết người chơi đã bấm đóng. Nhưng `Update()` thì dùng `panel.activeSelf` — để lọt xuống dưới là người chơi bấm mở lại ngay giữa cú thu, thẻ giật nảy lên.
- **Thu về bắt đầu từ ĐÚNG cỡ hiện tại**, không phải từ 1×, để bấm đóng giữa lúc đang bung ra cũng không nhảy cỡ một phát.
- **`PeekBody` giữ chốt `PresentationGate` tới khi panel tắt hẳn**, nếu không thì lá bài bay đi ngay lúc bản phóng to còn đang co lại.

`isActiveAndEnabled` sai (đang tắt object, đang thoát Play) thì tắt thẳng — thà mất hoạt ảnh còn hơn để tấm thẻ dính lại giữa màn hình.

---

## Phụ lục 9: chồng bài khoe mặt lưng lá kế tiếp — 23/09/2026

Mặt lưng của lá bài bay ra giữa sân vốn đã có ảnh (`Card3DView.backNormalSprite` / `backMysterySprite`, `ArenaBuilder` gán sẵn). Chỗ còn trống là **chồng bài rút** — vẫn là một khối trơn.

Nay `DrawDeckPile` thành hai phần:

| Phần | Là gì |
|---|---|
| `DrawDeckPile` (khối cũ) | thân chồng bài, sơn màu **mép giấy** trắng ngà |
| `DrawDeckTopFace` (mới) | một tấm `Plane` in mặt lưng của lá kế tiếp |

Kích thước đổi sang đúng tỉ lệ thẻ: `1.30 × 0.35 × 2.17` (trước là `1.9` chiều sâu, ảnh bị bè).

### Hai chi tiết kỹ thuật

**Tấm mặt trên là ANH EM của chồng bài, không phải con.** Chồng bài scale không đều (1.3 × 0.35 × 2.17); con bị xoay dưới scale không đều thì Unity làm méo hình. Làm anh em thì mỗi cái một scale sạch, không phải tính bù trừ.

**Dùng `Plane` chứ không dùng `Quad`.** Pháp tuyến của `Plane` chắc chắn hướng lên ở rotation 0, và chiều dương V chạy về `+Z` — "đầu" tấm ảnh nằm ở phía xa, đọc xuôi từ chỗ người chơi ngồi. Mesh `Plane` là 10×10 nên scale phải chia 10.

### Rò rỉ thông tin — cố ý, tắt được

Thẻ thường và Thẻ Huyền Bí có **hai mặt lưng khác nhau**, nên `DeckPileView` đọc `DeckManager.PeekNext()` và đổi texture theo lá kế tiếp. Nhìn chồng bài là biết lá sắp rút có phải Huyền Bí không.

Đó là hành vi của bài thật, nhưng cũng là rò rỉ thật: người chơi biết trước **một lượt** để mà găm tiền cho phiên đấu giá mù. Muốn bịt thì bật `alwaysShowNormalBack` trên `DrawDeckTopFace` — chồng bài sẽ luôn hiện mặt lưng thường.

---

## Phụ lục 10: hai mặt thẻ 3D nằm lọt trong lòng khối — 23/09/2026

Lá bài giữa sân luôn là một tấm màu trơn (tím). Không phải lỗi gán ảnh — **ảnh chưa bao giờ được nhìn thấy**.

Đọc `SampleScene.unity` ra hai chuyện:

```
Card       localScale (1.92, 0.04, 3.2)   localPosition (0,0,0)
FrontFace  localRotation Rx(+90)          localPosition (0,0,0)
BackFace   localRotation Rx(-90)          localPosition (0,0,0)
```

1. **Cả hai Canvas nằm ở gốc CardRoot** — tức là lọt hẳn vào giữa lòng khối thẻ dày 0.04. Mặt trên của khối (y = +0.02) nằm gần camera hơn nên che sạch cả hai. Cái nhìn thấy suốt từ trước tới nay chỉ là material của khối.
2. **Hai mặt quay ngược nhau.** Canvas có pháp tuyến `+Z`; `Rx(+90)` đưa nó thành `−Y` — FrontFace hướng **xuống đất**. BackFace `Rx(−90)` mới là cái hướng lên.

Ảnh thẻ chỉ từng hiện đúng ở bảng phóng to (`CardZoomView`) — đó là UI màn hình, không dính gì tới khối 3D này.

### Cách đặt lại

`PlaceCardFace` trong `ArenaBuilder`:

- Mặt ngửa: `localPosition (0, +0.022, 0)`, rotation `Ry(180) · Rx(−90)`. `Rx(−90)` đưa pháp tuyến lên `+Y`, nhưng chiều đầu chữ lại thành `−Z` (chữ lộn ngược về phía người chơi) — nên phải xoay thêm 180° quanh chính trục Y.
- Mặt úp: lá bài lật quanh trục **Z** (`flipSideways`), nên phải thoả `Rz(180) · Rb = Rf` → `Rb = Rz(180)⁻¹ · Rf`, và nằm ở `localPosition (0, −0.022, 0)` để lật lên là đúng chiều.

Khối `Card` giờ chỉ còn lộ cạnh bên nên sơn màu **mép giấy** trắng ngà thay vì tím.

### Chồng bài

Ảnh chụp lúc báo lỗi là trước khi chạy lại trình dựng — scene chưa có `DrawDeckTopFace`. Chạy lại **Coinpybara ▸ Dựng sân đấu** là có.

---

## Phụ lục 11: một lớp Image thừa che sạch mặt lưng — 23/09/2026

Phụ lục 10 đặt lại được vị trí và hướng hai mặt thẻ, nhưng **khe hở quá mỏng**: mặt thẻ chỉ cách khối thẻ `0.002`, mặt trên chồng bài cách chồng `0.004`.

Camera đứng cách sân **27 đơn vị** với near clip **0.3**, nên bước lượng tử của depth buffer ở đó vào khoảng:

```
δz ≈ z² / (near · 2²⁴) = 27² / (0.3 · 16.777.216) ≈ 1,4 × 10⁻⁴
```

Khe `0.002` chỉ bằng **~14 bước**. Hai bề mặt song song sát nhau đến thế thì tranh nhau từng điểm ảnh, và cái thắng thường lại là khối nằm dưới — nên nhìn ra vẫn là một tấm màu trơn.

Gộp thành một hằng số `SurfaceLift = 0.012` (~85 bước, trên màn hình chưa tới 1 pixel), dùng cho cả mặt thẻ lẫn mặt trên chồng bài.

### Bài học về quy trình

Hai lượt sửa trước bị phí vì không có cách nào biết trình dựng đã chạy chưa. Nay `ArenaBuilder`:

- **tự `SaveScene`** — trước chỉ `MarkSceneDirty`, quên Ctrl+S là chạy xong vẫn y nguyên
- **in `BuilderVersion`** trong log kết thúc — không thấy số phiên bản mới nghĩa là Unity còn chạy code cũ (nó không biên dịch lại khi đang ở Play mode)
- **in thẳng toạ độ** `FrontFace` / `BackFace` vừa ghi
- **báo lỗi đỏ** nếu thiếu `DrawDeckPile`, `FrontFace`, `BackFace`, hay hai file `BACK_*.png`

> Cách kiểm chứng nhanh nhất mà không cần mở Unity: so `stat` mốc lưu của `SampleScene.unity` với mốc sửa của `ArenaBuilder.cs`, rồi `grep` thẳng `m_AnchoredPosition` trong scene. Lưu ý `m_LocalPosition` của một **RectTransform** là giá trị dẫn xuất và thường còn lưu giá trị cũ — phải đọc `m_AnchoredPosition` mới đúng.

### Đính chính phụ lục 10 và 11

Hai phụ lục trên chẩn đoán **sai**. Lá bài luôn là tấm màu trơn không phải vì canvas lọt trong lòng khối, cũng không phải vì z-fighting.

`BackFace` có hai con:

```
[0] CardBackImage   <- do trình dựng tạo, nằm trước nên vẽ DƯỚI
[1] Image           <- sót lại từ scene dựng tay, màu (0.239, 0.106, 0.357) = tím
```

uGUI vẽ con theo đúng thứ tự trong danh sách, nên tấm tím phủ kín mặt lưng. Nó nằm ngay trong `SampleScene.unity` — file mà tôi đã mở ra đọc transform nhưng **không liệt kê con**.

Trình dựng nay xoá mọi lớp thừa trên `BackFace`, chỉ giữ `CardBackImage` (mặt lưng không cần lớp chữ dự phòng; `BACK_Mystery.png` đã có sẵn dấu `?`).

Phần đặt lại vị trí và hướng hai mặt (phụ lục 10) vẫn đúng và vẫn cần. Phần z-fighting (phụ lục 11) chỉ là phòng xa, không phải nguyên nhân.

### Hai điểm còn lại

- **Mặt trên chồng bài `Y = 0.5`** — người dùng tự kéo trong Editor rồi chốt; thấp hơn thì hai bề mặt vẫn tranh nhau điểm ảnh. Đây mới là chỗ z-fighting có thật.
- **Ảnh chồng bài bị ngược đầu.** Chiều dương V của mesh `Plane` chạy về `-Z` chứ không phải `+Z`. Xoay `Ry(180)` là đọc xuôi.

> Bài học: lỗi hiển thị thì **liệt kê `m_Children` trước**, giải từng `fileID` ra tên, rồi mới xét transform hay depth buffer. Giả thuyết dựa trên hình học nghe thuyết phục nên dễ dừng điều tra sớm.

---

## Phụ lục 12: mặt thẻ bị lật gương — mặt hiện của Canvas là -Z — 23/09/2026

So hai chỗ cùng in `BACK_Mystery.png`:

| | Dấu `?` | Kết luận |
|---|---|---|
| Mặt trên chồng bài (`Plane`) | đọc xuôi | đúng |
| Lá bài giữa sân (`Canvas`) | **lật gương** — móc quay ngược, chấm vẫn ở dưới | sai |

**Lật gương chứ không phải xoay 180°** (xoay 180° thì chấm phải nhảy lên trên). Lật gương nghĩa là đang nhìn vào **mặt sau của tấm canvas**.

Suy ra **từ số đo**, không từ lý thuyết nào về hướng của Canvas:

```
BackFace ở Rx(90), thẻ úp ở Rz(180)  →  world = Rz(180)·Rx(90)
                                     →  lật gương ngang, dọc đúng
```

Lá bài nằm phẳng trong mặt phẳng `XZ` nên trục `Z` **nằm trong** mặt phẳng lá bài — xoay 180° quanh `Z` là lật úp lá bài, tức đảo chiều ngang và giữ nguyên chiều dọc. Đang bị đảo ngang thì dùng thêm đúng một lần `Rz(180)` nữa là về:

```
Rz(180) · Rz(180) · Rx(90) = Rx(90)
```

Vậy mặt nào đang ngửa lên thì world rotation của nó phải là `Rx(90)`.

Đúng phải là `FaceUpRot = Rx(90)`: đưa `-Z` lên `+Y`, `+Y` ra `+Z` (đầu chữ hướng ra xa), `+X` giữ nguyên (phải vẫn là phải). Mặt úp vẫn suy ra từ `Rb = Rz(180)⁻¹ · Rf` như cũ.

Trùng hợp: `Rx(90)` chính là giá trị scene dựng tay vốn đã có. Nhưng nó không phải bằng chứng — mặt ngửa của lá bài 3D chưa từng được nhìn thấy lần nào, vì mọi ảnh chụp đều là thẻ đang úp và ảnh thẻ chỉ từng được xác nhận ở bảng phóng to.

### Cách kiểm chứng

Cắt vùng ảnh chụp màn hình rồi phóng to bằng `System.Drawing` với `InterpolationMode.NearestNeighbor`, đọc thẳng pixel. Phân biệt **lật gương** với **xoay 180°** bằng một chi tiết bất đối xứng theo chiều dọc (chấm của dấu `?`): xoay thì chi tiết đổi chỗ trên/dưới, lật gương thì không.

---

## Phụ lục 13: thẻ bay về tay người mua trước, hiệu ứng nổ sau — 23/09/2026

Trình tự cũ: đấu giá xong → **giải hiệu ứng** (xúc xắc lăn) → bỏ thẻ → thẻ mới bay đi. Nên xúc xắc lăn trong lúc lá bài vẫn nằm chình ình giữa sân, chẳng ai hiểu thẻ đó rốt cuộc về tay ai.

Nay `GameManager.ResolveWhenPresentationDone`:

```
đợi lật + phóng to xem xong
→ Card3DView.FlyAway()        ← thẻ bay về tay người mua
→ đợi bay xong (PresentationGate)
→ CardResolver.ResolveCard()  ← giờ mới nổ hiệu ứng
→ DeckManager.Discard()
```

**Chỉ cho bay phần HÌNH**, thẻ vào chồng bỏ ở cuối như cũ. Bỏ sớm là có ngày Chợ đen bốc thêm bài giữa chừng rồi trúng lại chính lá đang giải.

### Chốt kẹt

`StopCoroutine` **không bảo đảm chạy khối `finally`**. Cắt ngang cú bay mà không nhả `PresentationGate` là chốt kẹt vĩnh viễn — mọi lượt sau đều phải chờ hết `maxPresentationWait` (20s) rồi mới đi tiếp.

`Card3DView` nay có cờ `holdingFlyGate` và `StopActiveAnim()` tự nhả tay trước khi cắt; cả ba chỗ `StopCoroutine(activeAnimRoutine)` đều đi qua đó.