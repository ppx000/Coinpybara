# Coinpybara – Bộ asset giao diện sảnh chính

Tài liệu cho **Claude Code** đưa bộ ảnh giao diện (tạo trong Figma, page `Coinpybara UI Assets`) vào project Unity.

- Canvas tham chiếu: **1920×1080**, màn hình ngang.
- Tất cả ảnh là PNG, xuất ở 1x. Mọi ảnh, trừ hình nền, đều có nền trong suốt.
- Ảnh mockup tham khảo: `Docs/MainMenu_Mockup.png`.

---

## 1. Cài đặt

1. Giải nén `Coinpybara_UI_Assets.zip` vào **thư mục gốc của project Unity**. Zip đã có sẵn đúng cấu trúc `Assets/...` và `Docs/...`.
2. Trong zip có:

```
Assets/Sprites/UI/Frames/      Khung và nút 9-slice (6 file)
Assets/Sprites/UI/MainMenu/    Icon, ảnh nút chế độ, hình nền, icon wifi/pin (19 file)
Docs/                          Tài liệu này, mockup, ảnh xem trước pin đầy
```

3. Làm tiếp theo checklist ở mục 9.

---

## 2. Danh sách file

### 2.1 Khung và nút 9-slice — `Assets/Sprites/UI/Frames/`

| File | Cỡ (px) | Dùng ở | Image Type |
|---|---|---|---|
| `Frame_Panel.png` | 256×256 | Avatar, Cửa hàng, nút vuông Cài đặt/Hộp thư, thẻ "Màn tiếp theo" | Sliced (ô vuông nhỏ hơn 112px: Simple) |
| `Frame_Pill.png` | 512×128 | Tên người chơi, Chat thế giới, thanh Quýt, bảng tên capy | Sliced, dạng viên thuốc (xem mục 4.2) |
| `Button_Orange.png` | 256×160 | Nút chính: Chế độ Thường, CHƠI, Gửi | Sliced |
| `Button_Blue.png` | 256×160 | Nút Hướng dẫn | Sliced |
| `Button_Purple.png` | 256×160 | Nút Xếp hạng | Sliced |
| `Button_Gray.png` | 256×160 | Nút phụ: Quay lại | Sliced |

### 2.2 Icon — `Assets/Sprites/UI/MainMenu/` (256×256, Image Type Simple, bật Preserve Aspect)

| File | Nội dung | Dùng ở |
|---|---|---|
| `Icon_Quyt.png` | Quả quýt | Thanh tiền Quýt |
| `Icon_Settings.png` | Bánh răng xanh | Nút Cài đặt |
| `Icon_Mail.png` | Phong bì tim hồng | Nút Hộp thư |
| `Icon_WorldChat.png` | Loa vàng | Chat thế giới |
| `Icon_Send.png` | Máy bay giấy | Nút Gửi trong hộp nhắn tin |
| `Icon_Shop.png` | Quầy hàng mái cam | Cửa hàng |
| `Icon_Ranking.png` | Cúp vàng | Nút Xếp hạng |
| `Icon_Achievement.png` | Huy chương | Thanh dưới: Thành tựu |
| `Icon_Quest.png` | Bìa kẹp hồ sơ + bút chì | Thanh dưới: Nhiệm vụ |
| `Icon_Character.png` | Đầu capy (nhìn thẳng) | Avatar, thanh dưới: Nhân vật |
| `Icon_Inventory.png` | Ba lô cam | Thanh dưới: Kho đồ |

### 2.3 Ảnh trên nút chế độ — `Assets/Sprites/UI/MainMenu/` (512×512, Simple, Preserve Aspect)

| File | Nội dung | Dùng ở |
|---|---|---|
| `Mode_Normal.png` | Capy ôm đồng xu, búa đấu giá, xúc xắc | Nút Chế độ Thường |
| `Mode_Tutorial.png` | Capy đeo kính đọc sách, mũ tốt nghiệp | Nút Hướng dẫn |

### 2.4 Hình nền — `Assets/Sprites/UI/MainMenu/`

| File | Cỡ | Ghi chú |
|---|---|---|
| `BG_MainMenu.png` | 1920×1080 | Không trong suốt. Giữa màn hình có bệ tròn trống để đặt capy 3D trên mây. Image Simple, kéo full màn hình. |

### 2.5 Thanh trạng thái (wifi, pin) — `Assets/Sprites/UI/MainMenu/` (256×256)

