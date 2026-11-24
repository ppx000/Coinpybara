using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Đọc thuộc tính d của path SVG (M L H V C S A Z, chữ thường = toạ độ tương đối) thành các đường gấp khúc,
    /// để FigmaSkin.Lines vẽ nét icon chép từ mockup. Cung (A) và Bézier (C) được chia nhỏ thành đoạn thẳng.
    /// Toạ độ giữ nguyên hệ SVG (y hướng xuống), nhân <c>scale</c> rồi cộng <c>offset</c>.
    /// </summary>
    internal static class SvgPath
    {
        private const int CurveSteps = 16;

        internal static Vector2[][] Parse(string d, float scale, Vector2 offset)
        {
            var result = new List<Vector2[]>();
            var cur = new List<Vector2>();
            var tokens = Tokenize(d);
            int i = 0;
            char cmd = 'M';
            Vector2 p = Vector2.zero, start = Vector2.zero;
            Vector2? lastC2 = null;   // điểm điều khiển thứ hai của lệnh C/S vừa vẽ — S lấy đối xứng qua điểm hiện tại

            void Flush()
            {
                if (cur.Count > 0)
                {
                    if (cur.Count == 1) cur.Add(cur[0]);   // "h.01" / điểm đơn → chấm tròn
                    var arr = new Vector2[cur.Count];
                    for (int k = 0; k < cur.Count; k++) arr[k] = cur[k] * scale + offset;
                    result.Add(arr);
                }
                cur = new List<Vector2>();
            }

            float Num() => float.Parse(tokens[i++], CultureInfo.InvariantCulture);

            while (i < tokens.Count)
            {
                int before = i;
                if (IsCommand(tokens[i])) cmd = tokens[i++][0];
                bool rel = char.IsLower(cmd);
                Vector2 o = rel ? p : Vector2.zero;
                char up = char.ToUpperInvariant(cmd);
                if (up != 'M' && up != 'Z' && cur.Count == 0) cur.Add(p);   // vẽ tiếp sau Z mà không có M
                Vector2? prevC2 = lastC2;
                lastC2 = null;
                switch (up)
                {
                    case 'M':
                        Flush();
                        p = o + new Vector2(Num(), Num());
                        start = p;
                        cur.Add(p);
                        cmd = rel ? 'l' : 'L';   // các cặp số tiếp theo là L
                        break;
                    case 'L':
                        p = o + new Vector2(Num(), Num());
                        cur.Add(p);
                        break;
                    case 'H':
                        p = new Vector2((rel ? p.x : 0f) + Num(), p.y);
                        cur.Add(p);
                        break;
                    case 'V':
                        p = new Vector2(p.x, (rel ? p.y : 0f) + Num());
                        cur.Add(p);
                        break;
                    case 'C':
                    case 'S':
                    {
                        // S: điểm điều khiển đầu = đối xứng của điểm điều khiển cuối lệnh C/S trước qua p (không có thì = p).
                        var c1 = up == 'S' ? (prevC2.HasValue ? 2f * p - prevC2.Value : p) : o + new Vector2(Num(), Num());
                        var c2 = o + new Vector2(Num(), Num());
                        var e = o + new Vector2(Num(), Num());
                        for (int s = 1; s <= CurveSteps; s++)
                        {
                            float t = s / (float)CurveSteps, u = 1f - t;
                            cur.Add(u * u * u * p + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * e);
                        }
                        p = e;
                        lastC2 = c2;
                        break;
                    }
                    case 'A':
                    {
                        float rx = Num(), ry = Num(), rotDeg = Num();
                        bool large = Num() != 0f, sweep = Num() != 0f;
                        var e = o + new Vector2(Num(), Num());
                        Arc(cur, p, e, rx, ry, rotDeg, large, sweep);
                        p = e;
                        break;
                    }
                    case 'Z':
                        if (cur.Count > 0) cur.Add(start);
                        p = start;
                        Flush();
                        break;
                    default:
                        Debug.LogError($"[SvgPath] Lệnh \"{cmd}\" chưa hỗ trợ trong \"{d}\".");
                        return result.ToArray();
                }
                if (i == before) { Debug.LogError($"[SvgPath] Không đọc được \"{d}\" ở token {i}."); break; }
            }
            Flush();
            return result.ToArray();
        }

        /// <summary>Cung elip SVG (tham số điểm đầu-cuối) → chia đoạn, chuyển sang tham số tâm theo chuẩn SVG F.6.5.</summary>
        private static void Arc(List<Vector2> pts, Vector2 p0, Vector2 p1, float rx, float ry, float rotDeg, bool large, bool sweep)
        {
            if (rx == 0f || ry == 0f || p0 == p1) { pts.Add(p1); return; }
            rx = Mathf.Abs(rx); ry = Mathf.Abs(ry);
            float phi = rotDeg * Mathf.Deg2Rad, cos = Mathf.Cos(phi), sin = Mathf.Sin(phi);
            Vector2 h = (p0 - p1) * 0.5f;
            float x1 = cos * h.x + sin * h.y, y1 = -sin * h.x + cos * h.y;
            float lambda = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry);
            if (lambda > 1f) { float s = Mathf.Sqrt(lambda); rx *= s; ry *= s; }
            float num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
            float den = rx * rx * y1 * y1 + ry * ry * x1 * x1;
            float coef = Mathf.Sqrt(Mathf.Max(0f, num / den)) * (large == sweep ? -1f : 1f);
            float cx1 = coef * rx * y1 / ry, cy1 = -coef * ry * x1 / rx;
            Vector2 mid = (p0 + p1) * 0.5f;
            Vector2 c = new Vector2(cos * cx1 - sin * cy1, sin * cx1 + cos * cy1) + mid;
            float a0 = Mathf.Atan2((y1 - cy1) / ry, (x1 - cx1) / rx);
            float a1 = Mathf.Atan2((-y1 - cy1) / ry, (-x1 - cx1) / rx);
            float da = a1 - a0;
            if (sweep && da < 0f) da += 2f * Mathf.PI;
            if (!sweep && da > 0f) da -= 2f * Mathf.PI;
            int steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(da) / (Mathf.PI * 2f) * 48f));
            for (int s = 1; s <= steps; s++)
            {
                float a = a0 + da * s / steps;
                float ex = rx * Mathf.Cos(a), ey = ry * Mathf.Sin(a);
                pts.Add(new Vector2(cos * ex - sin * ey + c.x, sin * ex + cos * ey + c.y));
            }
        }

        private static bool IsCommand(string t) => t.Length == 1 && char.IsLetter(t[0]);

        /// <summary>Tách lệnh + số ("a.6.6 0 1 0 1.2 0", "-3-3", "1.4v.4" đều đúng).</summary>
        private static List<string> Tokenize(string d)
        {
            var list = new List<string>();
            int i = 0;
            while (i < d.Length)
            {
                char ch = d[i];
                if (char.IsLetter(ch) && ch != 'e' && ch != 'E') { list.Add(ch.ToString()); i++; continue; }
                if (ch == ',' || char.IsWhiteSpace(ch)) { i++; continue; }
                int s = i;
                if (ch == '-' || ch == '+') i++;
                bool dot = false;
                while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot)))
                {
                    if (d[i] == '.') dot = true;
                    i++;
                }
                if (i < d.Length && (d[i] == 'e' || d[i] == 'E'))
                {
                    i++;
                    if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++;
                    while (i < d.Length && char.IsDigit(d[i])) i++;
                }
                if (i == s) { i++; continue; }   // ký tự lạ
                list.Add(d.Substring(s, i - s));
            }
            return list;
        }
    }
}
