# Coinpybara — Hướng Dẫn Setup Scene (bản cập nhật 23/09/2026)

> **Đổi hướng ngày 23/09/2026:** bỏ bàn elip, chuyển sang **sân đấu vuông kiểu Đấu trường chân lý** — 4 gờ bảo vật quanh rìa, capybara đi lại tự do ở giữa, lá bài nằm trên đất.
> Lý do và số đo so sánh nằm ở **Phụ lục 4**. Công cụ chỉnh bố cục trực tiếp: <https://claude.ai/artifact/9LAZQxNZWt9myfZaMqrkrY>
>
> Camera đã chốt: `(0, 20.7, -18.4)`, rotation X `50`, **FOV `30`**.

---

## Dựng bằng script thay vì kéo tay

Hai menu đầu trong Unity làm sẵn toàn bộ Phần 0–5. Phần còn lại của tài liệu là **tham chiếu để hiểu và chỉnh tay**, không phải bắt buộc làm từng bước.

Từ 22/10/2026, **mỗi menu chỉ dựng đúng thứ ghi trong tên**, chia nhóm bằng vạch ngăn: ván đấu │ các màn hình │ dữ liệu Hướng dẫn │ công cụ lẻ. Build Settings không có menu riêng: dựng scene nào thì scene đó tự vào đúng chỗ trong thứ tự **Loading (0) → MainMenu (1) → Gameplay (2)** (`SceneOrder.cs`).

Clone dự án về máy mới thì chạy theo thứ tự: Dựng sân đấu → Dựng Canvas UI → Dựng dữ liệu Hướng dẫn → Dựng màn hình chính → Dựng màn Loading. Màn hình chính phải chạy sau Hướng dẫn vì bảng chọn màn trỏ tới catalog Hướng dẫn. Chạy sai thứ tự thì Console báo, không tự dựng hộ.

| Menu | Làm gì |
| :--- | :--- |
| **Coinpybara ▸ Dựng sân đấu** | Mặt sân, 4 gờ, 4 khay 6 ô, 4 spawn, 4 capybara cưỡi mây (mây + model capy), phần thẻ bài, Main Camera. Kèm luôn: import ảnh thẻ (36 PNG → Sprite + mipmap + Max Size 1024), thư viện tượng, nhịp độ ván đấu. Tự xoá bàn elip cũ và 72 object khay cũ |
| **Coinpybara ▸ Dựng Canvas UI** | Toàn bộ `[Canvas_TabletopUI]`: 4 bảng góc, thanh đấu giá, đồng hồ đếm ngược, DicePanel, TargetPanel, CardZoomPanel, VictoryPanel — kéo thả sẵn mọi tham chiếu. Gắn khung 9-slice trong `Assets/Sprites/UI/Frames` (xem **Phụ lục 15**) |
| **Coinpybara ▸ Dựng màn Loading** | Scene `Loading`, màn đầu tiên của bản build. Xem **Phụ lục 17** |
| **Coinpybara ▸ Dựng màn hình chính** | Scene `MainMenu`, xoá và dựng lại từ đầu. Cần chạy Dựng dữ liệu Hướng dẫn trước ít nhất một lần. Xem **Phụ lục 16** |
| **Coinpybara ▸ Dựng dữ liệu Hướng dẫn** | 10 màn Hướng dẫn, catalog, prefab lớp phủ và nút MENU trong ván, gắn `TutorialManager` vào `[GameCore]`. **Không** dựng scene nào. Sửa dữ liệu Hướng dẫn xong không cần dựng lại màn hình chính, vì thẻ chọn màn được tạo lúc chạy game. Xem **Phụ lục 14** |

Các bước lẻ, chạy riêng khi không muốn dựng lại cả sân, nằm trong **Coinpybara ▸ Công cụ lẻ**:

| Menu | Làm gì |
| :--- | :--- |
| **Cập nhật thư viện tượng** | Tạo prefab tượng cho FBX mới trong `Assets/Model` |
| **Gắn mô hình capy** | Căn lại cỡ, gắn model capy cho 4 người và chụp mặt chúng làm avatar (`Assets/Resources/Avatars`). Hằng ở đầu `CapyModelBuilder.cs` |
| **Áp dụng nhịp độ ván đấu** | Đồng hồ 18s mỗi lượt + bot suy nghĩ 7–12s |
| **Đặt font chữ** | Đổi file font gốc của `Coinpybara SDF` (font cả game dùng) sang Baloo 2: Bold làm chữ thường, ExtraBold cho chữ in đậm. Giữ nguyên asset nên mọi scene tự đổi theo, không phải dựng lại. Xem **Phụ lục 17 ▸ Font** |
| **Đặt lại dữ liệu Hướng dẫn về mặc định** | Ghi đè 10 màn bằng nội dung gốc |
| **Xoá tiến trình người chơi** | Xoá PlayerPrefs: Quýt, màn đã xong, số lần thua, vật phẩm đã mở — để test lại từ màn 1 |

> ⚠️ **Sửa giá trị mặc định trong code KHÔNG ăn vào scene.** Field nào có `[SerializeField]` thì Unity đã lưu giá trị cũ trong file scene và luôn ưu tiên giá trị đó. Đây là lý do có menu "Áp dụng nhịp độ ván đấu" — nó ghi đè bằng `SerializedObject`. Quy tắc này áp dụng cho mọi field serialize khác.

### Ảnh thẻ nằm trong Resources

`Assets/Resources/Cards/` chứ không phải `Assets/Sprites/Cards/`. `CardDatabase.CreateCard` tạo `CardData` bằng `ScriptableObject.CreateInstance` lúc chạy nên không kéo thả Inspector được — phải nạp bằng `Resources.Load<Sprite>("Cards/" + id)`, mà `Resources.Load` chỉ thấy thư mục tên đúng `Resources`.

Tên file trùng khít `cardId` chính là thứ làm việc này chạy. Đổi tên file là hỏng liên kết.

### Tắt/bật bóng — `ShadowToggle`

`Assets/Scripts/Core/ShadowToggle.cs`, gắn trên `Directional Light`. **Mặc định tắt hết bóng.**

| Cách | Làm gì |
| :--- | :--- |
| Ô **Shadows Enabled** | Tick hay bỏ tick là đổi **ngay trong Edit mode**, không cần Play |
| Phím **F6** lúc Play | Bật/tắt nhanh để so sánh. Đổi phím ở ô `Toggle Key` |
| Code | `ShadowToggle.Instance.ShadowsEnabled = false;` — cho nút trong bảng cài đặt sau này |

Nó tắt **hai thứ khác nhau**, vì tắt một thứ thì vẫn còn vệt tối:

1. **Bóng đổ của đèn** (shadow map), qua `Light.shadows`.
2. **SSAO**, là vệt tối ở kẽ và góc khuất, do renderer feature trong asset `URP-*-Renderer` vẽ, không thuộc đèn. Vệt **rỗ lấm tấm trên tượng capybara là nhiễu của SSAO**, không phải lỗi mô hình hay shadow map. Vì vậy chỉnh Shadow Distance không có tác dụng.

> Ô `Renderer Datas` tự điền 3 asset renderer khi gắn component. Nếu nó trống thì bấm ⋮ ▸ **Reset** trên component. Bấm F6 lúc Play có đổi asset renderer, nhưng thoát Play là tự đồng bộ lại theo ô tick đã lưu.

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
> Nếu chạy xong vẫn thấy ô vuông: chạy **Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ**. Từ 22/10/2026 font asset `Coinpybara SDF` dựng từ Baloo 2 (có đủ dấu tiếng Việt) chứ không còn là Liberation Sans. **Đừng xoá `Coinpybara SDF.asset`**: 173 chỗ trong scene và prefab đang trỏ tới nó.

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
├── Cell_1           (prefab Relic_Cell)    Pos (-2.625, 0.56, 0)   Rot (0, 0, 0)
│   ├── CellBase     (Cube)    Pos (0, 0, 0)      Scale (0.90, 0.12, 0.84)   gỗ sẫm
│   ├── CellSocket   (Cube)    Pos (0, 0.07, 0)   Scale (0.62, 0.04, 0.58)   ô lõm — Renderer này sẽ sáng lên
│   └── Statue       (prefab Relic_Statue) Pos (0, 0.09, 0)   pivot ở mặt ô — bật/tắt + nảy ở đây
│       └── Hover    (RelicStatueFloat)    Position Y = độ cao lơ lửng — nghiêng 20° + xoay quanh trục đứng
│           └── (trống — lúc Play sinh một mô hình bốc từ thư viện vào đây)
├── Cell_2 … Cell_6  (chỉ khác Position X)
```

> ⭐ **Ô khay và tượng là prefab** (từ 26/09/2026), nằm trong `Assets/Prefabs/`:
>
> | Prefab | Gồm | Dùng ở |
> | :--- | :--- | :--- |
> | `Relic_Statue` | Empty, pivot **ở mặt ô** → `Hover` (trống) | lồng trong `Relic_Cell` |
> | `Relic_Cell` | `CellBase` + `CellSocket` + `Relic_Statue` | 24 ô (`Cell_1..6` × 4 station) |
> | `Player_Capy` | Capsule cao `2.5` (tạm, chưa phải model thật) | `Capy_0..3` |
> | `RelicModels/RelicModel_<tên>` | Empty → model FBX đã xoay đứng, co cỡ, tâm ở gốc | bốc ngẫu nhiên vào `Hover` |
>
> **Sửa một lần, 24 ô đổi theo:** double-click prefab để vào Prefab Mode, chỉnh, rồi thoát ra. Đừng chỉnh Scale của gốc `Relic_Statue`, vì hiệu ứng nảy lấy scale gốc làm đích.
>
> Menu **Dựng sân đấu** chỉ *tạo* prefab khi chưa có. Prefab đã có thì dùng nguyên, không ghi đè chỗ bạn đã chỉnh. Muốn script dựng lại từ đầu thì **xoá file prefab đó** rồi chạy lại menu.

#### Thư viện mô hình tượng ⭐

Mỗi lần người chơi nhận một bảo vật, tượng **bốc ngẫu nhiên một mô hình chưa có trong khay của người đó**, nên 6 tượng của một người không bao giờ trùng nhau (khác người thì được trùng). Mất bảo vật thì mô hình được trả lại, lần sau nhận lại số đó có thể ra con khác. Thư viện ít hơn 6 mô hình thì chỉ khi hết mới cho trùng, không để trống ô.

**Bị cướp (thẻ *Cướp kho bạc*):** tượng **mang nguyên mô hình sang người cướp**. Nếu khay người cướp đã có con đó rồi thì mới bốc con khác.

**Thêm mô hình mới:**

1. Bỏ thư mục chứa FBX (kèm texture và material) vào `Assets/Model/`. Kiểm tra material đã gắn texture chưa.
2. Chạy **Coinpybara ▸ Công cụ lẻ ▸ Cập nhật thư viện tượng**.

Menu tạo `Assets/Prefabs/RelicModels/RelicModel_<tên>.prefab` cho mỗi FBX mới: xoay X −90 cho đứng, co vừa hộp cao `0.7` × ngang `0.8`, tâm đặt ở gốc. Sau đó nó điền lại `Assets/Prefabs/RelicModelLibrary.asset` theo đúng những prefab đang có trong thư mục. Menu **Dựng sân đấu** cũng tự chạy bước này.

| Muốn | Làm |
| :--- | :--- |
| Một con bị lệch, to hay nhỏ quá | Mở **prefab của riêng nó** trong `RelicModels/`, chỉnh object con. Chạy lại menu không ghi đè |
| Căn lại một con từ đầu | Xoá prefab của nó rồi chạy lại menu |
| Bỏ một con khỏi game | Xoá prefab của nó (và FBX nếu muốn) rồi chạy lại menu |

> **Vì sao model phải xoay X −90?** Các FBX hiện có (xuất bằng `mblend`) khai trong header là Y-up, nhưng các đỉnh mesh thật ra nằm theo trục Z. Để nguyên thì tượng cắm đầu xuống đất. Tuỳ chọn **Bake Axis Conversion** không sửa được, vì Unity tin header nên thấy không có gì để chuyển trục. Model từ nguồn khác mà vẫn lộn thì mở prefab của nó và xoay object con cho thẳng. Hằng `ModelRotation` nằm trong `Assets/Editor/RelicLibraryBuilder.cs`.
>
> Trong Edit mode các ô khay **không có tượng**, vì mô hình chỉ được bốc lúc Play. Muốn xem thì dùng ô **Preview All Statues** ở dưới.
>
> **Tượng lơ lửng và xoay** (`Assets/Scripts/Player/RelicStatueFloat.cs`, gắn trên `Hover`). Khi Play, tượng nghiêng sang bên rồi xoay đều quanh **trục đứng của world**, nên khay nằm cạnh nào thì tượng cũng quay quanh trục thẳng đứng thật. Mỗi tượng bắt đầu ở một góc ngẫu nhiên. Trong Edit mode tượng đứng yên ở tư thế nghiêng, vì hiệu ứng chỉ chạy lúc Play.
>
> | Muốn đổi | Chỉnh ở đâu trong `Relic_Statue` |
> | :--- | :--- |
> | Độ cao lơ lửng | **Position Y** của `Hover` |
> | Góc nghiêng | ô **Tilt Angle** của `RelicStatueFloat` |
> | Tốc độ xoay | ô **Spin Speed** (độ/giây, số âm là xoay ngược chiều) |
> | Cùng nhịp hay lệch nhịp | ô **Random Start Angle** |
>
> Đừng xoay tay `Hover`, vì script ghi đè rotation của nó mỗi frame. Tâm model trùng gốc `Hover`, nên tượng quay tại chỗ chứ không lắc vòng như con lắc. Tượng còn ẩn thì script không chạy.
>
> **Xem trước:** tick ô **Preview All Statues** trên `Player3DStation` (chọn cả 4 station rồi tick một lần), rồi Play là 24 tượng hiện và xoay ngay, không cần tung trúng. Mỗi khay bốc 6 mô hình khác nhau. Ô khay vẫn sáng hay tối theo bảo vật thật. Xem xong nhớ bỏ tick.
>
> Tượng giữ **texture gốc** của model, không nhuộm màu người chơi. Muốn biết khay của ai thì nhìn vị trí khay và màu viền gờ.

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

Trên `Player3DStation` kéo thả (menu Dựng sân đấu đã gán sẵn):

| Ô Inspector | Kéo vào |
| :--- | :--- |
| `Relic Statues` (Size 6) | `Statue` trong `Cell_1` … `Cell_6` |
| `Model Library` | `Assets/Prefabs/RelicModelLibrary.asset` |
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
| `PlayerBottom` (Bạn — Capy Cam) | `(0, 0, -5.75)` ⭐ | `(0, 0, 0)` | `0` | Đỏ `#E5484D` |
| `PlayerLeft` (Bot 1 — Capy Xù) | `(-5.75, 0, 0)` ⭐ | `(0, 90, 0)` | `1` | Xanh dương `#3E8EDE` |
| `PlayerTop` (Bot 2 — Capy Quý Phái) | `(0, 0, 5.75)` ⭐ | `(0, 180, 0)` | `2` | Xanh lá `#46B85A` |
| `PlayerRight` (Bot 3 — Capy Đại Gia) | `(5.75, 0, 0)` ⭐ | `(0, -90, 0)` | `3` | Vàng `#F2C230` |

