using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Đặt font chữ cho cả game — menu Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ.
    ///
    /// Mọi chữ (ván đấu, màn hình chính, Loading, Hướng dẫn) dùng chung font asset <see cref="UIKit.FontPath"/>.
    /// Công cụ này GIỮ NGUYÊN asset đó (cùng GUID, nên mọi scene/prefab/material đang trỏ tới tự đổi theo,
    /// không phải dựng lại), chỉ thay file .ttf gốc bên trong:
    ///   - chữ thường  ← <see cref="RegularTtf"/>
    ///   - chữ in đậm (FontStyles.Bold) ← <see cref="BoldTtf"/>, gắn vào bảng độ đậm 700 của font asset, nên TMP
    ///     dùng nét đậm thật thay cho kiểu "đậm giả" (phình nét). Viền navy vẫn giữ: TMP chép thông số material sang.
    /// Font asset ở chế độ Dynamic: glyph (kể cả dấu tiếng Việt) được nạp từ .ttf khi gặp lần đầu.
    ///
    /// Đổi sang font khác thì bỏ .ttf vào Assets/Fonts/, sửa hai hằng dưới đây rồi chạy lại menu.
    /// </summary>
    internal static class FontBuilder
    {
        private const string Who = "FontBuilder";

        private const string RegularTtf = "Assets/Fonts/Baloo2-Bold.ttf";
        private const string BoldTtf = "Assets/Fonts/Baloo2-ExtraBold.ttf";
        /// <summary>Ô 700 (Bold) trong bảng độ đậm của TMP.</summary>
        private const int BoldWeightSlot = 7;

        /// <summary>Cạnh atlas của cả hai font asset (một atlas duy nhất, xem SetSource).</summary>
        private const int AtlasSize = 2048;

        private static string BoldAssetPath => Path.ChangeExtension(UIKit.FontPath, null) + " ExtraBold.asset";

        [MenuItem("Coinpybara/Công cụ lẻ/Đặt font chữ", false, 103)]
        private static void Apply()
        {
            var main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UIKit.FontPath);
            if (main == null)
            {
                Debug.LogError($"[{Who}] Chưa có {UIKit.FontPath} — chạy Coinpybara ▸ Dựng Canvas UI một lần để tạo font asset.");
                return;
            }
            var regular = AssetDatabase.LoadAssetAtPath<Font>(RegularTtf);
            var bold = AssetDatabase.LoadAssetAtPath<Font>(BoldTtf);
            if (regular == null || bold == null)
            {
                Debug.LogError($"[{Who}] Thiếu file font: {(regular == null ? RegularTtf : BoldTtf)}.");
                return;
            }

            if (!SetSource(main, regular)) return;
            var boldAsset = EnsureBoldAsset(bold);
            if (boldAsset == null) return;

            var so = new SerializedObject(main);
            var slot = so.FindProperty("m_FontWeightTable").GetArrayElementAtIndex(BoldWeightSlot);
            slot.FindPropertyRelative("regularTypeface").objectReferenceValue = boldAsset;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(main);
            EditorUtility.SetDirty(boldAsset);
            MainMenuBuilder.GetOrCreateOutlineMaterial(main);   // material viền navy trỏ lại atlas vừa làm mới
            AssetDatabase.SaveAssets();
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, main);

            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> {UIKit.FontPath}: chữ thường {regular.name}, " +
                      $"chữ in đậm {bold.name} ({BoldAssetPath}). Mọi scene dùng font này tự đổi theo, không cần dựng lại.");
        }

        /// <summary>
        /// Thay file .ttf gốc của một font asset Dynamic: cập nhật tham chiếu, thông số dòng (FaceInfo — chiều cao dòng,
        /// ascender, gạch chân…) theo font mới, rồi xoá glyph cũ để atlas nạp lại từ font mới.
        /// </summary>
        private static bool SetSource(TMP_FontAsset asset, Font src)
        {
            int pointSize = Mathf.Max(1, (int)asset.faceInfo.pointSize);
            if (FontEngine.LoadFontFace(src, pointSize) != FontEngineError.Success)
            {
                Debug.LogError($"[{Who}] Không đọc được {AssetDatabase.GetAssetPath(src)}.");
                return false;
            }
            var face = FontEngine.GetFaceInfo();
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));

            var so = new SerializedObject(asset);
            so.FindProperty("m_SourceFontFile_EditorRef").objectReferenceValue = src;
            so.FindProperty("m_SourceFontFileGUID").stringValue = guid;
            so.FindProperty("m_SourceFontFile").objectReferenceValue = src;
            var creationGuid = so.FindProperty("m_CreationSettings.sourceFontFileGUID");
            if (creationGuid != null) creationGuid.stringValue = guid;
            so.FindProperty("m_AtlasPopulationMode").intValue = (int)AtlasPopulationMode.Dynamic;

            // Một atlas 2048² (~400 glyph ở cỡ 90, đủ bộ chữ Việt có dấu), KHÔNG mở thêm atlas. Atlas 1024 cũ đầy ở
            // ~160 glyph; TMP mở atlas thứ hai trong bộ nhớ nhưng không lưu thành asset con, nên lần sau mở Unity
            // nó thành tham chiếu rỗng và thêm chữ mới là văng UnassignedReferenceException giữa ván (04/11/2026).
            so.FindProperty("m_AtlasWidth").intValue = AtlasSize;
            so.FindProperty("m_AtlasHeight").intValue = AtlasSize;
            so.FindProperty("m_IsMultiAtlasTexturesEnabled").boolValue = false;
            var atlases = so.FindProperty("m_AtlasTextures");
            if (atlases.arraySize > 1) atlases.arraySize = 1;   // bỏ ô atlas thứ hai đang trỏ vào rỗng
            so.FindProperty("m_AtlasTextureIndex").intValue = 0;
            var cw = so.FindProperty("m_CreationSettings.atlasWidth");
            var ch = so.FindProperty("m_CreationSettings.atlasHeight");
            if (cw != null) cw.intValue = AtlasSize;
            if (ch != null) ch.intValue = AtlasSize;
            so.ApplyModifiedPropertiesWithoutUndo();

            asset.faceInfo = face;
            asset.ClearFontAssetData(true);
            return true;
        }

        /// <summary>Font asset cho chữ in đậm, đặt cạnh font chính. Có rồi thì chỉ thay nguồn (giữ GUID).</summary>
        private static TMP_FontAsset EnsureBoldAsset(Font src)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldAssetPath);
            if (asset != null) return SetSource(asset, src) ? asset : null;

            asset = TMP_FontAsset.CreateFontAsset(src);
            if (asset == null)
            {
                Debug.LogError($"[{Who}] Không tạo được font asset từ {AssetDatabase.GetAssetPath(src)}.");
                return null;
            }
            asset.name = Path.GetFileNameWithoutExtension(BoldAssetPath);
            AssetDatabase.CreateAsset(asset, BoldAssetPath);
            // Atlas và material phải là asset con, không thì mất khi đóng Unity.
            if (asset.atlasTextures != null && asset.atlasTextures.Length > 0)
            {
                asset.atlasTextures[0].name = asset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            }
            if (asset.material != null)
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            return asset;
        }
    }
}
