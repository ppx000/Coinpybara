using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Vật liệu ánh lấp lánh của thẻ (Assets/Materials/UI/CardFoil.mat, CardSheen.mat) — tạo nếu chưa có, trả về bản đã có.
    /// Chạy lại không ghi đè giá trị user đã chỉnh trên .mat. Không tìm thấy shader => Debug.LogError + trả null.
    /// </summary>
    internal static class CardFoilAssets
    {
        const string Folder = "Assets/Materials/UI";

        internal static Material FoilMaterial() => Get("Coinpybara/UI/CardFoil", "CardFoil");
        internal static Material SheenMaterial() => Get("Coinpybara/UI/CardSheen", "CardSheen");

        static Material Get(string shaderName, string file)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[CardFoilAssets] Không tìm thấy shader '" + shaderName + "' (Assets/Shaders/UI/" + file + ".shader) — " +
                               "kiểm shader đã import / không có lỗi biên dịch.");
                return null;
            }

            string path = Folder + "/" + file + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                if (mat.shader != shader)
                {
                    mat.shader = shader;
                    EditorUtility.SetDirty(mat);
                    AssetDatabase.SaveAssets();
                }
                return mat;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Materials", "UI");

            mat = new Material(shader) { name = file };
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
