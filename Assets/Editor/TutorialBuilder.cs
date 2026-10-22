using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Tutorial;
using static Coinpybara.EditorTools.UIKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng dữ liệu chế độ Hướng dẫn (menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn):
    /// - 10 asset màn trong Assets/Tutorial/Levels — CHỈ tạo màn còn thiếu và điền phần còn trống
    ///   (vd lời giới thiệu), không đè lên chỗ bạn đã chỉnh. Muốn quay về mặc định thì dùng menu
    ///   "Đặt lại ... về mặc định".
    /// - TutorialCatalog, prefab TutorialOverlay, prefab InGameMenu (nút MENU trong ván).
    /// - Hai sprite vẽ bằng code: bàn tay chỉ và khung sáng.
    /// - Gắn TutorialManager vào [GameCore] của scene ván đấu (tự mở scene nếu đang đóng, rồi lưu).
    ///
    /// KHÔNG dựng scene màn hình chính hay màn Loading — mỗi màn có menu riêng (<see cref="MainMenuBuilder"/>,
    /// <see cref="LoadingBuilder"/>). Màn hình chính chỉ trỏ tới catalog, thẻ chọn màn tạo lúc chạy, nên sửa
    /// dữ liệu Hướng dẫn xong không cần dựng lại màn hình chính.
    ///
    /// Chạy lại bao nhiêu lần cũng được — không nhân bản thứ gì.
    /// </summary>
    public static class TutorialBuilder
    {
        private const string Root        = "Assets/Tutorial";
        private const string LevelFolder = Root + "/Levels";
        private const string UIFolder    = Root + "/UI";
        internal const string CatalogPath = Root + "/TutorialCatalog.asset";
        private const string OverlayPath = Root + "/TutorialOverlay.prefab";
        private const string HandPath    = UIFolder + "/HandPointer.png";
        private const string FramePath   = UIFolder + "/HoleFrame.png";

        // ============================================================
        //  MENU
        // ============================================================

        // Thứ tự menu: hai số cách nhau từ 11 trở lên thì Unity chèn vạch ngăn giữa hai mục.
        // Ván đấu 10–11 │ Màn hình 22–23 │ Hướng dẫn 34 │ Công cụ lẻ 100+.
        [MenuItem("Coinpybara/Dựng dữ liệu Hướng dẫn", false, 34)]
        private static void Build()
        {
            // Sắp mở và lưu scene khác → hỏi lưu phần đang sửa dở trước, bấm Huỷ là dừng.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root);
            EnsureFolder(LevelFolder);
            EnsureFolder(UIFolder);

            var hand = EnsureSprite(HandPath, DrawHand, new Vector2(0.42f, 0.98f), Vector4.zero);
            var frame = EnsureSprite(FramePath, DrawFrame, new Vector2(0.5f, 0.5f), new Vector4(22, 22, 22, 22));

            int created = 0, filled = 0;
            foreach (var def in DefaultLevels())
            {
                string path = LevelPath(def.levelIndex);
                var existing = AssetDatabase.LoadAssetAtPath<TutorialLevelData>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(def, path);
                    created++;
                    continue;
                }
                if (FillMissing(existing, def)) filled++;
                Object.DestroyImmediate(def);
            }

            var overlay = BuildOverlayPrefab(hand, frame);
            var inGameMenu = MainMenuBuilder.BuildInGameMenuPrefab(Root);
            var catalog = BuildCatalog(overlay, inGameMenu);
            ValidateDecks(catalog);
            AssetDatabase.SaveAssets();

            bool wired = WireGameplayScene(catalog);

            Debug.Log($"<color=#FFB347>[TutorialBuilder] Xong.</color> Tạo mới {created} màn, điền phần trống cho {filled} màn " +
                      $"(chỗ đã chỉnh thì giữ nguyên), catalog {catalog.levels.Count} màn." +
                      (wired ? " Đã gắn TutorialManager vào [GameCore]." : "") +
                      (FindScenePath(catalog.menuScene) == null ? " Chưa có scene màn hình chính — chạy Coinpybara ▸ Dựng màn hình chính." : ""));
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }

        [MenuItem("Coinpybara/Công cụ lẻ/Đặt lại dữ liệu Hướng dẫn về mặc định", false, 113)]
        private static void ResetLevels()
        {
            if (!EditorUtility.DisplayDialog("Đặt lại dữ liệu Hướng dẫn",
                "Ghi đè cả 10 asset màn trong " + LevelFolder + " bằng nội dung mặc định.\n\n" +
                "Mọi chỉnh sửa trong Inspector của các màn đó sẽ MẤT.", "Ghi đè", "Huỷ")) return;

            EnsureFolder(Root);
            EnsureFolder(LevelFolder);
            foreach (var def in DefaultLevels())
            {
                string path = LevelPath(def.levelIndex);
                var existing = AssetDatabase.LoadAssetAtPath<TutorialLevelData>(path);
                if (existing == null) { AssetDatabase.CreateAsset(def, path); continue; }

                // Chép đè thay vì xoá rồi tạo lại → giữ nguyên GUID, catalog và scene không mất tham chiếu.
                EditorUtility.CopySerialized(def, existing);
                existing.name = Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(def);
            }
            AssetDatabase.SaveAssets();
            Build();
        }

        /// <summary>
        /// Asset tạo từ bản builder cũ thiếu trường mới (lời giới thiệu, số lần thua để mở khoá).
        /// Chỉ điền chỗ còn TRỐNG — chỗ bạn đã viết thì không đụng.
        /// </summary>
        private static bool FillMissing(TutorialLevelData existing, TutorialLevelData def)
        {
            if (!string.IsNullOrWhiteSpace(existing.introText)) return false;
            existing.introText = def.introText;
            if (existing.unlockFeaturesAfterLosses == 0) existing.unlockFeaturesAfterLosses = def.unlockFeaturesAfterLosses;
            EditorUtility.SetDirty(existing);
            return true;
        }

        private static string LevelPath(int index) => $"{LevelFolder}/Level_{index:00}.asset";

        // ============================================================
        //  NỘI DUNG 10 MÀN
        // ============================================================

        private static IEnumerable<TutorialLevelData> DefaultLevels()
        {
            foreach (var l in RawLevels())
            {
                l.introText = IntroFor(l.levelIndex);
                yield return l;
            }
        }

        /// <summary>
        /// Popup mở đầu mỗi màn: giới thiệu sơ bộ màn này dạy gì và cần làm gì để qua màn.
        /// Không nói trước nội dung lá Huyền Bí — đấu giá mù là cái cần tự trải nghiệm.
        /// </summary>
        private static string IntroFor(int index)
        {
            switch (index)
            {
                case 1:
                    return "Chào mừng tới <b>Coinpybara</b>!\n\n" +
                           "<b>Mục tiêu màn này:</b> làm quen với bàn chơi — sân đấu, khay bảo vật, chồng bài, " +
                           "các bảng thông tin và đồng hồ đấu giá.\n\n" +
                           "Cứ bấm <b>Tiếp</b> và làm theo bàn tay chỉ.";
                case 2:
                    return "<b>Mục tiêu màn này:</b> hiểu cách đấu giá.\n\n" +
                           "Bạn sẽ gặp một lá quá đắt — học cách <b>Bỏ cuộc</b>. Sau đó là một lá vừa túi tiền — " +
                           "học cách <b>trả cao hơn</b> {bot} để giành lấy nó.";
                case 3:
                    return "<b>Mục tiêu màn này:</b> hiểu Thẻ Bảo Vật.\n\n" +
                           "Mỗi lá cho bạn vài lượt tung xúc xắc — ra số nào thì nhận bảo vật số đó. " +
                           "Mua 2 lá, tung xúc xắc, và xem chuyện gì xảy ra khi tung <b>trùng</b> số đã có.";
                case 4:
                    return "<b>Thẻ Cơ Hội</b> không cho bảo vật mà có hiệu ứng riêng: gọi vốn, " +
                           "tăng lương, tung xúc xắc lấy xu, Chợ đen, Đầu tư.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>5 lá</b> với {bot}. Mỗi người bắt đầu với 10 xu. " +
                           "Chạm vào lá bài để đọc kỹ hiệu ứng trước khi trả giá.";
                case 5:
                    return "Lần này là những <b>Thẻ Cơ Hội để chơi xấu</b>: bỏ tù đối thủ, đóng băng lương, " +
                           "cướp bảo vật. Ai cũng có sẵn bảo vật số 1 và 2 — để thẻ cướp có cái mà cướp.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>3 lá</b>. Thử giành lấy chúng và dùng lên {bot}.";
                case 6:
                    return "<b>Thẻ Huyền Bí</b> có mặt lưng riêng và nằm <b>úp</b> suốt phiên đấu giá — không ai biết " +
                           "mình đang trả tiền cho cái gì. Giá khởi điểm chỉ 1 xu. Lá chỉ lật lên khi đã có người mua.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>3 lá úp</b> và xem đấu giá mù diễn ra thế nào.";
                case 7:
                    return "Không phải lá Huyền Bí nào cũng là quà! Có lá hại chính người mua, có lá phá cả bàn. " +
                           "Ai cũng có sẵn bảo vật số 1 và 2.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>3 lá úp</b>. Cân nhắc: có đáng trả nhiều cho một lá chưa biết mặt?";
                case 8:
                    return "<b>Thẻ Minigame</b> <b>không đấu giá</b> — rút ra là cả bàn chơi ngay, " +
                           "mỗi người lần lượt tung xúc xắc.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>2 minigame</b>. Chạm vào lá để đọc luật trước khi tới lượt tung.";
                case 9:
                    return "Minigame có thể cho bạn bảo vật — hoặc lấy sạch túi xu. Màn này mở đầu bằng một lá " +
                           "Bảo Vật để tranh nhau, sau đó là 2 minigame nhiều rủi ro.\n\n" +
                           "<b>Mục tiêu:</b> chơi hết <b>3 lá</b>. Nghĩ xem nên tiêu xu vào lá Bảo Vật hay giữ lại.";
                case 10:
                    return "<b>Ván đấu thật:</b> 3 bot, bộ bài 88 lá xáo ngẫu nhiên, đủ luật và bật đồng hồ đấu giá.\n\n" +
                           "<b>Mục tiêu:</b> là người <b>đầu tiên</b> gom đủ 6 bảo vật. Về nhất để tốt nghiệp!";
                default:
                    return string.Empty;
            }
        }

        private static IEnumerable<TutorialLevelData> RawLevels()
        {
            yield return Level01();
            yield return Level02();
            yield return Level03();

            yield return Explore(4, "Thẻ Cơ Hội", "Thẻ Cơ Hội (1)", 150, null, null,
                                 "OPP_08", "OPP_04", "OPP_03", "OPP_05", "OPP_12");
            // Màn 5 và 7 có thẻ cướp/huỷ bảo vật → ai cũng cầm sẵn bảo vật 1 và 2 cho thẻ có tác dụng.
            yield return Explore(5, "Thẻ Cơ Hội", "Thẻ Cơ Hội (2)", 0, "cardback_1", new[] { 1, 2 },
                                 "OPP_01", "OPP_10", "OPP_07");
            yield return Explore(6, "Huyền Bí", "Thẻ Huyền Bí (1)", 150, null, null,
                                 "MYS_08", "MYS_05", "MYS_06");
            yield return Explore(7, "Huyền Bí", "Thẻ Huyền Bí (2)", 0, "capy_new_1", new[] { 1, 2 },
                                 "MYS_01", "MYS_09", "MYS_07");
            yield return Explore(8, "Minigame", "Minigame (1)", 200, null, null,
                                 "MINI_03", "MINI_02");
            yield return Explore(9, "Minigame", "Minigame (2)", 300, null, null,
                                 "ART_02", "MINI_06", "MINI_07");

            yield return Level10();
        }

        private static TutorialLevelData NewLevel(int index, string cluster, string title, TutorialLevelType type)
        {
            var l = ScriptableObject.CreateInstance<TutorialLevelData>();
            l.name = $"Level_{index:00}";
            l.levelIndex = index;
            l.clusterName = cluster;
            l.title = title;
            l.levelType = type;
            l.botCount = 1;
            l.winRelicCount = 6;
            return l;
        }

        private static TutorialLevelData Guided(int index, string title)
        {
            var l = NewLevel(index, "Đấu giá", title, TutorialLevelType.Guided);
            l.skipBotTurns = true;
            l.disableBidTimer = true;
            l.winCondition = TutorialWinCondition.AllStepsDone;
            return l;
        }

        private static TutorialStep Step(string text, TutorialTarget target = TutorialTarget.None,
                                         TutorialWaitFor waitFor = TutorialWaitFor.NextButton,
                                         bool hand = false, int amount = 0, string cardId = null,
                                         TutorialTrigger showAfter = TutorialTrigger.None)
            => new TutorialStep
            {
                text = text, highlightTarget = target, waitFor = waitFor, showHandPointer = hand,
                amount = amount, cardId = cardId, showAfter = showAfter
            };

        private static TutorialLevelData Level01()
        {
            var l = Guided(1, "Giới thiệu các thành phần");
            // Đồng hồ BẬT để còn giới thiệu — màn Guided thì nó hiện nhưng đứng yên.
            l.disableBidTimer = false;
            l.startCoins = 0;
            l.scriptedDeck = new List<string> { "ART_01" };
            l.botScript = new List<BotScriptEntry> { new BotScriptEntry { cardId = "ART_01", action = BotAction.Pass } };
            l.reward = new TutorialReward { quyt = 100 };
            l.steps = new List<TutorialStep>
            {
                Step("Trong Coinpybara, ai gom đủ <b>6 bảo vật</b> trước là thắng. " +
                     "Giờ mình đi một vòng quanh bàn chơi nhé."),
                Step("Đây là <b>sân đấu</b>. Mỗi lượt, một lá bài được rút ra đặt giữa sân để cả bàn đấu giá.",
                     TutorialTarget.Arena),
                Step("Đây là capybara của bạn — <b>{me}</b>. Chạm vào mặt sân là nó chạy tới đó.",
                     TutorialTarget.MyCapybara),
                Step("<b>Khay 6 ô</b> của bạn. Mỗi ô là một bảo vật, đánh số từ 1 đến 6. Lấp đầy cả 6 ô là thắng!",
                     TutorialTarget.MyRelicTray),
                Step("Còn đây là đối thủ của bạn — <b>{bot}</b>.", TutorialTarget.BotCapybara),
                Step("<b>Chồng bài rút</b>. Đầu mỗi lượt, người tới lượt rút lá trên cùng.",
                     TutorialTarget.DrawPile),
                Step("<b>Bảng người chơi</b>: tên và số xu của bạn. Bảng của {bot} nằm ở góc trên.",
                     TutorialTarget.MyPlayerPanel),
                Step("<b>Bảng tin</b> báo ngay chuyện vừa xảy ra: ai đặt giá, ai nhận bảo vật…",
                     TutorialTarget.Announcements),
                Step("<b>Nhật ký ván đấu</b> ghi lại mọi sự kiện. Lỡ bỏ sót gì thì cuộn lên xem lại.",
                     TutorialTarget.ChatLog),
                Step("Đầu mỗi vòng, ngân hàng phát cho mỗi người <b>2 xu</b>. Bạn vừa nhận 2 xu đầu tiên!",
                     TutorialTarget.MyCoins),
                Step("Bạn đi trước. Bấm <b>Tiếp</b> để rút lá bài đầu tiên.", TutorialTarget.DrawPile),
                Step("Tới lượt bạn trả giá thì <b>đồng hồ</b> này đếm ngược 18 giây. Hết giờ mà chưa bấm gì " +
                     "thì bị tính là Bỏ cuộc. Trong màn hướng dẫn, đồng hồ tạm dừng.",
                     TutorialTarget.BidTimer),
                Step("Chữ trên lá bài hơi nhỏ. <b>Chạm vào lá bài</b> để phóng to và đọc kỹ.",
                     TutorialTarget.CurrentCard, TutorialWaitFor.CardZoomOpened, hand: true),
            };
            return l;
        }

        private static TutorialLevelData Level02()
        {
            var l = Guided(2, "Cơ chế đấu giá");
            l.startCoins = 0;
            l.scriptedDeck = new List<string> { "ART_05", "ART_02" };
            l.scriptedDice = new List<int> { 1, 4 };
            l.botScript = new List<BotScriptEntry>
            {
                new BotScriptEntry { cardId = "ART_05", action = BotAction.Pass },
                new BotScriptEntry { cardId = "ART_02", action = BotAction.BidUpTo, upTo = 2 },
            };
            l.cardRoles = new List<CardRoleEntry> { new CardRoleEntry { cardId = "ART_02", role = CardRole.PlayerMustBuy } };
            l.reward = new TutorialReward { quyt = 100 };
            l.steps = new List<TutorialStep>
            {
                Step("Màn này bạn bắt đầu với 0 xu. Đầu vòng 1 được phát 2 xu — giờ bạn có <b>2 xu</b>.",
                     TutorialTarget.MyCoins),
                Step("Bấm <b>Tiếp</b> để rút bài.", TutorialTarget.DrawPile),
                Step("<b>Bảo vật Đi làm</b> — giá sàn 5 xu. Bạn chỉ có 2 xu, không đủ để trả giá.",
                     TutorialTarget.CurrentCard, showAfter: TutorialTrigger.CardDrawn),
                Step("Không đủ xu thì nút Đặt giá biến mất, chỉ còn <b>Bỏ cuộc</b>. Bấm Bỏ cuộc để nhường lượt.",
                     TutorialTarget.PassButton, TutorialWaitFor.Passed, hand: true),
                Step("{bot} cũng chỉ có 2 xu nên sẽ bỏ cuộc theo. Không ai trả giá thì lá bài bị bỏ đi."),
                Step("Sang <b>vòng 2</b> — mỗi người nhận thêm 2 xu. Bạn có <b>4 xu</b>.",
                     TutorialTarget.MyCoins, showAfter: TutorialTrigger.RoundStarted),
                Step("<b>Bảo vật Tiểu học</b> — giá sàn 2 xu. Mua được thì tung xúc xắc 2 lần.",
                     TutorialTarget.CurrentCard, showAfter: TutorialTrigger.CardDrawn),
                Step("{bot} chịu trả tới 2 xu. Trả hơn một chút cho chắc: <b>kéo thanh lên 3</b> rồi bấm <b>Đặt 3 xu</b>.",
                     TutorialTarget.BidControls, TutorialWaitFor.BidPlaced, hand: true, amount: 3),
                Step("Đợi {bot} quyết định…", waitFor: TutorialWaitFor.AuctionWon, cardId: "ART_02"),
                Step("Bạn mua được rồi! Thẻ Bảo Vật cho bạn tung xúc xắc tìm bảo vật. Bấm <b>TUNG XÚC XẮC</b>.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Ra số 1 → nhận <b>bảo vật số 1</b>. Tượng đã hiện trên khay của bạn!",
                     TutorialTarget.MyRelicTray),
                Step("Còn một lượt nữa. Bấm <b>TUNG XÚC XẮC</b>.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Đang cất bảo vật vào khay…", waitFor: TutorialWaitFor.CardResolved, cardId: "ART_02"),
                Step("Ra số 4 → thêm <b>bảo vật số 4</b>. Bạn đã nắm được cách đấu giá!",
                     TutorialTarget.MyRelicTray),
            };
            return l;
        }

        private static TutorialLevelData Level03()
        {
            var l = Guided(3, "Thẻ Bảo Vật và cách nhận bảo vật");
            l.clusterName = "Thẻ Bảo Vật";
            l.startCoins = 4;
            l.scriptedDeck = new List<string> { "ART_02", "ART_01" };
            l.scriptedDice = new List<int> { 2, 5, 2 };
            l.cardRoles = new List<CardRoleEntry>
            {
                new CardRoleEntry { cardId = "ART_02", role = CardRole.PlayerMustBuy },
                new CardRoleEntry { cardId = "ART_01", role = CardRole.PlayerMustBuy },
            };
            l.reward = new TutorialReward { quyt = 0, unlockItemId = "dice_wood" };
            l.steps = new List<TutorialStep>
            {
                Step("<b>Thẻ Bảo Vật</b> có 5 cấp — cấp càng cao càng được tung nhiều lần:\n" +
                     "Mầm non 1 · Tiểu học 2 · Trung học 3 · Đại học 4 · Đi làm 5 lượt.\n" +
                     "Tung ra số nào thì nhận bảo vật số đó."),
                Step("Bạn có sẵn 4 xu, cộng 2 xu đầu vòng là <b>6 xu</b>.", TutorialTarget.MyCoins),
                Step("Bấm <b>Tiếp</b> để rút bài.", TutorialTarget.DrawPile),
                Step("<b>Bảo vật Tiểu học</b>, giá sàn 2 xu. Bấm <b>Đặt 2 xu</b> để mua.",
                     TutorialTarget.BidControls, TutorialWaitFor.BidPlaced, hand: true, amount: 2),
                Step("Đợi {bot} quyết định…", waitFor: TutorialWaitFor.AuctionWon, cardId: "ART_02"),
                Step("Bấm <b>TUNG XÚC XẮC</b> — lượt 1/2.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Số 2 → tượng <b>bảo vật số 2</b> hiện lên khay!", TutorialTarget.MyRelicTray),
                Step("Lượt 2/2. Bấm <b>TUNG XÚC XẮC</b>.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Số 5 → thêm <b>bảo vật số 5</b>. Bạn đã có 2 bảo vật!", TutorialTarget.MyRelicTray),
                Step("<b>Vòng 2</b> — thêm 2 xu.", TutorialTarget.MyCoins, showAfter: TutorialTrigger.RoundStarted),
                Step("<b>Bảo vật Mầm non</b>, giá 1 xu, 1 lượt tung. Bấm <b>Đặt 1 xu</b>.",
                     TutorialTarget.BidControls, TutorialWaitFor.BidPlaced, hand: true, amount: 1),
                Step("Đợi {bot} quyết định…", waitFor: TutorialWaitFor.AuctionWon, cardId: "ART_01"),
                Step("Bấm <b>TUNG XÚC XẮC</b>.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Ra số 2 — nhưng bạn <b>đã có</b> bảo vật số 2 rồi! Tung trùng số đã có thì lượt tung đó " +
                     "mất trắng, không được gì.", TutorialTarget.MyRelicTray),
            };
            return l;
        }

        private static TutorialLevelData Explore(int index, string cluster, string title, int quyt,
                                                 string unlockItem, int[] startRelics, params string[] deck)
        {
            var l = NewLevel(index, cluster, title, TutorialLevelType.Explore);
            l.startCoins = 10;
            l.scriptedDeck = deck.ToList();
            l.startRelics = (startRelics != null) ? startRelics.ToList() : new List<int>();
            l.winCondition = TutorialWinCondition.ScriptedDeckExhausted;
            l.disableBidTimer = false;
            l.reward = new TutorialReward { quyt = quyt, unlockItemId = unlockItem ?? string.Empty };
            return l;
        }

        private static TutorialLevelData Level10()
        {
            var l = NewLevel(10, "Tốt nghiệp", "Tốt nghiệp", TutorialLevelType.Graduation);
            l.botCount = 3;
            l.startCoins = 0;
            l.winCondition = TutorialWinCondition.FinishFirst;
            l.disableBidTimer = false;
            l.reward = new TutorialReward { quyt = 500, unlockItemId = "title_graduate" };
            l.unlocksOnWin = new List<string> { PlayerProfile.FeatureRanking, PlayerProfile.FeatureShop };
            // Thua tới lần thứ 3 thì vẫn mở Xếp hạng + Cửa hàng, để không ai bị kẹt ở ngoài.
            l.unlockFeaturesAfterLosses = 3;
            return l;
        }

        // ============================================================
        //  CATALOG + KIỂM TRA MÃ THẺ
        // ============================================================

        private static TutorialCatalog BuildCatalog(TutorialOverlay overlay, Menu.InGameMenu inGameMenu)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TutorialCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TutorialCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            // Lấy mọi màn trong thư mục, kể cả màn bạn tự thêm, xếp theo levelIndex.
            catalog.levels = AssetDatabase.FindAssets("t:TutorialLevelData", new[] { LevelFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<TutorialLevelData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(l => l != null)
                .OrderBy(l => l.levelIndex)
                .ToList();
            catalog.overlayPrefab = overlay;
            catalog.inGameMenuPrefab = inGameMenu;
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void ValidateDecks(TutorialCatalog catalog)
        {
            var ids = new HashSet<string>(CardDatabase.CreateStandard88Deck().Select(c => c.cardId));
            foreach (var l in catalog.levels)
            {
                foreach (var id in l.scriptedDeck)
                    if (!ids.Contains(id))
                        Debug.LogError($"[TutorialBuilder] Màn {l.levelIndex}: mã thẻ '{id}' không tồn tại.", l);

                foreach (int r in l.startRelics)
                    if (r < 1 || r > 6)
                        Debug.LogError($"[TutorialBuilder] Màn {l.levelIndex}: bảo vật khởi đầu {r} phải nằm trong 1–6.", l);
            }
        }

        /// <summary>Đường dẫn scene theo tên (vd "Gameplay" → Assets/Scenes/Gameplay.unity), hoặc null.</summary>
        internal static string FindScenePath(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            return AssetDatabase.FindAssets("t:Scene " + sceneName)
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
        }

        /// <summary>
        /// Gắn TutorialManager vào [GameCore] của scene ván đấu. Scene đang đóng thì mở kèm,
        /// sửa, lưu rồi đóng lại — không bắt bạn phải mở đúng scene trước khi bấm menu.
        /// </summary>
        private static bool WireGameplayScene(TutorialCatalog catalog)
        {
            string path = FindScenePath(catalog.gameplayScene);
            if (path == null)
            {
                Debug.LogWarning($"[TutorialBuilder] Không tìm thấy scene '{catalog.gameplayScene}' — chưa gắn được TutorialManager.");
                return false;
            }

            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            var core = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "[GameCore]");
            bool ok = core != null;
            if (!ok)
                Debug.LogWarning($"[TutorialBuilder] {path} không có [GameCore] — chưa gắn được TutorialManager.");
            else
            {
                var mgr = core.GetComponent<TutorialManager>();
                if (mgr == null) mgr = core.AddComponent<TutorialManager>();
                var so = new SerializedObject(mgr);
                so.FindProperty("catalog").objectReferenceValue = catalog;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (openedHere) EditorSceneManager.CloseScene(scene, true);
            return ok;
        }

        // ============================================================
        //  PREFAB TutorialOverlay
        // ============================================================

        private static TutorialOverlay BuildOverlayPrefab(Sprite hand, Sprite frame)
        {
            var font = LoadFont("TutorialBuilder");
            var root = MakeCanvasRoot("TutorialOverlay", 500);   // trên mọi UI của ván đấu
            var go = root.gameObject;

            // ---------- Hướng dẫn từng bước ----------
            var coach = Stretch(root, "Coach");
            var dimCol = new Color(0f, 0f, 0f, 0.62f);
            var dimTop    = Piece(coach, "DimTop", dimCol, true);
            var dimBottom = Piece(coach, "DimBottom", dimCol, true);
            var dimLeft   = Piece(coach, "DimLeft", dimCol, true);
            var dimRight  = Piece(coach, "DimRight", dimCol, true);
            var blocker   = Piece(coach, "HoleBlocker", new Color(0, 0, 0, 0), true);
            var holeFrame = Piece(coach, "HoleFrame", ColGold, false);
            holeFrame.sprite = frame;
            holeFrame.type = Image.Type.Sliced;

            var handImg = Img(coach, "Hand", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 120), Color.white);
            handImg.sprite = hand;
            handImg.raycastTarget = false;
            handImg.rectTransform.pivot = new Vector2(0.42f, 0.98f);   // đầu ngón tay

            const float BW = 780f, BH = 270f;
            var bubbleImg = Img(coach, "Bubble", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BW, BH), ColDark);
            var bubble = bubbleImg.rectTransform;
            Img(bubble, "Accent", new Vector2(0f, 0.5f), new Vector2(5, 0), new Vector2(10, BH), ColGold).raycastTarget = false;

            var header = Txt(bubble, "HeaderText", new Vector2(0.5f, 1f), new Vector2(10, -26), new Vector2(BW - 60, 30),
                             20, FontStyles.Bold, ColGold, TextAlignmentOptions.Left, font);
            var body = Txt(bubble, "BodyText", new Vector2(0.5f, 1f), new Vector2(10, -112), new Vector2(BW - 60, 130),
                           28, FontStyles.Normal, ColInk, TextAlignmentOptions.TopLeft, font);
            body.enableAutoSizing = true;
            body.fontSizeMin = 18;
            body.fontSizeMax = 28;
            var hint = Txt(bubble, "HintText", new Vector2(0f, 0f), new Vector2(30, 40), new Vector2(BW - 290, 44),
                           22, FontStyles.Bold, ColHint, TextAlignmentOptions.Left, font, new Vector2(0f, 0.5f));
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 16;
            hint.fontSizeMax = 22;
            var next = Btn(bubble, "NextButton", "TIẾP", ColGold, ColBtnInk, font, out _);
            var nrt = (RectTransform)next.transform;
            nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(1f, 0f);
            nrt.anchoredPosition = new Vector2(-22, 18);
            nrt.sizeDelta = new Vector2(200, 60);

            // ---------- Popup (giới thiệu mục tiêu màn, "Khám phá hoàn tất!") ----------
            var popup = Stretch(root, "Popup");
            FullDim(popup, new Color(0, 0, 0, 0.7f));
            var pBox = Img(popup, "PopupBox", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 520), ColDark).rectTransform;
            Img(pBox, "Accent", new Vector2(0.5f, 1f), new Vector2(0, -5), new Vector2(920, 10), ColGold).raycastTarget = false;
            var pTitle = Txt(pBox, "PopupTitle", new Vector2(0.5f, 1f), new Vector2(0, -64), new Vector2(860, 64),
                             42, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            pTitle.enableAutoSizing = true;
            pTitle.fontSizeMin = 26;
            pTitle.fontSizeMax = 42;
            var pBody = Txt(pBox, "PopupBody", new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(840, 290),
                            28, FontStyles.Normal, ColInk, TextAlignmentOptions.Left, font);
            pBody.enableAutoSizing = true;
            pBody.fontSizeMin = 20;
            pBody.fontSizeMax = 28;
            pBody.lineSpacing = 6f;
            var pBtn = Btn(pBox, "PopupButton", "TIẾP TỤC", ColGold, ColBtnInk, font, out var pBtnLabel);
            var prt = (RectTransform)pBtn.transform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0, 32);
            prt.sizeDelta = new Vector2(300, 72);

            // ---------- Bảng kết quả ----------
            var result = Stretch(root, "Result");
            FullDim(result, new Color(0, 0, 0, 0.82f));
            var rBox = Img(result, "ResultBox", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 540), ColDark).rectTransform;
            var rTitle = Txt(rBox, "ResultTitle", new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(800, 90),
                             64, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            var rSub = Txt(rBox, "ResultSubtitle", new Vector2(0.5f, 1f), new Vector2(0, -168), new Vector2(780, 80),
                           28, FontStyles.Normal, ColInk, TextAlignmentOptions.Center, font);
            var rReward = Txt(rBox, "ResultReward", new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(760, 110),
                              36, FontStyles.Bold, ColGold, TextAlignmentOptions.Center, font);
            rReward.enableAutoSizing = true;
            rReward.fontSizeMin = 22;
            rReward.fontSizeMax = 36;
            var rPrimary = Btn(rBox, "PrimaryButton", "MÀN TIẾP", ColGold, ColBtnInk, font, out var rPrimaryLabel);
            var rSecondary = Btn(rBox, "SecondaryButton", "VỀ DANH SÁCH", new Color(0.42f, 0.40f, 0.36f), ColInk,
                                 font, out var rSecondaryLabel);
            var r1 = (RectTransform)rPrimary.transform;
            var r2 = (RectTransform)rSecondary.transform;
            r1.anchorMin = r1.anchorMax = r1.pivot = new Vector2(0.5f, 0f);
            r2.anchorMin = r2.anchorMax = r2.pivot = new Vector2(0.5f, 0f);
            r1.anchoredPosition = new Vector2(170, 44);
            r2.anchoredPosition = new Vector2(-170, 44);
            r1.sizeDelta = r2.sizeDelta = new Vector2(300, 76);

            // ---------- Nối tham chiếu ----------
            var view = go.AddComponent<TutorialOverlay>();
            var so = new SerializedObject(view);
            so.FindProperty("canvasRect").objectReferenceValue = root;
            so.FindProperty("coachRoot").objectReferenceValue = coach.gameObject;
            so.FindProperty("dimTop").objectReferenceValue = dimTop.rectTransform;
            so.FindProperty("dimBottom").objectReferenceValue = dimBottom.rectTransform;
            so.FindProperty("dimLeft").objectReferenceValue = dimLeft.rectTransform;
            so.FindProperty("dimRight").objectReferenceValue = dimRight.rectTransform;
            so.FindProperty("holeBlocker").objectReferenceValue = blocker;
            so.FindProperty("holeFrame").objectReferenceValue = holeFrame;
            so.FindProperty("hand").objectReferenceValue = handImg.rectTransform;
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("headerText").objectReferenceValue = header;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("popupRoot").objectReferenceValue = popup.gameObject;
            so.FindProperty("popupBox").objectReferenceValue = pBox;
            so.FindProperty("popupTitle").objectReferenceValue = pTitle;
            so.FindProperty("popupBody").objectReferenceValue = pBody;
            so.FindProperty("popupButton").objectReferenceValue = pBtn;
            so.FindProperty("popupButtonLabel").objectReferenceValue = pBtnLabel;
            so.FindProperty("resultRoot").objectReferenceValue = result.gameObject;
            so.FindProperty("resultBox").objectReferenceValue = rBox;
            so.FindProperty("resultTitle").objectReferenceValue = rTitle;
            so.FindProperty("resultSubtitle").objectReferenceValue = rSub;
            so.FindProperty("resultReward").objectReferenceValue = rReward;
            so.FindProperty("resultPrimary").objectReferenceValue = rPrimary;
            so.FindProperty("resultPrimaryLabel").objectReferenceValue = rPrimaryLabel;
            so.FindProperty("resultSecondary").objectReferenceValue = rSecondary;
            so.FindProperty("resultSecondaryLabel").objectReferenceValue = rSecondaryLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            hint.text = string.Empty;
            coach.gameObject.SetActive(false);
            popup.gameObject.SetActive(false);
            result.gameObject.SetActive(false);

            // Ghi đè lên prefab cũ (nếu có) → giữ GUID, catalog không mất tham chiếu.
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, OverlayPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TutorialOverlay>();
        }

        // ============================================================
        //  SPRITE VẼ BẰNG CODE
        // ============================================================

        private delegate float Sdf(float x, float y);

        private static Sprite EnsureSprite(string path, System.Func<Texture2D> draw, Vector2 pivot, Vector4 border)
        {
            if (!File.Exists(path))
            {
                var tex = draw();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                var st = new TextureImporterSettings();
                ti.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = pivot;
                st.spriteBorder = border;
                ti.SetTextureSettings(st);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Bàn tay trắng viền nâu, ngón trỏ chỉ LÊN. Ghép từ vài hình tròn/viên thuốc.</summary>
        private static Texture2D DrawHand()
        {
            const int W = 128, H = 160;
            Sdf shape = (x, y) => Mathf.Min(
                Mathf.Min(Capsule(x, y, 54, 100, 54, 144, 13f),          // ngón trỏ
                          RoundBox(x, y, 66, 58, 34, 40, 16f)),          // lòng bàn tay
                Mathf.Min(Mathf.Min(Circle(x, y, 79, 96, 12f), Circle(x, y, 96, 90, 11f)),   // đốt ngón gập
                          Capsule(x, y, 34, 70, 18, 92, 10f)));          // ngón cái
            return Paint(W, H, shape, 5f, Color.white, new Color(0.24f, 0.16f, 0.08f));
        }

        /// <summary>Khung bo góc để 9-slice quanh ô sáng.</summary>
        private static Texture2D DrawFrame()
        {
            const int S = 64;
            Sdf ring = (x, y) => Mathf.Abs(RoundBox(x, y, 32, 32, 27, 27, 14f)) - 3f;
            return Paint(S, S, ring, 0f, Color.white, Color.white);
        }

        private static Texture2D Paint(int w, int h, Sdf sdf, float outline, Color fill, Color edge)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float alpha = Mathf.Clamp01(0.5f - d);                 // khử răng cưa mép ngoài
                    float inner = Mathf.Clamp01(0.5f - (d + outline));    // phần ruột, trừ viền
                    Color c = Color.Lerp(edge, fill, inner);
                    c.a = alpha;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static float Circle(float x, float y, float cx, float cy, float r)
            => new Vector2(x - cx, y - cy).magnitude - r;

        private static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            var p = new Vector2(x - ax, y - ay);
            var ba = new Vector2(bx - ax, by - ay);
            float t = Mathf.Clamp01(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba));
            return (p - ba * t).magnitude - r;
        }

        private static float RoundBox(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            var q = new Vector2(Mathf.Abs(x - cx) - (hx - r), Mathf.Abs(y - cy) - (hy - r));
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

    }
}
