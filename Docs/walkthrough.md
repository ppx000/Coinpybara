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

## Phụ lục 24: Cửa hàng, đợt 1 — 11/11/2026

Gói bàn giao `Downloads/Nguyễn Bảo Phú` (`HANDOFF_Coinpybara_Shop.md`, 86 PNG) và Figma `sISSPCzqzj7EnsoukcGmJp`, trang "Coinpybara Shop UI". Số đo, màu và bóng đọc thẳng từ Figma.

**Chia 3 đợt.** Đợt 1 gồm: header, 7 tab, Nổi bật, Nhân vật, Xúc xắc, Lưng thẻ, Xác nhận mua, Nhận được. Đợt 2 là gacha Rung Cây (Giới hạn, Kết quả, Thông tin, Lịch sử, Thiếu Ngọc). Đợt 3 là Nạp Ngọc.

**User chốt (11/11):**

1. Shop là scene riêng `Shop`, tải chồng lên màn hình chính (Additive). Khi shop mở, màn hình chính tắt hết, chỉ giữ Canvas đang chạy script. Đóng shop thì gỡ scene và dọn ảnh khỏi RAM.
2. Nạp Ngọc chưa làm IAP. Bấm gói là cộng Ngọc thẳng để test (đợt 3).
3. Chỉ nhân vật đổi trong ván, xúc xắc và lưng thẻ mới lưu trạng thái. Bot giữ nguyên nhân vật, trùng với người chơi cũng được.
4. Cây rung dùng rig tách lớp. Ra Bumblebara thì rụng quả vàng. Rung 10 lần thì rụng nhiều quả nhưng không đủ 10 (5–6 quả, để thành hằng số).
5. Tab Trang phục và Mặt thẻ vẫn hiện, bấm vào báo "sắp ra mắt".
6. Mặc định đang dùng: Capy Cá và xúc xắc Capy Cam. Thưởng Hướng dẫn: `dice_wood` = Gỗ Sồi, `capy_new_1` = Capy Gà, `cardback_1` = Bộ lưng Bạc Hà.
7. Dùng số mẫu của thiết kế, sửa được trong `Assets/Data/ShopCatalog.asset`. Quà 7 ngày đặt tạm 10/15/20/25/30/40/100 Quýt.
8. Nút ở panel xem trước đổi theo trạng thái:
   - Mua được: cam "MUA giá".
   - Thiếu Quýt: xám "MUA giá", không bấm được.
   - Đã có: xanh lá "TRANG BỊ".
   - Đang dùng: xám "ĐANG DÙNG".
   - Khoá: navy, ổ khoá kèm điều kiện.
9. Quà mỗi ngày: nhận xong thì nút xám "ĐÃ NHẬN" và hiện quà ngày mai. Lỡ một ngày thì chuỗi về ngày 1.

**Chạy:**

1. Mở scene Gameplay, chạy **Công cụ lẻ ▸ Gắn mô hình capy** (hoặc Dựng sân đấu). Bước này dựng thêm prefab và avatar cho Vịt và Capy Vịt, rồi ghi `Assets/Resources/CharacterModels.asset`.
2. Chạy **Dựng màn Cửa hàng** (menu mới, priority 24).
3. Mở MainMenu rồi Play. Nút Cửa hàng chỉ hiện sau khi xong Hướng dẫn.

**Ảnh:**

- `Assets/Sprites/UI/Shop/`: 40 PNG chép từ gói. Không chép ảnh chụp màn hình mẫu, ảnh component mẫu, sprite sheet cây (vẽ quả vàng cũ), `Tia sáng.png` (vẽ lại bằng code), `Gacha_BucMatOng` và `Fruit_CamVang`.
- Ảnh minh hoạ nhập dạng Sprite có mip, nén HQ, tối đa 512 (icon 256, nền 2048).
- Hình UI vẽ bằng `ShopSkin` ra `Generated/`:
  - Panel và thẻ vẽ cỡ nhỏ rồi 9-slice.
  - Nền ảnh có gradient dọc chỉ cắt ngang.
  - Quầng trong thẻ là một ảnh tròn dùng chung, kéo giãn.
  - Tia sáng vẽ đủ vòng 1520 (18 nan, mỗi nan 8,4°, cách 20°) để xoay được.
- `FigmaSkin` thêm: cắt lớp theo khung cha (`Clip`), gradient toả tròn (`WithRadial`), ellipse, nét icon bo đầu (`Lines`), đổi thư mục xuất (`Output`).

**Code:**

| File | Việc |
|---|---|
| `Scripts/Shop/ShopCatalog`, `ShopTypes` | Danh mục, 4 độ hiếm, 5 trạng thái, ID dùng chung (`ShopIds`) |
| `ShopService` | Mua, trang bị, quà mỗi ngày, đếm ngược ưu đãi |
| `PlayerProfile` | Thêm Ngọc, `TrySpendQuyt/Ngoc`, món đang dùng theo loại, ngày nhận quà, mốc ưu đãi. Xoá tiến trình cũng xoá các khoá mới |
| `ShopController`, `ShopTabView`, `ShopCatalogPage`, `ShopFeaturedPage`, `ShopItemSlot`, `ShopPreview`, `ShopConfirmPopup`, `ShopReceivedPopup` | Màn Cửa hàng |
| `ShopScene` | Mở / đóng Additive. Mở thẳng scene Shop thì nút ← chuyển hẳn về MainMenu |
| `EquippedCharacter`, `CharacterModelLibrary` | Mỗi khi nạp scene có `[3D_Tabletop]`: thay `Capy_0/Visual/Rider/Model` và capy ghế 0 trên bục (`VictoryPodiumView.ReplaceSeatModel`). `PlayerPalette.GetAvatar(0)` trả mặt nhân vật đang dùng |
| `Editor/ShopBuilder`, `ShopSkin` | Dựng scene, tạo danh mục lần đầu (chạy lại không ghi đè) |
| `MainMenuController` | Nút Cửa hàng mở shop, đóng shop thì làm mới số Quýt |
| `SceneOrder` | Thêm Shop vào Build Settings sau Gameplay |

**Chỗ tự quyết khi thiết kế không có số:**

- Capy Gà và Gỗ Sồi không có giá trong thiết kế, nên để khoá "Hướng dẫn". Người chơi xong Hướng dẫn sẽ có sẵn.
- Màu nhãn và sân khấu cho THƯỜNG / SỬ THI / HUYỀN THOẠI lấy từ bộ màu sẵn có trong file: xanh bạc hà, tím Huyền Bí, vàng −20%.
- −20% chỉ là nhãn. Giá ghi trong danh mục là giá bán thật.
- Nhãn MỚI ẩn khi đã có món.
- Mô tả của các món khác ngoài Capy Cá Sấu, Kẹo Dâu, Bạc Hà để trống, chờ điền.
- Khung 1920×1080 đặt giữa Canvas co giãn kiểu Expand, nên màn 20:9 lộ thêm nền hai bên.
- Đợt 1 mở vào tab Nổi bật (`startTab`), vì trang Giới hạn tới đợt 2 mới có.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn và vẽ thử 52 hình `ShopSkin` trong project tạm (`skinunity/shop_sheet.png`).

## Phụ lục 25: Cửa hàng, đợt 2 + 3 (Rung Cây, Nạp Ngọc) — 12/11/2026

Làm gộp đợt 2 (gacha Rung Cây: tab Giới hạn, Kết quả, Thông tin, Lịch sử, Thiếu Ngọc) và đợt 3 (Nạp Ngọc). Số đo đọc từ Figma các node `312:109` (trang sự kiện), `312:237` / `312:380` (popup), `312:489` (Kết quả), `316:751` (Thiếu Ngọc), `316:608` (Nạp Ngọc), `309:118` (rig cây).

**User chốt (12/11):**

1. Nhóm "Nhân vật thường 13%" gồm Capy Cá, Capy Gà, Capy Cá Sấu, chia đều. Capy Cá ai cũng có nên lần nào ra cũng đổi thành 300 Quýt.
2. Sự kiện 12 ngày tính từ ngày bắt đầu cố định trong `ShopCatalog.gachaStart`, mặc định `2026-11-12`. Giờ lấy ở một chỗ duy nhất là `ShopClock.Now` (giờ máy). Sau này có server thì chỉ cần thay chỗ đó. Quà mỗi ngày và đếm ngược ưu đãi cũng đã chuyển sang dùng `ShopClock`. **(Đổi 30/11/2026, lỗi 5.1–5.2: `ShopClock` nay là giờ máy chủ, theo giờ Việt Nam UTC+7. Cửa hàng, Nhiệm vụ, Chuỗi ngày, Rung Cây sang ngày lúc 0 giờ VN. Không có mạng thì không vào được game. Xem Phụ lục 60.)**
3. Hết sự kiện thì tab Giới hạn báo "sắp ra mắt" như Trang phục / Mặt thẻ. Shop mở vào tab Giới hạn khi sự kiện đang chạy, ngoài thời gian đó thì vào Nổi bật.
4. Nạp Ngọc chưa có IAP, bấm gói là cộng thẳng (`TopUpService.Purchase`, chỗ duy nhất phải thay khi làm thanh toán thật). Gói 100 được ×2 ở lần mua đầu, mua xong thì nhãn ẩn. Hai nút "Lịch sử nạp" / "Đặt giới hạn nạp" không dựng.
5. Lịch sử quay giữ 100 lượt gần nhất (`gachaHistoryMax`). Số #N vẫn đếm tiếp.

**Luật (đều sửa được trong `Assets/Data/ShopCatalog.asset`):**

- 100 Ngọc / lượt, 900 Ngọc / 10 lượt. Tỉ lệ theo trọng số: Bumblebara 2, nhân vật thường 13, +300 Quýt 8, +100 Quýt 22, +50 Quýt 55.
- Bảo hiểm: lượt thứ 50 tính từ lần ra Bumblebara gần nhất chắc chắn ra Bumblebara. Ra Bumblebara (kể cả ngẫu nhiên) thì bộ đếm về 0.
- Nhân vật thường đã có thì đổi 300 Quýt. Đã có Bumblebara thì lượt đó đổi 1.000 Quýt.
- Phần thưởng vào kho / ví ngay lúc quay. Header trừ Ngọc ngay, còn số Quýt chỉ cập nhật khi màn Kết quả hiện.
- Chữ trong popup Thông tin (tỉ lệ, "Còn N lượt nữa…", 4 dòng luật) và nhãn "CÒN N NGÀY" đều ghép từ số trong danh mục.

**Cây rung (`GachaTree`):** Than đứng yên. TanPivot xoay quanh điểm (320, 464) của tán, tương ứng (220, 270) trong Tree_Rig_Preview. Biên độ ±7°, lắc tắt dần trong 1,4 giây. 13 quả là con của tán, quả thứ 3 là quả vàng kim loại. Rung 1 lần rụng 1 quả, rung 10 lần rụng 5–6 quả (`tenFallMin/Max`). Có Bumblebara thì quả vàng nằm trong số quả rụng, không có thì chỉ rụng quả cam. Quả rơi theo trọng lực, nảy một lần trên bãi cỏ. Lá và lấp lánh bay ra từ tán. Bấm OK ở màn Kết quả thì quả mọc lại. Trong lúc rung có lớp `ChanCham` chặn mọi chạm.

**Chạy:** chạy lại **Dựng màn Cửa hàng**. Lần trước chưa chạy nên `ShopCatalog.asset` sẽ được tạo mới kèm 6 gói Ngọc. Nếu asset đã có từ trước thì 6 gói không tự thêm vào, phải xoá asset rồi dựng lại. Để thử gacha: bấm "+" cạnh Ngọc, nạp một gói rồi rung.

**Code mới:**

| File | Việc |
|---|---|
| `Shop/ShopClock` | Giờ "bây giờ" của Cửa hàng |
| `Shop/GachaService` (+ `TopUpService`) | Hạn sự kiện, quay, bảo hiểm, quy đổi, lịch sử (mã hoá trong PlayerPrefs); nạp Ngọc |
| `ShopLimitedPage`, `GachaTree` | Tab Giới hạn, cây rung |
| `GachaResultPopup`, `GachaResultCard` | Màn Kết quả: lưới 2×5, rung 1 lần thì 1 ô giữa lưới |
| `GachaInfoPopup`, `GachaHistoryRow` | Popup Thông tin chi tiết / Lịch sử quay (bảng cuộn) |
| `ShopNoGemsPopup` | Không đủ Ngọc → ĐÓNG / NẠP NGỌC |
| `ShopTopUpPage`, `ShopTopUpPack` | Màn Nạp Ngọc. Ẩn thanh tab và ô Quýt, tiêu đề đổi thành "NẠP NGỌC", lớp phủ tím. Nút ← quay về tab trước |
| `PlayerProfile` | Bộ đếm bảo hiểm, tổng lượt, lịch sử, gói đã mua. Xoá tiến trình cũng xoá các khoá này |
| `ShopController`, `ShopFeaturedPage` | Nối tab Giới hạn, chế độ Nạp Ngọc, popup. Banner Nổi bật nối thêm " · CÒN N NGÀY" |
| `Editor/ShopSkin`, `ShopBuilder` | 32 hình mới, dựng các khối trên |

**Chỗ tự quyết khi thiết kế không có:**

- Ra Bumblebara khi đã có: ô Kết quả vẫn kiểu vàng, nhãn "TRÙNG", dòng phụ "+1.000 Quýt". Lịch sử ghi "Quy đổi 1.000 Quýt" và tô vàng.
- Viền vàng 7px gắn cố định vào ô thứ 4 (gói PHỔ BIẾN) như thiết kế, không chạy theo dữ liệu.
- Dòng luật cuối ghi số ngày còn lại ("kết thúc sau N ngày"), không ghi tổng 12 ngày.
- Tài liệu bàn giao nói tán "phóng lên ~1,11 lần" khi nghiêng. Thật ra đó là ô bao của hình vuông 400 xoay 7° (445,8 = 400·(cos7° + sin7°)), không phải phóng to, nên code chỉ xoay.
- **Chưa làm:** bóng đổ mềm dưới từng quả trên tán (Figma `0 6 11 rgba(33,92,31,.38)`). uGUI không có bóng mờ theo hình ảnh, muốn có phải nướng thêm một ảnh bóng mờ của quả. Chờ user quyết.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn, 32 hình mới vẽ thử ok trong project tạm (`skinunity/shop_sheet2.png`).

---

## Phụ lục 26: màn Nhân vật — 23/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_Characters.md` và mockup `Docs/character-screen-mockup.dc.html`. Nút **Nhân vật** ở thanh dưới màn hình chính giờ mở một màn riêng: xem cả 6 capy (có và chưa có), xoay mô hình 3D, trang bị, biết cách nhận con chưa có và bấm một nút là tới đúng chỗ lấy. Nhân vật chỉ để trang trí, không có chỉ số.

**User chốt (23/11):**

1. Bỏ hai ô thống kê "Ván đã chơi cùng" / "Lần về nhất". Không dựng, để khoảng trống, nút chính vẫn ghim đáy panel.
2. Bumblebara khi sự kiện Rung Cây đã hết (và chưa có): vẫn hiện thẻ, nút xám **ĐÃ HẾT SỰ KIỆN** không bấm được, dòng Cách nhận "Rung Cây (sự kiện giới hạn) · đã kết thúc".
3. Trang phục: chỉ dựng 3 ô trống "Sắp ra mắt", chưa có logic.

**Thứ tự chạy menu:**

1. **Dựng sân đấu** (hoặc Công cụ lẻ ▸ Gắn mô hình capy) — cần `Resources/CharacterModels.asset`
2. **Dựng màn Cửa hàng** — cần `Assets/Data/ShopCatalog.asset`
3. **Dựng màn Nhân vật** (menu mới)
4. **Dựng màn hình chính** — nối nút Nhân vật, gắn `CapyStage` cho capy trên mây

**Kiến trúc** (đi theo Cửa hàng):

- Scene `Characters` tải chồng (Additive) lên MainMenu. Mở thì tắt các gốc của MainMenu như Cửa hàng; đóng thì gỡ scene, `Resources.UnloadUnusedAssets()`, làm mới màn chính. Mở thẳng scene trong Editor thì nút ← nạp hẳn MainMenu.
- Dữ liệu: các món `Character` trong `ShopCatalog.asset` theo đúng thứ tự danh mục. Trạng thái qua `ShopService` / `PlayerProfile`. Không có danh mục mới.
- Sân khấu giữa dùng lại rig "capy trên mây" của màn hình chính (`MainMenuBuilder.BuildCapyRig`), đặt trên bệ gỗ của ảnh nền `BG_SanhMo`. Quầng sáng theo độ hiếm nằm ở Canvas nền (sau capy 3D).
- Nút chính 7 trạng thái (mục 7 của bàn giao) + trạng thái hết sự kiện. "Còn N màn" tìm màn có `reward.unlockItemId` = món đó trong catalog Hướng dẫn, không viết cứng số màn.
- **ĐẾN HƯỚNG DẪN**: đóng màn Nhân vật rồi mở bảng chọn màn. **ĐẾN RUNG CÂY**: đóng rồi mở Cửa hàng thẳng vào tab Giới hạn (`ShopScene.Open(closed, tab)`; `ShopController` đọc `ShopScene.TakeRequestedTab()` thay cho `startTab`).
- **Sửa lỗi ở màn hình chính:** capy trên mây không còn gắn cứng Capy Cá. `CapyStage.ShowEquipped()` thay `Rider/Model` theo nhân vật đang dùng lúc vào màn và sau khi đóng Cửa hàng / màn Nhân vật, rồi dựng lại hộp bấm kéo-xoay theo model mới.

**Dữ liệu đã sửa:**

- `ShopItem.unlockSource` (enum mới `UnlockSource`: Default / Shop / Tutorial / Ranked / Gacha) thay cho việc so chuỗi `lockLabel`. Đã điền cho 6 nhân vật thẳng trong `ShopCatalog.asset`; `ShopBuilder` tự suy khi tạo danh mục mới. Các món không phải nhân vật trong asset cũ để 0 (Default), chưa dùng tới.
- Mô tả 6 nhân vật (bản tạm, mục 6 của bàn giao) ghi thẳng vào asset và vào các lệnh `Add(...)` của `ShopBuilder`. Cửa hàng hiện cùng nội dung.

**Code mới:**

| File | Việc |
|---|---|
| `Characters/CharacterScene` | Mở / đóng scene tải chồng, báo màn chính việc làm tiếp (`CharacterExit`) |
| `Characters/CharacterScreen` | Tab lọc, lưới, mũi tên, panel thông tin, nút chính, popup mua, toast |
| `Characters/CharacterCard` | Một thẻ lưới (nền theo độ hiếm, MỚI, ✓ ĐANG DÙNG, ổ khoá; không hiện giá) |
| `Characters/CapyStage` | Đổi model trên mây + dựng lại hộp bấm (màn Nhân vật và màn hình chính) |
| `Editor/CharacterBuilder` | Menu **Dựng màn Nhân vật**; hình vẽ bằng FigmaSkin vào thư mục ảnh của Cửa hàng |
| `ShopScene`, `ShopController` | Mở Cửa hàng ở tab chỉ định |
| `MainMenuController`, `MainMenuBuilder` | Nút Nhân vật (bỏ khỏi danh sách "sắp ra mắt"), `CapyStage`; tách `BuildCapyRig` dùng chung |
| `SceneOrder` | Thêm `Characters` sau Shop |

**Chỗ tự quyết khi thiết kế không có:**

- Máy quay: `CamDistance 6.4`, `CamLookY 0.7` (hằng số đầu `CharacterBuilder`) ước cho capy + mây chiếm ~600×600 quanh (960, 480). Lệch thì chỉnh hai số này rồi dựng lại.
- Thanh tiến độ Bộ sưu tập tô gradient dọc `#7EE0B5 → #4FC896` (mockup là gradient ngang; FigmaSkin chỉ có gradient dọc).
- Panel kem dùng `ShopSkin.Panel(40)` sẵn có (viền 2px) thay vì viền 4px của mockup.
- "Còn N màn" = số thứ tự màn thưởng trừ số màn đã xong, ít nhất là 1.
- Khối **CÁCH NHẬN** có trong bàn giao nhưng mockup bỏ trống: dựng theo bàn giao (hộp `#EAF2FA`, chấm màu độ hiếm, chữ 22 navy).

**Sửa sau lần chạy đầu (23/11):**

- Khung UI trải hết vùng an toàn thay vì khung 1920 đặt giữa: cột trái + nút ← bám mép trái, cột phải + ô Quýt bám mép phải, mũi tên / bảng tên / gợi ý / thông báo bám giữa (`AnchorX`). Màn rộng không còn trống hai bên.
- 3 ô Trang phục cỡ cố định 156×112 với mọi capy, xếp liền từ trái, khối thông tin dồn từ trên xuống như mockup.
- Viền nét đứt chạy liền quanh cả góc bo (tính theo chiều dài dọc viền, chu vi chia đều thành số nét chẵn).

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn.

---

## Phụ lục 27: nhật ký ván đấu thu gọn + nút cài đặt cố định — 23/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_NhatKyThuGon.md` (bản B) và mockup `Docs/log-drawer-mockup.dc.html`. Nhật ký ván đấu thu lại được để lộ góc phải sân. Nút cài đặt thôi kéo thả, thành ô vuông đứng cố định ngay trên dải NHẬT KÝ. Nội dung nhật ký (`ChatLogView`) giữ nguyên.

**Thứ tự chạy menu:**

1. **Dựng Canvas UI** — dải NHẬT KÝ, chấm đếm, `CanvasGroup` + vuốt-đóng cho bảng, `ChatLogDrawer`
2. **Dựng dữ liệu Hướng dẫn** — dựng lại prefab `InGameMenu` (nút cài đặt mới)

**Bố cục** (neo phải-giữa vùng an toàn; R = mép phải vùng an toàn, C = tâm dọc):

- Bảng nhật ký: mở ở R − 26 (như cũ). Thu: trượt +490 ra hẳn ngoài màn hình, alpha 0, không nhận chạm.
- Cột điều khiển 72×348 (cài đặt 72×72, hở 12, dải 72×264), tâm trùng C: mép phải ở R − 394 khi bảng mở, R − 26 khi thu. Dải ở y −42, nút cài đặt ở y +138 so với C.
- Vùng bấm mỗi nút rộng thêm 40 về phía sân (112×72 và 112×264).
- Hai nút kiểu `GameplaySkin.DrawerTile`: gradient #2A4E7F → #1E3A5F 92%, viền trong 3px #8FD3FF, bóng đặc 28% (cài đặt bo 22 bóng 6, dải bo 26 bóng 8). Bánh răng trắng đặc 38.
- Nút cài đặt vẫn nằm ở Canvas `InGameMenu` (sort 600, nổi trên lớp phủ Hướng dẫn); `ChatLogDrawer` đẩy `anchoredPosition` của nút song song với dải. Hai Canvas cùng `CanvasScaler` (1920×1080, match 0,5) và cùng khung vùng an toàn nên dùng chung số, không cần quy đổi.

**Hành vi:**

- Hoạt ảnh 0,28 s ease-out (alpha 0,2 s), chạy theo giờ thật nên vẫn chạy khi popup Cài đặt dừng thời gian. Bấm giữa chừng thì đảo chiều từ vị trí đang có. Mũi tên xoay 0° (›, mở) ↔ 180° (‹, thu).
- Nhớ trạng thái giữa các ván: PlayerPrefs `coinpybara.logOpen` (chưa có = mở), vào ván đặt ngay không hoạt ảnh. **Không** xoá trong `PlayerProfile.ResetAll` — đây là tuỳ chọn giao diện, không phải tiến trình.
- Chấm đếm: số dòng `ChatLogView.LineAdded` trong lúc thu, quá 9 ghi "9+", mở thì về 0.
- Vuốt sang phải trên bảng (> 80 đơn vị hoặc hất > 900 đơn vị/giây) thì thu. Hướng quyết định ở đầu cú kéo: ngang thì tắt ScrollRect cho hết cú kéo đó, dọc thì để ScrollRect cuộn như cũ. Không có vuốt trái để mở.
- Hướng dẫn màn 1, bước khoanh `ChatLog`: `TutorialTargetResolver` gọi `ChatLogDrawer.HoldOpen()` mỗi frame — mở ngay nếu đang thu và khoá nút thu trong suốt bước đó.

**Code mới / sửa:**

| File | Việc |
|---|---|
| `UI/ChatLogDrawer` | Mở/thu, hoạt ảnh, PlayerPrefs, đếm chưa đọc, vuốt đóng, đẩy vị trí nút cài đặt |
| `UI/ChatLogSwipe` | Trên bảng nhật ký: chuyển cú kéo cho `ChatLogDrawer` (sự kiện kéo tới object có ScrollRect, không tới Canvas) |
| `UI/ChatLogView` | Event `LineAdded` |
| `Menu/InGameMenu` | `Instance`, `ButtonRect` |
| `Tutorial/TutorialTargetResolver` | Mở nhật ký trước khi khoanh |
| `Editor/CanvasBuilder` | `BuildLogDrawer` |
| `Editor/MainMenuBuilder` | Nút cài đặt vuông 72×72 neo phải-giữa; bỏ `DragToEdge` và `DragGlow` |
| `Editor/GameplaySkin` | `DrawerTile` |

`Menu/DragToEdge.cs` không còn ai dùng; giữ file (không xoá) phòng khi cần nút kéo thả ở chỗ khác.

**Chỗ tự quyết:**

- Chữ dọc "NHẬT KÝ": xoay cả khối chữ 90° chiều kim đồng hồ (đúng `writing-mode: vertical-rl` của mockup), không xếp từng ký tự.
- Đường cong ease-out dùng `1 − (1 − x)³`, gần `cubic-bezier(0.2, 0.8, 0.2, 1)`.
- Ngưỡng hất nhanh 900 đơn vị/giây (bàn giao chỉ ghi "hất nhanh").

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn.

---

## Phụ lục 28: màn Kho đồ — 24/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_KhoDo.md` và mockup `Docs/inventory-screen-mockup.dc.html`. Nút **Kho đồ** ở thanh dưới màn hình chính giờ mở màn riêng: xem, mua, trang bị **Xúc xắc · Lưng thẻ · Mặt thẻ**, xem cả bộ thẻ. Món đã trang bị hiện trong ván (bỏ quyết định 11/11 "xúc xắc / lưng thẻ chỉ lưu trạng thái"). Chữ **MỚI** và số đỏ ở màn chính đổi nghĩa thành "vừa nhận mà chưa bấm xem", áp cho cả màn Nhân vật.

**User chốt (24/11):** trang Lưng thẻ của Cửa hàng **không hiện** món mặc định (Bộ lưng Capycoin), như quyết định 11/11. Trang đó chỉ có 2 ô; thêm món thứ ba thì Tổ Ong bị đẩy ra ngoài. Kho đồ vẫn hiện đủ 3 bộ.

**Thứ tự chạy menu:**

1. **Dựng sân đấu** (nếu chưa có `Materials/Arena/Arena_DiceCapy.mat`)
2. **Dựng màn Cửa hàng**: không ghi đè `ShopCatalog.asset` (asset đã được sửa tay, xem dưới)
3. **Dựng màn Nhân vật**: dựng lại để có `CharacterCard` mới (chữ MỚI)
4. **Dựng màn Kho đồ** (menu mới, priority 26). Dựng scene `Inventory` và tạo lại ba bảng tra trong `Resources`
5. **Dựng màn hình chính**: nối nút Kho đồ, số đỏ nút Nhân vật, `shopCatalog`

**Kiến trúc** (như màn Nhân vật):

- Scene `Inventory` tải chồng (Additive) lên MainMenu qua `InventoryScene.Open/Close`. **ĐẾN HƯỚNG DẪN** đóng Kho đồ rồi mở bảng chọn màn.
- Dữ liệu: các món `Dice`, `CardBack`, `CardFace` trong `ShopCatalog.asset`. Lưới xếp món đã có lên trước, trong mỗi nhóm giữ thứ tự danh mục. Ô tiến độ "Đã có x/y" tính theo tab đang mở.
- Xem trước: xúc xắc và ảnh bộ thẻ vuông hiện một ảnh 520. Lưng thẻ hiện hai lá Thường + Huyền Bí. Bộ mặt thẻ có đủ ảnh từng lá mà ảnh ô lưới là dạng lá (không vuông) thì xoè 3 lá `ART_01` / `OPP_03` / `MYS_02`; bấm xấp lá thì mở Xem cả bộ. Phân biệt "vuông / dạng lá" theo tỉ lệ ảnh, nên sau này đổi ảnh Capy Nguyên Bản sang `CardSet_NguyenBan` vuông thì xem trước tự thành một ảnh.
- **Xem cả bộ thẻ** (`CardGalleryView`): số mẫu và số lá đếm từ `CardDatabase.Kinds()`, tức các lệnh `AddCopies` (35 mẫu · 88 lá). Nhóm và nút lọc lấy theo `CardType`. Thẻ Minigame nằm ngang, ảnh xoay −90° quanh Z. Bộ chưa đủ ảnh thì ẩn XEM BỘ THẺ và xấp lá không bấm được. Mở được cả khi chưa sở hữu.

**Trong ván** (`Shop/EquippedCosmetics`). Chỉ trên máy người chơi. Đang dùng món mặc định thì giữ thứ dựng sẵn trong scene. Thiếu tài nguyên thì rơi về món mặc định, ghi `Debug.LogWarning` một lần, không chặn ván.

- Xúc xắc: chỉ khi **ghế 0** tung, `Dice3DView.BeforeThrow` thay material của khối bằng material trong `Resources/DiceSkins.asset`. Ba ghế còn lại giữ Capy Cam. Đồng xu không đổi.
- Lưng thẻ: `DeckPileView`, `Card3DView`, `CardZoomView` thay lưng trong `Awake` bằng ảnh chính / `imageAlt` của bộ đang dùng. Cả bàn hiện lưng người chơi chọn.
- Mặt thẻ: `CardDatabase.CreateCard` lấy ảnh lá từ `Resources/CardFaceSets.asset` theo bộ đang dùng. Lá nào bộ đó thiếu thì lấy ảnh bộ gốc `CardsRounded`.
- Ván đọc danh mục qua `Resources/ShopCatalogLink.asset` (trỏ tới `Assets/Data/ShopCatalog.asset`).

**MỚI và số đỏ:**

- `PlayerProfile`: tập `coinpybara.unseenItems`. `UnlockItem` lần đầu thì thêm vào tập; có thêm `IsUnseen` / `MarkSeen`; `ResetAll` xoá tập. Món có từ trước bản này không bị đánh dấu.
- Thẻ lưới Kho đồ và màn Nhân vật hiện MỚI khi `đã có && chưa xem`. Bấm chọn thẻ thì `MarkSeen`. Ở Kho đồ, chấm hồng trên tab cập nhật ngay.
- Số đỏ màn chính: Kho đồ đếm món MỚI của Xúc xắc + Lưng thẻ + Mặt thẻ; Nhân vật (mới) đếm nhân vật MỚI. Bằng 0 thì ẩn. Làm mới khi đóng Cửa hàng / Nhân vật / Kho đồ và khi quay về từ ván. `PlayerProfile.CollectibleItemCount()` không còn ai dùng nên đã xoá.

**Dữ liệu đã sửa** (thẳng trong `ShopCatalog.asset` và trong các lệnh `Add(...)` của `ShopBuilder`):

- Hai món mặc định mới, đứng đầu loại của mình: `back_capycoin` "Bộ lưng Capycoin" (ảnh `CardsRounded/BACK_Normal` + `BACK_Mystery`) và `face_nguyen_ban` "Capy Nguyên Bản" (tạm dùng `CardsRounded/OPP_03`). Hằng `ShopIds.BackCapycoin`, `ShopIds.FaceNguyenBan`.
- Phụ đề Capy Quýt "Mặt thẻ · 36 lá" sửa thành "Mặt thẻ · 35 mẫu".
- Mô tả tạm cho 5 xúc xắc, Tổ Ong, Capy Quýt (mục 5.3 của bàn giao).
- `unlockSource`: `dice_wood` = Tutorial, `dice_hoang_kim` = Ranked, các món có giá = Shop, hai món mặc định và Capy Cam = Default.

**Code mới:**

| File | Việc |
|---|---|
| `Inventory/InventoryScene` | Mở / đóng scene tải chồng (`InventoryExit`) |
| `Inventory/InventoryScreen` | Tab loại, lưới, xem trước, panel thông tin, nút chính, popup mua, toast |
| `Inventory/InventoryCard` | Một thẻ lưới (ảnh vuông 150 / dạng lá 92×144) |
| `Inventory/CardGalleryView` | Lớp phủ Xem cả bộ thẻ + phóng to |
| `Cards/CardFaceSet` | Bảng tra mặt thẻ theo bộ (`Resources/CardFaceSets.asset`) |
| `UI/DiceSkinLibrary` | Bảng tra material xúc xắc (`Resources/DiceSkins.asset`) |
| `Shop/ShopCatalogLink` | Trỏ tới ShopCatalog cho ván đấu (`Resources/ShopCatalogLink.asset`) |
| `Shop/EquippedCosmetics` | Luật "món đang dùng trong ván" + rơi về mặc định |
| `Editor/InventoryBuilder` | Menu **Dựng màn Kho đồ** + tạo ba bảng tra |

**Code sửa:** `CardDatabase` (`Kinds()`, `TypeName()`, mặt thẻ theo bộ), `DeckPileView`, `Card3DView`, `CardZoomView`, `Dice3DView` + `TableThrowView.BeforeThrow`, `ShopCatalogPage` (ẩn lưng mặc định), `PlayerProfile`, `CharacterCard`, `CharacterScreen`, `MainMenuController`, `MainMenuBuilder`, `ShopTypes`, `ShopBuilder` (`RoundedCard`), `CharacterBuilder` (mở các hàm vẽ dùng chung; `CardBg` nhận chiều cao), `ThrowPieceSkin` (`DiceSkin`), `SceneOrder` (thêm `Inventory` sau `Characters`).

**Chỗ tự quyết:**

- Mua ngay ở màn Kho đồ hoặc màn Nhân vật thì **không** gắn MỚI cho món vừa mua, vì người chơi đang nhìn nó (giống mockup). Mua ở Cửa hàng, quay Rung Cây, thưởng Hướng dẫn thì vẫn gắn.
- Icon tab: Xúc xắc và Mặt thẻ 58×58, Lưng thẻ 40×58 (dạng lá), giống mockup.
- Số đỏ nút Nhân vật đặt cùng chỗ trong ô như số đỏ Kho đồ (góc trên-phải ô). Lệch so với icon capy thì báo để chỉnh.
- Lá trong Xem cả bộ và xem trước không có bóng đổ (mockup có `drop-shadow`).
- Mặt thẻ ở tab dạng lá không có mặt nạ bo góc, vì ảnh `CardsRounded` và `Back_*` đã bo sẵn.
- Quy ước file ảnh cho sau này (builder tự nhận khi chạy lại **Dựng màn Kho đồ**):
  - Xúc xắc: `Assets/Textures/Dice/<tên ảnh Cửa hàng>_Atlas.png` + `_Height.png`, ví dụ `Dice_BacHa_Atlas.png`, `Dice_BacHa_Height.png`. Cùng bố cục với `Dice_Atlas.png` (3 cột × 2 hàng ô 512, hàng trên 1 2 3). Builder tạo `Materials/Arena/Arena_<tên>.mat`.
  - Mặt thẻ: `Assets/Sprites/CardFaces/<id bộ>/<cardId>.png`, ví dụ `CardFaces/face_capy_quyt/ART_01.png`, đã bo góc như `CardsRounded`, khung dọc 1620×2700 (Minigame cũng vẽ nằm ngang trong khung dọc như bộ gốc).
- `cardback_1` (Bộ lưng Bạc Hà) là thưởng Hướng dẫn màn 5 nhưng có giá 600, nên theo bàn giao để `unlockSource = Shop`. Chưa có thì nút chính là **MUA 600**, không phải ĐẾN HƯỚNG DẪN.

**Ảnh còn thiếu (cần đặt vẽ):**

1. Atlas 3D cho 5 xúc xắc: Gỗ Sồi, Bạc Hà, Kẹo Dâu, Đêm Sao, Hoàng Kim. Mỗi con một `_Atlas.png` 1536×1024 + `_Height.png` cùng bố cục với Capy Cam. Chưa có thì trong ván cả 5 rơi về Capy Cam.
2. ~~Lưng thẻ độ phân giải cao cho Bạc Hà và Tổ Ong.~~ Đã có 24/11 (xem "Sửa sau" bên dưới). Nếu muốn nét bằng lưng gốc thì vẽ lại ở 1620×2700.
3. 35 ảnh lá bộ **Capy Quýt**. Chưa có thì nút XEM BỘ THẺ của Capy Quýt bị ẩn, và trang bị Capy Quýt thì trong ván vẫn hiện bộ gốc.
4. Ảnh xoè `CardSet_NguyenBan` (vuông, cùng kiểu `CardSet_CapyQuyt`) cho ô lưới Capy Nguyên Bản. Hiện ô lưới tạm dùng lá `OPP_03`.

**Sửa sau (24/11): lưng thẻ bị kéo giãn trong ván.** Ảnh `Back_*.png` cũ 400×600 (2:3) bị ép vào lá bài 3:5 nên đồng xu méo thành bầu dục.

- User gửi 4 ảnh mới 720×1200 (3:5, góc bo trong suốt). Đã chép **đè** lên `Sprites/UI/Shop/Back_BacHa_Thuong|HuyenBi.png`, `Back_ToOng_Thuong|HuyenBi.png`. Giữ `.meta` nên GUID không đổi: danh mục, Cửa hàng, Kho đồ, ván đấu tự dùng ảnh mới.
- `ShopBuilder`: 4 ảnh lưng nhập tối đa 2048 (giữ nguyên 1200 cao) thay vì 512. Đặt lại mỗi lần chạy **Dựng màn Cửa hàng**.
- User chốt: khung lưng ở Cửa hàng đổi sang 3:5. `BackCard` giữ chiều cao + tâm theo Figma, bề ngang = cao × 3/5 (ô lưới 150×225 → 135×225, xem trước 180×270 → 162×270, ưu đãi 90×135 → 81×135).
- Cần chạy lại: **Dựng màn Cửa hàng** (cỡ nhập + khung mới), không phải chạy lại các menu khác.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn.

---

## Phụ lục 29: pop-up Nhiệm vụ + Ngọc bay — 24/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_NhiemVu.md` và mockup `Docs/quest-popup-mockup.dc.html`. Nút **Nhiệm vụ** ở thanh dưới màn hình chính mở pop-up hai tab:

- **Hằng ngày:** làm mới lúc 0 giờ. Xong nhiệm vụ thì tự cộng điểm, đủ mốc điểm thì chạm hộp quà để mở.
- **Hành trình:** làm một lần, bấm NHẬN để lấy thưởng.

Thưởng toàn bằng **Ngọc**. Từ đợt này Ngọc nhận miễn phí được qua nhiệm vụ. Mỗi lần nhận đều có hiệu ứng Ngọc bay.

**User chốt (24/11):** hộp quà đã đủ điểm mà chưa mở trước 0 giờ thì **mất luôn**. Không cộng bù, không có dòng báo "Đã cộng N Ngọc từ hôm qua".

**Thứ tự chạy menu:** chỉ cần **Dựng màn hình chính**. Pop-up là lớp phủ trong scene MainMenu, không có scene hay menu riêng. Lần chạy đầu tạo `Assets/Data/QuestCatalog.asset` (chạy lại không ghi đè) và `Resources/QuestCatalogLink.asset`.

**Kiến trúc:**

- **Dữ liệu:** `QuestCatalog` gồm 6 nhiệm vụ Hằng ngày (tổng 120 điểm), 8 nhiệm vụ Hành trình (tổng 560 Ngọc) và 3 hộp quà 30/60/100 điểm → 20/30/50 Ngọc. Mỗi nhiệm vụ có icon (sprite đã nướng), màu, tên, `QuestStat`, mục tiêu, thưởng và đích của nút ĐI.
- **Đếm:**
  - Code ngoài chỉ gọi `QuestEvents.Report(stat, n)`.
  - `QuestService` cộng vào hai bộ đếm: bộ hôm nay và bộ tích luỹ.
  - Khi một nhiệm vụ Hằng ngày vừa đạt mục tiêu thì +1 cho "Hoàn thành 20 nhiệm vụ hằng ngày". Muốn biết đã đạt chưa phải có danh mục, nên ván đấu đọc danh mục qua `QuestCatalogLink`.
- **Lưu:** 7 chuỗi PlayerPrefs `coinpybara.quest.*` (`day`, `daily`, `total`, `chests`, `dailyCounted`, `claimed`, `migrated`) qua `PlayerProfile.QuestGet/QuestSet`. `ResetAll` xoá hết.
- **Làm mới ngày:** theo `ShopClock`. Lần đọc hoặc ghi đầu tiên sau 0 giờ đưa bộ đếm hôm nay, hộp đã mở và danh sách "đã tính" về rỗng.
- **Các dòng tính cả tiến độ cũ:**
  - "Hoàn thành 10 màn Hướng dẫn": đếm thẳng `PlayerProfile.IsLevelCompleted(1..10)`.
  - "Trang bị nhân vật khác Capy Cá": nhìn nhân vật đang dùng. Đạt rồi thì giữ, đổi lại Capy Cá cũng không mất.
  - "Mua món đầu tiên": lần đầu hệ thống nhiệm vụ chạy, nếu người chơi đã có món không phải mặc định thì coi như xong (`PlayerProfile.HasCollectibleItem`). Sau đó chỉ `ShopService.Buy` mới tính.
- **Thưởng:** cộng `PlayerProfile.AddNgoc` ngay lúc bấm. Hiệu ứng chỉ để nhìn. Đóng pop-up giữa chừng thì hiệu ứng dừng, số Ngọc đã đúng từ trước.
- **Màn chính:**
  - Số đỏ nút Nhiệm vụ = số hộp đủ điểm chưa mở + số dòng Hành trình nhận được.
  - Làm mới số này khi vào màn chính, khi đóng pop-up / Cửa hàng / Nhân vật / Kho đồ, và mỗi giây kiểm tra có qua 0 giờ không.
  - Nút ĐI đóng pop-up rồi: vào ván Thường / mở bảng chọn màn / mở Cửa hàng / mở màn Nhân vật.

**Các chỗ gọi `QuestEvents.Report`:**

| Chỗ gọi | Sự kiện nghe | `QuestStat` |
|---|---|---|
| `Quests/QuestGameTracker.Attach` (gọi từ `GameManager.Start`) | `TurnManager.OnGameWon` | `NormalGamePlayed` (mọi ván kết thúc, kể cả thua) + `NormalGameWon` (người thắng là ghế 0) |
| như trên | `AuctionManager.OnAuctionEnded` (người thắng là ghế 0) | `AuctionWon`; thêm `MysteryBought` nếu thẻ loại Mystery |
| như trên | `DiceManager.OnDiceRollStarted` (ghế 0) | `RelicDiceRolled`, mỗi lần tung tìm bảo vật |
| như trên | `PlayerController.OnRelicChanged(acquired)` của ghế 0, gắn lúc `TurnManager.OnPlayersSetup` | `RelicGained` (tung trúng, Máy gắp, Cướp kho bạc) |
| như trên | `MinigameManager.OnMinigameStarted` khi ghế 0 không ở tù | `MinigamePlayed` |
| `Shop/ShopService.Buy` | mua thành công (Cửa hàng, màn Nhân vật, Kho đồ) | `ShopPurchase` |

Mọi sự kiện trong ván chỉ tính khi **không** có màn Hướng dẫn đang chạy (`!TutorialManager.IsActive`), tức chỉ chế độ Thường.

**Code mới:**

| File | Việc |
|---|---|
| `Quests/QuestTypes` | `QuestStat`, `QuestGo`, `QuestIds` |
| `Quests/QuestCatalog`, `QuestCatalogLink` | Dữ liệu + đường dẫn cho ván đấu |
| `Quests/QuestEvents`, `QuestService` | Báo, đếm, lưu, làm mới ngày, nhận thưởng |
| `Quests/QuestGameTracker` | Nghe sự kiện trong ván |
| `Quests/QuestPopup`, `QuestRow`, `QuestChest` | Giao diện |
| `UI/GemFlyView` | Ngọc bay (pool, Canvas con sort 50, không chặn chạm) |
| `Editor/QuestPopupBuilder` | Dựng pop-up, nướng icon, tạo danh mục |
| `Editor/SvgPath` | Đọc path SVG (M L H V C A Z) thành nét cho `FigmaSkin.Lines`, dùng để nướng 11 icon của mockup |

**Code sửa:** `GameManager` (gọi `QuestGameTracker.Attach`), `ShopService.Buy`, `PlayerProfile` (khoá nhiệm vụ, `HasCollectibleItem`), `MainMenuController` (nút, số đỏ, ĐI, kiểm tra 0 giờ), `MainMenuBuilder` (dựng pop-up, bỏ Nhiệm vụ khỏi "sắp ra mắt"), `GameplaySkin.WhiteOutline`, `InventoryBuilder.CloseButton76` (thành internal để dùng chung).

**Chỗ tự quyết:**

- Ván kết thúc giữa chừng vì người chơi bấm **Bỏ cuộc** thì không tính là "chơi 1 ván", vì không có `OnGameWon`.
- ĐI ở "Mua món đầu tiên" khi Cửa hàng còn khoá (chưa xong Hướng dẫn) thì không mở lén, chỉ báo "Hoàn thành Hướng dẫn để mở Cửa hàng!".
- Đồng hồ trong ô bên phải chỉ hiện ở tab Hằng ngày (theo bàn giao). Mockup hiện ở cả hai tab.
- Pop-up luôn mở ở tab Hằng ngày. Thanh điểm chạy từ mức lần trước đóng pop-up tới mức hiện tại; mở lại ứng dụng thì chạy từ 0.
- Ảnh hộp xám dùng bản `Icon_QuaTang` tô xám sẵn (xám hẳn và xám 40%), vì UI Unity không có bộ lọc grayscale.
- Quầng sáng hộp quà là hai lớp `RadialGlow`: vàng #FFD54A 140 và trắng 80.
- Thanh điểm và thanh tiến độ tô gradient dọc thay cho gradient ngang của mockup, giống các thanh khác.
- Icon nướng ở khung 64 (ảnh 128×128), hiện cỡ 38.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn. Riêng bộ đọc path SVG đã chạy thử ngoài Unity: 11 icon, đồng hồ và dấu tích ra đúng hình mockup.

## Phụ lục 30: màn Thành tựu — 24/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_ThanhTuu.md` (bản ghi đè ngày 24/11, **không có danh hiệu**) và mockup `Docs/achievement-screen-mockup.dc.html`. Nút **Thành tựu** ở thanh dưới màn hình chính (trước đây báo "sắp ra mắt") mở scene `Achievements` chồng lên màn chính, như Nhân vật / Kho đồ:

- **Tổng quan:** 3 thẻ khu vực Sưu Tầm · Dấu Chân · Vinh Quang (vòng tiến độ, huy chương gần đây, pill "N chờ nhận", pill khoá của Vinh Quang). Bấm thẻ để vào Chi tiết.
- **Chi tiết:** thanh chọn khu bên trái, băng đầu khu (Vinh Quang có thang 6 khiên hạng, khu khác có NHẬN TẤT CẢ), lưới 9 thẻ thành tựu.
- Thưởng toàn bằng **Ngọc**, cộng ngay lúc bấm. Mỗi lần nhận có hiệu ứng Ngọc bay về ô Ngọc ở header (dùng lại `GemFlyView` của Nhiệm vụ).

**Thứ tự chạy menu:** Dựng màn Cửa hàng → Dựng màn Kho đồ → **Dựng màn Thành tựu** → **Dựng màn hình chính**.
- Dựng màn Thành tựu cần `ShopCatalog` và `Resources/ShopCatalogLink.asset` (do Dựng màn Kho đồ tạo; thành tựu Sưu Tầm đếm đồ qua đó). Thiếu thì báo lỗi rồi dừng.
- Lần chạy đầu tạo `Assets/Data/AchievementCatalog.asset` (chạy lại không ghi đè), đặt kiểu nhập cho 15 ảnh trong `Sprites/UI/Achievements`, nướng 14 icon mới `AchIcon_*` vào `Sprites/UI/Shop/Generated` (7 icon trùng dùng lại `QuestIcon_*`).
- Dựng màn hình chính phải chạy **sau**, vì nút Thành tựu cần danh mục để tính số đỏ (thiếu thì báo lỗi).

**Kiến trúc:**

- **Dữ liệu:** `AchievementCatalog` gồm 3 khu (id, tên, dòng phụ, 4 màu, ảnh huy hiệu, chữ khoá) × 9 thành tựu (id, icon, tên, mô tả có `{t}`, `AchievementCounter`, mốc `targets[]`, Ngọc `rewards[]`, cờ bí mật, chữ khoá) + thang 6 hạng (tên, ảnh đầy đủ, ảnh viền) + icon dấu hỏi của thành tựu bí mật.
- **Đếm:** `AchievementService.Progress` theo `AchievementCounter`:
  - Sưu Tầm đọc thẳng đồ đang có (`ShopService.Owns` trên `ShopCatalogLink`, `PlayerProfile.HasItem`, `GachaSpins`), nên tính cả đồ cũ.
  - Dấu Chân đọc bộ đếm tích luỹ của Nhiệm vụ qua hàm mới `QuestService.Total(QuestStat)`, không đếm lần hai. "Capy Tốt Nghiệp" đếm `IsLevelCompleted(1..10)`.
  - Bộ đếm riêng: xu cao nhất (`coinsMax`), chuỗi ngày (`streak`, `streakBest`, `lastDay`), cờ đã đạt của "Diện Từ Đầu Tới Chân" (`fullset`).
- **Lưu:** PlayerPrefs `coinpybara.ach.*` qua `PlayerProfile.AchGet/AchSet`: `tiers` (số bậc đã nhận từng thành tựu), `recent`, `coinsMax`, `streak`, `streakBest`, `lastDay`, `fullset`. `ResetAll` xoá hết.
- **Chuỗi ngày:** `AchievementService.RecordVisit()` gọi ở `MainMenuController.Start` (mỗi lần vào màn chính), theo `ShopClock.Today`.
- **"Diện Từ Đầu Tới Chân":** `AchievementService.CheckFullSet()` gọi trong `ShopService.Equip` (mỗi lần trang bị) và khi mở màn / tính số đỏ.
- **Màn chính:** số đỏ nút Thành tựu = tổng số **bậc** chờ nhận (dòng khoá không tính), làm mới cùng lúc với số đỏ Nhiệm vụ (`Refresh`: vào màn chính, đóng pop-up / màn phụ).

**Các chỗ gọi `QuestEvents.Report` mới:**

| Chỗ gọi | Sự kiện nghe | `QuestStat` |
|---|---|---|
| `Quests/QuestGameTracker.Attach` | `PlayerController.OnCoinsChanged` của ghế 0 (gắn lúc `OnPlayersSetup`) | `CoinsHeldMax` với số xu hiện có. `QuestEvents.Report` chuyển thẳng sang `AchievementService.ReportCoinsHeld` (giữ số lớn nhất, không cộng dồn) |
| như trên | `PlayerController.OnPlayerStatusChanged` của ghế 0: `IsInJail` bật → ghi cờ "từng vào tù trong ván này" | — |
| như trên | `TurnManager.OnGameWon`, người thắng là ghế 0 và cờ tù bật | `JailWinner` (thành tựu bí mật "Ra Tù Làm Vua") |

Vẫn chỉ tính chế độ Thường (`!TutorialManager.IsActive`). Hai giá trị mới thêm **cuối** enum `QuestStat`, vì `QuestCatalog.asset` lưu stat bằng số thứ tự.

**Mốc đã sửa cho khớp `ShopCatalog`:** "Kho Đồ Đầy Ắp" (`c_items`) mốc cao nhất **20 → 17**. Danh mục thật có 17 món: 6 nhân vật + 6 xúc xắc + 3 lưng + 2 mặt thẻ, chưa có trang phục. Mốc thành 10 / 15 / 17. Các mốc khác khớp: 6 nhân vật, 6 xúc xắc, 3 lưng, 3 món Huyền Thoại. Builder tự so lúc tạo danh mục và ghi log khi sửa.

**Code mới:**

| File | Việc |
|---|---|
| `Achievements/AchievementTypes` | `AchievementCounter` (thành tựu đếm bằng gì) |
| `Achievements/AchievementCatalog` | `AchievementDef`, `AchievementAreaDef`, `RankDef`, danh mục |
| `Achievements/AchievementService` | Tiến độ, bậc đã nhận, nhận thưởng, màu huy chương, số đỏ, chuỗi ngày, xu cao nhất |
| `Achievements/AchievementScene` | Mở / đóng scene chồng (`IsOpenAdditive`) |
| `Achievements/AchievementScreen`, `AchievementCard`, `AreaCard`, `AreaTab` | Giao diện |
| `UI/PulseScale` | Nhịp phóng 1 ↔ 1,06 / 1,2 giây (nút NHẬN, pill "N chờ nhận") |
| `Editor/AchievementBuilder` | Menu **Coinpybara ▸ Dựng màn Thành tựu** (priority 27): dựng scene, nướng hình, tạo danh mục |

**Code sửa:** `QuestTypes` (2 stat mới), `QuestEvents`, `QuestService.Total`, `QuestGameTracker`, `PlayerProfile` (khoá `ach.*`), `ShopService.Equip`, `MainMenuController` (nút, số đỏ, chuỗi ngày), `MainMenuBuilder` (số đỏ, bỏ Thành tựu khỏi "sắp ra mắt"), `SceneOrder` (thêm Achievements sau Inventory), `QuestPopupBuilder` (`IconPaths`, `QuestIcon`, `BuildGemFly` thành internal để dùng chung), `SvgPath` (thêm lệnh `S`/`s` — Bézier nối trơn — cho icon `coins`; lần chạy đầu báo lỗi "Lệnh s chưa hỗ trợ").

**Chỗ tự quyết / chưa chốt (mục 8 bàn giao):**

1. **Mức thưởng Ngọc** (10 / 20 / 40 cho thành tựu 3 bậc): cộng với Nhiệm vụ thì Ngọc miễn phí khá nhiều. Muốn chỉnh thì sửa `AchievementCatalog.asset`.
2. **Tên 6 hạng** (Đồng → Bạc → Vàng → Bạch Kim → Kim Cương → Cao Thủ) là đề xuất, vì chưa có Xếp hạng. `AchievementService.HighestRank` cố định −1, nên cả 6 khiên ở dạng viền.
3. **`c_items` tính cả đồ mặc định** (4 món mặc định → người mới có sẵn 4/10).
4. **`j_rich` mốc 30 xu** là ước lượng, chưa đối chiếu với xu trong ván.

**Chỗ agent tự quyết thêm:**

- Pill "N chờ nhận" và số đỏ ở thanh chọn khu đếm **bậc** chờ nhận, cùng cách đếm với số đỏ ở màn chính. Mockup đếm số thành tựu. NHẬN TẤT CẢ vẫn hiện khi có từ **2 thành tựu** chờ nhận (theo bàn giao).
- "Huy chương gần đây" lấy theo **thứ tự nhận gần nhất**, lưu trong `recent` (tối đa 9 id). Mockup lấy 3 thành tựu đầu danh sách.
- Hiện chưa đạt được hết bậc của một số thành tựu vì có món chỉ nhận qua Xếp hạng (Capy Vịt, xúc xắc Hoàng Kim): bậc 3 của "Bạn Của Mọi Nhà", "Tay Xúc Xắc", "Kho Đồ Đầy Ắp" và bậc 2 của "Kho Báu Huyền Thoại".
- NHẬN TẤT CẢ: thẻ nằm ngoài vùng cuộn thì chùm Ngọc bay từ tâm nút NHẬN TẤT CẢ. Kiểm tra bằng tâm nút NHẬN của thẻ có nằm trong viewport không.
- Huy chương vẽ từng điểm ảnh, vì `FigmaSkin` không có radial lệch tâm (35%, 30%). Vòng nét đứt chia 30 đoạn. Bốn ảnh huy chương có cùng lề 22 để đổi sprite không phải căn lại.
- Bóng của huy hiệu khu vực là ảnh bóng trắng tách từ alpha của ảnh gốc rồi nhuộm màu. Bóng mờ `0 18 18` làm bằng 3 lượt box blur. Bóng khiên "đã đạt" dùng chính ảnh khiên nhuộm navy 25%; khi có Xếp hạng mới thấy.
- Vòng tiến độ là `Image` Filled Radial360 (bắt đầu 12 giờ, chiều kim đồng hồ), cộng 2 chấm tròn ở đầu và cuối để giả đầu tròn.
- Băng đầu khu vẽ đúng cỡ 1382×172 (gradient chéo 135° không cắt 9 mảnh được). Thanh "Đã đạt" dùng gradient dọc thay cho gradient ngang của mockup, như các thanh khác.
- Ô mô tả thẻ cao 60 thay vì 50, cách dòng −25 (≈ 1,35 em): Baloo 2 cao dòng 1,6 em, ô 50 thì TMP cắt mất dòng thứ hai.
- Pill "N chờ nhận" phóng quanh góc trên-phải (khối co theo chữ neo mép phải), không phải quanh tâm.
- Thông báo nhanh tự co chữ 18–26 nếu dài.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn. Lần chạy đầu nên xem: toạ độ chữ giữa vòng tiến độ ("3" + "/9" và "đã đạt"), bóng huy hiệu, Ngọc bay khi NHẬN / NHẬN TẤT CẢ, số đỏ ở màn chính, và "Ra Tù Làm Vua" khi thắng một ván từng đi tù.

## Phụ lục 31: mở Cài đặt trong ván không dừng ván nữa — 24/11/2026

**User chốt (24/11):** mở pop-up CÀI ĐẶT hoặc hộp hỏi "Về màn hình chính?" trong ván thì ván **vẫn chạy tiếp**. Lý do: chơi trực tuyến thì một người mở Cài đặt không được làm dừng ván của người khác.

- `Menu/InGameMenu`: bỏ `Pause` / `Resume` (trước đây đặt `Time.timeScale = 0`). Đồng hồ lượt, đấu giá, AI, hoạt ảnh vẫn chạy phía sau pop-up.
- Không phải chạy lại menu nào, vì chỉ sửa code, prefab không đổi.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch.

## Phụ lục 32: pop-up Cài đặt — 24/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_CaiDat.md` và mockup `Docs/settings-popup-mockup.dc.html`. Một prefab pop-up dùng chung cho màn hình chính (nút Cài đặt góc trên-phải, trước đây báo "sắp ra mắt") và trong ván (thay khung CÀI ĐẶT trống của `InGameMenu`). Có 4 tab: Âm thanh · Đồ họa · Chung · Tài khoản. Các hộp phụ: Đổi tên, Hỗ trợ và góp ý, Ngôn ngữ, hộp hỏi (Rời trận, Đăng xuất, Xoá tài khoản). Cài đặt được lưu và áp dụng ngay lúc mở game.

**Thứ tự menu cần chạy:**

1. **Coinpybara ▸ Dựng pop-up Cài đặt** (menu mới, priority 28): nướng hình vào `Sprites/UI/Settings/Generated`, tạo `Assets/Prefabs/UI/SettingsPopup.prefab`.
2. **Dựng màn Loading**: lần đầu tạo `Assets/Audio/MainMixer.mixer` và gắn vào `LoadingScreenController`.
3. **Dựng dữ liệu Hướng dẫn**: dựng lại prefab `InGameMenu`, có lồng pop-up bản trong ván.
4. **Dựng màn hình chính**: lồng pop-up vào màn hình chính, nối nút Cài đặt và tên người chơi.

Menu 3 và 4 báo lỗi rồi dừng nếu chưa chạy menu 1. Sửa pop-up thì chạy lại menu 1. Hai nơi lồng prefab nên tự nhận bản mới, trừ khi đổi tên field (lúc đó chạy lại 3 và 4).

**Bản trong ván** (`inGame = true`, Canvas sort 610 > InGameMenu 600): ẩn tab Tài khoản, ẩn hai dòng Hướng dẫn chơi và Hỗ trợ và góp ý. Chân cột trái là **RỜI TRẬN**, bấm vào hiện hộp hỏi "Về màn hình chính?" của pop-up (Ở LẠI xanh / VỀ MENU đỏ). Mở pop-up **không dừng ván** (Phụ lục 31). Bản ở màn hình chính có Canvas sort 60, cao hơn Ngọc bay 50 của pop-up Nhiệm vụ.

**Lưu cài đặt:** PlayerPrefs `coinpybara.set.*` (mục 6 bàn giao) qua `SettingsService`. Đổi là lưu ngay. Riêng thanh trượt thì trong lúc kéo vẫn áp dụng âm lượng liên tục, nhưng chỉ ghi đĩa khi thả tay. `PlayerProfile.ResetAll` và Xoá tài khoản **không** xoá cài đặt, vì cài đặt thuộc về máy.

**Áp dụng lúc mở game:** `Loading/SettingsApplyStep` là step đầu tiên của màn Loading. Step này tạo `AudioService` (DontDestroyOnLoad) rồi áp dụng chất lượng (`QualitySettings.SetQualityLevel` 0 Performant / 1 Balanced / 2 High Fidelity, đã đối chiếu `QualitySettings.asset`), khung hình (`vSyncCount = 0`, `targetFrameRate` 30/60) và âm lượng.

**Chỗ gọi `Haptics.Light()`:** gắn bằng `Settings/Haptics.AttachToMatch()`, được gọi trong `GameManager.Start` ngay sau `QuestGameTracker.Attach()`. Cả 4 chỗ chỉ áp cho ghế 0 và chỉ rung khi Cài đặt ▸ Rung đang bật:

| Sự kiện | Khi nào |
|---|---|
| `DiceManager.OnDiceRollStarted` | Tung xúc xắc tìm bảo vật (mỗi viên một lần rung) |
| `DiceManager.OnUtilityDiceRolled` | Tung xúc xắc của thẻ Cơ hội / Minigame |
| `AuctionManager.OnAuctionEnded` | Người thắng đấu giá là ghế 0 |
| `TurnManager.OnTurnStarted` | Bắt đầu lượt của ghế 0 |

Android: `VibrationEffect.createOneShot(20 ms)` (API 26+), máy cũ dùng `vibrate(20)`, lỗi thì `Handheld.Vibrate()`. iOS: `Handheld.Vibrate()`. Editor / PC: không rung.

**Code mới:**

| File | Việc |
|---|---|
| `Settings/SettingsService` | Đọc / ghi / áp dụng cài đặt, sự kiện `Changed`, danh sách ngôn ngữ `Languages`, chọn sẵn chất lượng theo RAM |
| `Settings/SettingsPopup` | Pop-up: tab, chân cột trái, 4 trang, nối hộp phụ |
| `Settings/SettingsRow`, `SettingsSlider`, `SettingsSwitch`, `SettingsSegment`, `SettingsToast` | Vòng icon (bật/tắt, xám), thanh trượt, công tắc, chọn một, thông báo nhanh |
| `Settings/RenameDialog`, `FeedbackDialog`, `LanguageDialog` + `LanguageRow`, `ConfirmDialog` | Các hộp phụ |
| `Settings/Haptics` | Rung + gắn vào ván |
| `Audio/AudioService` | Khung âm thanh: mixer, 2 AudioSource (Music lặp, SFX), `PlayMusic` / `PlaySfx`, dB = `20·log10(v/100)` (0 hoặc tắt tiếng = −80) |
| `Account/IAccountService` (+ `IFeedbackService`, `FeedbackType`, `GameServices`), `LocalAccountService` (+ `LocalFeedbackService`) | Tài khoản / góp ý qua interface, đang dùng bản giả. Có máy chủ thì thay trong `GameServices` |
| `Loading/SettingsApplyStep` | Bước áp dụng cài đặt lúc mở game |
| `Editor/SettingsPopupBuilder` | Menu Dựng pop-up Cài đặt + `Instantiate(parent, inGame)` cho hai nơi lồng |
| `Editor/AudioMixerBuilder` | Tạo `MainMixer.mixer` (nhóm Music, SFX; tham số `MusicVol`, `SfxVol`) |

**Code sửa:** `InGameMenu` (bỏ panel và hộp hỏi cũ, dùng `SettingsPopup.LeaveRequested`), `MainMenuController` (nút Cài đặt, XEM LẠI → `ShowLevels(true)`, tên người chơi đọc từ `GameServices.Account.DisplayName` và cập nhật khi đổi tên), `MainMenuBuilder` (lồng pop-up, bỏ Cài đặt khỏi "sắp ra mắt", prefab InGameMenu mới), `TutorialBuilder` (kiểm tra prefab trước khi dựng), `LoadingScreenController` + `LoadingBuilder` (mixer, step mới), `GameManager` (gắn rung), `FigmaSkin` (tô chéo 135° `.Diagonal()` cho thẻ hồ sơ, tô ngang `.Horizontal()` cho thanh trượt), `GameplaySkin` (`PurpleOutline` viền #3A1F7A cho tên trên thẻ hồ sơ).

**Bản giả tài khoản (mục 7):** tên lưu ở `coinpybara.account.name`, mặc định "Người chơi". ID sinh ngẫu nhiên một lần dạng `1234-5678` (`coinpybara.account.id`). Dòng "Đăng nhập bằng" ghi "Chưa liên kết". `CheckName` luôn trả về không trùng. Đăng xuất chỉ báo "Đăng nhập sẽ có khi game lên mạng". Xoá tài khoản gọi `PlayerProfile.ResetAll`, xoá tên và ID, rồi về scene `Loading`. Góp ý ghi ra `Debug.Log` và nối vào `feedback.txt` trong `Application.persistentDataPath`.

**Chỗ tự quyết / chưa chốt (mục 9 bàn giao):**

1. Chọn sẵn chất lượng lần đầu theo RAM: dưới 3 GB → Thấp, dưới 6 GB → Vừa, còn lại → Cao. Editor và PC luôn Cao.
2. Rung ở 3 thời điểm như bảng trên, khoảng 20 ms.
3. Cài đặt không bị xoá khi xoá tài khoản.
4. Bản giả tài khoản như đoạn trên.
5. URL Điều khoản / Bảo mật để trống ở hằng `SettingsPopup.TermsUrl` / `PrivacyUrl`. Đang trống mà bấm thì log lỗi nhắc điền.
6. Dòng English "Sắp có" chỉ để thấy chỗ cho ngôn ngữ sau. Thêm ngôn ngữ: thêm một dòng vào `SettingsService.Languages`.

**Chỗ agent tự quyết thêm:**

- Pop-up là prefab riêng với **menu riêng** (theo quy tắc mỗi menu một việc), không dựng trong `MainMenuBuilder` như pop-up Nhiệm vụ, vì hai nơi cùng lồng nó.
- Unity không có API công khai để tạo AudioMixer, nên `AudioMixerBuilder` dùng lớp nội bộ `AudioMixerController` (đã kiểm tên hàm trên 2022.3.62f3). Nếu lỗi, log có hướng dẫn tạo tay.
- `AudioService` chỉ có khi game mở từ màn Loading. Bấm Play thẳng từ MainMenu hay Gameplay thì không có, nhưng hiện cũng chưa có âm thanh nào. Cài đặt vẫn lưu, và đồ họa vẫn áp dụng khi đổi trong pop-up.
- Rung trên iOS dùng `Handheld.Vibrate()`. Kiểu rung này mạnh hơn 20 ms vì Unity không có rung nhẹ sẵn.
- Thanh trượt: phần đã kéo là ảnh 300 px kiểu Filled, nên dải vàng → cam trải theo cả ray chứ không theo đoạn đã kéo như mockup. Mép cắt nằm dưới núm.
- Đổi tên: chữ được chuẩn hoá NFC trước khi xét, vì bàn phím có thể gõ dấu rời. Theo bàn giao, điều kiện "ô trống" xét trên tên đã bỏ khoảng trắng đầu/cuối. Gõ toàn khoảng trắng thì hiện dòng báo trung tính, còn mockup báo đỏ.
- Ngôn ngữ đã có bản dịch mà chưa dùng thì dòng phụ để trống (bàn giao chưa nói).
- Thẻ hồ sơ vẽ đúng cỡ 820×150, vì gradient chéo không cắt 9 mảnh được. Ảnh đại diện là ảnh ở góc trên-trái màn hình chính (`Icon_Character`, thiếu thì `Avatar_0`), cắt tròn bằng Mask.

**Cần user quyết:**

- Dòng phụ của hộp Đổi tên ghi "Tên hiện ở hồ sơ, màn hình chính **và trong ván**". Nhưng bảng người chơi trong ván vẫn dùng tên cố định của ghế 0 ("Capy Cam"). Mục 8 của bàn giao không nhắc tới nên chưa làm.
- Mô tả mức Chất lượng nói tới bóng đổ, nhưng game đang tắt hết bóng (`ShadowToggle`). Vì vậy giữa các mức hiện chỉ khác phần còn lại của URP asset, như độ phân giải render và khử răng cưa.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn. Lần chạy đầu nên xem:

- menu Dựng màn Loading có tạo được mixer không (log `[AudioMixerBuilder]`);
- vị trí chữ trong dòng (tên + mô tả 2 dòng, cao 112);
- núm thanh trượt nằm giữa ray;
- công tắc trượt núm;
- ô nhập Đổi tên / Góp ý trên điện thoại (bàn phím);
- nút RỜI TRẬN trong ván;
- rung trên máy Android thật.

## Phụ lục 33: âm thanh đợt 1 (15 âm) — 24/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_AmThanh_Dot1.md`: 3 bài nhạc (menu, ván, minigame), âm bấm nút / quay lại, rút thẻ, "Tới lượt bạn!", đọc số xúc xắc 1–6, đọc Sấp / Ngửa. Dùng lại `AudioService`, mixer và `SettingsService` của Phụ lục 32.

**Thứ tự menu cần chạy:**

1. **Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh** (menu mới). Menu này làm 4 việc:
   - đặt import cho các file WAV;
   - đặt DSP Buffer Size = Best latency (256);
   - báo file nào còn lặng đầu quá 10 ms;
   - tạo `Assets/Data/SoundCatalog.asset` lần đầu (chạy lại không ghi đè).
2. **Coinpybara ▸ Âm thanh ▸ Cắt khoảng lặng**: chỉ cần khi bước 1 cảnh báo, hoặc khi thay file mới.
3. **Dựng màn Loading**: gắn danh mục vào `LoadingScreenController`. Chưa có danh mục thì menu báo lỗi rồi dừng.

Âm thanh chỉ có khi mở game từ màn **Loading**. Bấm Play thẳng từ MainMenu hay Gameplay thì im lặng, kèm một cảnh báo `[AudioService] Chưa có AudioService…`.

**Import:**

| Thư mục | Load Type | Nén | Khác |
|---|---|---|---|
| `Audio/Music` | Streaming | Vorbis 70 | |
| `Audio/SFX`, `Audio/Voice` | Decompress On Load | ADPCM | Force To Mono, Preload Audio Data |

Lúc Loading, `AudioService` gọi `LoadAudioData()` cho mọi SFX / giọng đọc.

**Chỗ gọi từng âm:**

| Âm | File, hàm | Sự kiện |
|---|---|---|
| `ui_tap` / `ui_back` | `Audio/UiClickSound` (tự gắn vào mọi Canvas gốc) | `Button.onClick` |
| `card_draw` | `Audio/MatchAudio.Attach` | `DeckManager.OnCardDrawn`: cùng khung `Card3DView` bắt đầu cho thẻ bay khỏi chồng |
| `turn_you` | như trên | `TurnManager.OnTurnStarted`, chỉ ghế 0 |
| `vo_dice_1`…`6` | `UI/Dice3DView.OnSettled` → `MatchAudio.ReadDice` | Ngay khung xúc xắc 3D nằm phẳng (`TableThrowView`, cùng lúc `ThrowSync.Settled`). **Mọi lần tung** đều đọc: tìm bảo vật, thẻ Cơ hội, Minigame (user chốt 24/11). Ghế khác −6 dB |
| `vo_coin_sap` / `vo_coin_ngua` | như trên | `CoinFlipManager.OnCoinFlipResult`, bắn sau `ThrowSync.WaitSettled`. `Heads` = Sấp, `Tails` = Ngửa. Ghế khác −6 dB |
| `mus_game_base` | `MatchAudio.Attach` (gọi trong `GameManager.Start`) | Vào ván (Thường + Hướng dẫn): crossfade 1,5 s |
| tắt nhạc ván | `MatchAudio` (`TurnManager.OnGameWon`) + `TutorialManager.ShowResultAfterDelay` | Màn thắng / bảng kết quả Hướng dẫn: fade out 0,6 s |
| `mus_minigame` | `MatchAudio` | `MinigameManager.OnMinigameStarted`: nhớ vị trí nhạc ván, crossfade 0,5 s. `OnMinigameFinished`: crossfade 0,5 s về nhạc ván, phát tiếp từ chỗ cũ |
| `mus_menu` | `MainMenuController.Start` | Vào màn hình chính: fade in 1 s. Mở Cửa hàng / Nhân vật / Kho đồ / Thành tựu (scene chồng) thì không chạy lại `Start` nên nhạc giữ nguyên |

**Cách nhận diện nút "quay lại"** (`UiClickSound`): nút phát `ui_back` thay vì `ui_tap` nếu có component `BackSound`, hoặc tên GameObject bắt đầu bằng một trong các tên sau:

- tên theo bàn giao: `CloseButton`, `BackButton`, `Cancel`, `Stay`;
- tên tiếng Việt mà các builder đang đặt:
  - `NutDong` (nút ×);
  - `NutQuayLai` (mũi tên quay lại);
  - `NutHuy` (HUỶ);
  - `NutKhong` (nút trái của hộp hỏi: Ở LẠI / HUỶ).

Mỗi nút chỉ đăng ký một âm nên không bao giờ phát cả hai. Nút sinh ra lúc chạy (thẻ trong danh sách) được bắt vì `UiClickSound` quét lại khi số Transform trong cây đổi. Canvas gốc sinh sau (prefab InGameMenu, lớp phủ Hướng dẫn) được `AudioService` gắn component khi nạp scene và quét lại mỗi giây.

**Trộn và đúng thời điểm:**

- Âm lượng, pitch, cooldown, số bản chồng lấy từ `SoundCatalog` (sửa được trong Inspector).
  - Quá số bản chồng thì bản cũ nhất của âm đó bị thay.
  - Trong khoảng cooldown thì không phát lại.
- Giọng đọc (`turn_you`, `vo_*`) có một AudioSource riêng, vẫn ra nhóm SFX. Câu mới dừng câu đang đọc. Khi đang đọc, nhạc hạ 4 dB (vào 0,1 s, trả lại trong 0,5 s).
- Nhạc dùng 2 nguồn luân phiên. Bài mới bắt đầu bằng `PlayScheduled`, crossfade equal-power (sin / cos) theo thời gian thật.
- **Nối bài (bàn giao bản 18:04):** `mus_menu` ("Golden Orchard Afternoon") và `mus_game_base` ("Capybara at the Orchard") là bài hoàn chỉnh của user, stereo, khoảng 176 s, có đoạn kết nhỏ dần.
  - Hai bài này **không loop**. Cột mới `SoundDef.endCrossfade` = 2 s.
  - Khi bài còn 2 s, `AudioService.LoopSong` lên lịch nguồn thứ hai phát lại từ đầu bằng `PlayScheduled(dspTime + còn lại − 2)`. Việc lên lịch làm sớm 0,25 s. Sau đó crossfade 2 s, bắt đầu đúng mốc đồng hồ âm thanh đó.
  - `mus_minigame` vẫn là đoạn lặp liền mạch (`endCrossfade` = 0 → `loop = true`).
  - Danh mục tạo trước bản này chưa có cột mới: chạy lại **Âm thanh ▸ Dựng danh mục âm thanh**. Menu chỉ điền 2 s cho hai bài nếu ô còn 0, không ghi đè ô khác.
  - Nhạc giữ stereo: chỉ SFX / Voice bị Force To Mono.
- Giọng đọc có tham số trễ `PlayScheduled(dspTime + delay)`. Đợt 1 chưa có âm "ting" kết quả nên trễ = 0 (`MatchAudio.VoiceDelay`).

**Code mới:** `Audio/SoundCatalog` (+ `SoundDef`, `SoundGroup`), `Audio/MatchAudio`, `Audio/UiClickSound`, `Audio/BackSound`, `Editor/SoundBuilder`.

**Code sửa:**

- `Audio/AudioService`: viết lại, gọi theo mã (`Play`, `PlayMusic`, `StopMusic`, `PushMusic` / `PopMusic`), bỏ `PlayMusic(clip)` / `PlaySfx(clip)` cũ; **(Đổi 30/11/2026, lỗi 7.1: gọi lại đúng bài đang tắt dần thì phát lại từ đầu, không còn bị bỏ qua làm nhạc im hẳn. Đã ghi vào kế hoạch FMOD.)**
- `Loading/SettingsApplyStep`, `LoadingScreenController`, `LoadingBuilder`: thêm danh mục;
- `GameManager`, `TutorialManager`, `MainMenuController`: gắn nhạc.

**Chỗ agent tự quyết:**

- `turn_you` đi nguồn giọng đọc như `vo_*`: cũng hạ nhạc, và câu sau dừng câu trước.
- "Tung nhiều viên cùng lúc thì không đọc": hiện game tung từng viên một (`DiceManager.RollDiceForRelicRoutine` chờ bấm từng lượt), không có ném nhiều viên một lúc, nên **viên nào cũng đọc**.
- **User chốt 24/11: bất cứ lần tung xúc xắc nào xong cũng phải đọc kết quả.** Xúc xắc thẻ Cơ hội / Minigame chỉ có sự kiện lúc bắt đầu tung (`OnUtilityDiceRolled`), nên việc đọc chuyển hẳn sang view ném 3D. Hook mới là `TableThrowView.OnSettled`, gọi ngay sau `ThrowSync.Settled`. Mọi kiểu tung đi chung một đường. Minigame nhiều người tung lần lượt thì đọc từng người; câu sau ngắt câu trước nếu chồng nhau.
- `ui_tap` phát ở `onClick`, tức lúc **thả tay** (cách Button của Unity), không phải lúc vừa chạm. Muốn nghe lúc chạm thì phải đổi sang `IPointerDownHandler`. Chỗ này chờ user quyết nếu thấy trễ.
- Quá `maxInstances` thì thay bản cũ nhất thay vì bỏ qua, để bấm liên tục vẫn nghe từng tiếng.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn. Đã kiểm 15 file WAV đều là PCM 16 bit mono 44,1 kHz, bộ cắt khoảng lặng đọc được. Danh sách kiểm tra nằm ở mục 5 của bàn giao.

## Phụ lục 34: hết đường hở giữa mặt nút và độ dày — 24/11/2026

**Lỗi user báo:** nhiều nút ở các màn có một đường sáng mảnh giữa mặt nút và phần "độ dày" (bóng đặc bên dưới).

**Nguyên nhân:** `FigmaSkin` vẽ bóng đổ rồi trừ đi theo (1 − độ phủ của hình). Ở mép khử răng cưa, hình phủ 50% và bóng cũng chỉ còn 50%, nên tổng chỉ phủ 75%. Vì vậy nền sau lộ ra thành một đường sáng. Bóng đặc cùng màu với viền (nút Cửa hàng, Nhiệm vụ, Kho đồ, Nhân vật, Thành tựu…) thì thấy rõ nhất.

**Sửa tận gốc ở `FigmaSkin.CompositeRaw`:**

- Phần tô **đặc** (alpha 1): bóng nằm trọn bên dưới, phần tô tự che.
- Phần tô trong suốt hoặc hình chỉ có viền: vẫn trừ như cũ, để bóng không lộ qua lớp tô.
- Khoá băm ảnh đổi `v3` → `v4`, nên mọi ảnh vẽ bằng `FigmaSkin` sẽ được **vẽ lại** khi chạy lại builder.
- Ngoài mép ra thì hình giống hệt cũ.
- Cách vá riêng trong pop-up Cài đặt (`SettingsPopupBuilder.Raised`: đế đặc dưới mặt) vẫn giữ, kết quả như nhau.

**Chạy lại để vẽ lại ảnh** (theo thứ tự quen dùng):

1. Dựng Canvas UI
2. Dựng màn thắng
3. Dựng màn Cửa hàng
4. Dựng màn Nhân vật
5. Dựng màn Kho đồ
6. Dựng màn Thành tựu
7. Dựng pop-up Cài đặt
8. Dựng dữ liệu Hướng dẫn
9. Dựng màn hình chính

Menu nào chưa chạy lại thì màn đó vẫn dùng ảnh cũ, còn hở.

**Sửa thêm sau ảnh chụp 24/11 (chạy lại Dựng Canvas UI + Âm thanh ▸ Dựng danh mục âm thanh):**

- **Số đếm chưa đọc trên dải NHẬT KÝ lệch trái trong chấm đỏ.** Chấm là khối co theo chữ, neo góc trái, rộng tối thiểu 40, nên nội dung canh trái; số một chữ số (rộng < 40) bị dồn sang trái. `CanvasBuilder` đổi sang canh giữa.
- **Nhạc phát từ màn Loading:** `SettingsApplyStep` gọi `PlayMusic("mus_menu", 1)` ngay sau khi tạo `AudioService`. Sang màn hình chính cùng bài nên phát tiếp, không ngắt.
- **Nhạc trong ván bị lặng ở đầu:** đo `mus_game_base` thấy 0–4 s chỉ còn −50 dB, 4,25–6,25 s lặng hẳn, tiếng đầu tiên ở 6,608 s. Thêm cột `SoundDef.startOffset` = 6,6 s: phát mới và nối vòng đều bắt đầu từ đó. File của user không bị cắt. Quay lại sau minigame thì phát tiếp từ chỗ đã lưu như cũ.
- **Nhạc minigame nhỏ:** độ to trung bình −21,8 dBFS, so với −14,2 dBFS của hai bài user, tức nhỏ hơn 7,6 dB. Âm lượng trong danh mục đổi từ −8 lên **−0,4 dB**.
- Danh mục có sẵn: menu chỉ đổi ô còn giá trị mặc định cũ, không đụng ô user đã chỉnh.

**Không sửa được bằng code:** các khung / nút là ảnh PNG xuất sẵn từ Figma (`Frames_Bright`, nút chế độ chơi màn hình chính, khung vàng `Frames`). Nếu vẫn thấy hở ở đó thì lỗi nằm trong file ảnh.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch.

## Phụ lục 35: Đăng nhập, tài khoản khách, liên kết, Hộp thư + Quà liên kết — 25/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_DangNhap.md` và 3 mockup: `login-flow-mockup.dc.html`, `mail-gift-mockup.dc.html`, `settings-popup-mockup.dc.html` (tab Tài khoản). Chưa có máy chủ và SDK thật. Mọi lệnh đi qua `IAccountService` / `IMailService`, bản giả là `LocalAccountService` / `LocalMailService`. Khi có máy chủ thì thay trong `GameServices`.

### Thứ tự menu cần chạy

1. **Coinpybara ▸ Dựng pop-up Cài đặt**: tab Tài khoản mới. Menu này chép luôn logo từ `Docs/login-logos/` vào `Assets/Sprites/UI/Login/`.
2. **Coinpybara ▸ Dựng hộp báo** (menu mới): tạo prefab `Assets/Resources/UI/NoticeDialog.prefab`.
3. **Coinpybara ▸ Dựng màn Loading + Đăng nhập** (đổi tên từ "Dựng màn Loading"):
   - dựng thêm Canvas Đăng nhập và EventSystem trong scene Loading;
   - tạo `Assets/Data/FakeAuthConfig.asset` lần đầu (chạy lại không ghi đè) và `Resources/FakeAuthConfigLink.asset`.
   - Thiếu prefab hộp báo thì menu báo lỗi rồi dừng.
4. **Coinpybara ▸ Dựng dữ liệu Hướng dẫn**: cập nhật bản Cài đặt trong ván.
5. **Coinpybara ▸ Dựng màn hình chính**: thêm Hộp thư, pop-up Quà liên kết, số đỏ nút Thư, chấm đỏ nút Cài đặt. Nút Thư không còn báo "sắp ra mắt".

### File mới

| Thư mục | File |
|---|---|
| `Scripts/Account` | `AuthTypes` (enum, `AuthResult`, `LinkedLogin`, `AuthText`, `PasswordRules`) · `FakeAuthConfig` + `FakeAuthConfigLink` · `NameRules` · `LegalLinks` · `ServiceRunner` (giả độ trễ) · `SessionLostWatcher` |
| `Scripts/Login` | `LoginScreen` · `LoginView` · `LoginHubView` · `EmailLoginView` · `RegisterView` · `VerifyView` (kèm `CodeErrors`) · `ForgotView` · `ProfileView` · `PasswordField` · `PasswordChecks` · `CodeInput` · `LoginWidgets` (`InputBox`, `ActionButton`, `ResendRow`, `MessageColors`) |
| `Scripts/Loading` | `AuthStep` |
| `Scripts/Mail` | `MailTypes` · `LocalMailService` · `MailPopup` · `MailRow` (kèm `MailText`) · `GiftPopup` |
| `Scripts/UI` | `NoticeDialog` |
| `Scripts/Menu` | `LinkReminder` |
| `Scripts/Settings` | `LinkCard` · `LinkTile` · `LinkEmailDialog` |
| `Editor` | `LoginKit` (widget dùng chung) · `LoginBuilder` · `NoticeDialogBuilder` · `MailPopupBuilder` · `AuthSimulationMenu` |

**Sửa:**
- `IAccountService`, `LocalAccountService` (viết lại).
- `LoadingScreenController`, `LoadingBarView.ResetTo`.
- `SettingsPopup`: bỏ `TermsUrl`/`PrivacyUrl` (chuyển sang `LegalLinks`), bỏ dòng "Đăng nhập bằng".
- `ConfirmDialog`: thêm chế độ một nút `ShowSingle`.
- `RenameDialog`: dùng `NameRules`.
- `MainMenuController`, `ShopTopUpPage`, `ShopController.CloseShop`.
- `PlayerProfile`: `HasAnyTopUp`; `ResetAll` xoá thêm khoá thư và khoá nhắc liên kết.

### Thử từng tình huống

Mở scene **Loading** rồi bấm Play. Chỉnh `Assets/Data/FakeAuthConfig.asset` trong Inspector:

| Muốn thử | Làm thế nào |
|---|---|
| Màn Đăng nhập lần đầu | Menu **Coinpybara ▸ Giả lập ▸ Xoá phiên đăng nhập** |
| Tự đăng nhập lại | Đăng nhập xong rồi Play lại: thanh hiện "Đang đăng nhập…" → "Chào mừng trở lại, {Tên}!" → màn hình chính |
| Phiên hết hạn (dải vàng) | `sessionExpired` = bật, đang có phiên không phải khách (vé khách không hết hạn) |
| Mất mạng | `offline` = bật. Thanh dừng ở 55%, hiện hộp MẤT KẾT NỐI. Tắt `offline` rồi bấm THỬ LẠI. Bật `offline` lúc đang ở màn Đăng nhập thì mọi nút gửi đều hiện hộp |
| Bảo trì / Bắt buộc cập nhật / Bị khoá | `server` = Maintenance / UpdateRequired / Banned |
| Google/Facebook/Apple | `providerOutcome`: NewAccount → Đặt tên (Google điền sẵn "Minh Anh"); ExistingAccount → vào thẳng; Cancel → báo nhanh; EmailUsedByOtherMethod → hộp EMAIL ĐÃ CÓ TÀI KHOẢN |
| Nút Apple trên Android / Editor | `pretendIOS` = bật |
| Đăng nhập Email | `capy@gmail.com` + `capy1234`: tài khoản "Capy Cam". `moi@gmail.com` + `capy1234`: chưa xác minh → màn Xác minh. Sai 5 lần thì khoá 5 phút |
| Đăng ký email đã có | Đăng ký bằng `capy@gmail.com` hoặc `moi@gmail.com` |
| Mã 6 số | `123456` đúng · `000000` hết hạn · mã khác sai, sai 5 lần thì khoá ô |
| Tên trùng | Gõ `Capy` (không phân biệt hoa thường) |
| Liên kết ở Cài đặt | `providerOutcome` = NewAccount → liên kết được (khách lần đầu thì hiện pop-up QUÀ LIÊN KẾT); TakenByOther → hộp "Không liên kết được" (tài khoản thường) hoặc "Đã có tài khoản khác" + CHUYỂN (khách) |
| Thêm email bị trùng | Thêm email `minhanh@gmail.com` |
| Đăng nhập ở máy khác | Đang Play ở màn hình chính hoặc trong ván: **Coinpybara ▸ Giả lập ▸ Đăng nhập ở máy khác** |
| Nhắc liên kết | Là khách + đã xong Hướng dẫn (đã mở Cửa hàng). Lần đầu về màn hình chính thì hiện; sau đó mỗi lần mở game, cách lần trước từ 3 ngày. Muốn thấy lại: xoá khoá `coinpybara.link.*` hoặc chạy Xoá tiến trình người chơi |
| Quà chào mừng | Tạo tài khoản bằng Google/Facebook/Apple/Email → xong Hướng dẫn màn 1 → về màn hình chính thì hiện pop-up quà → Hộp thư → NHẬN QUÀ |

Bản giả chỉ có **một bộ dữ liệu chơi** trên máy (`PlayerProfile`). "Đăng nhập vào tài khoản đã có" và "CHUYỂN tài khoản" chỉ đổi phiên và tên, không đổi Quýt / Ngọc / vật phẩm.

### Chỗ tự quyết

**Theo đề xuất ở mục 12 của handoff:**
1. Panel Đăng nhập nằm trong scene Loading. Đăng nhập xong thì hiện lại thanh với "Đang vào game…".
2. Nút Back của Android làm như nút Quay lại. Ở màn chọn cách và màn Đặt tên thì bỏ qua.
3. Hộp thư trống thì hiện "Chưa có thư nào.".
4. Chưa có xoá thư. Thư có quà không hết hạn.
5. Một bộ dữ liệu trên máy (đã nói ở trên).
6. Ô mã trong hộp Thêm email dùng 6 ô như màn Xác minh.

**Thêm trong lúc làm:**
- **Nạp màn hình chính bắt đầu khi `ResumeSession` trả Ok**, không còn nạp ngầm ngay từ khung đầu. Lý do: lần nạp đó không huỷ được, mà phiên có thể hết hạn hoặc bị khoá. Bản giả trả lời sau 0,65 s, lúc thanh mới khoảng 25%, nên gần như không chậm hơn trước.
- Có phiên nhưng chưa đặt tên (thoát game ở màn Đặt tên) → vào thẳng màn Đặt tên.
- Thêm `AuthStatus.NoSession` (không có phiên) và `FakeAuthConfig.sessionExpired` (để thử dải vàng). Handoff không liệt kê hai mục này.
- **Quà chào mừng gửi lúc bấm BẮT ĐẦU CHƠI** (`CreateProfile`), không gửi lúc vừa đăng nhập Google. Nhờ vậy bấm "Dùng tài khoản khác" thì không có thư thừa.
- Bị đẩy ra hoặc bị khoá giữa chừng thì bản giả xoá phiên trên máy. Về Loading là rơi vào màn Đăng nhập.
- Giờ bảo trì, ngày khoá, email hỗ trợ trong hộp là chuỗi `[GIỜ XONG]` / `[NGÀY]` / `[EMAIL HỖ TRỢ]` trong `FakeAuthConfig`, giống mockup. Bản thật do máy chủ trả về. **(Đã đổi 02/12/2026, Phụ lục 68: `FakeAuthConfig` đã xoá, email hỗ trợ / bảo trì do máy chủ trả qua `/v1/health`; hộp TÀI KHOẢN BỊ KHOÁ không còn chuỗi giữ chỗ.)**
- Font Baloo 2 không có ký tự ✓, nên mọi chỗ "✓ …" dùng icon dấu tích: ô liên kết, dòng gợi ý tên, "Đã nhận".
- Viền ô quà đính kèm vẽ nét liền (mockup nét đứt).
- Ô mật khẩu trong hộp Thêm email không có nút mắt, như mockup Cài đặt.
- Logo màn Loading và logo màn Đăng nhập nằm ở hai Canvas khác nhau. Lúc chuyển, logo Loading ẩn đi, logo Đăng nhập bắt đầu đúng chỗ đó rồi trượt lên.
- Chơi xong Hướng dẫn màn 1 lần đầu thì về màn hình chính ở **bảng chọn màn**, như mọi màn Hướng dẫn khác (`ReturnToLevelSelect`).

**Cần user quyết (đang làm theo mặc định):**
- **Nạp Ngọc khi là khách:** hiện hộp nhắc trước lần nạp đầu. ĐỂ SAU vẫn cho mua. LIÊN KẾT NGAY thì đóng Cửa hàng, mở Cài đặt ▸ Tài khoản.
- **URL** Điều khoản, Bảo mật, trang Hỗ trợ, trang game trên Google Play / App Store: các hằng trong `Scripts/Account/LegalLinks.cs` vẫn trống.
- **Số ngày hết hạn phiên** cho tài khoản đã liên kết: việc của máy chủ.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn.

## Phụ lục 36: đăng nhập thật bằng Firebase (đợt 1: khách + Email) — 25/11/2026

User chọn Firebase Authentication (gói Spark miễn phí). Project Firebase là `coinpybara-a7d66`.
- Đã bật: Email/Password, Anonymous, Google (Google mới bật để đặt tên công khai, chưa dùng).
- Mẫu thư: tiếng Việt.
- Cấu hình: `Assets/google-services.json`. Editor dùng `Assets/StreamingAssets/google-services-desktop.json`, SDK tự sinh.
- SDK: Firebase Auth 14.2.0 (`Assets/Firebase`, `ExternalDependencyManager`).

### Thay đổi

- `GameServices.Account` = **`FirebaseAccountService`** (file mới). Bản giả `LocalAccountService` vẫn còn: đổi một dòng trong `IAccountService.cs` là chạy lại bằng dữ liệu thử của Phụ lục 35.
- **Firebase xác minh email và đặt lại mật khẩu bằng LINK trong thư**, không phải mã 6 số. Vì vậy:
  - `IAccountService` bỏ `VerifyEmail` / `ResendCode` / `ResetPassword` / `VerifyLinkEmail`, thêm `CheckEmailVerified` / `ResendVerification`.
  - `DeleteAccount` thành lệnh bất đồng bộ (có callback).
  - Thêm trạng thái `NotSupported`, `Failed`.
  - **Màn Xác minh:** "Mở thư gửi tới … và bấm link xác minh, rồi quay lại đây", nút **TÔI ĐÃ XÁC MINH**, dòng "Gửi lại thư" chờ 60 giây, "Đổi email".
  - **Quên mật khẩu còn 1 bước:** nhập email → **GỬI LINK** → về màn Đăng nhập Email kèm thông báo nhanh. Người chơi đặt mật khẩu mới trên trang web của Firebase.
  - **Hộp Thêm email**, bước 2: "mở thư và bấm link" → XÁC MINH. Email được gắn vào tài khoản ngay ở bước 1, nhưng **quà liên kết chỉ gửi khi email đã xác minh**: bấm XÁC MINH thành công, hoặc lần mở game sau khi đã bấm link. Đóng hộp ở bước 2 chỉ báo "Xác minh email trong thư để hoàn tất liên kết và nhận quà" (sửa sau ảnh chụp 25/11: trước đây gửi quà ngay khi gắn email). Khách đã có tên mà chưa xác minh email vẫn vào game bình thường, không bị chặn ở màn Xác minh. **Email chưa xác minh không tính là đã liên kết**: ô Email vẫn "+ Thêm", vẫn là khách (nhãn + chấm đỏ). Thêm email lần nữa thì game gỡ email chưa xác minh ra (`UnlinkAsync("password")`) rồi gắn email mới — sửa được email gõ sai.
  - Bỏ `CodeInput` (ô mã 6 số) và `LoginKit.Code`.
- Mở game khi tài khoản Email chưa xác minh → vào thẳng màn Xác minh.
- **Tự đăng nhập lại (sửa sau lần chạy 25/11):** chờ Firebase nạp xong người dùng đã lưu (sự kiện `StateChanged` đầu tiên, tối đa 3 s) rồi mới hỏi. Trước đó đọc `CurrentUser` quá sớm nên tưởng không có phiên. Hỏi lại tài khoản bị lỗi thì log `[Firebase] ResumeSession: …` và chỉ kết thúc phiên khi tài khoản đã bị xoá (`UserNotFound`) hoặc phiên bị thu hồi (tài khoản không phải khách). Lỗi khác giữ phiên. Bị khoá: hộp TÀI KHOẢN BỊ KHOÁ. **(Đổi 30/11/2026, lỗi 4.2: chờ quá 3 s mà máy vẫn có khách đã đặt tên thì CHƠI NGAY vào lại đúng khách đó — "Chào mừng trở lại, <tên>!" — không tạo khách mới. Xem Phụ lục 60.)**
- **Tài khoản mới (bấm BẮT ĐẦU CHƠI ở màn Đặt tên) xoá tiến độ chơi trên máy** (`PlayerProfile.ResetAll`: màn đã xong, Quýt, Ngọc, vật phẩm, thư). Cài đặt máy giữ nguyên. Lý do: dữ liệu chơi chưa tách theo tài khoản; trước đây tài khoản mới đọc phải tiến độ cũ và báo "đã nhận thưởng màn này" (ảnh chụp 25/11). Đăng nhập lại tài khoản ĐÃ CÓ thì không xoá, nhưng cũng chưa lấy được tiến độ của tài khoản đó (cần lưu đám mây).
- Sai mật khẩu: Firebase không nói còn mấy lần, nên **game tự đếm trên máy**. Lần sai thứ 5 khoá 5 phút như thiết kế. Firebase tự chặn thêm khi bị dò quá nhiều (`TooManyRequests`).
- Tài khoản bị vô hiệu hoá trong Firebase console → hộp TÀI KHOẢN BỊ KHOÁ. Không có ngày mở khoá nên câu bỏ phần "tới {ngày}".
- Xoá tài khoản: Firebase chỉ cho xoá khi vừa đăng nhập gần đây. Nếu bị từ chối, game báo "Hãy đăng xuất rồi đăng nhập lại, sau đó xoá tài khoản". **(Đổi 30/11/2026, lỗi 4.3: máy chủ xoá hộ — `POST /v1/account/delete` — nên không còn điều kiện "vừa đăng nhập gần đây" và không còn câu báo này. Đăng xuất của khách cũng đi đường này. Xem Phụ lục 60.)**
- ID hiển thị (1234-5678) suy ra cố định từ UID Firebase. Tên người chơi lưu ở `DisplayName` của Firebase.

### Vẫn là bản giả (đợt sau)

| Phần | Ghi chú |
|---|---|
| Google / Facebook / Apple | Báo "… sẽ có ở bản sau". Cần SHA-1, plugin Google Sign-In, app Facebook, tài khoản Apple Developer |
| Kiểm tên trùng | Luôn "còn trống". Cần Firestore |
| Hộp thư, quà 300 Ngọc | Thư vẫn lưu trên máy (`LocalMailService`) |
| Đẩy máy cũ ra | Chỉ thử được bằng menu Giả lập |
| Bảo trì / bắt buộc cập nhật | Vẫn đọc `FakeAuthConfig.server`. Sau này dùng Remote Config |
| Mất mạng giả | `FakeAuthConfig.offline` vẫn ép mọi lệnh trả "mất mạng" |
| **Dữ liệu chơi** (Quýt, Ngọc, vật phẩm) | **Vẫn chỉ trên máy.** Đổi máy chưa giữ được tiến độ |

### Menu cần chạy lại

1. Dựng pop-up Cài đặt
2. Dựng màn Loading + Đăng nhập
3. Dựng dữ liệu Hướng dẫn
4. Dựng màn hình chính

### Thử

Mở scene Loading, bấm Play (cần có mạng).

| Muốn thử | Làm thế nào |
|---|---|
| Khách | CHƠI NGAY → hộp Tài khoản khách → CHƠI NGAY → Đặt tên → Hướng dẫn màn 1. Firebase console ▸ Authentication ▸ **Users** có thêm một người dùng *anonymous* |
| Đăng ký | Đăng ký bằng email thật → mở thư (tiếng Việt, có thể nằm trong Spam) → bấm link → về game bấm TÔI ĐÃ XÁC MINH → Đặt tên |
| Quên mật khẩu | GỬI LINK → mở thư → đặt mật khẩu mới trên web → đăng nhập lại trong game |
| Tự đăng nhập lại | Thoát Play rồi Play lại: vào thẳng màn hình chính. Muốn về màn Đăng nhập thì vào Cài đặt ▸ Đăng xuất |
| Bị khoá | Firebase console ▸ Users ▸ ⋮ ▸ Disable account → Play lại |
| Khách liên kết Email | Cài đặt ▸ Tài khoản ▸ ô Email → Thêm email → bấm link trong thư → XÁC MINH → pop-up QUÀ LIÊN KẾT |

**Chưa chạy thử trong Unity.** Đã biên dịch sạch (mã nguồn Firebase có assembly riêng nên không đưa vào lần kiểm tra).


---

## Phụ lục 37 — Sửa lỗi đăng nhập, âm thanh, hướng dẫn và hiển thị (25/11/2026)

> Bản đầu của phụ lục này do một agent khác viết; ngày 25/11 đã đối chiếu lại từng mục với code, scene và mockup rồi sửa.
> Mục nào lời giải thích cũ sai thì ghi rõ bên dưới.

1. **Đăng nhập Email sai mật khẩu báo "Có lỗi xảy ra" (`FirebaseAccountService.SignInEmail`).**
   `Editor.log` có 8 lần `[Firebase] Lỗi Failure: An internal error has occurred.`, lần nào cũng từ `SignInEmail` → `Map`.
   Sửa: trong `SignInEmail`, `AuthError.Failure` được tính là `WrongCredentials` (đếm lần sai, "còn N lần thử"). Phần này đã có trong commit `560c762`.
2. **Nhạc ván (`mus_game_base`) lặng ở đầu.** Không sửa code: `SoundBuilder` đã có `startOffset = 6,6`.
   `SoundCatalog.asset` đã được chạy lại menu, giờ có `startOffset: 6.6`; `mus_minigame` cũng đổi `−8 → −0,4 dB` theo builder.
3. **Âm "Tới lượt bạn" phát khi chưa bấm BẮT ĐẦU.** `StartNewMatch` → `StartGame` bắn `OnTurnStarted` ngay trong cùng frame, trước khi popup mở đầu đóng.
   - Sửa: `TutorialManager.SuppressTurnAudio` (cờ `suppressingTurnAudio`, chỉ bật khi màn có popup mở đầu) chặn `turn_you` trong `MatchAudio`.
   - Bấm BẮT ĐẦU thì tắt cờ, và phát `turn_you` nếu đang là lượt người chơi.
   - Bản cũ chặn thêm khi có *bất kỳ* popup nào mở; đã bỏ phần đó.
4. **Bảng tin còn trống lúc khoanh (Hướng dẫn).**
   - Trường mới `TutorialStep.announcement`: dòng tin đẩy vào Bảng tin đúng lúc hiện bước.
   - Màn 1: bước Bảng tin đẩy dòng "Chào mừng đến với Coinpybara! Đây là Bảng tin đấu giá nha!".
   - Màn 2: thêm bước khoanh lại Bảng tin ngay sau bước "Đặt 3 xu", lúc dòng thật "[ĐẤU GIÁ] … nâng giá lên 3 xu!" vừa hiện.
   - Bản cũ đẩy câu chào vào mọi bước khoanh Bảng tin; đã thay bằng trường dữ liệu ở trên.
5. **Bấm Tiếp để rút bài nhưng không rút (màn 1).**
   - Nguyên nhân: bước kế tiếp (đồng hồ, `BidTimer`) chỉ vào bảng góc của người chơi, thứ luôn có sẵn, nên hiện ra ngay trong cùng frame. Bước này là kiểu chờ nút Tiếp → `IsHolding` vẫn đúng → `GameManager.TurnExecutionRoutine` kẹt ở `WaitIfHeld()`, chưa rút bài.
   - Sửa: bước đồng hồ có `showAfter = AuctionOpened`.
6. **Lật lá bài thì nửa lá chìm xuống sàn (`Card3DView.FlipToFrontRoutine`).**
   - Tâm lá nằm ở y = 0,13 (sát mặt sân) và lật quanh trục dọc (`flipSideways`). Lúc dựng đứng 90°, nửa bề ngang (1,92 / 2 = 0,96) chìm xuống dưới mặt sân.
   - Sửa: nhấc theo `sin(góc) × flipLiftHeight`, với `flipLiftHeight = 1,05` (0,96 + khe hở ~0,09), rồi hạ về chỗ cũ.
7. **Lá bài trên bàn rất khó bấm.**
   - Nguyên nhân: trong `Gameplay.unity`, `CardRoot/FrontFace` và `BackFace` là World Space Canvas có `GraphicRaycaster`. Vì vậy `EventSystem.IsPointerOverGameObject()` luôn đúng khi trỏ vào lá, và `CardZoomView` bỏ qua cú chạm.
   - Sửa: `ArenaBuilder` tắt `GraphicRaycaster` và `raycastTarget` của hai mặt thẻ. `CardZoomView` giữ nguyên như cũ.
   - Lời giải thích cũ "capy, mây đè lên chặn tia" là **sai**: trong ván chỉ có 3 collider (`DrawDeckPile`, `Card`, `ArenaFloor`), capy và mây không có collider. Đã gỡ `RaycastNonAlloc` và phần tắt raycast lúc chạy (`Card3DView.Awake`), vì trùng với builder.
8. **Tài khoản mới thoát giữa Hướng dẫn màn 1, mở lại vào thẳng màn hình chính.**
   - Đã chốt với người dùng: **chỉ áp dụng cho tài khoản mới tạo**.
   - `PlayerProfile.MarkNewAccountTutorial(PlayerId)` được gọi khi Đăng nhập đưa tài khoản vừa đặt tên vào màn 1.
   - Màn Loading tự đăng nhập: đúng tài khoản đó và chưa thắng màn 1 → nạp Gameplay, màn 1.
   - `ResetAll` xoá dấu này.
   - Phụ lục 38 mở rộng điều kiện thành "chưa thắng hết 3 màn đầu" (hàm `PlayerProfile.InOnboarding`).
   - Bản cũ áp cho mọi người chưa thắng màn 1. Màn 1 không có nút bỏ qua, nên người cài lại máy cũng bị đẩy vào màn 1 ở mọi lần mở game.
9. **Nhạc menu không phát ở màn Loading.** `Loading.unity` không có `AudioListener`, trong khi mọi scene khác có. `LoadingBuilder` thêm `AudioListener` vào `Main Camera`.
10. **Thông báo nhanh bị cắt mép trên trên màn 20:9 (`SettingsPopupBuilder.BuildToast`).**
    - Mockup đặt thông báo cách đỉnh *màn hình* 30 px (khung 2145×965). Code cũ đặt nó trong khung 1920×1080 canh giữa, nên trên màn cao 965 nó lố lên 27,5 px.
    - Sửa: neo vào mép trên-giữa toàn màn hình. Ba nơi dùng (Cài đặt, Đăng nhập, Hộp thư) đều truyền vào khung giãn toàn màn, nên đều đúng.
11. **Repo:** commit `560c762` lỡ đưa `build.rsp` và `check.dll` (file sinh ra từ script kiểm biên dịch) vào repo. Đã gỡ khỏi git (file trên máy vẫn còn) và thêm vào `.gitignore`.

### Menu cần chạy lại

1. **Coinpybara ▸ Dựng sân đấu** (mở scene Gameplay trước): tắt raycast hai mặt thẻ.
2. **Coinpybara ▸ Dựng pop-up Cài đặt**: thông báo nhanh mới.
3. **Coinpybara ▸ Dựng màn Loading + Đăng nhập**: `AudioListener` và thông báo nhanh mới.
4. **Coinpybara ▸ Công cụ lẻ ▸ Đặt lại dữ liệu Hướng dẫn về mặc định**: đưa các bước mới vào `Level_01` / `Level_02`.
   Menu "Dựng dữ liệu Hướng dẫn" không cập nhật các bước của màn đã có. Theo git, 10 asset màn chưa từng được chỉnh tay kể từ khi tạo (22/10), nên ghi đè không mất gì.
5. **Coinpybara ▸ Dựng màn hình chính**: theo thứ tự quen thuộc, sau Loading.

### Lỗi đã ghi, chưa sửa

- Dòng Bảng tin tự tắt sau `announceLifetime` = 5 giây. Người chơi đọc bước khoanh Bảng tin lâu hơn 5 giây thì ô lại trống (cả màn 1 lẫn màn 2).

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn của Unity (không tính mã nguồn Firebase).


---

## Phụ lục 38 — Tài khoản mới phải xong 3 màn Hướng dẫn đầu mới vào màn hình chính (25/11/2026)

Người dùng chốt:
- Bắt buộc **hết màn 3**: hết phần dắt tay (làm quen bàn chơi, đấu giá, Thẻ Bảo Vật).
- Chỉ áp dụng cho **tài khoản mới tạo**, cùng quy tắc với Phụ lục 37 mục 8.
- Trong màn 1–3 **ẩn cả hai lối về** màn hình chính.
- Thắng màn 3 thì hiện bảng HOÀN THÀNH **một nút giữa**, đếm ngược **12 giây** rồi tự vào màn hình chính.
- Kịch bản hướng dẫn các thành phần của màn hình chính: người dùng gửi sau.

### Luật

- `PlayerProfile.OnboardingLevels = 3`.
- `InOnboarding(playerId)` đúng khi: dấu `coinpybara.tutorial.newAccount` trùng `playerId` **và** chưa thắng màn 3. Dấu này ghi lúc tài khoản vừa đặt tên vào màn 1.
- `NextOnboardingLevel()` trả về màn đầu tiên trong 1..3 chưa thắng.

### Luồng

| Lúc | Đi đâu |
|---|---|
| Tạo tài khoản, đặt tên xong | Màn 1 (ghi dấu) |
| Mở game, tự đăng nhập, `InOnboarding` | Màn chưa thắng đầu tiên trong 1..3 |
| Đăng nhập lại qua màn Đăng nhập (phiên hết hạn…), `InOnboarding` | Như trên (`LoadingScreenController.Enter`) |
| Thắng màn 1, 2 | Bảng HOÀN THÀNH chỉ có **MÀN TIẾP**, nằm giữa |
| Thắng màn 3 | Bảng HOÀN THÀNH, nút giữa **XUẤT PHÁT (12)** đếm ngược. Bấm, hoặc hết 12 giây, thì vào màn hình chính (không mở bảng chọn màn) |
| Đang ở màn 1–3 | Cài đặt trong ván **không có RỜI TRẬN** (`TutorialManager.LeaveLocked`) |

- Màn 1–3 là màn dắt tay (`AllStepsDone`), không có đường thua, nên không có bảng "CHƯA VỀ NHẤT" cần chặn.
- Người đã thắng màn 3, hoặc tài khoản cũ, chơi lại màn 1–3 từ bảng chọn màn thì vẫn như cũ (có VỀ DANH SÁCH, RỜI TRẬN).

### Code

- `TutorialManager`:
  - `onboarding` tính lúc `Begin`, vì thắng màn 3 làm `InOnboarding` thành false.
  - `onboardingEnterSeconds = 12` (Inspector).
  - `OnboardingCountdown`, `EnterMainScreen`.
- `TutorialOverlay.ShowResult`: không có nút phụ thì nút chính dời vào điểm giữa của hai vị trí gốc, tức giữa hộp. Áp dụng cho mọi bảng một nút; màn 10 thắng cũng hết lệch. Thêm `SetResultPrimaryLabel`.
- `SettingsPopup.ApplyContext`: `RỜI TRẬN` chỉ hiện khi `inGame && !TutorialManager.LeaveLocked`.
- `LoadingScreenController`: tự đăng nhập và `Enter` hỏi `InOnboarding` / `NextOnboardingLevel`.

Không cần chạy lại menu nào: chỉ đổi code chạy lúc chơi.

### Thử

1. Menu **Coinpybara ▸ Giả lập ▸ Xoá phiên đăng nhập** (menu Giả lập đã xoá 02/12/2026 — nay dùng **Cài đặt ▸ Đăng xuất**) và **Công cụ lẻ ▸ Xoá tiến trình người chơi**, rồi Play từ scene Loading.
2. Tạo tài khoản → màn 1. Mở Cài đặt: không có RỜI TRẬN. Thắng: chỉ có MÀN TIẾP ở giữa.
3. Giữa màn 2, dừng Play rồi Play lại từ Loading → vào thẳng màn 2.
4. Thắng màn 3: nút XUẤT PHÁT đếm 12 → 1, tự vào màn hình chính.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch.

> Phụ lục 39 bỏ điều kiện "chỉ tài khoản mới tạo": giờ mọi tài khoản chưa thắng màn 3 đều phải chơi.


---

## Phụ lục 39 — Màn Hướng dẫn bắt buộc cho mọi tài khoản + chồng bài hết bài vẫn giữ mặt lưng (25/11/2026)

Người dùng chạy thử bản Phụ lục 38 và báo hai lỗi.

### 1. Tài khoản tạo trước bản 25/11, chưa xong 3 màn đầu, vẫn vào thẳng màn hình chính

- **Nguyên nhân:** code chạy đúng luật cũ. `InOnboarding` cần dấu `coinpybara.tutorial.newAccount` trùng mã người chơi, mà dấu này chỉ ghi lúc tài khoản vừa đặt tên. Tài khoản tạo trước bản 25/11 không có dấu.
  `Editor.log` cho thấy luồng Loading → `MainMenu.unity` → `Gameplay.unity` (màn 1 do người chơi tự bấm vào).
- **Người dùng chốt:** áp cho **mọi tài khoản** chưa thắng màn 3.
- **Sửa (`PlayerProfile`):**
  - `InOnboarding(playerId)` = đã đăng nhập (`playerId` khác rỗng) **và** chưa thắng màn 3.
  - Bỏ dấu tài khoản mới: xoá `KeyNewAccountTutorial`, `MarkNewAccountTutorial` và lời gọi trong `LoadingScreenController.Enter`.
  - Khoá cũ còn nằm trong PlayerPrefs trên máy thử thì không ai đọc nữa, để đó không sao.
- **Đánh đổi đã biết:** tiến trình chỉ lưu trên máy (chưa có Firestore). Cài lại game hay đổi máy là phải chơi lại màn 1–3. Khi có lưu đám mây thì đọc "đã xong màn 3" từ tài khoản.
- Phần còn lại giữ nguyên như Phụ lục 38: chọn màn chưa thắng đầu tiên, ẩn RỜI TRẬN, bảng HOÀN THÀNH một nút, đếm ngược XUẤT PHÁT. Chỉ đổi lời chú thích trong `TutorialManager`, `SettingsPopup`, `LoadingScreenController`.

### 2. Mất mặt lưng trên chồng bài (Hướng dẫn màn 1)

- **Nguyên nhân:** bộ bài kịch bản màn 1 chỉ có **1 lá** (`Editor.log`: `[DeckManager] Bo bai kich ban 1 la, khong xao: ART_01`).
  - Rút xong thì `PeekNext()` trả null. `DeckPileView` có `hideWhenEmpty = 1` (trong scene) nên tắt renderer của `DrawDeckTopFace`.
  - Thân `DrawDeckPile` (màu mép giấy) vẫn còn, nên chỉ thấy một khối xám trơn.
  - Màn 2–3 bị y vậy khi hết bài kịch bản. Ván thường cũng bị, trong lúc vừa rút lá cuối và chưa tới lần rút sau (lúc chồng bỏ được xáo lại).
- **Người dùng chốt:** hết bài vẫn giữ mặt lưng.
- **Sửa (`DeckPileView`):** bỏ trường `hideWhenEmpty`. Hết bài thì `Refresh` không đổi gì, tấm mặt trên giữ ảnh lưng đang hiện.
  Giá trị `hideWhenEmpty: 1` còn trong `Gameplay.unity` là trường mồ côi: Unity bỏ qua và tự xoá lần lưu scene sau.

### Menu cần chạy lại

Không có. Chỉ đổi code chạy lúc chơi.

### Thử

1. Play từ scene Loading bằng tài khoản cũ chưa thắng màn 3 → vào thẳng màn chưa thắng đầu tiên. Cài đặt trong ván không có RỜI TRẬN.
2. Màn 1: rút lá ART_01 xong, chồng bài vẫn hiện mặt lưng.
3. Thắng màn 3 → XUẤT PHÁT đếm ngược → màn hình chính. Mở lại game → vào thẳng màn hình chính.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch bằng Roslyn của Unity.


---

## Phụ lục 40 — Bong bóng Hướng dẫn: không lọt khỏi mép trên, cao vừa nội dung (25/11/2026)

Người dùng báo (kèm ảnh màn 2, bước "Đang cất bảo vật vào khay…"):
- khung lời thoại sát mép trên bị tràn ra ngoài màn hình;
- nội dung ít mà khung vẫn to.

### Nguyên nhân

- Mascot nằm ở `y = −92` so với mép trên bong bóng, tức nhô lên 92 px. `TutorialOverlay` chỉ kẹp **hình chữ nhật của khung**:
  - bước chờ không có ô sáng: đỉnh khung cách mép trên 40, nên mascot lố ra ngoài 52 px;
  - `PlaceBubble` bị kẹp vào mép trên: đỉnh khung cách mép 16, nên mascot lố 76 px.
- Khung cố định 780×270. Lời thoại tự co chữ trong ô cao 130 và luôn chừa hàng nút TIẾP, kể cả ở bước không có nút.

### Sửa

- **Chiều cao theo nội dung** (`TutorialOverlay.FitBubbleHeight`, chạy mỗi lần `Layout`):
  `cao = bodyTop (50) + cao lời thoại + (có nút TIẾP hoặc ô nhắc ? rowGap 12 + rowBand 78 : textBottomPad 24)`.
  - Cao lời thoại đo bằng `TMP GetPreferredValues` theo bề ngang 700, mỗi lần đổi bước (`MeasureBody`).
  - Ô nhắc hiện ra (làm sai) thì khung cao thêm hàng dưới, ô nhắc tắt thì khung thấp lại.
- **Lời thoại cỡ cố định 32** (Figma): bỏ tự co 20–32, canh trên-trái. Mọi bước cùng cỡ chữ, lời dài thì khung cao hơn.
- **Nút TIẾP và ô nhắc neo đáy** bong bóng, cách đáy 14 / 18 như bản 270 cũ.
- **Nền bong bóng 9 mảnh đủ 4 phía** (`Slice.Full`, trước là chỉ giãn ngang) để giãn dọc không méo góc bo và bóng.
- **Kẹp có tính mascot** (`MascotOverTop`):
  - bước chờ: đỉnh *mascot* cách mép trên vùng an toàn 40;
  - `PlaceBubble`: mép trên trừ thêm phần mascot nhô lên.
- Các số bố cục là hằng `BubbleBodyTop / BubbleRowGap / BubbleRowBand / BubbleTextBottomPad` trong `TutorialBuilder`. Builder vừa dùng chúng để đặt phần tử, vừa ghi vào các trường của `TutorialOverlay`.

Ví dụ: một dòng, không nút ≈ 125 px (trước 270); một dòng, có nút TIẾP ≈ 190 px.

### Menu cần chạy lại

**Coinpybara ▸ Dựng dữ liệu Hướng dẫn**: dựng lại prefab `TutorialOverlay` và ảnh nền `TutorialBubble`. Menu này không ghi đè các bước của màn đã có.

### Thử

1. Màn 2, bước "Đang cất bảo vật vào khay…": mascot nằm trọn trong màn hình, khung thấp chỉ vừa một dòng.
2. Bước có nút TIẾP: nút sát đáy khung, không còn khoảng trống thừa.
3. Bước chờ thao tác, cố bấm sai: ô nhắc đỏ hiện, khung cao thêm, 3 giây sau thấp lại.
4. Bước lời dài (màn 3 "Thẻ Bảo Vật có 5 cấp…"): chữ không bị co, khung cao theo, góc bo không méo.

### Thêm: dòng "+N Quýt" trong ô thưởng bảng HOÀN THÀNH canh giữa

- **Lỗi** (ảnh màn 4): ô thưởng 760×130. Dòng Quýt (`QuytRow`, cao 92) neo sát đỉnh ô để chừa chỗ cho dòng "Mở khoá …" ở dưới. Màn không mở khoá gì thì dư 38 px ở đáy, dòng Quýt lệch lên.
  - Bản cũ chỉ xử lý ca ngược lại: không có Quýt thì đẩy dòng Mở khoá lên giữa.
  - Theo bề ngang, icon đứng cố định ở x 218 và chữ canh trái, nên số ngắn ("+50") bị lệch trái.
- **Sửa** (`TutorialOverlay.LayoutQuytRow`, gọi trong `ShowResult`):
  - Không có dòng Mở khoá thì hạ dòng Quýt `(130 − 92) / 2 = 19` px, vào giữa ô. Có dòng Mở khoá thì giữ sát đỉnh như cũ.
  - Đo bề rộng chữ thật (`GetPreferredValues`), rồi đặt cụm icon + khoảng 4 + chữ vào giữa hàng.
  - Trường mới `resultQuytIcon` do `TutorialBuilder` gán, nên cũng cần chạy lại menu **Dựng dữ liệu Hướng dẫn** như trên.

**Chưa chạy thử trong Unity.** Đã biên dịch sạch.


---

## Phụ lục 41 — Đăng nhập Google + Facebook thật (Firebase đợt 2) — 25/11/2026

User chốt 4 điểm:
1. Đợt này làm **Google + Facebook**. Apple để sau (99 USD/năm, chỉ cần khi có bản iOS).
2. Google trên Android dùng **Credential Manager** (thư viện Google đang khuyên dùng). Mình tự viết một cầu nối Java nhỏ, không dùng plugin google-signin-unity đã ngừng phát triển.
3. Trên **máy tính** (Editor + bản Windows), cả hai **đăng nhập thật qua trình duyệt**, thử được toàn bộ luồng mà không phải build APK.
4. Facebook trên Android dùng **Facebook SDK for Unity** (gói chính thức của Meta, bản 19.0.1).

### Cách chạy

| Nền tảng | Google | Facebook |
|---|---|---|
| Editor, bản Windows | Mở trình duyệt → chọn tài khoản → trình duyệt trả mã về `http://127.0.0.1:<cổng ngẫu nhiên>/` → game đổi mã lấy vé (PKCE) | Mở trình duyệt → trình duyệt trả vé về `http://localhost:53682/` |
| Android | Bảng chọn tài khoản Google của hệ thống (Credential Manager) | Facebook SDK (app Facebook hoặc trang web) |
| Khác (iOS…) | NotSupported | NotSupported |

Vé lấy được đưa cho Firebase: `GoogleAuthProvider` / `FacebookAuthProvider`.

### File

**Mới:**
- `Scripts/Account/ProviderLogin.cs`: `ProviderToken` (vé + tên + email) và `ProviderLogin.Get(p)` (chọn cách theo nền tảng).
- `Scripts/Account/DesktopOAuth.cs`: luồng trình duyệt cho Google và Facebook.
- `Scripts/Account/AndroidGoogleLogin.cs` + `Plugins/Android/GoogleLoginBridge.java`: Google trên Android. File Java chỉ dùng chữ không dấu, vì javac trên Windows có thể đọc sai bảng mã.
- `Scripts/Account/FacebookSdkLogin.cs`: Facebook trên Android.
- `Editor/CoinpybaraLoginDependencies.xml`: EDM4U kéo `androidx.credentials` 1.3.0 và `googleid` 1.1.1.

**Sửa:**
- `FirebaseAccountService`: `SignIn` / `Link` / `SwitchToTakenAccount` chạy thật với Google, Facebook. `Logout` và `DeleteAccount` thoát luôn Facebook trên điện thoại.
- `SettingsPopup`: liên kết lỗi thì báo "Có lỗi xảy ra, thử lại sau nhé". CHUYỂN lỗi thì báo "Không chuyển được tài khoản, thử lại sau nhé". Trước đây chỉ ghi log. **(Đổi 30/11/2026, lỗi 4.8: bỏ hẳn CHUYỂN. Xem Phụ lục 60.)**

### Việc bạn cần làm (theo thứ tự)

**1. Import Facebook SDK trước khi mở Unity lâu.** Chưa có SDK thì Unity báo lỗi CS0246 `Facebook`, vì `DesktopOAuth` và `FacebookSdkLogin` dùng nó.
- Tải `facebook-unity-sdk-19.0.1.zip` ở github.com/meta/facebook-sdk-for-unity/releases, giải nén, rồi Assets ▸ Import Package ▸ Custom Package.
- Trong hộp Import, **bỏ tích thư mục `ExternalDependencyManager`**. Dự án đã có bản 1.2.190, mới hơn bản 1.2.188 đi kèm SDK.

**2. Firebase console** (project `coinpybara-a7d66`):
- Project settings ▸ app Android `com.ppxstudio.coinpybara` ▸ **Add fingerprint**. Keystore debug trên máy này (`%USERPROFILE%\.android\debug.keystore`) có:
  - SHA-1 `E7:50:D6:31:64:0A:CD:0C:52:B3:2B:34:D6:8B:D7:8B:56:98:E8:33`
  - SHA-256 `53:0B:92:99:0D:38:52:24:96:CF:BF:AE:D5:3A:54:CF:5F:95:FB:03:8F:04:20:81:0C:A9:AB:B0:55:DB:09:7B`
  - Khi có keystore phát hành và lên Google Play: thêm cả SHA-1 của upload key và của khoá App Signing của Play.
- **Tải lại `google-services.json`** rồi chép đè `Assets/google-services.json`. Bản mới có OAuth client. Unity sinh lại `Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`, trong đó phải có dòng `default_web_client_id`. Thiếu dòng này thì Google trên Android báo lỗi `config`.
- Authentication ▸ Sign-in method ▸ **Facebook** ▸ Enable: điền App ID + App Secret (bước 4). Chép **OAuth redirect URI** (`https://coinpybara-a7d66.firebaseapp.com/__/auth/handler`) để dán ở bước 4.
- Authentication ▸ Sign-in method ▸ **Google** ▸ Web SDK configuration ▸ **Safelist client IDs from external projects**: thêm Client ID loại Desktop của bước 3.

**3. Google Cloud console** (cùng project `coinpybara-a7d66`), dùng cho Editor và bản Windows:
- APIs & Services ▸ Credentials ▸ Create credentials ▸ OAuth client ID ▸ Application type **Desktop app** ▸ đặt tên "Coinpybara Desktop".
- **Download JSON** → đổi tên thành `GoogleDesktopOAuth.json` → chép vào `Assets/Resources/`. Game đọc `installed.client_id` và `installed.client_secret`. **(Đổi 30/11/2026, lỗi 4.6: chép vào `Assets/Config/`, không phải `Resources/` — để file không bị đóng vào APK Android. Bản Windows tự chép file vào `<tên>_Data/` lúc build, `Editor/DesktopOAuthBuildCopy.cs`. Xem Phụ lục 60.)**
- Google coi secret của client Desktop là không bí mật được (app cài trên máy ai cũng mở ra xem được), nên để trong repo riêng tư là bình thường.
- Trình duyệt báo "Access blocked / app chưa được xác minh": xem OAuth consent screen. Ở trạng thái Testing thì phải thêm email Google của bạn vào Test users.

**4. Meta for Developers** (developers.facebook.com):
- Create App ▸ use case **Authenticate and request data from users with Facebook Login**.
- Use case ▸ Customize ▸ Permissions: thêm **email** (public_profile có sẵn).
- Facebook Login ▸ Settings:
  - Client OAuth login = Có; Web OAuth login = Có.
  - Valid OAuth Redirect URIs: dán URI của Firebase (bước 2) và `http://localhost:53682/`. Facebook không nhận địa chỉ http thì bỏ dòng này: ở chế độ Development, Facebook tự cho phép localhost.
- App settings ▸ Basic ▸ Add platform ▸ **Android**:
  - Package name `com.ppxstudio.coinpybara`;
  - Class name `com.unity3d.player.UnityPlayerActivity`;
  - Key hash (keystore debug ở trên) `51DWMWQKzQxSsys01ovXi1aY6DM=`.
- Lấy **App ID**, **App Secret** (Basic) và **Client token** (Settings ▸ Advanced).
- App ở chế độ **Development** thì chỉ những người có vai trò trong app (bạn, tester) đăng nhập được. Muốn mọi người đăng nhập được thì chuyển **Live**, mà Live cần URL Chính sách bảo mật và cách xoá dữ liệu. Các URL trong `LegalLinks` hiện vẫn trống.

**5. Unity:**
- Facebook ▸ Edit Settings: App Name, **App Id**, **Client Token**. Phần Android kiểm Package Name và Class Name như trên.
- Assets ▸ External Dependency Manager ▸ Android Resolver ▸ **Force Resolve**. `mainTemplate.gradle` sẽ có thêm `androidx.credentials`, `googleid`, `facebook-*`.
- Build APK.

### Menu cần chạy lại

Không có. Không đổi giao diện dựng bằng builder.

### Thử

| Muốn thử | Làm thế nào |
|---|---|
| Google trong Editor | Scene Loading ▸ Play ▸ nút Google → trình duyệt → chọn tài khoản → trang "Đăng nhập xong!" → quay lại game → màn Đặt tên **điền sẵn tên Google** → BẮT ĐẦU CHƠI. Firebase ▸ Users có dòng provider Google |
| Tài khoản đã có | Cài đặt ▸ Đăng xuất → Google lại bằng tài khoản đó → "Chào mừng trở lại, {Tên}!" → màn hình chính |
| Huỷ trên máy tính | Bấm Google, đóng trình duyệt, quay lại game → sau 3 giây hiện "Đã huỷ đăng nhập bằng Google". Không quay lại thì 3 phút |
| Facebook trong Editor | Như Google. Trình duyệt mở trang Facebook, trả về `localhost:53682` |
| Khách liên kết | Khách ▸ Cài đặt ▸ Tài khoản ▸ ô Google → đăng nhập → pop-up QUÀ LIÊN KẾT |
| Đã có tài khoản khác | Khách liên kết một Google đã là tài khoản Coinpybara → "Đã có tài khoản khác" → CHUYỂN → về Loading → vào tài khoản đó. **(Đổi 30/11/2026, lỗi 4.8: không còn CHUYỂN — hộp một nút "Không liên kết được", báo tài khoản Google / Facebook đã được liên kết với tài khoản khác.)** |
| Không gộp | Tài khoản đã liên kết, liên kết một Google thuộc tài khoản khác → "Không liên kết được" |
| Email trùng | Có tài khoản Email `x@…`, đăng nhập Facebook có cùng email → hộp EMAIL ĐÃ CÓ TÀI KHOẢN |
| Android | Build APK → nút Google hiện bảng chọn tài khoản của hệ thống; nút Facebook mở app hoặc trang Facebook |

### Chỗ tự quyết

- **Tài khoản mới tạo bằng Google/Facebook vẫn qua màn Đặt tên.** Firebase tự chép tên Google/Facebook vào `DisplayName`, nên game xoá tên đó đi. Tên đó chỉ dùng để điền sẵn ô tên. Thoát game ở màn Đặt tên thì lần sau vẫn vào màn Đặt tên, như Email. **(Đổi 30/11/2026, lỗi 4.9: "chưa đặt tên" nay là cờ lưu trên máy theo từng tài khoản, `coinpybara.account.profilePending.<uid>`, không suy từ tên rỗng nữa — xoá tên Google hỏng vẫn vào màn Đặt tên. Xem Phụ lục 60.)**
  - Nhận biết "tài khoản mới" bằng giờ tạo ≈ giờ đăng nhập (lệch dưới 10 giây), vì bản Unity của Firebase không có `IsNewUser`.
  - Không đọc được hai mốc giờ đó thì log lỗi và coi là tài khoản cũ, để không bao giờ xoá tên của tài khoản đã có.
- **Huỷ trên máy tính:** quay lại game mà trình duyệt chưa trả kết quả thì sau 3 giây coi là huỷ. Không quay lại thì sau 3 phút. Trình duyệt trả kết quả ở luồng nền, nên game tạm dừng khi mất focus cũng không bỏ lỡ.
- **Liên kết bị từ chối vì email** (email của Google/Facebook đã thuộc một tài khoản khác) được coi như "đã có tài khoản khác".
- **Quà chào mừng** ghi đúng cách tạo tài khoản (trước đây luôn ghi "Email").
- **CHUYỂN** bỏ lại tài khoản khách ẩn danh trên Firebase, vì Firebase không cho xoá người dùng không đang đăng nhập. Dữ liệu chơi trên máy giữ nguyên, như đăng nhập tài khoản đã có. **(Đổi 30/11/2026, lỗi 4.8: đã bỏ CHUYỂN.)**

### Đã biết, chưa xử lý

- **Lỗi user báo 25/11, chưa sửa:** trong Editor, bấm Google rồi đóng tab trình duyệt mà không đăng nhập, quay lại game thì treo ở "Đang mở Google…", không hiện "Đã huỷ" sau 3 giây. Editor.log không có dòng `[Google]` nào, tức nhánh huỷ khi quay lại game (`Application.focusChanged` trong `DesktopOAuth.Browse`) không chạy. Nghi trong Editor (Simulator view) sự kiện này không báo khi chuyển cửa sổ, chưa kiểm. Đợi đủ 3 phút thì vẫn tự huỷ.
- Khách liên kết **Facebook** mà email Facebook trùng một tài khoản Email → hộp "Đã có tài khoản khác" → bấm CHUYỂN thì Firebase từ chối, game báo "Không chuyển được tài khoản". **(Đổi 30/11/2026, lỗi 4.8: đã bỏ CHUYỂN, hộp chỉ báo không liên kết được.)**
- Mở lại game khi đang dở màn Đặt tên của tài khoản Google: ô tên không điền sẵn (`ResumeSession` không trả tên gợi ý).
- Firebase ghi rõ bản SDK cho máy tính chỉ dùng để phát triển. Đăng nhập trên máy tính để thử, không phải để phát hành.
- Apple: vẫn "sẽ có ở bản sau".

---

## Phụ lục 42 — Giao diện chơi online trên bản giả (HANDOFF_Coinpybara_ChoiOnline_v2) — 27/11/2026

Làm đủ 9 phần của handoff bản 2 (mục 1), chạy trên **bản giả** (chưa có máy chủ). **Chưa chạy thử trong Unity**: code biên dịch sạch bằng Roslyn, builder chưa chạy lần nào.

User chốt thêm 27/11:
1. Làm hết một lượt, xong cho agent soát lỗi.
2. Câu khoá ghép: **"Bạn tạm thời bị khóa ghép trận do từ chối ghép trận"** (mockup ghi "đấu giá", đã sửa).
3. Dòng chat của mình và thẻ của mình ở màn Vào lại: **tên thật** (không phải "Bạn").
4. Mở Hồ sơ **cả từ avatar màn hình chính** (hồ sơ của mình) **và từ bảng người chơi trong ván online**.

### Menu cần chạy (theo thứ tự)

1. **Coinpybara ▸ Dựng giao diện online** (mới) — tạo các prefab trong `Assets/Resources/Online/` và lần đầu tạo `Assets/Data/OnlineFakeConfig.asset`.
2. **Coinpybara ▸ Dựng Phòng chờ** (mới) — scene `Assets/Scenes/Lobby.unity`, tự thêm vào Build Settings.
3. **Coinpybara ▸ Dựng màn hình chính** — avatar + bảng tên trái trên thành nút mở Hồ sơ.

Cần có trước (đã có nếu từng chạy): Dựng sân đấu (mây + mô hình capy), Dựng màn Cửa hàng, Dựng màn Thành tựu, Dựng pop-up Cài đặt, Dựng màn hình chính (ảnh nền + icon). Thiếu ảnh nào thì builder báo lỗi đúng tên file.

### Kiến trúc

- **Dịch vụ** (`Scripts/Online/IRoomService.cs`, đăng ký trong `GameServices`): `Rooms` (phòng chờ), `Matchmaking` (ghép bàn + khoá ghép), `Matches` (ván online đang chơi / dở dang, mạng), `Profiles` (hồ sơ người khác). Bản giả: `LocalRoomService`, `LocalMatchmakingService`, `LocalMatchService`, `LocalProfileService`. Có máy chủ thì thay ở `GameServices`.
- **Khoá ghép trận** `MatchBanRules`: 5 / 10 / 20 / 30 phút, 6 tiếng không vi phạm thì về 5 phút; bản giả lưu PlayerPrefs `coinpybara.online.ban.*`.
- **"Người" của bản giả** (`FakePeople`) là bot giấu kín: tên người, nhân vật ngẫu nhiên, có hồ sơ giả sinh từ id.
- **Chuyển cảnh** (`OnlineSession`): màn hình chính / Phòng chờ → `PendingMatch` → màn **Loading** đã có → Gameplay. `GameManager` thấy `PendingMatch` thì mở ván online: tên + nhân vật từng ghế (`OnlineSeats` thay mô hình, ảnh mặt, capy trên bục), mọi ghế khác do AI đánh.
- **Capy 3D trong ô UI** (`CapyPortrait`, Phòng chờ + Hồ sơ): mỗi ô tạo một cụm capy-trên-mây (`Resources/Online/CapyRig`) đặt thật xa sân khấu, máy quay riêng chụp vào RenderTexture nền trong suốt. Nhờ vậy capy luôn đúng chỗ ở mọi tỉ lệ màn hình. Capy to / nhỏ / lệch thì chỉnh `distance`, `lookY` trên component `CapyPortrait`.

### Từng màn

| Màn | Ở đâu | Ghi chú |
|---|---|---|
| Pop-up CHẾ ĐỘ | prefab `OnlineMenu` (màn hình chính tạo lúc vào) | Nút Chế độ Thường và nút ĐI của nhiệm vụ ván Thường mở pop-up. Mỗi thẻ nhớ số người (PlayerPrefs `coinpybara.mode.*`) |
| Ghép bàn | `OnlineMenu` ▸ `MatchmakingOverlay` | Dùng chung Ghép nhanh và XUẤT PHÁT khi còn ghế trống |
| Phòng chờ | scene `Lobby` mở chồng lên màn hình chính (như màn Nhân vật) | Màn hình chính tắt hẳn bên dưới |
| Nhập mã bạn bè | trong scene `Lobby` | Bàn phím số tự vẽ; trên máy tính gõ phím số, Backspace, Enter cũng được |
| Hồ sơ | prefab `ProfilePopup`, mỗi scene tạo một bản khi cần | Đổi tên dùng lại hộp ĐỔI TÊN của Cài đặt. ĐỔI ĐỒ chỉ có khi xem chính mình ở màn hình chính / Phòng chờ, mở Kho đồ |
| Trong ván | prefab `OnlineMatchHud` (GameManager tạo khi mở ván online) | Chỉ báo mạng gắn vào bảng góc của mình lúc chạy, cách mép phải 32 |
| Vào lại | prefab `ResumeMatch` (màn Loading tạo khi cần) | Chỉ khi rớt mạng / tắt game giữa ván |
| Chơi với máy 2 / 3 / 4 | `MatchLayout` (dùng chung với Hướng dẫn) | 2 người: ghế 0 + ghế trên; 3 người: ghế 0, trái, phải |

### Thử (bản giả)

Cờ thử ở `Assets/Data/OnlineFakeConfig.asset`, sửa được cả lúc đang Play:

| Muốn thử | Làm thế nào |
|---|---|
| Ghép nhanh | Chế độ Thường ▸ TÌM VÁN → người lạ vào giây 3 / 6 / 9 → đếm 15 giây → bấm SẴN SÀNG → VÀO TRẬN THÔI! → Loading → ván N người |
| Mình không bấm | Để hết 15 giây → về thẳng màn hình chính, bị khoá 5 phút. Bấm TÌM VÁN / Lập đội → thông báo khoá + "Mở lại sau: 4:59" |
| Mức khoá | `ban` = Lan1…Lan4 (đè mức khoá), KhongKhoa (bỏ khoá) |
| Người lạ không bấm | `strangerNotReady` → mình bấm, hết giờ → ĐANG GHÉP LẠI… với người mới |
| Người cùng phòng không bấm | `mateNotReady` + `friendsJoin` ≥ 1 → Lập đội, chờ bạn vào, mở thêm ghế, XUẤT PHÁT → hết giờ → màn hình chính + "Bạn cùng phòng từ chối ghép trận." |
| Phòng chờ | Lập đội → bạn giả "Minh Anh" vào ở giây 3 (`friendsJoin`). Bấm vòng −/+ để đóng / mở ghế, + THÊM BOT, Mời ra (có hỏi), Bỏ bot (không hỏi), chat |
| Phòng hết giờ | `roomTimeoutMinutes` = 0,2 → sau 12 giây về màn hình chính + hộp "Phòng đã đóng" |
| Nhập mã | NHẬP MÃ BẠN BÈ → 6 số → VÀO. `joinResult` = NotFound / Full / Started / Kicked để xem câu lỗi. Ok → vào phòng của Minh Anh (3 ghế). Bấm SẴN SÀNG → 3 giây sau chủ phòng giả xuất phát → Loading |
| Chủ phòng rời | `hostLeavesAfterSeconds` = 5 rồi nhập mã → 5 giây sau Minh Anh rời, vương miện sang ghế kế tiếp (Tuấn — mình vào sau nên ngồi cuối), chat có dòng hệ thống. Phòng còn ghế trống nên khi mình SẴN SÀNG, Tuấn xuất phát → màn ghép bàn |
| Mạng chậm | `pingMs` ≥ 150 → chỉ báo vàng |
| Rớt mạng | Trong ván online: **Coinpybara ▸ Giả lập ▸ Mình rớt mạng** / **Người khác rớt mạng** |
| Rời ván | Cài đặt trong ván ▸ RỜI TRẬN → "Rời bàn giữa chừng?" → RỜI VÁN → màn hình chính, phong độ ghi hạng chót |
| Vào lại | Đang ván online thì dừng Play → Play lại từ scene Loading → ĐANG ĐƯA BẠN VỀ BÀN → vào ván. `resumeEnded` = bật → VÁN ĐÃ KHÉP LẠI + VỀ MÀN HÌNH CHÍNH *(Đổi 30/11/2026, Phụ lục 57: không còn công tắc này; ván xong lúc vắng chỉ hiện hộp "Ván đã kết thúc")* |
| Hồ sơ | Chạm avatar / bảng tên ở màn hình chính; chạm capy / bảng tên ở Phòng chờ; chạm bảng người chơi trong ván online |

### Chỗ tự quyết (ghi theo mục 7 của handoff)

1. Mốc khoá giữa 10 và 20 phút giữ như handoff đề xuất. Khoá chặn cả Lập đội; Chơi với máy không bị chặn; huỷ ghép chủ động (HUỶ GHÉP) không tính vi phạm, còn bị đẩy ra giữa lúc ghép (đăng nhập máy khác, bị khoá) thì luôn tính (user chốt 27/11).
2. Bản giả có thêm **bạn giả vào phòng mình** (`friendsJoin`, mặc định 1) — không có thì không thử được "người cùng phòng" và nút Mời ra.
3. Đồng hồ 10 phút của phòng **dừng khi đang ghép bàn**, huỷ ghép về lại phòng thì đếm lại từ đầu.
4. Bị mời ra khỏi phòng (máy chủ thật mới có): về màn hình chính + thông báo nhỏ "Bạn đã bị mời ra khỏi phòng này." (dùng lại câu lỗi của màn Nhập mã).
5. Ván online kể cả ván giả vẫn tính Nhiệm vụ / Thành tựu như ván Thường (cùng là chế độ Thường).
6. **Phong độ 5 ván** lưu mới từ đợt này (`PlayerProfile.RecentRanks`, ván cũ bên trái). Ván Thường offline cũng ghi. Chưa đủ 5 ván thì hiện ít hơn.
7. Bot trong Ghép nhanh giấu kín: chỉ bot chủ phòng tự thêm mới có "(bot)".
8. Hồ sơ người khác: số liệu điền sau ~0,2 giây (giả độ trễ máy chủ); ID của mình là ID tài khoản.
9. Chỉ báo mạng: dưới 150 ms là "tốt".
10. Vương miện: tạm vẽ theo hình trong mockup, chờ ảnh của user.

### Đã biết, chưa xử lý

- Bản giả chưa đồng bộ ván: lúc "mình rớt mạng" ván vẫn để mình tự đánh (chưa có bot đánh hộ thật); vào lại ván là mở ván mới với cùng người, không khôi phục bàn cũ.
- Hạng / thanh lên hạng trong Hồ sơ là chỗ giữ ("Vàng II", 64/100), chờ Xếp hạng.
- Đổi nhân vật ở Kho đồ khi đang trong Phòng chờ: bản giả đổi ngay ghế của mình trên máy này, máy chủ thật sẽ phải báo cho cả phòng.

### Agent soát lỗi (27/11, đọc code, chưa chạy Unity) — đã sửa

1. Chạm bảng người chơi trong ván không mở Hồ sơ: mỗi bảng góc có Canvas lồng riêng mà không có GraphicRaycaster → `OnlineMatchHud` thêm vào. Cùng chỗ, `GetComponent<Button>() ?? …` hỏng trong Editor (null giả của Unity) → kiểm null rõ ràng.
2. Thông báo nhỏ đứng im trên màn hình nếu mở Cửa hàng / Phòng chờ… khi nó đang mờ dần → `FadeToast` tự ẩn khi bật lại.
3. Ghép bàn lần sau vẫn hiện mặt nhân vật cũ của mình sau khi đổi nhân vật; đóng màn lúc avatar đang nảy thì kẹt cỡ → `MatchSeatView` so cả nhân vật, về cỡ thường khi tắt.
4. Phòng hết giờ khi đang mở Kho đồ từ Hồ sơ → phòng đợi Kho đồ đóng rồi mới đóng.
5. Màn hình chính bị đóng giữa lúc ghép (đăng nhập ở máy khác / bị khoá tài khoản → Loading): bản giả vẫn ghép tiếp một "bàn ma" không ai thấy → giờ rời hàng chờ ngay (`IMatchmakingService.Abandon`). **User chốt 27/11: trường hợp này luôn tính một lần từ chối ghép trận** (khoá theo mức), dù đang tìm người hay đang đếm 15 giây — đăng nhập chỗ khác giữa lúc ghép coi như bỏ bàn. Ghép từ phòng thì rời phòng luôn.
6. Đóng pop-up Nhập mã lúc "Đang vào phòng…" → không đóng được cho tới khi có kết quả.
7. Rời scene ván không qua Rời ván / hết ván → ván coi là dở dang (vào lại được lần mở sau), không còn kẹt "đang chơi".
8. Hồ sơ người khác về sau khi đã đổi scene → bỏ qua. Đổi tên ở Hồ sơ → bảng tên ở Phòng chờ đổi theo.
9. Phòng bạn bè giả: mình vào sau cùng nên ngồi cuối; chủ phòng rời thì vương miện sang Tuấn.

### User báo 27/11 — vào game ra trang thử của Facebook — đã sửa

Facebook SDK có scene mẫu `Assets/FacebookSDK/Examples/Mobile/MainMenu.unity` trùng tên màn hình chính. `TutorialBuilder.FindScenePath` tìm theo tên trong cả project nên vớ nhầm, `SceneOrder` xếp nó vào vị trí 1 của Build Settings → `LoadScene("MainMenu")` nạp trang thử của Facebook. Sửa: chỉ tìm scene trong `Assets/Scenes`; `SceneOrder` bỏ mọi scene trong `Assets/FacebookSDK/` khỏi Build Settings. Chạy lại một menu Dựng bất kỳ (vd. Dựng Phòng chờ) để Build Settings đúng lại.

**Chưa chạy thử trong Unity.** C# đã biên dịch sạch bằng Roslyn, có tham chiếu DLL của Facebook SDK 19.0.1, với cả `UNITY_EDITOR` lẫn `UNITY_ANDROID`. File Java chỉ kiểm được khi build APK.

## Phụ lục 43 — Tách lõi luật C# (đợt 1 chơi online) — 28/11/2026

Đợt 1 của phương án online (Firebase Functions + Realtime DB): toàn bộ luật ván đấu chuyển ra một **lõi C# thuần** không dùng UnityEngine, chạy được trên máy chủ và phát lại y hệt từ một hạt giống. **Luật, chữ, nhịp và cách bot chơi giữ nguyên như cũ.** **Chưa chạy thử trong Unity**: code biên dịch sạch bằng Roslyn, lõi đã thử ngoài Unity.

### Menu cần chạy

1. **Coinpybara ▸ Công cụ lẻ ▸ Dọn script cũ ở scene ván đấu** (mới) — gỡ 7 component "Missing Script" còn trên `[GameCore]` của `Gameplay.unity` (chỗ của các manager đã xoá) rồi lưu scene. Chạy một lần sau khi Unity biên dịch xong. Không đụng object hay component nào khác.
2. **Coinpybara ▸ Công cụ lẻ ▸ Áp dụng nhịp độ ván đấu** — chỉ cần nếu muốn đặt lại số giây: đồng hồ đặt giá 18 s giờ nằm trên **GameManager** (trước nằm trên AuctionManager).

### Kiến trúc

- **Lõi luật** `Assets/Scripts/Rules/` (namespace `Coinpybara.Rules`): `MatchEngine` (+ `.Cards`, `.Minigames`) giữ trạng thái ván (`MatchState`), nhận lệnh (`Command`: đặt giá, bỏ cuộc, tung, chọn đối thủ / bảo vật, mua ở Chợ đen), nhả **sự kiện** (`MatchEvents`) và cho biết đang chờ ai làm gì (`Pending`). `Rng` (mulberry32) có hạt giống; `CardCatalog` giữ 35 mẫu / 88 lá; `BotBrain` là logic bot cũ.
- **GameManager** (giữ tên để scene không mất liên kết) giờ là bộ điều phối: phát lại từng sự kiện của lõi lên `MatchFeed.OnEvent`, chờ hoạt ảnh xong (xúc xắc nằm phẳng, thẻ lật, đồng xu), cập nhật bản hiển thị (`PlayerController`), mở bảng hỏi cho người thật / cho bot nghĩ rồi gửi lệnh vào lõi.
- **Đã xoá** 7 manager cũ: TurnManager, AuctionManager, DeckManager, DiceManager, CoinFlipManager, MinigameManager, CardResolver.
- Mọi view nghe `MatchFeed.OnEvent` (thay cho event của từng manager). Chữ tiếng Việt của bảng tin ở `Core/MatchText.cs`, chép nguyên văn từ code cũ.
- **Hướng dẫn**: phần kịch bản của màn (bộ bài, xúc xắc, đồng xu, bảo vật có sẵn, bot bỏ lượt, số bảo vật để thắng) đi vào lõi qua `MatchOptions` lúc mở ván; `TutorialManager` nghe `MatchFeed` để chuyển bước.

### Đã kiểm (ngoài Unity)

3000 ván ngẫu nhiên 2–4 người + 200 ván bộ bài kịch bản: 0 lỗi — không treo, bản hiển thị khớp lõi, xu không âm, phát lại cùng hạt giống ra y hệt, lệnh sai bị từ chối.

### Khác biệt nhỏ so với trước

1. Xáo bài lúc mở ván không còn hiện "Hết bài — xáo lại".
2. Ván bắt đầu phát sự kiện từ frame sau khi mở, để mọi view kịp nghe "VÒNG 1".
3. TabletopUIManager gắn muộn vẫn theo dõi đúng ra tù / đóng băng / hết buff.
4. Rút bài thất bại (cả hai chồng đều rỗng, gần như không thể xảy ra) thì dừng ván và báo lỗi, thay vì lặp.

### Cần chơi thử

- Ván với máy 2 / 3 / 4 người: đấu giá, hết 18 s tự Bỏ cuộc, mọi loại thẻ, minigame, tù, Chợ đen, chọn đối thủ / bảo vật, màn thắng.
- Cả 10 màn Hướng dẫn (bộ bài + xúc xắc kịch bản, bot bỏ lượt, nhắc khi đặt sai giá, Khám phá hoàn tất).
- Ván online bản giả (tên + nhân vật từng ghế, rớt mạng giả).
- Âm thanh, rung, Nhiệm vụ / Thành tựu sau ván.


## Phụ lục 44 — Lõi luật TypeScript cho máy chủ + bộ ván mẫu so khớp với C# (đợt 2 chơi online) — 28/11/2026

Đợt 2 của phương án online. Luật ván đấu giờ có **hai bản giống hệt nhau**:
- bản C# (`Assets/Scripts/Rules/`) cho chơi offline và Hướng dẫn;
- bản TypeScript (`Server/functions/src/rules/`) cho máy chủ online.

Một **bộ ván mẫu** chứng minh hai bản ra cùng kết quả. Chưa đụng tới Firebase, chưa deploy, game trong Unity không đổi gì. Chi tiết và cách chạy ở [Server/README.md](../Server/README.md).

### Có gì mới

| Ở đâu | Là gì |
|---|---|
| `Server/functions/` | Dự án TypeScript dựng khung Firebase Functions. `src/rules/` dịch từng dòng từ 8 file C# (luật, bot, bảng thẻ, máy ngẫu nhiên) |
| `Server/golden/` | Ván mẫu sinh từ bản C#: 240 ván thường + 120 ván kịch bản, khoảng 38.000 bước, 1,5 MB nén |
| `Tools/RulesGolden/` | Công cụ C# ngoài Unity: sinh ván mẫu, tự đánh 3000 ván để kiểm bản C#, in một ván ra để xem. Bộ thử 3000 ván trước nằm ở thư mục tạm, giờ chuyển vào đây |

### Test kiểm những gì

Mỗi ván mẫu, bản TS phải ra đúng như bản C# ở từng bước:
- lõi đang chờ ai làm gì;
- bot quyết định gì;
- lệnh sai bị từ chối với đúng câu báo nào;
- những sự kiện nào sinh ra, với mọi trường;
- trạng thái cuối ván.

Ngoài ra test so riêng máy ngẫu nhiên và bảng thẻ. Bộ ván mẫu có đủ mọi loại sự kiện và mọi mã bảng tin.

Kết quả 28/11: `npm test` qua cả 4 test. Để chắc test không qua cho có, mình cố ý làm sai 11 chỗ khác nhau, mỗi lần một chỗ: luật Mãi là bạn tốt, vòng đấu giá, chia dư Nhà từ thiện, nhịp, chữ, bảng tin, câu từ chối, bot đặt giá, bot chọn mục tiêu, máy ngẫu nhiên, số lá trong bộ. Lần nào test cũng báo lệch, chỉ đúng ván và đúng bước.

### Quy tắc từ nay: sửa luật thì sửa cả hai bản

1. Sửa C#, rồi sửa đúng chỗ đó bên TS.
2. Chạy `powershell -ExecutionPolicy Bypass -File Tools\RulesGolden\run.ps1 golden` để sinh lại ván mẫu.
3. `cd Server/functions` rồi `npm test`: phải qua hết.
4. Commit cả C#, TS và `Server/golden/`.

### Ghi chú

- **Node.js** v26.13.1 cài dạng zip ở `%LOCALAPPDATA%\Programs\node-v26.13.1-win-x64`, đã thêm vào PATH người dùng. Lý do: bản cài MSI qua winget đứng chờ quyền admin mãi không chạy tiếp. Cửa sổ terminal mở trước lúc cài phải mở lại mới thấy `node`.
- Trong JSON, trường `type` của sự kiện `MinigameStarted` (loại minigame) ghi thành `minigameType`, vì trùng khoá `type` dùng để ghi tên sự kiện. Đợt 4, lúc Unity đọc sự kiện từ máy chủ, phải đổi lại tên này.
- Trong luật có một nhánh **không bao giờ chạy**: `MiniAllJailed` (cả bàn ở tù khi có minigame). Người mở minigame luôn đang không ở tù, vì án tù chỉ có hiệu lực từ đầu vòng sau. Đây không phải lỗi, mình để nguyên.


## Phụ lục 45 — Máy chủ online trên Cloudflare (đợt 3) — 28/11/2026

**Đổi chỗ chạy máy chủ.** Nâng Firebase lên gói Blaze đòi trả trước 800k, nên user chốt chuyển sang **Cloudflare Workers + Durable Objects, gói Free**: không thu phí, không gắn thẻ, vượt hạn mức ngày thì bị từ chối chứ không bị tính tiền. Đăng nhập vẫn là Firebase Auth (gói Spark miễn phí). Tài khoản Cloudflare đã tạo: gói Workers Free, không thẻ, xác thực 2 lớp, tên miền con `coinpybara.workers.dev`.

**Đã code xong và chạy thử trên máy (`wrangler dev`). Chưa deploy, Unity chưa nối (đợt 4).** Chi tiết: [Server/README.md](../Server/README.md).

### Có gì

- `Server/functions` đổi thành `Server/worker`; bỏ khung Firebase Functions.
- **Phòng chờ:** mã 6 số, 2–4 ghế, thêm / bỏ bot, mời ra (không vào lại được), chat, chủ phòng rời thì vương miện chuyển, 10 phút chưa xuất phát thì đóng. XUẤT PHÁT: còn ghế trống thì cả phòng sang ghép bàn, đủ ghế thì vào ván luôn.
- **Ghép nhanh:**
  - tìm người thật **30 s**, chưa đủ thì bot giấu kín vào;
  - đủ người thì xác nhận 15 s;
  - không bấm Sẵn sàng thì bị khoá 5 / 10 / 20 / 30 phút;
  - đi theo nhóm từ phòng thì cả nhóm ngồi cùng bàn.
- **Ván đấu:**
  - máy chủ chạy lõi luật TS, tự hẹn giờ: đặt giá 18 s, tung 5 s, Chợ đen 12 s, **chọn đối thủ / bảo vật 15 s** (mới, offline không giới hạn);
  - ghế bot, rớt mạng hay đã rời ván thì BotBrain đánh;
  - nối lại thì nhận toàn bộ sự kiện để tua;
  - rời ván thì xếp chót. *(Đổi 30/11/2026, Phụ lục 57: hạng theo kết quả thật như bục thắng, "đã rời" chỉ là cờ.)*
- **Bắt đầu ván:** ván mới **chờ mọi người vào bàn tối đa 15 s** (họ còn đang qua màn Loading), ai chưa vào kịp thì bot đánh hộ.
- **Vào lại:** `/v1/me` cho biết ván đang chơi; `/v1/matches/{id}/resume` cho màn Vào lại (bảo vật, xu, hạng).
- **Kiểm vé đăng nhập Firebase** ngay trên Cloudflare (JWT RS256, khoá công khai của Google).

### Đã kiểm

- `npm test`: 34 test.
  - Ván mẫu khớp C#.
  - Vé đăng nhập: vé giả, vé hết hạn, vé sai chữ ký, vé bị sửa đều bị từ chối.
  - Khoá ghép.
  - Ván: tự chơi tới hết, hết giờ làm hộ, rớt mạng, vào lại, rời ván, lưu rồi dựng lại giữa ván ra y hệt, chờ vào bàn.
  - Ghép bàn: bot sau 30 s, khoá, nhóm phòng, ghép lại, huỷ.
  - Phòng chờ.
- `npm run e2e` trên máy chủ chạy thật ở máy: cả 4 kịch bản qua.
  - Phòng → ván → chơi → rớt mạng → vào lại đủ sự kiện → rời ván.
  - Ghép nhanh: bot vào đúng sau 30,0 s.
  - Không bấm Sẵn sàng: khoá đúng 5 phút.
- `node e2e/full-match.mjs`: một ván (người rời ngay, bot đánh cả hai ghế) chạy tới hết trên Durable Object sau 13 phút thật. Hẹn giờ, lưu và dựng lại chạy suốt cả ván; người rời xếp chót.

### Cần biết

- Máy chủ **ước** thời gian hoạt ảnh theo nhịp chờ của `GameManager` (`Server/worker/src/game/pacing.ts`). Unity đổi nhịp (rút bài, xúc xắc, đồng xu…) thì sửa ở đó cho khớp. Đợt 4 chạy thật sẽ chỉnh lại số nếu thấy lệch.
- Ván online **không có tạm dừng**. Mất kết nối giữa lượt thì lượt đó bot làm hộ. *(Đổi 30/11/2026, Phụ lục 56: có mạng lại trước khi bot quyết thì người đó giành lại lượt.)*
- Phòng chờ: đang ở màn ghép bàn mà tắt kết nối phòng thì vẫn giữ chỗ. Ghép không thành, về lại phòng, ai đã thoát hẳn thì coi như rời phòng.
- Chưa làm: hồ sơ người khác lấy từ máy chủ, thưởng cho ván online (đợt riêng sau).

## Phụ lục 46 — Bốc thẻ chọn lượt + Loading chờ cả bàn — 29/11/2026

Làm theo `Docs/HANDOFF_Coinpybara_BocTheChonLuot.md` (mockup `Docs/boc-the-mockup/`), kèm yêu cầu thêm của user: màn Loading trước ván online chờ những người khác load xong. **Chưa chạy thử trong Unity.**

### User đã chốt

- Bốc thẻ có ở **ván online và Chơi với máy**. Màn Hướng dẫn không bốc, bạn vẫn đi trước.
- **Bỏ** thông báo "{tên} đi lượt đầu tiên!" (màn B06). Pop-up đóng là vào ván luôn.
- Thanh thời gian đổi sang đỏ khi còn **≤ 2 giây** (mockup ghi 3).
- Mặt lưng thẻ: **lưng bạn đang diện** ở Cửa hàng; chưa diện bộ nào thì dùng `BACK_Normal`.
- Bấm thẻ: **chờ máy chủ xác nhận** rồi thẻ mới nhô lên. Bản giả xác nhận ngay.
- Rớt mạng rồi vào lại giữa lúc bốc: còn giờ thì thấy lại pop-up, đã lật thì vào thẳng ván.
- Bot chọn thẻ ở thời điểm ngẫu nhiên **0,5–2,5 s**. *(Đổi 30/11/2026, Phụ lục 57: ván online đếm sau khoảng đệm 1,5 s.)*
- **Loading trước ván online:** load xong thì thanh dừng ở **80%**, không ghi thêm chữ gì. Cả bàn load xong thì chạy nốt lên 100%. Quá **60 s** mà còn người chưa xong thì vào luôn, kệ người đó. Bản giả: người khác coi như xong ngay.
- **Chơi với máy** cũng đi qua màn Loading, thanh chạy thẳng lên 100%.

### Đã làm

- **Thứ tự lượt:** người bốc số 1 đi đầu, sau đó theo vòng bàn (thứ tự ghế như cũ), mọi vòng đều vậy.
  - Lõi luật C# và TS **không đổi**: chỉ xoay danh sách ghế, ví dụ `[0,1,2,3]`, người số 1 ngồi ghế 2 → `[2,3,0,1]`. Bộ ván mẫu vẫn khớp.
  - Luật "người đầu tiên theo thứ tự lượt đủ bảo vật thì thắng" cũng tính từ người đi trước.
- **Unity** (`GameManager`):
  - Bàn, bảng tên và người chơi hiện như cũ, rồi mới mở pop-up.
  - Bốc xong mới tạo lõi luật với thứ tự đã xoay.
  - Danh sách người chơi vẫn xếp theo số ghế, nên bảng tên các góc không đổi chỗ.
  - Tên và nhân vật ván online giờ ghép theo id ghế, không theo vị trí trong danh sách.
- **Pop-up** `TurnDrawPopup` (prefab `Resources/Online/TurnDrawPopup`), theo đúng số liệu mục 3–4 của handoff:
  - Lớp tối; tiêu đề; thanh 5 s.
  - Thẻ 250×416: có người chọn thì nhô lên 14, viền cam (mình) hoặc xanh (người khác); ô tên hiện avatar + tên thật.
  - Lật: cả bàn chọn xong hoặc hết giờ thì lật tất cả cùng lúc, 0,6 s, hơi nảy.
  - Kết quả: thẻ số 1 sáng vàng + ĐI TRƯỚC, các thẻ khác mờ.
  - Đóng: giữ 1 s, rồi đóng 0,55 s.
  - Tên của mình trên **ô tên / bảng tên** là **tên tài khoản** (user chốt 29/11): ô tên trong pop-up, bảng góc ghế 0 cả ván với máy lẫn Hướng dẫn (trước ghi "Capy Cam"), tên trong bảng tin. **Giữ chung chung "Bạn"** ở chat màn hình chính và lời thoại Hướng dẫn. Câu màn 1 bỏ tên: "Đây là capybara của bạn. Chạm vào mặt sân là nó chạy tới đó." Câu đã sửa cả trong Level_01.asset, không cần dựng lại dữ liệu Hướng dẫn.
- **Loading:** `IMatchService.ReportLoaded` báo "mình load xong", gọi lại khi cả bàn xong. Bản giả trả lời ngay.
- **Máy chủ** (`Server/worker`):
  - Chờ load 60 s (thay cho "chờ kết nối 15 s"), rồi tới giai đoạn bốc thẻ.
  - Chia số theo hạt giống ván. Xử bấm trùng: ai tới trước được.
  - Bot chọn lúc 0,5–2,5 s; hết giờ thì chọn hộ.
  - Số chỉ gửi lúc lật. Lưu và dựng lại được giữa lúc bốc.
  - Thêm tin `loaded`, `pick`, `draw`, `drawPick`, `drawReveal` vào `protocol.ts`. Chi tiết ở `Server/README.md`.

### Bạn cần làm

1. Chạy **Coinpybara ▸ Dựng pop-up Bốc thẻ** (menu mới, nằm trong nhóm ván đấu). Menu này chỉ dựng prefab pop-up.
2. Chơi thử:
   - Chơi với máy 2, 3 và 4 người: qua màn Loading, rồi bốc thẻ.
     - Chọn sớm thì lật ngay khi bot chọn xong.
     - Để hết giờ thì máy chọn hộ.
     - Xem người số 1 có đi lượt đầu không, và các lượt sau có theo vòng bàn không.
   - Ván online bản giả: qua Ghép nhanh và qua Phòng chờ.
   - Màn Hướng dẫn: không có bốc thẻ, bạn đi trước như cũ.

### Cần biết

- Mấy chỗ agent tự quyết, chưa hỏi bạn:
  - Pop-up nằm trên HUD ván online, dưới Hồ sơ.
  - Ở máy chủ, người thật đang rớt mạng lúc bốc thì đến hết giờ mới được chọn hộ (handoff mục 5.2).
  - Ở máy chủ, người chưa load xong mà bấm Rời ván thì không chờ người đó nữa.
- Kiểm đã chạy:
  - Biên dịch toàn bộ C# sạch.
  - Thử 300 ván bốc thẻ trên máy (C#) qua hết. Số trên thẻ C# và TS giống hệt nhau.
  - `npm test`: 39/39.
  - `npm run e2e` trên `wrangler dev`: 4 kịch bản qua, gồm chờ load, bấm trùng thẻ, lật, bot giấu kín tự chọn.
- Chưa deploy máy chủ. Chưa commit.

## Phụ lục 47 — Lồng giam: kéo về góc, chống chụp hụt, tròn hơn, hết chìm — 29/11/2026

### User đã chốt

- Giữ kiểu lồng cũ, chỉ cho **tròn hơn**, và **bỏ nắp kín**: chỉ còn vành tròn trên cùng nối đầu các song, đỡ che bàn chơi.
- Khi bị giam, capy **bị lôi trượt lùi** (giữ hướng đang đứng) về **góc sân của mình**, tức điểm xuất phát lúc đầu ván. Tới nơi thì lồng **rơi như cũ** (rơi 0,4 s, nảy, bụi).
- Không được để người chơi kịp đi chỗ khác làm lồng chụp hụt.
- Lỗi user báo: lồng thỉnh thoảng chìm dưới bàn, mất chân lồng.

### Đã làm (`JailCageView`, `CapyMover`)

- **Chống chụp hụt:**
  - Khoá ngay lúc trạng thái chuyển sang ở tù, không chờ hoạt ảnh trước chạy xong.
  - `CapyMover.Locked`: đang bị giam thì mọi lệnh "đi tới" đều bị bỏ qua, ai gọi cũng vậy. TapToMove và CapyWander cũng bị tắt.
  - Lồng đứng cố định ở góc, không bám theo capy. Mỗi khung hình, capy bị ghim đúng tâm lồng.
  - Chỉ mở khoá sau khi lồng đã nhấc lên hẳn. Bị giam lại ngay sau khi vừa ra thì vẫn giữ khoá.
- **Hết chìm:**
  - Nguyên nhân: đáy lồng từng đặt theo khung bao của mọi hình vẽ trên capy, gồm cả hạt lấp lánh của mây (bay ở toạ độ thế giới, để lại vệt) và mây đang nhấp nhô.
  - Sửa: đáy lồng đặt đúng mặt sân, dò bằng tia chiếu xuống `ArenaFloor`. Cỡ lồng chỉ đo theo mô hình capy và mây.
- **Tròn hơn:**
  - 16 song (trước 10).
  - Vành trên và vành dưới là ống tròn liền 48 đoạn, thay cho các khối hộp ghép.
  - Không còn nắp. Muốn nắp kín lại thì bật ô `closedTop` của JailCageView trên `[GameFX]`.
- **Ra tù:** lồng nhấc lên, capy nhảy mừng rồi đứng ở góc, đi lại bình thường.
- **Máy chủ:** `pacing.ts` cộng 1,22 s cho đợt có người vào tù và 0,5 s khi ra tù. Lồng của nhiều người chạy song song nên mỗi đợt chỉ tính một lần.

### Bạn cần làm

Không cần chạy menu nào. Góc giam lấy theo tên các điểm `Spawn_Bottom`, `Spawn_Left`, `Spawn_Top`, `Spawn_Right` có sẵn trong scene (do Dựng sân đấu tạo).

## Phụ lục 48 — Bù tối lớp phủ, hạ lồng, chữ lượt của mình — 29/11/2026

### Bù tối cho lớp phủ (user chốt: bù cho mọi lớp phủ trong builder)

- **Vì sao:** mockup (CSS) trộn màu theo sRGB, còn dự án dùng không gian màu **Linear**. Cùng một độ đục, lớp phủ tối trong game trông nhạt hơn hẳn mockup. Đo thật trên ảnh chụp: lớp phủ navy 0,64 của pop-up Bốc thẻ chỉ làm tối như khoảng 0,38.
- **Cách bù:** hàm mới `UIKit.DarkOverlay` đổi độ đục mockup `a` thành `1 − (1 − a)^2,2`, ví dụ 0,55 → 0,83, 0,64 → 0,89, 0,72 → 0,94.
  - Áp trong hai hàm dựng lớp phủ chung, `GameplaySkin.Dim` và `UIKit.FullDim`, cùng ba chỗ tự gán màu: vùng sáng Hướng dẫn (`CanvasBuilder.BuildHoleMask`), nền phóng to ở Kho đồ, lớp phủ trên nền màn Đăng nhập.
  - Chỉ áp cho lớp phủ **tối và trong suốt**. Ảnh nền, lớp phủ sáng và lớp chặn chạm trong suốt hẳn giữ nguyên.
- **Bạn cần chạy lại** các menu sau theo thứ tự, để prefab và scene nhận độ đục mới:
  1. Dựng Canvas UI (mở scene Gameplay trước)
  2. Dựng hộp báo
  3. Dựng pop-up Cài đặt
  4. Dựng màn Loading + Đăng nhập
  5. Dựng giao diện online
  6. Dựng Phòng chờ
  7. Dựng màn hình chính
  8. Dựng màn Cửa hàng
  9. Dựng màn Kho đồ
  10. Dựng pop-up Bốc thẻ
  11. Dựng dữ liệu Hướng dẫn
- Đã chạy thử đủ 11 menu trên bản sao dự án (29/11): không lỗi; độ đục sau khi dựng: hộp báo, Cài đặt, online, pop-up màn hình chính 0,55 → 0,83; Bốc thẻ 0,64 → 0,89; lớp tối ván đấu 0,72 → 0,94; vùng sáng Hướng dẫn 0,66 → 0,91; Đăng nhập 0,30 → 0,54; Cửa hàng 0,72–0,88 → 0,94–0,99.

### Lồng giam thấp hơn

- Hệ số chiều cao 1,12 → **0,9**, trường đổi tên thành `heightFactor`, nên scene dùng giá trị mới mà không cần dựng lại.
- Khung bao của capy có xương (skinned) rộng hơn hình thật, nên với hệ số cũ đỉnh lồng cao khoảng 1,4 lần capy. Giờ đỉnh lồng chỉ cao hơn đầu capy một chút.

### Chữ lượt của mình

- Thanh đặt giá: **"ĐẾN LƯỢT BẠN"**, không kèm tên trong ngoặc.
- Nhật ký / bảng tin: lượt của mình ghi **"[LƯỢT] Tới lượt bạn rút bài."**; lượt người khác vẫn ghi tên họ.

## Phụ lục 49 — Luật chạy trên máy chủ, đợt 1: ván một người trên máy chủ — 29/11/2026

Theo `Docs/HANDOFF_Coinpybara_LuatChayMayChu.md`. **Chỉ phía máy chủ** cùng một menu xuất kịch bản trong Unity. Unity chưa nối vào (đợt 2), chưa deploy.

### Đánh giá khả thi (đo thật)

- **Kết luận: làm được, có điều kiện.**
- Đo 400 ván mỗi cỡ bàn trên lõi luật TS:
  - người chơi gửi trung bình khoảng 50 lệnh mỗi ván, tối đa khoảng 150;
  - bot chạy một mạch tốn tối đa 2,5 ms CPU, phát lại cả ván tối đa 0,9 ms, đều xa mức 10 ms.
- Gói Free (trang Cloudflare cập nhật 13–25/11/2026): chỗ thắt là **100.000 dòng ghi bộ nhớ mỗi ngày**.
  - Ván một người chịu được khoảng 1.800 ván/ngày.
  - Ván online 4 người khoảng 240 ván/ngày, trước khi tối ưu phần ghi hẹn giờ.

### User đã chốt

1. Kịch bản Hướng dẫn: **A**. Unity xuất phần luật của 10 màn ra JSON trong Server, máy khách chỉ gửi số màn. **Lưu một màn là tự xuất.**
2. Ván một người bỏ dở: **không vào lại, xoá sau 1 giờ**. Rớt mạng ngắn thì nối lại đánh tiếp. Không tính khoá ghép.
3. **Bỏ hẳn** các bản giả online (làm ở đợt dọn dẹp).
4. **Giữ ván mẫu**, do bản TS sinh ra (làm ở đợt dọn dẹp).
5. Chơi thử trong Editor: **menu chọn máy chủ, mặc định bản thật** (làm ở đợt 2).

### Đã làm

- **`POST /v1/solo`:** mở Chơi với máy (2–4 người) hoặc Hướng dẫn (màn 1–10), rồi nối WebSocket như ván online, cùng giao thức.
- **Ván một người (`MatchHost` chế độ `solo`):**
  - Bot quyết ngay, chạy một mạch tới lượt người chơi, không dùng hẹn giờ.
  - Không có hạn chót ở máy chủ: Unity giữ đồng hồ, hết giờ thì gửi lệnh có đánh dấu hết giờ.
  - Chơi với máy vẫn bốc thẻ: bot chọn ngay, lật khi mình chọn. Hướng dẫn không bốc thẻ, mình đi trước.
  - Không chờ load. Rớt mạng thì ván đứng chờ.
  - 1 giờ không có lệnh nào thì xoá. Rời ván thì xoá ngay. Ván xong giữ 10 phút.
- **Kịch bản Hướng dẫn:**
  - Menu mới **Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ** ghi `Server/worker/src/game/tutorialLevels.json`, theo đúng quy tắc của `TutorialManager.Begin`.
  - Lưu một Level_xx.asset thì tự xuất lại.
  - Bot đặt giá theo kịch bản viết lại bằng TS (`tutorial.ts`), chép từ `TryGetScriptedBotBid`.
- **Phiên bản luật (`version.ts`):** ván dở mang phiên bản luật cũ thì máy chủ báo `outdated` rồi xoá, không cố phát lại. Áp cho cả ván online.
- **Giảm ghi:**
  - Hẹn giờ chỉ ghi khi đổi (áp cho mọi Durable Object).
  - Ván một người rớt mạng thì không ghi gì.
  - Ping gửi chuỗi trần `ping` thì Cloudflare tự trả `pong`, không đánh thức ván.

### Đã kiểm

- `npm test`: **48/48**, trong đó 8 test mới:
  - Chơi với máy 2/3/4 người: 24 ván tới hết, không hẹn giờ nào ngoài lịch kiểm bỏ dở.
  - Đủ 10 màn Hướng dẫn tới đích, không lệnh nào bị từ chối: mình đi trước, bot dắt tay không rút bài.
  - Bot đặt giá theo kịch bản.
  - Lưu rồi dựng lại giữa ván ra y hệt.
  - Bỏ dở / Rời ván / ván xong bị xoá đúng lúc.
  - Phiên bản luật.
- `npm run e2e` trên `wrangler dev`: **5 kịch bản qua**. Kịch bản mới:
  - mở Chơi với máy, bot chọn thẻ ngay, lật thẻ;
  - tự đánh tới hết ván, gửi được Bỏ cuộc hết giờ;
  - không ghi "ván đang chơi", ping tự trả lời, Rời ván thì ván bị xoá;
  - Hướng dẫn màn 2 tới hết.

### Bạn cần biết

- Unity chưa dùng tới phần này. Ván với máy và Hướng dẫn vẫn chạy bằng luật C# cho tới đợt 3.
- Menu xuất kịch bản có hiệu lực ngay khi Unity biên dịch xong. Lưu một màn là JSON trong `Server/` đổi theo, nhớ commit cùng.
- **Sửa luật từ giờ:** tăng `RULES_VERSION` trong `Server/worker/src/game/version.ts` trước khi deploy.

## Phụ lục 50 — Luật chạy trên máy chủ, đợt 2: Unity nối máy chủ (ván online thật) — 29/11/2026

Ván online giờ chạy thật trên máy chủ Cloudflare. Unity chỉ gửi lệnh của mình (đặt giá, tung, mua, chọn) và phát lại những gì máy chủ gửi về. Chơi với máy và Hướng dẫn **vẫn chạy luật C# trên máy** — chuyển ở đợt 3.

### Đã làm

- **Lớp mạng (`Assets/Scripts/Net/`):** gọi HTTP kèm vé đăng nhập, WebSocket tự nối lại (1 → 2 → 4 … 10 s), ping bằng chuỗi trần `ping`. Thêm gói **Newtonsoft JSON** (`com.unity.nuget.newtonsoft-json`) để đọc sự kiện theo loại.
- **Đổi số ghế:** máy chủ đánh số theo vòng bàn, Unity luôn để mình ở ghế dưới. Mọi số ghế được đổi ngay lúc đọc tin, phần còn lại của game không phải biết.
- **Dịch vụ thật thay bản giả:** Phòng chờ, Ghép bàn (kèm khoá ghép lấy từ máy chủ), Ván đấu, Hồ sơ. Các file bản giả (`Local*Service`, `OnlineFakeConfig`) còn nằm đó, chờ đợt dọn dẹp xoá.
- **Vé đăng nhập:** tài khoản Firebase gửi vé thật. Máy chủ trên máy nhận vé chạy thử `dev:<ID>`, không cần Firebase.
- **Menu Coinpybara ▸ Máy chủ ▸ Thật / Trên máy (npm run dev):** mặc định Thật. Bản build luôn dùng máy chủ thật.
- **Vòng chạy ván máy chủ (`GameManager`):**
  - Tới lượt mình: mở bảng hỏi như cũ, đồng hồ đếm theo **hạn chót của máy chủ**. Hết giờ thì máy này không gửi gì, máy chủ tự Bỏ cuộc / tung / bỏ qua hộ.
  - Lượt người khác hoặc bot: bảng ở chế độ chờ (không có nút), viền đếm giờ chạy tới khi sự kiện của họ về.
  - Máy chủ đã làm hộ mình trong lúc bảng còn mở (ví dụ hết 15 s chọn đối thủ): bảng tự đóng.
  - Máy chủ từ chối lệnh: hỏi lại.
- **Bốc thẻ chọn lượt** theo máy chủ; màn Loading báo "đã load xong" và đứng ở 80% chờ cả bàn như thiết kế.
- **Rớt mạng ngắn:** nối lại, nhận đủ sự kiện, phát nốt phần còn thiếu.
- **Mở lại game giữa ván:** máy chủ gửi kèm "ảnh chụp hiện trạng" (xu, bảo vật, tù, vòng, lượt, chồng bài, đấu giá đang dở). Unity bày bàn theo ảnh rồi chơi tiếp, không tua lại cả ván. Giống trọng tài chụp ảnh bàn cờ: người vào sau nhìn ảnh là xếp được quân y như cũ.
- **Ván không còn trên máy chủ** (máy chủ vừa cập nhật / ván đã xoá): hộp **VÁN ĐÃ KẾT THÚC**, nút về màn hình chính.
- **Hồ sơ đối thủ:** chỉ tên + nhân vật thật. Số liệu, hạng, phong độ, thành tựu hiện "—", không bịa số.

### Đã kiểm

- Biên dịch toàn bộ C# bằng Roslyn: **0 lỗi**.
- `npm test`: **49/49**, thêm test ảnh chụp hiện trạng khớp chuỗi sự kiện ở nhiều lúc giữa ván (12 ván).
- `npm run e2e` trên `wrangler dev`: **tất cả qua**.
- **Chưa chạy Unity.**

### Bạn cần làm để chơi thử

1. Mở Unity, chờ nó tải gói Newtonsoft (lần đầu).
2. Máy chủ thật **chưa deploy** → chọn **Coinpybara ▸ Máy chủ ▸ Trên máy (npm run dev)**.
3. Mở terminal ở `Server/worker`, chạy `npm run dev` (file `.dev.vars` có `DEV_AUTH=1`). Để nguyên cửa sổ đó.
4. Bấm Play → Chơi online → **Ghép nhanh 2 người**. Chờ 30 s là có bot giấu kín vào ghế trống, bấm Sẵn sàng, vào ván.
5. Phòng chờ với 2 người thật: một bên là Editor, một bên là bản build Windows mở với `-serverUrl http://127.0.0.1:8787`.

### Bạn cần biết

- Menu **Giả lập** mạng của bản giả không còn tác dụng với ván thật. Muốn thử rớt mạng thì tắt / bật Wi-Fi hoặc tắt cửa sổ `npm run dev` một lúc.
- Bảng chọn đối thủ / chọn bảo vật chưa có đồng hồ 15 s hiện trên màn hình (máy chủ vẫn tự chọn hộ khi hết giờ).

## Phụ lục 51 — Luật chạy trên máy chủ, đợt 3: Chơi với máy + Hướng dẫn qua máy chủ — 29/11/2026

Từ giờ **mọi ván** (online, Chơi với máy, 10 màn Hướng dẫn) đều do máy chủ chạy luật. Luật C# trong `Assets/Scripts/Rules/` không còn ván nào dùng tới; xoá ở đợt dọn dẹp.

### Đã làm

- **Máy chủ — "chỗ bot quyết định" (asks):** ván một người bot quyết ngay, nên sự kiện của bot tới dồn một cục. Mỗi lần bot quyết, máy chủ ghi lại: quyết ở sự kiện số mấy, đang chờ gì, đã gửi lệnh gì. Gửi kèm tin `ev` và `state`. Dựng lại ván từ bản lưu thì tự tính lại, không tốn thêm chỗ lưu.
- **Máy chủ — `start`:** xu, bảo vật, trạng thái từng ghế lúc mở ván, gửi kèm `state`. Màn Hướng dẫn có xu và bảo vật sẵn từ đầu nên cần cái này.
- **Unity — Chơi với máy:** `GameManager.StartSoloMatch` gọi `POST /v1/solo`, nối ván như online. Bốc thẻ: bot chọn lần lượt 0,5–2,5 s như cũ.
- **Unity — Hướng dẫn:** `TutorialManager.Begin` chỉ gửi số màn. Lời thoại, bước dắt tay, chốt chờ, đồng hồ đứng yên, phần thưởng vẫn chạy ở máy như trước.
- **Nhịp bot (Unity tự diễn):** trước sự kiện đầu tiên của mỗi lần bot quyết định:
  - đặt giá: đồng hồ bot chạy, nghĩ 3–5 s;
  - tung xúc xắc / đồng xu: bảng "Lượt tung của …";
  - Chợ đen: bảng chào mua, bot mua hay bỏ đúng như lệnh bot đã gửi;
  - chọn đối thủ / bảo vật: không dừng (giống ván trên máy).
- **Đồng hồ ván một người chạy ở máy:** hết 18 s đặt giá thì máy gửi Bỏ cuộc hết giờ; hết giờ tung thì tự tung; hết giờ Chợ đen thì bỏ qua.
- **Rời ván / Thử lại / Màn tiếp / về màn hình chính:** máy báo Rời ván, máy chủ xoá ván ngay.
- **Không mở được ván** → hộp **CHƯA VÀO ĐƯỢC VÁN**, nói rõ lý do, có nút THỬ LẠI và VỀ MÀN HÌNH CHÍNH:
  - máy chủ trên máy chưa chạy → nhắc chạy `npm run dev`;
  - máy chủ chưa có màn đó → nhắc chạy menu Xuất kịch bản Hướng dẫn;
  - mất mạng / chưa đăng nhập → nói đúng như vậy.

### Đã kiểm

- Biên dịch toàn bộ C#: **0 lỗi**.
- `npm test`: **50/50**. Test mới: các lần bot quyết định đúng ghế bot, đúng thứ tự, gửi dần khớp với gửi cả cục, dựng lại ván ra y hệt; `start` đúng số xu đầu màn.
- `npm run e2e`: **tất cả qua**.
- **Chưa chạy Unity.**

### Bạn cần biết

- **Bấm Play cái gì cũng cần máy chủ**, kể cả Hướng dẫn và Chơi với máy. Máy chủ thật chưa deploy nên trong lúc này: menu **Coinpybara ▸ Máy chủ ▸ Trên máy (npm run dev)**, và mở sẵn `npm run dev` ở `Server/worker`.
- Sửa một màn Hướng dẫn: lưu asset là JSON tự xuất lại. Máy chủ trên máy cần chạy lại `npm run dev` mới đọc bản mới (nếu nó không tự nạp lại).
- Nên chạy thử theo thứ tự: Chơi với máy 2 / 3 / 4 người → màn Hướng dẫn 1 → các màn còn lại.

---

## Phụ lục 52 — Luật chạy trên máy chủ, đợt 4: dọn dẹp — 29/11/2026

Luật giờ chỉ còn **một bản**: TypeScript trên máy chủ (`Server/worker/src/rules/`). Unity không còn lõi luật, chỉ gửi lệnh và phát sự kiện máy chủ gửi về.

### Đã xoá

- **Luật C#:** `MatchEngine` (+ `.Cards`, `.Minigames`), `BotBrain`, `MatchState`, `Rng` trong `Assets/Scripts/Rules/`.
- **Đường chạy ván trên máy trong `GameManager`:** mở ván bằng lõi C#, bot nghĩ bằng `BotBrain`, bốc thẻ tự chạy (`LocalTurnDraw`). `MatchOptions`, `GameManager.Engine` và `TutorialManager.TryGetScriptedBotBid` (bot theo kịch bản, đã có ở máy chủ) cũng bỏ.
- **Bản giả online:** `LocalRoomService`, `LocalMatchmakingService`, `LocalMatchService`, `LocalProfileService`, `FakePeople`, `OnlineFakeConfig` (+ asset trong `Assets/Data` và `Assets/Resources`), hai mục **Giả lập ▸ Mình rớt mạng / Người khác rớt mạng (ván online)**. Menu **Dựng giao diện online** không tạo file cờ thử nữa.
- **Công cụ C# `Tools/RulesGolden/`.**

Còn giữ trong `Assets/Scripts/Rules/`, chỉ để đọc tin nhắn: `MatchEvents.cs` (sự kiện), `MatchIO.cs` (lệnh, chỗ chờ), `CardCatalog.cs` (đọc bảng thẻ). Bản giả **tài khoản / hộp thư / góp ý** (`LocalAccountService`, `LocalMailService`…) vẫn giữ: chúng không thuộc phần online.

### Bảng thẻ: một bản (bạn chọn 29/11/2026)

- Bản gốc nằm ở máy chủ: `Server/worker/src/rules/cardCatalog.ts`.
- Máy chủ xuất ra `Assets/Resources/Rules/CardCatalog.json`. Unity đọc file này để hiện tên, mô tả, giá, loại thẻ (bảng tin, Kho đồ, Nhiệm vụ, màn Hướng dẫn).
- Sửa thẻ: sửa bản TS rồi chạy `npm run catalog` trong `Server/worker`. Quên thì `npm test` báo lỗi.

### Ván mẫu: do bản TS tự sinh

- Công cụ sinh ván mẫu chuyển sang TS: `Server/worker/tools/golden.ts`.
  - `npm run golden`: sinh lại bộ ván mẫu.
  - `npm run sim -- 3000`: tự đánh 3000 ván để kiểm lõi.
  - `npm run dump -- random 12`: in một ván ra xem.
- Lần sinh đầu bằng bản TS ra **y hệt** bộ ván mẫu bản C# đã sinh (360 ván, khác 0).
- `npm test` vẫn so lõi với bộ ván mẫu. Lệch mà không cố ý đổi luật = vừa vô tình đổi luật.
- Cố ý đổi luật (như Xung khắc / Cộng hưởng) thì sinh lại. Các bước ở `Server/README.md`, mục "Sửa luật thì làm gì".

### Đã kiểm

- Biên dịch toàn bộ C#: **0 lỗi**.
- `npm test`: **50/50**. `npm run e2e`: **tất cả qua**. `npm run sim -- 3000`: **0 lỗi**.
- Bộ test tự chơi sau khi dọn (build Windows + máy chủ trên máy, ảnh ở `C:\Unity\Coinpybara_ChupManHinh\test_29-11_15-24_dondep` và `…\test_29-11_16-00_dondep_HD10`):
  - 10 màn Hướng dẫn: đều xong. Màn 10 chạy riêng tới hết (643 s).
  - Chơi với máy 2 / 3 / 4 người, và Chơi với máy đi từ màn hình chính qua Loading: đều chơi hết ván, có màn thắng, thứ tự lượt đúng.
  - Ván online 4 người: Ghép nhanh → bot giấu kín → xác nhận → Loading → bốc thẻ → chơi hết ván (18 phút).
  - **0 lỗi.** Ván nào chơi tới hết cũng có xu, bảo vật, tù trên bàn khớp ảnh chụp của máy chủ.
  - Màn 2, 3 báo "máy đã phát 46/47 sự kiện": đúng thiết kế. Xong màn thì Hướng dẫn giữ ván đứng yên sau bảng kết quả.

### Sửa lỗi bốc thẻ Chơi với máy (bạn duyệt 29/11/2026)

- **Lỗi (có từ đợt 3, bộ test tìm ra):** máy chủ cho bot chọn thẻ ngay lúc mở, còn máy mình diễn chậm cảnh bot chọn. Thẻ bot đã lấy vẫn hiện như còn trống. Bấm trúng thì máy chủ từ chối, phải chờ hết 5 s máy mới chọn hộ.
- **Sửa:** bot ở Chơi với máy chọn **thật** như ván online.
  - Máy chủ hẹn giờ cho từng bot chọn ở 0,5–2,5 s. Hết 5 s máy chủ chọn hộ người chưa chọn. Hẹn giờ chỉ có trong lúc bốc thẻ.
  - Unity bỏ phần diễn chậm và phần tự chọn hộ: lượt chọn nào cũng hiện đúng lúc máy chủ báo (`ServerTurnDraw`).
  - Thẻ trông còn trống là trống thật, ai bấm trước được trước.
- **Đã kiểm:**
  - `npm test` 51/51, có thêm test bốc thẻ: bấm ngay thẻ nào cũng được, bot chọn đúng giờ hẹn, hết giờ thì máy chủ chọn hộ rồi lật.
  - `npm run e2e` qua.
  - Bộ test tự chơi bốc thẻ ở Chơi với máy 2 / 3 / 4 người, đi qua Loading, online: cả 5 lần đều OK, kể cả bấm ngay lúc 0,3 s.

### Bạn cần biết

- Mở Unity lần đầu sau đợt này: Unity tự xoá các asset bản giả đã gỡ và nạp `CardCatalog.json`. **Không cần chạy lại menu dựng nào.**
- Muốn thử rớt mạng thì tắt / bật Wi-Fi, hoặc tắt cửa sổ `npm run dev` một lúc. Các mục Giả lập đăng nhập vẫn còn (đã xoá 02/12/2026, Phụ lục 68).

---

## Phụ lục 53 — Máy chủ thật lên Cloudflare — 29/11/2026

Máy chủ đã chạy thật tại **https://coinpybara.coinpybara.workers.dev**: gói Workers Free, không gắn thẻ. Bản build (APK, Windows) và Editor ở chế độ **Máy chủ ▸ Thật** giờ chơi được mọi ván, không cần mở `npm run dev`.

### Đã kiểm trên máy chủ thật

- `GET /v1/health` trả `ok`.
- Không có vé, hoặc vé chạy thử `dev:…`, đều bị từ chối (401). Máy chủ thật chỉ nhận vé Firebase.
- Trọn đường đi với vé Firebase thật (tài khoản khách tạo để thử, thử xong đã xoá):
  - mở ván Chơi với máy 3 người, nối WebSocket, ping được trả lời;
  - bốc thẻ: mình chọn lúc 1,07 s, hai bot chọn thật lúc 1,09 s và 2,47 s, rồi lật;
  - ván chạy tới hết; rời ván.
- **Chưa thử trên máy chủ thật:** ván online (Phòng chờ, Ghép nhanh) và màn Hướng dẫn. Hai phần này đã chạy tốt trên máy chủ trên máy, cùng một mã nguồn.

### Bạn cần biết

- **Sửa gì ở máy chủ phải deploy lại** thì người chơi mới thấy: luật, bảng thẻ, màn Hướng dẫn (lưu `Level_xx` xong). Lệnh: `cd Server/worker`, rồi `npm run deploy`. Máy này đã đăng nhập Cloudflare sẵn.
- Đổi luật làm khác kết quả thì tăng `RULES_VERSION` trước khi deploy. Ván đang dở lúc deploy sẽ kết thúc với câu "Ván đã kết thúc do máy chủ vừa cập nhật."
- Chơi thử trong Editor:
  - **Máy chủ ▸ Thật** (mặc định): không cần làm gì thêm.
  - **Máy chủ ▸ Trên máy**: dùng khi đang sửa máy chủ mà chưa muốn deploy.
- Xem nhật ký máy chủ: trang Cloudflare ▸ Workers ▸ coinpybara ▸ Logs.

## Phụ lục 54 — Ván đứng khi mạng lag + âm "Tới lượt bạn" phát 2 lần — 29/11/2026

### Đã kiểm

- **Máy chủ thật chạy đúng màn Hướng dẫn 2.** Script Node chơi theo kịch bản bằng tài khoản khách tạm (đã xoá), nghỉ 20 s và 70 s trước hai lần tung: mọi lệnh được trả lời trong 0,12–0,8 s, hết màn đúng, nhật ký Cloudflare không có lỗi.
- **Trên BlueStacks màn 2 qua bình thường 2 lần** (nhật ký qua adb). User nhận định lần bị đứng trước đó là lúc mạng lag.

### Nguyên nhân (suy ra, chưa bắt tận mắt)

Mạng lag có thể làm kết nối WebSocket "chết" mà không báo: máy vẫn tưởng còn nối, lệnh Tung gửi đi không tới, sự kiện không về. Ping cứ 4 s vẫn gửi nhưng trước đây không ai kiểm có pong về không ⇒ game chờ mãi, không báo gì.

### Đã sửa

- `Net/ServerSocket.cs`: quá **10 s** (`StallSeconds`) không có pong → tự đóng kết nối và báo như rớt mạng. Ván (MatchSession) tự nối lại; máy chủ gửi lại toàn bộ ván ('state') nên bảng hỏi đang chờ (Tung, Đặt giá…) hiện lại để bấm. Phòng chờ / Ghép bàn cũng nhận ra rớt mạng như trước giờ.
- `Net/MatchSession.cs` `Submit`: đang rớt mạng thì ghi nhật ký `[Ván] Mất kết nối — lệnh … chưa gửi được` (trước đây bỏ im lặng).
- Ván một người (Hướng dẫn, Chơi với máy): rớt mạng thì viên giữa trên hiện **"Đang kết nối lại…"**, nối được thì tắt (user chốt). Dùng lại prefab `OnlineMatchHud` (`SpawnSolo`, chỉ dùng viên chữ; không chỉ báo mạng, không hộp Rời ván). `OnlineMatchHud.Instance` giờ đặt ở Start và chỉ cho ván online.
- `TutorialManager`: bấm BẮT ĐẦU **trước khi** máy chủ trả ván (máy chậm, BlueStacks) thì code so "chưa có người chơi" với "chưa ai tới lượt" — bằng nhau — nên phát bù âm "Tới lượt bạn", rồi lượt thật bắt đầu phát lần nữa. Giờ chỉ phát bù khi đã có người chơi và đúng lượt mình.

### Chưa làm / còn treo

- Chưa chạy trong Unity / APK mới (đã biên dịch kiểm: 0 lỗi). Không cần chạy lại menu dựng nào.
- Thanh thời gian bị trừ trong lúc bảng BẮT ĐẦU còn mở: khác gốc (đồng hồ đặt giá chạy trước khi bảng giới thiệu đóng) — chưa sửa.

### Bổ sung: màn Hướng dẫn mở ván ở màn Loading (user chốt 29/11/2026)

Lỗi: bấm MÀN TIẾP thì game nạp thẳng sân đấu rồi mới hỏi máy chủ mở ván; mạng chậm thì sân hiện 4 bảng mặc định (0 xu, mặt trống) một lúc, trông như treo (vẫn di chuyển capy được).

Đã sửa:
- **MÀN TIẾP, THỬ LẠI** (`TutorialManager.LoadLevel`) và **chọn màn ở danh sách** (`MainMenuController.PlayTutorial`) giờ đi qua màn Loading. Lần đầu vào Hướng dẫn (tài khoản chưa xong màn 1–3, sau đăng nhập) vốn đã qua Loading.
- Màn Loading mở sẵn ván trên máy chủ (`SoloMatch.PrepareTutorial`) song song với nạp scene; thanh dừng ở **80%** tới khi máy chủ trả ván (tin 'state' đầu tiên). Quá **20 s** (`tutorialWaitSeconds`) thì vẫn vào sân, sân chờ tiếp và báo lỗi như cũ nếu mở hỏng.
- GameManager nhận ván mở sẵn qua `SoloMatch.OpenOrTake`; không có thì mở mới như trước.
- Ván Hướng dẫn không còn đoán số người trước: danh sách người lấy từ tin 'state' (`MatchSession.AdoptSeats`).
- **Chơi với máy không mở sẵn**: ván có bốc thẻ 5 s chạy giờ ngay lúc mở, mở sớm thì mất giờ chọn thẻ.

Không cần chạy lại menu dựng nào.

### Bổ sung: thanh kéo đặt giá + chạm lá bài xuyên qua (29/11/2026)

- **Thanh kéo đặt giá** (`TabletopUIManager`): trước đây đoạn khoá (xám, có ổ khoá) chạy từ 0 tới giá hiện tại theo Figma YourBid, nên khi đã có người đặt giá thì giữa đoạn khoá và núm có một khúc cam 1 xu kéo ngược vào không được, còn khi chưa ai đặt thì núm sát đoạn khoá — lúc thế này lúc thế kia. User chốt: thanh tính từ **1 xu** (không ai đặt được 0 xu) tới số xu đang có; đoạn khoá chạy tới **mức tối thiểu được đặt**, núm luôn sát cuối đoạn khoá; mức tối thiểu là 1 xu thì **ẩn hẳn** đoạn khoá và ổ khoá. Chữ "+N xu" / "Giá sàn" và nút "Đặt N xu" giữ nguyên.
- **Chạm lá bài xuyên qua** (`CardZoomView.IsPointerOverCard`): trên điện thoại / BlueStacks, chạm vùng tối của Hướng dẫn hoặc bấm nút Đặt giá / Bỏ cuộc đè lên lá bài vẫn mở thẻ phóng to, che kín thanh đấu giá → phải bấm thêm để đóng mới bấm được nút ("Bỏ cuộc bấm vài lần mới ăn"). Do hỏi "đang trên giao diện?" theo con trỏ chuột chứ không theo ngón tay. Giờ hỏi theo ngón đang chạm như `TapToMove`. Editor dùng chuột nên trước giờ không gặp.

### Bổ sung: âm "Tới lượt bạn" theo bảng đặt giá (user chốt 29/11/2026)

- Trước: âm `turn_you` phát lúc bắt đầu **lượt rút bài** của mình (`MatchAudio`, sự kiện TurnStarted), có cờ chặn lúc bảng BẮT ĐẦU của Hướng dẫn còn mở + phát bù khi bấm BẮT ĐẦU.
- Giờ: phát **mỗi lần bảng đặt giá của mình hiện ra** (mỗi lượt trả giá của mình, kể cả khi không đủ xu chỉ còn nút Bỏ cuộc) — `TabletopUIManager.UpdateAuctionUI` gọi `MatchAudio.YourBidTurn()`, một lần cho mỗi lượt. Lượt rút bài không còn âm này.
- Bỏ cờ chặn / phát bù ở `TutorialManager` (không còn cần: bảng đặt giá không thể hiện khi bảng BẮT ĐẦU còn mở, vì ván đứng chờ từ lúc bắt đầu lượt). Lỗi "phát 2 lần" ở trên vì thế cũng hết gốc.

### Bổ sung: bot rút bài trong màn Hướng dẫn 1–3 (user chốt 29/11/2026)

Trước: ba màn dắt tay bật "Skip Bot Turns" — bot ngồi yên, không rút bài. Giờ tắt cho cả ba (`TutorialBuilder.Guided`), bộ bài kịch bản có lá cho lượt bot:

- **Màn 1:** không đổi gì khác (màn xong ở bước chạm phóng to lá đầu, chưa tới lượt bot).
- **Màn 2** (0 xu, +2/vòng, **chỉ một vòng** — user bỏ vòng 2): bộ bài Đi làm → **Mầm non (lượt bot)**; xúc xắc 3. Cả hai bỏ Đi làm; bot rút Mầm non, đặt 1 xu, bạn đặt 2 xu giành lấy (bài học "trả cao hơn"), tung ra 3 → xong màn. Bảng tin giới thiệu ngay sau lúc đặt 2 xu.
- **Màn 3** (mỗi bên 0 xu sẵn): bộ bài Tiểu học → **Tiểu học (lượt bot)** → Mầm non; xúc xắc 2, 5, 3, 6, 2. Bạn mua Tiểu học 2 xu, tung 2 và 5; bot rút Tiểu học, bạn hết xu chỉ còn Bỏ cuộc, bot mua 2 xu và tung 3, 6 (thoại: bot cũng đi săn bảo vật); vòng 2 bạn mua Mầm non, tung trùng số 2.
- Đã mô phỏng cả ba màn bằng lõi máy chủ: diễn biến đúng kịch bản.
- Máy chủ: `RULES_VERSION` 1 → 2 (đổi kịch bản Hướng dẫn = đổi kết quả).

**Để áp dụng:** Unity ▸ **Coinpybara ▸ Công cụ lẻ ▸ Đặt lại dữ liệu Hướng dẫn về mặc định** (ghi đè 10 màn — màn 4–10 đã soát khớp mặc định, không mất gì; menu tự xuất `tutorialLevels.json` cho máy chủ) → `npm test` → deploy máy chủ.
- **Đã deploy 29/11/2026** (bản `b90a9e00`, RULES_VERSION 2, kiểm thử 51/51). Chạy thử màn 2 trên máy chủ thật: bỏ Đi làm → bot rút Mầm non, đặt 1 → mình đặt 2 → bot bỏ → tung 3 → hết màn, đúng kịch bản.

### Bổ sung: sửa sau buổi review Hướng dẫn 1–3 (29/11/2026)

- **Màn 2**, bước "{bot} cũng chỉ có 2 xu nên sẽ bỏ cuộc theo…": khoanh **ô xu của bot**. Thêm đối tượng khoanh mới `TutorialTarget.BotCoins` (đặt cuối enum — asset màn lưu số thứ tự).
- **Bong bóng đè lên chính khung đang khoanh** (màn 1, Nhật ký ván đấu cao gần hết màn hình): `TutorialOverlay.PlaceBubble` trước chỉ đặt trên/dưới đối tượng; giờ trên lẫn dưới đều không đủ chỗ thì đặt **sang bên** rộng hơn, giữa theo chiều dọc đối tượng.
- **Nút cài đặt (bánh răng) lòi lên trên bong bóng**: bánh răng (Canvas 600) trước nằm trên lớp phủ Hướng dẫn (500). User chốt: **cả nền tối lẫn bong bóng** nằm trên bánh răng → lớp phủ Hướng dẫn nâng lên **640** (TutorialBuilder.BuildOverlayPrefab), popup / kết quả vẫn 650. Hệ quả: bước có nền tối thì bánh răng bị phủ, không bấm được; bước chờ không phủ tối thì vẫn bấm được. (Cách gắn Canvas lồng cho riêng bong bóng lúc chạy đã thử, không ăn vì bong bóng đang ẩn lúc gắn — bỏ.)
- **Màn 3**, bước "…xem {bot} tung xúc xắc…": bong bóng **nằm dưới** (ngay trên bảng "Lượt tung của …"), không che khay bảo vật của bot và cảnh ném. Thêm tuỳ chọn theo bước `TutorialStep.bubbleAtBottom`.
- **Để áp dụng:** chạy lại **Coinpybara ▸ Công cụ lẻ ▸ Đặt lại dữ liệu Hướng dẫn về mặc định** (ghi lại 3 màn đầu). Không đổi gì phía máy chủ — không cần deploy.
- **Dòng mẫu "Chào mừng đến với Coinpybara! Đây là Bảng tin đấu giá nha!"** (màn 1, bước khoanh Bảng tin): vẫn hiện ở Bảng tin như cũ, nhưng trong **Nhật ký ván đấu được chèn lên dòng đầu** thay vì cuối — trước đây nó nằm sau "[VÒNG 1]…" và "[LƯỢT] Tới lượt bạn rút bài." trông như lạc chỗ. `ChatLogView.Log(message, atTop)`, `TabletopUIManager.ShowAnnouncement(message, logAtTop)`; mọi `TutorialStep.announcement` đều đi đường này. Không cần chạy menu.

### Bổ sung: cụm Hướng dẫn / online (29/11/2026)

- **Đồng hồ Hướng dẫn chạy dưới bảng BẮT ĐẦU:** `GameManager.DecideServer` và `BotThinks` chờ `TutorialManager.WaitWhilePopupOpen()` trước khi mở bảng hỏi / chạy đồng hồ (chỉ chờ popup, không chờ bước Tiếp — màn 1 cần bảng đặt giá + đồng hồ đang hiện để khoanh). Chưa tìm ra vì sao ván tới được chỗ hỏi khi popup còn mở; đây là chặn thẳng.
- **"<tên> mất kết nối…" không tự ẩn:** viên giữa trên hiện **3 giây** rồi ẩn; nối lại thì "<tên> đã vào lại" 3 giây (chỉ khi trước đó đã báo rớt). `OnlineMatchHud.otherPillSeconds`.
- **Lập đội chậm:**
  - Làm ấm: vào màn hình chính là gọi nhẹ `GET /v1/health` (`ServerHttp.WarmUp`) — lấy sẵn vé, bắt tay, đánh thức máy chủ.
  - Gộp 2 cuộc gọi: máy chủ thêm WebSocket **`/v1/rooms/new`** (tạo phòng + vào luôn, mã phòng trong tin 'room'); `NetRoomService.Create` dùng đường này. `POST /v1/rooms` giữ cho app cũ. **Đã deploy** (bản `d143c823`). Đo trên máy chủ thật (đã làm ấm): cũ 0,87–1,13 s → mới **0,56–0,71 s**.

### Bổ sung: chat Thế giới + bày lại bàn khi quay lại game (29/11/2026)

**Chat Thế giới ở màn hình chính** (user chốt): ai đang mở màn hình chính đều thấy và gõ được (đang trong ván thì không); vào là nhận **20 tin** gần nhất; mỗi người **1 tin / 3 giây**, tối đa **100 ký tự**; từ cấm đổi thành `***` (áp cả chat Phòng chờ); thanh "Thế giới" giữa trên hiện tin mới nhất "Tên: nội dung".
- Máy chủ: Durable Object mới `ChatDO` (tên "world", migration `v2`), WebSocket `/v1/chat`; logic `src/game/worldChat.ts`, lọc `src/game/chatFilter.ts` (**danh sách từ cấm sửa ở đầu file** rồi `npm test` + deploy). Kiểm thử 55/55; thử trên máy chủ tại máy với 2–3 người giả: đúng.
- Unity: `Net/NetWorldChat.cs` (tự nối lại), `Menu/MenuChatView.cs` viết lại (gõ nhanh quá thì giữ chữ trong ô, báo "Gửi chậm lại chút nhé."). Hộp chat trái dưới vẫn là khung nhỏ không cuộn.

**Bày lại bàn** (ván online — user chốt): rời game ≥ **3 s** rồi quay lại, hoặc sự kiện kế tiếp đã về quá **10 s** mà chưa phát được, hoặc nối lại máy chủ mà có việc bị lỡ → **tua nhanh ×30**, tắt tiếng, dưới **lớp mờ + vòng xoay, chặn bấm, không chữ**; phát kịp thì trả nhịp thường (tối đa 20 s). Đi đúng đường phát thường nên bàn, xu, bảo vật, Nhật ký đều khớp máy chủ (Nhật ký vẫn ghi đủ việc đã lỡ). `GameManager` (BeginResync / EndResync), `MatchSession.eventArrivedAt`, `OnlineMatchHud.SetResyncing` (dựng lúc chạy từ hộp "Đang kết nối lại…", không cần dựng lại prefab). Ván một người không áp dụng.
- **Tua quá lâu → dựng lại bàn** (user chốt): trước khi tua, game ước thời gian tua (nhịp hoạt ảnh như `pacing.ts`, tốc độ tua thật ~×20 vì Unity giới hạn mỗi khung hình ~0,33 s). Ước **> 10 s** thì không tua mà **dựng lại bàn từ ảnh chụp máy chủ**: `MatchRebuild` giữ lớp mờ + vòng xoay qua lúc nạp lại scene ván (Canvas 890, dưới hộp báo lỗi 900), `NetMatchService.Reopen` mở phiên mới trước rồi mới đóng phiên cũ (người khác không thấy "mất kết nối"), scene mới vào theo đường "vào lại ván" (bày bàn theo ảnh chụp). Lỡ quá nhiều thì Nhật ký không có các việc đã lỡ. An toàn: ván không còn → gỡ lớp mờ; quá 20 s → gỡ.
- **Lọc từ cấm:** mỗi chữ của từ bị chặn thành một dấu `*`, dấu cách giữ nguyên ("dit me" → `*** **`).
- **Chốt lại (user, 29/11/2026): BỎ TUA, chỉ dựng lại bàn** — cách ít rủi ro trước, test không ổn thì sửa sau. Dựng lại khi: rời game ≥ 3 s rồi quay lại mà có việc chưa phát; hoặc đang chơi mà trễ máy chủ > 10 s (hoạt ảnh tồn > 10 s, hoặc sự kiện kế tiếp chờ > 10 s chưa phát). Trễ ít thì để tự bắt kịp (máy chủ còn chờ người nghĩ). Các mục "tua nhanh ×30" ở trên KHÔNG còn.
- **Chat Thế giới đã deploy 29/11/2026** (bản `5448fb28`, kiểm thử 55/55). Thử trên máy chủ thật với 2 khách tạm (đã xoá): tin tới cả hai, "dit me" → `*** **`, gửi nhanh bị chặn. Lịch sử kênh còn 1 tin thử của "ThuA" — trôi đi khi đủ 20 tin mới.

## Phụ lục 55 — Nhóm Giao diện — 30/11/2026

User chốt từng điểm rồi sửa một lượt (chưa chạy Unity; đã biên dịch kiểm tra):

- **Màn hình chính:** avatar trái trên = mặt capy đang diện (`MainMenuController.avatarImage`, đổi theo màn Nhân vật). Thêm **viên Ngọc** ngay trái viên Quýt, cùng kiểu, có **nút +** — chỉ bấm + mới mở Cửa hàng ở trang Nạp Ngọc (`ShopScene.Open(..., topUp: true)`); Cửa hàng còn khoá thì ẩn +. Hai viên tiền hẹp lại 236 (chữ số tự co), thanh chat Thế giới hẹp lại 500 và dời trái (x 560) để đủ chỗ.
- **Icon Ngọc lệch** (pop-up Nhiệm vụ, màn Thành tựu): icon 44 gọn trong ô ở (8, 7) như hộp thư — trước chờm ra (−4, −6) cỡ 62. Cửa hàng, hộp thư không đổi.
- **Hồ sơ:** bỏ bậc giả "Vàng II"; chưa có Xếp hạng thì ghi "Chưa xếp hạng", ẩn thanh tiến độ và dòng "Lên …".
- **Tên dài:** `UI/NameFit` — cắt riêng phần TÊN thành "…" (giữ cỡ chữ, giữ chữ quanh tên): "Trả cao nhất: …", "Đang chờ: … đang suy nghĩ...", "Lượt tung của …", bảng góc, Chợ đen, bục thắng, kết quả xúc xắc, Phòng chờ, ghép bàn, Vào lại.
- **Chỉ báo ping đè thanh đặt giá + pop-up Cài đặt:** gốc là gắn chỉ báo vào bảng góc QUÁ SỚM (Editor.log "Không thấy bảng góc của ghế 0") → nằm lại lớp HUD 620. Giờ chờ `PlayersReady` rồi mới gắn (cả nút mở Hồ sơ trên bảng góc).
- **Nút Lập đội xám nhầm:** cả thẻ vẫn bấm được, nhưng phần xám khi bấm là nút "MỞ PHÒNG" (trước là nền cả thẻ).
- **Bảng tin tắt sau 5 s** lúc Hướng dẫn khoanh Bảng tin: bước đang khoanh Bảng tin thì các dòng đứng yên, bấm Tiếp xong mới tắt dần.
- **Capy cưỡi mây xoay được:** `MenuCapySpin` bỏ tự quay về (buông ra trôi chút rồi đứng yên); ô capy ở Hồ sơ / Phòng chờ (`CapyPortrait`) kéo ngang để xoay.
- **Bục thắng:** ván 2–3 người máy quay dời cho cụm bục nằm giữa; capy trên bục **cưỡi mây** (Dựng màn thắng thêm Cloud + Rider, đổi nhân vật chỉ thay model dưới Rider); kéo ngang trên màn thắng xoay capy gần ngón tay nhất (chạm không kéo vẫn về màn hình chính). Chưa sửa "texture bục bẩn" — cần ảnh.

**Cần chạy lại menu:** ~~Coinpybara ▸ **Dựng màn hình chính** (viên Ngọc, avatar, thanh chat, pop-up Nhiệm vụ), **Dựng màn Thành tựu**, **Dựng giao diện online** (nút Lập đội), **Dựng màn thắng** (mây dưới capy)~~ — đã chạy xong ở commit e36919d và 814d664 (30/11): scene MainMenu, Achievements, Gameplay, các prefab Online đã dựng lại. `MenuAvatarClip84.png` (commit 8e5a79e) là file thừa, không scene nào dùng.
- **Sửa thêm 30/11 (user xem ảnh):** viên **Ngọc sang BÊN PHẢI** viên Quýt; **nút + luôn hiện** (trước tự ẩn khi Cửa hàng còn khoá — làm thiếu); icon, số, nút + canh **giữa theo chiều dọc** viên tiền (trước canh mép trên nên icon lệch xuống). Hồ sơ: ô hạng dùng **khiên Đồng** (bậc thấp nhất) thay khiên Vàng. Cần chạy lại Dựng màn hình chính + Dựng giao diện online.
- **Sửa thêm 30/11:** capy ở ô Hồ sơ / Phòng chờ chưa xoay được — `CapyPortrait` nhờ `MenuCapySpin` mà cụm CapyRig đã bỏ collider (MenuCapySpin bắt buộc collider) nên gắn không được; giờ `CapyPortrait` tự xoay (kéo ngang, buông ra trôi chút rồi đứng yên). **Avatar màn hình chính cắt góc theo khung:** phần nhìn thấy của Frame_Panel trong ô 112 chỉ ~89×89 bo ~16 mà ảnh mặt đặt 96×96 → thêm lớp cắt `AvatarClip` 84×84 bo 14 (Mask). Cần chạy lại Dựng màn hình chính.
- **Sửa lại 30/11 (user báo làm ẩu 2 lần):**
  - **Viên Quýt / Ngọc lệch:** gốc thật là ảnh viên tiền xuất nguyên khung 300×64 (Simple + giữ tỉ lệ); ép rộng 236 thì Unity co cả viên còn ~50 cao, icon 54 lòi ra. Giờ hai viên **đúng cỡ gốc 300×64** (Quýt x 960, Ngọc x 1274), icon/số/nút + canh giữa.
  - **Thanh chat Thế giới** cũng ảnh nguyên khung 560×60 → hẹp 376 bằng cách **kéo giãn đoạn giữa theo chiều ngang** (viền cắt 30 trái/phải đúng tại 2 đầu bo, giữ chiều cao 60): `UIKit.LoadWholeSprite(path, who, border)`.
  - **Avatar cắt góc:** đo lại Frame_Panel — bộ dựng đã cắt lề trong suốt 25 (ảnh còn 206), lòng khung 174 px bo ~31 → trong ô 112: lớp cắt **95×95 bo 17** (lần trước 84 bo 14 tính theo ảnh 256 nên thụt vào trong).
  - **Lập đội:** chỉ nút **MỞ PHÒNG** bấm được và xám khi bấm; bấm nền thẻ không làm gì (trước cả thẻ là nút).
- **Khiên Hồ sơ (sửa lại 30/11):** user muốn chỉ VIỀN khiên — dùng `Rank_Dong_Ghost.png` (viền trắng, mặt trong alpha ~18%, không sao) tô `#6E86A6` (màu chữ "HẠNG MÙA NÀY") cho thấy trên nền kem. Chạy lại Dựng giao diện online.
- **Hàng trên màn hình chính (chốt lại 30/11, theo khung 1920):** thanh chat Thế giới **đúng giữa màn hình** (tâm 960, rộng 444: 738–1182); Quýt và Ngọc **bằng nhau rộng 210** (1198–1408, 1422–1632) — ảnh viên tiền thu đoạn giữa theo chiều ngang (viền 32 trái/phải, giữ cao 64); Cài đặt 1646, Thư 1714, wifi + pin 1782 (cách nhau 10, trước 30). Icon và nút + đồng tâm với 2 đầu bo (icon x 5, nút + cách mép phải 11).
- **Chỉ báo ping trong ván (chốt lại 30/11):** gắn ngoài bảng góc (x 414–570) thì đè mép trái thanh đặt giá lúc tới lượt mình (x 510–1410). Giờ nằm **trong** bảng góc của mình, bên phải viên số xu, ngang hàng viên xu, thu còn cao 38 (`OnlineMatchHud.netInset` 12, `netHeight` 38). Viên xu rất dài (≥ 3 chữ số) có thể chạm chỉ báo. Không cần chạy lại menu.
- **Nền chỉ báo ping (30/11):** chép đúng nền viên số xu bên cạnh (ảnh viên thuốc `#14203E` 42%, kiểu, khung), bù độ bo góc theo tỉ lệ thu nhỏ — trước là nền viền trắng có bóng, trông lạc quẻ trong bảng góc. Không cần chạy menu.
- **Mở Cài đặt giữa màn Hướng dẫn (30/11):** lớp Hướng dẫn (640) nằm trên pop-up Cài đặt trong ván (610) nên che mất Cài đặt. Giờ mở Cài đặt thì lớp Hướng dẫn ẩn hẳn (CanvasGroup alpha 0, không chặn bấm) → Cài đặt trên cùng; Hướng dẫn tạm dừng (`TutorialManager.IsHolding` gồm `InGameMenu.IsSettingsOpen`) và mọi đồng hồ đứng yên (`TutorialManager.ClocksPaused`: đặt giá, mời tung, Chợ đen). Đóng Cài đặt thì chạy tiếp đúng chỗ. Không cần chạy menu.
- **Vào lại ván online dở từ Loading lại mở Màn 1 Hướng dẫn (30/11):** `GameManager.Start` hỏi Hướng dẫn trước ván online; `TutorialManager.TryBeginPendingLevel` lấy "Màn thử" (`testLevel`) khi `LaunchedFromMenu` = false — cờ này chỉ bật ở màn hình chính, mà đường vào lại ván (Loading → sân đấu) không qua đó. Sửa: ván online đang chờ xét TRƯỚC Hướng dẫn; Loading bật `LaunchedFromMenu` mỗi lần chuyển scene ("Màn thử" chỉ còn khi bấm Play thẳng scene Gameplay trong Editor). Lỗi có cả trên bản build. Đường dựng lại bàn (MatchRebuild) cũng hưởng thứ tự mới.
- **Bỏ hẳn "Màn thử" Hướng dẫn (user chốt 30/11):** xoá ô `TutorialManager.testLevel` và cờ `TutorialManager.LaunchedFromMenu` (chỉ dùng cho Màn thử) cùng mọi chỗ bật cờ (MainMenuController, LoadingScreenController). Sân đấu chỉ mở Hướng dẫn khi có màn đang chờ thật (`PendingLevelIndex`). Bấm Play thẳng scene Gameplay mà không có gì chờ → ván Chơi với máy (`playerCount`), như nhánh cuối của `GameManager.Start`.
- **Chỉ báo ping hiện vài frame ở chỗ cũ lúc vào ván (30/11):** prefab dựng chỉ báo ở (494, 886) nền cũ và bật sẵn; gắn vào bảng góc chỉ sau `PlayersReady`. Giờ ẩn từ `Awake`, gắn xong mới bật. Lỗi phía Unity, không liên quan máy chủ / deploy.
- **Vào sân vài frame chưa có tên / mặt người chơi (30/11):** (1) Vào lại ván dở từ Loading: trước đây Loading không mở kết nối ván (ván cần chờ lấy từ `OnlineSession.PendingMatch` lúc mở Loading, khi đó chưa biết có ván dở) → vào sân mới nối. Giờ biết có ván dở thì `waitFor = resume.match`, thanh dừng 80% tới khi máy chủ trả hiện trạng (`ReportLoaded`). `ReportLoaded` cũng thôi chờ khi máy chủ báo ván không còn (kẻo kẹt 80%); `GameManager.StartServerMatch` kiểm `GoneCode` ngay khi nhận phiên để vẫn hiện hộp "Ván này không còn". (2) Phòng hờ mọi loại ván: `PlayerSlotUI` ẩn tên, viên xu, mặt cho tới khi `Bind` (không lộ chữ dựng sẵn "Capy Xù", 0 xu).
- **Dựng lại bàn báo nhầm (30/11):** Editor.log 60636 — Unity biên dịch lại code giữa lúc Play (>10 s đứng hình) → sự kiện về ngay trước đó bị tính "chờ > 10 s" dù chỉ 2 việc ~0 s. Giờ "chờ > 10 s" chỉ tính khi còn > 3 s hoạt ảnh (`RebuildMinBacklogSeconds`); hoạt ảnh tồn > 10 s thì vẫn dựng lại.
- **Rà lỗi "vài frame hiện giao diện mặc định" (30/11, user yêu cầu dò hết):**
  - **Ghép bàn 2 người hiện khung 4 ghế vài frame:** Editor.log — `NullReferenceException` ở `MatchmakingOverlay.cs:156` (Update) và `:234` (RefreshClock) khi máy chủ chưa gửi danh sách ghế (`mm.Seats` null) → khung giữ bố cục dựng sẵn 4 ghế. Giờ chưa có ghế thì dựng tạm theo vé (`CurrentSeats`): đúng số ghế của bàn, ghế mình / nhóm từ phòng, còn lại ghế trống.
  - **Hồ sơ người khác hiện 0 trận, 0% trong lúc chờ máy chủ:** thẻ tạm giờ đánh dấu chưa có số liệu → các ô để "—" tới khi máy chủ trả về.
  - **Mở Cửa hàng / Nhân vật / Kho đồ / Thành tựu / Phòng chờ:** màn hình chính tắt hết ngay lúc bấm, mà scene chồng nạp không đồng bộ (vài khung) → các khung chờ không còn máy quay nào vẽ. Giờ lúc bấm chỉ chặn bấm (tắt EventSystem màn chính), màn hình chính vẫn hiện tới khi scene chồng nạp xong (`SceneManager.sceneLoaded`, chạy trước khung hình đầu của scene đó) mới tắt. Không cần chạy menu.
  - Đã xem, không lỗi: Phòng chờ (chỉ mở sau khi có dữ liệu phòng, vẽ lại ở Start), Vào lại ván (có dữ liệu mới hiện), Bốc thẻ (dựng xong trước khung đầu), số tiền màn hình chính (dữ liệu trên máy).
  - `AudioService.cs:327` NullReference (1455 dòng log): cả 7 đợt đều ngay sau "Reloading assemblies" giữa lúc Play (Unity biên dịch lại code khi đang chạy) — chỉ có trong Editor, người chơi không gặp.

## Phụ lục 56 — Sửa lỗi đợt 2: Ván đấu + Hướng dẫn, chữ "bot" thành "máy" — 30/11/2026

Rà lỗi toàn dự án ngày 30/11 ra 55 lỗi, chia 7 đợt (trang "Âm thanh Coinpybara", thẻ Sửa lỗi). Mỗi lỗi được hai tác tử kiểm chứng độc lập trước khi sửa. Đợt này làm Đợt 2: cả 10 lỗi là thật. User chốt từng câu cho 4 lỗi có lựa chọn. Đã biên dịch kiểm tra (0 lỗi) và chạy test máy chủ (59/59 đạt). **Chưa chạy thử trong Unity.** Máy chủ **đã deploy 30/11/2026** (bản `1d3acc8c`, `/v1/health` trả 200). Máy `d:\Coinpybara` đã đăng nhập Wrangler.

### Unity
- **Đồng hồ ván online theo hạn chót máy chủ.** Trước đây số giây còn lại tính một lần lúc mở bảng hỏi rồi trừ dần theo khung hình. Lúc app bị dừng (chuyển app, kéo thanh thông báo) không có khung hình nào, nên viền còn nhiều mà máy chủ đã Bỏ cuộc hộ. Giờ mỗi khung hình tính lại từ hạn chót (`deadlineAt − OnlineRunner.Now`): đặt giá (`GameManager.RestartBidTimer` / `Update`, trường `bidDeadlineAt`), mời tung (`DiceRollPrompt`), Chợ đen (`CardOfferPrompt`), viền chờ người khác (`PanelTimer.CountdownUntil`). Hàm chung `PanelTimer.Tick`. Ván không có hạn chót (một người, Hướng dẫn, lượt máy) vẫn đếm như cũ, kể cả đứng yên khi mở Cài đặt giữa Hướng dẫn.
- **Bảng góc theo ghế ở mọi chế độ** (`TabletopUIManager.BindPlayers`). Ván 2 người ngồi ghế 0 và 2, ván 3 người ghế 0, 1, 3, nên gắn theo thứ tự danh sách thì đối thủ rơi vào bảng của ghế khác (sai góc, sai màu so với capy). Giờ bảng thứ i là bảng của ghế i như nhánh Hướng dẫn vốn làm. Người có số ghế không có bảng: `LogError`.
- **Viền thời gian cũ dính sang ván / màn sau**: `PanelTimer` là static, sống qua lần nạp scene. Mọi người chơi mới đều gặp khi từ màn 1 sang màn 2. `GameManager.ResetForNewMatch` gọi thêm `PanelTimer.Hide()`.
- **Lồng giam khi vào lại ván / dựng lại bàn giữa lúc ở tù**: trước không có lồng, capy đi lại được. `JailCageView.Track` giờ dựng lồng đứng sẵn ở góc, không hoạt ảnh, khoá di chuyển (`ShowJailedNow`).
- **Bày bàn theo ảnh chụp giữa lúc giải thẻ** (user chốt: *bàn trống, không thêm dòng*). Lá trong ảnh chụp đã có người mua (có `AuctionWon` trong lượt đang dở) thì không dựng lại lá: giữa bàn trống, không bay ra, không phóng to. Dựng lại đèn chiếu theo các sự kiện của lượt (người mua lúc giải thẻ, người đang tung tìm bảo vật) bằng `GameManager.RestoreSpotlight`, gọi thẳng `TurnSpotlight`, không phát lại sự kiện nào (nhiệm vụ không bị đếm lại), không phát "Tới lượt" giả (không thêm dòng bảng tin, không rung). Lá đang đấu giá, lá Minigame vẫn dựng lại như cũ. Kèm: chồng bài vẽ lại mặt lưng theo ảnh chụp (trước đây chỉ đúng khi có dựng lại lá).
- **Vạch thời gian đặt giá** tính tỉ lệ theo tổng cố định `GameManager.BidTimeoutSeconds` (như bảng mời tung, Chợ đen). Trước đây lấy số giây của tick đầu phiên làm tổng, vào lại ván giữa phiên thì sai tỉ lệ cả phiên.
- **Màn Khám phá 4–9**: ghi màn xong + thưởng NGAY lúc hết bài (`TutorialManager.TryRecordWin`), không đợi bấm TIẾP TỤC. Người chơi thấy y như cũ.
- **Hướng dẫn nhớ sự kiện mốc** (user chốt: *nhớ sự kiện*). `showAfter` giờ tính cả lần xảy ra từ lúc bước LIỀN TRƯỚC BẮT ĐẦU (kể cả lúc bước đó còn chờ đối tượng khoanh hiện ra), mỗi lần chỉ mở một bước (`triggerCounts`, `triggerUsed`, `doneMark` chụp ngay trong `Signal` / lúc bấm Tiếp). Trước đây màn 3 bước 14 chạy đúng chỉ nhờ sớm hơn 1 khung hình. Các màn 1–3 hiện y như cũ. Chú thích `TutorialTrigger` và Tooltip `showAfter` đã sửa theo nghĩa mới.
- **Bảng BẮT ĐẦU luôn đúng tên máy** (user chốt: *tính tên theo ghế*). `TutorialManager.Format` lấy tên theo ghế bằng `GameManager.SeatName` (đổi từ `GetCapyName`, giờ public static) và tên tài khoản cho `{me}`, không chờ máy chủ, không còn chữ tạm "Bot" / "Bạn".

### Máy chủ (cần deploy)
- **Giành lại lượt khi có mạng lại** (user chốt). Rớt mạng đúng lượt mình thì máy làm hộ sau giờ nghĩ (đặt giá 3–5 s…) nhưng không muộn hơn hạn chót cũ. Có mạng lại trước khi máy quyết thì người đó giành lại lượt ngay, đồng hồ chạy tiếp tới đúng hạn cũ, không cộng giờ. Người rớt mạng từ trước, nối lại giữa lượt của mình, cũng giành lại được. Người bấm Rời ván thì không. `matchHost.ts`: `Due.humanAt`, `handOverIfTheirTurn`, `schedule`, `connect` (đổi lượt trước khi gửi 'state', gửi 'ev' rỗng cho cả bàn sau 'state'). Không tăng `RULES_VERSION`: bản lưu cũ thiếu `humanAt` thì máy làm nốt như trước. App cũ không cần cập nhật. Thêm 4 test (`matchHost.test.ts`).
- Tên máy chủ phòng thêm ở Phòng chờ: "Bé Ong (máy)", "Bé Vịt (máy)" (`people.ts`).
- Lệnh `npm test` gốc hỏng trên Node 24 (`node --test lib/test/` không nhận thư mục) — **đã sửa ở Phụ lục 60 (lỗi 6.8): `npm test` nay chạy `node --test "lib/test/*.test.js"`**. Lúc đó chạy tay: `npx tsc -p . && npx tsc -p tsconfig.worker.json && node --test "lib/test/*.test.js"`.

### Chữ "bot" trên giao diện thành "máy" (user yêu cầu 30/11)
"+ THÊM MÁY" (Phòng chờ), "Bỏ máy" (nút mời ra), "Đấu 3 máy ngay, không cần mạng." (thẻ Chơi với máy), lời giới thiệu màn 10 "3 máy", tên máy ở Phòng chờ. Chữ `{bot}` trong lời thoại Hướng dẫn là tên máy, không đổi.

### Cần làm để áp dụng
1. Unity: ~~chạy lại **Coinpybara ▸ Dựng Phòng chờ**, **Coinpybara ▸ Dựng giao diện online**, **Coinpybara ▸ Công cụ lẻ ▸ Đặt lại dữ liệu Hướng dẫn về mặc định**~~ — đã chạy xong ở commit 814d664 (Lobby.unity có "+ THÊM MÁY", Level_10.asset đã là "3 máy").
2. Máy chủ: đã deploy (không cần làm gì thêm).

### Cách thử
- Ván online, tới lượt mình đặt giá: chuyển app ~8 s rồi quay lại — viền còn khoảng 8 s (không phải ~15 s) và về 0 đúng lúc máy chủ Bỏ cuộc hộ. Làm tương tự với bảng mời tung, Chợ đen.
- Chơi với máy 2 người: bảng góc của đối thủ ở góc trên-phải, cùng màu với capy. Ván 3 người tương tự.
- Hướng dẫn màn 1 → MÀN TIẾP → màn 2: bảng góc của mình không còn viền thời gian đứng yên.
- Ván online đang ở tù, chuyển app ≥ 3 s rồi quay lại: lồng đứng sẵn, capy không đi được; vòng được ra thì lồng nhấc lên.
- Ván online, quay lại app lúc đối thủ vừa mua lá và đang tung tìm bảo vật: giữa bàn trống, bảng của người đó sáng.
- Màn 4: chơi hết bài, khi popup KHÁM PHÁ HOÀN TẤT! hiện thì dừng Play, Play lại: màn 4 đã xong, màn 5 mở.
- Hướng dẫn màn 1, 2, 3: các bước "Vòng 2", "lá bài vừa rút", đồng hồ hiện đúng lúc như trước.
- Sau deploy: ván online 2 máy, máy A tắt Wi-Fi 1–2 s đúng lượt đặt giá rồi bật lại — A bấm Đặt giá được, đồng hồ chạy tiếp đúng giờ còn lại.

## Phụ lục 57 — Sửa lỗi đợt 1: Kẹt và lệch khi chơi online — 30/11/2026

Đợt 1 của bản rà lỗi 30/11 (10 lỗi, đều đã được hai tác tử kiểm chứng là thật). User chốt từng câu. Unity: biên dịch kiểm tra 0 lỗi, **chưa chạy thử trong Unity**. Máy chủ: test 66/66, e2e chạy trên `wrangler dev` cục bộ qua hết; **chưa deploy** (sau đó đã deploy 30/11, bản 77f7e0d6, gộp Đợt 1, 3, 4, 6 — Phụ lục 60). RULES_VERSION vẫn là 2.

### Quyết định của user
| Lỗi | Chốt |
|---|---|
| Vào bàn theo ảnh chụp (dựng lại bàn / vào lại) mà ván đã xong | Về màn hình chính + hộp **"VÁN ĐÃ KẾT THÚC"**, không bục thắng, không tính nhiệm vụ / hạng gần đây. Lịch sử đấu user thiết kế sau. (Đã phản biện: người thắng chỉ vắng 3 s cũng mất bục thắng — user giữ lựa chọn.) |
| Rớt mạng ở màn xác nhận ghép bàn | Giữ màn ghép, nối lại bằng vé cũ; **máy chủ nhớ kết quả vé 10 phút** |
| Loading 80% mất kết nối | Chữ "Mất kết nối — đang kết nối lại…", không nút |
| Rời app ≥ 3 s (ván online) | **Luôn dựng lại bàn** (đổi luật 29/11), trừ đang ở bục thắng |
| Ngắt nhầm khi quay lại app | Không tính thời gian app bị dừng (phía máy); giữ ghế Phòng chờ làm ở Đợt 3 |
| Hạng của người đã Rời ván | **Theo kết quả thật** như bục thắng; khi làm Xếp hạng: người Rời ván thua thì vẫn bị trừ điểm, đáng ra thắng thì không được cộng, người còn lại tính điểm như thường (user chốt lại 02/12, K34 — thay quyết định cũ "không tính điểm ván đó") |
| Ván xong lúc vắng, mở lại game | Hộp "Ván đã kết thúc" như trên, không hiện hạng (bỏ màn VÁN ĐÃ KHÉP LẠI) |
| Bốc thẻ ván online | Máy chủ chờ thêm **1,5 s** rồi mới đếm 5 s (ván một người giữ nguyên) |
| Rời ván lúc kết nối đang chết | Chờ máy chủ xác nhận, lệnh rời gửi qua WebSocket mới mở song song, dưới lớp mờ |

### Unity
- `Net/ServerTurnDraw.cs`: `Sync()` chạy cả khi nhận 'state' lúc nối lại — máy chủ đã lật thì lật luôn (trước đây pop-up Bốc thẻ kẹt vĩnh viễn).
- `Core/GameManager.cs`: `EndedWhileAway()` (vào theo ảnh chụp mà `s.result != null`) → `OnlineSession.MenuMatchEnded`, về màn hình chính; `MainMenuController.ShowArrivalPopup` hiện `NoticeDialog.ShowMatchEnded` trước quà / nhắc liên kết. `NoteAway` bỏ điều kiện "còn sự kiện chưa phát"; `Rebuild` không chạy khi đang ở bục thắng, đang Rời ván; dựng lại lúc bốc thẻ thì gỡ lớp mờ trước khi mở pop-up.
- `Net/NetMatchmakingService.cs` (viết lại): rớt lúc xác nhận → `Reconnecting`, nối lại bằng `join` vé cũ mỗi 2 s, nút SẴN SÀNG đã bấm giữ "ĐÃ SẴN SÀNG", bấm lúc offline thì gửi lại khi có 'seats'; lỗi `ticket` → `/v1/me` → `/resume` → vào ván hoặc `Cancelled` (về phòng / màn chính). Thêm `IMatchmakingService.Reconnecting`, `Cancelled`.
- `Net/MatchSession.cs`: `Lost` (`bool? up`), lần nối đầu hỏng cũng báo; cờ `Leaving`, sự kiện `LeftConfirmed`. `Loading/LoadingScreenController.cs`: chữ mất kết nối ở mốc 80%; chỉ báo `loaded` khi thanh đã đứng ở 80%. `OnlineMatchHud`: đọc `Lost` lúc Start (viên "Đang kết nối lại…" hiện cả khi chưa nối được lần nào).
- `Net/ServerSocket.cs`: hai nhịp `Pump` cách nhau quá `PingSeconds` (app vừa bị dừng) mà đang chờ pong thì đặt lại mốc và ping ngay — không ngắt oan.
- `Net/NetMatchService.cs`: `Leave(done)` mở phiên MỚI có cờ `leave` (chung đường `Replace` với dựng lại bàn), xong khi máy chủ xác nhận (presence left / seats[you].left / result / 'over'); `CheckUnfinished` bỏ `RecordRecentRank`, `FetchResume` dùng chung.
- Hộp Rời ván (OnlineBuilder): "Rời rồi là không quay lại ván này được nữa, máy sẽ chơi thay bạn tới hết ván." (bỏ "bị tính về chót").

### Máy chủ (đã deploy 30/11, bản 77f7e0d6 — Phụ lục 60)
- **Nhớ kết quả vé** (`matchmaker.ts` `results` / `replay` / `remember`, `matchmakerDO.ts` khoá `r:<ticketId>`): `join` một vé đã xong trong 10 phút thì gửi lại đúng tin đã gửi — `{t:'match', matchId, players, you}` hoặc `{t:'expelled', reason, ban}`; không có thì `{t:'error', code:'ticket'}`. Dọn sau 10 phút (gộp hẹn giờ, trễ tối đa 1 phút).
- **Hạng** (`matchHost.computeResult`): người thắng → bảo vật → xu → ghế, mỗi ghế một dòng, `left` chỉ là cờ.
- **Ván xong lúc vắng** (`matchDO.ts`): hết ván chỉ gỡ con trỏ "ván đang chơi" của người đang kết nối; người vắng được gỡ khi `/resume` trả `ended: true` hoặc khi nối WS vào ván đã xong; alarm hết hạn 24 giờ gỡ của mọi ghế trước `deleteAll`.
- **Bốc thẻ**: `pacing.DRAW_LEAD_MS = 1_500`, chỉ ván online.
- 7 test mới; sửa test "rời ván xếp chót" và 3 test so hạn chót bốc thẻ. `e2e/run.mjs` thêm kiểm join vé cũ, hạn chót bốc thẻ.

### Cần làm để áp dụng
- Unity: không menu mới cho Đợt 1 ngoài **Dựng giao diện online** (chữ hộp Rời ván — đã có trong danh sách của Phụ lục 56). ~~Cần chạy~~ Đã chạy ở commit 814d664.
- Máy chủ: ~~deploy (gộp với Đợt 3)~~ đã deploy 30/11 (bản 77f7e0d6).

### Cách thử
- Pop-up Bốc thẻ đang mở thì tắt mạng tới khi Console in "[Ván] Mất kết nối", bật lại → thẻ lật, pop-up đóng.
- Ván online sắp có người thắng: chuyển app ~30 s → về màn hình chính + hộp VÁN ĐÃ KẾT THÚC. Đang xem bục thắng mà chuyển app 5 s → vẫn ở bục thắng.
- Hai máy ghép 2 người, A bấm SẴN SÀNG rồi tắt Wi-Fi → A đứng ở màn ghép "Mất kết nối — đang nối lại…", bật lại → vào Loading cùng ván.
- Ván online: tắt mạng lúc Loading qua 55% → thanh đứng 80% với chữ mất kết nối, bật lại → vào ván.
- Mạng tốt bấm RỜI VÁN → về màn chính gần như ngay; chặn mạng (clumsy) rồi bấm → lớp mờ, ~10 s sau "Đang kết nối lại…", bỏ chặn → về màn chính, mở lại không bị kéo về ván.

## Phụ lục 58 — Sửa lỗi đợt 3: Phòng chờ, ghép bàn; mỗi lần deploy dọn sạch; sửa sau soát — 30/11/2026

Đợt 3 của bản rà lỗi 30/11, kèm các lỗi do một tác tử soát độc lập tìm ra trong thay đổi Đợt 1–2. Unity: biên dịch kiểm tra 0 lỗi, **chưa chạy thử trong Unity**. Máy chủ: 87/87 test, e2e trên `wrangler dev` cục bộ qua; **chưa deploy** (sau đó đã deploy 30/11, bản 77f7e0d6 — Phụ lục 60). RULES_VERSION vẫn là 2 (từ nay mỗi lần deploy đã xoá mọi ván, nên số này tạm không có tác dụng riêng).

### Quyết định của user
| Lỗi | Chốt |
|---|---|
| Nhập mã phòng sai | Thử mã trên kết nối thứ hai, giữ phòng cũ tới khi vào được |
| Rớt mạng trong Phòng chờ | **Giữ ghế tới khi phòng tự đóng (10 phút)**; ghế hiện "Mất kết nối"; khách offline bỏ Sẵn sàng; chủ phòng offline quá 60 s mà còn người online thì **vương miện chuyển**, chủ cũ quay lại thành thành viên |
| Rớt mạng lúc đang tìm bàn (một mình hay nhóm) | **Vé vẫn tìm, vẫn được xếp bàn**; tới vòng xác nhận mà chưa về bấm SẴN SÀNG thì bị khoá như hết giờ (đi một mình cũng vậy). Offline quá 10 phút khi đang tìm thì xoá vé, không khoá |
| Bàn quay lại tìm khi có người đang rớt | Người đó vẫn nằm trong hàng tìm như mọi người (cùng luật trên) |
| Ghép nhanh lại khi bàn cũ còn đang xác nhận | **Mở lại đúng màn xác nhận của bàn cũ** (giờ còn lại, SẴN SÀNG đã bấm) |
| Thành viên bấm HUỶ GHÉP | Cả nhóm về Phòng chờ, thông báo nhỏ "<tên> đã huỷ ghép bàn." |
| Khách rời phòng lúc đã XUẤT PHÁT | Cả nhóm về Phòng chờ, người rời không bị khoá |
| MỞ PHÒNG thất bại | Nút "ĐANG MỞ…" xám khi chờ; lỗi thì ở lại bảng Chế độ với "Không mở được phòng. Kiểm tra mạng rồi thử lại." |
| Máy chủ lỗi tạm giữa lúc báo kết quả ghép (3.7) | **Bản demo: mỗi lần deploy đưa mọi người ra, xoá ván / phòng / vé, không ghi nhận** (sẽ sửa sau). Lỗi 3.7 ở các trường hợp khác để sau. (Đã phản biện: deploy vốn không cần đóng máy chủ, ván tự dựng lại — user giữ lựa chọn cho giai đoạn thử nghiệm.) |

### Máy chủ
- **Mã deploy** (`src/game/deploy.ts`, `wrangler.jsonc` `version_metadata` → `env.CF_VERSION_METADATA.id`; unit test không có binding thì là `'local'`). MatchDO / RoomDO / MatchmakerDO lưu kèm mã; nạp lên mà mã khác thì dọn: ván → `error outdated`, gỡ con trỏ, `deleteAll` (`/resume` trả 404); phòng → `closed{reason:'Update'}`; ghép bàn → `cancelled{reason:'update'}`, xoá cả kết quả vé `r:`. ChatDO, PlayerDO giữ nguyên. **Không dùng gradual deployment** (chưa thử với cơ chế này).
- **Ghép bàn** (`matchmaker.ts`): `disconnect` không huỷ vé nữa (`offlineAt`), `dropLongOffline` sau 10 phút; `cancel` / `cancelTicket` gửi `cancelled{by, reason?}` (`reason`: không có = bấm huỷ, `'left'` = rời phòng lúc đã xuất phát, `'offline'` = vắng quá 10 phút, `'update'` = deploy); `queue` khi vé cũ đang xác nhận → `queued` (vé cũ) + `seats` pha confirm; `leaveOld` thay `leaveSilently`; `cancelFor(code, uid)` cho phòng.
- **Phòng** (`room.ts`, `roomDO.ts`): `offline`, `online` trong tin `room`, `HOST_AWAY_MS = 60_000`, `moveCrown` (kèm dòng chat hệ thống "X mất kết nối. Y giờ là chủ phòng."); `start()` đặt `departed` ngay mọi nhánh, `blockConcurrencyWhile` cho 'start', flush xếp hàng, không `put` sau khi phòng đã xoá; `leave` lúc đã xuất phát → `cancelGroup`.
- **Sửa sau soát:** hết ván chỉ gỡ con trỏ của socket còn ping trong 15 s (`socketAlive`, `ALIVE_MS`); kết quả vé mà lần gửi trước hỏng thì `join` nhận lại được, không im lặng mãi (`takeEffects` / `settle`).

### Unity
- `Net/NetRoomService.cs` (viết lại): thử mã trên `joinSocket`, chỉ khi vào được mới rời phòng cũ; `JoinResult.NoConnection` ("Không kết nối được máy chủ."), `SameRoom` ("Bạn đang ở trong phòng này rồi."); nối lại phòng bị từ chối → `Closed(Lost)` ("Mất kết nối nên không vào lại được phòng."), `Closed(Update)` ("Máy chủ vừa cập nhật, phòng đã đóng.").
- Phòng chờ: ghế `online == false` hiện bong bóng "Mất kết nối"; thông báo nhỏ trong Lobby (LobbyBuilder).
- Ghép bàn: nối lại bằng `join(ticketId)` ở cả giai đoạn tìm lẫn xác nhận, ẩn HUỶ GHÉP khi đang nối lại mà máy chủ đã cấp vé; `Cancelled(kind, by)` → về Phòng chờ kèm "<tên> đã huỷ ghép bàn." (chính mình bấm thì đóng lặng lẽ); `update` → về màn chính, "Máy chủ vừa cập nhật, hãy tìm lại."; `StartQuick` bỏ vé cũ; vào giữa vòng xác nhận thì thanh thời gian tính trên đủ 15 s.
- MỞ PHÒNG: `ModeSelectPopup.SetRoomBusy`, `OnlineMenu.CreateRoom`.
- Loading: `/resume` 404 → hộp "Ván đã kết thúc do máy chủ vừa cập nhật." (`ResumeInfo.gone`).
- **Sửa sau soát:** hộp "Ván này không còn" không hiện lại khi rời app (Rebuild thoát khi ván đã mất); HUD chỉ nghe phiên ván hiện tại (không còn "X mất kết nối" hai lần); lớp mờ Rời ván nhường chỗ cho hộp "Đang kết nối lại…"; bục thắng ván online hoà thì xếp theo ghế máy chủ (khớp mọi máy và máy chủ); vé hết mà `/resume` báo ván đã xong thì vẫn hiện hộp "Ván đã kết thúc".

### Cần làm để áp dụng
- Unity: ~~chạy lại **Dựng giao diện online** (chữ nút MỞ PHÒNG), **Dựng Phòng chờ** (thông báo nhỏ)~~ — đã chạy xong ở commit 814d664 (Lobby.unity có KhungThongBao). Chưa chạy thì Console báo LogError, nút không đổi chữ.
- Máy chủ: ~~deploy (gộp Đợt 1, 3, 4, 6)~~ đã deploy 30/11 (bản 77f7e0d6). Sau deploy mọi người đang chơi bị đưa ra.

### Cách thử
- Ở phòng một mình nhập 000000 → báo lỗi, phòng vẫn dùng được; tắt mạng rồi bấm VÀO → "Không kết nối được máy chủ."
- Phòng 2 máy, máy khách tắt mạng → ghế còn, hiện "Mất kết nối", bật lại → về đúng ghế. Chủ phòng tắt mạng hơn 60 s → vương miện sang người kia.
- Ghép từ phòng, rút mạng một máy → màn ghép giữ "Mất kết nối — đang nối lại…"; máy kia bấm HUỶ GHÉP → cả nhóm về Phòng chờ với thông báo.
- `npm run dev` hai lần liên tiếp cùng thư mục lưu: lần sau mọi phòng / vé / ván cũ bị dọn và máy nhận đúng hộp báo.

---

## Phụ lục 59 — Âm thanh: chép các âm user đã chọn vào project — 30/11/2026

User nghe và chọn âm trên trang "Âm thanh Coinpybara" (https://claude.ai/artifact/9BZ2n5sq85gv2hWmwj4pAP). Bảng đầy đủ ở `Docs/AmThanh_LuaChon_30-11.md`.

- **24 file** chép từ `D:\PlayableAds` vào `Assets/Audio/SFX/`, tên file = mã âm (`coin_gain.wav`, `game_win.mp3`…).
- **Dùng lại âm có sẵn:** `ui_tab`, `ui_popup`, `ui_toggle` (tạm) → `ui_tap`; `auction_none` → `card_draw`.
- **Bỏ:** `dice_result` (đã có giọng đọc số).
- **Còn chờ:** `tut_clear` cần chọn một tiếng chiến thắng; 17 mục user thấy không cái nào hợp; mus_game_tense, amb_garden, mini_start, game_lose chưa chọn.
- **Chưa làm:** thêm vào `SoundCatalog`, gắn vào sự kiện, cắt lặng, chuẩn độ to. 9 file .ogg / .mp3 chưa được builder âm thanh xử lý (builder chỉ quét `*.wav`).
- Chưa mở Unity: file `.meta` sẽ do Unity tự sinh khi mở project.
- **Kế hoạch FMOD** chép từ trang Âm thanh thành tài liệu `Docs/HANDOFF_Coinpybara_FMOD.md` để làm sau. User chưa chốt có chuyển hay không.

---

## Phụ lục 60 — Sửa lỗi đợt 4–7: đăng nhập, giờ máy chủ, chốt chặn máy chủ, nhạc; sửa sau soát Unity — 30/11/2026

Đợt 4, 5, 6, 7 của bản rà lỗi 30/11, kèm các lỗi một tác tử soát độc lập tìm ra trong thay đổi Unity Đợt 3–7. Unity: biên dịch kiểm tra 0 lỗi, **chưa chạy thử trong Unity**. Máy chủ: 115/115 test, e2e trên `wrangler dev` cục bộ qua (kể cả giả một lần deploy bằng cách chạy lại). RULES_VERSION vẫn là 2.

**Đã deploy 30/11/2026** (gộp Đợt 1, 3, 4, 6 và các sửa sau soát), Version ID `77f7e0d6-a7ad-4eca-a7fc-233bfd2cc1bb`. Secret `FIREBASE_SERVICE_ACCOUNT` đã đặt. Thử nhanh trên máy chủ thật: `/v1/health` ok; `POST /v1/account/delete`, `POST /v1/rooms/{mã}/leave`, `POST /v1/mm/cancel` không vé → 401; GET lệnh xoá → 405; vé chạy thử `dev:` bị từ chối. Lệnh xoá với vé thật chưa thử (cần thử trong game).

### Quyết định của user
| Lỗi | Chốt |
|---|---|
| 4.1 Firebase khởi tạo hỏng, Loading treo | Hộp báo rõ + THỬ LẠI (khởi động lại Firebase, không phải tắt game) |
| 4.2 Chờ phiên đã lưu quá 3 s thì tưởng chưa đăng nhập | CHƠI NGAY vào lại đúng khách cũ trên máy (đã đặt tên) |
| 4.3 Khách Đăng xuất có thể kẹt | Máy chủ xoá tài khoản hộ |
| 4.4 Lỗi đăng nhập chỉ ghi log | Báo đúng lỗi, lỗi lạ thì câu chung |
| 4.5 Đổi tên báo thành công sai | Hộp chờ kết quả |
| 4.6 File OAuth máy tính bị đóng vào APK | Dời ra khỏi bản Android |
| 4.8 CHUYỂN tài khoản | Bỏ CHUYỂN; báo tài khoản Google / Facebook đã được liên kết với tài khoản khác |
| 4.9 Thoát ở màn Đặt tên thì lần sau bỏ qua | Nhớ "chưa đặt tên" theo từng tài khoản |
| 4.10 Email gắn khi chưa xác minh | ~~Sửa cùng đợt lưu tiến độ lên máy chủ~~ Đã sửa ở Phụ lục 67 (02/12, máy chủ deploy bản 959e83a9; tài khoản đã lỡ gắn từ bản cũ vẫn ghi ở Server/README "Đã biết") |
| 4.11 Cờ / kết nối không dọn khi mất phiên | Sửa ngay, màn tự dọn |
| 5.1, 5.2 Ngày theo giờ máy | Chuyển sang giờ máy chủ ngay; không có mạng thì không vào game, báo lỗi mạng |
| 6.1 Không giới hạn tần suất, tin nào cũng ghi | Bỏ ghi thừa + giới hạn tốc độ |
| 6.2 Tên không qua lọc từ cấm | Chặn lúc đặt tên + máy chủ lọc |
| 6.3 Lọc từ cấm lọt | Chặn ký tự vô hình như hiện tại; kiểu viết tách "đ.m" để sau |
| 6.4 Ván không dựng lại được thì kẹt | Báo rồi xoá ván |
| 6.5 Tin chat quá khổ | Chặn mọi tin lớn ngay lúc nhận |
| 6.7 Máy "giấu kín" lộ trong gói tin | Chỉ giấu trên màn hình, ghi tài liệu |
| 7.1 Gọi lại bài nhạc đang tắt dần thì im | Sửa + ghi vào kế hoạch FMOD |
| 7.2 Âm bấm nút quét lại cả cây giao diện | Để nguyên |

Sửa luôn không hỏi: 4.7 (câu "mã 6 số"), 5.4 (chạm đúp nút ←), 6.6 (vé đăng nhập), 6.8 (`npm test` trên Node 24). 5.3 bị bác khi kiểm lại.

### Máy chủ (Đợt 4.3 + Đợt 6)
- **Xoá tài khoản** `POST /v1/account/delete` (`src/game/firebaseAdmin.ts`): chỉ nhận vé ở header (không nhận vé chạy thử `dev:`), xoá uid trên Firebase Auth bằng service account (secret `FIREBASE_SERVICE_ACCOUNT`, ký JWT RS256 bằng WebCrypto, access token nhớ tới khi còn 5 phút), rồi `PlayerDO.wipe()`. Trả 200 `{ok:true}` / 401 / 405 / 503 `not_configured` / 502 `upstream`.
- **Chốt chặn** (`saveGate.ts`, `rateLimit.ts`): ván / phòng / ghép bàn chỉ ghi khi đổi; tin WebSocket quá 5 tin/giây (dồn tối đa 20) → đóng 4429; mở quá 10 ván một người hoặc 10 phòng trong 10 phút → 429 `{error:'tooMany', retryAfterMs}`; tin lớn hơn 8 KB bị bỏ; chat cắt thô 2000 ký tự trước khi làm sạch.
- **Tên** (`types.cleanName`): bỏ ký tự điều khiển, ký tự vô hình, `<` `>`, cắt 24 ký tự, lọc từ cấm. Chat và tên bỏ ký tự vô hình trước khi lọc.
- **Ván không phát lại được** (`MatchHost.restore`): ghi `console.error` rồi xử như ván lỗi thời (`outdated`, xoá).
- **Vé:** đọc header trước `?token=`; kid lạ thì tải lại khoá Google, tối đa 1 lần/phút.

### Unity (Đợt 4, 5, 6.2, 7.1)
- **4.1** `AuthStatus.ServiceUnavailable`, `NoticeDialog.ShowServiceUnavailable`: hộp "CHƯA ĐĂNG NHẬP ĐƯỢC" ở Loading / màn Đăng nhập, THỬ LẠI khởi động lại Firebase.
- **4.2** CHƠI NGAY khi máy còn khách đã đặt tên → "Chào mừng trở lại, <tên>!", vào thẳng màn chính, không hỏi "Vào lại ván".
- **4.3** `FirebaseAccountService.DeleteAccount` gọi máy chủ; chỉ khi 200 kèm `ok:true` mới xoá dữ liệu trên máy và đăng xuất. Lỗi thì không xoá gì.
- **4.4** mọi màn Đăng nhập / Cài đặt / Thêm email báo lỗi riêng (thao tác nhiều, email sai, phiên hết hạn, tài khoản đã xoá, bị khoá); lỗi lạ "Có lỗi xảy ra, thử lại sau nhé".
- **4.5** `IAccountService.Rename(name, done)`: hộp Đổi tên "Đang lưu…", chờ Firebase lưu xong mới đổi tên khắp nơi; lỗi thì giữ chữ đã gõ, báo đỏ.
- **4.6** `GoogleDesktopOAuth.json` dời sang `Assets/Config/` (git mv); bản Windows tự chép lúc build (`DesktopOAuthBuildCopy`), APK không có file này.
- **4.8** bỏ CHUYỂN (`SwitchToTakenAccount`, vé `taken`).
- **4.9** cờ `coinpybara.account.profilePending.<uid>`.
- **4.11 + 5.4** Cửa hàng, Nhân vật, Kho đồ, Thành tựu, Phòng chờ: cờ `closing` (bấm ← lần hai bỏ qua), bị gỡ ngoài ý muốn thì tự hạ cờ; Phòng chờ bị gỡ thì rời phòng. Khoá ghép trận gắn uid (`banUid`), hỏi lại `/v1/me` mỗi lần vào màn chính.
- **5.1 + 5.2** `ShopClock` (viết lại), `Net/ServerClock.cs`, `Loading/ServerClockStep.cs` (bước bắt buộc, không có mạng → hộp MẤT KẾT NỐI). Quà ngày, Nhiệm vụ, Chuỗi ngày, Rung Cây theo giờ VN; ngày đã lưu ở tương lai thì giữ tiến độ, không cho nhận lặp. Quay lại từ nền thì hỏi lại giờ.
- **6.2** `NameRules`: chép danh sách từ cấm từ `chatFilter.ts` (hai nơi phải giữ khớp), báo "Tên có từ không phù hợp".
- **7.1** `AudioService`: tắt nhạc hẳn thì `cur.id = null`, gọi lại bài đó phát lại từ đầu.

### Sửa sau soát Unity
Tác tử soát chỉ đọc code, tìm 6 lỗi. Đã kiểm lại từng lỗi trước khi sửa:
1. **Rời phòng lúc kết nối phòng đang chết để lại "ghế ma"** (từ Đợt 3, rớt mạng giữ ghế): máy chủ thêm `POST /v1/rooms/{mã}/leave` (`RoomDO.leaveBy`); `NetRoomService` rời phòng bằng HTTP (RỜI PHÒNG, chuyển phòng khi nhập mã, bỏ lượt thử mã mà phòng đó đã nhận mình). Không tới được máy chủ thì 2 s sau gửi lại, thôi khi máy chủ trả lời hoặc mình vào lại đúng phòng đó.
2. **Sau deploy chỉ người nối tới đầu tiên nhận đúng lý do "cập nhật"**: phòng / ván để lại khoá `gone` 10 phút (`markGoneForUpdate` ở `do/common.ts`), người tới sau nhận `closed Update` / `error outdated`. Ghép bàn nhớ mỗi vé bị xoá như một kết quả vé, `join` vé cũ nhận lại `cancelled update`. Chạy thử còn thấy lỗi này nặng hơn soát báo: hẹn giờ của Matchmaker (bàn có hẹn thêm máy sau 30 s) chạy trước khi ai nối tới, nên trước đây **không ai** nhận lý do cập nhật.
3. **Đang nối lại ghép bàn (đã có vé) không có lối ra khi mất mạng lâu**: user chốt giữ như cũ — game chỉ chơi được khi có mạng, không nối lại được thì về màn chính cũng không chơi được. Mất mạng quá 10 phút lúc đang tìm thì máy chủ xoá vé; có mạng lại thì màn ghép tự đóng.
4. **HUỶ GHÉP gửi vào kết nối đã chết**: máy chủ thêm `POST /v1/mm/cancel {ticketId?}` (có mã thì chỉ huỷ đúng vé đó — lệnh gửi lại muộn không huỷ nhầm vé mới); `NetMatchmakingService.Cancel` gửi bằng HTTP, mất mạng thì gửi lại tới khi mở lượt ghép mới.
5. **Quà liên kết lọt sang tài khoản khác**: soát báo sai đường (xoá tài khoản đã dọn cờ qua `PlayerProfile.ResetAll`), lỗi thật ở Đăng xuất tài khoản đã liên kết rồi đăng nhập tài khoản khác. Cờ đổi sang theo uid `coinpybara.link.pendingGift.<uid>`; cờ cũ dùng chung bị bỏ.
6. **Người cùng phòng mất kết nối quá 10 phút bị báo "đã huỷ ghép bàn"**: `MatchCancelKind.MateOffline` → "<tên> mất kết nối quá lâu nên ghép bàn đã huỷ."

Ba việc nhỏ theo báo cáo máy chủ: vé đăng nhập chỉ gửi ở header `Authorization` (HTTP lẫn WebSocket — `ServerConfig.ProfileQuery` / `AuthHeader` / `Url`); mở ván một người bị 429 → "Bạn vừa mở nhiều ván quá. Chờ … rồi thử lại nhé!"; đóng 4429 vốn đã được mọi dịch vụ coi như rớt mạng và tự nối lại, không cần sửa.

### Câu chữ mới chờ user duyệt
User chốt 30/11/2026: duyệt khi chạy thử game. Danh sách đầy đủ (khi nào hiện, nằm ở file nào, cột Duyệt / Sửa thành) ở `Docs/CauChu_ChoDuyet_30-11.md`. Tóm tắt:
"CHƯA ĐĂNG NHẬP ĐƯỢC"; "Không khởi động được dịch vụ đăng nhập. Hãy cập nhật Google Play services rồi thử lại."; "Tài khoản này không còn, đăng ký lại nhé"; "Phiên đăng nhập đã hết hạn. Hãy đăng xuất rồi đăng nhập lại nhé"; "Không đổi được tên. Kiểm tra mạng rồi thử lại."; "Tên có từ không phù hợp"; "<tên> mất kết nối quá lâu nên ghép bàn đã huỷ." / "Bạn cùng phòng mất kết nối quá lâu nên ghép bàn đã huỷ."; "Bạn vừa mở nhiều ván quá. Chờ 45 giây / 3 phút rồi thử lại nhé!"; cùng các câu Đợt 3 ở Phụ lục 58.

### Cần làm để áp dụng
- Unity: không có menu dựng nào phải chạy lại cho đợt này. ~~Mở Unity để tự sinh `.meta` cho `Net/ServerClock.cs`, `Loading/ServerClockStep.cs`, `Editor/DesktopOAuthBuildCopy.cs`, rồi commit cùng `Assets/Config.meta`~~ (đã sinh và commit ở 814d664 và f6c75dd). `Assets/StreamingAssets/google-services-desktop.json.meta` bị đổi GUID (có lẽ Firebase tự tạo lại), vô hại nếu không có gì tham chiếu GUID đó.
- Máy chủ: ~~đặt secret `FIREBASE_SERVICE_ACCOUNT` (Server/README "Xoá tài khoản") rồi `npm run deploy`~~ — đã làm 30/11 (bản 77f7e0d6, xem đầu mục này) (gộp Đợt 1, 3, 4, 6 và các sửa sau soát). Đặt secret cũng tạo phiên bản Worker mới, nên cũng đưa mọi người ra như một lần deploy. App mới dùng `POST /v1/rooms/{mã}/leave`, `POST /v1/mm/cancel` và lệnh xoá tài khoản: chưa deploy thì rời phòng / huỷ ghép / xoá tài khoản báo lỗi (Console có LogError).

### Cách thử
- Tắt Wi-Fi rồi mở game → hộp MẤT KẾT NỐI ở Loading; bật lại, THỬ LẠI → vào game. Chỉnh ngày / múi giờ điện thoại → quà ngày không nhận lại được.
- Khách ▸ Đăng xuất ▸ VẪN THOÁT (sau khi deploy + đặt secret) → về màn Đăng nhập, Firebase console không còn người dùng đó.
- Phòng 2 máy: máy khách tắt Wi-Fi rồi bấm RỜI PHÒNG ngay → bật lại Wi-Fi trong vài giây → chủ phòng thấy ghế trống, không còn "Mất kết nối".
- Ghép nhanh rồi rút mạng, bấm HUỶ GHÉP khi màn còn nút → cắm lại mạng → không bị xếp bàn, không bị khoá.
- Chạy `npm run dev` hai lần cùng thư mục lưu, giữa hai lần có hai máy cùng phòng: cả hai máy đều thấy "Máy chủ vừa cập nhật, phòng đã đóng.".
- Chơi với máy liên tục 11 ván trong 10 phút → ván thứ 11 báo chờ.

---

## Phụ lục 61 — Âm thanh: gắn 24 âm user chọn vào game — 30/11/2026

Tiếp Phụ lục 59. Unity biên dịch kiểm tra 0 lỗi, **chưa chạy thử trong Unity**. Bảng chỗ gắn từng âm: `Docs/AmThanh_LuaChon_30-11.md` mục 6. Luật nhỏ / to / cao dần lấy theo cột kỹ thuật trên trang Âm thanh.

### Code
- `Audio/AudioService.Play` thêm tham số `pitch` (nhân sau lệch ngẫu nhiên) và `Semitones(n)`.
- `Audio/MatchAudio`: âm đấu giá, bảo vật, đóng băng, máy gắp, thua minigame, thắng ván; hàm cho view gọi đúng khung hoạt ảnh: `Thrown`, `CoinsLeft`, `CoinArrived`, `BidTick`, `Jailed`, `Podium`. Âm phát trễ (bục trao giải, tiếng thắng) hẹn bằng `OnlineRunner.After`, không dùng `PlayScheduled` (nguồn đã hẹn mà chưa kêu có thể bị âm khác lấy mất).
- View: `Dice3DView`, `CoinFlip3DView`, `CoinFlowView`, `BidTimerView`, `JailCageView`, `VictoryPodiumView`, `GemFlyView`, `ShopReceivedPopup`, `GachaTree`, `GachaResultPopup`, `QuestPopup`, `AchievementScreen`, `ShopFeaturedPage`, `TutorialManager` (Quýt phát lúc bảng kết quả hiện), `UiClickSound` (mã `ui_tab` / `ui_toggle`).
- `Editor/SoundBuilder` (menu **Dựng danh mục âm thanh**): đổi .ogg / .mp3 trong SFX / Voice sang .wav PCM 16 bit bằng bộ giải mã của Unity (máy không có ffmpeg) rồi xoá file gốc; thêm vào danh mục các mục còn thiếu trong `UserPicks` (mục đã có giữ nguyên); âm lượng ban đầu đo theo độ to so với tiếng rút thẻ; file quá nhỏ thì khuếch đại thẳng vào file (đỉnh ≤ −1 dBFS).

### Chỗ tự quyết
- **ui_popup không gắn:** mở pop-up luôn đi kèm một lần bấm nút (đã kêu `ui_tap`), thêm cùng file thì thành hai tiếng chồng.
- **mini_lose:** "bạn không được gì" = hết minigame mà xu và bảo vật của mình không tăng.
- **Bục trao giải:** bục hiện cùng lúc (không có hoạt ảnh từng bậc), nên các tiếng trống phát nối nhau 0,12 s, hạng thấp trước; tiếng thắng theo sau ở 0,6 s.
- **Âm của người khác nhỏ hơn** như giọng đọc (−6 dB): tung xúc xắc / đồng xu, xu, bảo vật, đóng băng, vào tù. Đặt giá −4 dB theo trang Âm thanh. **Tích tắc đồng hồ đặt giá: user chốt 30/11/2026 chỉ kêu ở 5 giây cuối lượt của mình, lượt đối thủ im** (trước đó: mọi giây, đối thủ −8 dB).
- **Kết quả Rung Cây:** một tiếng theo món quý nhất (nhân vật giới hạn = Huyền thoại, nhân vật thường = Hiếm, chỉ Quýt = nhận Quýt).
- Chưa làm các kỹ thuật DUCK (hạ nhạc khi phát âm lớn) trên trang Âm thanh — để đợt trộn âm / FMOD.

### Cần làm để áp dụng
1. Unity: **Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh**. Console liệt kê file đã đổi sang .wav, file đã khuếch đại, và 27 mục đã thêm kèm âm lượng. Chưa chạy thì mỗi lần phát âm mới Console báo "SoundCatalog không có âm …".
2. **Coinpybara ▸ Âm thanh ▸ Cắt khoảng lặng** (sau bước 1, để cắt cả các file vừa đổi từ .mp3 — bộ giải mã mp3 thêm một đoạn lặng ngắn ở đầu).
3. Commit cả file .wav mới, file .ogg / .mp3 đã xoá, `Assets/Data/SoundCatalog.asset`.

### Cách thử
- Chơi với máy: tung xúc xắc / đồng xu, đấu giá (đếm giây, đặt giá cao dần), xu bay, vào tù, máy gắp, minigame thua, thắng ván (bục trao giải + tiếng thắng).
- Cửa hàng: Quà mỗi ngày, mua đồ, Rung Cây 1 lần và 10 lần. Nhiệm vụ: mở hộp quà (Ngọc bay kêu cao dần). Thành tựu: nhận một bậc, Nhận tất cả.
- Cài đặt: bấm công tắc, đổi lựa chọn; Cửa hàng đổi tab.
- Nghe thấy âm nào quá to / nhỏ thì chỉnh `volumeDb` của mục đó trong `Assets/Data/SoundCatalog.asset`.

---

## Phụ lục 62 — Chuyển âm thanh sang FMOD: Đợt 0 + Đợt 1 — 30/11/2026

Theo `Docs/HANDOFF_Coinpybara_FMOD.md`. Mục tiêu user chốt: **dùng AI để tích hợp FMOD** — phía FMOD Studio cũng tự động bằng script, user chỉ cài đặt, bấm menu, nghe thử. FMOD Studio 2.03.15 + FMOD for Unity 2.03.15. Unity biên dịch kiểm tra 0 lỗi; **Đợt 1 đã chạy được trong Editor 30/11** (xem tiêu đề Đợt 1 bên dưới; bank đã build và commit; chưa thử Android).

### Đợt 0 (đã chạy)
- User cài FMOD Studio, lưu dự án `Fmod/Coinpybara/Coinpybara.fspro`, nhập gói FMOD for Unity (Setup Wizard để trống đường dẫn dự án — menu Unity điền lại).
- Cổng điều khiển từ xa của FMOD Studio (TCP 3663) không mở trên máy này → dùng **script trong thư mục `Scripts` của dự án FMOD** (FMOD Studio nạp thành menu Scripts ▸ Coinpybara). `studio.project.filepath` đọc ra `undefined` ở bản 2.03.15 → Unity ghi sẵn đường dẫn dự án vào `Scripts/coinpybara_dir.js` (theo máy, không commit).
- Sự kiện `ui_tap` dựng bằng script, build bank; nút bấm qua FMOD trong Editor không thấy trễ (user thử). Thử Android (BlueStacks, máy thật, dung lượng APK): user chọn để sau Đợt 1.

### Đợt 1 (chạy được trong Editor 30/11/2026 — user nghe thử ổn, log không lỗi; chưa thử Android)
- `Audio/FmodRoute.cs` (mới): luật duy nhất mã âm → thư mục / bus / bank / `event:/<thư mục>/<mã>`. Nhạc → Music; giọng đọc → Voice, bank Voice_vi; `ui_*` → UI, bank SFX; còn lại → SFX.
- `Audio/AudioService.cs` viết lại trên FMOD, **giữ nguyên tên hàm công khai**. Thông số từng âm vẫn đọc từ `SoundCatalog` và áp lúc phát (âm lượng + extraDb, lệch cao độ, cooldown, số bản chồng, giọng đọc một kênh, hạ nhạc 4 dB khi đọc, crossfade nhạc, nối bài hoàn chỉnh) — nghe y như bản Unity Audio. Thanh âm lượng Cài đặt → VCA `vca:/Music`, `vca:/SFX`. Có `StudioListener` (hết cảnh báo listener).
- `Loading/SettingsApplyStep.cs`: `AudioService.Create(catalog)`, chờ dữ liệu âm hiệu ứng / giọng đọc nạp xong.
- `Editor/FmodBridge.cs` (mới, menu **Coinpybara ▸ Âm thanh ▸ FMOD: nối dự án + xuất danh mục**): trỏ FMOD Settings tới `.fspro`, xuất danh mục ra `Fmod/Coinpybara/Scripts/coinpybara_catalog.json` (kèm thư mục / bus / bank theo `FmodRoute`).
- `Fmod/Coinpybara/Scripts/coinpybara.js` (menu **Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ**): bus Music / Ambience / SFX / UI / Voice; VCA Music (Music + Ambience), SFX (SFX + UI + Voice); bank Music / SFX / Voice_vi; 42 sự kiện 2D, âm lượng sự kiện 0 dB; nhạc streaming; `mus_minigame` có vùng lặp; sự kiện đã có giữ phần âm bên trong, chỉ sửa chỗ đặt + âm lượng; `event:/ui_tap` (Đợt 0) dời vào thư mục UI. Lưu + build, ghi `ai_report.txt` (không commit).
- `.gitignore`: `.cache`, `.user`, `.unsaved`, `ai_report.txt`, `coinpybara_dir.js` của dự án FMOD.
- Đổi nhỏ cùng lúc (user chốt): tích tắc đồng hồ đặt giá chỉ kêu ở 5 giây cuối lượt của mình.

### Logo + ghi công FMOD (giấy phép FMOD miễn phí; user chốt góc dưới màn Loading, 30/11/2026)
- `LoadingBuilder`: chép `Assets/Plugins/FMOD/images/FMODLogoWhite.png` → `Assets/Sprites/UI/Loading/FMOD_Logo_White.png` (Sprite), đặt góc dưới trái cao 40, mờ 80% — đối xứng số phiên bản góc dưới phải.
- `SettingsPopupBuilder`: "Made with FMOD Studio / by Firelight Technologies Pty Ltd." (chữ 15, nhạt) ngay trên "Phiên bản" ở chân cột trái; ẩn trong ván cùng chân cột. Câu chữ ghi vào `Docs/CauChu_ChoDuyet_30-11.md` mục 19.
- ~~Cần chạy lại: **Coinpybara ▸ Dựng màn Loading + Đăng nhập**, **Coinpybara ▸ Dựng pop-up Cài đặt**.~~ Đã chạy xong ở commit e3d211e và 8e5a79e (Loading.unity có `FmodLogo`, SettingsPopup.prefab có dòng ghi công).

### Còn lại (đợt sau)
- Thử Android: thư viện FMOD trên BlueStacks, bank có trong APK, độ trễ, dung lượng.
- Đợt 4 dọn: `SoundCatalog` còn trỏ tới `AudioClip` → bản build mang cả file âm Unity lẫn bank FMOD (APK nặng gấp đôi phần âm); `MainMixer.mixer`, `AudioMixerBuilder.cs`, ô mixer trên màn Loading.

### Cần làm để chạy
1. Unity: **Coinpybara ▸ Âm thanh ▸ FMOD: nối dự án + xuất danh mục** (xuất lại danh mục có thư mục / bus / bank).
2. FMOD Studio: **Scripts ▸ Reload**, rồi **Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ**.
3. Unity: **FMOD ▸ Refresh Banks** (hoặc chạy lại menu ở bước 1 — menu đó cũng làm mới bank).
   Lần chạy đầu 30/11 game im lặng, log báo thiếu 42 sự kiện + 2 VCA: menu bước 1 mới điền đường dẫn dự án, chưa điền ô **SourceBankPath** (`Fmod/Coinpybara/Build`) — gói FMOD chỉ tự điền ô này khi đổi đường dẫn trong giao diện Edit Settings, ô trống thì Refresh Banks lặng lẽ xoá bộ nhớ đệm, không nạp bank nào. `FmodBridge` nay điền cả ô này và tự gọi Refresh Banks.
4. Unity: chạy từ màn Loading, nghe nhạc menu, nút bấm, một ván với máy (đấu giá, xúc xắc, minigame, thắng), kéo thanh âm lượng trong Cài đặt.

Lần chạy đầu Đồng bộ toàn bộ: 40 sự kiện tạo, `ui_tap` dời, `mus_minigame` lỗi ở `MarkerTrack.addRegion()` (2.03.15 báo "expects arguments: project, markerTrack") → script tạo thẳng `LoopRegion`, chạy lại: giữ 42, lỗi 0.

---

## Phụ lục 63 — Mô hình capy hở mép texture — 30/11/2026

**User báo:** mô hình capy kín nhưng lên hình vẫn hở dọc mép texture. Unity biên dịch kiểm tra 0 lỗi, **chưa chạy thử trong Unity**.

**Gốc:** texture mô hình trong `Assets/Model` do AI sinh — hàng trăm mảnh UV nhỏ sát nhau, chỗ trống giữa các mảnh đã tô kín bằng màu mảnh gần nhất nhưng phần đệm chỉ vài pixel. Chưa builder nào đặt import cho các texture này (mặc định Unity: mipmap bật, nén thường). Capy nhỏ trên màn hình → GPU lấy mipmap thu nhỏ, trộn màu mảnh bên cạnh → vệt sai màu dọc đường nối UV, trông như hở. Nén khối vắt qua hai mảnh khác màu làm rõ thêm. `Capybara_Fish_texture.png` gốc 4096 bị ép 2048 nên đệm còn hẹp hơn. Kèm phát hiện: texture metallic import kiểu màu (sRGB) — sai với ảnh dữ liệu.

**Sửa:** `Editor/ModelTextureFixer.cs` (menu **Coinpybara ▸ Công cụ lẻ ▸ Sửa mép texture mô hình nhân vật**; "Gắn mô hình capy" cũng tự chạy) — mọi texture mà vật liệu Lit trong `Assets/Model` đang dùng: tắt mipmap; texture màu nén chất lượng cao; metallic tắt sRGB. Đổi lại: capy rất nhỏ có thể hơi nhấp nháy (texture mảng màu trơn nên khó thấy); texture màu nén chất lượng cao tốn bộ nhớ hơn (bỏ mipmap bù lại khoảng 25%).

**Cần làm:** chạy menu trên, mở ván / Phòng chờ / Hồ sơ xem capy. Còn vệt thì chụp gửi lại — khi đó có thể do chính mô hình (đường nối hình học) hoặc cần tăng `Capybara_Fish` lên 4096.

**User chạy thử 30/11:** đỡ hẳn, capy Gà vẫn hở một chút — chờ ảnh chụp gần để xem là đường nối hình học hay texture.

**Cập nhật 03/12:** cách tắt mipmap ở trên chỉ là bản tạm. Sau đó user chốt (30/11) bake lại texture lên UV mới có đệm rộng rồi bật lại mipmap (tắt mipmap gây răng cưa, đốm trắng ở capy Gà): công cụ `ModelRebake`, xem **Phụ lục 72**.

---

## Phụ lục 64 — Chơi với máy: gần như không bao giờ chọn được thẻ lúc vào ván — 30/11/2026

**User báo:** gần như chưa lần nào chọn được thẻ lúc vào game. Máy chủ 116/116 test (thêm 1 test cho lỗi này); Unity biên dịch 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 01/12** (bản 481b2504).

**Gốc:** máy chủ mở bốc thẻ Chơi với máy ngay lúc tạo ván (`MatchHost.create` → `startDraw`), tức lúc app vừa gửi `POST /v1/solo`, còn chưa nối WebSocket, chưa dựng sân. 5 s chọn thẻ trôi trong lúc đó; máy chọn sau 0,5–2,5 s. Bảng bốc thẻ hiện ra thì gần hết giờ, máy chủ chọn hộ. Ván online không bị nặng như vậy: chờ cả bàn báo `loaded` ở màn Loading + đệm 1,5 s (Phụ lục 57).

**Sửa:**
- Máy chủ (`matchHost.ts`): Chơi với máy chờ tin `loaded` (hẹn giờ `load`, tối đa `LOAD_WAIT_MS` 60 s như online) rồi mới `startDraw` — 5 s tính từ lúc đó, không cộng đệm. Hướng dẫn không đổi (không bốc thẻ). Bản lưu không đổi.
- Unity (`GameManager.ServerMatchFlow`): Chơi với máy gửi `loaded` khi sân đã dựng xong, ngay trước khi chờ tin `draw` và mở bảng bốc thẻ.
- Test: `solo.test.ts` (hàm mở ván báo `loaded` như app; test mới: chưa báo thì chưa bốc, báo lúc 4 s vẫn đủ 5 s, không báo thì 60 s bốc luôn), `matchHost.test.ts`, kịch bản e2e số 5.

**Cần làm:** ~~deploy máy chủ~~ (đã deploy 01/12, bản 481b2504). Ghi chú: app mới + máy chủ cũ vẫn chạy như trước; app cũ + máy chủ mới thì Chơi với máy chờ 60 s mới bốc. Mỗi lần deploy đưa mọi người đang chơi ra.

---

## Phụ lục 65 — Lưu dữ liệu người chơi trên máy chủ — 01/12/2026

**User chốt:** mức **"Lưu hộ"** (máy tự tính như cũ, máy chủ cất bản sao theo tài khoản); dữ liệu bản cũ **đưa lên một lần**; máy chủ **chỉ kiểm mức 1** (từ chối dữ liệu vô lý, không đối chiếu lý do cộng/trừ — biết là sửa số Ngọc trong giới hạn vẫn lọt). Máy chủ 124/124 test; thử tay trên máy chủ chạy ở máy (GET/PUT/lệch bản/từ chối/không vé đều đúng); Unity biên dịch 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 01/12** (bản 481b2504).

**Lưu gì:** Quýt, Ngọc, đồ, "MỚI", đồ trang bị, gacha (bảo hiểm, số lượt, lịch sử), gói Nạp đã mua, quà ngày, ưu đãi, nhiệm vụ, thành tựu, hạng gần đây, màn Hướng dẫn đã qua + số lần thua, tính năng đã mở, hộp thư. Cài đặt, tên, lời nhắc liên kết vẫn để trên máy.

**Máy chủ:** `GET/PUT /v1/profile` (Server/README.md mục "Hồ sơ lưu hộ"), cất ở `PlayerDO`; kiểm ở `src/game/profile.ts`; danh sách đồ `src/game/profileCatalog.json` (Unity xuất — menu mới **Coinpybara ▸ Công cụ lẻ ▸ Xuất danh sách đồ cho máy chủ**, lưu ShopCatalog / một màn là tự xuất). Mỗi lần ghi tăng `rev`; máy khác cùng tài khoản đã ghi trước → 409, máy này lấy bản máy chủ.

**Unity:**
- `PlayerProfile.Cloud.cs`: đóng gói / ghi đè toàn bộ hồ sơ (PlayerProfile thành `partial`).
- `Account/CloudSave.cs`: tải ở màn Loading (`Loading/CloudSaveStep.cs` — tải xong mới chọn màn hình chính / Hướng dẫn; mất mạng → hộp MẤT KẾT NỐI chung); cứ 2 s so hồ sơ, đổi thì gửi; ra ngoài / tắt game gửi ngay; Đăng xuất gửi nốt rồi mới thoát.
- Khi tải: máy chủ có hồ sơ → lấy bản máy chủ (trừ khi trên máy có thay đổi chưa gửi của đúng tài khoản đó). Máy chủ chưa có → máy chưa từng đồng bộ + phiên có sẵn lúc mở game thì **đưa dữ liệu trên máy lên**; dữ liệu trên máy của tài khoản khác thì xoá, bắt đầu từ 0.
- Tạo tài khoản (Đặt tên) ghi nhận dữ liệu trên máy là của tài khoản mới (`CloudSave.Claim`); Xoá tài khoản bỏ dấu đồng bộ (`CloudSave.Forget`).
- Máy chủ từ chối hồ sơ → log lỗi `[Lưu hộ] Máy chủ TỪ CHỐI hồ sơ`, giữ nguyên trên máy, không gửi lại tới khi hồ sơ đổi.

**Chưa làm:** tải hồ sơ máy khác về giữa lúc đang chơi (409) thì màn đang mở chưa tự vẽ lại số Quýt/Ngọc — mở lại màn mới thấy. Khách xoá game vẫn mất (không có cách đăng nhập lại).

**Cần làm:** ~~deploy máy chủ trước khi build app mới~~ (đã deploy) (app mới + máy chủ cũ: không tải được hồ sơ → kẹt hộp MẤT KẾT NỐI). Thử: mở game có sẵn tiến trình → log `Lần đầu đồng bộ… đưa dữ liệu trên máy lên`; cài lại / máy khác đăng nhập cùng tài khoản → còn đủ Quýt, Ngọc, đồ.

---

## Phụ lục 66 — Mỗi tài khoản chỉ chơi trên một máy — 01/12/2026

**User báo:** cùng một tài khoản đăng nhập được cả trên BlueStacks lẫn Unity Editor. Trước đây chưa làm (Firebase không tự giới hạn; giao diện hộp "Đăng nhập ở máy khác" có sẵn nhưng chỉ menu giả lập gọi). Hai máy cùng chơi thì thay đổi của một máy có thể bị bỏ (Phụ lục 65, lệch bản 409), và vào được hai ván cùng lúc.

**User chốt:** theo HANDOFF Đăng nhập — máy vào sau đẩy máy trước ra; máy trước được **báo ngay**. Máy chủ 128/128 test; thử hai máy trên máy chủ chạy ở máy (máy vào sau → máy trước nhận tin đẩy ra; máy trước lưu hồ sơ → 403; nối lại → bị đẩy); Unity biên dịch 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 01/12** (bản 8191e3be).

**Máy chủ:** `src/game/session.ts` + `PlayerDO` (WS `/v1/session`, khoá `session`); chặn ở worker (`guardedBySession`) — Server/README.md mục "Mỗi tài khoản một máy".

**Unity:**
- `Account/SessionLink.cs`: nhận phiên (mã ngẫu nhiên mỗi lần vào game), giữ kết nối, rớt mạng tự nối lại; bị đẩy ra → ngừng lưu hộ (`CloudSave.Halt`), hộp ĐĂNG NHẬP Ở MÁY KHÁC (`SessionLostWatcher.ShowKicked`).
- `Loading/CloudSaveStep.cs`: nhận phiên trước, rồi mới tải hồ sơ. Không nối được → hộp MẤT KẾT NỐI chung.
- `ServerHttp` / `ServerSocket` gửi mã phiên ở header `X-Coinpybara-Session` (`ServerConfig.SessionId`).
- `CloudSave`: máy chủ trả 403 khi lưu → coi như bị đẩy ra.
- Cài đặt ▸ Đăng xuất / Xoá tài khoản: thôi giữ phiên (`SettingsPopup.GoLoading`).

**Hệ quả:** máy bị đẩy ra **đăng xuất luôn** (user chốt 01/12 — phải đăng nhập lại từ đầu); bấm ĐĂNG NHẬP LẠI → màn Đăng nhập; đăng nhập xong thì máy đó đẩy máy kia ra (máy vào sau thắng). Đang giữa ván bị đẩy → ván vẫn chạy, máy mới vào được hỏi Vào lại. Thay đổi chưa gửi của máy bị đẩy (≤ 2 s) mất.

**Cần làm:** ~~deploy máy chủ~~ (đã deploy 01/12, bản 8191e3be). Ghi chú: app cũ không gửi mã phiên → không bị chặn, nhưng cũng không đẩy được ai. Thử: đăng nhập cùng tài khoản trên BlueStacks rồi Editor → BlueStacks hiện hộp ngay.

---

## Phụ lục 67 — Thêm email: chỉ gắn sau khi xác minh (lỗi 4.10) — 02/12/2026

**Lỗi:** hộp THÊM EMAIL (Cài đặt ▸ Tài khoản) gắn email + mật khẩu vào tài khoản NGAY ở bước 1 (`LinkWithCredential`), rồi mới gửi thư xác minh. Trong lúc chờ, chủ thật của hộp thư (khách gõ nhầm email người khác) bấm Quên mật khẩu, hoặc Đăng nhập Google nếu là Gmail, là vào được tài khoản của khách. Từ Phụ lục 65 tài khoản giữ Quýt, Ngọc, đồ trên máy chủ nên lỗi này thành mất tài khoản thật. Server/README ghi "bắt buộc sửa cùng đợt lưu tiến độ lên máy chủ" nhưng Phụ lục 65 chưa làm.

**User chốt 02/12:** máy chủ gắn sau khi xác minh (bỏ hai cách: máy chủ tự gửi mã 6 số — cần dịch vụ gửi thư + tên miền riêng; bỏ hẳn Thêm email). Đã loại: "xác minh trước rồi mới đổi email" của Firebase — đổi email thì Firebase thu hồi phiên, khách không đăng nhập lại được.

Máy chủ 141/141 test (thêm 13); Unity biên dịch kiểm tra 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 02/12** (bản `959e83a9`); thử trên máy chủ thật: `/v1/health` 200, hai lệnh mới không vé / vé chạy thử `dev:` → 401, GET → 405 (chưa thử với vé thật — cần trong game).

**Cách làm** (chi tiết: Server/README mục "Gắn email"):
1. Bước 1 TIẾP TỤC → `POST /v1/account/email/start`: máy chủ tạo **tài khoản tạm** Firebase mang email đó (uid `mailcheck_…`, mật khẩu ngẫu nhiên), đăng nhập vào nó rồi nhờ Firebase gửi thư xác minh — mẫu thư tiếng Việt sẵn có, miễn phí. Tài khoản người chơi chưa đổi gì.
2. Người chơi bấm link trong thư.
3. Bước 2 XÁC MINH → `POST /v1/account/email/finish`: tài khoản tạm đã xác minh và còn nguyên (chủ thật của email chưa đặt lại mật khẩu / đăng nhập Google vào nó) thì máy chủ xoá nó rồi gắn email (đã xác minh) + mật khẩu vào tài khoản người chơi. App đăng nhập lại ngay bằng email + mật khẩu (đặt mật khẩu làm Firebase thu hồi phiên cũ), gửi quà liên kết nếu là khách.
- Lượt chờ sống 24 giờ (tính lại mỗi lần Gửi lại thư); hẹn giờ của `PlayerDO` dọn tài khoản tạm khi hết hạn. Xoá tài khoản dọn luôn.
- Đóng hộp ở bước 2 = chưa liên kết. Bấm link rồi mở lại THÊM EMAIL, gõ lại email + mật khẩu → máy chủ thấy đã xác minh, gắn luôn (không gửi thư nữa).

**Máy chủ:** `src/game/emailLink.ts` (mới), `test/emailLink.test.ts` (mới — Firebase giả có trạng thái), `do/playerDO.ts` (khoá `emailLink`, `alarm`, `wipe` dọn tài khoản tạm), `index.ts` (hai đường mới, chỉ nhận vé ở header, chặn máy sai phiên), `do/common.ts` + `wrangler.jsonc` (biến `FIREBASE_WEB_API_KEY` — mã khoá web công khai, lấy từ `google-services.json`).

**Unity:**
- `Account/FirebaseAccountService.cs`: `LinkEmail` gọi máy chủ (bước 1), `ConfirmLinkEmail` mới (bước 2 + đăng nhập lại + quà). Bỏ `HasUnverifiedEmail` và đường gắn thẳng.
- `Account/IAccountService.cs`: thêm `ConfirmLinkEmail`; `AuthResult.linked` (email đã xác minh từ trước → gắn luôn ở bước 1).
- `Settings/LinkEmailDialog.cs`: XÁC MINH gọi `ConfirmLinkEmail` (trước là `CheckEmailVerified`); Gửi lại thư gọi lại bước 1; email bị chiếm → về bước 1 báo đỏ; hết hạn → "Link xác minh đã hết hạn. Bấm Gửi lại thư nhé"; sự kiện `Attached` thành `LeftUnverified`.
- `Settings/SettingsPopup.cs`: đóng hộp ở bước 2 → "Bấm link trong thư, rồi mở lại THÊM EMAIL để hoàn tất liên kết và nhận quà".
- `Net/ServerHttp.PostBearer` gửi kèm mã phiên máy.
- `Account/LocalAccountService.cs` (bản giả): theo hai bước như bản thật. (File này bỏ hẳn ở Phụ lục 68.)
- Không có builder nào đổi, không cần chạy menu.
- Câu chữ mới 20–21 ghi vào `Docs/CauChu_ChoDuyet_30-11.md`.

**Chưa làm:** tài khoản đã lỡ gắn email chưa xác minh theo cách cũ không được tự gỡ lúc mở game (gỡ bằng quyền quản trị có thể làm Firebase thu hồi phiên của khách — khách không đăng nhập lại được). Gắn lại (đúng email đó hoặc email khác) là hết lỗi.

**Cần làm:**
1. ~~Deploy máy chủ~~ (đã deploy 02/12, bản `959e83a9`). App cũ vẫn gắn email theo cách cũ (không gọi lệnh mới) — chỉ bản app mới mới an toàn.
2. Thử (cần một hộp thư thật):
   - Khách ▸ Cài đặt ▸ Tài khoản ▸ Email → gõ email + mật khẩu → TIẾP TỤC → có thư. Firebase Console ▸ Authentication: có người dùng `mailcheck_…` mang email đó; tài khoản khách chưa có email.
   - Bấm XÁC MINH khi chưa bấm link → "Email chưa được xác minh…". Bấm link rồi XÁC MINH → hộp đóng, pop-up quà liên kết; Console: `mailcheck_…` mất, tài khoản khách có email (đã xác minh).
   - Đăng xuất, đăng nhập lại bằng email + mật khẩu → đúng tài khoản cũ, còn đủ Quýt, Ngọc.
   - Đóng hộp ở bước 2, bấm link trong thư, mở lại THÊM EMAIL gõ lại → gắn luôn, không có thư mới.
   - Gõ email của một tài khoản Coinpybara khác → "Email này đã thuộc một tài khoản Coinpybara khác".

---

## Phụ lục 68 — Bỏ bản giả tài khoản; bảo trì / bắt buộc cập nhật / email hỗ trợ do máy chủ báo — 02/12/2026

**User yêu cầu 02/12:** bỏ bản giả, game đã chạy hết trên máy chủ thật. **User chốt:** bảo trì + bắt buộc cập nhật do máy chủ báo qua `/v1/health` (bỏ hai cách: bỏ hẳn tới khi phát hành; Firebase Remote Config); email hỗ trợ cũng do máy chủ trả cùng `/v1/health` (bỏ hai cách: hằng số trong code; bỏ câu email).

Máy chủ 144/144 test (thêm 3); Unity biên dịch kiểm tra 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 02/12** (bản `3d4f4472`) với `SUPPORT_EMAIL` = phunb11052006@gmail.com (user đưa 02/12), hai biến kia trống; `/v1/health` trên máy chủ thật trả `{ ok, time, supportEmail }`.

**Lỗi thật đi kèm:** chuỗi giữ chỗ của cấu hình giả đang hiện cho người chơi thật — tài khoản bị vô hiệu trên Firebase thì hộp TÀI KHOẢN BỊ KHOÁ (Loading, Đăng nhập, Cài đặt) ghi "Cần hỗ trợ, gửi email tới [EMAIL HỖ TRỢ] kèm ID này." ("[NGÀY]" chỉ hiện qua đường giả lập). Nay không có email thì bỏ câu "Cần hỗ trợ…"; không có ngày thì không ghi "tới …" (tài khoản khoá trên Firebase không có ngày).

**Đã bỏ:**
- `Account/LocalAccountService.cs` (tài khoản giả + dữ liệu thử `capy@gmail.com`…), `Account/FakeAuthConfig.cs`, `Account/FakeAuthConfigLink.cs`, `Assets/Data/FakeAuthConfig.asset`, `Assets/Resources/FakeAuthConfigLink.asset` (không scene / prefab nào tham chiếu).
- Menu **Coinpybara ▸ Giả lập** (`Editor/AuthSimulationMenu.cs`): "Đăng nhập ở máy khác" nay có thật (Phụ lục 66), "Xoá phiên đăng nhập" chỉ xoá phiên của tài khoản giả.
- Giả lập mất mạng / bảo trì / cập nhật / bị khoá của cấu hình giả; `FirebaseAccountService.SimulateSessionLost` và sự kiện `IAccountService.SessionLost` (chỉ menu Giả lập phát) cùng chỗ đăng ký ở `SessionLostWatcher`.
- `LoginBuilder.EnsureConfig` (Dựng màn Loading + Đăng nhập không tạo asset giả nữa).

**Chuyển chỗ:** tên mặc định "Người chơi" → `AuthText.DefaultName`; nút / ô Apple chỉ hiện trên iOS → `AuthText.AppleAvailable` (bỏ "giả iOS"); Góp ý → `Account/LocalFeedbackService.cs` (cách chạy giữ nguyên: vẫn chỉ ghi file trên máy người chơi).

**Mới:**
- Máy chủ: `src/game/status.ts` + `test/status.test.ts`; `/v1/health` trả thêm `maintenanceUntil`, `minAppVersion`, `supportEmail` từ biến `MAINTENANCE_UNTIL`, `MIN_APP_VERSION`, `SUPPORT_EMAIL` trong `wrangler.jsonc` (trống = tắt). Cách dùng: Server/README mục "Bảo trì, bắt buộc cập nhật, email hỗ trợ".
- Unity: `Net/ServerStatus.cs` giữ ba giá trị đó. `Net/ServerClock.cs` ghi chúng cùng lúc lấy giờ, và gọi `Sync` lúc đang hỏi thì chờ chung lượt đang chạy. `FirebaseAccountService.Run` xét bảo trì / cập nhật trước mỗi lệnh đăng nhập (dùng lại kết quả đọc trong 3 giây — lúc mở game bước giờ máy chủ và bước đăng nhập chạy song song nên chỉ một lượt gọi); không hỏi được → mất mạng. So phiên bản: `ServerStatus.CompareVersions` (từng đoạn số).
- `.meta` của hai file mới tạo sẵn (khỏi lệch GUID giữa hai máy như `ModelRebake.cs.meta` lúc pull 02/12).

**Không cần chạy lại menu.** Mở Unity sẽ thấy menu Giả lập biến mất.

**Chưa làm thật (không phải bản giả để xoá):** Góp ý chỉ ghi trên máy người chơi; kiểm tên trùng luôn "còn trống"; các đường link Điều khoản / Bảo mật / Hỗ trợ / cửa hàng (`LegalLinks`) còn trống.

**Cần làm:** bật bảo trì / bắt cập nhật thì sửa biến rồi deploy. Thử: đặt `MAINTENANCE_UNTIL` = "15:00" rồi `npm run dev`, trỏ app vào máy chủ trên máy, mở game → hộp MÁY CHỦ ĐANG BẢO TRÌ; xoá biến, THỬ LẠI → vào game. Tương tự `MIN_APP_VERSION` = "9.0" → hộp CÓ BẢN MỚI.

## Phụ lục 69 — Rà lỗi 02/12, Đợt A: tài khoản & phiên — 02/12/2026

**Bối cảnh:** đợt rà lỗi 02/12 (132 tác tử, đọc code) ra 49 lỗi mới + 43 mục đã biết còn mở. User chốt cách xử lý từng mục: `Docs/ChotLoi_02-12.md` (báo cáo đầy đủ: `Docs/BaoCao_RaLoi_02-12.md`). Thứ tự làm: A → B → C → D → E → F, rồi dự án "máy chủ giữ dữ liệu" (bỏ Lưu hộ — user chốt 02/12, nên lỗi đồng bộ #2, #3, #20–#23 không sửa riêng). Phụ lục này là Đợt A.

Máy chủ 152/152 test (thêm 8); Unity biên dịch kiểm tra 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 02/12** (bản `16847776`, user đồng ý; từ 02/12 user cho deploy không cần hỏi).

**Máy chủ (`Server/worker`):**
- **Chốt chặn chung** (`src/game/gate.ts`, mới — #34, K22, K24): bảo trì (`MAINTENANCE_UNTIL`) → mọi đường trừ `/v1/health` trả 503 `maintenance`; app gửi `X-Coinpybara-Version` thấp hơn `MIN_APP_VERSION` (hoặc không gửi) → 426 `update`; tài khoản bị khoá trên Firebase → 403 `banned` (hỏi Firebase lúc nhận phiên, các lệnh cần phiên hỏi lại mỗi 10 phút — `PlayerDO.accountDisabled`, `firebaseAdmin.lookupDisabled`); thiếu / sai mã phiên → 403 `kicked`. WebSocket: nhận rồi đóng ngay bằng mã riêng 4503 / 4426 / 4423 / 4409 kèm tin `{ t: <lỗi> }` (trước đây bắt tay hỏng, app chỉ thấy 1006 rồi nối lại vô ích — #24).
- **Bỏ đường cho app cũ** (K24): `POST /v1/rooms`; `?token=` chỉ nhận khi `DEV_AUTH=1` (test e2e — WebSocket của Node không đặt được header); thiếu mã phiên chỉ cho qua khi `DEV_AUTH=1`. `e2e/run.mjs` mở phòng qua WS `/v1/rooms/new`. **APK cũ (BlueStacks) không chơi online được nữa — phải cài bản mới.**
- **Gắn email** (`src/game/emailLink.ts`): hạn chờ **30 phút** (user chốt, trước 24 giờ) tính từ lần gửi thư gần nhất, người khác đọc mốc này qua `lastLoginAt` của tài khoản tạm (#30); Firebase báo `INVALID_EMAIL` → `invalid_email` (#28); chỉ ghi `verified` sau khi xoá xong tài khoản tạm, lần thử lại vẫn kiểm "còn nguyên" (#29). Tối đa **5 thư / giờ** mỗi tài khoản, đếm lưu ở `PlayerDO` (khoá `emailSends`, `rateLimit.slidingAllow` — K4).
- Test mới: `test/gate.test.ts`; thêm vào `emailLink.test.ts` (#28, #29 ×2, #30), `guard.test.ts` (K4).
- Tài liệu: Server/README (mục Mỗi tài khoản một máy, Vé, Chốt chặn, Gắn email, Bảo trì, Đã biết: #1, #27, app cũ đứng sân 60 s); sửa luôn #40 (README + chú thích `matchHost.ts`: Chơi với máy có chờ load 60 s) và K9 (không dùng deploy từng phần).

**Unity:**
- `Account/ServerRefusal.cs` (mới): một chỗ xử lý lời từ chối chung. `ServerHttp` (mọi lệnh) và `ServerSocket` (mọi kết nối) gọi vào trước khi trả kết quả cho bên dùng: `kicked` → `SessionLink.KickedByServer`; `maintenance` / `update` / `banned` → về màn Loading, **giữ đăng nhập** (user chốt lại 02/12: khách bị đăng xuất là mất hẳn tài khoản), màn Loading hỏi lại máy chủ rồi hiện hộp tương ứng. Mọi yêu cầu gửi kèm `X-Coinpybara-Version`.
- **Bị đẩy ra → về thẳng màn Loading** (#4–#6, `SessionLostWatcher` viết lại): không hiện hộp đè lên màn đang ở nữa (hộp nằm trong scene, đổi scene là mất). Gỡ Phòng chờ / màn ghép thì lệnh rời phòng / huỷ ghép đi được vì CHƯA đăng xuất; ván online `Suspend` (không Rời ván); gỡ lớp mờ "bày lại bàn". Màn Loading thấy `KickedPending` thì chỉ hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC; bấm ĐĂNG NHẬP LẠI mới đăng xuất → màn Đăng nhập. Đang ở chính màn Loading mà scene đích đã nạp dở (không huỷ được): cho scene đích hiện rồi bật về ngay. `GameManager`: không Dựng lại bàn và không báo "Chưa vào được ván" khi đang về Loading.
- `FirebaseAccountService`: #7 — trước khi gắn email ghi `coinpybara.link.emailInProgress`; mở lại game mà vé khách đã bị thu hồi → hết phiên, màn Đăng nhập báo "Tài khoản đã gắn email … Hãy đăng nhập bằng email này nhé." (quà liên kết mất ở khe này để dự án máy chủ). #8 — hộp TÀI KHOẢN BỊ KHOÁ lấy ID trước khi đăng xuất; ở màn Đăng nhập ghi cách đăng nhập + email (`AuthResult.bannedWho`, `NoticeDialog.ShowBanned(who, …)`). #25 — bị đẩy ra lúc máy chủ đang gắn email thì không tự đăng nhập lại. #26 — mọi chỗ tự đăng xuất trong ResumeSession đều ngắt phiên + dừng lưu hộ (`SignOutHere`). #32 — Đăng ký, TÔI ĐÃ XÁC MINH, BẮT ĐẦU cũng xét bảo trì / bắt cập nhật.
- `ServerClock`: đọc `/v1/health` không tự đổi chữ thành ngày giờ (#33).
- `LinkEmailDialog`: số lượt mở hộp, bỏ trả lời của lần mở trước (#31).

**Câu chữ mới chờ duyệt:** `Docs/CauChu_ChoDuyet_30-11.md` câu 22, 23 (+ câu 20 đổi "24 giờ" thành "30 phút"), kèm chữ cho mẫu thư xác minh (#27).

**Không cần chạy lại menu.**

**Cần làm:**
1. ~~Deploy máy chủ~~ (đã xong). APK cũ không vào được Phòng chờ / ghép bàn / Chơi với máy (thiếu mã phiên).
2. Sửa mẫu thư xác minh trên Firebase Console (#27, chữ ở CauChu câu 22–23 phần dưới).
3. Chạy thử trong Unity: đăng nhập cùng tài khoản ở Editor + máy thứ hai lúc Editor đang ở Phòng chờ / giữa ván / màn Loading → Editor về Loading, hộp ĐĂNG NHẬP Ở MÁY KHÁC, phòng không giữ ghế ma; bật `MAINTENANCE_UNTIL` trên máy chủ chạy trên máy (`npm run dev`) lúc đang ở màn hình chính → về Loading, hộp BẢO TRÌ, vẫn đăng nhập.

## Phụ lục 70 — Rà lỗi 02/12, Đợt B: Phòng chờ, ghép bàn, ván online, Hướng dẫn — 02/12/2026

Theo `Docs/ChotLoi_02-12.md` (user chốt từng mục). Máy chủ 156/156 test (thêm 4); Unity biên dịch kiểm tra 0 lỗi; **chưa chạy thử trong Unity**. **Đã deploy 02/12** (bản `5de4e1bc`).

**Sửa lỗi trong Đợt A (phát hiện khi làm Đợt B):** mã đóng WebSocket "tài khoản bị khoá" đổi 4403 → **4423** — 4403 vốn là mã Phòng chờ / ván dùng cho "không vào được" (Full, Kicked, không ngồi trong ván), app sẽ hiểu nhầm thành bị khoá. Bản Đợt A (`16847776`) dùng 4403 chỉ sống tới lần deploy này.

**Máy chủ:**
- **#15** Phòng nhớ vé ghép của cả phòng (`RoomState.ticket`); người có ghế nối lại lúc đang ghép thì được gửi lại `goMatchmaking`. XUẤT PHÁT đủ ghế: phòng giữ thêm 60 s (`goneMatch`, `GONE_MATCH_KEEP_MS`) để gửi lại `goMatch` đúng ghế cho người lỡ tin, rồi giải tán.
- **#49** App nối lại phòng bằng `?rejoin=1`; người không còn ghế (vừa rời bằng HTTP) thì `NotFound`, không thành "ghế ma".
- **#16** Ghép bàn nhớ lúc HUỶ GHÉP gần nhất của từng người; tin `queue` trên kết nối mở trước lần huỷ bị bỏ (đóng kết nối đó). Lúc mở kết nối lấy từ attachment (sống qua lúc Durable Object ngủ đông).
- **K35** (lỗi 3.7) Tạo ván trước khi báo `match`; hỏng (thử 2 lần) → `Matchmaker.matchFailed`: bàn + vé về tìm tiếp, `requeued`, không khoá ai, bỏ tin `match` / `roomMatched` của ván hỏng.
- **#41** `POST /v1/matches/{id}/leave` (`MatchDO.leaveBy`).
- **#47** Ảnh chụp ván: `players[i].everJailed`. Kèm (cho Đợt C, #38): `auction.startBid`.
- **#18** Phòng từ chối XUẤT PHÁT vì có người bị khoá: tin `error` kèm `uid`, `ban`.
- Test mới: room (#15 ×2, #49), matchmaker (K35).

**Unity:**
- **#16** `NetMatchmakingService`: kết nối đã bỏ thì không gửi gì khi mở xong.
- **#49** `NetRoomService.Connect` (nối lại) gửi `?rejoin=1`.
- **#18** Tìm ván bị từ chối vì khoá → câu khoá có sẵn kèm thời gian còn lại (`OnlineMenu`, nhánh SelfNotReady). Phòng chờ: sự kiện mới `IRoomService.Notice` → thông báo nhỏ; là chính mình thì câu khoá + "Mở lại sau", ghi mức khoá vào `NetMatchmakingService.NoteBan`.
- **#48** `MatchBan.untilMs` + `Left` so với giờ máy chủ (`ShopClock.TryNowMs`, mới).
- **#17** Phòng chờ nhận tin vào ghép / vào ván khi đang mở Kho đồ: tự đóng Kho đồ (`InventoryScene.Close`), đóng Hồ sơ (`ProfilePopup.CloseIfOpen`, mới).
- **#14** Lớp mờ "bày lại bàn": gỡ hộp chữ bằng `DestroyImmediate` trước khi nhân bản.
- **#39** Vào lại ván từ Loading: chạy hộp ĐANG ĐƯA BẠN VỀ BÀN xong mới `ReportLoaded` (mở phiên + báo `loaded`), chờ hiện trạng rồi vào sân.
- **#41** `MatchSession.Leave`: kết nối chưa mở thì rời bằng HTTP.
- **#47** `GameManager` đọc `everJailed` của ghế mình → `QuestGameTracker.MarkHumanJailed` (mới).
- **#19** Màn Hướng dẫn bắt buộc 1–3: lỗi máy chủ / ván không còn → hộp "CÓ LỖI XẢY RA — Có lỗi xảy ra. Đang vào lại màn chơi…" 2 giây rồi `TutorialManager.LoadLevel` (qua Loading) đúng màn; không có nút về màn hình chính (`GameManager.GoHome`, `InForcedTutorial`).
- **K8** Gốc lỗi đồng hồ chạy dưới bảng BẮT ĐẦU: `TutorialManager` mở bảng SAU `StartSoloMatch`, mà ván mở sẵn ở Loading thì `SoloMatch.OpenOrTake` trả ván ngay trong cùng lời gọi → bảng hỏi + đồng hồ chạy trước khi có bảng, `WaitWhilePopupOpen` không thấy gì để chờ. Nay mở bảng BẮT ĐẦU trước khi nhận ván.
- **K7** `IAccountService.SuggestedName` (tên tài khoản Google / Facebook đang gắn); mở lại game giữa màn Đặt tên thì điền sẵn.
- **K3** `Editor/OnlineBuilder.cs`: thẻ Chơi với máy "Đấu {n} máy ngay, không chờ ghép."

**Câu chữ:** CauChu câu 18 (đã chốt), 24, 25 (mới).

**Cần chạy lại menu:** **Coinpybara ▸ Dựng giao diện online** (câu thẻ Chơi với máy — K3).

**Cần thử trong Unity:** màn Hướng dẫn 1–3 (thanh thời gian không bị trừ dưới bảng BẮT ĐẦU — K8); tắt mạng / dừng máy chủ giữa màn bắt buộc → hộp "Có lỗi xảy ra" rồi vào lại màn (#19); Phòng chờ: khách mở Kho đồ rồi chủ XUẤT PHÁT (#17); rời game ≥ 3 s giữa ván online rồi quay lại (#14 lớp mờ không chữ); tắt app giữa ván online, mở lại (#39 đủ giờ bốc thẻ / đặt giá).

## Phụ lục 71 — Rà lỗi 02/12, Đợt C: FMOD (6 lỗi + Đợt 3 + Đợt 4) — 02/12/2026

Theo `Docs/ChotLoi_02-12.md` + quyết định FMOD đã chốt (dời hẳn phần trộn sang FMOD; Tension = hiệu ứng trên nhạc ván; KHÔNG làm snapshot pop-up; hạ nhạc cho âm lớn chờ chơi thử; giữ hạ nhạc khi đọc, chuyển sang sidechain). Unity biên dịch kiểm tra 0 lỗi; script FMOD chạy không giao diện (`fmodstudiocl`) trên bản sao dự án hai lần liền (không nhân đôi gì) rồi trên dự án thật: 42 sự kiện giữ nguyên phần âm, sửa thông số, build bank xong. **Chưa chạy thử trong Unity, chưa nghe thử, chưa thử Android.**

**Dự án FMOD (`Fmod/Coinpybara/Scripts/coinpybara.js`, đã chạy trên dự án thật — Metadata + bank `Build/Desktop` đổi):**
- Thông số từng âm vào sự kiện: âm lượng = `volumeDb`; lệch cao độ ±% → Random modulator trên cao độ (độ rộng 2·12·log2(1+%) nửa cung, vd ±4% → 1,36 st); cooldown (ms); số bản chồng (`maxVoices`, cướp bản cũ nhất); giọng đọc 1 bản.
- Nhạc: AHDSR trên âm lượng (−80 dB → 0 → −80 dB), lên / tắt dần = `endCrossfade` (mus_menu, mus_game_base 2 s; mus_minigame 0,5 s).
- **Tension** (mus_game_base, tham số 0–1 dùng preset `parameter:/Tension`): HighpassSimple 10 → 300 Hz + Gain 0 → +2 dB, sau fader của sự kiện.
- **Hạ nhạc khi đọc:** Sidechain ở CUỐI chuỗi hiệu ứng bus Voice (sau fader → tắt Hiệu ứng âm thanh thì nhạc không bị hạ — #37) → Compressor bus Music (ngưỡng −30 dB, tỉ lệ 1,35, vào 100 ms, ra 500 ms — ước chừng hạ ~4 dB, cần nghe chỉnh).
- Chạy được không giao diện: `syncAll({ headless: true })`, menu FMOD Studio bọc try (fmodstudiocl không có menu).
- Tên tham số của sự kiện nằm ở `preset.presetOwner.name` (ParameterPreset) — ghi lại cho lần sau.

**Unity:**
- `Audio/AudioService.cs` viết lại: không áp âm lượng / cao độ ngẫu nhiên / cooldown / số bản chồng / hạ nhạc nữa (FMOD lo). Nhạc: một bản đang phát, đổi bài = bản cũ `stop(ALLOWFADEOUT)` + bản mới `start` — không bản nào bị bỏ quên (#9). Bài hoàn chỉnh vẫn nối lại từ đầu lúc còn `endCrossfade` giây (crossfade bằng AHDSR). `PopMusic(fade, fallbackId)`: chưa nhớ bài thì phát nhạc ván (#10). `SetTension` (đi tới đích ~0,4 s). `TryCreate`: FMOD lỗi → gỡ RuntimeManager hỏng (để khởi tạo lại được), chạy không tiếng, thử lại lúc quay lại app (#36).
- `Loading/SettingsApplyStep.cs`: thử khởi tạo FMOD 3 lần cách 1 s, rồi chạy tiếp (#36). Bỏ tham số mixer.
- `Audio/UiClickHook.cs` (mới) + `UiClickSound`: tiếng bấm là thành phần riêng trên nút (IPointerClickHandler), `RemoveAllListeners` của code bảng không xoá được nữa (#35).
- `Audio/MatchAudio.cs`: sự kiện tự tạo khi bày lại bàn không phát tiếng (`Silence`), giá sàn từ ảnh chụp (`RestoreAuctionFloor`) (#38); dựng lại bàn giữa minigame → `ResumeMinigame` (#10); Tension = 1 ở 5 giây cuối lượt đặt giá của mình (cùng tiếng tích tắc), về 0 khi có người đặt giá / hết phiên / hết lượt / hết ván; xu bay cao dần nửa cung mỗi đồng, tối đa 7 (K14, `CoinFlowView`).
- `Core/GameManager.cs`: đánh dấu sự kiện bày lại bàn, đọc `auction.startBid`, phát hiện minigame đang mở trong ảnh chụp.
- `SoundCatalog`: thêm `clipPaths` (đường dẫn file, chỉ Editor). Xuất sang FMOD tự chuyển ô `clips` (AudioClip) → `clipPaths` rồi xoá ô cũ — danh mục không còn trỏ AudioClip nên APK không mang WAV (K10). Bỏ `SoundDef.Pick`.
- `Editor/FmodBridge.cs`: menu mới **Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build** (xuất danh mục → chạy `fmodstudiocl -script` với coinpybara.js → đọc `ai_report.txt` → Refresh Banks → tắt Unity Audio → kiểm tra sự kiện) và **Kiểm tra sự kiện FMOD** (K11). Tìm `fmodstudiocl.exe` ở Program Files (đặt khác thì EditorPrefs `Coinpybara.FmodStudioCl`).
- Đã xoá: `Assets/Audio/MainMixer.mixer`, `Editor/AudioMixerBuilder.cs` (+ .meta); ô `audioMixer` của LoadingScreenController và dòng gán trong LoadingBuilder (K10).

**Cần làm (user):**
1. Mở Unity, chạy **Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build** (đóng FMOD Studio nếu đang mở dự án): chuyển danh mục sang `clipPaths`, làm mới bank trong `StreamingAssets`, tắt Unity Audio, kiểm tra sự kiện (Console phải báo "đủ 42 sự kiện").
2. Chạy lại **Dựng màn Loading + Đăng nhập** (ô mixer đã bỏ — không chạy cũng chạy được, chỉ để scene sạch).
3. Nghe thử: nhạc menu → vào ván (lên dần 2 s), minigame ↔ nhạc ván, hết ván (nhạc tắt dần 2 s, `game_win` sau 0,6 s — nếu thấy đè thì báo), giọng đọc hạ nhạc (~4 dB), 5 giây cuối lượt đặt giá của mình (nhạc căng: bớt trầm, to hơn), tắt Hiệu ứng → nhạc không bị hạ khi đọc, nút trong ván có tiếng bấm, xu nhiều đồng cao dần.
4. Thử Android (BlueStacks + máy thật) khi tiện.

## Phụ lục 72 — Đợt D: công cụ Editor (03/12/2026)

Theo `Docs/ChotLoi_02-12.md` Đợt D. Chỉ đổi code Editor và một script đo; **chưa chạy thử trong Unity**.

### Công cụ Bake lại texture mô hình nhân vật (8 lỗi: #11, #12, #13, #42–#46)

Nền: texture AI có hàng trăm mảnh UV sát nhau. Tắt mipmap (Phụ lục 63) thì capy Gà bị răng cưa, bật mipmap thì hở mép; user chốt 30/11 sửa tận gốc bằng cách trải lại UV có đệm rộng rồi bake texture sang UV mới (`Assets/Editor/ModelRebake.cs`, `ModelTextureFixer.cs`). Đợt này sửa 8 lỗi của công cụ:
- Lấy UV gốc **sau khi** trải UV mới: hết lỗi `Mesh.uv4 is out of bounds`, bake chạy được.
- **Gắn mô hình capy** không tắt mipmap ảnh `*_texture_baked` nữa.
- FBX khai báo phụ thuộc vào ảnh bake và file mã băm, nên máy kia pull về sẽ tự import lại FBX. Phiên bản bộ xử lý import đổi 1 → 2.
- Tự kiểm màu trước khi ghi ảnh. Đổi vật liệu hỏng thì xoá ảnh vừa ghi (không để file dở dang).
- Nhận thư mục mô hình khi có ảnh gốc **hoặc** ảnh bake; tên FBX phải trùng tên thư mục.
- File mới `<tên>_texture_baked.uvhash` lưu mã băm bố cục UV. Thay FBX mà chưa bake lại thì Console cảnh báo.
- Thiếu ảnh gốc thì báo lỗi rõ và giữ ảnh bake cũ.
- Câu log của menu **Sửa mép texture mô hình nhân vật** không còn nhắc `ModelUvInset` (không tồn tại).

**Cần làm (user):** chạy **Coinpybara ▸ Công cụ lẻ ▸ Bake lại texture mô hình nhân vật** (mong đợi Console báo "Bake lại 6 mô hình"), rồi **Gắn mô hình capy**, xem capy Gà. Commit cả `*_texture_baked.png`, `*.uvhash`, `.meta` và `Material.001.mat`.

(Chú thích đầu `ModelRebake.cs` đã sửa "Phụ lục 65" → "Phụ lục 72".)

### K5: .meta của FigmaSkin đổi qua lại giữa hai máy

**Nguyên nhân:** số thập phân viết theo ngôn ngữ của máy (máy này dấu chấm, máy kia nghi dấu phẩy) đi vào mã băm của khoá ảnh vẽ. Hai máy ra hai mã khác nhau nên mỗi lần chạy lại vẽ lại ảnh và ghi lại `.meta`. Ví dụ `LgBack72.png.meta`: `b8372819…` ↔ `426120…` qua các commit 560c762 / e3d211e / 8e5a79e.

**Sửa:**
- `FigmaSkin.cs` định dạng số cố định (`InvariantCulture`). Các khoá `BakePixels` ở `CharacterBuilder`, `OnlineKit`, `ShopSkin`, `TurnDrawBuilder`, `AchievementBuilder` cũng vậy.
- Khoá bóng huy hiệu ở `AchievementBuilder` dùng mã băm nội dung file thay vì giờ sửa file (giờ sửa đổi mỗi lần checkout).

**Hệ quả:** máy này không vẽ lại gì. Ảnh `AchEmblem*` / `Blur_*` vẽ lại một lần ở lần chạy **Dựng màn Thành tựu** tới. Máy kia lần đầu chạy sẽ ghi `.meta` về đúng giá trị đã commit (hoặc `git checkout` các `.meta` đó).

### K29: log đo nhịp diễn sự kiện

- `Assets/Scripts/Core/PacingProbe.cs` (mới) + `GameManager.PlayTimed` bọc `Play(MatchEvent)`. Chỉ chạy trong Editor và bản development.
- Mỗi sự kiện in `[Nhip] <Loại> <ms> ms (pacing.ts: <ước tính> ms)`. Sự kiện dựng lại bàn, Hướng dẫn, app mất tiêu điểm ghi `[BỎ QUA: …]` và không tính.
- Hết ván in TÓM TẮT theo loại: số lần, trung bình, lớn nhất.
- Bảng ước tính trong `PacingProbe.Estimate` chép từ `Server/worker/src/game/pacing.ts` — **sửa `pacing.ts` thì sửa theo**.

**Cần làm (user):** chơi vài ván online rồi gửi log. Editor: lọc `Nhip` trong Console hoặc `Editor.log`. BlueStacks bản development: `HD-Adb.exe logcat -s Unity | findstr Nhip`. Từ log mình chỉnh `pacing.ts`.

### Ghi bù tài liệu (rà lỗi 02/12, mục 4 số 13)

- Commit 8e5a79e dời dòng chữ "Gặp sự cố khi đăng nhập?" ở màn Đăng nhập xuống **giữa đáy** vì logo FMOD (góc dưới trái) đè lên (`LoginBuilder.cs`).
- Menu **Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ** (`Editor/CardRounding.cs`, user chốt 23/11): bo góc 7% chiều rộng ảnh thẻ trong `Assets/Resources/Cards` rồi ghi sang `Assets/Resources/CardsRounded` (`CardDatabase` đọc thư mục này). Chạy lại menu khi đổi ảnh thẻ gốc.

## Phụ lục 73 — Đợt F: tên không trùng, góp ý lên máy chủ, Lịch sử đấu (03/12/2026)

Theo `Docs/ChotLoi_02-12.md` Đợt F. Máy chủ `npm test` 181/181, C# kiểm biên dịch 0 lỗi. **Chưa deploy, chưa chạy thử trong Unity.**

### K19: tên không trùng

User chốt 03/12: **giống hệt từng chữ mới tính là trùng** — "Capy Lười", "capy lười", "Capy Luoi" là ba tên khác nhau (game không có gì để giả danh). Chỉ cắt khoảng trắng hai đầu và chuẩn hoá Unicode NFC (cùng chữ gõ bằng hai bộ gõ khác nhau vẫn là một).
- Máy chủ: Durable Object mới `NameRegistryDO` (`src/do/nameRegistryDO.ts`, logic `src/game/names.ts`) giữ bảng tên ↔ tài khoản. Lệnh `POST /v1/name/check` (báo sớm, không giữ chỗ) và `POST /v1/name/claim` (giữ chỗ; tên của người khác → `taken`). Đổi tên thì trả tên cũ; xoá tài khoản thì trả tên.
- Tài khoản cũ: lúc nhận phiên, máy chủ tự ghi tên hiện tại vào danh bạ nếu còn trống; đã có người giữ thì vẫn giữ tên (không bắt đổi).
- App: `FirebaseAccountService.CheckName` hỏi máy chủ; `Rename` và tạo nhân vật giữ chỗ ở máy chủ trước rồi mới lưu Firebase. Hộp Đổi tên chờ 0,45 s sau lần gõ cuối mới hỏi, hiện "Đang kiểm tra tên…".
- Đã biết: mất mạng thì ô tên vẫn hiện "Dùng được tên này" (không hỏi được máy chủ); bấm Lưu mới báo mất mạng / tên đã có người dùng.

### K20: góp ý gửi lên máy chủ

User chốt 03/12: đọc góp ý bằng lệnh trên máy tính.
- Máy chủ: `POST /v1/feedback` cất vào Durable Object `FeedbackBoxDO`; mỗi tài khoản tối đa 1 góp ý / 60 s và 5 / 24 giờ (quá thì `too_many`). `GET /v1/admin/feedback` cần mật mã `ADMIN_TOKEN` (secret của worker; chưa đặt thì trả 404).
- App: `ServerFeedbackService` thay `LocalFeedbackService` (đã xoá). Hộp Góp ý chỉ báo "Đã gửi. Cảm ơn bạn đã góp ý!" khi máy chủ nhận; lỗi thì báo lỗi, giữ nguyên chữ để gửi lại.
- Đọc góp ý: trong `Server/worker` gõ `npm run feedback` (thêm `-- --since=<ms>` để lọc). Mật mã để trong `Server/worker/.admin.env` (không lên git): `ADMIN_TOKEN=...`.

### K33: Lịch sử đấu

User chốt 03/12: hộp **VÁN ĐÃ KẾT THÚC** giữ nguyên (bấm đồng ý là xong), không chấm đỏ; ai muốn thì tự vào Hồ sơ ▸ **LỊCH SỬ ĐẤU**.
- Máy chủ: ván online / Chơi với máy xong thì `MatchDO.recordHistory` ghi một dòng vào PlayerDO của từng người thật trong ván (kể cả người vắng), giữ 20 ván mới nhất (`src/game/history.ts`). Ván Hướng dẫn không ghi. `GET /v1/history` trả danh sách mới → cũ. Không gửi cờ "đây là máy" (bot giấu kín của Ghép nhanh phải trông như người).
- App: nút **LỊCH SỬ ĐẤU** chỉ có ở hồ sơ của chính mình (`ProfilePopup.historyButton`), mở `MatchHistoryPopup` (giao diện tạm): giờ, Online / Chơi với máy, hạng, 2–4 người (hạng, tên, xu), dòng của mình tô sáng. Có trạng thái Đang tải / Chưa có ván nào / lỗi + THỬ LẠI.
- Chỉ ghi các ván xong **sau khi deploy**; ván Chơi với máy bỏ ngang không có kết quả nên không ghi.

### Cần làm (user)

1. Deploy máy chủ (migration `v5`: xoá hai kho của bản THỬ deploy sáng 03/12 — `NameDO`, `FeedbackDO`, không có trong git, user chốt bỏ — và thêm `NameRegistryDO`, `FeedbackBoxDO`) và đặt mật mã quản trị — xem lệnh ở cuối tin nhắn phiên 03/12 hoặc: trong `Server/worker` chạy `npm run deploy`, rồi `npx wrangler secret put ADMIN_TOKEN` (dán một chuỗi dài ngẫu nhiên), ghi cùng chuỗi đó vào `Server/worker/.admin.env`.
2. Chạy **Coinpybara ▸ Dựng giao diện online** (dựng lại `ProfilePopup.prefab`, tạo `MatchHistoryPopup.prefab`). Chưa chạy thì mở Hồ sơ sẽ lỗi vì prefab chưa có nút mới.
3. Thử: đặt tên trùng (hai tài khoản), gửi góp ý rồi `npm run feedback`, chơi một ván rồi xem Lịch sử đấu. App cũ phải cài bản mới.

## Phụ lục 74 — Máy chủ giữ dữ liệu: Đợt 5 + 6 (Unity) — 04/12/2026

Theo `Docs/KeHoach_MayChuGiuDuLieu.md` (Đợt 5 và 6 gộp một lượt, ra chung một APK). Máy chủ Đợt 0–4 đã deploy. C# kiểm biên dịch 0 lỗi (Roslyn của Unity). **Chưa chạy thử trong Unity.**

### Đổi gì (nói thường)

Từ giờ **mọi thứ liên quan tiền, đồ, tiến trình do máy chủ giữ**; game chỉ hiển thị và gửi lệnh. Máy không còn lưu Quýt, Ngọc, đồ, màn Hướng dẫn, nhiệm vụ, thành tựu, thư trong `PlayerPrefs` nữa, và bỏ hẳn "Lưu hộ" (`CloudSave`).

- **Vào game (màn Loading):** sau khi đăng nhập, game tải state + hộp thư của tài khoản từ máy chủ. Mỗi lần vào Loading (vào ván, về menu sau ván) đều tải lại, vì ván làm đổi nhiệm vụ / thành tựu / hạng ở phía máy chủ. Mất mạng thì hộp MẤT KẾT NỐI + THỬ LẠI như các bước khác. Tài khoản chưa có state (tài khoản mới sau màn Đặt tên, hoặc tài khoản thử cũ) được máy chủ tạo mới — **tài khoản thử cũ chơi lại từ đầu** (câu 2). Chỉ tạo state sau khi đã đặt tên: mọi đường vào màn Loading đều đi qua màn Đặt tên trước (đã kiểm: `LoadingScreenController` chỉ chạy bước tải state khi `!needsProfile`).
- **Bấm mua / trang bị / quà ngày / Rung Cây / nạp / nhận nhiệm vụ / mở hộp quà / nhận thành tựu / nhận quà thư / xoá thư / báo xong màn Hướng dẫn:** game gửi một lệnh rồi **chờ máy chủ trả lời** mới cập nhật số dư, đồ. Trong lúc chờ: khoá bấm, và nếu chờ quá 0,4 giây thì phủ mờ nhẹ + vòng xoay giữa màn (`WaitCover`). Mất mạng giữa chừng: hộp MẤT KẾT NỐI, THỬ LẠI gửi lại **đúng lệnh đó** — máy chủ nhớ nên không bị tính hai lần (Rung Cây không quay lần hai). Thử lại mà vẫn hỏng: báo nhanh "Vẫn chưa có mạng".
- **Chữ báo lỗi mới** (báo nhanh, user chốt 04/12): "Bạn đã có món này rồi" · "Giá món này vừa đổi, hãy cập nhật game lên bản mới nhất nhé" · "Số dư đã đầy, chưa nhận thêm được" · "Bạn thao tác nhanh quá, đợi vài giây nhé" · "Nạp Ngọc — sắp ra mắt!" (máy chủ tắt nạp thử) · "Hãy hoàn thành Hướng dẫn trước khi chơi online nhé" (ghép bàn / tạo phòng / vào phòng khi chưa xong màn 1–3). Các lỗi còn lại dùng chữ có sẵn ("Không đủ Quýt", hộp THIẾU NGỌC, "Có lỗi xảy ra, thử lại sau nhé"). Lệnh bị từ chối vì state máy lệch (đã có món, quà đã nhận, hết sự kiện…) thì game tải lại state cho khớp rồi vẽ lại.
- **Chữ MỚI của món** là chỗ duy nhất cập nhật trước: bấm xem thì tắt ngay, lệnh `seen` gửi lặng lẽ sau ~0,5 giây (lỗi chỉ ghi log).
- **Nhiệm vụ / thành tựu:** app **không đếm gì nữa**. Máy chủ tự tính lúc ván xong (Rời ván tính tới lúc rời, không tính thắng; ván Hướng dẫn không tính; chơi với máy vẫn tính). Số chỉ nhảy **sau khi ván xong và vào lại Loading**. Hằng ngày làm mới theo 0 giờ giờ Việt Nam do máy chủ (lần tải state đầu mỗi ngày); app chỉ hiện đúng khi qua 0 giờ lúc đang mở. NHẬN TẤT CẢ (nhiệm vụ Hành trình, thành tựu) gửi nhiều lệnh **lần lượt**, dừng ở lỗi đầu tiên.
- **Hộp thư:** thư (chữ + quà) do máy chủ tạo, app chỉ vẽ (`ServerMailService` thay `LocalMailService`). Quà chào mừng tặng lúc tạo state (đăng ký bằng Google / Facebook / Email; khách không có). Quà liên kết: khách liên kết Google / Facebook xong thì game làm mới vé rồi gọi `/v1/account/linked`; gắn email xong cũng gọi dự phòng (máy chủ đã tặng lúc gắn). Lỗi mạng ở bước này chỉ ghi log, không chặn việc liên kết. **Nút XOÁ mới** ở góc trên phải thư (chỉ hiện khi thư không có quà hoặc quà đã nhận), bấm → hộp "Xoá thư này?" XOÁ / HUỶ → chọn thư kế tiếp.
- **Hướng dẫn:** màn đã xong, số lần thua, tính năng mở đọc từ state. Thắng màn: game gửi `tutorialComplete {màn, mã ván}`; máy chủ kiểm ván rồi phát thưởng (Quýt, đồ, tính năng) — bảng kết quả hiện đúng thưởng máy chủ trả. Máy chủ chưa kịp có kết quả ván thì game hỏi lại mỗi 0,3 giây tới ~5 giây rồi coi như mất mạng. Không công nhận thắng thì báo "Có lỗi xảy ra…", không phát thưởng. Thua màn 10: máy chủ tự ghi, game chỉ hiện chữ (tính theo luật rồi tải lại state sau 2,5 giây). **Màn 1–3** (xong khi hết bước dắt tay, có thể trước lúc hết bài): khi nhận `tutorialComplete`, máy chủ chốt ván ngay và công nhận thắng nếu đã mua đủ lá bắt buộc (màn 1 không có lá bắt buộc) — user chốt 04/12, máy chủ bản `6e7b9a19`.
- **Hồ sơ người khác:** `GET /v1/players/{id}/card` — số liệu thật (ván chơi, thắng, bảo vật, đấu giá, chuỗi ngày, 5 hạng gần đây, thành tựu 3 khu đầu). Bot, người chưa có state → ô số liệu trống như cũ. Hồ sơ của mình đọc từ state.
- **Menu Xoá tiến trình người chơi (Editor):** lúc làm Đợt 5 + 6 chỉ hiện hộp giải thích; từ Đợt 7 đã gọi máy chủ thật (Phụ lục 75).

### File
- **Mới:** `Net/GameApi.cs` (gọi máy chủ, reqId), `Net/CommandRunner.cs` (vòng chờ, thử lại cùng reqId, mã lỗi), `Account/ServerState.cs` + `Account/PlayerState.cs` (bản chụp chỉ đọc, `ProfileChanged`, chặn trả lời muộn theo lượt đăng nhập + uid), `UI/WaitCover.cs`, `Loading/ServerStateStep.cs`, `Mail/ServerMailService.cs`.
- **Xoá:** `Account/CloudSave.cs`, `Tutorial/PlayerProfile.Cloud.cs`, `Loading/CloudSaveStep.cs`, `Mail/LocalMailService.cs`, `Quests/QuestEvents.cs`, `Quests/QuestGameTracker.cs` (kèm `.meta`).
- **Sửa chính:** `PlayerProfile` (chỉ đọc), `ShopService` / `GachaService` / `TopUpService`, màn Cửa hàng, Rung Cây, Nạp Ngọc, Nhân vật, Kho đồ, `QuestService` + `QuestPopup`, `AchievementService` + `AchievementScreen`, `MailPopup`, `TutorialManager`, `GameManager`, `MainMenuController` (vẽ lại khi state đổi), `FirebaseAccountService` (bỏ `AddGift`, thêm `NotifyLinked`), `NetProfileService`, `ServerRefusal` (4424), `ServerHttp` (tham số timeout lệnh 10 giây), `NoticeDialog` (hộp xoá thư).

### Cần làm (user), theo thứ tự
1. Trong Unity: **Coinpybara ▸ Dựng hộp báo** (dựng thêm `Resources/UI/WaitCover.prefab` — chưa chạy thì mọi lệnh vẫn chạy nhưng không có lớp phủ, Console báo lỗi).
2. **Coinpybara ▸ Dựng màn hình chính** (thêm nút XOÁ vào `MailPopup` — chưa chạy thì mở Hộp thư báo lỗi Console, không xoá được thư).
3. Nếu có sửa `ShopCatalog` / `QuestCatalog` / `AchievementCatalog` / tutorial từ lần xuất trước: **Coinpybara ▸ Công cụ lẻ ▸ Xuất cấu hình cho máy chủ**, deploy lại (giá lệch thì máy chủ trả "Giá món này vừa đổi…").
4. Commit.

### Thử trong Editor (gợi ý thứ tự)
1. Đăng nhập khách mới → đặt tên → vào Hướng dẫn màn 1 → thắng 1–3 (xem bảng thưởng, vòng chờ lúc báo xong màn). Tài khoản cũ: sẽ được tạo state mới, chơi lại từ đầu.
2. Màn hình chính: số Quýt / Ngọc đúng thưởng Hướng dẫn. Cửa hàng ▸ Quà mỗi ngày NHẬN (một lần/ngày).
3. Mua món bằng Quýt (kể cả "Không đủ Quýt"); trang bị; vào Nhân vật / Kho đồ bấm xem món MỚI (chấm đỏ tắt ngay), mua tại đó.
4. Rung Cây 1 và 10 lượt (cần Ngọc: Nạp Ngọc khi `TOPUP_FREE=1`); xem Lịch sử quay, hộp THIẾU NGỌC.
5. Chơi một ván (online hoặc với máy) rồi về menu: Nhiệm vụ / Thành tựu nhảy số; nhận thưởng một dòng, NHẬN TẤT CẢ, mở hộp quà Hằng ngày.
6. Thư: đăng nhập khách → Cài đặt ▸ liên kết Google → pop-up Quà liên kết → mở Hộp thư → NHẬN QUÀ → XOÁ thư (hộp xác nhận).
7. Tắt mạng rồi bấm mua → hộp MẤT KẾT NỐI → bật mạng → THỬ LẠI: chỉ bị trừ một lần.
8. Ván online có người thật: bấm tên người kia → Hồ sơ có số liệu thật; bot thì trống.
9. Tài khoản chưa xong Hướng dẫn 1–3 mà ép vào ghép bàn: báo "Hãy hoàn thành Hướng dẫn trước khi chơi online nhé".

### Còn lại cho Đợt 7
Xoá khoá `profile` cũ + `PUT /v1/profile` ở máy chủ, `MIN_APP_VERSION`, menu xoá tiến trình gọi `/v1/dev/reset`, dọn khoá PlayerPrefs cũ trên máy người chơi (`coinpybara.quyt`… vẫn nằm trên máy tới lúc đó, không còn đọc). Câu 14 (ngày đổi bản) hỏi user khi xong.

## Phụ lục 75 — Đợt 7: đổi sang bản mới (04/12/2026)

Đợt cuối của dự án "máy chủ giữ dữ liệu" (`Docs/KeHoach_MayChuGiuDuLieu.md`). User chốt câu 14: **đổi bản ngay hôm nay 04/12/2026.** Máy chủ: `npm test` 359 qua (trước 367: bỏ 8 test hồ sơ lưu hộ + 1 test khớp danh sách đồ cũ, thêm 1 test xoá khoá `profile`). C# biên dịch 0 lỗi (Roslyn của Unity). **Chưa deploy, chưa chạy thử trong Unity.**

### Đổi gì (nói thường)
1. **App 0.2.0 bắt buộc từ hôm nay.** Máy chủ đặt `MIN_APP_VERSION` = 0.2.0: APK cũ (không gửi số bản, hoặc thấp hơn 0.2.0) vào game sẽ thấy hộp **CÓ BẢN MỚI**, không chơi được cho tới khi cài APK mới. (Số bản 0.2.0 đã đặt sẵn trong Player Settings.)
2. **Dữ liệu cũ xoá sạch, không chuyển** (quyết định câu 2). Tài khoản vào bản mới được tạo state mới (chơi lại từ Hướng dẫn); khoá "Lưu hộ" cũ trên máy chủ bị xoá ngay lúc tạo state mới. Thêm nữa: lần đầu mở bản mới, mỗi máy tự xoá các khoá dữ liệu cũ nằm trong bộ nhớ máy (Quýt, Ngọc, đồ, nhiệm vụ, thư… của thời lưu trên máy) — chạy một lần ở đầu màn Loading, Console ghi `[LegacyPrefsCleanup] Đã dọn N khoá…`. Cài đặt, đăng nhập, tên, nhắc liên kết, chọn số người, cờ Editor giữ nguyên.
3. **"Lưu hộ" bỏ hẳn:** máy chủ không còn `GET/PUT /v1/profile`, `profile.ts`, `profileCatalog.json`; Unity bỏ menu "Xuất danh sách đồ cho máy chủ" (`ProfileServerExport.cs`). Menu "Xuất cấu hình cho máy chủ" vẫn xuất Cửa hàng / Nhiệm vụ / Thành tựu / Hướng dẫn.
4. **Menu Công cụ lẻ ▸ Xoá tiến trình người chơi** giờ xoá thật qua máy chủ (`POST /v1/dev/reset`): xoá state + hộp thư của tài khoản đang đăng nhập rồi tạo lại như mới, rồi game về màn Loading để mọi màn vẽ lại. Chỉ chạy trong **Play mode**, đã đăng nhập. Máy chủ thật cần mã quản trị: mã đọc từ file `Server/worker/.admin.env` (một dòng `ADMIN_TOKEN=<mã>`; file không vào git; menu không in mã ra Console). Thiếu file / không ở Play mode → hộp báo + lỗi Console nói rõ cách làm. Máy chủ trên máy (`npm run dev`, `DEV_AUTH=1`) không cần file này.
5. Giữ `TOPUP_FREE` = "1" (bản thử: bấm gói Nạp Ngọc là nhận Ngọc miễn phí). **Bản phát hành thật phải đặt "0"** rồi deploy.

### File
- **Máy chủ — xoá:** `src/game/profile.ts`, `src/game/profileCatalog.json`, `test/profile.test.ts`. **Sửa:** `src/index.ts`, `src/do/playerDO.ts`, `src/game/economy/stateService.ts` (`initState` xoá khoá `profile`), `src/game/economy/state.ts` (chú thích), `test/config.test.ts`, `test/state.test.ts`, `wrangler.jsonc`, `Server/README.md`.
- **Unity — xoá:** `Assets/Editor/ProfileServerExport.cs` (+ .meta). **Mới:** `Assets/Editor/DevResetProgress.cs`, `Assets/Scripts/Account/LegacyPrefsCleanup.cs`. **Sửa:** `MainMenuBuilder.cs` (menu gọi `DevResetProgress`), `ServerConfigExport.cs` (giữ hằng `ShopCatalogPath`, bỏ lời gọi xuất danh sách đồ cũ), `LoadingScreenController.cs` (gọi dọn khoá một lần).

### Bản máy chủ sẽ deploy
`97d8fe66` (deploy 04/12)

### Cần làm (user), theo thứ tự
1. Mở Unity: thấy số bản **0.2.0** trong Player Settings (Android: Bundle Version Code 2).
2. Các menu của Phụ lục 74 nếu chưa chạy: **Coinpybara ▸ Dựng hộp báo**, **Dựng màn hình chính**; nếu có sửa catalog thì **Công cụ lẻ ▸ Xuất cấu hình cho máy chủ**.
3. Thử trong Editor theo "Thử trong Editor" ở Phụ lục 74; thử thêm **Xoá tiến trình người chơi** (cần file `.admin.env` nếu đang dùng máy chủ thật).
4. Build APK 0.2.0. Trên máy thử: **gỡ APK cũ**, cài APK mới.
5. Commit, kể cả các `.meta` Unity sinh ra (cho `DevResetProgress.cs`, `LegacyPrefsCleanup.cs`).

## Phụ lục 76 — Cấu hình trên máy chủ + trang quản trị (04/12/2026)

Dự án `Docs/KeHoach_CauHinhMayChu.md` (Đợt 1–4). Chỉnh giá, tỉ lệ Rung Cây, ngày sự kiện, nhiệm vụ, thành tựu, quà, bảo trì… **trên trang web, không build lại app, không deploy.** Máy chủ: `npm test` 422 qua, e2e 158 qua, **đã deploy `9e952568`** (KV `coinpybara-config`). Unity: biên dịch 0 lỗi, **chưa chạy thử**. Số bản app **giữ 0.2.0** (user chốt).

### Đổi gì (nói thường)
1. **Trang quản trị** `https://coinpybara.coinpybara.workers.dev/admin` (mở được trên điện thoại, cần mật khẩu): các thẻ Cửa hàng · Rung Cây · Nhiệm vụ · Thành tựu · Phần thưởng · Ghép bàn · Bảo trì · Lịch sử. Bấm LƯU → máy chủ kiểm, sai thì ô sai tô đỏ kèm câu giải thích, không lưu gì. **Người chơi thấy số mới sau 1–2 phút** (lần mở Cửa hàng / Nhiệm vụ / Thành tựu kế tiếp).
2. **App tải cấu hình lúc vào game** (màn Loading) và mỗi lần mở Cửa hàng / Nhiệm vụ / Thành tựu. Không tải được → hộp MẤT KẾT NỐI (không dùng số nằm trong app). Bấm mua đúng lúc giá vừa đổi → báo "Giá món này vừa đổi" rồi hiện giá mới.
3. **Ô "Ẩn" cho từng món** (Unity ▸ ShopCatalog, và trên trang quản trị): món ẩn không bán, không hiện ở Cửa hàng; ở màn Nhân vật / Kho đồ cũng **giấu hẳn** nếu người chơi chưa có. Dùng để cài sẵn món vào app rồi tới sự kiện mới bật.
4. **Tên nhiệm vụ / thành tựu có số** (vd "Chơi {0} ván") tự điền số theo cấu hình — sửa mốc trên web thì chữ đổi theo.
5. **Cửa hàng mở khi thắng màn 3 Hướng dẫn** (trước: màn 10). Tài khoản đã thắng màn 3 từ trước tự có Cửa hàng ở lần vào game kế. Xếp hạng vẫn mở ở màn 10; hộp nhắc liên kết tài khoản vẫn hiện sau màn 10 như cũ.
6. **Bảo trì + bản app thấp nhất** giờ bật/tắt trên trang quản trị (thẻ Bảo trì) — không còn là biến `MAINTENANCE_UNTIL` / `MIN_APP_VERSION`, không cần deploy.

### Cần làm (user), theo thứ tự
1. **Đặt mật khẩu quản trị** (dài, ≥ 12 ký tự, không gửi qua chat): mở Terminal trong VS Code →
   `cd C:\Unity\Coinpybara\Server\worker` → `npx wrangler secret put ADMIN_PASSWORD` → dán mật khẩu → Enter. Có hiệu lực ngay, không cần deploy. Quên mật khẩu thì chạy lại lệnh này (mọi phiên đăng nhập cũ mất).
2. Mở trang quản trị, đăng nhập, xem các thẻ (lúc này món hiện bằng MÃ, vd `dice_bac_ha` — xong bước 3 mới có tên).
3. **Mở Unity** cho nó nhận script mới (ShopCatalog có thêm ô "Ẩn", mặc định tắt). Chạy **Coinpybara ▸ Công cụ lẻ ▸ Xuất cấu hình cho máy chủ** → báo agent để deploy lại (để trang quản trị có tên tiếng Việt của món, nhiệm vụ, thành tựu).
4. **Thử trong Editor:** vào game qua Loading → Cửa hàng hiện đúng giá → trên web đổi giá một món, LƯU → đợi 1–2 phút → mở lại Cửa hàng thấy giá mới; thử bấm mua ở giá cũ → "Giá món này vừa đổi". Mở Nhiệm vụ: tên có số đúng. Thắng màn 3 Hướng dẫn → bảng kết quả có "Mở khoá tính năng: Cửa hàng". Thử xong bấm "Về số gốc" ở thẻ đã sửa.
5. Khi muốn thử trên điện thoại thì build APK (0.2.0). Tới 04/12 **chưa có APK 0.2.0 nào** nên không có máy nào còn giá cũ nằm trong app; APK đời trước 0.2.0 (nếu còn trên máy / BlueStacks) đã bị máy chủ chặn bằng hộp CÓ BẢN MỚI — đổi giá trên web lúc nào cũng được.
6. Commit, kể cả các `.meta` Unity sinh ra cho script mới (`GameConfig.cs`, `GameConfigData.cs`, `ConfigStep.cs`, `ShopConfig.cs`, `QuestConfig.cs`, `AchievementConfig.cs`).

### Cách dùng trang quản trị
- **Đổi giá:** thẻ Cửa hàng → sửa ô giá → LƯU. Bên cạnh hiện "gốc: …" (số trong Unity) khi khác gốc.
- **Ẩn / hiện món:** thẻ Cửa hàng → ô Ẩn → LƯU.
- **Ưu đãi:** thẻ Cửa hàng → chọn món, ngày bắt đầu, chu kỳ (ngày) → LƯU. Món ẩn / không bán được thì báo lỗi.
- **Rung Cây:** thẻ Rung Cây → ngày mở + số ngày (trang hiện luôn ngày đóng), giá 1 / 10 lượt, trọng số từng loại (trang hiện % tự tính), bảo hiểm → LƯU.
- **Bảo trì:** thẻ Bảo trì → BẬT + ghi "Dự kiến xong lúc …" → LƯU (hỏi xác nhận: người chơi không vào được game). Xong thì TẮT → LƯU. "Bản app thấp nhất": app thấp hơn số này thấy hộp CÓ BẢN MỚI.
- **Quay lại bản cũ:** thẻ Lịch sử → chọn mục → KHÔI PHỤC ở bản muốn lấy (giữ 30 bản mỗi mục). **Về số gốc** ở mỗi thẻ = bỏ phần chỉnh, dùng lại số trong Unity.
- **Lưu ý:**
  - Mục nào **đã chỉnh trên web thì đổi số đó trong Unity không còn tác dụng** — muốn dùng lại số Unity thì bấm "Về số gốc".
  - **Món mới** vẫn phải thêm trong Unity + build app + xuất cấu hình + deploy. Muốn cài sẵn rồi bật sau thì đánh dấu "Ẩn" trong Unity trước khi xuất.
  - Gói Cloudflare miễn phí cho ~1.000 lượt ghi / ngày (mỗi lần LƯU tốn ~4) — bình thường không chạm tới.
  - **Sửa khẩn khi không vào được trang:** trang Cloudflare ▸ Storage & Databases ▸ KV ▸ `coinpybara-config` ▸ khoá `config` (chữ JSON). Gõ sai thì máy chủ chạy theo bản đúng gần nhất (khoá `good`) và trang quản trị hiện dải đỏ chỉ chỗ sai.

### File
- **Máy chủ — mới:** `src/game/economy/liveConfig.ts`, `overrides.ts`, `src/game/appConfig.ts`, `adminApi.ts`, `adminGuard.ts`, `src/do/adminGuardDO.ts`, `src/admin/page.ts`, `src/game/config/gate.json`, test `configKv.ts`, `overrides`, `liveConfig`, `appConfig`, `configEffects`, `adminApi`, `adminPage`. **Sửa:** `config.ts`, `shop.json` (`hidden`), `mail.ts`, `shop.ts`, `stateService.ts`, `tutorialProgress.ts` (`catchUpFeatures`), `tutorialLevels.json` (màn 3 mở `CuaHang`), `playerDO.ts`, `matchDO.ts`, `matchmaker.ts`, `matchmakerDO.ts`, `status.ts`, `gate.ts`, `common.ts`, `index.ts`, `wrangler.jsonc` (KV, migration v6, bỏ 2 biến), `e2e/run.mjs`, `Server/README.md`.
- **Unity — mới:** `Net/GameConfig.cs`, `Net/GameConfigData.cs`, `Loading/ConfigStep.cs`, `Shop/ShopConfig.cs`, `Quests/QuestConfig.cs`, `Achievements/AchievementConfig.cs`. **Sửa:** Cửa hàng / Rung Cây / Nạp (`Shop/*`), `Quests/*`, `Achievements/*`, `CharacterScreen`, `InventoryScreen`, `LoadingScreenController`, `MainMenuController`, `LinkReminder`, `CommandRunner`, `ServerHttp`, `Editor/ServerConfigExport.cs` (`hidden`, `name`), `QuestPopupBuilder.cs`, `AchievementBuilder.cs`; asset `QuestCatalog.asset`, `AchievementCatalog.asset` (số trong tên → `{0}` / `{t}`), `Tutorial/Levels/Level_03.asset` (mở `CuaHang`).

## Phụ lục 77 — Gom các menu Unity chưa chạy, làm một lần (04/12/2026)

Dò từ lần chạy menu gần nhất của user (commit `8e5a79e`, 02/12 07:37) tới nay: đối chiếu Phụ lục 66–76 với code, prefab, scene trong git. Thay cho mục "Cần làm (user)" phần Unity của Phụ lục 70–76.

**Bằng chứng chưa chạy:** chưa có `Resources/UI/WaitCover.prefab` (Phụ lục 74); `SoundCatalog.asset` chưa có `clipPaths`, Unity Audio chưa tắt (Phụ lục 71); chưa có file `*.uvhash` nào (Phụ lục 72); `ProfilePopup` chưa có nút Lịch sử đấu (Phụ lục 73).

### Chạy theo thứ tự (một lần mở Unity)
0. **Đóng FMOD Studio** nếu đang mở dự án. Mở Unity, chờ nhập xong; Console không có lỗi đỏ biên dịch.
1. **Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build** → Console: "Xong. Đồng bộ + build bank FMOD…" và "đủ 42 sự kiện".
2. Mở scene `Assets/Scenes/Gameplay.unity` (menu sau tìm `[3D_Tabletop]` trong scene đang mở).
   - **Công cụ lẻ ▸ Bake lại texture mô hình nhân vật** → "Bake lại 6 mô hình".
   - **Công cụ lẻ ▸ Gắn mô hình capy** → "[CapyModel] … 6/6 nhân vật Cửa hàng". Scene có đổi thì Ctrl+S.
3. **Coinpybara ▸ Dựng hộp báo** → hai dòng "Xong", dòng thứ hai là `WaitCover.prefab`.
4. **Dựng màn Loading + Đăng nhập** (bỏ ô mixer cũ khỏi scene; phải chạy SAU bước 3).
5. **Dựng giao diện online** (Hồ sơ có nút LỊCH SỬ ĐẤU, Lịch sử đấu, câu thẻ Chơi với máy).
6. **Dựng màn hình chính** (chạy SAU bước 5; dựng lại luôn pop-up Nhiệm vụ + Hộp thư có nút XOÁ).
7. **Công cụ lẻ ▸ Xuất cấu hình cho máy chủ** → "Xong cả bốn bộ (Cửa hàng, Nhiệm vụ, Thành tựu, Hướng dẫn)". Báo agent: xem git diff, test, deploy lại máy chủ.
8. Commit tất cả, kể cả: `.meta` của script mới (đang nằm ngoài git), `*_texture_baked.png`, `*.uvhash`, `Material.001.mat`, bank FMOD trong `StreamingAssets`, `ProjectSettings/AudioManager.asset`.

### Không cần chạy
- Dựng màn Cửa hàng / Nhân vật / Kho đồ / Thành tựu, Dựng pop-up Bốc thẻ: công cụ dựng chỉ đổi cách đặt tên ảnh tạm, ra ảnh y hệt. Chữ mới của Nhiệm vụ ({0}) và Thành tựu ({t}) đã nằm sẵn trong asset danh mục, và các công cụ dựng **giữ nguyên** danh mục đã có (không ghi đè giá, chữ, ô Ẩn).
- Dựng pop-up Cài đặt, Dựng Phòng chờ, Dựng dữ liệu Hướng dẫn, Dựng sân đấu: không đổi gì từ lần chạy trước.
- **Đừng chạy** Công cụ lẻ ▸ Đặt lại dữ liệu Hướng dẫn về mặc định trừ khi muốn bỏ mọi chỉnh tay. (04/12 đã sửa mặc định màn 3 trong `Editor/TutorialBuilder.cs` có "Mở khoá Cửa hàng", nên chạy nhầm cũng không mất điều này.)

### Sau đó
Thử trong Editor theo Phụ lục 74 ("Thử trong Editor") và Phụ lục 76 bước 4. Nghe thử FMOD theo Phụ lục 71 bước 3. Xem capy Gà trong ván (Phụ lục 72).

**Kết quả 04/12 sáng:** user chạy đủ bước 0–7, Console không lỗi đỏ. Bước Bake có 12 cảnh báo "FBX … đã đổi so với lúc bake": báo nhầm vì đây là lần đầu có `.uvhash` (công cụ nạp lại FBX 2 lần trước khi ghi mã băm), cả 6 mô hình bake xong. Bản xuất cấu hình chỉ thêm tên; máy chủ test 422/422, **deploy `be0707be`**; commit `ee40479`. Còn lại: đặt `ADMIN_PASSWORD` (Phụ lục 76 bước 1 — `/admin` vẫn 404), thử trong Editor (Phụ lục 74, 76 bước 4; nghe FMOD theo Phụ lục 71; xem capy Gà).

## Phụ lục 78 — Thống kê người chơi (04/12/2026)

Dự án `Docs/KeHoach_ThongKe.md` (Đợt 5–7). Máy chủ ghi số liệu vào Cloudflare Analytics Engine, xem ở **trang quản trị ▸ thẻ Thống kê**; app gửi Firebase Analytics + Crashlytics (chỉ Android / iOS). Máy chủ: `npm test` 516/516, e2e qua; commit `b8d7acf` (Đợt 5 + 6), `0b5c046` (Đợt 7). **ĐÃ DEPLOY 04/12 bản `702b015e`** (user chạy; trước đó tạo dataset `coinpybara_stats` binding `STATS` trên trang Cloudflare) — máy chủ bắt đầu đếm từ lúc này. Kiểm: /v1/health 200, /admin 200, /admin/api/stats + /testers 401 khi chưa đăng nhập. Unity: biên dịch 0 lỗi (nhánh Editor + Android), **chưa chạy thử, chưa build APK**.

### Đổi gì (nói thường)
1. **Thẻ Thống kê** trên trang quản trị: 8 mục — Người chơi mới · Tiền · Ván đấu · Hướng dẫn · Cân bằng thẻ · Nhiệm vụ / Thành tựu / Quà · Phễu người mới · Sức khoẻ kỹ thuật. Chọn 7 hoặc 30 ngày. Biểu đồ có **vạch đứng ở ngày đổi cấu hình** (đổi giá, tỉ lệ…) để so trước / sau. Bảng thẻ bài bấm tiêu đề cột để xếp. Số mới nhất chậm tối đa ~10 phút.
2. **Số THỬ tách riêng:** số từ Unity Editor, bản Windows, hoặc ID nằm trong **thẻ Người thử** được gắn nhãn THỬ và **ẩn mặc định**; tick "Gồm số thử" để xem cả. Thẻ Người thử: dán ID người chơi (xem ở Cài đặt trong game, dạng `1234-5678`), mỗi dòng một ID → LƯU. Dùng cho BlueStacks / điện thoại thật của mình.
3. **App (Android / iOS):** Firebase Analytics ghi màn nào được mở và từng bước Hướng dẫn (thấy người chơi bỏ ở bước nào); Crashlytics báo app văng kèm ID người chơi. Xem ở trang Firebase. Editor / Windows không gửi gì lên Firebase.
4. Một vài số trống có chủ ý: "tiền vào từ ván thường" luôn 0 (ván không cộng tiền); Hướng dẫn không có số "bỏ cuộc" riêng — bỏ cuộc = lượt vào màn − (thắng + thua). Tài khoản tạo trước lúc deploy chỉ được tính mốc phễu (qua màn 3 / 10…) muộn một lần.

### Cần làm (user), theo thứ tự
1. **Deploy máy chủ** (agent bị chặn quyền chạy lệnh này): Terminal VS Code → `cd C:\Unity\Coinpybara\Server\worker` → `npx.cmd wrangler deploy`. Lần đầu Cloudflare tự tạo kho thống kê `coinpybara_stats`. Lần đầu (04/12) báo lỗi "You need to enable Analytics Engine" [code 10089] → mở https://dash.cloudflare.com/c99a95fad02234a43abc570910268e5f/workers/analytics-engine ▸ bấm bật (Set up / Enable), rồi chạy lại lệnh. Deploy hỏng thì máy chủ giữ nguyên bản cũ. Deploy xong ván / phòng / vé ghép đang chạy bị dọn như mọi lần deploy.
2. **Tạo khoá chỉ đọc thống kê** (để thẻ Thống kê hỏi được số):
   1. dash.cloudflare.com ▸ biểu tượng người (góc phải trên) ▸ **My Profile** ▸ **API Tokens** ▸ **Create Token**.
   2. Kéo xuống **Custom token** ▸ **Get started**.
   3. Token name: `coinpybara-thong-ke`. Permissions: chọn **Account** ▸ **Account Analytics** ▸ **Read**. Account Resources: **Include** ▸ tài khoản của mình. Không thêm quyền nào khác.
   4. **Continue to summary** ▸ **Create Token** ▸ bấm **Copy** (khoá chỉ hiện một lần; không dán vào chat).
   5. Terminal: `cd C:\Unity\Coinpybara\Server\worker` → `npx.cmd wrangler secret put CF_API_TOKEN` → dán khoá → Enter. Có hiệu lực ngay, không cần deploy lại.
3. Mở `/admin` ▸ thẻ **Người thử** ▸ dán ID của các máy mình hay thử (BlueStacks, điện thoại) ▸ LƯU.
4. **Firebase:** console.firebase.google.com ▸ dự án Coinpybara ▸ **Crashlytics** ▸ **Enable Crashlytics**.
5. **Mở Unity** một lần cho nó tạo `.meta` của thư mục mới `Assets/Scripts/Analytics/` → commit `.meta`. Trước khi build APK: Assets ▸ External Dependency Manager ▸ Android Resolver ▸ **Force Resolve**.
6. Build APK, chơi thử trên BlueStacks / điện thoại. Firebase ▸ DebugView thấy sự kiện ngay nếu bật chế độ gỡ lỗi (`HD-Adb.exe shell setprop debug.firebase.analytics.app com.ppxstudio.coinpybara`); báo cáo thường của Firebase chậm vài giờ. Crashlytics chỉ hiện sau khi app văng một lần rồi mở lại.
7. Sau ~1 ngày có người chơi, mở thẻ Thống kê xem. Thẻ báo lỗi đỏ (502) thì chép dòng lỗi gửi agent — câu hỏi SQL mới chỉ thử với dữ liệu giả.

### File
- **Máy chủ — mới:** `src/game/stats.ts` (chỗ ghi duy nhất, khuôn cột), `economy/statDiff.ts`, `cardBalance.ts`, `statsQuery.ts`, `statsReport.ts`; test `stats`, `statDiff`, `statService`, `cardBalance`, `statsReport`, `statsApi`, `statsFixture`. **Sửa:** `index.ts`, `common.ts`, `playerDO.ts`, `matchDO.ts`, `matchmakerDO.ts`, `roomDO.ts`, `stateService.ts`, `state.ts` (`statMarks`), `matchHost.ts`, `matchmaker.ts`, `types.ts`, `adminApi.ts` (`/admin/api/testers`, `/admin/api/stats`), `admin/page.ts`, `wrangler.jsonc` (binding `STATS`, biến `CF_ACCOUNT_ID`).
- **Unity — mới:** `Analytics/GameAnalytics.cs`. **Sửa:** `Net/ServerConfig.cs` (`X-Coinpybara-Platform`), `ServerHttp.cs`, `ServerSocket.cs`, `Account/FirebaseAccountService.cs`, và một dòng `GameAnalytics.Screen(...)` ở các màn: Loading, Đăng nhập, màn hình chính, Cửa hàng, Nhân vật, Kho đồ, Thành tựu, Nhiệm vụ, Cài đặt, Hộp thư, chọn chế độ, Ghép bàn, Phòng chờ, ván đấu, kết quả ván, kết quả Hướng dẫn; `TutorialManager.cs` (`tutorial_step`).

## Phụ lục 79 — Bỏ hộp EMAIL ĐÃ CÓ TÀI KHOẢN (06/12/2026)

### Đổi gì (nói thường)
1. **Firebase (user tự đổi 06/12):** Authentication ▸ Settings ▸ User account linking = **Create multiple accounts for each identity provider** (trước là "Link accounts that use the same email"). Đăng nhập bằng Email, Google, Facebook là các tài khoản Coinpybara **riêng**, kể cả khi cùng một email — bấm Facebook là vào tài khoản Facebook.
2. Vì thế Firebase không còn báo "email đã có tài khoản" lúc đăng nhập, nên **hộp EMAIL ĐÃ CÓ TÀI KHOẢN bị bỏ hẳn** (user chốt 06/12). Nếu sau này đổi Firebase về "Link accounts that use the same email" thì lỗi trùng email chỉ hiện báo lỗi chung "Có lỗi xảy ra" — muốn có hộp lại phải làm lại.
3. Còn một hộp gần giống vẫn có: **"Không liên kết được"** (Cài đặt ▸ Tài khoản, liên kết một Google / Facebook đã tự là một tài khoản Coinpybara). Với chế độ tách riêng sẽ gặp nhiều hơn trước: ai lỡ bấm Facebook ở màn Đăng nhập là đã tạo tài khoản riêng cho Facebook đó, không gộp vào tài khoản cũ được.
4. Các bảng thử ở Phụ lục 35 ("EmailUsedByOtherMethod → hộp EMAIL ĐÃ CÓ TÀI KHOẢN") và Phụ lục 41 (dòng "Email trùng") không còn đúng.

### File
- **Sửa:** `UI/NoticeDialog.cs` (bỏ `ShowEmailCollision`), `Login/LoginHubView.cs` (bỏ nhánh email trùng), `Account/FirebaseAccountService.cs` (bỏ nhánh `AccountExistsWithDifferentCredentials` lúc đăng nhập — lúc liên kết vẫn giữ, ra "Không liên kết được"), `Account/AuthTypes.cs` (bỏ `AuthStatus.EmailUsedByOtherMethod`; không có scene / prefab nào lưu số của enum này), `Account/ProviderLogin.cs` (chú thích).
- Không cần chạy menu Unity nào. Biên dịch kiểm tra (Roslyn, 341 file) sạch.

## Phụ lục 80 — Sửa theo trang soát giao diện (06/12/2026)

Theo danh sách user chốt trên trang soát "Soát giao diện Coinpybara" (lượt chụp `chup_05-12_20-45`): 19 đề xuất giao diện LÀM, 76 gợi ý câu chữ (58 đồng ý + 18 sửa lại), 65 yêu cầu tự gõ theo từng ảnh. Mục "Để sau" (B7, W8, T4, T5) và các mục chưa chốt không đụng — ghi ở danh sách lỗi hẹn sửa. Chưa chạy Unity; biên dịch kiểm tra (Roslyn) sạch; máy chủ `npm test` qua hết.

### Lỗi / luồng
- **L1 Lịch sử đấu** chỉ hiện dòng mẫu: lớp `MatchHistoryRow` tách ra file riêng `Profile/MatchHistoryRow.cs` (Unity chỉ gắn được script khi tên file = tên lớp).
- **L2** thông báo "Vẫn chưa có mạng" lẹm mép trên: neo theo mép trên Canvas (`NoticeDialogBuilder`).
- **L3 / W5 / V02** thanh đấu giá lượt người khác: "{tên} đang suy nghĩ…" (bỏ "Đang chờ:"), đo bề rộng tên SAU khi đổi bố cục thanh.
- **L4** nhật ký Gán nợ / Tự huỷ viết lại có dấu. **L6** nhãn loại thẻ dự phòng có dấu (THẺ BẢO VẬT…).
- **L7** bục thắng cắt đầu capy hạng 1: camera lùi z −11 → −13, nhìn y 1,6 → 2,05; số "4" ở bục thấp nâng lên khỏi viên tên.
- **L8** Hồ sơ "0 ván đã chơi" sau ván: vào màn hình chính không qua Loading thì tải lại state một lần (`ServerState.TakeFreshFromLoad` / `RefreshQuiet`).
- **F1** Nạp Ngọc mở từ nút "+" ở màn hình chính: Quay lại về thẳng màn hình chính.
- **W9 (user đổi luật):** chơi xong màn 10 Hướng dẫn, **thắng hay thua đều mở Xếp hạng + Cửa hàng** — `unlockFeaturesAfterLosses` 3 → 1 ở `Level_10.asset`, `TutorialBuilder.cs`, máy chủ `tutorialLevels.json` (+ test). Tài khoản đã thua màn 10 trước đây được mở bù lúc mở game (catchUpFeatures).
- **T01** câu lỗi mở ván: mất mạng / máy chủ lỗi chỉ còn "Không vào được ván. Kiểm tra mạng rồi thử lại." (mã lỗi chỉ ghi log — `Net/SoloMatch.cs`).

### Giao diện
- Căn: chân trang Loading + Đăng nhập (logo FMOD, mẹo / "Gặp sự cố…", số phiên bản cùng tâm dọc); dải "Không có mạng" ở giữa trên; nhãn Email / Mật khẩu sát ô nhập, "Quên mật khẩu?" cùng hàng "Mật khẩu"; ô tên màn hình chính cùng tâm với ô chat, **co theo độ dài tên** (ảnh nhãn cắt 9 mảnh 30 px hai đầu); nhãn "Cửa hàng" ra ngoài, dưới nút; khung chat thế giới mờ dần ở mép trên (B8); hộp Đổi tên / hộp hỏi đăng xuất thu lại sau khi bỏ dòng.
- **Chữ có dấu bị tụt:** nhãn độ hiếm, ĐÃ CÓ, ĐÃ TRANG BỊ, nút XÁC NHẬN MUA / NHẬN ĐƯỢC, link Điều khoản · Bảo mật chuyển sang căn `Capline` (căn theo chữ hoa, không tính dấu) — Midline căn theo cả dấu Ể Ỷ Ế nên chữ tụt xuống.
- Cửa hàng: mô tả nhân vật không chạm nhãn "Trang phục" (B6); XÁC NHẬN MUA / NHẬN ĐƯỢC món Lưng thẻ hiện **đủ 2 lưng** (thường + Huyền Bí) giữa khung như khung xem trước (ảnh 567/568); nút "+" Ngọc bỏ nền tròn xanh (Cửa hàng + màn hình chính).
- Trong ván: bảng mời tung của **chính mình chỉ còn nút** (không khung, không dòng tên); người khác "Lượt của {tên}"; bỏ viên "Bấm ra ngoài để đóng" khi phóng to thẻ; **chọn bảo vật trên khay: bỏ số, tô sáng ô** được chọn (vùng chạm ≥ 56), lớp chọn nằm trên nút bánh răng (sort 620).
- Hướng dẫn: khung "Mở khoá…" ở bảng HOÀN THÀNH cao 96 (C1, ca không có dòng Quýt).
- **C3** vùng bấm ≥ 48 cho nút nhỏ (+ Ngọc, sao chép ID, ô tích Đồng ý, link chữ) — hàm `UIKit.PadHitArea`.
- Màn Đặt tên: icon xúc xắc ngẫu nhiên tên dùng `Icon_Dice.png`; dòng "Đã đăng nhập bằng …" chỉ còn cho tài khoản khách.

### Câu chữ
Đổi theo danh sách chốt (Đăng nhập, Hướng dẫn màn 1, Cài đặt, Cửa hàng, Nhân vật, Kho đồ, Hộp thư, Chơi online, thông báo). Đáng nhớ: "RỜI VÁN" / "Rời ván?" / "Ở LẠI" thống nhất cho mọi chỗ rời ván (W10); "Đồ hoạ", "khoá" (W1); "…" một ký tự (W2); hộp bị khoá **không còn câu email hỗ trợ** (C13); tên bot ở Hồ sơ bỏ đuôi "(máy)" (Phòng chờ vẫn giữ). **Máy chủ:** tên thẻ "Huỷ giao dịch", "Công tắc tự huỷ", "Nghỉ dưỡng" (bỏ ngoặc kép, W6), "tuỳ ý" → `npm run catalog` đã sinh lại `Resources/Rules/CardCatalog.json`; thư hệ thống người gửi **Capy Cá**, thư chào mừng: "…đã liên kết với {cach}." + "Capy Cá gửi bạn {ngoc} Ngọc làm quà khởi đầu…" + ký "Capy Cá." (thư liên kết đổi theo cho cùng giọng).

### Cần làm (user)
1. Mở Unity, chạy (theo thứ tự): **Dựng hộp báo → Dựng pop-up Cài đặt → Dựng màn Loading + Đăng nhập → Dựng giao diện online → Dựng màn hình chính → Dựng màn Cửa hàng → Dựng màn Nhân vật → Dựng màn Kho đồ → Dựng Phòng chờ → Dựng dữ liệu Hướng dẫn → Dựng Canvas UI → Dựng màn thắng** (xem thêm Phụ lục 81 — cùng một lượt).
2. **Deploy máy chủ** (`npx.cmd wrangler deploy` ở `Server/worker`) — cùng đợt với Phụ lục 81.
3. Nếu đã từng LƯU mục **Phần thưởng** trên `/admin`: chữ thư cũ đang nằm trên KV và thắng bản gốc mới → sửa lại 2 thư trên trang (hoặc bấm về gốc).
4. Xem lại bằng mắt: ô tên co theo tên (tên ngắn / 12 ký tự), nhãn "Cửa hàng" dưới nút, chữ trong nhãn độ hiếm, hộp XÁC NHẬN MUA lưng thẻ, lớp chọn bảo vật cả 4 khay, bục thắng với Bumblebara / Capy Gà.

## Phụ lục 81 — Cặp bảo vật (Xung khắc & Cộng hưởng) + báo vòng mới (06/12/2026)

Theo `Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md` (bản 05/12) + mockup `Docs/xung-khac-mockup/`. Chưa chạy Unity; biên dịch kiểm tra sạch; máy chủ `npm test` 526/526.

### Luật (nói thường)
- Đầu ván mỗi người 3 cặp bảo vật ngẫu nhiên, cả bàn thấy: **Cộng hưởng** nhận xu, **Xung khắc** mất xu (không đủ thì về 0), **Xung khắc** đi tù vòng sau. Gom đủ cặp là kích hoạt; mất một món rồi gom lại thì kích hoạt lần nữa. Bảo vật có sẵn đầu ván không kích hoạt. **Hướng dẫn không có cơ chế này.**
- **Số xu (gốc 3 / 3) chỉnh trên `/admin` ▸ thẻ "Cặp bảo vật"** (0–20 xu). Ván tạo SAU khi lưu mới dùng số mới.
- User chốt 06/12: ván **chờ cố định 5 s** sau bảng CẶP BẢO VẬT (chạm để đóng sớm, ván vẫn đợi đủ 5 s); nhấp nháy cảnh báo chỉ trên dải của mình; đã có án tù mà gom thêm cặp đi tù thì vẫn câu thường; chưa đưa vào Hướng dẫn; bot chọn đối thủ như cũ.
- Bot: Máy gắp ưu tiên số đủ Cộng hưởng, tránh số đủ Xung khắc; Huỷ giao dịch phá món thuộc Xung khắc đã đủ của đối thủ, tránh Cộng hưởng đã đủ.
- Nhịp: mình kích hoạt → bảng giữa sân 2,4 s; người khác / bot → chip trên dải nảy, 1,2 s. Vào lại ván giữa chừng: dải cặp dựng từ ảnh chụp, không hiện lại bảng công bố.

### Giao diện
- Dải 3 cặp cạnh phía trong của từng khung người chơi (112×125); chạm dải → bảng chi tiết "Cặp của {tên}" + số trên khay 3D; bảng công bố đầu ván; bảng kích hoạt (chỉ khi chính mình).
- Chữ ngắn (user chốt 06/12): bảng tin "[CỘNG HƯỞNG] Khôi +3 xu", "[XUNG KHẮC] Bé Thử −3 xu", "[XUNG KHẮC] Bé Thử đi tù vòng sau"; bảng công bố "Gom đủ cặp để kích hoạt", "Chạm để đóng".
- Thanh đấu giá + dải tin tự co ở màn hẹp (16:9, iPad, 4:3) để không chạm dải cặp.
- **Báo vòng mới:** máy chủ báo vòng TRƯỚC rồi mới phát lương; biểu ngữ "VÒNG n" lướt qua giữa sân 1,2 s, xu bay từ giữa sân vào khung (CoinFlowView sẵn có); ô nhỏ "Vòng n" cố định phía trên nút bánh răng (đi theo nút khi thu Nhật ký). Bảng tin "[VÒNG n] Mỗi người +2 xu"; bỏ hai dòng đầu vòng [Ở TÙ] / [BUFF] (trùng với "[Ở TÙ] … mất lượt" và nhãn dưới khung).
- Kiểm chồng chéo (số đo, đơn vị Canvas): ô "Vòng n" cách bánh răng 12, cách mép trái Nhật ký 12, cách dải cặp góc trên phải ≥ 100 ở 20:9 / 16:9 / 4:3; bảng chi tiết ở khung dưới cách thanh đấu giá 13 (bảng bên phải che Nhật ký + bánh răng lúc đang mở — bàn giao chấp nhận); dải cặp nằm ngoài vùng thanh đấu giá + dải tin nhờ bề ngang FIT; bảng mời tung lượt mình chỉ còn nút, lượt người khác rộng 520 nên không chạm dải ở 4:3.

### Cần làm (user) — gộp với Phụ lục 80
1. Mở Unity, chạy các menu ở Phụ lục 80 bước 1; **Dựng Canvas UI** dựng thêm dải cặp, các bảng, biểu ngữ, ô số vòng (icon mới `Icon_TuCap.png`, `Icon_TiaSet.png`, `Icon_HaiVong.png` tự nhập).
2. **Deploy máy chủ:** Terminal → `cd C:\Unity\Coinpybara\Server\worker` → `npx.cmd wrangler deploy`. Ván đang chơi bị dọn như mọi lần deploy (phiên bản luật 3).
3. Chơi thử Chơi với máy: bảng công bố, dải cặp, kích hoạt (thử cả lúc hết xu), bảng chi tiết + số trên khay (thứ tự ô khay theo bàn giao 3.8 — kiểm cả 4 khay), biểu ngữ vòng, ô "Vòng n" lúc thu / mở Nhật ký. Thử màn 4:3 / iPad bằng Simulator.

### File
- **Máy chủ — mới:** `src/rules/pairs.ts`, `test/pairs.test.ts`. **Sửa:** `rules/matchEvents.ts`, `matchState.ts`, `matchEngine.ts` (chia + kích hoạt + RoundStarted trước lương), `botBrain.ts`, `index.ts`; `game/pacing.ts`, `matchHost.ts`, `snapshot.ts`, `version.ts` (3), `economy/config.ts`, `overrides.ts`, `do/matchDO.ts`, `admin/page.ts`; `tools/golden.ts`; `Server/golden/*` sinh lại; test `matchStats`, `cardBalance` đếm lại theo ván mẫu mới.
- **Unity — mới:** `UI/Pairs/` (PairStripView, PairChip, PairToken, PairDetailView, PairIntroView, PairTriggerView, PairStyle), `UI/RoundBannerView.cs`, `UI/RoundBadgeView.cs`, `Editor/PairUIBuilder.cs`, 3 icon. **Sửa:** `Rules/MatchEvents.cs`, `Net/NetJson.cs`, `Player/PlayerController.cs`, `Core/GameManager.cs`, `Core/MatchText.cs`, `UI/EventTagColors.cs`, `UI/TabletopUIManager.cs`, `UI/PlayerSlotUI.cs`, `Menu/InGameMenu.cs` (ButtonRect), `Editor/CanvasBuilder.cs`.

## Phụ lục 82 — Lựa chọn tiêu cực bên trái + các bảng đáy ngang đáy khung (06/12/2026)

User chốt: lựa chọn tiêu cực (bỏ, rời, huỷ, xoá, đăng xuất, để sau, đóng, bỏ qua) **luôn bên trái**; thanh đấu giá và các bảng / dòng nhắc neo đáy **đáy ngang đáy khung người chơi** (lề 26), không sát mép màn.

### Đổi chỗ nút (trái → phải)
- Thanh đấu giá: **Bỏ cuộc · Đặt giá** (`CanvasBuilder`, `TabletopUIManager.LayoutAuctionBar`).
- Chợ đen: **BỎ QUA · MUA**.
- Hộp hỏi Cài đặt (dùng chung): **RỜI VÁN · Ở LẠI**, **VẪN THOÁT / ĐĂNG XUẤT · HUỶ**, **XOÁ · HUỶ** (xoá tài khoản) — nút "có" đỏ bên trái (`SettingsPopupBuilder.BuildConfirm`; hộp một nút "Liên kết thất bại" vẫn ở giữa — `ConfirmDialog.ShowSingle`).
- Hộp Rời ván online: **RỜI VÁN · Ở LẠI**. Phòng chờ, hộp mời ra: **MỜI RA · HUỶ**.
- Hộp thông báo chung: **ĐÓNG · THỬ LẠI** (chưa vào được ván), **XOÁ · HUỶ** (xoá thư).
- Đã đúng sẵn, không đổi: HUỶ · MUA, ĐỂ SAU · TRANG BỊ NGAY, ĐÓNG · NẠP NGỌC, HUỶ · LƯU / GỬI / TIẾP TỤC, QUAY LẠI · CHƠI NGAY, ĐỂ SAU · LIÊN KẾT NGAY, ĐỂ SAU · MỞ HỘP THƯ, VỀ DANH SÁCH · MÀN TIẾP.

### Căn đáy (đơn vị Canvas, tính từ đáy vùng an toàn)
- Trước: bảng góc 26 · thanh đấu giá 12 · bảng mời tung 12 · kết quả xúc xắc / đồng xu 20 · dòng nhắc chọn đối thủ 94 · dòng nhắc chọn bảo vật 134 · bong bóng Hướng dẫn (khi không có thanh) 16.
- Sau: **tất cả 26**. Bảng chi tiết Cặp bảo vật ở khung dưới dời lên 4 (đáy 215) để vẫn nằm trên đỉnh thanh đấu giá (212).

### Cần làm (user)
Chạy lại: **Dựng pop-up Cài đặt → Dựng giao diện online → Dựng màn hình chính → Dựng Phòng chờ → Dựng dữ liệu Hướng dẫn (nút cài đặt trong ván) → Dựng Canvas UI** (mở scene Gameplay trước khi chạy Dựng Canvas UI). Hộp thông báo chung không cần dựng lại.

### Bổ sung: chân trang Loading + Đăng nhập (06/12/2026)
Logo FMOD, mẹo Loading, "Gặp sự cố khi đăng nhập?", số phiên bản: **đáy ngang nhau** trên một đường cách đáy 26 (`LoadingBuilder.FooterBaseline`). Chữ căn Baseline (chân chữ nằm trên đường đó, nét thả của p / g xuống dưới như chữ in), logo đặt đáy ảnh đúng đường đó (ảnh không có lề trong suốt). Trước đó căn theo tâm dọc nên chữ có dấu / nét thả lệch đáy logo. Chạy lại **Dựng màn Loading + Đăng nhập**.

## Phụ lục 83 — Việc lẻ cuối ngày 06/12 + soát căn chữ (06/12/2026)

### Đã làm chiều 06/12 (trước khi bàn giao)
- **Số 1–6 trên ô khay trống** (`Player3DStation` tự tạo chữ TextMeshPro 3D phẳng trên mặt ô, ẩn khi ô có bảo vật; `cellNumberAlpha` mặc định 0,45). Chờ user chọn bản mờ (0,45) hay rõ (1,0) qua ảnh `M_SoOKhay_Mo` / `M_SoOKhay_Ro`.
- **Bỏ 6 số trên khay của bảng chi tiết Cặp bảo vật** (user chốt): `PairDetailView` + `PairUIBuilder.BuildDetail` không còn ô số; chạm một dòng chỉ sáng viền dòng đó.
- Hướng dẫn màn 10: chơi xong là mở Xếp hạng (thắng hay thua); bảng kết quả gộp dòng mở khoá (hết đè dòng Quýt), bỏ "Lần thử thứ N".
- Kho đồ ▸ Xem cả bộ thẻ: bỏ các dòng đếm.
- Công cụ chụp: ghi `cap` (dải chữ hoa dòng đầu); `phan_tich_ui.js` thêm **chu_lech_doc** (chữ lệch dọc trong nút / viên) và **chan_chu_lech** (hai chữ cùng hàng lệch chân chữ 2–10 px); CaptureDriver chụp bảng CẶP BẢO VẬT rồi chạm đóng (trước đó bảng không đóng nên đè mọi ảnh ván đấu sau nó).

### Sửa bảng CẶP BẢO VẬT đầu ván (user chốt 06/12)
- **Ba nhãn cột** (CỘNG HƯỞNG · +3 xu / XUNG KHẮC · −3 xu / XUNG KHẮC · Đi tù) hiện lại thành **viên xanh / đỏ / tím viền trắng** như mockup B01. Lỗi cũ: nền viên nằm trong hàng xếp ngang nên bị ép cao 0 (chỉ còn vạch mảnh bên trái chữ) — thêm `IgnoreLayout` (`PairUIBuilder.BuildIntro`).
- **Cột Đi tù có dấu "+"** giữa 2 số như hai cột kia (mockup B01) — `PairIntroView`.
- **Bảng tin Xung khắc mất xu luôn ghi mức phạt của ván** ("[XUNG KHẮC] Bé Thử −3 xu"), kể cả khi người chơi không đủ xu — giống bảng giữa sân (trước đó ra "−0 xu") — `MatchText.Pair`.

### Soát căn chữ (lượt chụp `chup_06-12_soat2`, 730 ảnh)
- Lệch thật đều cùng một gốc: chữ một dòng trong nút / tab / viên dựng bằng `ShopBuilder.HText` căn **Midline** (giữa theo nét cao nhất, tính cả dấu) → chữ có dấu tụt 2–5 px so với nút cạnh: HUỶ / LƯU, ĐỂ SAU / MỞ HỘP THƯ, ĐÓNG / NẠP NGỌC, QUAY LẠI / CHƠI NGAY, phím số / VÀO, tab Chi tiết / Lịch sử, nút lọc Xem cả bộ thẻ, "Cần thêm", điều kiện mật khẩu, "Đổi email", tên ở Bốc thẻ.
- **Sửa (user chốt):** `HText` đổi sang **Capline** (giữa theo chiều cao chữ hoa, không tính dấu) — một dòng, áp cho cả 169 chỗ gọi trong 14 builder.
- Báo nhầm, giữ nguyên: chữ bị pop-up che; số Quýt / Ngọc lệch để chừa icon; dải NHẬT KÝ (mũi tên ở trên); bục 1-2-3; ruy băng XÁC NHẬN MUA; chữ trong viên giá đấu (viên chứa 2 chữ).

### Cần làm (user) — Unity
Chạy lại (theo thứ tự): **Dựng hộp báo → Dựng pop-up Cài đặt → Dựng màn Loading + Đăng nhập → Dựng giao diện online → Dựng màn Thành tựu → Dựng màn hình chính → Dựng màn Cửa hàng → Dựng màn Nhân vật → Dựng màn Kho đồ → Dựng Phòng chờ → Dựng pop-up Bốc thẻ → Dựng Canvas UI** (mở `Gameplay.unity` trước, xong Ctrl+S). Không cần: Dựng dữ liệu Hướng dẫn, Dựng màn thắng.

## Phụ lục 84 — Màn Chọn màn Hướng dẫn + bảng mở đầu màn (08/12/2026)

Theo `Docs/HANDOFF_Coinpybara_ManChonMan.md` (Phần A: màn chọn màn, phương án B7; Phần B: 10 bảng mở đầu `Chot_Man01–10`) + mockup `Docs/chon-man-mockup/`. Biên dịch kiểm tra sạch. Đã chạy trong bản sao chụp màn hình (build Windows, lượt `chup_08-12_*`); **chưa chạy trong Unity Editor của dự án**.

### User chốt 08/12
- **Bảng mở đầu hiện MỖI lần vào màn**; bỏ pop-up giới thiệu màn cũ trong ván. Từ màn chọn màn: bảng hiện ngay, ← về màn chọn màn, BẮT ĐẦU → Loading → ván (không hiện bảng lần nữa). Từ MÀN TIẾP / THỬ LẠI / màn bắt buộc: bảng phủ sân, ván đứng yên tới khi bấm BẮT ĐẦU. Màn bắt buộc (1–3 lần đầu) **không có nút ←**; ← trong ván → màn hình chính, màn chọn màn tự mở.
- **Chơi lại màn đã thắng:** không nhận thưởng lại; huy hiệu thưởng mờ 50 % (08/12 chiều user bỏ chữ "Đã nhận" — chỉ mờ).
- **Chuyển cảnh:** nền thẻ đang chọn phóng to phủ kín màn (~0,35 s) rồi nội dung bảng hiện dần; ← chạy ngược lại.
- **Băng thẻ đúng như mockup B7**, không ló thẻ ở mép (đã có thanh chấm + nút trước / sau). Thẻ ở tâm nghiêng liên tục như mockup.
- **Không có công tắc "giảm chuyển động"** — theo Cài đặt ▸ Chất lượng: **Thấp** đứng yên hết; **Vừa** thẻ nghiêng + ánh lấp lánh + vệt sáng chạy, nền và tia sáng đứng yên; **Cao** chạy hết.
- **Màu** theo bảng 3.2 / 10.2 của bàn giao, theo loại màn (bảo vật thấp / cao, Cơ Hội, Huyền Bí, Minigame, Tốt nghiệp).

### Đã làm
- **Màn chọn màn** = scene riêng `TutorialSelect` tải chồng lên màn hình chính (như Nhân vật / Cửa hàng). Thanh đầu (←, "Hướng dẫn", ví Quýt), băng 10 thẻ ba cỡ (244×290 ở tâm · 188×224 · 148×176) đổi cỡ liên tục theo vị trí, vuốt có lò xo bắt thẻ, chạm thẻ bên cạnh thì cuộn thẻ đó về tâm, thanh chấm + nút trước / sau (mờ ở hai đầu dãy), mốc "Bạn đang ở đây" bám thẻ đang tới. Mở màn: thẻ đang tới ở tâm (xong cả 10 thì thẻ cuối).
- **Bảng mở đầu màn**: một prefab dùng chung (`Resources/Tutorial/LevelIntroBoard.prefab`) đổi nền / viền chữ theo 6 bộ màu; nội dung (mục tiêu, 2 ý, ảnh thẻ trong khung kính, thưởng) nằm trong dữ liệu màn (`TutorialLevelData.intro`), số Quýt thưởng lấy từ cấu hình máy chủ lúc chạy.
- **Ánh lấp lánh + vệt sáng** trên thẻ đang tới: shader UI riêng (`Coinpybara/UI/CardFoil`, `CardSheen`), chạy được trong vùng cắt bo góc.
- **Ảnh:** bản sao nhỏ của ảnh lá bài (`Resources/TutorialCards/`, không mipmap; ảnh gốc trong ván không đổi), hoạ tiết nền thẻ + xúc xắc, icon bảng mở đầu là bản sao **cắt sát lề trong suốt** (`Sprites/UI/Tutorial/IntroIcons/`) cho to đúng như mockup.
- **Bỏ:** bảng chọn màn cũ trong màn hình chính (LevelPanel), pop-up giới thiệu màn trong ván, `TutorialLevelCard.cs`.

### Sửa sau lượt chụp soát 08/12
- Lúc đang vuốt, hai lớp nội dung thẻ (cỡ lớn + cỡ vừa) hiện chồng nhau ~50 % → đổi sang tắt hẳn lớp cũ rồi mới hiện lớp mới quanh điểm giữa (`TutorialSelectCard.Animate`).
- Tên màn trên thẻ cỡ vừa ngắt hai dòng dài đều nhau (`text-wrap: balance` của bàn giao) — trước đó "Thẻ Bảo Vật và cách nhận / bảo vật".
- Icon hai ý / thưởng trên bảng nhỏ hơn mockup ~20 % vì ảnh của dự án chừa lề trong suốt 13–39 % → dùng bản cắt sát.
- Chữ viền (màn chọn màn + bảng), đo trên ảnh chụp so với mockup — sửa bằng `Editor/TmpStroke.cs` (tính vật liệu theo đúng px viền / bóng của `text-shadow` mockup):
  - **Màu viền + bóng sáng hơn mockup** (#9E4A00 ra #CE9300, #17654A ra #55A993): màu viền / bóng của shader chữ TMP là thuộc tính [HDR], Unity không đổi sRGB → Linear như màu thường → ghi màu đã đổi sang Linear.
  - **Chữ mảnh như chữ thường giãn cách** (thân chữ "T" tiêu đề bảng 4: 5,4 px, mockup ~9 px): viền TMP nằm vắt ngang mép chữ, ăn mất nửa nét → nới mặt chữ thêm đúng nửa viền để viền chỉ nằm ngoài như CSS. Sau sửa: thân chữ 9,5 px, viền 2,3 px (mockup 9,3 / 2,4).
  - Thiếu bóng đổ → bóng cùng màu lệch xuống như `text-shadow 0 2px / 0 3px`.
  - Vật liệu: bảng `Coinpybara SDF - Intro Thin {bộ màu}` (tính ở chữ 21: viền 1 / bóng 2 px) + `- Intro Thick {bộ màu}` (chữ 40: 2 / 3 px); màn chọn màn `- ChonMan {màu} Mong` (chữ 14,5: 1 / 2), `… Day22` (tên thẻ ở tâm), `… Day40` (tiêu đề "Hướng dẫn").

### Sửa sau khi user chạy menu 08/12 trưa
- **Menu Dựng màn Chọn màn báo 2 lỗi đỏ** ("Chưa có cấu hình từ máy chủ" + "không có thưởng Quýt cho màn 4"): lúc lưu scene như mockup, builder đặt thẻ màn 4 thành thẻ đang tới → thẻ điền số Quýt từ cấu hình máy chủ, mà trong Editor chưa tải. Giờ lúc dựng không điền (chữ huy hiệu giữ `{quyt}` trong scene); lúc chạy vẫn điền, thiếu cấu hình vẫn báo lỗi như cũ (`TutorialSelectCard.SetStatus(…, resolveReward)`, `TutorialSelectController.EditorPreview`).
- **Dấu + ở ô Ngọc lệch so với khung** (màn hình chính + Cửa hàng): hình dấu cộng (`ShopSkin.PlusGlyph`) vẽ tâm nét ở 21/50 thay vì 25/50 → lệch lên-trái ~2 px ở màn 720 px (đo trên ảnh chụp: tâm dấu 1289,5 / 51,5, tâm hộp 1291,5 / 54,4). Sửa tâm về giữa ảnh; ảnh tự vẽ lại khi chạy menu. Cần chạy lại **Dựng màn hình chính** + **Dựng màn Cửa hàng**.
- **Vạch trắng mờ ở mép trên bảng mở đầu** (bàn giao: `inset 0 4px 0 rgba(255,255,255,.4)`): nền bảng phủ sát kính nên vạch trông như khe hở giữa bảng và mép màn → user chốt bỏ hẳn (lớp `VienTren`). Viền đen quanh bảng trong ảnh Device Simulator là vỏ máy, không phải khe hở (đo: hồng tới đúng mép trong vỏ; bản build Windows hồng tới cả 4 góc).
- **Màn đã thắng: huy hiệu thưởng chỉ mờ, bỏ chữ "Đã nhận"** (user chốt) — xoá `LevelIntroBoard.receivedItem` + chữ `DaNhan` trong builder.
- Cần chạy lại **Dựng bảng mở đầu màn** (sau đó **Dựng màn Chọn màn** như thứ tự cũ).

### Cần làm (user) — Unity
1. Chạy theo thứ tự: **Dựng dữ liệu Hướng dẫn → Dựng bảng mở đầu màn → Dựng màn Chọn màn → Dựng màn hình chính**. Giữa các menu Unity có thể hỏi lưu scene đang mở: chọn Save hay Don't Save đều được (menu chỉ tạo tạm rồi xoá).
2. Chơi thử: mở màn chọn màn từ màn hình chính (nút Hướng dẫn), vuốt / bấm trước-sau, BẮT ĐẦU trên thẻ đang tới, mở bảng màn đã xong (huy hiệu thưởng mờ) rồi ←; vào một màn bằng MÀN TIẾP để thấy bảng phủ sân, bấm ← trên bảng. Đổi Cài đặt ▸ Chất lượng Thấp / Vừa / Cao để xem hiệu ứng tắt dần.
3. Shader lấp lánh lần đầu biên dịch trên máy thật: nếu ánh sáng lệch chiều nghiêng của thẻ thì báo để đảo dấu (`_TiltShift`).

### Còn để ngỏ (báo user)
- Tiêu đề màn 3 trên thẻ ở tâm tự thu nhỏ còn ~14 px để vừa một dòng (bàn giao: 22 px, cho xuống hai dòng; ô tiêu đề thẻ chỉ cao một dòng vì phía dưới là nút BẮT ĐẦU). Màn 3 không bao giờ là thẻ "đang tới" ở màn này (chưa xong 3 màn bắt buộc thì chưa vào được màn hình chính).
- Tiêu đề màn 3 trên bảng tự co ~34 px (mockup 32 px), vẫn một dòng.
- Huy hiệu thưởng quá 520 thì tự thu nhỏ vừa cột trái.
- Thẻ đã xong / khoá ở tâm không có nút (đúng bàn giao) — chạm thẻ mới mở bảng.
- Nút trước / sau mờ ở hai đầu dãy, chạm thẻ bên cạnh thì cuộn về tâm: bàn giao không ghi, đã tự chọn.
- **Bóng chữ nhỏ trên thẻ ngắn hơn mockup:** font chữ hiện chỉ có SDF trải 0,1 cỡ chữ quanh nét (padding 9 ở cỡ mẫu 90), TMP không cho viền + bóng vượt khoảng đó. Chữ 13–16 trên thẻ: bóng 1,3 px (mockup 2); tên thẻ ở tâm 22: viền 1,8 / bóng 1,9 px (mockup 2 / 3). Chữ 18–40 trên bảng và tiêu đề "Hướng dẫn" đủ chỗ. Muốn đủ hẳn phải dựng thêm một font SDF padding lớn hơn chỉ cho chữ viền — chưa làm. Menu dựng in cảnh báo vàng ghi rõ số này (bình thường, không phải lỗi).
- **Viền chữ ở các màn cũ cũng sáng hơn Figma** (cùng gốc [HDR], vd "QUÀ LIÊN KẾT" navy #1E3A5F ra #6182A3) — user chọn ghi lại, sửa sau (danh sách lỗi hẹn sửa, nhóm Giao diện).

### Công cụ chụp
- `_CaptureMenus.cs`: chạy 15 menu dựng trong bản sao rồi build. Trước mỗi menu mở một scene trống — chạy không giao diện thì hộp "lưu scene đang sửa?" tự bị huỷ làm menu thoát giữa chừng mà không báo lỗi (lượt build đầu 08/12 dính lỗi này ở 9 menu dựng scene).
- `CaptureDriver.cs`: chụp đủ màn chọn màn (mở ra, đang vuốt, từng thẻ ở tâm, hai đầu dãy, chạm thẻ bên, phóng to / thu nhỏ, bảng Đã nhận, đồ hoạ Thấp / Vừa), bảng mở đầu cả 10 màn trong ván, ← trên bảng trong ván. Sửa nhãn màn: chờ scene cũ gỡ xong mới đọc số màn.
- `dung_trang_luoi.js`: trang soát ảnh có **lưới ô vuông bật / tắt** (phím G, cỡ ô 8–64, gốc lưới góc / vùng an toàn / tâm, đường chính, đường tâm, khung vùng an toàn, đo bằng kéo chuột).
- Lượt cuối `C:\Unity\Coinpybara_ChupManHinh\chup_08-12_chonman4` (835 ảnh, 0 lỗi console, độ phủ 53/58 — 5 tên còn lại là ảnh / prefab nội bộ). Trang soát: artifact "Soát giao diện Coinpybara — lưới căn UI" (https://claude.ai/artifact/QTxhs8yM3BemDfmUPgy7Dp), 209 tấm ghép, đăng hai lần vì quá 64 MB một lần.

### File
- **Mới:** `Scripts/TutorialSelect/` (TutorialSelectScene, TutorialSelectController, TutorialSelectCard, TutorialSelectBand), `Scripts/Tutorial/LevelIntroBoard.cs`, `Scripts/Tutorial/TutorialTheme.cs`, `Scripts/UI/MotionLevel.cs`, `FitFrame.cs`, `PatternDrift.cs`, `Scripts/UI/Foil/` (CardFoil, CardSheen), `Shaders/UI/CardFoil.shader`, `CardSheen.shader`, `Editor/TutorialSelectBuilder.cs`, `LevelIntroBoardBuilder.cs`, `TutorialArt.cs`, `CardFoilAssets.cs`, `TmpStroke.cs`, `Sprites/UI/Tutorial/Pattern_TheXucXac.png`.
- **Sửa:** `Tutorial/TutorialLevelData.cs` (LevelIntroInfo), `Tutorial/TutorialManager.cs` (bảng mở đầu thay pop-up cũ, SkipIntroBoardOnce), `Menu/MainMenuController.cs` (mở scene chọn màn ở mọi chỗ), `Editor/TutorialBuilder.cs` (nội dung 10 bảng), `MainMenuBuilder.cs` (bỏ LevelPanel), `SceneOrder.cs` (thêm TutorialSelect).
- **Xoá:** `Menu/TutorialLevelCard.cs`.
