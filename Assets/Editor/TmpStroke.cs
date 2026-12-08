using TMPro;
using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Vật liệu TextMeshPro cho chữ "viền ngoài + bóng đổ" kiểu CSS text-shadow của mockup HTML, tính theo pixel của mockup:
    /// <c>0 3px 0 c, 2px 0 0 c, -2px 0 0 c, 0 -2px 0 c, 2px 2px 0 c, -2px 2px 0 c</c> = viền 2 px quanh mặt chữ, đáy dày 3 px.
    ///
    /// Ba chỗ TextMeshPro khác CSS, tính bù ở đây (đo trên ảnh chụp bản build 08/12):
    /// 1. Viền TMP nằm VẮT NGANG mép chữ (nửa trong, nửa ngoài) nên mặt chữ mảnh đi — bảng mở đầu màn 4 từng ra thân chữ 5,4 px thay vì
    ///    ~9 px. Bù: nới mặt chữ (_FaceDilate) thêm đúng nửa viền, viền chỉ còn nằm ngoài như CSS.
    /// 2. Màu viền / bóng là thuộc tính [HDR] của shader → Unity KHÔNG đổi sRGB → Linear như màu thường. Dự án chạy Linear nên màu
    ///    ghi thẳng bị sáng lên (#9E4A00 ra #CE9300, #17654A ra #55A993). Bù: ghi màu đã đổi sang Linear.
    /// 3. Atlas SDF trải giá trị 0 → 1 trên 2 × padding ô atlas (dải viền 0,45 ở chữ 40 đo được 3,9 px mỗi bên = đúng mô hình này).
    ///
    /// Độ dày tính cho MỘT cỡ chữ; chữ tự co hoặc cỡ khác dùng chung vật liệu thì viền / bóng co giãn theo tỉ lệ cỡ chữ.
    /// Giới hạn: TMP giữ tổng (nới mặt + viền) và độ lệch bóng trong khoảng padding của atlas (_ScaleRatioA / _ScaleRatioC). Chữ nhỏ
    /// không đủ chỗ thì lấy mức tối đa và báo cảnh báo trong Console (thiếu từ 0,25 px trở lên).
    /// </summary>
    internal static class TmpStroke
    {
        /// <summary>Mặt chữ nới thêm mỗi bên, tính theo cỡ chữ: Baloo 2 ExtraBold của mockup (trình duyệt) dày hơn atlas SDF ~0,8 % cỡ chữ.</summary>
        private const float FaceGrow = 0.008f;

        /// <summary>Khe font weight 700 (Bold → Baloo 2 ExtraBold), xem FontBuilder.</summary>
        private const int BoldWeightSlot = 7;

        /// <summary>
        /// Đặt viền + bóng lên <paramref name="mat"/> (vật liệu đã tạo từ font). <paramref name="strokePx"/> = độ dày viền ngoài mặt chữ,
        /// <paramref name="dropPx"/> = độ lệch xuống của bóng (số đầu của text-shadow "0 Npx 0"), cùng đơn vị với
        /// <paramref name="fontSize"/>. Trả về false (đã báo lỗi) nếu font không dùng được.
        /// </summary>
        internal static bool Apply(Material mat, TMP_FontAsset font, Color color, float fontSize, float strokePx, float dropPx, string who)
        {
            float pointSize = font.faceInfo.pointSize;
            int pad = font.atlasPadding;
            var weightTable = font.fontWeightTable;
            var bold = weightTable != null && weightTable.Length > BoldWeightSlot ? weightTable[BoldWeightSlot].regularTypeface : null;
            if (bold != null && (!Mathf.Approximately(bold.faceInfo.pointSize, pointSize) || bold.atlasPadding != pad))
            {
                Debug.LogError($"[{who}] {bold.name} (cỡ mẫu {bold.faceInfo.pointSize}, padding {bold.atlasPadding}) khác {font.name} " +
                               $"(cỡ mẫu {pointSize}, padding {pad}) — viền chữ đậm sẽ sai độ dày. Dựng lại hai font cùng thông số.");
                return false;
            }
            float gs = mat.GetFloat(ShaderUtilities.ID_GradientScale);
            if (pad <= 0 || gs <= 1f || fontSize <= 0f)
            {
                Debug.LogError($"[{who}] {mat.name}: padding {pad} / _GradientScale {gs} / cỡ chữ {fontSize} không hợp lệ.");
                return false;
            }

            // TMP giữ (nới mặt + viền) × 0,5 ≤ (gs − 1) / gs × 0,5 thì _ScaleRatioA = (gs − 1) / gs, không tự thu nhỏ.
            float ratioA = (gs - 1f) / gs;
            float alphaPerPx = pointSize / (2f * pad * fontSize);
            float face = FaceGrow * fontSize;
            float stroke = strokePx;
            float maxOuter = 0.5f * ratioA / alphaPerPx - face;
            if (stroke > maxOuter) stroke = Mathf.Max(0f, maxOuter);

            // Mép mặt chữ = nới − nửa viền = face; mép ngoài viền = nới + nửa viền = face + stroke.
            float outlineHalf = 0.5f * stroke * alphaPerPx;
            float dilate = (face + 0.5f * stroke) * alphaPerPx;
            float outlineWidth = 2f * outlineHalf / ratioA;
            float faceDilate = 2f * dilate / ratioA;

            // Bóng = hình chữ đã nới (mặt + nửa viền) lệch xuống: đáy bóng cách đáy mặt chữ = nửa viền + độ lệch.
            // _WeightBold = 0: chữ đậm vẽ bằng font ExtraBold riêng (không làm đậm giả) nên trọng số đậm không dùng tới,
            // để 0 thì TMP không giữ chỗ cho nó khi tính _ScaleRatioC → bóng lệch được xa hơn.
            float shift = Mathf.Max(0f, dropPx - 0.5f * stroke);
            float shiftTexels = shift * pointSize / fontSize;
            float ratioC = (gs - 1f - faceDilate * (gs - 1f)) / gs;
            float maxShiftTexels = gs * ratioC;
            if (shiftTexels > maxShiftTexels) shiftTexels = maxShiftTexels;
            float offsetY = ratioC > 0f ? shiftTexels / (gs * ratioC) : 0f;

            mat.SetFloat(ShaderUtilities.ID_WeightBold, 0f);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, ToShader(color));
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, ToShader(color));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -offsetY);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            ShaderUtilities.UpdateShaderRatios(mat);

            float gotA = mat.GetFloat(ShaderUtilities.ID_ScaleRatio_A), gotC = mat.GetFloat(ShaderUtilities.ID_ScaleRatio_C);
            if (Mathf.Abs(gotA - ratioA) > 1e-3f || Mathf.Abs(gotC - ratioC) > 1e-3f)
            {
                Debug.LogError($"[{who}] {mat.name}: TMP tính _ScaleRatioA {gotA:0.###} / _ScaleRatioC {gotC:0.###}, " +
                               $"khác {ratioA:0.###} / {ratioC:0.###} đã tính — viền / bóng sẽ sai độ dày.");
                return false;
            }

            float gotDrop = 0.5f * stroke + shiftTexels * fontSize / pointSize;
            if (strokePx - stroke >= 0.25f || dropPx - gotDrop >= 0.25f)
                Debug.LogWarning($"[{who}] {mat.name} (chữ {fontSize:0.#}): atlas chỉ đủ chỗ cho viền {stroke:0.##} px / bóng {gotDrop:0.##} px " +
                                 $"(mockup {strokePx:0.##} / {dropPx:0.##} px).");
            EditorUtility.SetDirty(mat);
            return true;
        }

        /// <summary>Màu cho thuộc tính [HDR] của shader TMP: Unity không đổi sRGB → Linear cho loại này nên tự đổi khi dự án chạy Linear.</summary>
        private static Color ToShader(Color c) => PlayerSettings.colorSpace == ColorSpace.Linear ? c.linear : c;
    }
}
