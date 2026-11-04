using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Coinpybara.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Texture xúc xắc capy + đồng xu (vẽ trong Figma, page "Coinpybara UI Assets"; ảnh ở Assets/Textures/Dice, Coin).
    /// ArenaBuilder gọi Dice() khi dựng DiceCube, GameFxBuilder lấy material đồng xu ở đây khi dựng FlipCoin —
    /// nằm ngay trong hai builder đó nên chạy lại menu nào cũng ra đúng bản có texture.
    ///
    /// Khác tài liệu gửi kèm ảnh (Dice_Coin_Textures.md), chốt 29/10/2026:
    ///   • Mặt xúc xắc trải theo DiceThrowPlanner.FaceNormal (1 ở +Y, không phải −Z), đúng quy ước của thư viện
    ///     cú ném đã bake.
    ///   • 03/11/2026: xúc xắc bo góc (RoundedCubeMesh, bán kính DiceThrowPlanner.DiceRounding) — khối va chạm
    ///     lúc bake cùng hình.
    ///   • UV lưu thành mesh asset, không cần script DiceAtlasUV chạy lúc vào game.
    ///   • Đồng xu giữ khung trục Z của FlipCoin. Capy = NGỬA (+Z), quả quýt = SẤP (−Z).
    ///   • Không thêm Rigidbody / Collider: vật lý chạy riêng trong DiceThrowPlanner.
    /// </summary>
    public static class ThrowPieceSkin
    {
        private const string DiceAtlas  = "Assets/Textures/Dice/Dice_Atlas.png";
        private const string DiceHeight = "Assets/Textures/Dice/Dice_Height.png";
        private const string CoinHeads  = "Assets/Textures/Coin/Coin_Heads.png";   // mặt capy
        private const string CoinTails  = "Assets/Textures/Coin/Coin_Tails.png";   // quả quýt
        private const string CoinEdgeTx = "Assets/Textures/Coin/Coin_Edge.png";

        private const string MatFolder = "Assets/Materials/Arena";
        private const string DiceMeshPath = "Assets/Meshes/Dice_AtlasCube.asset";

        // Atlas 3 cột × 2 hàng, mỗi ô 512: hàng trên 1 2 3, hàng dưới 4 5 6.
        private const float TileInset = 2f / 512f;   // thu UV vào trong ô 2px cho khỏi lem màu ô bên cạnh

        /// <summary>Hình tròn trên ảnh mặt đồng xu rộng 492/512 px (đo theo alpha), nằm giữa ảnh.</summary>
        public const float CoinImageFill = 492f / 512f;

        // ============================================================
        //  XUC XAC
        // ============================================================

        /// <summary>Gắn mesh trải UV atlas và material capy lên cube. Các chấm cầu cũ phải xoá trước khi gọi.</summary>
        public static void Dice(GameObject cube)
        {
            var mf = cube.GetComponent<MeshFilter>();
            var r = cube.GetComponent<Renderer>();
            if (mf == null || r == null) return;

            Undo.RecordObject(mf, "Gán mesh xúc xắc");
            mf.sharedMesh = DiceMesh();
            Undo.RecordObject(r, "Gán material xúc xắc");
            r.sharedMaterial = DiceMaterial();
        }

        /// <summary>
        /// Cube bo góc cạnh 1 (RoundedCubeMesh), mỗi mặt lấy đúng ô của nó trên atlas. Ảnh nhìn từ ngoài vào
        /// không bị lật gương; mặt đứng lấy +Y làm chiều lên, mặt trên/dưới lấy +Z.
        /// </summary>
        private static Mesh DiceMesh()
        {
            var cells = new Rect[6];
            for (int value = 1; value <= 6; value++)
            {
                int col = (value - 1) % 3;
                int row = 1 - (value - 1) / 3;   // UV đếm từ dưới lên, 1 2 3 nằm hàng trên
                float u0 = (col + TileInset) / 3f, u1 = (col + 1f - TileInset) / 3f;
                float v0 = (row + TileInset) / 2f, v1 = (row + 1f - TileInset) / 2f;
                cells[value - 1] = Rect.MinMaxRect(u0, v0, u1, v1);
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(DiceMeshPath);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "Dice_AtlasCube" };
            RoundedCubeMesh.Fill(mesh, 1f, DiceThrowPlanner.DiceRounding, cells);

            if (fresh)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DiceMeshPath));
                AssetDatabase.CreateAsset(mesh, DiceMeshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            return mesh;
        }

        private static Material DiceMaterial()
        {
            var atlas = Tex(DiceAtlas, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
            });
            // Nền xám sáng, chấm tối → chấm lõm vào.
            var bump = Tex(DiceHeight, ti =>
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.convertToNormalmap = true;
                ti.heightmapScale = 0.25f;
                ti.normalmapFilter = TextureImporterNormalFilter.Standard;   // "Smooth" trong Inspector
                ti.wrapMode = TextureWrapMode.Clamp;
            });

            var mat = Lit("Arena_DiceCapy", atlas, 0f, 0.55f);   // nhựa vinyl bóng nhẹ
            if (bump != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", bump);
                mat.SetFloat("_BumpScale", 1f);   // độ lõm đã chỉnh ở Bumpiness lúc import
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ============================================================
        //  DONG XU
        // ============================================================

        /// <summary>Thân đồng xu: vân khía vàng quấn quanh viền. Hai mặt tròn của trụ bị Quad ảnh che.</summary>
        public static Material CoinEdge()
        {
            var edge = Tex(CoinEdgeTx, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Repeat;
            });
            var mat = Lit("Arena_CoinEdge", edge, 0.8f, 0.6f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Mặt đồng xu: NGỬA = capy, SẤP = quả quýt. Ảnh đã vẽ sẵn sáng tối nên metallic thấp, không thì mặt bị tối.
        /// </summary>
        public static Material CoinFace(bool ngua)
        {
            var tex = Tex(ngua ? CoinHeads : CoinTails, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512;
            });
            var mat = Lit(ngua ? "Arena_CoinNgua" : "Arena_CoinSap", tex, 0.2f, 0.5f);

            // Cắt nền trong suốt quanh hình tròn.
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ============================================================
        //  TIEN ICH
        // ============================================================

        /// <summary>Đặt import settings (theo bảng trong tài liệu kèm ảnh) rồi trả về texture.</summary>
        private static Texture2D Tex(string path, System.Action<TextureImporter> setup)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[ThrowPieceSkin] Không thấy {path} — chép bộ ảnh xúc xắc / đồng xu vào Assets/Textures rồi chạy lại.");
                return null;
            }
            setup(ti);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Lit(string name, Texture baseMap, float metallic, float smoothness)
        {
            Directory.CreateDirectory(MatFolder);
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            // _BaseMap/_BaseColor cho URP, _MainTex/_Color cho Built-in — đặt cả hai cho chắc.
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseMap);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }
    }
}