> ⭐ **Màu người chơi chỉ khai báo ở một chỗ:** `Assets/Scripts/Player/PlayerPalette.cs`. `GameManager` (màu lúc chơi, tên trong chat log, avatar), `ArenaBuilder` (material capybara) và `CanvasBuilder` (viền bảng góc) đều đọc từ đây. Đổi màu thì sửa file đó rồi chạy lại **cả hai menu** Dựng sân đấu và Dựng Canvas UI, vì material và Canvas là thứ đã lưu, không tự đổi theo code.
>
> **Ô khay** có bảo vật sáng **màu của chính người đó**. Tung trúng ô mới thì ô loé màu đó pha trắng (độ pha chỉnh ở ô `Cell Hit Whiten`). Tung hụt thì loé **xám tối** (`Cell Miss Flash Color`), không dùng đỏ nữa vì trùng người chơi đỏ.

Mỗi station chứa **`RelicTray`** (khay 6 ô, Phần 0.4) — và **không còn `PlayerModel`**.

> ⭐ **Mô hình nhân vật tách khỏi station.** Trước đây `PlayerModel` là con của station nên nó đứng yên một chỗ. Giờ capybara đi lại tự do khắp sân, nên 4 mô hình phải là **GameObject độc lập** trong `[3D_Tabletop]`, đặt tên `Capy_0` … `Capy_3`, đặt tại điểm spawn tương ứng (Phần 0.7), cao `2.5`. Cả 4 là instance của prefab **`Player_Capy`**: vị trí, hướng quay và material màu người chơi là override riêng của từng con (Phần 0.4).
>
> Trên `Player3DStation` vẫn kéo mô hình đó vào ô `Player Model`, để lá bài mua được biết bay về đâu. Khi tới lượt, **chỉ khay sáng lên** theo màu người chơi, con capy giữ nguyên màu.

#### Di chuyển capybara ⭐

**Chạm hoặc click vào chỗ trống trên sân** thì capy của bạn (`Capy_0`) từ từ đi tới đó: tăng tốc nhẹ, đi đều, chậm lại khi gần tới, vừa đi vừa quay mặt theo hướng đi. Ba bot **thỉnh thoảng tự đi dạo** tới một điểm gần chỗ đang đứng.

| Script | Gắn ở | Việc |
| :--- | :--- | :--- |
| `CapyMover` | prefab `Player_Capy` (cả 4 con) | Đi tới một điểm. Tốc độ: `Move Speed`, `Acceleration Time`, `Brake Distance`, `Turn Speed` |
| `TapToMove` | `Capy_0` | Nghe chạm vào sân, ra lệnh cho `CapyMover`, hiện dấu ở điểm chạm |
| `CapyWander` | `Capy_1..3` | Nghỉ `Idle Seconds` (4–9s) rồi đi dạo trong bán kính `Wander Radius`, chậm hơn người chơi (`Speed Factor`) |

- **"Chỗ trống"** nghĩa là tia từ camera trúng **mặt sân trước tiên**. Chạm vào lá bài, chồng bài, gờ hay nút UI thì không đi, nên không giành click phóng to thẻ của `CardZoomView`.
- **Capy không có collider** (builder xoá khỏi prefab `Player_Capy`), nên không chặn click: capy đứng đè lên lá bài thì vẫn bấm xuyên qua để phóng to thẻ, chạm lên capy thì xuyên xuống mặt sân. Sau này cần chạm vào capy (ví dụ chọn đối thủ) hay cho capy tránh nhau thì phải thêm collider lại.
- Capy chỉ đi trong sân, cách mép một khoảng bằng bán kính thân (`Field Half Size`, trình dựng tự tính), nên không leo lên gờ.
- Capy **đi xuyên qua** capy khác và lá bài giữa sân, vì không dùng physics.
- **Dấu tại điểm chạm:** ô `Marker Prefab` trên `TapToMove`. Mặc định là `Assets/Prefabs/Effects/TapMarker.prefab`, một vòng tròn màu người chơi nở ra rồi mờ dần. **Muốn hiệu ứng riêng thì kéo prefab bất kỳ vào ô này** (particle, decal...), không cần sửa code. `Marker Lifetime` là số giây trước khi xoá dấu; đặt `0` nếu prefab tự huỷ. Chạm liên tục thì dấu cũ biến ngay. Code khác muốn gắn thêm âm thanh hay hiệu ứng thì nghe sự kiện `TapToMove.OnTapMove`.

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
│   └── BidControls               (CHI hien khi toi luot ban dat gia)
│       ├── BidSliderRow
│       │   ├── BidSlider          (Slider 0 → toan bo xu; Fill Area/LockedZone xam 0 → gia hien tai, Fill cam tu do toi num)
│       │   └── BidSliderValueText ("+2 xu")
│       └── ButtonRow  (Horizontal Layout Group)
│           ├── BidButton  → BidButtonText   ("Đặt 4 xu")
│           └── PassButton → PassButtonText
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

> ⭐ **Từ 08/10/2026 nền bảng là khung 9-slice** `Frame_Panel.png` và avatar dời vào `60`, cỡ `78`. Bảng số đo bên dưới là của bản phẳng cũ. Xem **Phụ lục 15**.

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

> ⭐ **Cập nhật 27/09/2026 — thanh kéo chọn giá, nút chỉ hiện khi tới lượt bạn.** Menu **Dựng Canvas UI** dựng sẵn tất cả; bảng số đo tay ở dưới là của bản cũ (chỉ có hàng nút).
>
> - **`BidControls`** (thanh kéo + nút Đặt giá + nút Bỏ cuộc) **chỉ hiện khi tới lượt bạn đặt giá**. Lượt bot, hoặc khi bạn đang ở tù, thì ẩn. Dòng thông tin phía trên (giá hiện tại, ai trả cao nhất, đang chờ ai) vẫn hiện suốt phiên.
> - **Thanh kéo vẽ theo cả túi tiền: 0 → số xu bạn có.** Ví dụ giá hiện tại 4 xu, bạn có 10 xu: đoạn 0 → 4 tô xám (`LockedZone`, không chọn được), núm **đứng sẵn ở 5**, kéo sang phải tới 10, kéo sang trái thì dội lại ở 5. Phần tô vàng còn lộ ra chính là số xu đặt thêm. Người thắng trả nguyên giá, nên không đặt quá số xu đang có.
> - **Lượt đặt đầu tiên** (chưa ai đặt) được đặt **đúng giá sàn**: thẻ giá sàn 4 thì núm đứng ở 4, đoạn xám tới 3. Người vừa rút thẻ là người trả giá đầu tiên, nên kéo lên mức nào tuỳ ngân sách ngay từ đầu.
> - Chữ bên phải thanh kéo là số xu đặt **thêm** so với giá hiện tại (`+2 xu`, hoặc `Giá sàn` cho lượt đặt đầu). Nút ghi tổng: `Đặt 7 xu`.
> - Mỗi lượt núm về lại mức tối thiểu, bấm vội thì vẫn chỉ nâng 1 xu như trước. Chỉ có đúng một mức giá khả dĩ (giá 9, có 10 xu) thì thanh vẫn hiện nhưng bị khoá, núm đứng ở 10.
> - **Không đủ xu** cho mức tối thiểu (giá đã 10, bạn có 10) thì **ẩn cả thanh kéo lẫn nút Đặt giá**, chỉ còn nút Bỏ cuộc ở giữa.
> - Thanh đấu giá cao `220px` (trước là `170`). Số đếm ngược `BidTimerBadge` tự dời lên theo.
> - Bot vẫn chỉ nâng 1 xu mỗi lần.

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

> **Vì sao bỏ ô tiến độ bảo vật trên bảng góc:** khay 6 ô trên gờ 3D đã hiện đủ — ô sáng màu người chơi khi có bảo vật, tối khi trống. Với FOV `30`, ô khay xa nhất vẫn đọc được ở `58px`, nên không cần lặp lại con số trên UI. Thêm vào chỉ làm bảng góc rối mà không cho biết gì mới.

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
| `Card Shadow` | `ZoomCardGroup/Shadow` (từ 05/11/2026) |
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
| | `Bid Controls` | `BidControls` |
| | `Bid Slider` | `BidSlider` |
| | `Bid Slider Value Text` | `BidSliderValueText` |
| | `Bid Slider Locked Zone` | `BidSlider/Fill Area/LockedZone` |
| | `Bid Slider Fill` | `BidSlider/Fill Area/Fill` (Slider để trống `Fill Rect`, từ 05/11/2026) |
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
4. ☐ **Khay 6 ô thẳng hàng trên cả 4 gờ**, không hở khỏi gờ, không cắm vào mặt sân. Ô đã có bảo vật sáng màu của người đó (đỏ, xanh dương, xanh lá, vàng), ô trống tối. Đếm được ô của bot đối diện mà không phải nheo mắt — nếu không thì kiểm tra FOV có đúng `30` chưa.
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
| `Player3DStation.cs` | Khay cong 6 ô: `relicCells` + `SetCellState` — ô sáng màu người chơi khi có bảo vật, tối khi trống · **hiệu ứng sáng khi tới lượt**: khay của người đang tới lượt pha màu của chính người đó và thở nhẹ; con capy giữ nguyên màu, không nhấp nháy, tự bắt cả lượt rút bài (`TurnManager.OnTurnStarted`) lẫn lượt đặt giá (`AuctionManager.OnNextBidderTurn`) |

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

`PlayerSlotUI` đổi nền sang xám đen, rút màu riêng khỏi avatar, làm mờ chữ, và **không bao giờ bật viền sáng tới lượt** — ở tù thì không đi lượt, không đấu giá, và **không tham gia minigame** (không tung, không thưởng, không phạt, không phải trả xu cho người thắng). `MinigameManager` lọc người ở tù ngay đầu minigame, nên cả thẻ Minigame lẫn *Chợ đen* bốc trúng Minigame đều theo luật này. Người mới bị kết án "đi tù vòng sau" thì vòng này vẫn chơi.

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

Đọc `Gameplay.unity` (hồi đó còn tên `SampleScene`) ra hai chuyện:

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

> Cách kiểm chứng nhanh nhất mà không cần mở Unity: so `stat` mốc lưu của `Gameplay.unity` với mốc sửa của `ArenaBuilder.cs`, rồi `grep` thẳng `m_AnchoredPosition` trong scene. Lưu ý `m_LocalPosition` của một **RectTransform** là giá trị dẫn xuất và thường còn lưu giá trị cũ — phải đọc `m_AnchoredPosition` mới đúng.

### Đính chính phụ lục 10 và 11

Hai phụ lục trên chẩn đoán **sai**. Lá bài luôn là tấm màu trơn không phải vì canvas lọt trong lòng khối, cũng không phải vì z-fighting.

`BackFace` có hai con:

```
[0] CardBackImage   <- do trình dựng tạo, nằm trước nên vẽ DƯỚI
[1] Image           <- sót lại từ scene dựng tay, màu (0.239, 0.106, 0.357) = tím
```

uGUI vẽ con theo đúng thứ tự trong danh sách, nên tấm tím phủ kín mặt lưng. Nó nằm ngay trong `Gameplay.unity` — file mà tôi đã mở ra đọc transform nhưng **không liệt kê con**.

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
---

## Phụ lục 14: màn hình chính và chế độ Hướng dẫn — 28/09/2026

Game giờ **bắt đầu từ scene `MainMenu`** (đứng đầu Build Settings). Trong Editor, mở `Assets/Scenes/MainMenu.unity` rồi bấm Play.

| Nút | Làm gì |
| :--- | :--- |
| **Chế độ Thường** | Tải `Gameplay`, ván 4 người như trước |
| **Hướng dẫn** | Mở bảng 10 màn. Màn sau khoá cho tới khi xong màn trước |
| **Xếp hạng**, **Cửa hàng** | Chỉ hiện sau khi xong Hướng dẫn (thắng màn 10, hoặc thua màn 10 lần thứ 3). Hiện mới là nút tượng trưng |