| File | Nội dung | Cách dùng |
|---|---|---|
| `Icon_Wifi_Good.png` | Chấm tròn + 2 vạch, **xanh lá** | Mạng khỏe |
| `Icon_Wifi_Medium.png` | Chấm tròn + 1 vạch, **cam** | Mạng trung bình |
| `Icon_Wifi_Weak.png` | Chỉ chấm tròn, **đỏ** | Mạng kém hoặc mất mạng |
| `Icon_Battery_Shell.png` | Vỏ pin rỗng, lòng xanh đậm | Lớp dưới |
| `Icon_Battery_Fill.png` | Thanh pin xanh bạc hà, đặt khớp vào lòng vỏ | Lớp trên, Image Type **Filled** |

Ba ảnh wifi có chấm tròn và các vạch nằm cùng vị trí, nên chỉ cần đổi `sprite` là icon không bị nhảy chỗ. `Icon_Battery_Shell` và `Icon_Battery_Fill` cùng cỡ 256×256 và khớp nhau khi chồng cùng một RectTransform. `Docs/Icon_Battery_FullPreview.png` là ảnh xem trước lúc pin đầy, không đưa vào Assets.

---

## 3. Import settings (mọi file trong `Assets/Sprites/UI/`)

| Thiết lập | Giá trị |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single |
| Mesh Type | **Full Rect** (bắt buộc với ảnh 9-slice) |
| Pixels Per Unit | 100 |
| Alpha Is Transparency | Bật |
| Generate Mip Maps | Tắt |
| Compression | None, hoặc High Quality |
| Max Size | 2048 (đủ cho hình nền 1920) |
| Sprite Border | Theo bảng ở mục 4, chỉ áp cho file trong `Frames/` |

Có thể tự động hoá bằng AssetPostprocessor ở mục 8.1.

---

## 4. Thông số 9-slice

Số đo lấy từ ảnh thật, tính bằng pixel trên ảnh gốc. Trong code, `TextureImporter.spriteBorder` là `Vector4(left, bottom, right, top)`. Trong Sprite Editor, các ô hiển thị theo thứ tự L, R, T, B.

| File | Left | Bottom | Right | Top | Lề trong suốt (L, B, R, T) |
|---|---|---|---|---|---|
| `Frame_Panel` | 56 | 56 | 56 | 56 | 26, 26, 26, 26 |
| `Frame_Pill` | 60 | 64 | 60 | 64 | 19, 23, 19, 23 |
| `Button_Orange` | 49 | 56 | 49 | 66 | 17, 18, 17, 18 |
| `Button_Blue` | 48 | 48 | 48 | 69 | 19, 13, 19, 12 |
| `Button_Purple` | 49 | 43 | 49 | 49 | 17, 17, 17, 17 |
| `Button_Gray` | 40 | 47 | 41 | 61 | 10, 9, 10, 10 |

### 4.1 Lưu ý chung
- **Lề trong suốt:** ảnh có lề trong suốt quanh hình, ví dụ panel 256px thì phần nhìn thấy chỉ khoảng 204px. Border ở trên đã tính cả lề. Vì vậy một RectTransform 140×140 sẽ hiện khung nhìn thấy khoảng 112×112. Nếu muốn khung nhìn thấy đúng bằng ô thì tăng cỡ RectTransform thêm khoảng 25%.
- **Viền trên của nút dày hơn** vì có dải bóng sáng. Đừng hạ border Top xuống, nếu không dải bóng sẽ bị kéo giãn.
- **Ô vuông nhỏ** (Cài đặt, Hộp thư 74×74): tổng border của `Frame_Panel` là 112px, lớn hơn ô, nên dùng **Image Type = Simple + Preserve Aspect**. Ảnh vuông thu nhỏ đều nên góc không méo. Với ô vuông lớn hơn 112px thì Simple hay Sliced đều được.
- Pixels Per Unit Multiplier: border hiển thị trên Canvas = `border_px / pixelsPerUnitMultiplier` (sprite PPU 100, Canvas Reference PPU 100). Ô nhỏ hơn tổng border thì phải tăng multiplier, nếu không góc sẽ chồng lên nhau.

