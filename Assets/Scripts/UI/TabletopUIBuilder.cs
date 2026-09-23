using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Tự động dựng toàn bộ Canvas Tabletop UI trực tiếp bằng code nếu chưa có sẵn UI Prefab trong Scene.
    /// Sử dụng Dynamic Font Atlas để hỗ trợ 100% tiếng Việt chuẩn không bị lỗi font hay warning log.
    /// </summary>
    public class TabletopUIBuilder : MonoBehaviour
    {
        private static TMP_FontAsset s_dynamicVietnameseFont;

        public static TMP_FontAsset GetVietnameseFont()
        {
            if (s_dynamicVietnameseFont == null)
            {
                try
                {
                    Font osFont = Font.CreateDynamicFontFromOSFont(new string[] { "Segoe UI", "Arial", "Calibri", "Tahoma" }, 36);
                    if (osFont != null)
                    {
                        s_dynamicVietnameseFont = TMP_FontAsset.CreateFontAsset(osFont);
                        if (s_dynamicVietnameseFont != null)
                        {
                            s_dynamicVietnameseFont.name = "Dynamic_Vietnamese_Font";
                            s_dynamicVietnameseFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[TabletopUIBuilder] Dynamic font fallback used: {ex.Message}");
                }
            }
            return s_dynamicVietnameseFont;
        }

        private void Start()
        {
            BuildRuntimeUI();
        }

        private void BuildRuntimeUI()
        {
            // 0. Ensure EventSystem exists for mouse click interaction
            EnsureEventSystemExists();

            if (FindObjectOfType<TabletopUIManager>() != null)
            {
                BindWhenPlayersReady();
                return;
            }

            // 1. Create Canvas
            var canvasObj = new GameObject("TabletopCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // 2. Background Panel
            var bgObj = CreateUIElement("Background", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.12f, 0.16f, 1.0f);
            bgImg.raycastTarget = false;

            // 3. Top Header Bar
            var headerObj = CreateUIElement("HeaderBar", canvasObj.transform, new Vector2(0, 0.90f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var headerImg = headerObj.AddComponent<Image>();
            headerImg.color = new Color(0.06f, 0.08f, 0.11f, 0.95f);
            headerImg.raycastTarget = false;

            var roundTxt = CreateText("RoundText", headerObj.transform, "VONG 1", 32, TextAlignmentOptions.Center, new Vector2(0.04f, 0.15f), new Vector2(0.20f, 0.85f));
            var turnTxt = CreateText("TurnText", headerObj.transform, "Luot cua: Dang chuan bi...", 28, TextAlignmentOptions.Center, new Vector2(0.22f, 0.15f), new Vector2(0.78f, 0.85f));
            var notifyTxt = CreateText("AnnouncementText", headerObj.transform, "Chao mung den voi Coinpybara!", 24, TextAlignmentOptions.Center, new Vector2(0.04f, -0.65f), new Vector2(0.96f, 0.0f));
            notifyTxt.color = new Color(1f, 0.88f, 0.35f);

            // 4. Center Card Area
            var cardPanelObj = CreateUIElement("CardPanel", canvasObj.transform, new Vector2(0.38f, 0.34f), new Vector2(0.62f, 0.82f), Vector2.zero, Vector2.zero);
            var cardBg = cardPanelObj.AddComponent<Image>();
            cardBg.color = new Color(0.16f, 0.18f, 0.24f, 0.98f);
            cardBg.raycastTarget = false;

            var cardHeaderObj = CreateUIElement("CardHeader", cardPanelObj.transform, new Vector2(0, 0.82f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var cardHeaderImg = cardHeaderObj.AddComponent<Image>();
            cardHeaderImg.color = new Color(0.96f, 0.65f, 0.14f);
            cardHeaderImg.raycastTarget = false;

            var cardTypeTxt = CreateText("CardType", cardHeaderObj.transform, "THE BAO VAT", 22, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            cardTypeTxt.color = Color.black;
            cardTypeTxt.fontStyle = FontStyles.Bold;

            var cardNameTxt = CreateText("CardName", cardPanelObj.transform, "Ten The Bai", 28, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.80f));
            cardNameTxt.fontStyle = FontStyles.Bold;

            var cardDescTxt = CreateText("CardDesc", cardPanelObj.transform, "Mo ta hieu ung the bai...", 22, TextAlignmentOptions.Center, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.62f));
            
            var cardPriceTxt = CreateText("CardPrice", cardPanelObj.transform, "Gia khoi diem: 2 Xu", 24, TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.22f));
            cardPriceTxt.color = new Color(1f, 0.9f, 0.35f);
            cardPriceTxt.fontStyle = FontStyles.Bold;

            var mysteryBackObj = CreateUIElement("MysteryBack", cardPanelObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var mysteryImg = mysteryBackObj.AddComponent<Image>();
            mysteryImg.color = new Color(0.35f, 0.15f, 0.52f, 0.99f);
            mysteryImg.raycastTarget = false;
            var mysteryTxt = CreateText("MysteryText", mysteryBackObj.transform, "[?]\nTHE HUYEN BI\n\n(Dau gia mu)", 30, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            mysteryTxt.fontStyle = FontStyles.Bold;
            mysteryBackObj.SetActive(false);

            // 5. Center Auction Controls
            var auctionPanelObj = CreateUIElement("AuctionPanel", canvasObj.transform, new Vector2(0.34f, 0.10f), new Vector2(0.66f, 0.32f), Vector2.zero, Vector2.zero);
            var auctionBg = auctionPanelObj.AddComponent<Image>();
            auctionBg.color = new Color(0.08f, 0.10f, 0.14f, 0.96f);
            auctionBg.raycastTarget = false;

            var curBidTxt = CreateText("CurrentBidText", auctionPanelObj.transform, "Gia hien tai: 1 Xu", 22, TextAlignmentOptions.Center, new Vector2(0.05f, 0.70f), new Vector2(0.50f, 0.95f));
            curBidTxt.fontStyle = FontStyles.Bold;

            var highBidderTxt = CreateText("HighestBidderText", auctionPanelObj.transform, "Cao nhat: Chua co", 20, TextAlignmentOptions.Center, new Vector2(0.50f, 0.70f), new Vector2(0.95f, 0.95f));
            
            var curBidderTxt = CreateText("CurBidderTurnText", auctionPanelObj.transform, "Luot dat gia: Capy Cam", 24, TextAlignmentOptions.Center, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.68f));
            curBidderTxt.fontStyle = FontStyles.Bold;

            var (bidBtnObj, bidBtnTxt) = CreateButtonWithText("BidButton", auctionPanelObj.transform, "Dat gia (+1 Xu)", new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.38f), new Color(0.18f, 0.72f, 0.36f));
            var (passBtnObj, passBtnTxt) = CreateButtonWithText("PassButton", auctionPanelObj.transform, "Bo cuoc (Pass)", new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.38f), new Color(0.82f, 0.25f, 0.25f));

            // 6. Player Display Slots (4 corners)
            Vector2[] minAnchors = new Vector2[]
            {
                new Vector2(0.02f, 0.05f), // Bottom-Left (Player 1)
                new Vector2(0.02f, 0.52f), // Top-Left (Player 2)
                new Vector2(0.72f, 0.52f), // Top-Right (Player 3)
                new Vector2(0.72f, 0.05f)  // Bottom-Right (Player 4)
            };

            Vector2[] maxAnchors = new Vector2[]
            {
                new Vector2(0.28f, 0.45f),
                new Vector2(0.28f, 0.88f),
                new Vector2(0.98f, 0.88f),
                new Vector2(0.98f, 0.45f)
            };

            var slotUIList = new List<PlayerSlotUI>();
            for (int i = 0; i < 4; i++)
            {
                var slotObj = CreateUIElement($"PlayerSlot_{i + 1}", canvasObj.transform, minAnchors[i], maxAnchors[i], Vector2.zero, Vector2.zero);
                var slotImg = slotObj.AddComponent<Image>();
                slotImg.color = new Color(0.14f, 0.16f, 0.21f, 0.95f);
                slotImg.raycastTarget = false;

                var pSlot = slotObj.AddComponent<PlayerSlotUI>();

                var pName = CreateText("PlayerName", slotObj.transform, $"Player {i + 1}", 24, TextAlignmentOptions.Left, new Vector2(0.08f, 0.74f), new Vector2(0.60f, 0.95f));
                pName.fontStyle = FontStyles.Bold;

                var pCoins = CreateText("Coins", slotObj.transform, "0 Xu", 24, TextAlignmentOptions.Right, new Vector2(0.60f, 0.74f), new Vector2(0.92f, 0.95f));
                pCoins.color = new Color(1f, 0.88f, 0.3f);
                pCoins.fontStyle = FontStyles.Bold;

                // 6 Relic slots
                var relicImgs = new List<Image>();
                for (int r = 0; r < 6; r++)
                {
                    float xMin = 0.08f + r * 0.145f;
                    float xMax = xMin + 0.125f;
                    var rObj = CreateUIElement($"Relic_{r + 1}", slotObj.transform, new Vector2(xMin, 0.36f), new Vector2(xMax, 0.68f), Vector2.zero, Vector2.zero);
                    var rImg = rObj.AddComponent<Image>();
                    rImg.color = new Color(0.25f, 0.28f, 0.35f, 0.5f);
                    rImg.raycastTarget = false;
                    var numTxt = CreateText("Num", rObj.transform, $"{r + 1}", 20, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                    numTxt.fontStyle = FontStyles.Bold;
                    relicImgs.Add(rImg);
                }

                var statusTxt = CreateText("StatusBadge", slotObj.transform, "", 18, TextAlignmentOptions.Left, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.30f));
                statusTxt.fontStyle = FontStyles.Bold;

                SetField(pSlot, "playerNameText", pName);
                SetField(pSlot, "coinCountText", pCoins);
                SetField(pSlot, "relicSlotImages", relicImgs);
                SetField(pSlot, "statusBadgeText", statusTxt);
                SetField(pSlot, "slotBackground", slotImg);

                slotUIList.Add(pSlot);
            }

            // 7. Victory Screen
            var vicPanelObj = CreateUIElement("VictoryPanel", canvasObj.transform, new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), Vector2.zero, Vector2.zero);
            var vicBg = vicPanelObj.AddComponent<Image>();
            vicBg.color = new Color(0.06f, 0.08f, 0.12f, 0.99f);
            var vicTxt = CreateText("WinnerText", vicPanelObj.transform, "CHIEN THANG!", 36, TextAlignmentOptions.Center, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.9f));
            vicTxt.fontStyle = FontStyles.Bold;

            var (restartBtnObj, restartBtnTxt) = CreateButtonWithText("RestartBtn", vicPanelObj.transform, "Choi Lai Van Moi", new Vector2(0.3f, 0.12f), new Vector2(0.7f, 0.32f), new Color(0.2f, 0.75f, 0.35f));
            vicPanelObj.SetActive(false);

            // 8. Attach TabletopUIManager
            var uiMgr = canvasObj.AddComponent<TabletopUIManager>();
            SetField(uiMgr, "roundText", roundTxt);
            SetField(uiMgr, "turnStatusText", turnTxt);
            SetField(uiMgr, "eventAnnouncementText", notifyTxt);
            SetField(uiMgr, "cardPanel", cardPanelObj);
            SetField(uiMgr, "cardNameText", cardNameTxt);
            SetField(uiMgr, "cardTypeText", cardTypeTxt);
            SetField(uiMgr, "cardDescText", cardDescTxt);
            SetField(uiMgr, "cardPriceText", cardPriceTxt);
            SetField(uiMgr, "cardHeaderBackground", cardHeaderImg);
            SetField(uiMgr, "mysteryCardBack", mysteryBackObj);
            SetField(uiMgr, "auctionPanel", auctionPanelObj);
            SetField(uiMgr, "currentBidText", curBidTxt);
            SetField(uiMgr, "highestBidderText", highBidderTxt);
            SetField(uiMgr, "currentTurnBidderText", curBidderTxt);
            SetField(uiMgr, "bidButton", bidBtnObj.GetComponent<Button>());
            SetField(uiMgr, "passButton", passBtnObj.GetComponent<Button>());
            SetField(uiMgr, "bidButtonText", bidBtnTxt);
            SetField(uiMgr, "passButtonText", passBtnTxt);
            SetField(uiMgr, "playerSlots", slotUIList);
            SetField(uiMgr, "victoryPanel", vicPanelObj);
            SetField(uiMgr, "winnerText", vicTxt);
            SetField(uiMgr, "restartButton", restartBtnObj.GetComponent<Button>());

            uiMgr.SetupListeners();
            uiMgr.SubscribeEvents();

            BindWhenPlayersReady();
        }

        private void EnsureEventSystemExists()
        {
            if (EventSystem.current == null && FindObjectOfType<EventSystem>() == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<EventSystem>();
                eventSystemObj.AddComponent<StandaloneInputModule>();
            }
        }

        private void BindWhenPlayersReady()
        {
            StartCoroutine(BindPlayersRoutine());
        }

        private System.Collections.IEnumerator BindPlayersRoutine()
        {
            while (TurnManager.Instance == null || TurnManager.Instance.Players == null || TurnManager.Instance.Players.Count == 0)
            {
                yield return null;
            }

            var uiMgr = FindObjectOfType<TabletopUIManager>();
            if (uiMgr != null)
            {
                uiMgr.BindPlayers(TurnManager.Instance.Players);
            }
        }

        private GameObject CreateUIElement(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return obj;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, TextAlignmentOptions align, Vector2 anchorMin, Vector2 anchorMax)
        {
            var obj = CreateUIElement(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var txt = obj.AddComponent<TextMeshProUGUI>();

            var font = GetVietnameseFont();
            if (font != null)
            {
                txt.font = font;
            }

            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = Color.white;
            txt.raycastTarget = false;
            txt.enableWordWrapping = true;
            txt.overflowMode = TextOverflowModes.Overflow;
            return txt;
        }

        private (GameObject, TextMeshProUGUI) CreateButtonWithText(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var obj = CreateUIElement(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = obj.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            var btn = obj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = color;
            colors.highlightedColor = color * 1.2f;
            colors.pressedColor = color * 0.8f;
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            btn.colors = colors;

            var txt = CreateText("Label", obj.transform, label, 20, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            txt.fontStyle = FontStyles.Bold;
            txt.raycastTarget = false;

            return (obj, txt);
        }

        private void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