Trong ván (cả thường lẫn hướng dẫn) có nút **MENU** ở mép trái. Bấm vào thì ván tạm dừng và hỏi lại trước khi thoát.

- **Dữ liệu từng màn** nằm trong `Assets/Tutorial/Levels/Level_XX.asset`, chỉnh thẳng trong Inspector. Mỗi màn mở đầu bằng popup **Intro Text**, giới thiệu màn dạy gì và cần làm gì.
- **Chạy lại menu "Dựng dữ liệu Hướng dẫn"** thì chỉ tạo màn còn thiếu và điền ô còn trống, không đè lên chỗ đã chỉnh. Muốn quay về nội dung gốc thì dùng **Đặt lại dữ liệu Hướng dẫn về mặc định**.
- **Ô "Test Level" trên `TutorialManager`** vẫn dùng được khi bấm Play thẳng ở `Gameplay`. Nếu đã vào game qua màn hình chính thì ô này bị bỏ qua.
- **Ván thường không đổi hành vi.** Mọi chỗ can thiệp đều hỏi `TutorialManager.IsActive` trước.

> `AppBootstrapper` chỉ chạy **một lần mỗi phiên**, ở scene mở đầu tiên. Nó bỏ qua scene `MainMenu`, nên `Gameplay` phải tự có đủ `[GameCore]` và `[Canvas_TabletopUI]` — hai menu dựng sân và dựng Canvas đã lưu sẵn cả hai vào scene.

---

## Phụ lục 15: khung UI 9-slice lấy từ arrow_plus — 08/10/2026

Các ô màu phẳng trên Canvas ván đấu được thay bằng khung bo góc viền vàng. Khung lấy từ project `arrow_plus`. Ruột tím của khung gốc đã được đổi sang nâu cho hợp tông vàng–tối của game.

### File khung

Nằm trong `Assets/Sprites/UI/Frames/`. Ảnh đã thu nhỏ 50% so với gốc, và màu đã đổi sẵn trong file PNG. Không chỉnh màu trong Unity, vì `Image.color` chỉ **nhân** màu nên không biến được tím thành nâu.

| File | Gốc trong arrow_plus | Border (L, B, R, T) | Pixels Per Unit Multiplier | Dùng cho |
| :--- | :--- | :--- | ---: | :--- |
| `Frame_Panel.png` | `UIArrow/NewSnake/Group 65.png` | `60, 60, 60, 68` | `1.5` | `PanelBg` của 4 bảng góc, `ChatLogBg` |
| `Frame_Glow.png` | bóng trắng của Group 65 | `60, 60, 60, 68` | `1.5` | `TurnGlow`, tô bằng màu người chơi |
| `Frame_Pill.png` | `UIArrow/NewSnake/Group 63.png` | `54, 50, 54, 50` | `2.3` | `BidInfoPill` |
| `Button_Gold.png` | `SnakeStyle/Group 99.png` | `48, 52, 48, 52` | `1.7` | Nút chính: Đặt giá, Tung xúc xắc, Mua, Chơi lại |
| `Button_Gray.png` | `SnakeStyle/Group 99.png` | `48, 52, 48, 52` | `1.7` | Nút phụ: Bỏ cuộc, Bỏ qua |

Menu **Dựng Canvas UI** tự đặt import setting (Sprite, Border, tắt mipmap) rồi gắn khung với `Image Type = Sliced`. Thiếu file nào thì phần đó quay về ô màu phẳng như cũ.

> **Không bể tỷ lệ là nhờ 9-slice.** Bốn góc giữ nguyên hình, chỉ phần cạnh và ruột co giãn, nên một khung dùng được cho cả bảng góc 356×125, nhật ký 380×520 và nút 240×68. Muốn viền dày hay mảnh hơn thì đổi **Pixels Per Unit Multiplier** trên Image (số lớn hơn thì viền mảnh hơn). Đừng sửa Border.

### Những chỗ đổi theo khung

- **Avatar dời vào trong:** cách mép `60` thay vì `50`, cỡ `78` thay vì `85`, để không đè lên viền vàng.
- **`TurnGlow` dùng bóng cùng hình khung**, nên viền sáng bo góc khớp với bảng chứ không còn là hình chữ nhật.
- **Nhật ký ván đấu:** lề trong `26` thay vì `14`, để chữ và thanh cuộn nằm trong viền.
- **`PlayerSlotUI` hiểu màu nền là tint** khi `slotBackground` có sprite: bình thường là trắng (giữ nguyên khung), sắp đi tù thì cam nhạt. Builder đặt `jailPanelColor` thành xám `(0.55, 0.55, 0.58)`, vì giá trị mặc định gần đen sẽ biến cả khung thành một cục đen. Canvas cũ chưa dựng lại thì vẫn chạy như trước.
- `MakeButton` trong `CanvasBuilder` giờ nhận `primary` (nút vàng hoặc xám) thay cho cặp màu nền/chữ.

> Chạy lại **Coinpybara ▸ Dựng Canvas UI** trong scene `Gameplay` thì khung mới có hiệu lực. Canvas cũ bị xoá và dựng lại, Ctrl+Z một lần là hoàn tác.

### Còn treo

- Lớp phủ Hướng dẫn vẫn dùng ô màu phẳng. Màn hình chính đã gắn khung từ 21/10 (Phụ lục 16).
- Trong `BidInfoPill`, hai ô chữ (mỗi ô rộng 230) chồng lên nhau 40px trong ô cha rộng 420. Chữ "Giá hiện tại: 7 xu" có thể xuống dòng hoặc đè lên chữ "Trả cao nhất". Lỗi này có từ trước khi gắn khung, cần xem trong Play mode.
- Ảnh khung lấy từ project công ty (`C:\CDIT\arrow_plus`), cần hỏi lại quyền sử dụng trước khi phát hành.

---

## Phụ lục 16: màn hình chính mới theo mockup — 21/10/2026

Màn hình chính dựng lại theo mockup đã chốt (bố cục kiểu sảnh game mobile). Từ 22/10/2026 chạy bằng menu riêng **Coinpybara ▸ Dựng màn hình chính** (trước đó nằm chung trong Dựng dữ liệu Hướng dẫn). Scene `MainMenu` bị xoá và dựng lại từ đầu.

### Bố cục

| Vùng | Có gì | Trạng thái |
| :--- | :--- | :--- |
| Giữa | Capy 3D (`CapyModel_Capybara_Fish`) ngồi trên mây, bồng bềnh nhờ `CapyCloudRider`. **Bấm vào capy rồi kéo ngang để xoay** (`MenuCapySpin`): thả tay thì quay chậm dần, để yên 4 giây thì tự quay về hướng cũ | Mới |
| Trái trên | Avatar, tên, thanh tiến độ Hướng dẫn. Khi có danh hiệu `title_graduate` thì thanh tiến độ đổi thành huy hiệu **Danh hiệu Tốt nghiệp** | Tên tạm ghi "Người chơi" |
| Giữa trên | Thanh chat thế giới | Chưa có máy chủ: ghi "sắp ra mắt" |
| Phải trên | Quýt · Cài đặt · Hộp thư · pin · wifi | Pin và wifi đọc từ máy thật |
| Trái | **Cửa hàng** khi đã mở khoá. Chưa mở thì chỗ đó là thẻ **Màn tiếp theo** (số màn, tên, phần thưởng, nút CHƠI) | |
| Phải | **Chế độ Thường** (nút lớn), **Hướng dẫn** (có số màn đã xong), **Xếp hạng** | Xếp hạng còn khoá thì nút Hướng dẫn giãn hết hàng |
| Phải dưới | Thành tựu · Nhiệm vụ · Nhân vật · Kho đồ (số đỏ = số vật phẩm đã mở) | Bấm vào báo "sắp ra mắt" |
| Trái dưới | Hộp nhắn tin: các tin gần nhất, ô nhập, nút gửi | Tin chỉ hiện trên máy này |

Bảng chọn màn có thêm lớp nền tối che capy 3D phía sau.

### Script mới

- **`DeviceStatusView`** (trên object `DeviceStatus`): đọc pin bằng `SystemInfo.batteryLevel`, mạng bằng `Application.internetReachability`, 5 giây một lần.
  - Máy không báo được pin (máy bàn, **WebGL**) thì icon pin tự ẩn.
  - Dùng dữ liệu di động thì icon wifi đổi thành chữ **4G** (Unity không phân biệt 4G với 5G).
  - Số vạch wifi chỉ đọc được trên **Android**, cần quyền `ACCESS_WIFI_STATE`. Thiếu quyền thì luôn hiện đủ vạch, không lỗi. iPhone không cho đọc sóng wifi nên luôn đủ vạch.
- **`MenuChatView`** (trên object `ChatBox`): giao diện chat chạy thử, chưa nối máy chủ. Khi có máy chủ chat (Photon Chat, Vivox…) thì thay phần gửi trong `Send()` và gọi `AddLine()` khi nhận tin.
- **`MainMenuController`** thêm: khung người chơi, thẻ màn kế, số trên nút Hướng dẫn và Kho đồ, danh sách nút "sắp ra mắt" (`Coming Soon Buttons`: đổi chữ trong Inspector được).

### Ảnh của màn hình chính (bộ tươi sáng, tạo bằng Figma AI)

Bộ ảnh và mockup đi kèm làm ngày 21/10/2026. Tài liệu gốc nằm ở `Docs/figma-ui-assets.md`, mockup ở `Docs/MainMenu_Mockup.png`. Builder đặt các ô theo **phần nhìn thấy** của từng ô trên mockup.

| Thư mục | Có gì |
| :--- | :--- |
| `Assets/Sprites/UI/Frames_Bright/` | `Frame_Panel`, `Frame_Pill`, `Button_Orange` / `Blue` / `Purple` / `Gray` |
| `Assets/Sprites/UI/MainMenu/` | `BG_MainMenu`, `Mode_Normal`, `Mode_Tutorial`, 11 icon, `Icon_Wifi_Good` / `Medium` / `Weak`, `Icon_Battery_Shell` + `Icon_Battery_Fill` |
| `Assets/Sprites/UI/MainMenu/Generated/` | Khung bo góc builder tự vẽ: thanh dưới, hộp nhắn tin, thanh tiến độ, ruột thanh. Vẽ lại mỗi lần chạy menu |

Những điểm khác với tài liệu Figma:

- **Khung mới để ở `Frames_Bright/`, không chép đè vào `Frames/`.** Ba file `Frame_Panel`, `Frame_Pill`, `Button_Gray` trùng tên với khung vàng mà Canvas ván đấu đang dùng. Chép đè thì màn chơi đổi khung với sai thông số kéo giãn.
- **Lề trong suốt quanh khung được cắt bỏ khi import** (sprite rect nhỏ hơn ảnh, border trừ đi phần lề). Nhờ vậy ô đặt bao nhiêu thì khung hiện đúng bấy nhiêu. Border và lề đo trên ảnh nằm ở `LoadSkin()` trong builder. Thay ảnh khác cỡ thì đo lại.
- **Không dùng số border trong tài liệu Figma.** Số đó mỏng hơn bán kính bo góc thật (vd. `Frame_Panel` bo ~34px nhưng khai 31px), nên góc bị kéo méo. Builder dùng số đo lại. Bốn ô vuông nhỏ (avatar, Cửa hàng, Cài đặt, Hộp thư) thu nhỏ nguyên ảnh thay vì kéo giãn.
- **Không thêm `AssetPostprocessor`** như tài liệu gợi ý: nó sẽ xoá border của khung vàng cũ trong `Frames/`. Builder tự đặt import setting cho từng ảnh nó dùng.
- **Wifi giữ cách đọc đã chốt**, không dùng ping tới `8.8.8.8` (ping không chạy trên WebGL và Coinpybara chưa có máy chủ). Có wifi thì xét số vạch sóng: 2–3 vạch là Good, 1 vạch là Medium, 0 vạch hoặc mất mạng là Weak.
- **Pin không đọc được thì ẩn icon**, không hiện đầy.
- **Font Baloo 2 đã đổi ngày 22/10/2026** (xem Phụ lục 17, mục Font). Chữ trắng viền xanh đậm dùng material chung `Assets/Fonts/Coinpybara SDF - Navy Outline.mat`.
- **Có ảnh nền thì không dựng bệ tròn 3D nữa**, vì `BG_MainMenu` đã vẽ sẵn bệ gỗ ở giữa. Bảng tên dưới chân capy cũng bỏ.
- **Ảnh UI không nén** (hình nền thì nén chất lượng cao): nén làm vỡ mép bo góc và dải màu chuyển sắc.

### Chỉnh trong builder

Scene là đồ sinh ra, chỉnh tay sẽ mất khi chạy lại menu. Các số nằm đầu `MainMenuBuilder.cs`:

- **Capy to/nhỏ:** `CamDistance`. **Capy cao/thấp trên màn hình:** `CamLookY` (tăng thì capy tụt xuống).
- **Góc xoay capy:** `StageYaw` (180 = nhìn thẳng). **Đổi con capy:** `HeroModelPath` và `HeroName`.
- **Màu bệ tròn:** material `Assets/Materials/Menu/MenuPlatform.mat` và `MenuPlatformRim.mat`. Hai file này tạo một lần rồi giữ nguyên, chỉnh tay thoải mái.

### Còn treo

- Chưa có hệ thống tên người chơi, thư, thành tựu, nhiệm vụ, chọn nhân vật, kho đồ.
- Chat cần máy chủ.
- Chưa chạy thử trong Unity: vị trí capy 3D so với bảng tên và hai cột nút có thể phải chỉnh `CamDistance` / `CamLookY`.

---

## Phụ lục 17: màn Loading — 22/10/2026