### 4.2 `Frame_Pill` là hình viên thuốc
Border Top + Bottom = 128, bằng **toàn bộ chiều cao ảnh**, nên ảnh chỉ được kéo ngang. Như vậy hai đầu tròn luôn là nửa hình tròn đúng.
- Mỗi Image dùng `Frame_Pill` đặt **`pixelsPerUnitMultiplier = 128 / chiều cao RectTransform`**. Ví dụ: cao 60 → 2.13, cao 64 → 2.0, cao 58 → 2.21.
- Không dùng `Frame_Pill` cho khung cao, có góc vuông. Thanh dưới (720×116) trong mockup là khung chữ nhật bo góc riêng, xem mục 7.

---

## 5. Màu và chữ

| Màu | Mã | Dùng cho |
|---|---|---|
| Xanh đậm | `#1E3A5F` | Viền chữ, nền pill, hộp nhắn tin (alpha khoảng 55%) |
| Xanh trời | `#6EC6FF` | Viền panel |
| Xanh viền sáng | `#8FD3FF` | Viền thanh dưới, thanh tiến độ |
| Xanh bạc hà | `#7EE0B5` | Thanh tiến độ "Hướng dẫn 3/10" |
| Cam quýt | `#FF9F2E` | Nút chính |

- **Chữ:** màu trắng, viền xanh đậm `#1E3A5F`. Với TextMeshPro: Outline Thickness khoảng 0.2–0.25, Outline Color `#1E3A5F`.
- **Font:** **Baloo 2** (ExtraBold cho tiêu đề và nút, Bold cho chữ thường), có hỗ trợ tiếng Việt. Khi tạo TMP Font Asset phải đưa đủ bộ ký tự tiếng Việt vào (Character Set: Unicode Range hoặc Custom Characters).
- Không có ảnh nào chứa chữ, toàn bộ chữ do Unity vẽ.

---

## 6. Thanh trạng thái theo trạng thái thật

### 6.1 Wifi: 3 trạng thái
- Một `Image` dùng chung, đổi `sprite` theo chất lượng mạng.
- Unity không đọc được cường độ sóng wifi trên mọi nền tảng, nên ước lượng như sau:
  - `Application.internetReachability == NotReachable` → `Icon_Wifi_Weak`
  - Còn lại thì đo ping tới server game: ≤ 100 ms → Good, ≤ 250 ms → Medium, chậm hơn hoặc lỗi → Weak.
- Ngưỡng ping để chỉnh trong Inspector. Nếu game có server riêng, nên đo RTT tới server đó thay cho `8.8.8.8`.

### 6.2 Pin: vỏ + thanh Filled
- `Icon_Battery_Shell` (Image Simple) và `Icon_Battery_Fill` (Image **Filled**, Fill Method **Horizontal**, Fill Origin **Left**) chồng lên cùng một RectTransform.
- Thanh xanh trong `Icon_Battery_Fill` không phủ hết ảnh mà chỉ nằm ở **x 46 → 193** (rộng 147px) trên ảnh rộng 256px. Image Filled lại cắt theo toàn bộ chiều rộng ảnh, nên phải quy đổi: `fillAmount = (46 + level × 147) / 256`, với `level` là mức pin từ 0 đến 1. Pin 0% → 0.18 (vừa hết thanh), pin 100% → 0.75 (đầy thanh).
- `level = SystemInfo.batteryLevel`. Hàm này trả về -1 khi không đọc được, ví dụ trong Editor hay trên desktop không có pin; khi đó hiện đầy.

Script mẫu ở mục 8.2.

---

## 7. Bố cục màn hình chính (theo `Docs/MainMenu_Mockup.png`)

Toạ độ tính từ góc **trên-trái** của khung 1920×1080. Trong Unity đặt anchor top-left, pivot (0, 1), `anchoredPosition = (x, -y)`. Phần tử nằm bên phải hoặc dưới màn hình có thể đổi anchor cho hợp, nhưng giữ nguyên toạ độ tương đương.

