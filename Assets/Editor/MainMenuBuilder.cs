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
            if (SettingsPopupBuilder.LoadPrefab() == null)
            {
                Debug.LogError($"[{Who}] Chưa có {SettingsPopupBuilder.PrefabPath} — chạy Coinpybara ▸ Dựng pop-up Cài đặt trước " +
                               "(nút Cài đặt góc trên-phải mở pop-up đó).");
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
            // Máy chủ giữ dữ liệu (Đợt 5–6): Quýt, Ngọc, đồ, màn Hướng dẫn, nhiệm vụ, thành tựu, thư nằm ở state trên máy chủ, không còn ở
            // PlayerPrefs. Xoá từ Editor = POST /v1/dev/reset (chỉ máy chủ chạy thử DEV_AUTH=1 hoặc có ADMIN_TOKEN) — làm ở Đợt 7.
            EditorUtility.DisplayDialog("Xoá tiến trình người chơi",
                "Dữ liệu người chơi giờ nằm trên máy chủ nên menu này chưa xoá được (sẽ nối với /v1/dev/reset ở Đợt 7)." + "\n\n" +
                "Muốn bắt đầu lại: đăng nhập một tài khoản khách mới.", "Đã hiểu");
        }

        private const string UnlockAllMenu = "Coinpybara/Công cụ lẻ/Mở khoá mọi màn Hướng dẫn";

        /// <summary>Bật/tắt cờ mở mọi màn (chỉ Editor). Không đánh dấu màn nào đã xong → thưởng lần đầu vẫn còn.</summary>
        [MenuItem(UnlockAllMenu, false, 115)]
        private static void ToggleUnlockAll()
        {
            PlayerProfile.EditorUnlockAll = !PlayerProfile.EditorUnlockAll;
            Debug.Log(PlayerProfile.EditorUnlockAll
                ? "[MainMenuBuilder] Đã mở khoá mọi màn Hướng dẫn (chỉ trong Editor). Bấm lại menu này để khoá như cũ."
                : "[MainMenuBuilder] Đã khoá lại — màn sau chỉ mở khi màn trước đã xong.");
        }

        [MenuItem(UnlockAllMenu, true)]
        private static bool ToggleUnlockAllCheck()
        {
            UnityEditor.Menu.SetChecked(UnlockAllMenu, PlayerProfile.EditorUnlockAll);
            return true;
        }

        // ============================================================
        //  SCENE MÀN HÌNH CHÍNH
        // ============================================================

        /// <summary>Dựng lại scene màn hình chính. Trả về đường dẫn scene, hoặc null nếu không dựng được.</summary>
        internal static string BuildMenuScene(TutorialCatalog catalog)
        {
            string name = string.IsNullOrEmpty(catalog.menuScene) ? "MainMenu" : catalog.menuScene;
            string path = $"Assets/Scenes/{name}.unity";

            var rebuild = SceneRebuild.Begin(path);
            if (rebuild == null) return path;   // bấm Huỷ ở hộp hỏi lưu
            var scene = rebuild.Scene;

            var cam = BuildCamera(scene);
            var capyStage = BuildStage(scene);
            BuildBackground(scene, cam);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = MakeCanvasRoot("[Canvas_MainMenu]", 0);
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            BuildMenuUI(root, catalog, capyStage);

            rebuild.End();
            AssetDatabase.Refresh();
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
        private static Coinpybara.Characters.CapyStage BuildStage(Scene scene)
        {
            var stage = new GameObject("[3D_MenuStage]");
            SceneManager.MoveGameObjectToScene(stage, scene);
            var capyStage = BuildCapyRig(scene, stage.transform, StageYaw);

            // Bệ tròn: mặt nâu tối, viền vàng lộ ra một vòng mảnh bên dưới. Ảnh nền đã vẽ sẵn bệ gỗ thì thôi.
            if (File.Exists(MenuSpriteDir + "BG_MainMenu.png")) return capyStage;
            Disc(stage.transform, "Platform", PlatformRadius, 0.1f, PlatformTop,
                 GetOrCreateMaterial("MenuPlatform", new Color(0.165f, 0.125f, 0.08f)));
            Disc(stage.transform, "PlatformRim", PlatformRadius + 0.1f, 0.06f, PlatformTop - 0.03f,
                 GetOrCreateMaterial("MenuPlatformRim", ColGold));
            return capyStage;
        }

        /// <summary>
        /// Cụm "capy trên mây" (mây + Rider/Model Capy Cá + CapyCloudRider + kéo-xoay MenuCapySpin + CapyStage đổi
        /// model lúc chạy), gốc ở (0,0,0) của <paramref name="parent"/>, quay <paramref name="yaw"/> độ.
        /// Dùng chung cho màn hình chính và màn Nhân vật (CharacterBuilder).
        /// </summary>
        internal static Coinpybara.Characters.CapyStage BuildCapyRig(Scene scene, Transform parent, float yaw)
        {
            var capy = new GameObject("MenuCapy").transform;
            capy.SetParent(parent, false);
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
            box.center = bounds.center - parent.position;   // cụm chưa xoay, gốc trùng cha → đổi về toạ độ local
            box.size = bounds.size * 1.1f;
            capy.gameObject.AddComponent<MenuCapySpin>();
            capy.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Lúc chạy đổi model theo nhân vật (đang dùng / đang xem) và dựng lại hộp bấm.
            var capyStage = capy.gameObject.AddComponent<Coinpybara.Characters.CapyStage>();
            var so = new SerializedObject(capyStage);
            so.FindProperty("rider").objectReferenceValue = rider;
            so.FindProperty("hitBox").objectReferenceValue = box;
            so.FindProperty("builtId").stringValue = Coinpybara.Shop.ShopIds.CapyCa;   // HeroModelPath = Capy Cá
            so.ApplyModifiedPropertiesWithoutUndo();
            return capyStage;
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

        // Toạ độ tính trong khung 1920×1080, (x, y) là góc trên-trái. Ô 9-slice (Frame_Panel) đã cắt
        // lề trong suốt nên ô = phần nhìn thấy. Nút chế độ chơi và pill (Figma MainMenu_Mockup 218:2079) thì
        // ô = đúng khung PNG export, kể cả phần dư do Layer Blur.
        private static readonly Vector2 Ref1080 = new Vector2(1920f, 1080f);

        private static void BuildMenuUI(RectTransform root, TutorialCatalog catalog, Coinpybara.Characters.CapyStage capyStage)
        {
            var font = LoadFont(Who);
            var outline = GetOrCreateOutlineMaterial(font);
            var s = LoadSkin();

            var main = Stretch(root, "MainPanel");

            // ---------- Khung người chơi (trái trên) ----------
            var avatarFrame = Framed(main, "AvatarFrame", TL, 54, 46, 112, 112, Ref1080, s.panel, 1f);
            Whole(avatarFrame);
            // Mặt capy cắt theo LÒNG khung (user báo 30/11/2026: ảnh mặt vuông lòi góc; lần sửa đầu cắt nhỏ quá, thụt vào trong).
            // Đo Frame_Panel.png 256: lề trong suốt 25 (LoadCroppedFrame cắt bỏ → ảnh 206), viền xanh 25…36, viền trắng mảnh
            // 37…40, lòng khung 41…214 (174 px), góc bo lòng ~31 px. Ô 112 → tỉ lệ 112/206: lòng ~95, bo ~17.
            var avatarClip = Img(avatarFrame.rectTransform, "AvatarClip", Center, Vector2.zero, new Vector2(95, 95), Color.white);
            using (FigmaSkin.Output(ShopSkin.OutDir))
                avatarClip.sprite = FigmaSkin.Bake("MenuAvatarClip95", 95, 95, FigmaSkin.Slice.None,
                                                   FigmaSkin.RR(0, 0, 95, 95, 17, FigmaSkin.Solid("#FFFFFF"))).sprite;
            avatarClip.raycastTarget = false;
            avatarClip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var avatar = Img(avatarClip.rectTransform, "Avatar", Center, Vector2.zero, new Vector2(95, 95), Color.white);
            avatar.sprite = LoadSprite(MenuSpriteDir + "Icon_Character.png")
                            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Avatars/Avatar_0.png");
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;

            var namePill = Picture(main, "NamePill", TL, 196, 40, 340, 60, Ref1080, s.pillName);
            var nameText = Label(namePill.rectTransform, "NameText", "Người chơi", 26, 6, 288, 48, 30, TextAlignmentOptions.MidlineLeft, font, outline);
            // Chạm avatar / bảng tên → Hồ sơ của mình (HANDOFF Chơi online bản 2 mục 7.10, user chốt 27/11/2026).
            var profileButton = avatarFrame.gameObject.AddComponent<Button>();
            profileButton.targetGraphic = avatarFrame;
            var namePillButton = namePill.gameObject.AddComponent<Button>();
            namePillButton.targetGraphic = namePill;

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
            // Đúng GIỮA màn hình (tâm 960) như bản gốc, rộng 444 (gốc 560) để chừa chỗ hai viên tiền (user chốt 30/11/2026).
            const float chatW = 444f;
            var worldImg = Picture(main, "WorldChatBar", TC, 960 - chatW * 0.5f, 44, chatW, 60, Ref1080, s.pillChat);
            // Hẹp hơn ảnh gốc 560 → kéo giãn ĐOẠN GIỮA theo chiều ngang (cắt tại 2 đầu bo), giữ chiều cao 60 — để Simple + giữ tỉ lệ
            // thì Unity co cả viên thấp xuống (lỗi 30/11).
            worldImg.type = Image.Type.Sliced;
            worldImg.preserveAspect = false;
            worldImg.pixelsPerUnitMultiplier = 1f;
            var world = worldImg.rectTransform;
            Icon(world, "WorldChatIcon", "Icon_WorldChat", 8, 4, 52, null, font, outline);
            // Cao 44 (không phải 38): Baloo 2 cao dòng 1,6 em = 38,4 ở cỡ 24 — khung thấp hơn một dòng thì
            // chế độ Ellipsis cắt mất cả dòng, thanh trống trơn (chụp màn hình 17/11). y 8 + 44/2 = giữa thanh 60.
            var worldText = Label(world, "WorldChatText", "Thế giới: sắp ra mắt", 68, 8, chatW - 68 - 30, 44, 24,
                                  TextAlignmentOptions.MidlineLeft, font, outline);
            worldText.enableWordWrapping = false;
            worldText.overflowMode = TextOverflowModes.Ellipsis;
            worldText.richText = false;

            // ---------- Quýt · Ngọc · Cài đặt · Hộp thư · wifi · pin (phải trên) ----------
            // Ngọc bên PHẢI Quýt, có nút + (user chốt 30/11/2026). Hai viên BẰNG NHAU, rộng 210 vừa nội dung: ảnh gốc 300×64
            // thu ĐOẠN GIỮA theo chiều ngang (viền cắt 32 trái/phải đúng 2 đầu bo), giữ chiều cao 64 — Simple + giữ tỉ lệ mà ép
            // hẹp thì Unity co cả viên còn ~50 cao (lỗi 30/11). Icon và nút + đồng tâm với 2 đầu bo; số canh giữa dọc.
            const float pillW = 210f;
            void Sliced(Image img) { img.type = Image.Type.Sliced; img.preserveAspect = false; img.pixelsPerUnitMultiplier = 1f; }
            void MidY(RectTransform rt, float pivotX, float x)
            {
                var size = rt.sizeDelta;
                rt.anchorMin = rt.anchorMax = new Vector2(pivotX, 0.5f);
                rt.pivot = new Vector2(pivotX, 0.5f);
                rt.anchoredPosition = new Vector2(x, 0f);
                rt.sizeDelta = size;
            }

            var quytImg = Picture(main, "QuytPill", TR, 1198, 41, pillW, 64, Ref1080, s.pillCurrency);
            Sliced(quytImg);
            var quytPill = quytImg.rectTransform;
            Icon(quytPill, "QuytIcon", "Icon_Quyt", 5, 5, 54, null, font, outline);
            var quytIcon = quytPill.Find("QuytIcon") as RectTransform;
            if (quytIcon != null) MidY(quytIcon, 0f, 5f);
            var quyt = Label(quytPill, "QuytText", "0", 63, 6.5f, pillW - 63 - 16, 51, 32, TextAlignmentOptions.Center, font, outline);
            MidY(quyt.rectTransform, 0f, 63f);
            quyt.enableAutoSizing = true;
            quyt.fontSizeMin = 22;
            quyt.fontSizeMax = 32;

            var ngocImg = Picture(main, "NgocPill", TR, 1422, 41, pillW, 64, Ref1080, s.pillCurrency);
            Sliced(ngocImg);
            var ngocPill = ngocImg.rectTransform;
            var ngocIcon = Fill(Place(ngocPill, "NgocIcon", TL, 5, 5, 54, 54, ngocPill.sizeDelta), Color.white);
            MidY(ngocIcon.rectTransform, 0f, 5f);
            ngocIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Shop/Icon_Ngoc.png");
            ngocIcon.preserveAspect = true;
            ngocIcon.raycastTarget = false;
            if (ngocIcon.sprite == null) Debug.LogError("[MainMenuBuilder] Thiếu Assets/Sprites/UI/Shop/Icon_Ngoc.png.");
            var ngoc = Label(ngocPill, "NgocText", "0", 63, 6.5f, pillW - 63 - 57, 51, 32, TextAlignmentOptions.Center, font, outline);
            MidY(ngoc.rectTransform, 0f, 63f);
            ngoc.enableAutoSizing = true;
            ngoc.fontSizeMin = 22;
            ngoc.fontSizeMax = 32;
            // Nút + (chỉ bấm nút này mới vào Nạp Ngọc): cùng ảnh nút + của Cửa hàng, ô 42 sát mép phải, giữa chiều cao viên.
            var plusBox = GameplaySkin.Box(ngocPill, "NutNap", pillW - 50, 11, 42, 42);
            MidY(plusBox, 1f, -11f);   // tâm nút = tâm đầu bo phải (cách mép 32), nút 42
            Image plusImg;
            using (FigmaSkin.Output(ShopSkin.OutDir)) plusImg = FigmaSkin.Place(plusBox, ShopSkin.PlusButton(42f), "Bg", raycast: true);
            var ngocPlus = plusBox.gameObject.AddComponent<Button>();
            ngocPlus.targetGraphic = plusImg;

            var settings = FramedButton(main, "SettingsButton", TR, 1646, 44, 58, 58, Ref1080, s.panel, 1.25f);
            Whole(settings.GetComponent<Image>());
            Icon((RectTransform)settings.transform, "Icon", "Icon_Settings", 6, 6, 46, "Cài\nđặt", font, outline);
            var mail = FramedButton(main, "MailButton", TR, 1714, 44, 58, 58, Ref1080, s.panel, 1.25f);
            Whole(mail.GetComponent<Image>());
            Icon((RectTransform)mail.transform, "Icon", "Icon_Mail", 6, 6, 46, "Thư", font, outline);
            // Số đỏ Hộp thư (thư chưa đọc + quà chưa nhận) kiểu số đỏ nút Nhiệm vụ — HANDOFF Đăng nhập mục 9.2.
            var mailBadge = Framed((RectTransform)mail.transform, "CountBadge", TR, 40, -10, 28, 28, new Vector2(58, 58), s.fill, 1f);
            mailBadge.color = ColHint;
            mailBadge.raycastTarget = false;
            var mailBadgeText = Label(mailBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);
            mailBadge.gameObject.SetActive(false);
            // Chấm đỏ Ø22 trên nút Cài đặt khi là khách (HANDOFF Đăng nhập mục 7).
            var settingsDot = GameplaySkin.Box((RectTransform)settings.transform, "ChamDo", 58 - 16, -6, 22, 22);
            using (FigmaSkin.Output(ShopSkin.OutDir)) FigmaSkin.Place(settingsDot, LoginKit.RedDot(), "Bg");
            settingsDot.gameObject.SetActive(false);

            BuildDeviceStatus(main, font, outline);

            // ---------- Cột trái: Cửa hàng / thẻ màn kế (cùng một chỗ) ----------
            var shop = FramedButton(main, "ShopButton", TL, 54, 265, 112, 112, Ref1080, s.panel, 1f);
            Whole(shop.GetComponent<Image>());
            Icon((RectTransform)shop.transform, "Icon", "Icon_Shop", 11, 3, 90, null, font, outline);            // Figma 65, 268, 90×90
            Label((RectTransform)shop.transform, "Label", "Cửa hàng", 4.2f, 79.8f, 103.6f, 27, 17,              // Figma 58.2, 344.8, 103.6×27
                  TextAlignmentOptions.Center, font, outline);

            var next = Framed(main, "NextLevelCard", TL, 54, 265, 460, 170, Ref1080, s.panel, 1f).rectTransform;
            // Cột chữ x 30…280, chừa 16px trước nút CHƠI (x 296) — rộng hơn là tên màn dài chui xuống dưới nút.
            var nextLabel = Label(next, "NextLevelLabel", "Màn tiếp theo · 1", 30, 22, 250, 30, 20, TextAlignmentOptions.MidlineLeft, font, null);
            nextLabel.color = ColNavy;
            var nextTitle = Label(next, "NextLevelTitle", "Tên màn", 30, 58, 250, 44, 28, TextAlignmentOptions.MidlineLeft, font, null);
            nextTitle.color = ColNavy;
            nextTitle.fontStyle = FontStyles.Bold;
            nextTitle.enableAutoSizing = true;
            nextTitle.fontSizeMin = 18;
            nextTitle.fontSizeMax = 28;
            var nextReward = Label(next, "NextLevelReward", "+100 Quýt", 30, 108, 250, 34, 22, TextAlignmentOptions.MidlineLeft, font, null);
            nextReward.color = ColOrangeText;
            nextReward.fontStyle = FontStyles.Bold;
            // Cùng ảnh với nút Chế độ Thường, thu nhỏ giữ tỉ lệ → phần ảnh hiện ra khoảng 140×66 giữa ô 140×74.
            var nextPlay = PictureButton(next, "PlayNextButton", MR, 296, 48, 140, 74, new Vector2(460, 170), s.orange);
            Label((RectTransform)nextPlay.transform, "Label", "CHƠI", 0, 0, 140, 74, 28, TextAlignmentOptions.Center, font, outline);

            // ---------- Cột phải: chế độ chơi (neo giữa mép phải) ----------
            // Ô = khung PNG: Layer Blur làm ảnh dư 1px trái, phải, trên so với khung Figma (không dư dưới).
            // Toạ độ con tính từ góc trên-trái của khung PNG.
            var normal = PictureButton(main, "NormalButton", MR, 1349, 249, 532, 251, Ref1080, s.orange);
            var nrt = (RectTransform)normal.transform;
            Art(nrt, "Art", "Mode_Normal", 11, 13, 230, "Assets/Resources/Cards/BACK_Normal.png", 216f, 0.49f);
            var nTitle = Label(nrt, "Title", "Chế độ\nThường", 243, 30, 264, 186, 58, TextAlignmentOptions.Center, font, outline);
            nTitle.enableAutoSizing = true;
            nTitle.fontSizeMin = 36;
            nTitle.fontSizeMax = 58;

            // Neo mép trái (hai trạng thái cùng bắt đầu ở x = 1349) để MainMenuController chỉ cần đổi bề ngang
            // và ảnh khi Xếp hạng còn khoá: Button_Blue 257 ↔ Button_Blue_Wide 532. Icon và chữ neo giữa nên tự theo.
            var tutorial = PictureButton(main, "TutorialButton", MR, 1349, 529, 257, 191, Ref1080, s.blue);
            var trt = (RectTransform)tutorial.transform;
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition -= new Vector2(trt.sizeDelta.x, 0f);   // giữ nguyên chỗ sau khi dời pivot sang mép trái
            Art(trt, "Art", "Mode_Tutorial", 0, 1, 150, "Assets/Resources/Cards/ART_01.png", 145f, 0.38f, centerX: true);
            Label(trt, "Title", "Hướng dẫn", 0, 139, 223, 42, 26, TextAlignmentOptions.Center, font, outline, centerX: true);
            var badge = Framed(trt, "ProgressBadge", TR, 166, 20, 64, 28, new Vector2(252, 184), s.track, 1.3f).rectTransform;
            var tutorialBadge = Label(badge, "Text", "0/10", 0, 0, 64, 28, 17, TextAlignmentOptions.Center, font, outline);

            var ranking = PictureButton(main, "RankingButton", MR, 1624, 529, 257, 191, Ref1080, s.purple);
            var rrt = (RectTransform)ranking.transform;
            Icon(rrt, "Icon", "Icon_Ranking", 54, 1, 150, null, font, outline);
            Label(rrt, "Title", "Xếp hạng", 17, 138, 223, 42, 26, TextAlignmentOptions.Center, font, outline);

            // ---------- Thanh dưới (phải dưới) ----------
            var bar = Framed(main, "BottomBar", BR, 1160, 932, 720, 116, Ref1080, s.bar, 1f).rectTransform;
            var achieve   = BarButton(bar, 0, "AchievementButton", "Icon_Achievement", "Thành tựu", font, outline);
            var quests    = BarButton(bar, 1, "QuestButton", "Icon_Quest", "Nhiệm vụ", font, outline);
            var chars     = BarButton(bar, 2, "CharacterButton", "Icon_Character", "Nhân vật", font, outline);
            var inventory = BarButton(bar, 3, "InventoryButton", "Icon_Inventory", "Kho đồ", font, outline);
            // Góc trên-phải ba lô: icon nhô khỏi ô 43px (y −43…72), thân ba lô bắt đầu ở y ≈ −35 (đo trên ảnh chụp 17/11).
            var invBadge = Framed((RectTransform)inventory.transform, "CountBadge", TL, 103, -31, 28, 28, new Vector2(150, 104), s.fill, 1f);
            invBadge.color = ColHint;
            invBadge.raycastTarget = false;
            var invBadgeText = Label(invBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);
            // Số đỏ nút Nhân vật (HANDOFF Kho đồ 7.3): cùng kiểu, cùng chỗ trong ô như số đỏ Kho đồ.
            var charBadge = Framed((RectTransform)chars.transform, "CountBadge", TL, 103, -31, 28, 28, new Vector2(150, 104), s.fill, 1f);
            charBadge.color = ColHint;
            charBadge.raycastTarget = false;
            var charBadgeText = Label(charBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);
            // Số đỏ nút Nhiệm vụ (HANDOFF Nhiệm vụ mục 7): cùng kiểu, cùng chỗ trong ô.
            var questBadge = Framed((RectTransform)quests.transform, "CountBadge", TL, 103, -31, 28, 28, new Vector2(150, 104), s.fill, 1f);
            questBadge.color = ColHint;
            questBadge.raycastTarget = false;
            var questBadgeText = Label(questBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);
            // Số đỏ nút Thành tựu (HANDOFF Thành tựu mục 8): cùng kiểu, cùng chỗ trong ô.
            var achBadge = Framed((RectTransform)achieve.transform, "CountBadge", TL, 103, -31, 28, 28, new Vector2(150, 104), s.fill, 1f);
            achBadge.color = ColHint;
            achBadge.raycastTarget = false;
            var achBadgeText = Label(achBadge.rectTransform, "Text", "0", 0, 0, 28, 28, 16, TextAlignmentOptions.Center, font, outline);

            // ---------- Hộp nhắn tin (trái dưới) ----------
            BuildChat(main, worldText, s, font, outline);

            var toast = Txt(root, "ToastText", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1000, 54),
                            30, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, font);
            if (outline != null) toast.fontSharedMaterial = outline;

            // Khung chính + thông báo vào vùng an toàn (tránh tai thỏ). Nền nằm ở Canvas riêng nên vẫn phủ kín.
            WrapInSafeArea(root);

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
            // Nút xám kiểu Figma (gờ đáy 7px) — cùng bộ với nút Bỏ cuộc / BỎ QUA trong ván.
            FigmaSkin.Apply(back.GetComponent<Image>(), GameplaySkin.ButtonSkin(GameplaySkin.Kind.Gray, 72f));
            if (outline != null) backLabel.fontSharedMaterial = outline;
            backLabel.rectTransform.anchoredPosition = new Vector2(0f, 3.5f);   // giữa mặt nút, chừa gờ đáy
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = Vector2.zero;
            brt.anchoredPosition = new Vector2(60, 50);
            brt.sizeDelta = new Vector2(260, 72);
            WrapInSafeArea(levels, 1);   // chừa lớp nền mờ (con đầu) phủ kín màn hình

            // ---------- Pop-up Nhiệm vụ (con cuối của Canvas, đè lên mọi thứ) ----------
            var questPopup = QuestPopupBuilder.Build(root);

            // ---------- Hộp thư + pop-up Quà liên kết (HANDOFF_Coinpybara_DangNhap) ----------
            var (mailPopup, giftPopup) = MailPopupBuilder.Build(root);

            // ---------- Pop-up Cài đặt (prefab dùng chung, HANDOFF_Coinpybara_CaiDat) ----------
            var settingsPopup = SettingsPopupBuilder.Instantiate(root, inGame: false);

            // ---------- Nối MainMenuController ----------
            var ctrl = root.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("mainPanel").objectReferenceValue = main.gameObject;
            so.FindProperty("normalButton").objectReferenceValue = normal;
            so.FindProperty("tutorialButton").objectReferenceValue = tutorial;
            so.FindProperty("rankingButton").objectReferenceValue = ranking;
            so.FindProperty("shopButton").objectReferenceValue = shop;
            so.FindProperty("charactersButton").objectReferenceValue = chars;   // màn Nhân vật (HANDOFF_Coinpybara_Characters)
            so.FindProperty("capyStage").objectReferenceValue = capyStage;
            so.FindProperty("quytText").objectReferenceValue = quyt;
            so.FindProperty("ngocText").objectReferenceValue = ngoc;
            so.FindProperty("avatarImage").objectReferenceValue = avatar;
            so.FindProperty("ngocPlusButton").objectReferenceValue = ngocPlus;
            so.FindProperty("toastText").objectReferenceValue = toast;
            so.FindProperty("tutorialBadgeText").objectReferenceValue = tutorialBadge;
            so.FindProperty("tutorialHalfWidth").floatValue = 257f;
            so.FindProperty("tutorialFullWidth").floatValue = 532f;
            so.FindProperty("tutorialSprite").objectReferenceValue = s.blue;
            so.FindProperty("tutorialWideSprite").objectReferenceValue = s.blueWide;
            so.FindProperty("titleBadge").objectReferenceValue = titleBadge.gameObject;
            so.FindProperty("progressGroup").objectReferenceValue = progress.gameObject;
            so.FindProperty("progressFill").objectReferenceValue = barFill;
            so.FindProperty("progressText").objectReferenceValue = progressText;
            so.FindProperty("nextLevelCard").objectReferenceValue = next.gameObject;
            so.FindProperty("nextLevelLabel").objectReferenceValue = nextLabel;
            so.FindProperty("nextLevelTitle").objectReferenceValue = nextTitle;
            so.FindProperty("nextLevelReward").objectReferenceValue = nextReward;
            so.FindProperty("nextLevelButton").objectReferenceValue = nextPlay;
            so.FindProperty("inventoryButton").objectReferenceValue = inventory;   // màn Kho đồ (HANDOFF_Coinpybara_KhoDo)
            so.FindProperty("shopCatalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Coinpybara.Shop.ShopCatalog>(ShopBuilder.CatalogPath);
            so.FindProperty("inventoryBadge").objectReferenceValue = invBadge.gameObject;
            so.FindProperty("inventoryBadgeText").objectReferenceValue = invBadgeText;
            so.FindProperty("charactersBadge").objectReferenceValue = charBadge.gameObject;
            so.FindProperty("charactersBadgeText").objectReferenceValue = charBadgeText;
            so.FindProperty("questButton").objectReferenceValue = quests;   // pop-up Nhiệm vụ (HANDOFF_Coinpybara_NhiemVu)
            so.FindProperty("questPopup").objectReferenceValue = questPopup;
            so.FindProperty("questBadge").objectReferenceValue = questBadge.gameObject;
            so.FindProperty("questBadgeText").objectReferenceValue = questBadgeText;
            so.FindProperty("achievementButton").objectReferenceValue = achieve;   // màn Thành tựu (HANDOFF_Coinpybara_ThanhTuu)
            var achCatalog = AssetDatabase.LoadAssetAtPath<Coinpybara.Achievements.AchievementCatalog>(AchievementBuilder.CatalogPath);
            if (achCatalog == null)
                Debug.LogError($"[{Who}] Chưa có {AchievementBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng màn Thành tựu trước, " +
                               "rồi chạy lại menu này (số đỏ của nút Thành tựu cần danh mục).");
            so.FindProperty("achievementCatalog").objectReferenceValue = achCatalog;
            so.FindProperty("achievementBadge").objectReferenceValue = achBadge.gameObject;
            so.FindProperty("achievementBadgeText").objectReferenceValue = achBadgeText;
            so.FindProperty("settingsButton").objectReferenceValue = settings;
            so.FindProperty("settingsPopup").objectReferenceValue = settingsPopup;
            so.FindProperty("playerNameText").objectReferenceValue = nameText;
            so.FindProperty("profileButton").objectReferenceValue = profileButton;
            so.FindProperty("namePillButton").objectReferenceValue = namePillButton;
            SetComingSoon(so.FindProperty("comingSoonButtons"));
            so.FindProperty("mailButton").objectReferenceValue = mail;
            so.FindProperty("mailPopup").objectReferenceValue = mailPopup;
            so.FindProperty("giftPopup").objectReferenceValue = giftPopup;
            so.FindProperty("mailBadge").objectReferenceValue = mailBadge.gameObject;
            so.FindProperty("mailBadgeText").objectReferenceValue = mailBadgeText;
            so.FindProperty("settingsDot").objectReferenceValue = settingsDot.gameObject;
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
            trt.sizeDelta = new Vector2(532f, trt.sizeDelta.y);
            tutorial.image.sprite = s.blueWide;
            invBadge.gameObject.SetActive(false);
            charBadge.gameObject.SetActive(false);
            questBadge.gameObject.SetActive(false);
            achBadge.gameObject.SetActive(false);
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

        /// <summary>Mép trái icon 115×115 của 4 ô thanh dưới trong Figma (khung 1920×1080), y = 895 — trồi lên trên thanh.</summary>
        private static readonly float[] BarIconX = { 1208f, 1377f, 1547f, 1717f };

        /// <summary>Một ô trong thanh dưới: icon 115 trên (trồi khỏi mép thanh), chữ dưới, nền trong suốt (khung là của cả thanh).</summary>
        private static Button BarButton(RectTransform bar, int index, string name, string icon, string label,
                                        TMP_FontAsset font, Material outline)
        {
            // Ô bấm 150×104 ở x = 1190 + 170·i, y = 938 (khung 1920×1080); thanh ở 1160, 932.
            float cellX = 30 + 170 * index;
            var img = Framed(bar, name, TL, cellX, 6, 150, 104, new Vector2(720, 116), null, 1f);
            img.color = Color.clear;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Icon(img.rectTransform, "Icon", icon, BarIconX[index] - 1160f - cellX, 895f - 938f, 115, null, font, outline);
            Label(img.rectTransform, "Label", label, 0, 64, 150, 38, 19, TextAlignmentOptions.Center, font, outline);   // Figma y = 1002, 150×38
            return b;
        }

        // ---------- Pin + wifi ----------

        private static void BuildDeviceStatus(RectTransform main, TMP_FontAsset font, Material outline)
        {
            var group = Place(main, "DeviceStatus", TR, 1782, 45, 102, 56, Ref1080);

            var wifi = Fill(Place(group, "Wifi", TL, 0, 5, 44, 44, new Vector2(102, 56)), Color.white);   // Figma 1782, 50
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
            var sendImg = Framed(box, "SendButton", TL, 472, 96, 56, 56, size, null, 1f);   // Figma Icon_Send 512, 976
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
            public Sprite panel;                                  // ảnh Figma 9-slice, đã cắt lề trong suốt
            public Sprite orange, blue, blueWide, purple;         // nút export nguyên khung (Simple, không 9-slice)
            public Sprite pillName, pillChat, pillCurrency;       // pill export nguyên khung, độ mờ nằm sẵn trong PNG
            public Sprite bar, chat, track, fill;                 // vẽ bằng code
        }

        /// <summary>
        /// Frame_Panel: border và lề trong suốt (trái, dưới, phải, trên) đo trên ảnh gốc 21/10/2026.
        /// Border = lề + phần góc phải giữ nguyên (bán kính bo góc, dải bóng sáng trên nút). KHÔNG dùng số trong
        /// Docs/figma-ui-assets.md mục 4: số đó mỏng hơn bán kính bo góc thật nên góc bị kéo méo.
        /// Nút chế độ chơi và các pill (08/11/2026): mỗi cái một PNG export đúng kích thước hiển thị, không kéo giãn.
        /// Nút cần rộng hơn thì dùng ảnh rộng riêng (Button_Blue ↔ Button_Blue_Wide).
        /// </summary>
        private static MenuSkin LoadSkin()
        {
            return new MenuSkin
            {
                panel  = LoadCroppedFrame(BrightDir + "Frame_Panel.png",   new Vector4(63, 63, 63, 63), new Vector4(25, 25, 25, 25), Who),
                orange   = LoadWholeSprite(BrightDir + "Button_Orange.png", Who),      // 532×251
                blue     = LoadWholeSprite(BrightDir + "Button_Blue.png", Who),        // 257×191
                blueWide = LoadWholeSprite(BrightDir + "Button_Blue_Wide.png", Who),   // 532×191
                purple   = LoadWholeSprite(BrightDir + "Button_Purple.png", Who),      // 257×191
                pillName     = LoadWholeSprite(BrightDir + "Frame_Pill_PlayerName.png", Who),   // 340×60
                pillChat     = LoadWholeSprite(BrightDir + "Frame_Pill_WorldChat.png", Who, new Vector4(30, 0, 30, 0)),   // 560×60, cắt ngang tại 2 đầu bo (bán kính 30)
                pillCurrency = LoadWholeSprite(BrightDir + "Frame_Pill_Currency.png", Who, new Vector4(32, 0, 32, 0)),     // 300×64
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
        /// Ô hiện nguyên một ảnh export sẵn (Simple + giữ tỉ lệ, không 9-slice). Ô đặt đúng bằng khung PNG
        /// thì ảnh hiện 1:1; ô khác tỉ lệ thì ảnh thu vừa ô, không bị kéo méo.
        /// </summary>
        private static Image Picture(RectTransform parent, string name, Vector2 anchor, float x, float y, float w, float h,
                                     Vector2 refSize, Sprite sprite)
        {
            var img = Fill(Place(parent, name, anchor, x, y, w, h, refSize), Color.white);
            img.sprite = sprite;
            Whole(img);
            return img;
        }

        private static Button PictureButton(RectTransform parent, string name, Vector2 anchor, float x, float y, float w, float h,
                                            Vector2 refSize, Sprite sprite)
        {
            var img = Picture(parent, name, anchor, x, y, w, h, refSize, sprite);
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
        //  NÚT CÀI ĐẶT TRONG VÁN (Figma Gameplay_SettingsButton_Drag / Gameplay_Settings / Gameplay_MenuConfirm)
        // ============================================================

        /// <summary>
        /// Prefab InGameMenu: nút bánh răng 72×72 trên dải NHẬT KÝ + pop-up Cài đặt dùng chung lồng vào (prefab
        /// SettingsPopup bản trong ván: không tab Tài khoản, có RỜI TRẬN và hộp hỏi "Về màn hình chính?").
        /// Cần chạy Dựng pop-up Cài đặt trước (TutorialBuilder kiểm tra).
        /// </summary>
        internal static InGameMenu BuildInGameMenuPrefab(string folder)
        {
            // 600: trên UI ván đấu; lớp phủ hướng dẫn (640) và màn kết quả (650) phủ lên nút này.
            var root = MakeCanvasRoot("InGameMenu", 600);

            // ---------- Nút cài đặt cố định (HANDOFF_Coinpybara_NhatKyThuGon, bản B, 23/11/2026) ----------
            // Ô vuông 72×72 bo 22, cùng kiểu dải NHẬT KÝ, đứng ngay trên dải trong cột điều khiển bên phải.
            // Neo phải-giữa vùng an toàn; ChatLogDrawer (Canvas ván đấu, cùng CanvasScaler) dời x theo nhật ký mở/thu.
            // Vùng bấm 112×72: thêm 40 vô hình về phía sân (72 đơn vị chỉ ~4–5mm trên điện thoại).
            // Đã bỏ kéo thả (DragToEdge) và quầng sáng khi kéo.
            var gear = GameplaySkin.Box(root, "SettingsButton", 0, 0, 112, 72);
            gear.anchorMin = gear.anchorMax = new Vector2(1f, 0.5f);
            gear.pivot = new Vector2(1f, 0.5f);
            gear.anchoredPosition = new Vector2(-394f, 138f);   // nhật ký mở: R − (26 + 356 + 12); tâm = C + 174 − 36
            var hit = gear.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);

            var face = GameplaySkin.Box(gear, "Face", 40, 0, 72, 72);
            var gearBg = FigmaSkin.Place(face, GameplaySkin.DrawerTile("SettingsTile", 72, 72, 22, 6), "Bg");
            var icon = GameplaySkin.IconImage(face, "Icon", 17, 17, 38, 38, GameplaySkin.Icon("Icon_Gear.png"));
            icon.color = Color.white;   // trắng đặc (trước: trắng mờ 72%)

            var btn = gear.gameObject.AddComponent<Button>();
            btn.targetGraphic = gearBg;
            WrapInSafeArea(root);

            // ---------- Pop-up Cài đặt dùng chung, bản trong ván (HANDOFF_Coinpybara_CaiDat mục 8) ----------
            // Thay popup CÀI ĐẶT trống + hộp hỏi thoát cũ: RỜI TRẬN và "Về màn hình chính?" nằm trong pop-up mới.
            var settingsPopup = SettingsPopupBuilder.Instantiate(root, inGame: true);

            var menu = root.gameObject.AddComponent<InGameMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("menuButton").objectReferenceValue = btn;
            so.FindProperty("settingsPopup").objectReferenceValue = settingsPopup;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"{folder}/InGameMenu.prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab.GetComponent<InGameMenu>();
        }

        /// <summary>Khung 1920×1080 giữa canvas — con đặt bằng toạ độ frame Figma.</summary>
        private static RectTransform Frame1080(RectTransform parent)
        {
            var rt = GameplaySkin.Box(parent, "Frame", 0, 0, 1920, 1080);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }
    }
}