Luồng mới khi mở game: **Loading → MainMenu** (chuyển thẳng, không mờ dần). Thiết kế lấy từ gói bàn giao Figma `Coinpybara_LoadingScreen` (frame `Loading_Mockup`, component `Loading_Bar`).

### Dựng

Chạy **Coinpybara ▸ Dựng màn Loading**: builder dựng `Assets/Scenes/Loading.unity` và đưa nó lên đầu Build Settings (**Loading (0) → MainMenu (1) → Gameplay (2)**). Muốn xem đủ luồng thì mở scene `Loading` rồi bấm Play. Bấm Play thẳng từ `MainMenu` thì bỏ qua màn Loading, vẫn chạy bình thường.

| Đường dẫn | Nội dung |
| :--- | :--- |
| `Assets/Sprites/UI/Loading/` | `BG_Loading`, `Bar_Track` (border 28 trái/phải), `Bar_Fill` (border 22), `Logo` (logo thật 3520×1504, hiện rộng 640px; `Logo_Placeholder` của gói bàn giao không còn dùng), `Capy/Capy_Run_01..12` (bản v3, 12 frame lẻ 512×512, mỗi file một sprite đơn; builder nạp theo số thứ tự tới số đầu tiên không có file) |
| `Assets/Sprites/UI/Loading/Generated/` | `Shade_Bottom`: dải navy mờ dần ở nửa dưới, vẽ lại mỗi lần chạy menu |
| `Assets/Data/LoadingTips.asset` | Hai bộ câu ngẫu nhiên, **sửa thẳng trong Inspector**. Chạy lại menu không ghi đè, chỉ điền câu mặc định khi danh sách trống |
| `Assets/Editor/LoadingBuilder.cs` | Toạ độ bố cục ở đầu file, tính bằng px ở 1920×1080 theo kiểu Figma (gốc trên trái) |
| `Assets/Scripts/Loading/` | `LoadingScreenController`, `ILoadStep` (+ `FakeTimedStep`, `SceneLoadStep`), `LoadingBarView`, `CapyRunner`, `FadingText`, `LoadingClock`, `SafeAreaFitter`, `LoadingTips` |

### Hành vi

- **Thanh chạy đều, KHÔNG theo tiến độ load thật** (chọn ngày 22/10/2026 để capy chạy một nhịp, không giật): 0 → 100% trong `fillSeconds` = 2,5s. Dưới 0,5% thì ẩn phần Fill.
- **Thanh tính giờ bằng `LoadingClock`**: mỗi khung hình chỉ tính tối đa 1/30 giây. Khung bị khựng (đang nạp scene, vừa bấm Play trong Editor) thì thanh và capy chậm lại một chút, không nhảy cóc để bù. Bản build ít khựng hơn trong Editor nhiều.
- **Load thật chạy ngầm, các step chạy song song** để MainMenu được nạp ngay từ khung đầu và xong trước khi thanh chạy hết. Trước đây step chạy lần lượt: MainMenu tới giây 1,8 mới bắt đầu nạp, làm đoạn cuối thanh khựng rồi đứng chờ ở 99%. Có 3 step: khởi tạo (giả, 0.6s), tải asset (giả, 1.2s), kết nối server (giả, 0.5s) song song với `LoadSceneAsync("MainMenu")`. Phần này chỉ quyết định lúc nào thanh được tới 100%: thanh lên tới `holdAt` = 99% mà load chưa xong thì dừng lại chờ (capy chạy chậm tại chỗ). Sau này có Addressables hay server thật thì viết class cài `ILoadStep` rồi thay vào `Start()` của controller.
- **Capy chạy trên đầu Fill**, chân cách mép trên thanh 8px. Flipbook 12 frame, 12.5 fps (80ms/frame). Độ nảy và co giãn tính bằng công thức theo vị trí liên tục trong vòng chạy, nên mượt ở mọi tốc độ khung hình. Ô **`style`** trên `Bar/Capy` chọn kiểu, đổi được ngay lúc đang Play để so:
  - **Hop** (mặc định): mỗi vòng một cú nhảy theo trọng lực. Đường bay là parabol từ giữa frame 03 (`takeoffFrame` 3.5) tới giữa frame 09 (`landFrame` 9.5), đỉnh 36px: lên chậm dần, lơ lửng ở đỉnh, rơi nhanh dần. Chạm đất thì dẹt 5% rồi bật lại trong 1,5 frame. Trước khi rời đất nhún lấy đà 2,5%. Khi bay nhanh thì dài ra 3%, ở đỉnh thì về bình thường.
  - **Trot**: mỗi vòng nhún nhẹ 2 nhịp, cao 6px, dẹt 3% lúc chạm đất. `trotPhase` dịch nhịp nhún cho khớp lúc chân chạm đất.
  - **None**: không nảy thêm, chỉ còn độ bay vẽ sẵn trong ảnh.
  - Ô `squashStretch` tắt co giãn cho mọi kiểu.
  - Bảng độ nhảy theo từng frame của tài liệu (0 / 0 / 0 / 8 / 22 / 36 / 24 / 6 / 0…) không còn dùng. Nối các điểm đó bằng đường thẳng cho ra cú nhảy gãy góc, trông không tự nhiên. Thanh đứng thì capy chạy chậm tại chỗ (0.4×), thanh chạy nhanh thì 1.5×. Với thanh chạy đều 2,5s thì capy chạy khoảng 1.13×.
- **Sheet cũ 4 frame bị giật** (22/10/2026): bốn tư thế khác nhau quá xa, thân không đứng cùng chỗ trong từng ô, độ bay vẽ sẵn đổi tức thì. Bản v3 sửa ở phía ảnh: 12 frame xếp sao cho hai frame liền nhau khác nhau ít nhất, thân căn cùng chỗ (tâm x = 256, đất y = 480).
- **Dòng trạng thái dưới thanh** bốc ngẫu nhiên từ `statusLines` và **tự đổi mỗi 1,2 giây** (`statusIntervalSeconds`), không lặp lại câu vừa hiện. Xong hết thì đứng ở `Sẵn sàng!`.
- **Câu Mẹo** bốc ngẫu nhiên từ `tips` khi mở màn, **mỗi lần chạm/click màn hình thì đổi câu khác**. Hai dòng chữ đều mờ đi rồi hiện lại trong 0,15s khi đổi.
- **Màn hiện ít nhất bằng `fillSeconds`** (2,5s), dù máy load nhanh. Sau `Sẵn sàng!` chờ 0,3s (`readyHoldSeconds`) rồi chuyển thẳng sang MainMenu. Trong lúc Unity bật MainMenu, màn Loading đứng yên ở 100%. MainMenu không phải sửa gì.
- **Version** lấy từ `Application.version` (Player Settings ▸ Version), hiện `v0.1.0`.
- `AppBootstrapper` bỏ qua scene có `LoadingScreenController`. Thiếu chốt này thì nó dựng nhầm bộ manager ván đấu ngay trong màn Loading.

### Khác với tài liệu bàn giao

- **Dòng dưới thanh không đổi theo giai đoạn** mà đổi theo thời gian, theo yêu cầu 22/10/2026. Vì thế `ILoadStep` không còn trường `Label`.
- **Thanh không vẽ theo tiến độ thật**, trong khi tài liệu muốn thanh "lúc nhanh lúc chậm theo tiến độ thật". `ILoadStep` bỏ luôn `Weight`, còn `minDisplaySeconds` được thay bằng `fillSeconds`.
- **Ảnh để ở `Assets/Sprites/UI/Loading/`** cho cùng chỗ với ảnh màn hình chính, không phải `Assets/Art/Loading/`. 
- **Dùng 12 file frame lẻ thay cho `Capy_Run_Sheet`** (tài liệu dặn chỉ dùng sheet). Lần đầu, builder cắt lại sheet đã có sprite cũ (tên Capy_Run_1..4) bằng `TextureImporter.spritesheet`, và frame 01 bị mất fileID: trong scene nó là tham chiếu rỗng, nên cứ mỗi vòng chạy lại hiện một khung ô vuông trắng. Unity 2022 không cho đặt ID qua `SpriteMetaData`, còn sprite đơn thì luôn có ID cố định. Bộ nhớ gần như bằng nhau, và Loading chỉ có một Image capy nên số draw call cũng không đổi. Sheet gốc vẫn nằm trong gói `Downloads/Coinpybara_LoadingScreen_v3`, sheet 4 frame cũ nằm trong gói v2. Package 2D Sprite (cài ngày 22/10/2026) không bắt buộc cho màn này.
- **Font Baloo 2** (22/10/2026): Bold làm chữ thường, ExtraBold cho chữ in đậm, áp cho **cả game** chứ không riêng màn Loading. Xem mục Font bên dưới.
- **Nén ảnh theo quy ước có sẵn của builder**, chưa đặt ASTC riêng cho Android/iOS.
- **Không mờ dần sang MainMenu** (tài liệu muốn fade 0,4s). Bản đầu có lớp phủ navy mờ lên rồi mờ đi, nhưng người chơi thấy một màn xanh trơn ít nhất 0,8s ở giữa hai scene. Ngày 22/10/2026 đã chọn chuyển thẳng, bỏ `ScreenFader`.

### Font

Từ 22/10/2026 cả game dùng **Baloo 2** (giấy phép OFL, file `Assets/Fonts/Baloo2-OFL.txt` phải đi kèm bản build). Chạy **Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ** (`FontBuilder.cs`):

- **Giữ nguyên `Coinpybara SDF.asset`** (cùng GUID), chỉ thay file `.ttf` gốc bên trong. Cả 173 chỗ trỏ tới nó (Gameplay 90, MainMenu 44, Loading, prefab Hướng dẫn) cùng material viền navy tự đổi theo, không phải chạy lại builder nào.
- **Chữ thường dùng `Baloo2-Bold.ttf`. Chữ in đậm** (`FontStyles.Bold`, gần như mọi nhãn và nút) dùng `Baloo2-ExtraBold.ttf` qua asset `Coinpybara SDF ExtraBold.asset`, gắn vào ô 700 của bảng độ đậm. TMP dùng nét đậm thật thay cho kiểu phình nét giả, viền navy vẫn giữ.
- Công cụ cập nhật cả **thông số dòng** (chiều cao dòng, ascender…) theo Baloo 2. Inspector của TMP không làm việc này khi đổi Source Font File, nên đừng đổi font bằng tay ở đó.
- **Baloo 2 có dòng cao hơn Liberation Sans** (chừa chỗ cho dấu). Chữ nào nằm sát mép khung có thể bị lệch lên/xuống hoặc tràn. Gặp chỗ nào lệch thì báo, sửa trong builder tương ứng.
- Đổi sang font khác: bỏ `.ttf` vào `Assets/Fonts/`, sửa `RegularTtf` / `BoldTtf` đầu `FontBuilder.cs`, chạy lại menu.

### Chỉnh

- Số bố cục: đầu `LoadingBuilder.cs`, rồi chạy lại menu.
- Tốc độ, thời gian, trọng số: Inspector của `LoadingScreenController` (trên `[Canvas_Loading]`), `LoadingBarView` (trên `Bar`), `CapyRunner` (trên `Bar/Capy`). Chỉnh trong scene sẽ mất khi chạy lại menu. Muốn giữ thì đổi giá trị mặc định trong script.
- Ảnh nền (22/10/2026): `BG_Loading` và `BG_MainMenu` được thay bằng bản 7680×4320, cùng bố cục với bản 1920×1080 cũ nên không phải căn lại gì. Unity nạp ở cỡ tối đa 2048 (Max Size trong import), nên trong game ảnh vẫn rộng 2048px. Muốn nét hơn trên màn 2K/4K thì nâng Max Size lên 4096, đổi lại tốn gấp khoảng 4 lần bộ nhớ.
- Logo: `Logo.png`, hiện rộng 640px, cao theo tỉ lệ ảnh (273px), cách mép trên 40px, tức y 40–313, nằm gọn trên mái quầy đấu giá của ảnh nền. Rộng 760px thì chữ đè lên mép mái. Đổi logo thì chép đè `Logo.png` rồi chạy lại menu. Đổi cỡ, vị trí ở `LogoWidth` / `LogoTop` đầu `LoadingBuilder.cs`.

### Còn treo

- Chưa chạy thử trong Unity.
- Các step thật (Addressables, server).

---

## Phụ lục 18: hoạt ảnh nhóm A, những chỗ người chơi bị mất thông tin — 28/10/2026

Trước đợt này có bốn chỗ trong ván đấu mà người chơi không thấy chuyện gì vừa xảy ra: xu đổi chủ, tượng bị phá hoặc bị cướp, tung đồng xu, và vào/ra tù. Con số hay mô hình chỉ đổi phụt một cái.

### Dựng

Chạy **Coinpybara ▸ Dựng hiệu ứng ván đấu** trong scene `Gameplay` (cần chạy **Dựng sân đấu** trước để có Main Camera). Menu này **chỉ** tạo hoặc cập nhật:

| Ở đâu | Là gì |
| :--- | :--- |
| `[GameFX]` (gốc scene) | `ArenaFx`, `CoinFlowView`, `CoinFlip3DView`, `JailCageView`. Mọi thông số chỉnh trong Inspector của object này |
| `Main Camera/FlipCoin` | Đồng xu 3D nằm cạnh `DiceCube`: thân vàng, mỗi mặt một đĩa vàng sậm và chữ **SẤP** / **NGỬA** |
| `Assets/Materials/Arena/` | `Arena_CoinGold`, `Arena_CoinGoldDark`, `Arena_JailBars` |

Menu không đụng tới Canvas hay sân đấu. Chạy lại **Dựng sân đấu** hoặc **Dựng Canvas UI** sau đó cũng không làm mất phần này.

### Asset lấy từ dự án khác