| Vùng | x, y | Cỡ | Sprite / ghi chú |
|---|---|---|---|
| Hình nền | 0, 0 | 1920×1080 | `BG_MainMenu` (stretch full) |
| Avatar: khung | 40, 32 | 140×140 | `Frame_Panel` |
| Avatar: ảnh | 62, 54 | 96×96 | `Icon_Character` |
| Tên người chơi | 196, 40 | 340×60 | `Frame_Pill`, alpha 0.9, chữ cỡ 30, căn trái, lề trái 26 |
| Thanh tiến độ: nền | 202, 116 | 380×36 | Bo tròn 18, `#1E3A5F` alpha 0.75, viền `#8FD3FF` 2px |
| Thanh tiến độ: phần đầy | 206, 120 | (372×tỉ lệ)×28 | Gradient bạc hà, Image Filled Horizontal; chữ "Hướng dẫn 3/10" cỡ 20 |
| Chat thế giới | 680, 44 | 560×60 | `Frame_Pill` alpha 0.85 + `Icon_WorldChat` (688, 48, 52×52), chữ cỡ 24 bắt đầu từ x=748 |
| Quýt | 1274, 41 | 300×64 | `Frame_Pill` alpha 0.9 + `Icon_Quyt` (1282, 46, 54×54), số cỡ 32 trong vùng x 1340–1548 |
| Cài đặt | 1596, 36 | 74×74 | `Frame_Panel` (Simple) + `Icon_Settings` (1610, 50, 46×46) |
| Hộp thư | 1686, 36 | 74×74 | `Frame_Panel` (Simple) + `Icon_Mail` (1700, 50, 46×46) |
| Wifi | 1782, 50 | 44×44 | `Icon_Wifi_*` (đổi theo trạng thái) |
| Pin | 1828, 45 | 56×56 | `Icon_Battery_Shell` + `Icon_Battery_Fill` (Filled) |
| Cửa hàng | 40, 250 | 140×140 | `Frame_Panel` + `Icon_Shop` (73, 268, 74×74) + chữ "Cửa hàng" cỡ 17, nằm trong khung |
| Capy 3D trên mây | giữa | khoảng 600×560 | Unity dựng 3D. Mockup đang dùng tạm `Mode_Normal` ở (660, 280) |
| Bảng tên capy | 810, 851 | 300×58 | `Frame_Pill` alpha 0.9, chữ cỡ 29 căn giữa |
| Chế độ Thường | 1350, 250 | 530×250 | `Button_Orange` + `Mode_Normal` (1360, 262, 230×230), chữ "Chế độ\nThường" cỡ 58 trong vùng x 1592–1856 |
| Hướng dẫn | 1350, 530 | 255×190 | `Button_Blue` + `Mode_Tutorial` (1425, 542, 104×104), chữ cỡ 26 trong vùng y 646–688 |
| Xếp hạng | 1625, 530 | 255×190 | `Button_Purple` + `Icon_Ranking` (1701, 542, 104×104), chữ cỡ 26 trong vùng y 646–688 |
| Hộp nhắn tin | 40, 880 | 540×168 | Bo tròn 24, `#1E3A5F` alpha 0.55; chữ cỡ 24 ở (64, 896); `Icon_Send` (512, 976, 56×56) |
| Thanh dưới: khung | 1160, 932 | 720×116 | **Không dùng sprite.** Bo góc 26, gradient dọc `#2A4E7F` → `#1E3A5F` alpha 0.85, viền trong `#8FD3FF` 3px. Trong Unity dùng Image + rounded-rect sprite trơn, hoặc vẽ bằng shader hay package bo góc. |
| Thanh dưới: 4 icon | y = 944, x = 1237 / 1407 / 1577 / 1747 | 56×56 | `Icon_Achievement`, `Icon_Quest`, `Icon_Character`, `Icon_Inventory` |
| Thanh dưới: nhãn | y = 1002, mỗi nhãn rộng 150, tâm tại x icon + 28 | cao 30 | "Thành tựu", "Nhiệm vụ", "Nhân vật", "Kho đồ", cỡ 19 |

Quy tắc: **icon và chữ không được tràn ra ngoài khung chứa.** Chữ dài thì bật Auto Size của TMP, giới hạn trong vùng đã ghi.

---

## 8. Code mẫu

### 8.1 Tự đặt import settings và border 9-slice

Đặt ở `Assets/Editor/CoinpybaraUISpriteImporter.cs`. Script chỉ áp cho file trong `Assets/Sprites/UI/`. Sau khi thêm script, chuột phải vào thư mục `Assets/Sprites/UI` → Reimport.

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CoinpybaraUISpriteImporter : AssetPostprocessor
{
    // Vector4(left, bottom, right, top), pixel trên ảnh gốc
    static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "Frame_Panel",   new Vector4(56, 56, 56, 56) },
        { "Frame_Pill",    new Vector4(60, 64, 60, 64) },
        { "Button_Orange", new Vector4(49, 56, 49, 66) },
        { "Button_Blue",   new Vector4(48, 48, 48, 69) },
        { "Button_Purple", new Vector4(49, 43, 49, 49) },
        { "Button_Gray",   new Vector4(40, 47, 41, 61) },
    };

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/UI/")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;

        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        importer.spriteBorder = Borders.TryGetValue(name, out var b) ? b : Vector4.zero;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
