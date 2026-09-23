using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Player;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng sân đấu Coinpybara theo đúng bộ số đã chốt 23/09/2026 (xem Docs/walkthrough.md Phần 0–4).
    ///
    /// Chạy lại được nhiều lần: object nào đã có thì cập nhật tại chỗ chứ không nhân bản.
    /// Mọi thao tác nằm trong một nhóm Undo — Ctrl+Z một lần là về như cũ.
    /// </summary>
    public static class ArenaBuilder
    {
        // ============================================================
        //  BỘ SỐ ĐÃ CHỐT — sửa ở đây rồi chạy lại là toàn scene đổi theo
        // ============================================================
        private const float FieldSize  = 10f;    // cạnh mặt sân
        private const float LedgeWidth = 1.5f;   // bề rộng gờ
        private const float LedgeTopY  = 0.5f;   // mặt trên gờ
        private const float CellGap    = 1.05f;  // khoảng cách giữa 6 ô
        private const float CamPitch   = 50f;
        private const float CamDist    = 27f;
        private const float CamPush    = 1f;     // đẩy sân lên
        private const float CamFov     = 30f;
        private const float CapyHeight = 2.5f;

        private static float Half   => FieldSize * 0.5f;             // 5.0
        private static float TrayC  => Half + LedgeWidth * 0.5f;     // 5.75
        private static float SpawnD => Half - 1.2f;                  // 3.8

        private const string TabletopRoot = "[3D_Tabletop]";
        private const string MatFolder    = "Assets/Materials/Arena";

        private struct Seat
        {
            public string station, capy, spawn;
            public int id;
            public Vector3 pos;
            public float yaw;
            public Color color;
        }

        private static readonly Seat[] Seats =
        {
            new Seat { station = "PlayerBottom", capy = "Capy_0", spawn = "Spawn_Bottom", id = 0,
                       yaw = 0f,    color = new Color(0.910f, 0.706f, 0.369f) },  // #E8B45E
            new Seat { station = "PlayerLeft",   capy = "Capy_1", spawn = "Spawn_Left",   id = 1,
                       yaw = 90f,   color = new Color(0.769f, 0.545f, 0.847f) },  // #C48BD8
            new Seat { station = "PlayerTop",    capy = "Capy_2", spawn = "Spawn_Top",    id = 2,
                       yaw = 180f,  color = new Color(0.435f, 0.761f, 0.690f) },  // #6FC2B0
            new Seat { station = "PlayerRight",  capy = "Capy_3", spawn = "Spawn_Right",  id = 3,
                       yaw = -90f,  color = new Color(0.914f, 0.561f, 0.463f) },  // #E98F76
        };

        // ============================================================

        [MenuItem("Coinpybara/Dựng sân đấu", false, 10)]
        private static void Build()
        {
            bool ok = EditorUtility.DisplayDialog(
                "Dựng sân đấu Coinpybara",
                "Sẽ dựng mặt sân 10×10, 4 gờ bảo vật, 4 khay 6 ô, 4 điểm spawn, 4 mô hình capybara, " +
                "và đặt lại Main Camera.\n\n" +
                "Bàn elip cũ (CenterTable) và các khay cũ trong 4 station sẽ bị XOÁ.\n\n" +
                "Chạy lại nhiều lần được. Ctrl+Z một lần là hoàn tác hết.",
                "Dựng", "Huỷ");
            if (!ok) return;

            Undo.SetCurrentGroupName("Dựng sân đấu Coinpybara");
            int group = Undo.GetCurrentGroup();

            SetupCardSprites();

            var mats = BuildMaterials();
            var root = GetOrCreate(null, TabletopRoot);

            RemoveOldTable(root);
            BuildFloor(root, mats);
            BuildLedges(root, mats);
            BuildSpawns(root);
            BuildCapys(root, mats);
            BuildStations(root, mats);
            BuildCard(root, mats);
            SetupCamera();
            // Nhịp độ nằm ở field serialize nên scene luôn thắng mặc định trong code —
            // phải ghi đè, và ghi từ cả hai menu để chạy menu nào cũng đúng.
            CanvasBuilder.ApplyPacing();

            Undo.CollapseUndoOperations(group);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);   // lưu luôn: quên Ctrl+S là chạy xong vẫn y nguyên

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log($"<color=#6FC2B0>[ArenaBuilder {BuilderVersion}] Dựng sân đấu xong và ĐÃ LƯU scene.</color> " +
                      $"Sân {FieldSize}×{FieldSize}, gờ {LedgeWidth}, camera góc {CamPitch}° FOV {CamFov}. " +
                      "Không thấy dòng này trong Console = menu chưa chạy, hoặc Unity chưa biên dịch lại.");
        }

        /// <summary>
        /// Đổi mỗi lần sửa trình dựng. In ra Console lúc chạy xong, để phân biệt "đã chạy mà
        /// vẫn lỗi" với "Unity còn đang chạy bản code cũ".
        /// </summary>
        private const string BuilderVersion = "v6 — sửa mặt thẻ bị lật gương";

        // ============================================================
        //  MẶT SÂN & GỜ
        // ============================================================

        private static void RemoveOldTable(GameObject root)
        {
            var old = root.transform.Find("CenterTable");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        private static void BuildFloor(GameObject root, Materials m)
        {
            var floor = GetOrCreatePrimitive(root, "ArenaFloor", PrimitiveType.Cube);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localRotation = Quaternion.identity;
            floor.transform.localScale = new Vector3(FieldSize, 0.2f, FieldSize);
            Paint(floor, m.floor);
        }

        private static void BuildLedges(GameObject root, Materials m)
        {
            // Gờ trên/dưới dài hơn để trùm hai góc; gờ trái/phải chỉ dài bằng mặt sân
            // nên bốn gờ không chồng lên nhau.
            float longSide = FieldSize + 2f * LedgeWidth;
            float y = LedgeTopY * 0.5f;

            MakeLedge(root, m, "Ledge_Bottom", new Vector3(0f, y, -TrayC), new Vector3(longSide, LedgeTopY, LedgeWidth));
            MakeLedge(root, m, "Ledge_Top",    new Vector3(0f, y,  TrayC), new Vector3(longSide, LedgeTopY, LedgeWidth));
            MakeLedge(root, m, "Ledge_Left",   new Vector3(-TrayC, y, 0f), new Vector3(LedgeWidth, LedgeTopY, FieldSize));
            MakeLedge(root, m, "Ledge_Right",  new Vector3( TrayC, y, 0f), new Vector3(LedgeWidth, LedgeTopY, FieldSize));
        }

        private static void MakeLedge(GameObject root, Materials m, string name, Vector3 pos, Vector3 scale)
        {
            var g = GetOrCreatePrimitive(root, name, PrimitiveType.Cube);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = scale;
            Paint(g, m.ledge);
        }

        // ============================================================
        //  SPAWN & MÔ HÌNH
        // ============================================================

        private static Vector3 SpawnPos(int id)
        {
            // Mỗi người ở góc sân CHẠM vào gờ của chính họ.
            switch (id)
            {
                case 0:  return new Vector3(-SpawnD, 0f, -SpawnD);  // Bạn — gờ dưới
                case 1:  return new Vector3(-SpawnD, 0f,  SpawnD);  // Bot Trái
                case 2:  return new Vector3( SpawnD, 0f,  SpawnD);  // Bot Trên
                default: return new Vector3( SpawnD, 0f, -SpawnD);  // Bot Phải
            }
        }

        private static void BuildSpawns(GameObject root)
        {
            foreach (var s in Seats)
            {
                var g = GetOrCreate(root, s.spawn);
                g.transform.localPosition = SpawnPos(s.id);
                g.transform.localRotation = Quaternion.identity;
                g.transform.localScale = Vector3.one;
            }
        }

        private static void BuildCapys(GameObject root, Materials m)
        {
            foreach (var s in Seats)
            {
                // Mô hình TÁCH KHỎI station: capybara đi lại tự do nên không thể là con của station.
                var g = GetOrCreatePrimitive(root, s.capy, PrimitiveType.Capsule);
                Vector3 p = SpawnPos(s.id);
                p.y = CapyHeight * 0.5f;
                g.transform.localPosition = p;
                // Quay mặt về tâm sân
                g.transform.localRotation = Quaternion.LookRotation(-new Vector3(p.x, 0f, p.z).normalized, Vector3.up);
                g.transform.localScale = new Vector3(CapyHeight * 0.55f, CapyHeight * 0.5f, CapyHeight * 0.55f);
                Paint(g, m.player[s.id]);
            }
        }

        // ============================================================
        //  4 TRẠM + KHAY 6 Ô
        // ============================================================

        private static void BuildStations(GameObject root, Materials m)
        {
            foreach (var s in Seats)
            {
                var st = GetOrCreate(root, s.station);
                st.transform.localPosition = SeatPos(s.id);
                st.transform.localRotation = Quaternion.Euler(0f, s.yaw, 0f);
                st.transform.localScale = Vector3.one;

                ClearOldTray(st);
                var cells = BuildTray(st, m, s);

                var comp = st.GetComponent<Player3DStation>();
                if (comp == null) comp = Undo.AddComponent<Player3DStation>(st);
                Undo.RecordObject(comp, "Gán Player3DStation");

                comp.targetPlayerId = s.id;
                comp.playerModel = root.transform.Find(s.capy)?.gameObject;
                comp.playerModelRenderer = comp.playerModel != null
                    ? comp.playerModel.GetComponentInChildren<Renderer>() : null;
                comp.relicStatues = cells.statues;
                comp.relicCells = cells.sockets;
                comp.trayRenderer = null;
                comp.trayRenderers = cells.bases;
                EditorUtility.SetDirty(comp);
            }
        }

        private static Vector3 SeatPos(int id)
        {
            switch (id)
            {
                case 0:  return new Vector3(0f, 0f, -TrayC);
                case 1:  return new Vector3(-TrayC, 0f, 0f);
                case 2:  return new Vector3(0f, 0f,  TrayC);
                default: return new Vector3( TrayC, 0f, 0f);
            }
        }

        private static void ClearOldTray(GameObject station)
        {
            // Xoá khay cũ (cong, hoặc 6 bệ rời của bản cũ hơn nữa) trước khi dựng lại.
            for (int i = station.transform.childCount - 1; i >= 0; i--)
            {
                var c = station.transform.GetChild(i);
                if (c.name == "RelicTray" || c.name.StartsWith("Slot") || c.name == "PlayerModel")
                    Undo.DestroyObjectImmediate(c.gameObject);
            }
        }

        private struct TrayParts
        {
            public List<GameObject> statues;
            public List<Renderer> sockets;
            public List<Renderer> bases;
        }

        private static TrayParts BuildTray(GameObject station, Materials m, Seat s)
        {
            var parts = new TrayParts
            {
                statues = new List<GameObject>(),
                sockets = new List<Renderer>(),
                bases = new List<Renderer>()
            };

            var tray = GetOrCreate(station, "RelicTray");
            tray.transform.localPosition = Vector3.zero;
            tray.transform.localRotation = Quaternion.identity;
            tray.transform.localScale = Vector3.one;   // Empty cha PHẢI giữ (1,1,1)

            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * CellGap;

                // Gờ thẳng nên 6 ô xếp thẳng hàng, Rotation Y = 0 hết.
                var cell = GetOrCreate(tray, $"Cell_{i + 1}");
                cell.transform.localPosition = new Vector3(x, LedgeTopY + 0.06f, 0f);
                cell.transform.localRotation = Quaternion.identity;
                cell.transform.localScale = Vector3.one;

                var b = GetOrCreatePrimitive(cell, "CellBase", PrimitiveType.Cube);
                b.transform.localPosition = Vector3.zero;
                b.transform.localScale = new Vector3(0.90f, 0.12f, 0.84f);
                Paint(b, m.cellBase);
                StripCollider(b);
                parts.bases.Add(b.GetComponent<Renderer>());

                var sock = GetOrCreatePrimitive(cell, "CellSocket", PrimitiveType.Cube);
                sock.transform.localPosition = new Vector3(0f, 0.07f, 0f);
                sock.transform.localScale = new Vector3(0.62f, 0.04f, 0.58f);
                Paint(sock, m.cellSocket);
                StripCollider(sock);
                parts.sockets.Add(sock.GetComponent<Renderer>());

                var st = GetOrCreatePrimitive(cell, $"Statue_{i + 1}", PrimitiveType.Capsule);
                st.transform.localPosition = new Vector3(0f, 0.41f, 0f);
                st.transform.localScale = Vector3.one * 0.35f;
                Paint(st, m.player[s.id]);
                StripCollider(st);
                parts.statues.Add(st);
            }

            return parts;
        }

        // ============================================================
        //  THẺ BÀI 3D
        // ============================================================

        [MenuItem("Coinpybara/Đặt import settings cho ảnh thẻ", false, 20)]
        private static void SetupCardSprites()
        {
            const string dir = "Assets/Resources/Cards";
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning($"[ArenaBuilder] Không thấy {dir} — bỏ qua bước import ảnh thẻ.");
                return;
            }

            int n = 0;
            foreach (var path in Directory.GetFiles(dir, "*.png"))
            {
                string p = path.Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;

                bool dirty = ti.textureType != TextureImporterType.Sprite
                             || !ti.mipmapEnabled
                             || ti.maxTextureSize != 1024
                             || ti.textureCompression != TextureImporterCompression.CompressedHQ;
                if (!dirty) continue;

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = true;          // thẻ nằm phẳng dưới camera chúc 50° — thiếu mip là chữ rỗ
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
                n++;
            }
            if (n > 0) Debug.Log($"[ArenaBuilder] Đã đặt lại import settings cho {n} ảnh thẻ.");
        }

        // Chồng bài: thân là mép giấy, mặt trên là một tấm riêng in mặt lưng của lá kế tiếp.
        // Tấm mặt trên làm ANH EM của chồng bài chứ không phải con: chồng bài scale không đều
        // (1.3 × 0.35 × 2.17), mà con bị xoay dưới scale không đều thì Unity làm méo hình.
        private const float DeckW = 1.30f;
        private const float DeckH = 0.35f;
        private const float DeckD = DeckW / 0.6f;   // ảnh thẻ 1620×2700 → tỉ lệ 0.6
        private static readonly Vector3 DeckPos = new Vector3(-2.45f, 0.28f, 0.2f);

        /// <summary>
        /// Độ cao của tấm mặt trên. Mặt khối chồng bài ở 0.455; giá trị này do người dùng tự
        /// kéo trong Editor rồi chốt lại — nhỏ hơn thì hai bề mặt còn tranh nhau điểm ảnh.
        /// </summary>
        private const float DeckTopY = 0.5f;

        private static Transform BuildDeckPile(GameObject root, Materials m)
        {
            var deck = root.transform.Find("DrawDeckPile");
            if (deck == null)
            {
                Debug.LogError($"[ArenaBuilder] Không thấy DrawDeckPile dưới {TabletopRoot} — " +
                               "chồng bài sẽ không có mặt lưng.");
            }
            else
            {
                Undo.RecordObject(deck, "Dời chồng bài");
                deck.localPosition = DeckPos;
                deck.localScale = new Vector3(DeckW, DeckH, DeckD);
                Paint(deck.gameObject, m.deckEdge);
            }

            if (LoadTexture("BACK_Normal") == null || LoadTexture("BACK_Mystery") == null)
            {
                Debug.LogError("[ArenaBuilder] Thiếu BACK_Normal.png hoặc BACK_Mystery.png trong " +
                               "Assets/Resources/Cards — mặt lưng sẽ trắng trơn.");
            }

            // Plane (không phải Quad) vì pháp tuyến của Plane chắc chắn hướng LÊN ở rotation 0,
            // và chiều dương V của nó chạy về +Z — tức là "đầu" tấm ảnh nằm ở phía xa,
            // đọc xuôi từ chỗ người chơi ngồi. Mesh Plane là 10×10 nên scale phải chia 10.
            var top = GetOrCreatePrimitive(root, "DrawDeckTopFace", PrimitiveType.Plane);
            top.transform.localPosition = new Vector3(DeckPos.x, DeckTopY, DeckPos.z);
            // Chiều dương V của mesh Plane chạy về -Z chứ không phải +Z như tôi tưởng, nên
            // ảnh ra ngược đầu. Xoay 180° quanh trục đứng là đọc xuôi từ chỗ người chơi ngồi.
            top.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            top.transform.localScale = new Vector3(DeckW / 10f, 1f, DeckD / 10f);
            Paint(top, m.deckTop);
            StripCollider(top);

            var pile = top.GetComponent<DeckPileView>();
            if (pile == null) pile = Undo.AddComponent<DeckPileView>(top);

            var so = new SerializedObject(pile);
            so.FindProperty("topFace").objectReferenceValue = top.GetComponent<Renderer>();
            so.FindProperty("backNormal").objectReferenceValue = LoadTexture("BACK_Normal");
            so.FindProperty("backMystery").objectReferenceValue = LoadTexture("BACK_Mystery");
            so.ApplyModifiedPropertiesWithoutUndo();

            return deck;
        }

        private static void BuildCard(GameObject root, Materials m)
        {
            var deck = BuildDeckPile(root, m);

            var cm = root.transform.Find("CardManager");
            if (cm == null)
            {
                Debug.LogWarning("[ArenaBuilder] Không thấy CardManager — bỏ qua phần thẻ bài.");
                return;
            }

            var center = cm.Find("CenterPoint");
            if (center != null)
            {
                Undo.RecordObject(center, "Hạ thẻ xuống mặt sân");
                center.localPosition = new Vector3(0f, 0.13f, 0f);
            }

            var cardRoot = cm.Find("CardRoot");
            if (cardRoot == null) return;

            var card = cardRoot.Find("Card");
            if (card != null)
            {
                // Ảnh thẻ 1620×2700 → tỉ lệ 0.6. Để nguyên 2.2 là ảnh bị bè ngang.
                Undo.RecordObject(card, "Sửa tỉ lệ lá bài");
                card.localScale = new Vector3(CardW, CardT, CardD);
                // Chỉ còn nhìn thấy cạnh bên của khối này, nên sơn màu mép giấy.
                Paint(card.gameObject, m.deckEdge);
            }

            var front = cardRoot.Find("FrontFace") as RectTransform;
            var back = cardRoot.Find("BackFace") as RectTransform;
            Image faceImg = null, backImg = null;

            if (front == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/FrontFace — mặt ngửa sẽ không hiện.");
            else
            {
                SizeCanvas(front);
                PlaceCardFace(front, faceUp: true);
                // Nằm dưới cùng để lớp chữ dự phòng (thẻ chưa có ảnh) vẫn vẽ đè lên được.
                faceImg = EnsureStretchImage(front, "CardFaceImage", asFirstChild: true);
            }

            if (back == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/BackFace — mặt úp sẽ không hiện.");
            else
            {
                SizeCanvas(back);
                PlaceCardFace(back, faceUp: false);
                backImg = EnsureStretchImage(back, "CardBackImage", asFirstChild: true);

                // Mặt lưng chỉ cần ĐÚNG MỘT tấm ảnh, không có lớp chữ dự phòng nào
                // (BACK_Mystery.png đã có sẵn dấu ?).
                //
                // Scene dựng tay còn sót một Image màu tím đứng SAU CardBackImage trong danh
                // sách con, mà uGUI vẽ theo đúng thứ tự đó — nên nó phủ kín mặt lưng. Nhìn ra
                // là một tấm màu trơn, và mọi suy đoán về vị trí hay z-fighting đều trượt.
                int purged = 0;
                for (int i = back.childCount - 1; i >= 0; i--)
                {
                    var child = back.GetChild(i);
                    if (child == null || child.name == "CardBackImage") continue;
                    Undo.DestroyObjectImmediate(child.gameObject);
                    purged++;
                }
                if (purged > 0)
                    Debug.Log($"[ArenaBuilder] Đã xoá {purged} lớp thừa đè lên mặt lưng thẻ.");
            }

            // In ra đúng cái vừa ghi vào scene. Lần trước cả hai mặt nằm ở (0,0,0) — lọt trong
            // lòng khối thẻ — mà không có gì báo, nên nhìn vào chỉ thấy "vẫn y nguyên".
            if (front != null && back != null)
            {
                Debug.Log($"[ArenaBuilder] Mặt thẻ đã đặt lại: " +
                          $"FrontFace pos={front.localPosition} rot={front.localRotation.eulerAngles}, " +
                          $"BackFace pos={back.localPosition} rot={back.localRotation.eulerAngles}. " +
                          $"Cả hai phải KHÁC (0,0,0) thì mới nhô ra khỏi khối thẻ.");
            }

            var view = cm.GetComponent<Card3DView>();
            if (view == null) return;

            Undo.RecordObject(view, "Gán Card3DView");
            view.cardFaceImage = faceImg;
            view.cardBackImage = backImg;
            view.backNormalSprite = LoadSprite("BACK_Normal");
            view.backMysterySprite = LoadSprite("BACK_Mystery");
            view.normalCenterRotation = Vector3.zero;
            view.minigameYawDegrees = 90f;
            view.minigameYawDuration = 0.25f;
            if (view.deckPosition == null && deck != null) view.deckPosition = deck;
            if (view.centerPosition == null && center != null) view.centerPosition = center;
            EditorUtility.SetDirty(view);
        }

        private const float CardW = 1.92f;
        private const float CardT = 0.04f;    // bề dày lá bài
        private const float CardD = 3.2f;

        /// <summary>
        /// Khe hở giữa mặt thẻ và bề mặt khối thẻ nằm ngay dưới nó.
        ///
        /// Camera đứng cách sân 27 đơn vị với near clip 0.3, nên bước lượng tử của depth buffer
        /// ở đó vào khoảng 1.4e-4; khe 0.012 cho chừng 85 bước, trên màn hình chưa tới 1 pixel.
        ///
        /// (Không phải nguyên nhân của vụ "thẻ màu tím" — cái đó là một Image thừa vẽ đè.)
        /// </summary>
        private const float SurfaceLift = 0.012f;

        /// <summary>
        /// World rotation mà một mặt thẻ phải có KHI NÓ ĐANG NGỬA LÊN.
        ///
        /// Giá trị này đo ra từ màn hình thật, không suy từ lý thuyết nào về hướng của Canvas:
        ///
        ///   BackFace ở Rx(90), thẻ úp ở Rz(180) → world = Rz(180)·Rx(90)
        ///   → trên màn hình ảnh bị LẬT GƯƠNG ngang, chiều dọc vẫn đúng
        ///     (móc dấu "?" ngược, nhưng cái chấm vẫn nằm dưới)
        ///
        /// Lá bài nằm phẳng trong mặt phẳng XZ nên trục Z NẰM TRONG mặt phẳng lá bài — xoay
        /// 180° quanh Z là lật úp lá bài, tức đảo chiều ngang và giữ nguyên chiều dọc. Đang bị
        /// đảo ngang thì dùng thêm đúng một lần Rz(180) nữa là về:
        ///
        ///   Rz(180) · Rz(180) · Rx(90) = Rx(90)
        ///
        /// Phân biệt lật gương với xoay 180° bằng một chi tiết bất đối xứng theo chiều dọc:
        /// xoay thì cái chấm của dấu "?" nhảy lên trên, lật gương thì không.
        /// </summary>
        private static Quaternion FaceUpRot => Quaternion.Euler(90f, 0f, 0f);

        /// <summary>
        /// Đặt một mặt thẻ (Canvas world-space) cho đúng.
        ///
        /// Trong scene cũ cả hai mặt đều nằm ở localPosition (0,0,0) — tức là **lọt hẳn vào
        /// giữa lòng khối thẻ dày 0.04**. Mặt trên của khối nằm gần camera hơn nên che sạch,
        /// và cái người chơi nhìn thấy suốt từ trước tới nay chỉ là material của khối: một
        /// tấm màu trơn. Hai mặt lại còn quay ngược nhau: FrontFace hướng xuống đất.
        ///
        /// Lá bài lật quanh trục Z (flipSideways), nên mặt úp phải thoả: Rz(180) · Rb = Rf.
        /// Suy ra Rb = Rz(180)⁻¹ · Rf, và nằm ở mặt dưới để lật lên là đúng chiều.
        /// </summary>
        private static void PlaceCardFace(RectTransform rt, bool faceUp)
        {
            const float lift = CardT * 0.5f + SurfaceLift;   // nhô khỏi bề mặt khối, tránh z-fighting

            Undo.RecordObject(rt, "Đặt mặt thẻ");
            if (faceUp)
            {
                rt.localPosition = new Vector3(0f, lift, 0f);
                rt.localRotation = FaceUpRot;
            }
            else
            {
                rt.localPosition = new Vector3(0f, -lift, 0f);
                rt.localRotation = Quaternion.Inverse(Quaternion.Euler(0f, 0f, 180f)) * FaceUpRot;
            }
        }

        private static void SizeCanvas(RectTransform rt)
        {
            Undo.RecordObject(rt, "Sửa cỡ Canvas thẻ");
            rt.sizeDelta = new Vector2(384f, 640f);   // × Scale 0.005 = 1.92 × 3.2, khớp khối Card
        }

        private static Image EnsureStretchImage(RectTransform parent, string name, bool asFirstChild)
        {
            var t = parent.Find(name) as RectTransform;
            if (t == null)
            {
                var g = new GameObject(name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
                t = (RectTransform)g.transform;
                t.SetParent(parent, false);
            }
            if (asFirstChild) t.SetAsFirstSibling();

            Undo.RecordObject(t, "Căn " + name);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = Vector2.zero;
            t.offsetMax = Vector2.zero;
            t.localScale = Vector3.one;

            var img = t.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(t.gameObject);
            img.preserveAspect = false;   // khung đã đúng tỉ lệ; bật vào chỉ sinh viền
            img.color = Color.white;
            return img;
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/Cards/{fileName}.png");
        }

        /// <summary>Cùng file ảnh, nhưng lấy dạng Texture để nhét vào material 3D.</summary>
        private static Texture2D LoadTexture(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Cards/{fileName}.png");
        }

        // ============================================================
        //  XÚC XẮC 3D
        // ============================================================

        /// <summary>
        /// Cục xúc xắc là CON CỦA CAMERA, đặt trước ống kính một khoảng cố định — nên nó luôn
        /// nằm giữa khung hình với đúng một kích thước, không phụ thuộc camera ngắm đâu.
        /// </summary>
        private static void BuildDice(Camera cam, Materials m)
        {
            const float Dist = 4f;       // khoảng cách trước ống kính
            const float Size = 1.05f;

            var cube = GetOrCreatePrimitive(cam.gameObject, "DiceCube", PrimitiveType.Cube);
            cube.transform.localPosition = new Vector3(0f, 0f, Dist);
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = Vector3.one * Size;
            Paint(cube, m.diceBody);
            StripCollider(cube);

            // Xoá chấm cũ rồi nặn lại — để chạy lại script không sinh chấm chồng chấm.
            for (int i = cube.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(cube.transform.GetChild(i).gameObject);

            // Xúc xắc chuẩn: hai mặt đối nhau cộng bằng 7.
            AddPips(cube, m, 1, Vector3.up);
            AddPips(cube, m, 6, Vector3.down);
            AddPips(cube, m, 2, Vector3.forward);
            AddPips(cube, m, 5, Vector3.back);
            AddPips(cube, m, 3, Vector3.right);
            AddPips(cube, m, 4, Vector3.left);

            cube.SetActive(false);
        }

        /// <summary>Vị trí các chấm trên một mặt, theo hệ 2D của mặt đó, đơn vị = nửa cạnh.</summary>
        private static Vector2[] PipLayout(int value)
        {
            const float o = 0.26f;   // lệch ra góc
            switch (value)
            {
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { new Vector2(-o, -o), new Vector2(o, o) };
                case 3: return new[] { new Vector2(-o, -o), Vector2.zero, new Vector2(o, o) };
                case 4: return new[] { new Vector2(-o, -o), new Vector2(-o, o), new Vector2(o, -o), new Vector2(o, o) };
                case 5: return new[] { new Vector2(-o, -o), new Vector2(-o, o), Vector2.zero, new Vector2(o, -o), new Vector2(o, o) };
                default: return new[] { new Vector2(-o, -o), new Vector2(-o, 0f), new Vector2(-o, o),
                                        new Vector2(o, -o),  new Vector2(o, 0f),  new Vector2(o, o) };
            }
        }

        private static void AddPips(GameObject cube, Materials m, int value, Vector3 normal)
        {
            // Hai trục nằm trong mặt phẳng của mặt đó.
            Vector3 u = (Mathf.Abs(normal.y) > 0.5f) ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(normal, u).normalized;
            u = Vector3.Cross(v, normal).normalized;

            var face = new GameObject($"Face_{value}");
            Undo.RegisterCreatedObjectUndo(face, "Tạo mặt xúc xắc");
            face.transform.SetParent(cube.transform, false);

            foreach (var p in PipLayout(value))
            {
                var pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pip.name = "Pip";
                Undo.RegisterCreatedObjectUndo(pip, "Tạo chấm");
                pip.transform.SetParent(face.transform, false);
                // Nhô khỏi mặt một chút cho thấy rõ; bẹp lại theo phương pháp tuyến.
                pip.transform.localPosition = normal * 0.5f + u * p.x + v * p.y;
                pip.transform.localScale = new Vector3(0.17f, 0.17f, 0.17f) - AbsVec(normal) * 0.10f;
                Paint(pip, m.dicePip);
                StripCollider(pip);
            }
        }

        private static Vector3 AbsVec(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));

        // ============================================================
        //  CAMERA
        // ============================================================

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[ArenaBuilder] Không tìm thấy Main Camera — bỏ qua bước đặt camera. " +
                                 "Kiểm tra camera đã gắn tag MainCamera chưa.");
                return;
            }

            float rad = CamPitch * Mathf.Deg2Rad;
            // Camera ngắm vào (0, 0, -CamPush) thay vì tâm sân, nên sân trôi lên
            // và đáy màn hình rộng ra cho hàng nút đấu giá.
            var pos = new Vector3(0f,
                                  CamDist * Mathf.Sin(rad),
                                  -CamPush - CamDist * Mathf.Cos(rad));

            Undo.RecordObject(cam.transform, "Đặt Main Camera");
            Undo.RecordObject(cam, "Đặt Main Camera");
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.Euler(CamPitch, 0f, 0f);
            cam.orthographic = false;
            cam.fieldOfView = CamFov;
            EditorUtility.SetDirty(cam);

            BuildDice(cam, BuildMaterials());

            Debug.Log($"[ArenaBuilder] Main Camera → Position {pos}, Rotation ({CamPitch}, 0, 0), FOV {CamFov}");
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        private class Materials
        {
            public Material floor, ledge, cellBase, cellSocket, diceBody, dicePip, deckEdge, deckTop;
            public Material[] player = new Material[4];
        }

        private static Materials BuildMaterials()
        {
            Directory.CreateDirectory(MatFolder);
            var m = new Materials
            {
                floor      = Mat("Arena_Floor",  new Color(0.463f, 0.635f, 0.400f)),
                ledge      = Mat("Arena_Ledge",  new Color(0.663f, 0.616f, 0.518f)),
                cellBase   = Mat("Arena_CellBase",   new Color(0.216f, 0.188f, 0.145f)),
                cellSocket = Mat("Arena_CellSocket", new Color(0.275f, 0.247f, 0.200f)),
                diceBody   = Mat("Arena_DiceBody",   new Color(0.965f, 0.953f, 0.914f)),
                dicePip    = Mat("Arena_DicePip",    new Color(0.157f, 0.129f, 0.098f)),

                // Cạnh chồng bài là mép giấy — trắng ngà, không phải màu gỗ.
                deckEdge   = Mat("Arena_DeckEdge",   new Color(0.902f, 0.878f, 0.831f)),
                deckTop    = Mat("Arena_DeckTop",    Color.white, LoadTexture("BACK_Normal")),
            };
            for (int i = 0; i < 4; i++)
                m.player[i] = Mat($"Arena_Player{i}", Seats[i].color);
            return m;
        }

        private static Material Mat(string name, Color c) => Mat(name, c, null);

        private static Material Mat(string name, Color c, Texture tex)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            // _BaseColor cho URP, _Color cho Built-in — đặt cả hai cho chắc.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                // Ảnh thẻ là giấy in, không phải kim loại bóng.
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Paint(GameObject g, Material m)
        {
            var r = g.GetComponent<Renderer>();
            if (r == null || m == null) return;
            Undo.RecordObject(r, "Gán material");
            r.sharedMaterial = m;
        }

        /// <summary>Bỏ Collider của các khối trang trí để chúng không chắn raycast bấm vào thẻ bài.</summary>
        private static void StripCollider(GameObject g)
        {
            var c = g.GetComponent<Collider>();
            if (c != null) Undo.DestroyObjectImmediate(c);
        }

        private static GameObject GetOrCreate(GameObject parent, string name)
        {
            Transform t = parent != null
                ? parent.transform.Find(name)
                : GameObject.Find(name)?.transform;

            if (t != null) return t.gameObject;

            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent.transform, false);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            return g;
        }

        private static GameObject GetOrCreatePrimitive(GameObject parent, string name, PrimitiveType type)
        {
            var t = parent.transform.Find(name);
            if (t != null) return t.gameObject;

            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            return g;
        }
    }
}