| Asset | Từ đâu | Dùng cho |
| :--- | :--- | :--- |
| `Assets/Plugins/JMO Assets/Cartoon FX Remaster/` | `arrow_plus`, gói **Cartoon FX Remaster FREE** (bỏ phần Demo) | Khói tượng vỡ (`CFXR Magic Poof`), loé khi tượng bị cướp đáp xuống và khi ra tù (`CFXR3 Hit Light B (Air)`), bụi khi lồng đập xuống (`CFXR2 Ground Hit`) |
| `Assets/Resources/UI/Icon_Coin.png` | `Block Crush/Assets/Art/Sprites/icon_coin.png` | Đồng xu bay giữa các bảng |

Muốn đổi hiệu ứng thì kéo prefab khác vào 4 ô của `ArenaFx`. Ô nào để trống thì hoạt ảnh vẫn chạy, chỉ thiếu phần hạt.

### 1. Xu bay — `CoinFlowView` + `PlayerSlotUI`

- **Không cần logic báo "ai trả cho ai".** Mọi hiệu ứng chuyển xu đều trừ người này rồi cộng người kia trong **cùng một frame**. `CoinFlowView` gom thay đổi xu của một frame lại rồi ghép người mất với người được. Phần dư thì đi từ ngân hàng ra hoặc về ngân hàng, tức tâm sân chiếu lên màn hình: lương đầu vòng, Mưa tiền, trả tiền đấu giá.
- Mỗi luồng vẽ tối đa 6 đồng (`maxCoinsPerFlow`). Các đồng bay vòng cung và cách nhau 0,07s.
- **Bảng góc:** bị trừ thì số xu đếm xuống ngay. Được cộng thì **chờ đồng xu đầu tiên bay tới** (`CoinFlowView.ArrivalDelay`) rồi mới đếm lên, nảy một nhịp, và chữ **+N** xanh / **-N** đỏ bay lên rồi mờ đi. Mấy lần đổi liền nhau trong một frame (ví dụ Từ thiện) gộp thành một lần đếm.
- Xu bay có giữ `PresentationGate` (khoảng 1s), nên lượt sau không chen vào giữa.
- Không có `CoinFlowView` trong scene thì bảng vẫn đếm và vẫn có chữ ±N, chỉ là không có xu bay.

### 2. Mất bảo vật — `Player3DStation`

- **Bị phá** (Phá két, Huỷ giao dịch, Thao túng thị trường, Công tắc tự huỷ): tượng rung và nháy đỏ 3 nhịp (0,45s), bẹp xuống rồi biến mất kèm khói. **Ô khay giữ màu tới khi tượng vỡ xong.** Nếu tắt ngay thì kết quả lộ ra trước hoạt ảnh.
- **Bị cướp:** chính con tượng của người mất được tách khỏi khay, bay vòng cung sang ô của người cướp và xoay 2 vòng (0,9s). Đáp xuống thì loé sáng, rồi tượng của khay người cướp nảy lên. Nếu khay người cướp đã có mô hình đó thì vẫn nảy lên con khác, đúng luật không trùng.
- Người cướp **đã có sẵn** bảo vật số đó thì `AddRelic` trả false và không ai nhận con tượng đang bay. Frame sau nó nổ khói tại chỗ.
- Cả hai hoạt ảnh đều giữ `PresentationGate`. Thông số nằm ở mục **Mat bao vat** / **Bi cuop** trong Inspector của từng station.

### 3. Đồng xu 3D — `CoinFlipManager` + `CoinFlip3DView`

- Tách thành hai mốc giống xúc xắc (Phụ lục 6):

| Sự kiện | Lúc nào | Ai nghe |
|---|---|---|
| `OnCoinFlipStarted(player, side)` | đồng xu bắt đầu bay | `CoinFlip3DView` |
| `OnCoinFlipResult(player, side)` | sau `revealDelay` = 2,0s, đồng xu đã thu về | `DiceResultView` |

- Trước đây bảng kết quả hô SẤP/NGỬA ngay lúc tung. Hiệu ứng của thẻ (cướp 3 xu, đi tù) vẫn nổ ở mốc 2,3s như cũ (`DiceShowSeconds`).
- Hoạt ảnh gồm: bật ra 0,15s → tung lên và lật 5 vòng quanh trục ngang, chậm dần (1,0s) → chạm "đất", nảy cỡ và lắc lư (0,3s) → giữ 0,4s → thu về. Tổng 2,0s. **Đổi tổng thời gian thì đổi `revealDelay` theo**, và giữ nó dưới 2,3s.
- Mặt SẤP hướng về camera khi xoay (0,0,0), mặt NGỬA khi xoay X 180°.
- Đồng xu đường kính 1,0 và tung cao 0,35, vì ở khoảng cách 4 với FOV 30 thì nửa khung hình chỉ cao khoảng 1,07. Tung cao hơn khoảng 0,5 là đồng xu bay ra khỏi màn hình.

### 4. Lồng tù — `JailCageView`

- **Vào tù** (đầu vòng, lúc `IsInJail` bật): lồng rơi tự do từ cao 7 xuống, nảy và bẹp nhẹ, bụi bung ra.
- **Bị bỏ lượt:** lồng rung ngang, con `Model` của capy lắc đầu.
- **Ra tù:** lồng nhấc bổng lên và thu nhỏ, loé sáng, capy nhảy cẫng.
- Lồng dựng lúc chạy bằng khối có sẵn (10 song, 2 vành, nắp), **cỡ đo theo chính con capy kể cả mây**, và là con của capy. Collider bị gỡ hết, để lồng không chắn tia chạm.
- Đang ở tù thì capy **đứng yên**: tắt `TapToMove` / `CapyWander`, ra tù thì bật lại. Bỏ tick `lockMovement` nếu muốn capy vẫn đi được.
- Hoạt ảnh của cùng một người **xếp hàng chứ không cắt ngang**. `StopCoroutine` giữa chừng thì khối `finally` không chạy, chốt `PresentationGate` sẽ bị kẹt.
- **Bảng góc** chuyển sang xám đen (và ngược lại) trong 0,45s (`jailFadeSeconds`), không còn đổi phụt. Nền cam "sắp đi tù" cũng chuyển dần như vậy.

### Còn treo

- Chưa chạy thử trong Unity, mới chỉ biên dịch kiểm tra bằng Roslyn.
- `DiceResultView` vẫn hiện số ngay khi gặp `OnUtilityDiceRolled` (xúc xắc phụ của thẻ Cơ hội và minigame), tức lúc cục xúc xắc còn đang lăn. Lỗi này có từ trước, cùng kiểu lỗi đồng xu vừa sửa, chưa động vào.
- Chữ trên mặt đồng xu là chữ tạm. Có ảnh mặt đồng xu riêng thì thay vào `Face_Sap_*` / `Face_Ngua_*`.

---

## Phụ lục 19: ném xúc xắc từ bảng góc ra sân — 28/10/2026

Cục xúc xắc không còn hiện to giữa màn hình nữa. Tới lượt ai tung thì nó **bay ra từ bảng góc của người đó**, hạ xuống sân, **lật 2–3 vòng trên bàn** chậm dần, bập bênh một nhịp rồi nằm yên với **mặt kết quả ngửa lên trên**. Người chơi đọc kết quả trên chính mặt xúc xắc (lựa chọn "chỉ nằm trên sân").

Không phải chạy lại builder nào. `Dice3DView` vẫn nằm trên `[Canvas_TabletopUI]`, và `DiceCube` dưới Main Camera giờ chỉ còn là **khuôn**, được nhân bản một lần ra sân.

### Có thật sự ngẫu nhiên không

- **Ván thường:** `DiceManager.RollD6()` gọi `Random.Range(1, 7)`, mỗi mặt có xác suất đều 1/6. Không có chỗ nào cố định seed. Bot và người chơi dùng chung một hàm.
- **Màn Hướng dẫn có dẫn dắt:** kết quả lấy từ `scriptedDice` (định sẵn có chủ ý). Hết số định sẵn thì quay về ngẫu nhiên. Hàng đợi này không rò sang ván thường, vì mỗi lần vào Gameplay là một `DiceManager` mới.
- **Con số được bốc trước, hoạt ảnh chạy sau.** Hoạt ảnh chỉ diễn lại con số đã bốc, nên giữ nguyên được kịch bản Hướng dẫn và nhịp 2,3s của ván.

### Vì sao vẽ sẵn, không dùng vật lý

Bản đầu chạy vật lý thật trong một sân ảo rồi phát lại. Chạy thử thì xúc xắc văng ra ngoài bàn và giật. Nó được ném từ tận chỗ gần camera, chạm sân với vận tốc khoảng 25 đơn vị/giây, gần như không lần ném nào kịp nằm yên, và nảy qua được tường ảo cao 1,2. Hỏng hết 16 lần thử thì code phát lại một cú ném dở dang rồi giật về tư thế nằm.

Ngày 28/10/2026 user chọn **ném nhẹ, vẽ sẵn, lật khoảng 2–3 vòng trên bàn**. Vẽ sẵn thì lần nào cũng đúng số vòng, không bao giờ rời bàn, và không phải chỉnh số vật lý mò mẫm.

### Cách vẽ

1. **Bay ra:** xúc xắc hiện ra trên đường ngắm từ camera qua tâm bảng góc của người tung, cách camera 10 (`appearDistance`). Canvas vẽ đè lên cảnh 3D, nên xúc xắc như chui ra từ sau bảng góc. Nó bung từ 30% lên đủ cỡ trong 0,15s, rồi bay theo đường cong Hermite xuống điểm chạm sân trong 0,45s (`airSeconds`). Lúc bay, nó xoay cùng chiều và cùng tốc độ với vòng lật đầu, cộng một cú lắc tắt dần về 0 đúng lúc chạm sân. Vì vậy chỗ nối giữa bay và lật không giật. Không góc nào của khối được cắm xuống sàn.
2. **Lật:** mỗi vòng lật là xoay đúng 90° quanh **cạnh đáy phía trước**. Tâm khối đi một vòng cung lên rồi xuống và tiến thêm đúng một cạnh, giống khối lập phương thật lăn. Số vòng ngẫu nhiên 2–3 (`tipCount`). Vòng đầu mất 0,2s, mỗi vòng sau chậm hơn 1,3 lần, vòng cuối chậm hẳn lại.
3. **Bập bênh:** nhấc ngược lên 7° trên cạnh vừa lật qua rồi đổ xuống nằm yên (0,18s).
4. **Ra đúng số:** dựng tư thế **cuối** trước (mặt kết quả ngửa lên, cạnh thẳng theo hướng lăn, xoay ngẫu nhiên một trong 4 hướng quanh trục đứng), rồi lùi ngược số vòng lật để ra tư thế lúc chạm sân.

Tổng thời gian từ lúc ném tới lúc nằm yên khoảng 1,1–1,45s, dưới mốc lộ kết quả 2,3s.

### Đường lăn

- **Điểm chạm sân** nằm trên đoạn từ tâm sân tới góc sân phía người tung, ở 60% (`landTowardCorner`), lệch ngẫu nhiên trong bán kính 0,8. Góc sân phía người tung là chỗ đường ngắm qua bảng góc cắt mặt sân, kéo vào trong sân.
- **Hướng lăn** là về phía tâm sân, lệch ngẫu nhiên tới ±30°.
- Cả đoạn lăn phải nằm trong sân (cách mép 0,7), không đè lên chồng bài hay lá bài (nới 0,2), và không xuyên qua capy (bán kính 0,8). Không đạt thì bốc đường khác, tối đa 30 lần. Từ lần thứ 11 trở đi cho phép lăn chéo hoặc lăn ngang hẳn, vì lá bài nằm giữa sân thì đường thẳng về tâm luôn bị chặn. Hết 30 lần thì dùng đường cuối và ghi cảnh báo vào Console.
- Cỡ xúc xắc trên sân là **1,2** (`diceSize`). Nhìn từ camera nó to khoảng 85–95px.

### Nhịp

- Xúc xắc nằm yên **ít nhất 0,6s**, và luôn **tới sau mốc lộ kết quả** (`DiceManager.diceShowSeconds` = 2,3s) thêm 0,4s, rồi thu về trong 0,2s. Tổng khoảng 2,9s.
- **Tung nhiều lần liên tiếp:** cục trước thu về xong thì cục sau mới bay ra. Nếu đã có lượt tung đang chờ (người chơi bấm nhanh), cục trước thu về sớm, nhưng không trước mốc lộ kết quả.
- Cả chuỗi ném giữ `PresentationGate` như trước.

### Bảng số giữa màn hình

`DiceResultView` có thêm ô **`showDiceResults`**, mặc định **tắt**: xúc xắc không còn hiện bảng số. Đồng xu vẫn hiện bảng SẤP/NGỬA. Nếu bật lại thì lưu ý: xúc xắc phụ (`OnUtilityDiceRolled`) sẽ lộ số ngay lúc vừa ném.

### Chỉnh

- Mọi thông số nằm trong Inspector của `Dice3DView` trên `[Canvas_TabletopUI]`. Các ô này mất khi chạy lại **Dựng Canvas UI**. Muốn giữ thì sửa giá trị mặc định trong script.
- **Sửa giá trị mặc định của ô nào thì phải đổi tên ô đó.** Scene đã lưu giá trị cũ, và giá trị trong scene luôn thắng giá trị trong code. Đó là lý do bản này không dùng lại tên ô nào của bản vật lý có giá trị khác.
- Cỡ và vị trí mặt sân được đọc thẳng từ `ArenaFloor` lúc chạy.

### Còn treo

- Chưa chạy thử bản vẽ sẵn trong Unity.
- Capy đi dạo trong lúc xúc xắc đang lăn thì phép kiểm "không xuyên capy" có thể trượt, vì nó dùng vị trí capy lúc ném.

