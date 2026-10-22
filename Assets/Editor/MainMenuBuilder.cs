using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Menu;
using Coinpybara.Player;
using Coinpybara.Tutorial;
using static Coinpybara.EditorTools.UIKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene màn hình chính (menu Coinpybara ▸ Dựng màn hình chính). Cần catalog Hướng dẫn có sẵn
    /// (bảng chọn màn trỏ tới nó) — chưa có thì báo chạy Dựng dữ liệu Hướng dẫn trước.
    /// Prefab nút MENU trong ván (<see cref="BuildInGameMenuPrefab"/>) cũng nằm ở file này nhưng do
    /// TutorialBuilder gọi, vì catalog trỏ tới nó.
    ///
    /// Bố cục theo mockup 21/10/2026 (Phụ lục 16 của walkthrough): capy 3D ngồi trên mây giữa màn
    /// hình, khung người chơi trái trên, Quýt · Cài đặt · Hộp thư · pin · wifi phải trên, chat thế giới
    /// giữa trên, hộp nhắn tin trái dưới, Thành tựu · Nhiệm vụ · Nhân vật · Kho đồ phải dưới, các
    /// nút chế độ chơi bên phải.
    ///
    /// ẢNH: icon và hình nền đọc từ Assets/Sprites/UI/MainMenu/&lt;tên&gt;.png (danh sách tên ở
    /// <see cref="MenuSpriteDir"/>). Chưa có ảnh thì builder dùng chữ hoặc ô màu thay — bỏ ảnh vào
    /// rồi chạy lại menu là ảnh hiện lên, không phải sửa code.
    ///
    /// Scene màn hình chính là đồ sinh ra: chạy lại là dựng mới hoàn toàn. Muốn trang trí tay
    /// thì sửa ở đây, hoặc thôi không chạy lại builder nữa.
    /// </summary>
    public static class MainMenuBuilder
    {
        private const string Who = "MainMenuBuilder";

        // Bảng chọn màn và nền dự phòng vẫn theo tông nâu tối cũ.
        private static readonly Color ColBg     = new Color(0.10f, 0.08f, 0.055f);
        private static readonly Color ColPanel  = new Color(0.071f, 0.063f, 0.043f, 0.88f);
        // Màn hình chính tông sáng (Docs/figma-ui-assets.md mục 5).
        private static readonly Color ColNavy       = new Color(0.118f, 0.227f, 0.373f);   // #1E3A5F
        private static readonly Color ColRim        = new Color(0.561f, 0.827f, 1.000f);   // #8FD3FF
        private static readonly Color ColMint       = new Color(0.494f, 0.878f, 0.710f);   // #7EE0B5
        private static readonly Color ColOrangeText = new Color(0.90f, 0.45f, 0.05f);
        private static readonly Color ColSky        = new Color(0.62f, 0.85f, 1.00f);      // nền máy quay khi chưa có ảnh nền

        /// <summary>
        /// Thư mục ảnh của màn hình chính. Tên file builder tìm (thiếu file nào thì phần đó dùng chữ thay):
        ///   BG_MainMenu       — hình nền 1920×1080 sau lưng capy (có ảnh thì bỏ bệ tròn 3D, vì nền đã vẽ sẵn bệ)
        ///   Mode_Normal       — ảnh trên nút Chế độ Thường (thiếu: cắt từ mặt lưng thẻ CAPYCOIN)
        ///   Mode_Tutorial     — ảnh trên nút Hướng dẫn (thiếu: cắt từ thẻ Bảo vật 1)
        ///   Icon_Quyt, Icon_Settings, Icon_Mail, Icon_WorldChat, Icon_Send, Icon_Shop, Icon_Ranking,
        ///   Icon_Achievement, Icon_Quest, Icon_Character, Icon_Inventory
        ///   Icon_Wifi_Good / _Medium / _Weak, Icon_Battery_Shell + Icon_Battery_Fill
        /// Khung và nút lấy ở Assets/Sprites/UI/Frames_Bright/. Khung bo góc của thanh dưới, hộp nhắn tin,
        /// thanh tiến độ thì vẽ bằng code vào thư mục con Generated/.
        /// </summary>
        internal const string MenuSpriteDir = "Assets/Sprites/UI/MainMenu/";
        private const string GeneratedDir = MenuSpriteDir + "Generated";
        private const string MaterialDir = "Assets/Materials/Menu";

        // ---------- Sân khấu 3D giữa màn hình ----------
        private const string HeroModelPath = "Assets/Prefabs/CapyModels/CapyModel_Capybara_Fish.prefab";
        /// <summary>Xoay cả cụm mây + capy. Model nhìn về +Z, máy quay đứng phía -Z → 180 là nhìn thẳng; lệch 20° cho có khối.</summary>
        private const float StageYaw = 160f;
        private const float PlatformTop = -0.3f;     // mặt bệ tròn, dưới đáy mây (mây ở y = 0)
        private const float PlatformRadius = 1.4f;
        // Máy quay nhìn vào điểm (0, CamLookY, 0) từ khoảng cách CamDistance, chúc xuống CamPitch độ.
        // Capy to/nhỏ quá thì đổi CamDistance; cao/thấp quá thì đổi CamLookY (tăng = capy tụt xuống).
        private const float CamLookY = 0.95f;   // 0.75 → 0.95 (21/10): capy hạ ~55px cho ngồi lên bệ gỗ của BG_MainMenu
        private const float CamDistance = 7.5f;
        private const float CamPitch = 10f;
        private const float CamFov = 30f;

        [MenuItem("Coinpybara/Dựng màn hình chính", false, 23)]
        private static void Build()
        {
            var catalog = SceneOrder.Catalog();
            if (catalog == null)
            {
                Debug.LogError($"[{Who}] Chưa có {TutorialBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước, " +
                               "vì bảng chọn màn của màn hình chính trỏ tới catalog đó.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string path = BuildMenuScene(catalog);
            SceneOrder.Apply();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Màn hình chính: {path}.");
        }

        [MenuItem("Coinpybara/Công cụ lẻ/Xoá tiến trình người chơi", false, 114)]
        private static void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog("Xoá tiến trình người chơi",
                "Xoá Quýt, các màn Hướng dẫn đã xong, số lần thua, vật phẩm và tính năng đã mở khoá " +
                "(PlayerPrefs của máy này).", "Xoá", "Huỷ")) return;
            PlayerProfile.ResetAll();
            Debug.Log("[MainMenuBuilder] Đã xoá tiến trình — màn 1 mở, các màn sau khoá lại.");
        }

        // ============================================================
        //  SCENE MÀN HÌNH CHÍNH
        // ============================================================

        /// <summary>Dựng lại scene màn hình chính. Trả về đường dẫn scene, hoặc null nếu không dựng được.</summary>
        internal static string BuildMenuScene(TutorialCatalog catalog)
        {
            string name = string.IsNullOrEmpty(catalog.menuScene) ? "MainMenu" : catalog.menuScene;
            string path = $"Assets/Scenes/{name}.unity";

            // Scene màn hình chính đang mở chung với scene khác: tự đóng, dựng lại, rồi mở lại như cũ.
            var opened = SceneManager.GetSceneByPath(path);
            bool reopen = false, reopenSingle = false;
            if (opened.isLoaded)
            {
                if (opened.isDirty && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { opened }))
                    return path;   // bấm Huỷ ở hộp hỏi lưu
                reopen = true;
                // Unity không cho đóng scene cuối cùng → chuyển tạm sang một scene trống.
                reopenSingle = SceneManager.sceneCount <= 1;
                if (reopenSingle) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else EditorSceneManager.CloseScene(opened, true);
            }

            var previousActive = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);   // RenderSettings (ánh sáng môi trường) ghi vào scene đang active

            var cam = BuildCamera(scene);
            BuildStage(scene);
            BuildBackground(scene, cam);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = MakeCanvasRoot("[Canvas_MainMenu]", 0);
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            BuildMenuUI(root, catalog);

            EditorSceneManager.SaveScene(scene, path);
            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            if (reopen) EditorSceneManager.OpenScene(path, reopenSingle ? OpenSceneMode.Single : OpenSceneMode.Additive);
            return path;
        }

        // ============================================================
        //  3D: MÁY QUAY, CAPY TRÊN MÂY, BỆ TRÒN, ÁNH SÁNG
        // ============================================================

        private static Camera BuildCamera(Scene scene)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColSky;
            cam.fieldOfView = CamFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;

            var target = new Vector3(0f, CamLookY, 0f);
            camGo.transform.position = target + Quaternion.Euler(CamPitch, 0f, 0f) * new Vector3(0f, 0f, -CamDistance);
            camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position);
            SceneManager.MoveGameObjectToScene(camGo, scene);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.76f, 0.84f);   // trời sáng, hơi xanh
            RenderSettings.fog = false;

            var lightGo = new GameObject("Directional Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(45f, 20f, 0f);   // rọi từ phía máy quay, chếch trái
            SceneManager.MoveGameObjectToScene(lightGo, scene);
            return cam;
        }

        /// <summary>
        /// Capy ngồi trên mây — cùng cấu trúc Visual/Cloud/Rider với Player_Capy nên dùng lại được
        /// CapyCloudRider (đứng yên thì chỉ bồng bềnh, lắc nhẹ, mây phồng xẹp).
        /// </summary>
        private static void BuildStage(Scene scene)
        {
            var stage = new GameObject("[3D_MenuStage]");
            SceneManager.MoveGameObjectToScene(stage, scene);

            var capy = new GameObject("MenuCapy").transform;
            capy.SetParent(stage.transform, false);
            // Xoay cụm SAU khi đo khung bao (cuối hàm), để khung bao tính trong toạ độ chưa xoay.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(capy, false);

            Transform cloud = null;
            var cloudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CloudBuilder.CloudPrefabPath);
            if (cloudPrefab != null)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, scene);
                c.name = "Cloud";
                cloud = c.transform;
                cloud.SetParent(visual, false);
            }
            else Debug.LogWarning($"[{Who}] Không thấy {CloudBuilder.CloudPrefabPath} — chạy Coinpybara ▸ Dựng sân đấu một lần để tạo mây.");

            var cloudMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CloudBuilder.MeshPath);
            float cloudTop = cloudMesh != null ? cloudMesh.bounds.max.y : 0.6f;
            var rider = new GameObject("Rider").transform;
            rider.SetParent(visual, false);
            rider.localPosition = new Vector3(0f, cloudTop - CloudBuilder.RiderSink, 0f);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HeroModelPath);
            if (model != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                m.name = "Model";
                m.transform.SetParent(rider, false);
            }
            else Debug.LogWarning($"[{Who}] Không thấy {HeroModelPath} — chạy Coinpybara ▸ Dựng sân đấu một lần để tạo model capy.");

            var bob = capy.gameObject.AddComponent<CapyCloudRider>();
            bob.visual = visual;
            bob.cloud = cloud;
            bob.rider = rider;
            bob.bankPerTurnRate = 0f;   // xoay bằng tay thì không nghiêng như đang rẽ khi bay

            // Kéo để xoay: vùng bấm là hộp bao quanh mây + capy (bỏ hạt lấp lánh, bay lung tung ngoài cụm).
            var bounds = new Bounds(Vector3.up * 0.8f, Vector3.zero);
            bool any = false;
            foreach (var r in capy.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) bounds = r.bounds; else bounds.Encapsulate(r.bounds);
                any = true;
            }
            if (!any) bounds = new Bounds(Vector3.up * 0.8f, new Vector3(1.8f, 1.8f, 1.6f));
            var box = capy.gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center;            // cụm đang ở gốc toạ độ, chưa xoay → world = local
            box.size = bounds.size * 1.1f;
            capy.gameObject.AddComponent<MenuCapySpin>();
            capy.localRotation = Quaternion.Euler(0f, StageYaw, 0f);

            // Bệ tròn: mặt nâu tối, viền vàng lộ ra một vòng mảnh bên dưới. Ảnh nền đã vẽ sẵn bệ gỗ thì thôi.
            if (File.Exists(MenuSpriteDir + "BG_MainMenu.png")) return;
            Disc(stage.transform, "Platform", PlatformRadius, 0.1f, PlatformTop,
                 GetOrCreateMaterial("MenuPlatform", new Color(0.165f, 0.125f, 0.08f)));
            Disc(stage.transform, "PlatformRim", PlatformRadius + 0.1f, 0.06f, PlatformTop - 0.03f,
                 GetOrCreateMaterial("MenuPlatformRim", ColGold));
        }

        /// <summary>Đĩa tròn từ khối trụ có sẵn (cao 2, bán kính 0.5), mặt trên nằm ở <paramref name="top"/>.</summary>
        private static void Disc(Transform parent, string name, float radius, float thickness, float top, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(radius * 2f, thickness * 0.5f, radius * 2f);
            go.transform.localPosition = new Vector3(0f, top - thickness * 0.5f, 0f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Material có rồi thì GIỮ NGUYÊN — chỉnh màu tay trong Inspector thoải mái.</summary>
        private static Material GetOrCreateMaterial(string name, Color color)
        {
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Hình nền BG_MainMenu.png (nếu có) trên Canvas Screen Space - Camera đặt sát mặt phẳng xa,
        /// nên nằm SAU capy 3D. Không có ảnh thì máy quay tô nền màu nâu tối.
        /// </summary>
        private static void BuildBackground(Scene scene, Camera cam)
        {
            var sprite = LoadSprite(MenuSpriteDir + "BG_MainMenu.png");
            if (sprite == null) return;

            var go = new GameObject("[Canvas_MenuBackground]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.farClipPlane - 5f;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;

            // Ảnh phủ kín màn hình ở mọi tỉ lệ (cắt bớt mép thừa), không bị kéo méo.
            var rt = MakeRect((RectTransform)go.transform, "Background", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            var fit = rt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        // ============================================================
        //  CANVAS 2D
        // ============================================================

        // Toạ độ lấy từ Docs/MainMenu_Mockup.png: (x, y) là góc trên-trái phần NHÌN THẤY của từng ô,
        // tính trong khung 1920×1080. Khung/nút đã cắt bỏ lề trong suốt nên ô = đúng phần nhìn thấy.
        private static readonly Vector2 Ref1080 = new Vector2(1920f, 1080f);

        private static void BuildMenuUI(RectTransform root, TutorialCatalog catalog)
        {
            var font = LoadFont(Who);
            var outline = GetOrCreateOutlineMaterial(font);
            var s = LoadSkin();

            var main = Stretch(root, "MainPanel");

            // ---------- Khung người chơi (trái trên) ----------
            var avatarFrame = Framed(main, "AvatarFrame", TL, 54, 46, 112, 112, Ref1080, s.panel, 1f);
            Whole(avatarFrame);
            var avatar = Img(avatarFrame.rectTransform, "Avatar", Center, Vector2.zero, new Vector2(88, 88), Color.white);
            avatar.sprite = LoadSprite(MenuSpriteDir + "Icon_Character.png")
                            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Avatars/Avatar_0.png");
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;

            var namePill = Framed(main, "NamePill", TL, 198, 42, 334, 56, Ref1080, s.pill, PillPpu(56));
            Label(namePill.rectTransform, "NameText", "Người chơi", 26, 0, 290, 56, 30, TextAlignmentOptions.MidlineLeft, font, outline);

            // Chưa tốt nghiệp: thanh tiến độ. Có danh hiệu: huy hiệu thay vào đúng chỗ đó.
            var progress = Framed(main, "TutorialProgress", TL, 202, 116, 380, 36, Ref1080, s.track, 1f).rectTransform;
            var barFill = MakeRect(progress, "Fill", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            barFill.offsetMin = new Vector2(4, 4);
            barFill.offsetMax = new Vector2(-4, -4);   // MainMenuController kéo anchorMax.x theo số màn đã xong
            var fillImg = Fill(barFill, ColMint);
            Skin(fillImg, s.fill, 1f);
            fillImg.color = ColMint;
            fillImg.raycastTarget = false;
            var progressText = Label(progress, "ProgressText", "Hướng dẫn 0/10", 0, 0, 380, 36, 20,
                                     TextAlignmentOptions.Center, font, outline);

            var titleBadge = Framed(main, "TitleBadge", TL, 202, 116, 380, 36, Ref1080, s.track, 1f).rectTransform;
            Label(titleBadge, "TitleText", "Danh hiệu Tốt nghiệp", 0, 0, 380, 36, 20, TextAlignmentOptions.Center, font, outline);

            // ---------- Chat thế giới (giữa trên) ----------
            var world = Framed(main, "WorldChatBar", TC, 683, 46, 554, 56, Ref1080, s.pill, PillPpu(56)).rectTransform;
            Icon(world, "WorldChatIcon", "Icon_WorldChat", 5, 2, 52, null, font, outline);
            var worldText = Label(world, "WorldChatText", "Thế giới: sắp ra mắt", 65, 0, 470, 56, 24,
                                  TextAlignmentOptions.MidlineLeft, font, outline);
            worldText.enableWordWrapping = false;
            worldText.overflowMode = TextOverflowModes.Ellipsis;
            worldText.richText = false;

            // ---------- Quýt · Cài đặt · Hộp thư · wifi · pin (phải trên) ----------
            var quytPill = Framed(main, "QuytPill", TR, 1276, 43, 296, 60, Ref1080, s.pill, PillPpu(60)).rectTransform;
            Icon(quytPill, "QuytIcon", "Icon_Quyt", 6, 3, 54, null, font, outline);
            var quyt = Label(quytPill, "QuytText", "0", 64, 0, 208, 60, 32, TextAlignmentOptions.Center, font, outline);

            var settings = FramedButton(main, "SettingsButton", TR, 1604, 44, 58, 58, Ref1080, s.panel, 1.25f);
            Whole(settings.GetComponent<Image>());
            Icon((RectTransform)settings.transform, "Icon", "Icon_Settings", 6, 6, 46, "Cài\nđặt", font, outline);
            var mail = FramedButton(main, "MailButton", TR, 1694, 44, 58, 58, Ref1080, s.panel, 1.25f);
            Whole(mail.GetComponent<Image>());
            Icon((RectTransform)mail.transform, "Icon", "Icon_Mail", 6, 6, 46, "Thư", font, outline);
            // Chấm đỏ báo thư mới — để sẵn, tắt đi vì chưa có hệ thống thư.
            var mailDot = Framed((RectTransform)mail.transform, "NewMailDot", TR, 44, -4, 18, 18, new Vector2(58, 58), s.fill, 1.6f);
            mailDot.color = ColHint;
            mailDot.raycastTarget = false;
            mailDot.gameObject.SetActive(false);

            BuildDeviceStatus(main, font, outline);

            // ---------- Cột trái: Cửa hàng / thẻ màn kế (cùng một chỗ) ----------
            var shop = FramedButton(main, "ShopButton", TL, 54, 265, 112, 112, Ref1080, s.panel, 1f);
            Whole(shop.GetComponent<Image>());
            Icon((RectTransform)shop.transform, "Icon", "Icon_Shop", 19, 4, 74, null, font, outline);
            Label((RectTransform)shop.transform, "Label", "Cửa hàng", 0, 80, 112, 26, 17, TextAlignmentOptions.Center, font, outline);

            var next = Framed(main, "NextLevelCard", TL, 54, 265, 460, 170, Ref1080, s.panel, 1f).rectTransform;
            var nextLabel = Label(next, "NextLevelLabel", "Màn tiếp theo · 1", 30, 22, 270, 30, 20, TextAlignmentOptions.MidlineLeft, font, null);
            nextLabel.color = ColNavy;
            var nextTitle = Label(next, "NextLevelTitle", "Tên màn", 30, 58, 270, 44, 28, TextAlignmentOptions.MidlineLeft, font, null);
            nextTitle.color = ColNavy;
            nextTitle.fontStyle = FontStyles.Bold;
            nextTitle.enableAutoSizing = true;
            nextTitle.fontSizeMin = 18;
            nextTitle.fontSizeMax = 28;
            var nextReward = Label(next, "NextLevelReward", "+100 Quýt", 30, 108, 270, 34, 22, TextAlignmentOptions.MidlineLeft, font, null);
            nextReward.color = ColOrangeText;
            nextReward.fontStyle = FontStyles.Bold;
            var nextPlay = FramedButton(next, "PlayNextButton", MR, 296, 48, 140, 74, new Vector2(460, 170), s.orange, 1.15f);
            Label((RectTransform)nextPlay.transform, "Label", "CHƠI", 0, 0, 140, 74, 28, TextAlignmentOptions.Center, font, outline);

            // ---------- Cột phải: chế độ chơi (neo giữa mép phải) ----------
            var normal = FramedButton(main, "NormalButton", MR, 1352, 252, 526, 246, Ref1080, s.orange, 1f);
            var nrt = (RectTransform)normal.transform;
            Art(nrt, "Art", "Mode_Normal", 8, 10, 230, "Assets/Resources/Cards/BACK_Normal.png", 216f, 0.49f);
            var nTitle = Label(nrt, "Title", "Chế độ\nThường", 240, 20, 264, 206, 58, TextAlignmentOptions.Center, font, outline);
            nTitle.enableAutoSizing = true;
            nTitle.fontSizeMin = 36;
            nTitle.fontSizeMax = 58;

            // Neo mép trái để MainMenuController chỉ cần đổi bề ngang khi Xếp hạng còn khoá.
            var tutorial = FramedButton(main, "TutorialButton", MR, 1352, 532, 252, 184, Ref1080, s.blue, 1f);
            var trt = (RectTransform)tutorial.transform;
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition -= new Vector2(trt.sizeDelta.x, 0f);   // giữ nguyên chỗ sau khi dời pivot sang mép trái
            Art(trt, "Art", "Mode_Tutorial", 74, 10, 104, "Assets/Resources/Cards/ART_01.png", 145f, 0.38f, centerX: true);
            Label(trt, "Title", "Hướng dẫn", 0, 114, 252, 42, 26, TextAlignmentOptions.Center, font, outline, centerX: true);
            var badge = Framed(trt, "ProgressBadge", TR, 166, 20, 64, 28, new Vector2(252, 184), s.track, 1.3f).rectTransform;
            var tutorialBadge = Label(badge, "Text", "0/10", 0, 0, 64, 28, 17, TextAlignmentOptions.Center, font, outline);

            var ranking = FramedButton(main, "RankingButton", MR, 1628, 532, 250, 184, Ref1080, s.purple, 1f);
            var rrt = (RectTransform)ranking.transform;
            Icon(rrt, "Icon", "Icon_Ranking", 73, 10, 104, null, font, outline);
            Label(rrt, "Title", "Xếp hạng", 0, 114, 250, 42, 26, TextAlignmentOptions.Center, font, outline);

            // ---------- Thanh dưới (phải dưới) ----------
            var bar = Framed(main, "BottomBar", BR, 1160, 932, 720, 116, Ref1080, s.bar, 1f).rectTransform;
            var achieve   = BarButton(bar, 0, "AchievementButton", "Icon_Achievement", "Thành tựu", font, outline);
            var quests    = BarButton(bar, 1, "QuestButton", "Icon_Quest", "Nhiệm vụ", font, outline);
            var chars     = BarButton(bar, 2, "CharacterButton", "Icon_Character", "Nhân vật", font, outline);
            var inventory = BarButton(bar, 3, "InventoryButton", "Icon_Inventory", "Kho đồ", font, outline);
            var invBadge = Framed((RectTransform)inventory.transform, "CountBadge", TL, 98, 4, 28, 28, new Vector2(150, 104), s.fill, 1f);
            invBadge.color = ColHint;
            invBadge.raycastTarget = false;
            var invBadgeText = Label(invBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);

            // ---------- Hộp nhắn tin (trái dưới) ----------
            BuildChat(main, worldText, s, font, outline);

            var toast = Txt(root, "ToastText", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1000, 54),
                            30, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, font);
            if (outline != null) toast.fontSharedMaterial = outline;

            // ---------- Bảng chọn màn (giữ kiểu cũ) ----------
            var levels = Stretch(root, "LevelPanel");
            FullDim(levels, new Color(ColBg.r, ColBg.g, ColBg.b, 0.94f));   // che capy 3D và hình nền phía sau cho dễ đọc
            var lTitle = Txt(levels, "LevelTitle", new Vector2(0.5f, 1f), new Vector2(0, -95), new Vector2(1200, 90),
                             72, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            lTitle.text = "HƯỚNG DẪN";
            var lSub = Txt(levels, "LevelSubtitle", new Vector2(0.5f, 1f), new Vector2(0, -165), new Vector2(1200, 44),
                           28, FontStyles.Normal, ColInk, TextAlignmentOptions.Center, font);
            lSub.text = "Hoàn thành từng màn để mở màn tiếp theo";
            var lQuyt = Txt(levels, "QuytText", new Vector2(1f, 1f), new Vector2(-40, -36), new Vector2(420, 50),
                            30, FontStyles.Normal, ColGold, TextAlignmentOptions.Right, font, new Vector2(1f, 1f));

            var grid = MakeRect(levels, "LevelGrid", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1640, 560));
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(300, 250);
            gl.spacing = new Vector2(30, 30);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 5;
            gl.childAlignment = TextAnchor.MiddleCenter;

            var card = BuildCardTemplate(grid, font);

            var back = Btn(levels, "BackButton", "QUAY LẠI", ColGray, Color.white, font, out var backLabel);
            Skin(back.GetComponent<Image>(), s.gray, 1.5f);
            if (outline != null) backLabel.fontSharedMaterial = outline;
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = Vector2.zero;
            brt.anchoredPosition = new Vector2(60, 50);
            brt.sizeDelta = new Vector2(260, 72);

            // ---------- Nối MainMenuController ----------
            var ctrl = root.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("mainPanel").objectReferenceValue = main.gameObject;
            so.FindProperty("normalButton").objectReferenceValue = normal;
            so.FindProperty("tutorialButton").objectReferenceValue = tutorial;
            so.FindProperty("rankingButton").objectReferenceValue = ranking;
            so.FindProperty("shopButton").objectReferenceValue = shop;
            so.FindProperty("quytText").objectReferenceValue = quyt;
            so.FindProperty("toastText").objectReferenceValue = toast;
            so.FindProperty("tutorialBadgeText").objectReferenceValue = tutorialBadge;
            so.FindProperty("tutorialHalfWidth").floatValue = 252f;
            so.FindProperty("tutorialFullWidth").floatValue = 526f;
            so.FindProperty("titleBadge").objectReferenceValue = titleBadge.gameObject;
            so.FindProperty("progressGroup").objectReferenceValue = progress.gameObject;
            so.FindProperty("progressFill").objectReferenceValue = barFill;
            so.FindProperty("progressText").objectReferenceValue = progressText;
            so.FindProperty("nextLevelCard").objectReferenceValue = next.gameObject;
            so.FindProperty("nextLevelLabel").objectReferenceValue = nextLabel;
            so.FindProperty("nextLevelTitle").objectReferenceValue = nextTitle;
            so.FindProperty("nextLevelReward").objectReferenceValue = nextReward;
            so.FindProperty("nextLevelButton").objectReferenceValue = nextPlay;
            so.FindProperty("inventoryBadge").objectReferenceValue = invBadge.gameObject;
            so.FindProperty("inventoryBadgeText").objectReferenceValue = invBadgeText;
            SetComingSoon(so.FindProperty("comingSoonButtons"),
                          (settings, "Cài đặt"), (mail, "Hộp thư"), (achieve, "Thành tựu"),
                          (quests, "Nhiệm vụ"), (chars, "Nhân vật"), (inventory, "Kho đồ"));
            so.FindProperty("levelPanel").objectReferenceValue = levels.gameObject;
            so.FindProperty("levelGrid").objectReferenceValue = grid;
            so.FindProperty("cardTemplate").objectReferenceValue = card;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("levelQuytText").objectReferenceValue = lQuyt;
            so.ApplyModifiedPropertiesWithoutUndo();

            lQuyt.text = "Quýt: 0";
            toast.text = string.Empty;
            levels.gameObject.SetActive(false);

            // Scene lưu sẵn trạng thái của người chơi mới (chưa tốt nghiệp, chưa có đồ), để nhìn trong Editor
            // giống lúc chạy. Bấm Play thì MainMenuController bật/tắt lại theo tiến trình thật.
            titleBadge.gameObject.SetActive(false);
            shop.gameObject.SetActive(false);
            ranking.gameObject.SetActive(false);
            trt.sizeDelta = new Vector2(526f, trt.sizeDelta.y);
            invBadge.gameObject.SetActive(false);
            barFill.gameObject.SetActive(false);   // 0 màn đã xong
        }

        private static void SetComingSoon(SerializedProperty list, params (Button button, string label)[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("button").objectReferenceValue = items[i].button;
                e.FindPropertyRelative("label").stringValue = items[i].label;
            }
        }

        /// <summary>Một ô trong thanh dưới: icon 56 trên, chữ dưới, nền trong suốt (khung là của cả thanh).</summary>
        private static Button BarButton(RectTransform bar, int index, string name, string icon, string label,
                                        TMP_FontAsset font, Material outline)
        {
            // Icon ở x = 77 + 170·i trong thanh rộng 720 (theo mockup), ô bấm rộng 150 căn giữa icon.
            var img = Framed(bar, name, TL, 30 + 170 * index, 6, 150, 104, new Vector2(720, 116), null, 1f);
            img.color = Color.clear;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Icon(img.rectTransform, "Icon", icon, 47, 6, 56, null, font, outline);
            Label(img.rectTransform, "Label", label, 0, 64, 150, 30, 19, TextAlignmentOptions.Center, font, outline);
            return b;
        }

        // ---------- Pin + wifi ----------

        private static void BuildDeviceStatus(RectTransform main, TMP_FontAsset font, Material outline)
        {
            var group = Place(main, "DeviceStatus", TR, 1782, 45, 102, 56, Ref1080);

            var wifi = Fill(Place(group, "Wifi", TL, 0, 6, 44, 44, new Vector2(102, 56)), Color.white);
            wifi.sprite = LoadSprite(MenuSpriteDir + "Icon_Wifi_Good.png");
            wifi.preserveAspect = true;
            wifi.raycastTarget = false;
            var cell = Label(group, "CellularText", "4G", 0, 6, 44, 44, 20, TextAlignmentOptions.Center, font, outline);
            cell.gameObject.SetActive(false);

            // Pin: vỏ + ruột chồng khít trên cùng một ô; ruột là Image Filled, DeviceStatusView đặt fillAmount.
            var battery = Place(group, "Battery", TL, 46, 0, 56, 56, new Vector2(102, 56));
            var shell = Fill(Stretch(battery, "Shell"), Color.white);
            shell.sprite = LoadSprite(MenuSpriteDir + "Icon_Battery_Shell.png");
            shell.raycastTarget = false;
            var fill = Fill(Stretch(battery, "Fill"), Color.white);
            fill.sprite = LoadSprite(MenuSpriteDir + "Icon_Battery_Fill.png");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0.75f;
            fill.raycastTarget = false;

            var view = group.gameObject.AddComponent<DeviceStatusView>();
            var so = new SerializedObject(view);
            so.FindProperty("batteryRoot").objectReferenceValue = battery.gameObject;
            so.FindProperty("batteryFill").objectReferenceValue = fill;
            so.FindProperty("wifiImage").objectReferenceValue = wifi;
            so.FindProperty("wifiGood").objectReferenceValue = LoadSprite(MenuSpriteDir + "Icon_Wifi_Good.png");
            so.FindProperty("wifiMedium").objectReferenceValue = LoadSprite(MenuSpriteDir + "Icon_Wifi_Medium.png");
            so.FindProperty("wifiWeak").objectReferenceValue = LoadSprite(MenuSpriteDir + "Icon_Wifi_Weak.png");
            so.FindProperty("cellularLabel").objectReferenceValue = cell.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Hộp nhắn tin ----------

        private static void BuildChat(RectTransform main, TextMeshProUGUI worldText, MenuSkin s, TMP_FontAsset font, Material outline)
        {
            var size = new Vector2(540, 168);
            var box = Framed(main, "ChatBox", BL, 40, 880, 540, 168, Ref1080, s.chat, 1f).rectTransform;

            // Tin mới nằm dưới cùng; tin cũ đẩy lên trên và bị RectMask2D cắt mất.
            var logArea = Place(box, "ChatLogArea", TL, 24, 12, 492, 88, size);
            logArea.gameObject.AddComponent<RectMask2D>();
            var log = Stretch(logArea, "ChatLogText").gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) log.font = font;
            if (outline != null) log.fontSharedMaterial = outline;
            log.fontSize = 22;
            log.fontStyle = FontStyles.Bold;
            log.color = Color.white;
            log.alignment = TextAlignmentOptions.BottomLeft;
            log.enableWordWrapping = true;
            log.overflowMode = TextOverflowModes.Overflow;
            log.raycastTarget = false;
            log.text = string.Empty;

            var inputGo = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            inputGo.name = "ChatInput";
            var irt = (RectTransform)inputGo.transform;
            irt.SetParent(box, false);
            var ir = Place(box, "_", TL, 16, 108, 448, 48, size);   // chỉ để tính anchor/vị trí
            irt.anchorMin = ir.anchorMin; irt.anchorMax = ir.anchorMax; irt.pivot = ir.pivot;
            irt.anchoredPosition = ir.anchoredPosition; irt.sizeDelta = ir.sizeDelta;
            Object.DestroyImmediate(ir.gameObject);
            var inputBg = inputGo.GetComponent<Image>();
            if (!Skin(inputBg, s.track, 1f)) inputBg.color = ColNavy;
            var input = inputGo.GetComponent<TMP_InputField>();
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 120;
            input.richText = false;
            input.pointSize = 20;
            input.caretColor = Color.white;
            input.customCaretColor = true;
            foreach (var t in inputGo.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (font != null) t.font = font;
                t.fontSize = 20;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.color = Color.white;
            }
            if (input.placeholder is TextMeshProUGUI ph)
            {
                ph.text = "Nhập tin nhắn…";
                ph.color = new Color(1f, 1f, 1f, 0.55f);
                ph.fontStyle = FontStyles.Italic;
            }

            // Nút gửi chỉ là icon máy bay giấy (theo mockup), vùng bấm trong suốt.
            var sendImg = Framed(box, "SendButton", TL, 472, 104, 56, 56, size, null, 1f);
            sendImg.color = Color.clear;
            var send = sendImg.gameObject.AddComponent<Button>();
            send.targetGraphic = sendImg;
            Icon(sendImg.rectTransform, "Icon", "Icon_Send", 0, 0, 56, "Gửi", font, outline);

            var view = box.gameObject.AddComponent<MenuChatView>();
            var so = new SerializedObject(view);
            so.FindProperty("input").objectReferenceValue = input;
            so.FindProperty("sendButton").objectReferenceValue = send;
            so.FindProperty("logText").objectReferenceValue = log;
            so.FindProperty("worldText").objectReferenceValue = worldText;
            so.FindProperty("nameColor").stringValue = "#FFD54A";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ============================================================
        //  ẢNH KHUNG: bộ tươi sáng (Frames_Bright) + khung bo góc vẽ bằng code
        // ============================================================

        private const string BrightDir = "Assets/Sprites/UI/Frames_Bright/";

        private struct MenuSkin
        {
            public Sprite panel, pill, orange, blue, purple, gray;   // ảnh Figma, đã cắt lề trong suốt
            public Sprite bar, chat, track, fill;                     // vẽ bằng code
        }

        /// <summary>
        /// Border và lề trong suốt (trái, dưới, phải, trên) đo trên ảnh gốc 21/10/2026. Border = lề + phần góc phải
        /// giữ nguyên (bán kính bo góc, dải bóng sáng trên nút). KHÔNG dùng số trong Docs/figma-ui-assets.md mục 4:
        /// số đó mỏng hơn bán kính bo góc thật nên góc bị kéo méo. Thay ảnh khác thì đo lại hai bộ số này.
        /// </summary>
        private static MenuSkin LoadSkin()
        {
            return new MenuSkin
            {
                panel  = LoadCroppedFrame(BrightDir + "Frame_Panel.png",   new Vector4(63, 63, 63, 63), new Vector4(25, 25, 25, 25), Who),
                pill   = LoadCroppedFrame(BrightDir + "Frame_Pill.png",    new Vector4(60, 64, 60, 64), new Vector4(19, 22, 19, 22), Who),
                orange = LoadCroppedFrame(BrightDir + "Button_Orange.png", new Vector4(53, 52, 53, 66), new Vector4(17, 18, 17, 18), Who),
                blue   = LoadCroppedFrame(BrightDir + "Button_Blue.png",   new Vector4(52, 44, 52, 80), new Vector4(18, 12, 18, 12), Who),
                purple = LoadCroppedFrame(BrightDir + "Button_Purple.png", new Vector4(56, 55, 56, 79), new Vector4(16, 17, 16, 17), Who),
                gray   = LoadCroppedFrame(BrightDir + "Button_Gray.png",   new Vector4(49, 48, 49, 72), new Vector4(9, 8, 9, 9), Who),
                // Thanh dưới: bo 26, gradient #2A4E7F → #1E3A5F (95% — mockup ghi 85% nhưng nền sáng lộ qua loang lổ), viền trong #8FD3FF 3px.
                bar   = RoundedSprite("Panel_Bar", 128, 128, 26f, new Color(0.165f, 0.306f, 0.498f, 0.95f),
                                      new Color(0.118f, 0.227f, 0.373f, 0.95f), 3f, ColRim),
                // Hộp nhắn tin: bo 24, #1E3A5F 75% (mockup 55%, quá trong trên nền sáng), không viền.
                chat  = RoundedSprite("Panel_Chat", 64, 64, 24f, new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.75f),
                                      new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.75f), 0f, Color.clear),
                // Thanh tiến độ, ô nhập chữ, huy hiệu: bo 18, #1E3A5F 75%, viền #8FD3FF 2px.
                track = RoundedSprite("Bar_Track", 64, 36, 18f, new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.75f),
                                      new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.75f), 2f, ColRim),
                // Ruột thanh tiến độ, chấm đếm: trắng, tô màu bằng Image.color.
                fill  = RoundedSprite("Bar_Fill", 56, 28, 14f, Color.white, new Color(0.88f, 0.88f, 0.88f), 0f, Color.clear),
            };
        }

        /// <summary>Hệ số Pixels Per Unit cho Frame_Pill: hai đầu luôn là nửa hình tròn (ảnh đã cắt lề cao 84px).</summary>
        private static float PillPpu(float height) => 84f / height;

        /// <summary>
        /// Khung chữ nhật bo góc vẽ bằng code (khử răng cưa), lưu PNG vào Generated/ rồi nạp làm sprite 9-slice.
        /// Vẽ lại mỗi lần chạy menu — muốn đổi màu/bo góc thì sửa số ở <see cref="LoadSkin"/>.
        /// </summary>
        private static Sprite RoundedSprite(string name, int w, int h, float radius, Color top, Color bottom,
                                            float borderWidth, Color borderColor)
        {
            EnsureFolder("Assets/Sprites/UI/MainMenu");
            EnsureFolder(GeneratedDir);
            string path = $"{GeneratedDir}/{name}.png";

            var px = new Color32[w * h];
            float hx = w * 0.5f, hy = h * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Khoảng cách có dấu tới mép hình chữ nhật bo góc (âm = bên trong).
                    float qx = Mathf.Abs(x + 0.5f - hx) - (hx - radius);
                    float qy = Mathf.Abs(y + 0.5f - hy) - (hy - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

                    var c = Color.Lerp(bottom, top, (y + 0.5f) / h);
                    if (borderWidth > 0f) c = Color.Lerp(c, borderColor, Mathf.Clamp01(d + borderWidth + 0.5f));
                    c.a *= Mathf.Clamp01(0.5f - d);
                    px[y * w + x] = c;
                }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            float b = Mathf.Ceil(radius + borderWidth);
            return LoadFrameAt(path, new Vector4(b, Mathf.Min(b, h * 0.5f), b, Mathf.Min(b, h * 0.5f)), Who);
        }

        /// <summary>
        /// Material chữ trắng viền xanh đậm dùng chung (lưu cạnh font), để mọi chữ trên nền sáng đều đọc rõ
        /// mà không mỗi ô chữ đẻ ra một material riêng. Có rồi thì dùng lại; chỉnh viền trong Inspector được.
        /// </summary>
        internal static Material GetOrCreateOutlineMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null) return null;
            string path = Path.ChangeExtension(FontPath, null) + " - Navy Outline.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = font.material.mainTexture;   // atlas có thể đã đổi khi font dựng lại
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, ColNavy);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ============================================================
        //  HÀM DỰNG NHỎ
        // ============================================================

        private static readonly Vector2 TL = new Vector2(0f, 1f), TC = new Vector2(0.5f, 1f), TR = new Vector2(1f, 1f);
        private static readonly Vector2 ML = new Vector2(0f, 0.5f), Center = new Vector2(0.5f, 0.5f), MR = new Vector2(1f, 0.5f);
        private static readonly Vector2 BL = new Vector2(0f, 0f), BR = new Vector2(1f, 0f);

        /// <summary>
        /// Đặt ô theo toạ độ mockup: (x, y) là góc trên-trái, tính trong khung cha cỡ <paramref name="refSize"/>.
        /// Anchor và pivot cùng là <paramref name="anchor"/>, nên ô bám đúng góc/cạnh đó khi màn hình đổi tỉ lệ.
        /// </summary>
        private static RectTransform Place(RectTransform parent, string name, Vector2 anchor,
                                           float x, float y, float w, float h, Vector2 refSize)
        {
            var pivotPt = new Vector2(x + w * anchor.x, y + h * (1f - anchor.y));
            var anchorPt = new Vector2(refSize.x * anchor.x, refSize.y * (1f - anchor.y));
            var pos = new Vector2(pivotPt.x - anchorPt.x, anchorPt.y - pivotPt.y);
            return MakeRect(parent, name, anchor, anchor, anchor, pos, new Vector2(w, h));
        }

        private static Image Fill(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>Ô có khung 9-slice (null = ô màu trắng trơn). <paramref name="ppu"/> lớn thì viền mảnh lại.</summary>
        private static Image Framed(RectTransform parent, string name, Vector2 anchor, float x, float y, float w, float h,
                                    Vector2 refSize, Sprite frame, float ppu)
        {
            var img = Fill(Place(parent, name, anchor, x, y, w, h, refSize), Color.white);
            Skin(img, frame, ppu);
            return img;
        }

        /// <summary>
        /// Ô vuông nhỏ dùng khung vuông: thu nhỏ NGUYÊN ảnh (Simple + giữ tỉ lệ) thay vì kéo giãn 9-slice,
        /// để góc bo giữ đúng hình như mockup. Ô nhỏ hơn tổng viền mà vẫn slice thì góc bị bóp méo.
        /// </summary>
        private static void Whole(Image img)
        {
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
        }

        private static Button FramedButton(RectTransform parent, string name, Vector2 anchor, float x, float y, float w, float h,
                                           Vector2 refSize, Sprite frame, float ppu)
        {
            var img = Framed(parent, name, anchor, x, y, w, h, refSize, frame, ppu);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            return b;
        }

        /// <summary>
        /// Chữ trắng viền xanh đậm (<paramref name="outline"/> = null thì giữ material gốc của font).
        /// Toạ độ tính trong ô cha; <paramref name="centerX"/> = true thì neo giữa theo chiều ngang, để
        /// chữ vẫn nằm giữa khi ô cha đổi bề ngang (nút Hướng dẫn).
        /// </summary>
        private static TextMeshProUGUI Label(RectTransform parent, string name, string text, float x, float y, float w, float h,
                                             float fontSize, TextAlignmentOptions align, TMP_FontAsset font, Material outline,
                                             bool centerX = false)
        {
            var refSize = parent.sizeDelta;
            var rt = centerX ? Place(parent, name, TC, (refSize.x - w) * 0.5f, y, w, h, refSize)
                             : Place(parent, name, TL, x, y, w, h, refSize);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            if (outline != null) t.fontSharedMaterial = outline;
            t.fontSize = fontSize;
            t.fontStyle = FontStyles.Bold;
            t.color = Color.white;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>
        /// Icon vuông từ MenuSpriteDir/&lt;file&gt;.png, toạ độ tính trong ô cha. Chưa có ảnh thì hiện chữ
        /// <paramref name="fallback"/> (null = để trống).
        /// </summary>
        private static void Icon(RectTransform parent, string name, string file, float x, float y, float size,
                                 string fallback, TMP_FontAsset font, Material outline)
        {
            var sprite = LoadSprite(MenuSpriteDir + file + ".png");
            if (sprite != null)
            {
                var img = Fill(Place(parent, name, TL, x, y, size, size, parent.sizeDelta), Color.white);
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                return;
            }
            if (!string.IsNullOrEmpty(fallback))
                Label(parent, name, fallback, x, y, size, size, 16, TextAlignmentOptions.Center, font, outline);
        }

        /// <summary>
        /// Ảnh minh hoạ vuông trên nút chế độ chơi. Chưa có MenuSpriteDir/&lt;file&gt;.png thì cắt một ô vuông
        /// từ ảnh thẻ <paramref name="fallbackCard"/>: thẻ rộng <paramref name="cardWidth"/>, điểm nằm ở
        /// <paramref name="focusFromTop"/> (tỉ lệ tính từ mép trên thẻ) được đưa vào giữa ô.
        /// </summary>
        private static void Art(RectTransform parent, string name, string file, float x, float y, float size,
                                string fallbackCard, float cardWidth, float focusFromTop, bool centerX = false)
        {
            var refSize = parent.sizeDelta;
            var box = centerX ? Place(parent, name, TC, (refSize.x - size) * 0.5f, y, size, size, refSize)
                              : Place(parent, name, TL, x, y, size, size, refSize);
            var sprite = LoadSprite(MenuSpriteDir + file + ".png");
            if (sprite != null)
            {
                var img = Fill(box, Color.white);
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                return;
            }

            var card = AssetDatabase.LoadAssetAtPath<Sprite>(fallbackCard);
            if (card == null) return;
            box.gameObject.AddComponent<RectMask2D>();
            float h = cardWidth * card.rect.height / card.rect.width;
            var crop = Img(box, "CardCrop", Center, new Vector2(0f, -(0.5f - focusFromTop) * h), new Vector2(cardWidth, h), Color.white);
            crop.sprite = card;
            crop.raycastTarget = false;
        }

        /// <summary>Ô mẫu cho bảng chọn màn — MainMenuController nhân bản ra đủ số màn trong catalog.</summary>
        private static TutorialLevelCard BuildCardTemplate(RectTransform grid, TMP_FontAsset font)
        {
            var bg = Img(grid, "LevelCardTemplate", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 250), ColPanel);
            var rt = bg.rectTransform;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            var number = Txt(rt, "NumberText", new Vector2(0.5f, 1f), new Vector2(0, -38), new Vector2(270, 46),
                             34, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            var title = Txt(rt, "TitleText", new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(270, 90),
                            25, FontStyles.Normal, ColInk, TextAlignmentOptions.Center, font);
            title.enableAutoSizing = true;
            title.fontSizeMin = 18;
            title.fontSizeMax = 25;
            var cluster = Txt(rt, "ClusterText", new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(270, 30),
                              20, FontStyles.Italic, new Color(0.75f, 0.72f, 0.66f), TextAlignmentOptions.Center, font);
            var status = Txt(rt, "StatusText", new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(270, 36),
                             22, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);

            var card = bg.gameObject.AddComponent<TutorialLevelCard>();
            var so = new SerializedObject(card);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("background").objectReferenceValue = bg;
            so.FindProperty("numberText").objectReferenceValue = number;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("clusterText").objectReferenceValue = cluster;
            so.FindProperty("statusText").objectReferenceValue = status;
            so.ApplyModifiedPropertiesWithoutUndo();

            bg.gameObject.SetActive(false);
            return card;
        }

        // ============================================================
        //  NÚT MENU TRONG VÁN
        // ============================================================

        internal static InGameMenu BuildInGameMenuPrefab(string folder)
        {
            var font = LoadFont("MainMenuBuilder");
            // 600: trên cả lớp phủ hướng dẫn (500) — lúc nào cũng thoát ra được.
            var root = MakeCanvasRoot("InGameMenu", 600);

            var btn = Btn(root, "MenuButton", "MENU", new Color(0.071f, 0.063f, 0.043f, 0.85f), ColInk, font, out var label);
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(26, 0);
            brt.sizeDelta = new Vector2(150, 56);
            label.fontSize = 24;
            label.rectTransform.sizeDelta = new Vector2(140, 44);

            var confirm = Stretch(root, "Confirm");
            FullDim(confirm, new Color(0, 0, 0, 0.7f));
            var box = Img(confirm, "ConfirmBox", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 330), ColDark).rectTransform;
            var t = Txt(box, "ConfirmTitle", new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(660, 60),
                        40, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            t.text = "Về màn hình chính?";
            var b = Txt(box, "ConfirmBody", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(660, 60),
                        26, FontStyles.Normal, ColInk, TextAlignmentOptions.Center, font);
            b.text = "Ván đang chơi sẽ không được lưu.";

            var stay = Btn(box, "StayButton", "Ở LẠI", ColGray, ColInk, font, out _);
            var leave = Btn(box, "LeaveButton", "VỀ MENU", ColGold, ColBtnInk, font, out _);
            var s = (RectTransform)stay.transform;
            var l = (RectTransform)leave.transform;
            s.anchorMin = s.anchorMax = s.pivot = new Vector2(0.5f, 0f);
            l.anchorMin = l.anchorMax = l.pivot = new Vector2(0.5f, 0f);
            s.anchoredPosition = new Vector2(-160, 36);
            l.anchoredPosition = new Vector2(160, 36);
            s.sizeDelta = l.sizeDelta = new Vector2(280, 72);

            var menu = root.gameObject.AddComponent<InGameMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("menuButton").objectReferenceValue = btn;
            so.FindProperty("confirmPanel").objectReferenceValue = confirm.gameObject;
            so.FindProperty("stayButton").objectReferenceValue = stay;
            so.FindProperty("leaveButton").objectReferenceValue = leave;
            so.ApplyModifiedPropertiesWithoutUndo();
            confirm.gameObject.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"{folder}/InGameMenu.prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab.GetComponent<InGameMenu>();
        }
    }
}