```

### 8.2 Thanh trạng thái (wifi + pin)

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StatusBarView : MonoBehaviour
{
    [Header("Wifi")]
    [SerializeField] Image wifiImage;
    [SerializeField] Sprite wifiGood;    // Icon_Wifi_Good
    [SerializeField] Sprite wifiMedium;  // Icon_Wifi_Medium
    [SerializeField] Sprite wifiWeak;    // Icon_Wifi_Weak
    [SerializeField] string pingHost = "8.8.8.8"; // nên đổi sang IP server game
    [SerializeField] int goodMs = 100;
    [SerializeField] int mediumMs = 250;
    [SerializeField] float pingTimeout = 2f;

    [Header("Battery")]
    [SerializeField] Image batteryFill;  // Icon_Battery_Fill, Image Type = Filled, Horizontal, Origin Left

    [SerializeField] float refreshInterval = 5f;

    IEnumerator Start()
    {
        while (true)
        {
            UpdateBattery();
            yield return UpdateWifi();
            yield return new WaitForSecondsRealtime(refreshInterval);
        }
    }

    // Thanh xanh trong Icon_Battery_Fill nằm ở x 46..193 trên ảnh rộng 256px
    const float FillStartPx = 46f, FillWidthPx = 147f, SpriteWidthPx = 256f;

    void UpdateBattery()
    {
        float level = SystemInfo.batteryLevel;   // 0..1, hoặc -1 nếu không đọc được
        if (level < 0f) level = 1f;
        batteryFill.fillAmount = (FillStartPx + Mathf.Clamp01(level) * FillWidthPx) / SpriteWidthPx;
    }

    IEnumerator UpdateWifi()
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            wifiImage.sprite = wifiWeak;
            yield break;
        }

        var ping = new Ping(pingHost);       // không chạy trên WebGL
        float t = 0f;
        while (!ping.isDone && t < pingTimeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        int ms = ping.isDone ? ping.time : -1;
        ping.DestroyPing();

        if (ms >= 0 && ms <= goodMs) wifiImage.sprite = wifiGood;
        else if (ms >= 0 && ms <= mediumMs) wifiImage.sprite = wifiMedium;
        else wifiImage.sprite = wifiWeak;
    }
}
```

---

## 9. Checklist cho Claude Code

- [ ] Giải nén zip vào thư mục gốc project. Kiểm tra đủ 6 file trong `Frames/` và 19 file trong `MainMenu/`.
- [ ] Thêm `Assets/Editor/CoinpybaraUISpriteImporter.cs` (mục 8.1), rồi Reimport `Assets/Sprites/UI`. Kiểm tra border trong Sprite Editor khớp bảng mục 4.
- [ ] Cập nhật builder màn hình chính:
  - [ ] Đổi tên file khung/nút sang bộ mới: `Frame_Panel`, `Frame_Pill`, `Button_Orange`, `Button_Blue`, `Button_Purple`, `Button_Gray`. Bỏ tên của bộ vàng–nâu cũ.
  - [ ] Image dùng khung/nút: Type = **Sliced**, Fill Center bật.
  - [ ] Image dùng `Frame_Pill`: `pixelsPerUnitMultiplier = 128 / height` (mục 4.2).
  - [ ] Ô Cài đặt và Hộp thư 74×74: Image Type = **Simple**, Preserve Aspect.
  - [ ] Icon và ảnh chế độ: Simple + Preserve Aspect.
  - [ ] Đặt vị trí và cỡ theo bảng mục 7.
  - [ ] Thanh dưới: khung chữ nhật bo góc 26, **không** dùng `Frame_Pill`.
- [ ] Đổi toàn bộ chữ sang màu trắng, viền `#1E3A5F`, font Baloo 2 có bộ ký tự tiếng Việt.
- [ ] Thêm `StatusBarView` (mục 8.2). Gán 3 sprite wifi, Image wifi và `Icon_Battery_Fill` (Filled). Xoá chữ placeholder pin/wifi cũ nếu có.
- [ ] Chạy menu dựng lại màn hình, rồi so với `Docs/MainMenu_Mockup.png`: không méo góc, không có icon hay chữ tràn khỏi khung.
