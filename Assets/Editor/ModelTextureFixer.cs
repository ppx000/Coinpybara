using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Sửa "hở mép texture" trên mô hình nhân vật (user báo 30/11/2026: capy kín nhưng lên hình vẫn hở dọc đường nối UV).
    ///
    /// Gốc: texture các mô hình trong Assets/Model do AI sinh — hàng trăm mảnh UV nhỏ sát nhau, phần đệm giữa các mảnh chỉ
    /// vài pixel. Capy hiện nhỏ trên màn hình (sân đấu, avatar, Phòng chờ, bục) thì GPU lấy mức mipmap thu nhỏ — mỗi điểm
    /// trộn 4–16 pixel — nên màu mảnh bên cạnh lấn sang, dọc đường nối hiện vệt sai màu như bị hở. Nén khối (4×4 / 6×6) vắt
    /// qua hai mảnh khác màu làm vệt rõ thêm.
    ///
    /// Sửa (chỉ texture mà vật liệu Lit trong Assets/Model đang dùng — màu, normal, metallic):
    ///   • tắt mipmap — hết trộn mảnh bên cạnh; đổi lại capy rất nhỏ có thể hơi nhấp nháy (texture mảng màu trơn nên khó thấy);
    ///   • texture màu nén chất lượng cao (khối nén không lem qua đường nối);
    ///   • texture metallic / occlusion là dữ liệu → tắt sRGB (trước để sRGB: độ kim loại / độ bóng bị lệch).
    /// Coinpybara ▸ Công cụ lẻ ▸ Sửa mép texture mô hình nhân vật; "Gắn mô hình capy" cũng tự chạy. Chạy lại không đổi gì nếu
    /// đã đúng.
    /// </summary>
    internal static class ModelTextureFixer
    {
        private const string Who = "ModelTextureFixer";
        private const string ModelFolder = "Assets/Model";

        private enum Kind { Color, Normal, Data }

        [MenuItem("Coinpybara/Công cụ lẻ/Sửa mép texture mô hình nhân vật", false, 102)]
        private static void Menu()
        {
            int changed = Apply();
            int models = ReimportModels();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Đổi thiết lập {changed} texture mô hình (tắt mipmap, nén màu chất lượng cao, " +
                      $"metallic tắt sRGB); import lại {models} mô hình nhân vật (ModelRebakeImport trải lại UV; menu này không tự thu mép UV). Mở ván xem capy còn đốm / vệt không.");
        }

        /// <summary>
        /// Import lại mọi mô hình nhân vật (<see cref="ModelRebake.IsCharacterModel"/>) để ModelRebakeImport chạy lại ngay (trải lại UV,
        /// đổi UV0 nếu đã bake). Unity cũng tự import lại khi bộ xử lý đổi phiên bản; gọi tay cho chắc.
        /// </summary>
        private static int ReimportModels()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!ModelRebake.IsCharacterModel(path, out _, out _)) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                n++;
            }
            return n;
        }

        /// <summary>Áp thiết lập cho mọi texture vật liệu mô hình nhân vật đang dùng. Trả số texture đã đổi.</summary>
        internal static int Apply()
        {
            var kinds = new Dictionary<string, Kind>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { ModelFolder }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                // Chỉ vật liệu bề mặt (URP Lit…) của mô hình — bỏ hạt / vật liệu hiệu ứng như Cloud/Sparkle.
                if (mat == null || mat.shader == null || !mat.shader.name.Contains("Lit")) continue;
                foreach (var prop in mat.GetTexturePropertyNames())
                {
                    var tex = mat.GetTexture(prop);
                    string path = tex != null ? AssetDatabase.GetAssetPath(tex) : null;
                    if (string.IsNullOrEmpty(path) || !path.StartsWith(ModelFolder)) continue;
                    if (path.EndsWith("_texture_baked.png")) continue;   // ảnh bake cần mipmap — do ModelRebake thiết lập
                    kinds[path] = KindOf(prop, path);
                }
            }

            int changed = 0;
            foreach (var kv in kinds)
                if (Fix(kv.Key, kv.Value)) changed++;
            return changed;
        }

        private static Kind KindOf(string prop, string path)
        {
            if (prop == "_BumpMap" || prop == "_DetailNormalMap" || path.ToLowerInvariant().Contains("_normal")) return Kind.Normal;
            if (prop == "_MetallicGlossMap" || prop == "_SpecGlossMap" || prop == "_OcclusionMap" || prop == "_MaskMap") return Kind.Data;
            return Kind.Color;
        }

        private static bool Fix(string path, Kind kind)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError($"[{Who}] {path} không phải texture."); return false; }

            bool srgb = kind == Kind.Color;
            var compression = kind == Kind.Color ? TextureImporterCompression.CompressedHQ : ti.textureCompression;
            var type = kind == Kind.Normal ? TextureImporterType.NormalMap : ti.textureType;
            if (!ti.mipmapEnabled && ti.sRGBTexture == srgb && ti.textureCompression == compression && ti.textureType == type) return false;

            ti.mipmapEnabled = false;
            ti.textureType = type;
            if (kind != Kind.Normal) ti.sRGBTexture = srgb;   // normal map: Unity tự xử lý, không đặt sRGB
            ti.textureCompression = compression;
            ti.SaveAndReimport();
            Debug.Log($"[{Who}] {path}: {kind} — tắt mipmap{(kind == Kind.Color ? ", nén chất lượng cao" : kind == Kind.Data ? ", tắt sRGB" : "")}.");
            return true;
        }
    }
}