### Cập nhật cuối ngày 28/10/2026: vật lý thả nhẹ (thay cho đường vẽ sẵn ở trên)

User chê đường vẽ sẵn "lăn theo một hướng, giả trân". Bản hiện tại dùng **vật lý thật nhưng thả nhẹ từ ngay trên bàn**, còn đường vẽ sẵn ở trên chỉ là **dự phòng**.

- **Bay ra (vẽ tay):** từ sau bảng góc tới điểm thả, cách mặt bàn 1,6–2,2, ở 75% đoạn từ tâm sân tới góc sân phía người tung, trong 0,4s (`carrySeconds`). Cuối đường khớp đúng vận tốc và độ xoay lúc thả.
- **Thả (vật lý, `DiceThrowPlanner`):**
  - Bốc trước một điểm đích có đường đi trống (không vướng chồng bài, lá bài, capy), rồi ném nhẹ về phía đó: ngang 3–5,5 đơn vị/giây, dọc −0,5 đến 1,5.
  - Xoay lật về phía trước 12–18 rad/s, cộng 2–6 rad/s xoay lệch ngẫu nhiên. Trọng lực 25, ma sát 0,7, nảy 0,25.
  - Mô phỏng chạy trong một scene vật lý riêng, xong thì phát lại. Xoay ruột xúc xắc để ra đúng con số đã bốc.
- **Điều kiện nhận một lần thả:**
  - Nằm yên trong 1,5s, nằm phẳng.
  - **Mặt trên đổi 2–4 lần kể từ lúc chạm bàn.**
  - Không đi sát mép, không vắt lên chồng bài hay lá bài, không xuyên capy.
  - Tối đa 40 lần thử, rải qua nhiều khung hình (mỗi khung tối đa 4 ms, `planBudgetMs`) để game không khựng. Hết lượt thử thì dùng đường vẽ sẵn.
- **Thống kê PhysX thật** (Unity 2022.3.62 chạy batchmode, 320 cú ném từ 4 góc):

| Bộ số | Không có lá bài giữa sân | Có lá bài giữa sân |
|---|---|---|
| Chốt dùng | đạt 320/320, 23% lần thử đạt, trung bình 4,4 lần thử | đạt 317/320, trung bình 8,3 lần thử |

  Mặt trên đổi 2 lần ở 88% cú ném, 3 lần ở 12%. Lăn 1,3s, nảy cao trung bình 0,5. Các bộ giảm trọng lực xuống 12–20 đều tệ hơn hẳn, vì xúc xắc lăn quá lâu, không kịp dừng.
- Mỗi lần ném ghi một dòng `[Dice3DView]` trong Console: đạt ở lần thử thứ mấy, lật mấy lần, các lần trước hỏng vì đâu.
- Bộ số nằm ở ô `throwPhysics` của `Dice3DView`. Sửa thì nên chạy lại thống kê.
- Chưa chạy thử trong ván.

**Sửa "ra mặt rồi lại nhấc lên" (28/10/2026):** sau vòng lật cuối, khoảng 12% cú ném (40/320 theo thống kê) còn dư đà, nên nhấc lên trên một cạnh hơn 3° rồi đổ ngược về. Đoạn nắn phẳng cuối cùng cũng có thể hạ xuống một nhịp bập bênh bị tưởng là đã dừng. Giờ `DiceThrowPlanner` cắt bản ghi ở **lần đầu xúc xắc nằm phẳng trên mặt cuối** (lệch dưới 2,5°, trượt chậm hơn 1,2 đơn vị/giây, ô `restTiltDegrees` / `restCutSpeed`). Phần bập bênh và lết sau đó bị bỏ, xúc xắc "cạch" xuống rồi đứng im. Lăn trung bình 1,11s thay vì 1,31s. Chỉ 1/637 cú không tìm được điểm cắt.

---

## Phụ lục 20: đồng xu cũng tung xuống bàn — 28/10/2026

Đồng xu không còn lật giữa màn hình nữa. Nó tung xuống bàn theo đúng kiểu xúc xắc ở Phụ lục 19: bay ra từ bảng góc của người tung, được tung **lên** ngay trên bàn, lật nhanh nhiều vòng trên không, rơi xuống, nảy, lắc lư rồi nằm phẳng với đúng mặt **SẤP / NGỬA** ngửa lên. Không phải chạy lại builder nào.

- **Phần ném dùng chung** nằm ở `TableThrowView`: mang ra từ bảng góc, thả bằng vật lý, dừng hình đúng lúc vừa nằm phẳng, nằm tới sau mốc lộ kết quả, thu về, xếp hàng. `Dice3DView` và `CoinFlip3DView` chỉ còn phần riêng: khuôn, bộ số, cách xoay ruột, đường dự phòng. Các ô cũ của `Dice3DView` giữ nguyên tên, nên giá trị trong scene không mất.
- **`DiceThrowPlanner` biết hai hình dạng:** khối lập phương và đồng xu (hình trụ lồi, mặt SẤP ở −Z, NGỬA ở +Z, khớp với `FlipCoin`). Đồng xu đếm số lần đổi mặt **tính cả lúc còn trên không**. Ra sai mặt thì lật ruột 180° quanh trục ngang.
- **Bộ số đồng xu** (`DiceThrowPlanner.Settings.CoinDefaults`, ô `coinPhysics` trên `CoinFlip3DView`):
  - Đường kính 1,4 (khuôn 1,0 phóng 1,4 lần), dày 0,17.
  - Thả cao 1,2–1,6, ở 85% đoạn từ tâm sân tới góc người tung.
  - Tung lên 3–5, ngang 1,5–3. Lật 16–26 rad/s.
  - Nảy 0,3, hãm xoay 4 sau khi chạm bàn.
- **Thống kê PhysX thật:** 320/320 cú đạt cả khi giữa sân trống lẫn khi có lá bài, trung bình 1,6–1,9 lần thử, mất khoảng 7 ms. Đổi mặt 2–5 lần, nằm yên sau khoảng 0,9s. Bộ số thử trước đó, rơi gần tâm hơn, chỉ đạt 217/320 khi có lá bài, vì đồng xu hay rơi lên lá bài.
- **Mốc lộ kết quả** là `CoinFlipManager.RevealDelay` (2,0s). Bảng SẤP/NGỬA giữa màn hình vẫn hiện như cũ.
- Hết lượt thử vật lý thì dùng đường vẽ sẵn: lật 4–7 nửa vòng, đáp phẳng, lắc lư nhẹ.
- Chưa chạy thử trong ván.

**Sửa "xoay mạnh giữa không trung rồi khựng lại mới rơi" (28/10/2026, cả xúc xắc lẫn đồng xu):**

- **Hãm xoay bật quá sớm.** `DiceThrowPlanner` coi khối "đã chạm bàn" theo độ cao tâm: đồng xu dưới 0,77, xúc xắc dưới 1,08. Nhưng đồng xu nằm phẳng thì tâm chỉ cách bàn 0,085, nên lực hãm xoay của mặt bàn (đồng xu mức 4) bật lên khi nó còn đang bay. Kết quả là đồng xu đang lật nhanh thì khựng giữa không trung rồi mới rơi. Giờ chạm bàn được xét theo **điểm thấp nhất của khối** (`LowestPointOffset`, tính đúng cho khối lập phương và hình trụ).
- **Đường bay ra phanh gấp.** Đường Hermite cũ đi nhanh ở giữa rồi phải chậm hẳn lại cho khớp vận tốc thả. Giờ đường bay (`TableThrowView.CarryPath`) là cong Bezier, tiếp tuyến cuối trùng hướng thả, tốc độ giảm đều như có sức cản không khí: `v(t) = vEnd + (vStart − vEnd)·(e^(−kt) − E)/(1 − E)`. Phần giảm tốc dồn về đầu đường, tới điểm thả thì vận tốc đúng bằng vận tốc thả. Nếu đường quá ngắn thì bay đều tay.
- **Thống kê sau khi sửa:**
  - Xúc xắc: đạt 320/320 khi giữa sân trống, 311/320 khi có lá bài. 9 cú còn lại dùng đường vẽ sẵn.
  - Đồng xu: đạt 320/320 ở cả hai trường hợp.

**Bỏ đoạn bay ra từ sau bảng góc, xúc xắc chỉ lăn 0–2 lần (28/10/2026):**

- **Vì sao bỏ:** tính bằng số thật thì đường ngắm qua bảng góc cách điểm thả 8–10 đơn vị theo phương ngang.
  - Bay vẽ tay (16–19 đơn vị trong 0,4s) thì phải giảm tốc từ khoảng 130 xuống 4,6 đơn vị/giây. Làm êm thế nào cũng vẫn thấy "xoay mạnh rồi khựng".
  - Bay liền mạch theo đường cầu vồng thì chạm bàn khoảng 18–22 đơn vị/giây, gần như bản đầu tiên bị văng.
  - User chọn **hiện ra ở mép bàn**.
- **Giờ:** khối hiện ra kèm một làn khói (`ArenaFx.throwAppear`, mặc định `CFXR Magic Poof`; chưa chạy lại menu thì dùng khói tượng vỡ) ngay tại điểm thả, phía trên góc sân của người tung. Nó bung từ 30% lên đủ cỡ trong 0,15s, còn vật lý chạy liền mạch từ đó. Đường dự phòng cũng xuất phát từ góc đó (cao 2,2, ô `fallbackPopHeight`).
- **Xúc xắc lăn 0–2 lần:** bộ số mới nằm ở ô **`diceToss`**, tên mới để scene không đè bộ số cũ 2–4 lần. Lực ném giữ như cũ. Thống kê: đạt 320/320 cả khi có lá bài lẫn không, trung bình 1,6–2,6 lần thử. Lăn 0 lần 19%, 1 lần 58%, 2 lần 24%. Đường dự phòng lật 1–2 vòng (ô `fallbackTips`).
- Đồng xu giữ bộ số cũ.
- **Chạy lại menu "Dựng hiệu ứng ván đấu"** để gán làn khói riêng. Không chạy thì vẫn có khói (mượn khói tượng vỡ).

**Quay lại ném từ bảng góc, nhẹ hơn, liền mạch (28/10/2026):**

- User chê kiểu "bung ra từ hư không" và kiểu "lần thật lần giả", rồi chọn quay lại ném từ góc nhưng nhẹ hơn.
- **Ném liền mạch:** vật lý chạy từ ngay sau bảng góc (trên đường ngắm qua bảng, cao 4 so với mặt bàn, ô `startHeight`) tới lúc nằm yên. Không còn đoạn bay vẽ tay, nên không phanh giữa không trung. Khối nấp sau bảng góc ở đủ cỡ rồi bay ra, không có khói.
- **Nhẹ hơn:**
  - Xúc xắc dùng trọng lực 16 (trước là 25), chạm bàn khoảng 14 đơn vị/giây. Bản đầu tiên bị văng chạm ở khoảng 25.
  - Đồng xu dùng trọng lực 20, chạm khoảng 16 và rơi vào sâu (0,3) để vượt qua capy đứng ở góc khi còn trên cao.
  - Sân ảo có gờ thấp 0,5 như gờ thật để đường bay vượt qua được. "Sát mép" chỉ xét sau khi đã chạm bàn.
- **Không còn lần thật lần giả:** hết lượt thử thì dùng lần vật lý khá nhất (`BestFallback`). Đường vẽ sẵn chỉ dùng khi không lần nào nằm yên trong sân.
- **Thống kê PhysX (100 cú mỗi trường hợp):**

| | Sân trống | Có lá bài | Lăn / lật | Tổng thời gian |
|---|---|---|---|---|
| Xúc xắc | 100/100 | 90/100 | lăn 0–2, đa số 1–2 | ~1,8s |
| Đồng xu | 100/100 | 89/100 | lật 5–8 lần trên không | ~1,5s |

- **Mốc hiện SẤP/NGỬA** lùi từ 2,0s sang **2,2s** (ô mới `coinRevealSeconds`), vẫn trước mốc hiệu ứng thẻ 2,3s.
- **Ô bộ số mới:** `diceThrow` (`DiceThrowPlanner.Settings.DiceDefaults`) và `coinThrow` (`CoinDefaults`). Đổi tên để giá trị cũ đã lưu trong scene không đè lên.

**Bake sẵn, phát nhanh hơn, lộ kết quả đúng lúc nằm yên (28/10/2026):** user thấy "hơi chậm" và chọn làm cả 3 việc.

1. **Bake sẵn:** menu **Coinpybara ▸ Bake cú ném xúc xắc + đồng xu** (`ThrowBakeMenu`, chạy trong preview scene nên không đụng scene đang mở) ghi `Assets/Resources/Throws/Dice.bytes` và `Coin.bytes`, định dạng nhị phân của `ThrowLibrary`.
   - Mỗi file có 120 cú cho mỗi góc màn hình, mỗi cú là dãy vị trí + góc xoay 50 Hz tính tới lúc vừa nằm phẳng. Lúc bake chỉ tính chồng bài, không tính capy hay lá bài.
   - Lúc chơi, `TableThrowView` bốc ngẫu nhiên một cú của đúng góc, loại những cú có đường đi xuyên capy hoặc đè lá bài (theo vị trí lúc đó), rồi phát lại. Không phải mô phỏng nên ném ngay. Điểm xuất phát thật (theo bảng góc trên màn hình đang chạy) lệch chút so với lúc bake (tỉ lệ màn hình 1,9), nên phần lệch được kéo dần về 0 trong 0,45s đầu (`startBlendSeconds`).
   - Không còn cú nào hợp thì mô phỏng tại chỗ như trước.
   - **Đổi bộ số, cỡ sân, góc camera hay bố cục bảng góc thì phải bake lại.**
   - Lần bake 28/10 (chạy ngầm bằng Unity, cùng bộ số mặc định): xúc xắc 480 cú, 1,84s, lăn 0/1/2 lần = 72/235/173; đồng xu 480 cú, 1,46s, lật 5–8 vòng. Hai file nặng 1,2 MB và 1 MB.
