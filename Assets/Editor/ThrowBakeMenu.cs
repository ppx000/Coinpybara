using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Bake cú ném xúc xắc + đồng xu — mô phỏng sẵn vài trăm cú ném cho mỗi góc sân và ghi ra
    /// Assets/Resources/Throws/Dice.bytes, Coin.bytes. Lúc chơi TableThrowView chỉ bốc ra phát lại, không phải
    /// mô phỏng nên không có khoảng chờ trước khi ném.
    ///
    /// Vật cản: chồng bài, chỗ lá bài nằm giữa bàn (cả hai hướng: thẻ thường dọc, thẻ Minigame xoay ngang),
    /// và 4 cột đá góc của sân khung đá.
    /// Cú nào chạm vào bị loại, nên lúc chơi không phải lọc.
    ///
    /// Bộ số lấy từ Dice3DView / CoinFlip3DView trong scene đang mở (không có thì dùng mặc định trong code),
    /// camera lấy từ Main Camera. Sửa bộ số vật lý, cỡ sân, góc camera hay bố cục bảng góc thì bake lại.
    /// Chạy trong một preview scene riêng — không đụng gì vào scene đang mở.
    /// </summary>
    public static class ThrowBakeMenu
    {
        private const string OutDir = "Assets/Resources/Throws";
        private const int PerCorner = 120;

        /// <summary>Tỉ lệ màn hình tham chiếu lúc bake (máy thật 16:9 → 20:9). Chỗ lệch được kéo về lúc chơi.</summary>
        private const float RefAspect = 1.9f;

        [MenuItem("Coinpybara/Bake cú ném xúc xắc + đồng xu", false, 13)]
        private static void Bake()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Bake cú ném", "Không thấy Main Camera — mở scene Gameplay rồi chạy lại.", "OK");
                return;
            }

            var deckGo = GameObject.Find("DrawDeckPile");
            var blocks = new List<Bounds>();
            var deckR = (deckGo != null) ? deckGo.GetComponentsInChildren<Renderer>() : new Renderer[0];
            if (deckR.Length > 0)
            {
                var b = deckR[0].bounds;
                foreach (var r in deckR) b.Encapsulate(r.bounds);
                blocks.Add(b);
            }
            if (CardSpot(out var card)) blocks.Add(card);
            else Debug.LogWarning("[ThrowBakeMenu] Không thấy Card3DView / CenterPoint / CardRoot — bake không tránh chỗ lá bài.");

            // Sân khung đá: 4 cột đá góc (kèm quả quýt) đứng ngay đường ném từ sau bảng góc ra sân.
            int columns = AddColumnBlocks(blocks);
            if (columns != 4)
            {
                EditorUtility.DisplayDialog("Bake cú ném",
                    $"Tìm thấy {columns}/4 cột đá góc dưới [3D_Tabletop]/SanKhungDa — chạy Coinpybara ▸ Dựng sân đấu trước.", "OK");
                return;
            }

            var dice = Object.FindObjectOfType<Dice3DView>(true);
            var coin = Object.FindObjectOfType<CoinFlip3DView>(true);

            Directory.CreateDirectory(OutDir);
            var summary = new System.Text.StringBuilder();
            var oldMode = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                summary.AppendLine(BakeOne("Dice", dice, cam, blocks, 0f));
                summary.AppendLine(BakeOne("Coin", coin, cam, blocks, 0.5f));
            }
            finally
            {
                Physics.simulationMode = oldMode;
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            Debug.Log("<color=#6FC2B0>[ThrowBakeMenu] Bake xong.</color>\n" + summary);
        }

        /// <summary>Hộp bao từng cột đá góc của sân (ArenaBuilder đặt tên con CotDa_Goc*). Trả về số cột tìm được.</summary>
        private static int AddColumnBlocks(List<Bounds> blocks)
        {
            var arena = GameObject.Find("[3D_Tabletop]/SanKhungDa");
            if (arena == null) return 0;
            int n = 0;
            foreach (var r in arena.GetComponentsInChildren<Renderer>())
            {
                if (!r.name.StartsWith("CotDa_Goc")) continue;
                blocks.Add(r.bounds);
                n++;
            }
            return n;
        }

        /// <summary>
        /// Hộp bao lá bài khi nằm ở CenterPoint, gộp hướng thẻ thường và hướng thẻ Minigame (xoay minigameYawDegrees).
        /// Tính từ mesh nên CardRoot đang tắt trong scene vẫn đo được.
        /// </summary>
        private static bool CardSpot(out Bounds spot)
        {
            spot = default;
            var view = Object.FindObjectOfType<Card3DView>(true);
            if (view == null || view.centerPosition == null || view.cardRoot == null) return false;

            var root = view.cardRoot.transform;
            Vector3 scale = (root.parent != null) ? root.parent.lossyScale : Vector3.one;   // ở giữa bàn localScale = 1
            bool any = false;
            foreach (float yaw in new[] { 0f, view.minigameYawDegrees })
            {
                var r = view.normalCenterRotation;
                var place = Matrix4x4.TRS(view.centerPosition.position, Quaternion.Euler(r.x, r.y + yaw, r.z), scale)
                          * root.worldToLocalMatrix;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var m = place * mf.transform.localToWorldMatrix;
                    var b = mf.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = b.center + Vector3.Scale(b.extents,
                            new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                        var p = m.MultiplyPoint3x4(corner);
                        if (!any) { spot = new Bounds(p, Vector3.zero); any = true; }
                        else spot.Encapsulate(p);
                    }
                }
            }
            return any;
        }

        private static string BakeOne(string name, TableThrowView view, Camera cam, List<Bounds> blocks, float progressBase)
        {
            DiceThrowPlanner.Settings s;
            float startHeight = 4f, edgeMargin = 0.7f;
            if (view != null)
            {
                s = view.PrepareBakeSettings(out startHeight, out edgeMargin);
            }
            else
            {
                // Không có view trong scene: mặc định trong code, cỡ khớp Dice3DView / CoinFlip3DView.
                s = (name == "Coin") ? DiceThrowPlanner.Settings.CoinDefaults() : DiceThrowPlanner.Settings.DiceDefaults();
                if (name == "Coin") { s.diceSize = 1.4f; s.coinThickness = 0.168f; }
                Debug.LogWarning($"[ThrowBakeMenu] Không thấy view cho {name} trong scene — bake bằng bộ số mặc định.");
            }

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var planner = new DiceThrowPlanner(s, scene, scene.GetPhysicsScene());
                var entries = ThrowLibraryBaker.Bake(planner, cam.transform.position, cam.transform.rotation,
                    cam.fieldOfView, RefAspect, startHeight, edgeMargin, blocks, PerCorner,
                    p => EditorUtility.DisplayProgressBar("Bake cú ném", $"{name}…", progressBase + p * 0.5f));
                planner.Dispose();

                var lib = new ThrowLibrary();
                foreach (var e in entries) lib.Add(e);
                File.WriteAllBytes($"{OutDir}/{name}.bytes", lib.ToBytes());

                var counts = string.Join(", ", System.Array.ConvertAll(lib.byCorner, l => l.Count.ToString()));
                return $"{name}: {lib.Count} cú (theo góc {counts}) → {OutDir}/{name}.bytes";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
