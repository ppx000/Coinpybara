using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Khối lập phương bo tròn cạnh và góc. Hình xúc xắc (ThrowPieceSkin, có UV atlas) và khối va chạm lúc bake
    /// (DiceThrowPlanner, MeshCollider lồi) dựng từ cùng một hàm, nên lúc xúc xắc chống trên cạnh / góc thì
    /// hình vẫn chạm đúng mặt bàn, không hở.
    ///
    /// Mỗi mặt là một lưới phẳng của khối vuông, rồi đẩy các đỉnh vùng mép ra mặt cầu / mặt trụ bán kính
    /// <c>radius</c>. Phần giữa mặt giữ nguyên toạ độ và UV của khối vuông, nên ảnh mặt không co lại. Dải bo
    /// lấy phần mép ngoài của ô ảnh.
    /// </summary>
    public static class RoundedCubeMesh
    {
        /// <summary>Mỗi mặt gánh nửa cung bo (45°), chia bấy nhiêu đoạn — cả cung 90° gấp đôi.</summary>
        public const int HalfArcSegments = 2;

        /// <param name="faceUv">
        /// Ô UV của từng mặt theo số chấm (phần tử 0 = mặt 1), pháp tuyến theo DiceThrowPlanner.FaceNormal. Null
        /// thì không ghi UV (khối va chạm).
        /// </param>
        public static void Fill(Mesh mesh, float size, float radius, Rect[] faceUv = null)
        {
            float half = size * 0.5f;
            float r = Mathf.Clamp(radius, 0f, half);
            float core = half - r;

            // Toạ độ lưới dọc một trục của mặt: −half … −core | core … half. Trong dải bo, x = core + r·tan(φ)
            // với φ chia đều 0–45°, để các đỉnh rải đều trên cung chứ không dồn về một đầu.
            int m = HalfArcSegments;
            int n = 2 * (m + 1);
            var line = new float[n];
            for (int k = 0; k <= m; k++)
            {
                float x = core + r * Mathf.Tan(Mathf.PI * 0.25f * k / m);
                line[m - k] = -x;
                line[m + 1 + k] = x;
            }

            var verts = new Vector3[6 * n * n];
            var normals = new Vector3[verts.Length];
            var uvs = (faceUv != null) ? new Vector2[verts.Length] : null;
            var tris = new int[6 * (n - 1) * (n - 1) * 6];
            int t = 0;

            for (int value = 1; value <= 6; value++)
            {
                Vector3 fn = DiceThrowPlanner.FaceNormal(value);
                // Mặt đứng lấy +Y làm chiều lên, mặt trên / dưới lấy +Z — ảnh nhìn từ ngoài vào không bị lật gương.
                Vector3 up = (Mathf.Abs(fn.y) > 0.5f) ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(fn, up);
                int baseIndex = (value - 1) * n * n;

                for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    Vector3 flat = fn * half + right * line[i] + up * line[j];
                    var inner = new Vector3(Mathf.Clamp(flat.x, -core, core), Mathf.Clamp(flat.y, -core, core),
                                            Mathf.Clamp(flat.z, -core, core));
                    Vector3 d = flat - inner;
                    Vector3 dir = (d.sqrMagnitude > 1e-12f) ? d.normalized : fn;

                    int v = baseIndex + i * n + j;
                    verts[v] = inner + dir * r;
                    normals[v] = dir;
                    if (uvs != null)
                    {
                        var cell = faceUv[value - 1];
                        uvs[v] = new Vector2(cell.xMin + cell.width * (line[i] / size + 0.5f),
                                             cell.yMin + cell.height * (line[j] / size + 0.5f));
                    }
                }

                // Unity coi mặt trước là mặt có đỉnh xếp theo chiều kim đồng hồ khi nhìn vào.
                for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < n - 1; j++)
                {
                    int a = baseIndex + i * n + j;   // (i, j)
                    int b = a + 1;                   // (i, j+1)
                    int c = a + n + 1;               // (i+1, j+1)
                    int e = a + n;                   // (i+1, j)
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = e;
                }
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.normals = normals;
            if (uvs != null) mesh.uv = uvs;
            mesh.triangles = tris;
            if (uvs != null) mesh.RecalculateTangents();   // normal map cần tangent
            mesh.RecalculateBounds();
        }
    }
}