2. **Phát nhanh hơn 1,2 lần** (`playbackSpeed`).
3. **Lộ kết quả đúng lúc nằm yên:** `Core.ThrowSync`. View gọi `Begin` khi nhận cú ném và `Settled` khi khối nằm phẳng.
   - `DiceManager.WaitForDiceShown()` chờ xúc xắc nằm phẳng rồi thêm 0,15s. Nó thay cho mốc cố định 2,3s ở mọi chỗ tung: tìm bảo vật, `CardResolver.PromptRoll`, `MinigameManager.PromptRoll`. Chờ tối đa 4s.
   - `CoinFlipManager` lộ SẤP/NGỬA lúc đồng xu nằm phẳng (+0,15s). `WaitForCoinShown()` chờ tới lúc đó rồi thêm 0,35s cho người chơi đọc, trước khi hiệu ứng của thẻ chạy. Nó thay cho mốc cố định 2,2/2,3s ở các `PromptFlip`.
   - Khối nằm yên thêm 1,0s sau khi dừng (`holdAfterSettle`) rồi thu về.
   - Không có view thì không ai gọi `Begin`, bên chờ đi tiếp ngay.
   - `GameManager.StartNewMatch` gọi `ThrowSync.Reset()`.
   - **Kết quả:** xúc xắc lộ ở khoảng 1,7s thay vì 2,3s, đồng xu ở khoảng 1,4s thay vì 2,2s, và không còn khoảng chờ tính toán trước khi ném.

## Phụ lục 21: xúc xắc capy và đồng xu dán ảnh — 29/10/2026

Xúc xắc và đồng xu dùng bộ ảnh vẽ trong Figma (page `Coinpybara UI Assets`) thay cho khối trắng chấm cầu và đồng xu chữ SẤP/NGỬA. Ảnh nằm ở `Assets/Textures/Dice` và `Assets/Textures/Coin`.

- **Ghép mặt đồng xu (user chốt):** capy là **NGỬA** (+Z), quả quýt là **SẤP** (−Z), đúng như tài liệu kèm ảnh. Lưu ý tên dễ nhầm: trong code `CoinSide.Heads` là Sấp, nhưng file `Coin_Heads.png` lại là mặt capy, tức NGỬA. Luật chơi và enum giữ nguyên.
- **Mặt capy trên xúc xắc (user chốt):** để ngẫu nhiên như xúc xắc thật. Ra 1 thì mặt capy có thể nằm nghiêng hoặc ngược so với camera.
- **Code nằm ở `ThrowPieceSkin.cs`.** Nó đặt import settings cho 5 ảnh theo bảng trong tài liệu kèm ảnh, tạo material, và dựng mesh xúc xắc. `ArenaBuilder.BuildDice` và `GameFxBuilder.BuildCoin` gọi nó, nên chạy lại hai menu đó vẫn ra bản có texture.
- **Xúc xắc:**
  - Mesh `Assets/Meshes/Dice_AtlasCube.asset` là cube cạnh 1, 24 đỉnh. Mỗi mặt lấy một ô trên atlas 3×2.
  - Mặt trải theo `DiceThrowPlanner.FaceNormal` (1 ở +Y, 2 ở +Z, 3 ở +X, 4 ở −X, 5 ở −Z, 6 ở −Y). Không theo bảng của tài liệu (1 ở −Z), để thư viện cú ném đã bake vẫn đúng mặt.
  - Không dùng script `DiceAtlasUV` của tài liệu, vì UV đã nằm sẵn trong asset.
  - Material `Arena_DiceCapy`: URP Lit, metallic 0, smoothness 0,55. Normal map lấy từ `Dice_Height` (Create from Grayscale, Bumpiness 0,25) để chấm lõm vào.
  - Bỏ 21 chấm cầu. Material `Arena_DiceBody` và `Arena_DicePip` không còn được dùng.
- **Đồng xu:**
  - Giữ khung FlipCoin (trục Z, đường kính 1, dày 0,12), vì các cú ném bake theo đúng cỡ này.
  - Thân dán vân khía (`Arena_CoinEdge`, metallic 0,8).
  - Hai mặt là Quad dán ảnh (`Arena_CoinNgua`, `Arena_CoinSap`), Alpha Clipping 0,5, metallic 0,2, vì ảnh đã vẽ sẵn sáng tối. Hình tròn trên ảnh chiếm 492/512 px, nên Quad to hơn đường kính 4% để mép ảnh khít mép thân.
  - `Arena_CoinGold` và `Arena_CoinGoldDark` không còn được dùng.
- **Không thêm Rigidbody hay Collider** như tài liệu ghi: vật lý chạy riêng trong `DiceThrowPlanner`, còn khuôn dưới camera vẫn không có collider.
- **Áp vào scene:** chạy **Dựng sân đấu** (xúc xắc), rồi **Dựng hiệu ứng ván đấu** (đồng xu). Không cần bake lại cú ném.
- Chưa chạy thử trong Unity.

## Phụ lục 22: xúc xắc bo góc, chỉ phát cú bake — 03/11/2026

User chốt ba việc: bo góc xúc xắc cả hình lẫn khối vật lý, chỉ bake những cú không chạm lá bài và chồng bài, và bỏ hẳn đường vẽ sẵn. Ném xuyên capy thì không sao.

- **Bo góc:** `RoundedCubeMesh` dựng khối lập phương bo cạnh và góc, bán kính 8% cạnh (`DiceThrowPlanner.DiceRounding`).
  - Mesh hiển thị `Dice_AtlasCube` (216 đỉnh, 300 tam giác) và khối va chạm lúc bake (MeshCollider lồi) dùng cùng một hàm. Vì vậy lúc xúc xắc chống trên cạnh hay góc, hình vẫn chạm đúng mặt bàn.
  - Phần giữa mỗi mặt giữ nguyên toạ độ và UV của khối vuông, nên ảnh mặt không co. Dải bo lấy 8% mép ngoài của ô atlas, phần màu cam trơn.
- **Bake tránh chồng bài và chỗ lá bài:**
  - Vật cản lúc bake là chồng bài cộng chỗ lá bài nằm ở `CenterPoint`. Chỗ lá bài gộp cả hai hướng (thẻ thường dọc, thẻ Minigame xoay 90°), thành hình vuông 3,2 × 3,2 giữa bàn. Lá bài đang tắt trong scene vẫn đo được, vì kích thước tính từ mesh.
  - Cú nào có hộp bao của khối đến gần vật cản dưới 0,1 thì bị loại (`Fail.HitObstacle`). Bay qua phía trên thì không tính.
  - Capy không còn được tính ở đâu nữa.
- **Lúc chơi chỉ bốc cú bake:** `TableThrowView` bốc ngẫu nhiên một cú của đúng góc, không lọc gì.
  - Bỏ mô phỏng tại chỗ (scene vật lý lúc chạy, `planBudgetMs`), bỏ "lần vật lý khá nhất", bỏ đường vẽ sẵn của cả xúc xắc lẫn đồng xu (`FallbackThrow`, các ô `fallback*`, `airSeconds`…).
  - Thiếu file bake, hoặc file còn là bản cũ (định dạng `ThrowLibrary` lên phiên bản 2), thì Console báo lỗi đỏ và lượt đó không ném. Code không throw exception, vì làm vậy thì `PresentationGate` bị kẹt và ván đứng.
- **Bộ số mới (thống kê PhysX thật, 120 cú mỗi bộ):** bộ cũ rơi ở 40% đoạn từ tâm ra góc, mà chỗ đó nằm trong vùng lá bài, nên đạt **0/200**. Giờ cả hai rơi sát góc người tung (`landTowardCorner` 1.1, lệch 0,5).

| | Đạt | Đạt mỗi lần thử | Lăn / lật | Thời gian |
|---|---|---|---|---|
| Xúc xắc bo góc, hãm 3/5 sau khi chạm bàn | 120/120 | 38% | lăn 0/1/2 lần = 33/78/9 | 1,74s |
| Đồng xu | 120/120 | 63% | lật 4–9 vòng | 1,38s |

  - Ô bộ số đổi tên thành `diceCornerThrow` và `coinCornerThrow`, để giá trị cũ trong scene không đè mặc định mới.
- **Áp vào scene:** chạy **Dựng sân đấu** (mesh bo góc), rồi **Bake cú ném xúc xắc + đồng xu** (phải bake lại).
- **Cần để ý khi chạy thử:** xúc xắc giờ nằm quanh (±2,9; ±2,9), gần chỗ capy đứng (±3,8; ±3,8). Có lúc nó sẽ nằm sát hoặc lấp sau con capy.
- Chưa chạy thử trong Unity.

## Phụ lục 23: sân khung đá và giao diện ván đấu theo Figma — 04/11/2026

Gói bàn giao `Downloads/Coinpybara_BanGiao` bản 2 (`HANDOFF.md`): sân khung đá lát `models/san_khung_da`, nền `BG_SanDau_V2.png`, và 21 frame Figma "Coinpybara Gameplay UI". Bản 1 (bàn gỗ có hốc, thư mục `_ban_cu`) không dùng.

**Chạy theo thứ tự (mở scene Gameplay):**

1. **Dựng sân đấu**: sân đá, mặt cỏ, bóng giả, nền, ô đá, ánh sáng, camera.
2. **Dựng Canvas UI**: toàn bộ HUD ván đấu.
3. **Dựng màn thắng**: cảnh bục 3D. Menu mới, priority 14. Chạy trước hay sau bước 2 đều được, hai bên tự nối nhau.
4. **Dựng hiệu ứng ván đấu**: xu bay đổi sang icon `Icon_Xu` của Figma.
5. **Dựng dữ liệu Hướng dẫn**: dựng lại prefab lớp phủ Hướng dẫn và prefab nút cài đặt `InGameMenu`. Màn chơi nào đã có thì giữ nguyên.
6. **Bake cú ném xúc xắc + đồng xu**: bắt buộc chạy lại, vì camera đổi và có thêm 4 cột đá làm vật cản.

**Asset đã chép vào project:**

| Chỗ | Nội dung |
|---|---|
| `Assets/Meshes/SanKhungDa/` | `SanDau_KhungDa.fbx`, `O_BaoVat_Da.fbx`. Không để trong `Assets/Model`, vì menu thư viện tượng sẽ biến mọi FBX trong đó thành tượng. Builder tách ô ra `O_BaoVat_Vien.asset` (gờ) và `O_BaoVat_Nen.asset` (nền ô). |
| `Assets/Textures/Arena/` | `Co_San`, `Da_Lat`, `Da_Cot`, `Da_Tuong`, `BongGia_Ban` (bóng giả, builder tự vẽ) |
| `Assets/Sprites/Arena/BG_SanDau_V2.png` | Nền 4096×1738, nén ASTC 6x6 trên Android |
| `Assets/Sprites/UI/Gameplay/` | Icon trong ván (xu, tù, cảnh báo, đóng băng, thưởng, khoá, xúc xắc, bánh răng, quýt), mascot, huy chương, confetti. Thư mục con `Generated/` chứa hình vẽ lại theo spec Figma. |

Font Baloo 2, nút và khung `Frames_Bright`, texture xúc xắc và đồng xu đã có sẵn nên không chép lại.

### Sân đấu

- **Camera và nền:** camera cũ thật ra là camera Blender phóng 13/3 lần, cùng góc 50°, FOV 30° và cho ra cùng hình thang trong brief. Vì vậy sân được phóng `TableScale` = 13/3: khung 3,0 thành 13, đúng cỡ bàn cũ.
  - Mặt cỏ giữ ở y = 0,1 như mặt sàn cũ, nên lá bài, chồng bài, capy, xúc xắc không phải dời toạ độ.
  - Mặt cỏ của bàn đá chỉ thấp hơn mặt đá 0,15, trong khi bàn cũ thấp 0,4. Nên camera hạ xuống khoảng 0,25 để đứng đúng chỗ so với mặt đá như camera Blender (user chốt). Mọi số nằm ở các hằng `Bl*` và `TableScale` đầu `ArenaBuilder`.
- **Nền `[Background_SanDau]`:** Canvas Screen Space - Camera đặt cách camera 400. Ảnh cao bằng màn hình, canh giữa, giữ tỉ lệ (`AspectRatioFitter`), nên đổi tỉ lệ màn hình thì nền và sân vẫn khớp, chỉ hai bên bị cắt. Camera xoá bằng màu mép ảnh, nên màn rộng hơn tỉ lệ 2,36 sẽ hở hai bên một dải màu đó, không lộ skybox.
- **Unity nhập FBX:** đúng mét, trục Y lên, pháp tuyến khớp chiều mặt (đã thử batchmode). Riêng mô hình bị xoay 180° quanh trục đứng so với Blender, nên `SanKhungDa` xoay lại 180°.
- **`ArenaFloor` giờ là mặt cỏ của FBX** (đúng UV, `Co_San` phủ một lần), kèm BoxCollider mỏng. Mặt cỏ gốc trong FBX bị tắt. Sân chơi rộng 10,49 thay vì 10. Bốn gờ hộp `Ledge_*` cũ bị xoá.
- **Ô bảo vật** là `Relic_Cell` được sửa tại chỗ, giữ GUID: `CellBase` mang mesh gờ đá, `CellSocket` mang mesh nền ô, đặt ở mặt đá. Tượng đứng trên nền ô và thu nhỏ còn ×0,83 cho vừa ô mới (rộng 0,75, cách nhau 0,89).
  - Logic `Player3DStation` giữ nguyên: tới lượt thì gờ đá nhuộm màu ghế, ô có bảo vật mang màu ghế, tung hụt thì loé xám.
  - **Đổi (user chốt):** ô trống cũng mang màu ghế nhưng pha tối, qua `cellEmptyShadeColor` × `cellEmptyShade` 0,6. Không còn màu nâu cố định.
