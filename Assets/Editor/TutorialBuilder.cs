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
            // Prefab nút cài đặt trong ván lồng pop-up Cài đặt dùng chung (HANDOFF Cài đặt mục 8).
            if (SettingsPopupBuilder.LoadPrefab() == null)
            {
                Debug.LogError($"[TutorialBuilder] Chưa có {SettingsPopupBuilder.PrefabPath} — chạy Coinpybara ▸ Dựng pop-up Cài đặt trước.");
                return;
            }

            EnsureFolder(Root);
            EnsureFolder(LevelFolder);
            EnsureFolder(UIFolder);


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

            var overlay = BuildOverlayPrefab();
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
                           "Bạn sẽ gặp một lá quá đắt — học cách <b>Bỏ cuộc</b>. Sau đó {bot} rút một lá vừa túi tiền — " +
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
                    return "<b>Ván đấu thật:</b> 3 máy, bộ bài 88 lá xáo ngẫu nhiên, đủ luật và bật đồng hồ đấu giá.\n\n" +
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
            // Bot rút bài như ván thật (user chốt 29/11/2026) — bộ bài kịch bản có sẵn lá cho lượt bot.
            l.skipBotTurns = false;
            l.disableBidTimer = true;
            l.winCondition = TutorialWinCondition.AllStepsDone;
            return l;
        }

        private static TutorialStep Step(string text, TutorialTarget target = TutorialTarget.None,
                                         TutorialWaitFor waitFor = TutorialWaitFor.NextButton,
                                         bool hand = false, int amount = 0, string cardId = null,
                                         TutorialTrigger showAfter = TutorialTrigger.None,
                                         string announcement = null, bool bubbleAtBottom = false)
            => new TutorialStep
            {
                text = text, highlightTarget = target, waitFor = waitFor, showHandPointer = hand,
                amount = amount, cardId = cardId, showAfter = showAfter, announcement = announcement,
                bubbleAtBottom = bubbleAtBottom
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
                Step("Đây là capybara của bạn. Chạm vào mặt sân là nó chạy tới đó.",
                     TutorialTarget.MyCapybara),
                Step("<b>Khay 6 ô</b> của bạn. Mỗi ô là một bảo vật, đánh số từ 1 đến 6. Lấp đầy cả 6 ô là thắng!",
                     TutorialTarget.MyRelicTray),
                Step("Còn đây là đối thủ của bạn — <b>{bot}</b>.", TutorialTarget.BotCapybara),
                Step("<b>Chồng bài rút</b>. Đầu mỗi lượt, người tới lượt rút lá trên cùng.",
                     TutorialTarget.DrawPile),
                Step("<b>Bảng người chơi</b>: tên và số xu của bạn. Bảng của {bot} nằm ở góc trên.",
                     TutorialTarget.MyPlayerPanel),
                // Màn này chưa có tin nào lúc khoanh → đẩy một dòng mẫu. Màn 2 khoanh lại khi có tin thật.
                Step("<b>Bảng tin</b> báo ngay chuyện vừa xảy ra: ai đặt giá, ai nhận bảo vật…",
                     TutorialTarget.Announcements,
                     announcement: "Chào mừng đến với Coinpybara! Đây là Bảng tin đấu giá nha!"),
                Step("<b>Nhật ký ván đấu</b> ghi lại mọi sự kiện. Lỡ bỏ sót gì thì cuộn lên xem lại.",
                     TutorialTarget.ChatLog),
                Step("Đầu mỗi vòng, ngân hàng phát cho mỗi người <b>2 xu</b>. Bạn vừa nhận 2 xu đầu tiên!",
                     TutorialTarget.MyCoins),
                Step("Bạn đi trước. Bấm <b>Tiếp</b> để rút lá bài đầu tiên.", TutorialTarget.DrawPile),
                Step("Tới lượt bạn trả giá thì <b>đồng hồ</b> này đếm ngược 18 giây. Hết giờ mà chưa bấm gì " +
                     "thì bị tính là Bỏ cuộc. Trong màn hướng dẫn, đồng hồ tạm dừng.",
                     TutorialTarget.BidTimer, showAfter: TutorialTrigger.AuctionOpened),
                Step("Chữ trên lá bài hơi nhỏ. <b>Chạm vào lá bài</b> để phóng to và đọc kỹ.",
                     TutorialTarget.CurrentCard, TutorialWaitFor.CardZoomOpened, hand: true),
            };
            return l;
        }

        private static TutorialLevelData Level02()
        {
            var l = Guided(2, "Cơ chế đấu giá");
            l.startCoins = 0;
            // Chỉ một vòng (user chốt 29/11/2026): bạn rút Đi làm (quá đắt, cả hai bỏ) → bot rút Mầm non
            // (bot đặt 1, bạn trả 2 giành lấy, tung ra 3) → xong màn.
            l.scriptedDeck = new List<string> { "ART_05", "ART_01" };
            l.scriptedDice = new List<int> { 3 };
            l.botScript = new List<BotScriptEntry>
            {
                new BotScriptEntry { cardId = "ART_05", action = BotAction.Pass },
                // Lá của bot: bot đặt 1 xu trước; bạn trả 2 thì bot (cũng chỉ còn 2 xu, chịu tới 1) bỏ.
                new BotScriptEntry { cardId = "ART_01", action = BotAction.BidUpTo, upTo = 1 },
            };
            l.cardRoles = new List<CardRoleEntry>
            {
                new CardRoleEntry { cardId = "ART_01", role = CardRole.PlayerMustBuy },
            };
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
                // Khoanh ô xu của bot cho thấy bot cũng chỉ có 2 xu (user góp ý 29/11/2026).
                Step("{bot} cũng chỉ có 2 xu nên sẽ bỏ cuộc theo. Không ai trả giá thì lá bài bị bỏ đi.",
                     TutorialTarget.BotCoins),
                Step("Giờ tới lượt <b>{bot}</b> rút bài: <b>Bảo vật Mầm non</b>, giá sàn 1 xu. " +
                     "Lá đối thủ rút ra thì bạn vẫn được tham gia đấu giá!",
                     TutorialTarget.CurrentCard, showAfter: TutorialTrigger.CardDrawn),
                Step("{bot} đặt 1 xu. Trả cao hơn để giành lấy lá này: bấm <b>Đặt 2 xu</b>.",
                     TutorialTarget.BidControls, TutorialWaitFor.BidPlaced, hand: true, amount: 2),
                // Khoanh lại Bảng tin lúc vừa hiện tin thật "[ĐẤU GIÁ] … nâng giá lên 2 xu!".
                Step("<b>Bảng tin</b> báo ngay chuyện vừa xảy ra: ai đặt giá, ai nhận bảo vật…",
                     TutorialTarget.Announcements),
                Step("Đợi {bot} quyết định…", waitFor: TutorialWaitFor.AuctionWon, cardId: "ART_01"),
                Step("Bạn mua được rồi! Thẻ Bảo Vật cho bạn tung xúc xắc tìm bảo vật. Bấm <b>TUNG XÚC XẮC</b>.",
                     TutorialTarget.RollButton, TutorialWaitFor.DiceRolled, hand: true, amount: 1),
                Step("Đang cất bảo vật vào khay…", waitFor: TutorialWaitFor.CardResolved, cardId: "ART_01"),
                Step("Ra số 3 → nhận <b>bảo vật số 3</b>. Tượng đã hiện trên khay của bạn — " +
                     "bạn đã nắm được cách đấu giá!", TutorialTarget.MyRelicTray),
            };
            return l;
        }

        private static TutorialLevelData Level03()
        {
            var l = Guided(3, "Thẻ Bảo Vật và cách nhận bảo vật");
            l.clusterName = "Thẻ Bảo Vật";
            // Mỗi bên 0 xu sẵn (user chốt 29/11/2026). Vòng 1: bạn mua Tiểu học (2 xu, tung 2 · 5) → bot rút
            // Tiểu học, bạn hết xu nên bỏ, bot mua 2 xu và tung 3 · 6. Vòng 2: bạn mua Mầm non, tung trùng số 2.
            l.startCoins = 0;
            l.scriptedDeck = new List<string> { "ART_02", "ART_02", "ART_01" };
            l.scriptedDice = new List<int> { 2, 5, 3, 6, 2 };
            // Tiểu học: lá của bạn thì bạn đặt 2 trước, mức tiếp 3 vượt mức bot chịu → bot bỏ; lá của bot thì bot
            // đặt 2 trước và mua. Không gắn vai "bạn phải mua" cho Tiểu học — lá của bot bạn phải Bỏ cuộc được.
            l.botScript = new List<BotScriptEntry>
            {
                new BotScriptEntry { cardId = "ART_02", action = BotAction.BidUpTo, upTo = 2 },
            };
            l.cardRoles = new List<CardRoleEntry>
            {
                new CardRoleEntry { cardId = "ART_01", role = CardRole.PlayerMustBuy },
            };
            l.reward = new TutorialReward { quyt = 0, unlockItemId = "dice_wood" };
            // Thắng màn 3 thì mở Cửa hàng (user chốt 04/12/2026; máy chủ: tutorialLevels.json cùng giá trị).
            l.unlocksOnWin = new List<string> { PlayerProfile.FeatureShop };
            l.steps = new List<TutorialStep>
            {
                Step("<b>Thẻ Bảo Vật</b> có 5 cấp — cấp càng cao càng được tung nhiều lần:\n" +
                     "Mầm non 1 · Tiểu học 2 · Trung học 3 · Đại học 4 · Đi làm 5 lượt.\n" +
                     "Tung ra số nào thì nhận bảo vật số đó."),
                Step("Mỗi bên bắt đầu với 0 xu. Đầu vòng được phát 2 xu — bạn có <b>2 xu</b>.", TutorialTarget.MyCoins),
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
                Step("Giờ tới lượt <b>{bot}</b> rút bài — cũng là một lá <b>Bảo vật Tiểu học</b>.",
                     TutorialTarget.CurrentCard, showAfter: TutorialTrigger.CardDrawn),
                Step("Bạn vừa tiêu hết xu nên chỉ còn nút <b>Bỏ cuộc</b>. Bấm Bỏ cuộc.",
                     TutorialTarget.PassButton, TutorialWaitFor.Passed, hand: true),
                // Không khoanh gì: để nguyên sân sáng cho người chơi xem bot tung xúc xắc. Bong bóng nằm dưới — nằm trên
                // thì che khay bảo vật của bot và cảnh ném (user góp ý 29/11/2026).
                Step("{bot} mua được với giá 2 xu và cũng đi săn bảo vật — xem {bot} tung xúc xắc…",
                     waitFor: TutorialWaitFor.CardResolved, cardId: "ART_02", bubbleAtBottom: true),
                Step("{bot} ra số 3 và 6 → có 2 bảo vật. Đối thủ cũng đang săn bảo vật như bạn!",
                     TutorialTarget.BotRelicTray),
                Step("<b>Vòng 2</b> — mỗi người thêm 2 xu. Bạn có <b>2 xu</b>.", TutorialTarget.MyCoins,
                     showAfter: TutorialTrigger.RoundStarted),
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
            var ids = new HashSet<string>(Coinpybara.Rules.CardCatalog.All.Select(c => c.id));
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
            // Chỉ tìm trong Assets/Scenes: Facebook SDK có scene mẫu trùng tên "MainMenu" (Assets/FacebookSDK/Examples),
            // tìm cả project thì vớ nhầm scene đó (27/11/2026).
            return AssetDatabase.FindAssets("t:Scene " + sceneName, new[] { "Assets/Scenes" })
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

        // Bố cục dọc của bong bóng lời thoại (px thiết kế, tính từ mép trên / mép dưới bong bóng).
        // Số cũ của bản cao cố định 270: lời thoại y 50…180, nút TIẾP y 192…256.
        private const float BubbleBodyTop = 50f;        // mép trên lời thoại (dưới dòng tiêu đề)
        private const float BubbleRowGap = 12f;         // lời thoại → hàng nút
        private const float BubbleRowBand = 78f;        // hàng nút tính từ đáy: nút 64 + lề đáy 14
        private const float BubbleTextBottomPad = 24f;  // không có hàng nút: lời thoại → đáy

        /// <summary>Neo góc dưới-trái của bong bóng, cách mép trái x, cách đáy bottom.</summary>
        private static void PinToBottom(RectTransform rt, float x, float bottom)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, bottom);
        }

        private static TutorialOverlay BuildOverlayPrefab()
        {
            // 640: trên mọi UI của ván đấu và trên nút cài đặt (InGameMenu 600) — nền tối + bong bóng phủ lên bánh răng
            // (user chốt 29/11/2026). Popup / kết quả lồng Canvas 650 (AboveSettings).
            var root = MakeCanvasRoot("TutorialOverlay", 640);
            var go = root.gameObject;
            var navy = GameplaySkin.NavyOutline;

            // ---------- Hướng dẫn từng bước: nền tối khoét sáng bo góc + khung nhấp nháy ----------
            var coach = Stretch(root, "Coach");
            var frameSkin = FigmaSkin.Bake("TutorialHoleFrame", 140f, 112f, FigmaSkin.Slice.Full,
                FigmaSkin.RR(0, 0, 140, 112, 32, null, FigmaSkin.Solid("#FFD45E"), 5, FigmaSkin.Align.Inside,
                             FigmaSkin.Drop("#FFD45E", 0.95f, 0, 0, 16, 1)));
            var mask = CanvasBuilder.BuildHoleMask(coach, FigmaSkin.Hex("#0A1430", 0.74f), 26f, frameSkin);
            var blocker = Piece(coach, "HoleBlocker", new Color(0, 0, 0, 0), true);

            // Bong bóng rộng 780 (Figma Tutorial_Step, bản gốc cao 270): nền trắng → xanh nhạt, viền xanh, mascot
            // ngồi góc trên phải. Chiều cao do TutorialOverlay tính lúc chạy theo nội dung (user yêu cầu 25/11/2026):
            // tiêu đề + lời thoại + hàng nút TIẾP / ô nhắc (nếu có). Nền 9 mảnh đủ 4 phía để giãn dọc không méo góc.
            var bubble = GameplaySkin.Box(coach, "Bubble", 0, 0, 780, 270);
            bubble.anchorMin = bubble.anchorMax = bubble.pivot = new Vector2(0.5f, 0.5f);
            FigmaSkin.Place(bubble, FigmaSkin.Bake("TutorialBubble", 92f, 270f, FigmaSkin.Slice.Full,
                FigmaSkin.RR(0, 0, 92, 270, 30, FigmaSkin.V("#FFFFFF", "#DFF1FF"), FigmaSkin.Solid("#4DB2F5"), 6,
                             FigmaSkin.Align.Inside, FigmaSkin.Drop("#0A142E", 0.5f, 0, 10, 30))), "Bg", raycast: true);
            var mascot = GameplaySkin.IconImage(bubble, "Mascot", 646, -92, 136, 136, GameplaySkin.Icon("Mascot.png", 512));
            var header = GameplaySkin.FText(bubble, "HeaderText", 40, 10, 600, 38, 25f, true, FigmaSkin.Hex("#1E78D6"),
                                            TextAlignmentOptions.MidlineLeft, null);
            // Cỡ chữ cố định (bỏ tự co 20–32): khung cao theo số dòng, mọi bước cùng một cỡ chữ.
            var body = GameplaySkin.FText(bubble, "BodyText", 40, BubbleBodyTop, 700, 130, 32f, false, FigmaSkin.Hex("#1E3A5F"),
                                          TextAlignmentOptions.TopLeft, null);

            // Ô nhắc khi làm sai: nền hồng, viền cam, icon cảnh báo, chữ đỏ (Figma "Lời nhắc khi làm sai").
            var hintBox = GameplaySkin.Framed(bubble, "Hint", 30, 196, 720, 56,
                GameplaySkin.FlatBox("TutorialHint", 18, "#FFE7DF", 1f, "#FF8A65", 1f, 3f));
            GameplaySkin.IconImage(hintBox, "Icon", 10, 8, 40, 40, GameplaySkin.Icon("Icon_Warning.png", 128));
            var hint = GameplaySkin.FText(hintBox, "HintText", 56, 0, 656, 56, 27f, false, FigmaSkin.Hex("#C2361A"),
                                          TextAlignmentOptions.MidlineLeft, null);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 18;
            hint.fontSizeMax = 27;

            var next = GameplaySkin.MakeButton(bubble, "NextButton", 558, 192, 200, 64, GameplaySkin.Kind.Orange, "TIẾP", 32f, out _);

            // Hàng dưới (nút TIẾP, ô nhắc) neo đáy bong bóng, để khung đổi chiều cao thì vẫn nằm sát đáy.
            // Cùng khoảng cách tới đáy như bản 270 gốc: nút 14, ô nhắc 18 (cao 56, thấp hơn nút 8 px).
            PinToBottom(next.transform as RectTransform, 558f, BubbleRowBand - 64f);
            PinToBottom(hintBox, 30f, BubbleRowBand - 64f + 4f);

            // ---------- Popup (giới thiệu mục tiêu màn, "Khám phá hoàn tất!") — Canvas 650, phủ cả nút cài đặt ----------
            var popup = Stretch(root, "Popup");
            AboveSettings(popup.gameObject);
            GameplaySkin.Dim(popup, "Dim", GameplaySkin.DimColor);
            var pf = Frame1080(popup);
            var pBox = GameplaySkin.Framed(pf, "PopupBox", 500, 280, 920, 520, GameplaySkin.PopupBox("Popup520", 520));
            GameplaySkin.IconImage(pBox, "Mascot", 800, -130, 200, 200, GameplaySkin.Icon("Mascot.png", 512));
            // Chừa góc phải cho mascot (x 800…1000, y −130…70), canh giữa hộp nên lề trái cũng 120:
            // tên màn dài (màn 3) từng chạy tới mép, mascot đè chữ cuối (chụp màn hình 17/11).
            var pTitle = GameplaySkin.FText(pBox, "PopupTitle", 120, 26, 680, 76, 48f, true, GameplaySkin.Gold,
                                            TextAlignmentOptions.Center, navy);
            pTitle.enableAutoSizing = true;
            pTitle.fontSizeMin = 24;
            pTitle.fontSizeMax = 48;
            var pBody = GameplaySkin.FText(pBox, "PopupBody", 40, 101, 840, 290, 34f, false, Color.white,
                                           TextAlignmentOptions.Center, null);
            pBody.enableAutoSizing = true;
            pBody.fontSizeMin = 22;
            pBody.fontSizeMax = 34;
            var pBtn = GameplaySkin.MakeButton(pBox, "PopupButton", 310, 410, 300, 78, GameplaySkin.Kind.Orange, "TIẾP TỤC", 36f, out var pBtnLabel);

            // ---------- Bảng kết quả (Tutorial_Result_Win / _Lose) — Canvas 650 ----------
            var result = Stretch(root, "Result");
            AboveSettings(result.gameObject);
            GameplaySkin.Dim(result, "Dim", GameplaySkin.DimColor);
            var rf = Frame1080(result);
            var winDeco = GameplaySkin.Box(rf, "WinDeco", 0, 0, 1920, 1080);
            GameplaySkin.IconImage(winDeco, "Medal", 865, 92, 190, 190, GameplaySkin.Icon("Medal.png", 512));   // Figma: dưới hộp, chỉ lộ phần trên
            var loseDeco = GameplaySkin.Box(rf, "LoseDeco", 0, 0, 1920, 1080);
            GameplaySkin.IconImage(loseDeco, "Mascot", 860, 100, 200, 200, GameplaySkin.Icon("Mascot.png", 512));

            var rBox = GameplaySkin.Framed(rf, "ResultBox", 530, 270, 860, 540, GameplaySkin.PopupBox("Popup540", 540));
            var rTitle = GameplaySkin.FText(rBox, "ResultTitle", 30, 30, 800, 96, 72f, true, GameplaySkin.Gold, TextAlignmentOptions.Center, navy);
            var rSub = GameplaySkin.FText(rBox, "ResultSubtitle", 40, 122, 780, 92, 32f, false, Color.white, TextAlignmentOptions.Center, null);

            var rReward = GameplaySkin.Framed(rBox, "RewardBox", 50, 220, 760, 130,
                GameplaySkin.FlatBox("TutorialReward", 26, "#14203E", 0.65f, "#8FD3FF", 0.6f, 2f));
            var quytRow = GameplaySkin.Box(rReward, "QuytRow", 0, 0, 760, 92);
            // Icon + chữ được TutorialOverlay.ShowResult dời vào giữa hàng theo bề rộng chữ thật; số ở đây là vị trí gốc.
            var quytIcon = GameplaySkin.IconImage(quytRow, "Icon", 218, 8, 76, 76, GameplaySkin.Icon("Icon_Quyt.png", 256));
            var quytText = GameplaySkin.FText(quytRow, "QuytText", 298, 4, 400, 84, 50f, true, GameplaySkin.Gold, TextAlignmentOptions.MidlineLeft, navy);
            var unlock = GameplaySkin.FText(rReward, "UnlockText", 20, 78, 720, 46, 28f, false, Color.white, TextAlignmentOptions.Center, null);
            unlock.enableAutoSizing = true;
            unlock.fontSizeMin = 18;
            unlock.fontSizeMax = 28;
            var note = GameplaySkin.FText(rReward, "NoteText", 20, 20, 720, 90, 40f, true, Color.white, TextAlignmentOptions.Center, navy);
            note.enableAutoSizing = true;
            note.fontSizeMin = 22;
            note.fontSizeMax = 40;

            var rSecondary = GameplaySkin.MakeButton(rBox, "SecondaryButton", 110, 418, 300, 78, GameplaySkin.Kind.Blue, "VỀ DANH SÁCH", 30f, out var rSecondaryLabel);
            var rPrimary = GameplaySkin.MakeButton(rBox, "PrimaryButton", 450, 418, 300, 78, GameplaySkin.Kind.Orange, "MÀN TIẾP", 32f, out var rPrimaryLabel);

            // ---------- Nối tham chiếu ----------
            var view = go.AddComponent<TutorialOverlay>();
            var so = new SerializedObject(view);
            so.FindProperty("canvasRect").objectReferenceValue = root;
            so.FindProperty("coachRoot").objectReferenceValue = coach.gameObject;
            so.FindProperty("mask").objectReferenceValue = mask;
            so.FindProperty("holeBlocker").objectReferenceValue = blocker;
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("mascot").objectReferenceValue = mascot.rectTransform;
            so.FindProperty("bodyTop").floatValue = BubbleBodyTop;
            so.FindProperty("rowGap").floatValue = BubbleRowGap;
            so.FindProperty("rowBand").floatValue = BubbleRowBand;
            so.FindProperty("textBottomPad").floatValue = BubbleTextBottomPad;
            so.FindProperty("headerText").objectReferenceValue = header;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("hintRoot").objectReferenceValue = hintBox.gameObject;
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
            so.FindProperty("resultWinDeco").objectReferenceValue = winDeco.gameObject;
            so.FindProperty("resultLoseDeco").objectReferenceValue = loseDeco.gameObject;
            so.FindProperty("resultRewardBox").objectReferenceValue = rReward.gameObject;
            so.FindProperty("resultQuytRow").objectReferenceValue = quytRow.gameObject;
            so.FindProperty("resultQuytText").objectReferenceValue = quytText;
            so.FindProperty("resultQuytIcon").objectReferenceValue = quytIcon.rectTransform;
            so.FindProperty("resultUnlockText").objectReferenceValue = unlock;
            so.FindProperty("resultNote").objectReferenceValue = note;
            so.FindProperty("resultPrimary").objectReferenceValue = rPrimary;
            so.FindProperty("resultPrimaryLabel").objectReferenceValue = rPrimaryLabel;
            so.FindProperty("resultSecondary").objectReferenceValue = rSecondary;
            so.FindProperty("resultSecondaryLabel").objectReferenceValue = rSecondaryLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            hint.text = string.Empty;
            hintBox.gameObject.SetActive(false);
            coach.gameObject.SetActive(false);
            popup.gameObject.SetActive(false);
            result.gameObject.SetActive(false);

            // Ghi đè lên prefab cũ (nếu có) → giữ GUID, catalog không mất tham chiếu.
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, OverlayPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TutorialOverlay>();
        }

        /// <summary>Canvas riêng sort 650 — trên nút cài đặt (InGameMenu, 600): ở popup / kết quả nút nằm dưới lớp phủ.</summary>
        private static void AboveSettings(GameObject g)
        {
            var c = g.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 650;
            g.AddComponent<GraphicRaycaster>();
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