- **Bóng tiếp đất:** bóng giả `BongGia_Ban`, một tấm mờ dưới chân bàn (user chốt, bóng thật vẫn tắt). Muốn đổi độ nhoè thì xoá `BongGia_Ban.png` rồi chạy lại.
- **Ánh sáng theo ảnh mẫu:** nắng ấm cường độ 0,8, môi trường Trilight xanh nhạt (hằng `Sun*`, `Ambient*`). Cường độ quy đổi để cỏ ra đúng màu ảnh mẫu (xanh tươi). Đèn cũ trắng cường độ 2 nên capy, xúc xắc, đồng xu sẽ dịu hơn trước. Ánh sáng môi trường không nằm trong Undo.
- **Bake:** `ThrowBakeMenu` thêm 4 cột đá góc vào vật cản. Cột cao khoảng 2,5, đứng ngay đường ném từ sau bảng góc, nên hai góc gần có thể còn ít cú hơn. Xem số cú theo góc trong Console sau khi bake.

### Giao diện ván đấu

- **Hình vẽ lại theo spec** (`FigmaSkin`, `GameplaySkin`): chữ nhật bo góc, gradient dọc, viền, bóng đổ, bóng trong, vẽ gấp đôi rồi 9-slice. Ảnh chỉ vẽ lại khi thông số đổi. Chữ dùng chung material viền navy với màn hình chính. Chữ bảng đang ở tù dùng viền xám than; số hạng màn thắng dùng viền nâu.
- **Bảng góc, 6 trạng thái (`PlayerSlotUI`):**
  - Normal: nền theo màu ghế, avatar có viền trắng, chip xu.
  - Spotlight: vòng sáng màu ghế.
  - Timed / TimedUrgent: vạch thời gian giảm dần, chạy từ giữa cạnh trên theo chiều kim đồng hồ; sắp hết giờ thì đỏ và đập nhịp.
  - Warning: viền sọc cam/navy kèm biểu tượng cảnh báo.
  - Jail: nền xám, mờ dần trong 0,45 giây.
  - Các viền vẽ bằng `PerimeterBar` (mesh uGUI).
  - Nhãn trạng thái nằm dưới bảng ở hai ghế trên, trên bảng ở hai ghế dưới.
  - Chữ +N bay lên phía trong màn hình của chip xu.
- **Bỏ đồng hồ đặt giá riêng.** Ba đồng hồ của người chơi (đặt giá 18 giây, bảng mời tung 5 giây, Chợ đen 12 giây) cùng báo vào `PanelTimer` và hiện bằng vạch thời gian quanh bảng góc. Lấy theo frame RollPrompt và BlackMarket: hai frame này cũng bỏ số đếm.
  - Đang bị đếm giờ thì bảng nhấc lên trên lớp phủ tối (Canvas con, sort 5).
  - `BidTimerView` giờ chỉ chuyển nhịp đếm, không còn huy hiệu số.
- **Bảng tin:** mỗi dòng một viên thuốc, canh giữa, cách đỉnh 10. Dòng cũ mờ theo thứ tự 1 / 0,8 / 0,55. Nhãn `[...]` tô màu theo `EventTagColors`, dùng chung với nhật ký.
- **Nhật ký:** 356×520, neo phải-giữa, chữ trắng cỡ 20.
- **Thanh đấu giá** đổi cỡ theo lượt (`TabletopUIManager.LayoutAuctionBar`):
  - Lượt bot 680×106, một dòng chữ trắng.
  - Lượt bạn 900×186: dòng vàng bên trái, ô giá bên phải, thanh kéo với đoạn khoá có ổ khoá, núm là đồng xu.
  - Không đủ xu 900×142, chỉ còn nút Bỏ cuộc ở giữa.
- **Bảng mời tung:** lượt bạn 660×150, nút có icon xúc xắc (tung đồng xu thì icon xu); lượt bot 520×68, chỉ một dòng.
- **Kết quả đồng xu:** viền vàng, mặt đồng xu dùng chung ảnh với đồng xu 3D (`Coin_Tails` là quả quýt = SẤP, `Coin_Heads` là capy = NGỬA), tên người tung màu trắng.
- **Phóng to thẻ:** thêm bóng đổ và viên thuốc gợi ý. Thẻ chưa có ảnh hiện trên nền thẻ màu kem.
- **Chợ đen:** theo frame, bỏ dòng chi tiết và số đếm; giá ghi trên nút ("MUA - 3 XU").
- **Chọn đối thủ:** mỗi đối thủ một thẻ xanh, avatar trên nền màu ghế, tên và dòng "2/6 bảo vật • 7 xu". Câu hỏi tách thành tên thẻ và câu yêu cầu. API mới là `TargetSelectionUI.RequestPlayer`.
- **Máy gắp bảo vật và Huỷ giao dịch: bấm thẳng lên khay** (`TraySelectView`), không còn hàng nút số.
  - Màn hình tối đi, khay có ô sáng bo góc và khung vàng (`HoleMask`). Mỗi ô chọn được hiện một ô số đặt theo vị trí ô khay trên màn hình.
  - Máy gắp: khay của bạn, ô chưa có, màu vàng, gợi ý "Chọn 1 bảo vật chưa có để nhận ngay".
  - Huỷ giao dịch: khay đối thủ, ô đã có, màu đỏ (user chốt).
- **Màn thắng (`VictoryPodiumView` + cảnh `[Podium]`):**
  - Bục đá 3D đặt cách sân 500, có camera riêng vẽ vào RenderTexture.
  - Xếp hạng theo số bảo vật, bằng nhau thì so xu, vẫn bằng thì theo ghế (user chốt).
  - Capy của từng ghế đứng trên bục; số hạng và bảng tên màu ghế bám theo bục.
  - Bỏ nút Chơi lại, dòng tiêu đề và chữ "(BẠN)". Chạm bất kỳ đâu để về màn hình chính.
  - Canvas riêng sort 650 nên phủ lên cả nút cài đặt.
- **Nút cài đặt** thay nút MENU (`InGameMenu` + `DragToEdge`):
  - Nút tròn bánh răng mờ, kéo đi đâu cũng được, thả ra thì lùi về cạnh gần nhất, không né bảng góc (user chốt). Vị trí chỉ giữ trong ván đang chơi.
  - Bấm vào mở popup CÀI ĐẶT 1120×780 có nút × và RỜI TRẬN; RỜI TRẬN qua hộp hỏi "Về màn hình chính?" (user chốt).
  - Popup và hộp hỏi mở thì ván đứng yên.
- **Lớp phủ Hướng dẫn:**
  - Bỏ bàn tay chỉ. Ô `showHandPointer` trong dữ liệu màn chơi vẫn còn nhưng không còn tác dụng.
  - Nền tối khoét lỗ bo góc với khung nhấp nháy.
  - Bong bóng trắng viền xanh có mascot, ô nhắc làm sai màu hồng.
  - Ô sáng nằm trong thanh đấu giá thì bong bóng tránh cả thanh, để vẫn thấy giá và thanh kéo.
  - Popup và bảng kết quả theo Figma (confetti và huy chương khi thắng, mascot khi thua, dòng "+100 Quýt" có icon quýt), Canvas sort 650.
  - Đích `BidTimer` giờ trỏ vào bảng góc của bạn.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn, và đã vẽ thử các hình Figma trong một project tạm. Cần để ý khi chạy:

- Viền chữ navy dùng chung độ dày với màn hình chính (0,22), mảnh hơn trong Figma.
- Nền và sân có khớp ở 16:9 và 20:9 không.
- Cỏ có đúng độ tươi không.
- Hai góc gần sau khi bake lại còn bao nhiêu cú ném.
- Cây ở góc trên nền (HANDOFF mục 6) vẫn để nguyên.

### Sửa sau lần chạy thử đầu — 05/11/2026

User chạy thử: bàn mất độ dày, không thấy ảnh nền. Đọc Editor.log thấy thêm hai lỗi.

- **Mất độ dày và mất nền** có chung một nguyên nhân là `[3D_Tabletop]/Ground`, một khối xám 100 × 0,15 × 100 dựng tay từ hồi đầu, mặt trên ở y −0,175.
  - Trước đây nó nằm dưới sàn cũ nên không ai thấy.
  - Sân đá hạ chân xuống −1,57, nên khối này vùi mất tường đá dưới mép bàn và che luôn ảnh nền phía sau.
  - **Dựng sân đấu** giờ xoá nó, như xoá 4 gờ hộp. Mặt đất do `BG_SanDau_V2` vẽ.
- **Lỗi font khi chạy:** `UnassignedReferenceException: m_AtlasTextures of TMP_FontAsset`.
  - Atlas 1024² của font ExtraBold đầy ở khoảng 160 glyph. TMP mở atlas thứ hai trong bộ nhớ nhưng không lưu, nên lần sau nó thành tham chiếu rỗng.
  - Lỗi này có từ trước, giữa commit 5d78a2b và eaf3d75. Nó nổ ngay trong lúc bảng tin đo chữ, giữa `AuctionManager.Pass`, nên lượt đấu giá bị kẹt.
  - **Công cụ lẻ ▸ Đặt font chữ** giờ đặt cả hai font về một atlas 2048², tắt chế độ nhiều atlas, xoá ô atlas rỗng rồi làm mới glyph. Atlas 2048² chứa khoảng 400 glyph, đủ chữ Việt; lỡ đầy thì chỉ hiện ô vuông, không văng lỗi.
- **Bake xúc xắc** ra `Dice: 241 cú (theo góc 1, 120, 120, 0)`: hai góc gần gần như không còn cú nào.
  - Chạy lại vòng bake bằng PhysX trong project tạm thì thấy thủ phạm là 4 cột đá: bỏ cột khỏi vật cản thì cả 4 góc đều 30/30.
  - Xuất phát cao 5 thì được 18/30 và 28/30; cao 6 thì 30/30 cả bốn góc; giữ cao 4 mà đáp ×0,9 cũng 30/30.
  - User chọn **xuất phát cao 6**. `CanvasBuilder.WireDiceCube` ghi `startHeight` = 6 cho `Dice3DView`; đồng xu vẫn 4 và vẫn đủ 120 cú mỗi góc.
- **Thanh kéo giá lệch Figma** (`Gameplay_YourBid`), lộ ra ở lượt đầu đặt đúng giá sàn.
  - Đoạn khoá từng tính tới `mức tối thiểu − 1`. Khi đã có người đặt giá thì con số này trùng giá hiện tại. Lượt đầu thì nó về 0: mất đoạn xám, ổ khoá dồn ra mép trái.
  - Giờ đoạn xám luôn chạy **0 → giá hiện tại**. Lượt đầu, núm đứng ngay cuối đoạn xám; khi đã có người đặt thì núm cách đó 1 xu.
  - Figma vẽ đoạn cam ("Đoạn đã chọn") thành viên riêng, bắt đầu từ cuối đoạn xám, hai viên chạm đầu nhau. Slider của Unity luôn tô `fillRect` từ 0, nên bỏ `fillRect`. `TabletopUIManager.UpdateBidSliderFill` tự đặt neo `Fill`, gọi lúc đổi lượt và lúc kéo.
  - Núm có thêm bóng đổ như Figma (mờ 6, lệch xuống 3, #0A142E 45%). Bóng là hình tròn Ø40, bằng đĩa xu trong ảnh `Icon_Xu`.
    - Slider kéo dãn `Handle` theo chiều dọc, nên bóng và đồng xu nằm trong khung con `Knob` cố định 46×46.
  - Đã dựng lại thanh trong project thử và chụp hai trạng thái (túi 12 xu, giá 5, kéo tới 7; túi 2 xu, giá sàn 1). Đoạn xám ra 0,417, đoạn cam 0,417 → 0,583, khớp Figma (295,5 và 119 trên 710 px).
- **Thẻ Minigame phóng to bị lệch** lên góc trên-trái và tràn khỏi màn hình.
  - `CanvasBuilder` dựng `ZoomCardFace` bằng `Box(...)`, nên chốt xoay nằm ở góc trên-trái. `CardZoomView` xoay ảnh Minigame −90° quanh chính góc đó, nên cả tấm văng sang trái `ZoomCardGroup`. Thẻ dọc không xoay nên không lộ.
  - Giờ `ZoomCardFace` neo và chốt xoay ở giữa (0,5; 0,5), đúng như mục b) ở trên. `OfferCardFace` của Chợ Đen cũng sửa y như vậy. Ở đó lỗi chưa lộ ra vì Chợ Đen gặp Minigame thì cho cả bàn chơi luôn, không mời mua.
  - Bóng `ZoomCardGroup/Shadow` là khung dọc 540×900, nên thẻ ngang sẽ lòi bóng ra trên và dưới. Brief viết "lá được xoay 90°", nên bóng đi theo lá: `CardZoomView.FitShadow` nới ngang và thu dọc mỗi phía 180, thành khung 900×540 cùng tâm. Bóng không xoay, nên vẫn đổ xuống dưới như Figma.
  - Đã chụp lại bằng ảnh `MINI_01` trong project thử: thẻ ngang nằm giữa, bóng bao đúng khung.
- **Chạy lại theo thứ tự:** Dựng sân đấu → Công cụ lẻ ▸ Đặt font chữ → Dựng Canvas UI → Bake cú ném xúc xắc + đồng xu.
