using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Coinpybara.Account
{
    /// <summary>
    /// Quy tắc tên người chơi (HANDOFF Cài đặt mục 3.6a) dùng chung cho hộp Đổi tên và màn Đặt tên lần đầu.
    /// Xét trên tên đã bỏ khoảng trắng đầu / cuối và chuẩn hoá NFC. Kiểm tra trùng tên là việc của máy chủ.
    /// Chỉ chữ, số, khoảng trắng — nên dấu &lt; &gt; (thẻ chữ của TextMeshPro) không bao giờ lọt vào tên.
    /// Đợt 6 (30/11/2026): tên có từ cấm → "Tên có từ không phù hợp", không lưu được.
    /// </summary>
    public static class NameRules
    {
        public const int MaxLength = 12;
        public const int MinLength = 3;

        public const string HintEmpty = "Từ 3 đến 12 ký tự: chữ, số và khoảng trắng";
        public const string HintTaken = "Tên này đã có người dùng";
        public const string HintOk = "Dùng được tên này";
        public const string HintBanned = "Tên có từ không phù hợp";

        public enum Verdict { Empty, Invalid, Valid }

        private static readonly Regex Allowed = new Regex(@"^[\p{L}\p{N} ]+$");

        /// <summary>Bàn phím có thể gõ chữ có dấu dạng tổ hợp (chữ + dấu rời) — gộp lại trước khi xét.</summary>
        public static string Normalize(string raw) => (raw ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);

        /// <summary>Xét theo thứ tự của bảng mục 3.6a, rồi tới từ cấm. <paramref name="error"/> = câu báo khi Invalid.</summary>
        public static Verdict Check(string name, out string error)
        {
            error = null;
            if (name.Length == 0) return Verdict.Empty;
            if (name.Length < MinLength) error = "Tên cần ít nhất 3 ký tự";
            else if (name.IndexOf('<') >= 0 || name.IndexOf('>') >= 0 || !Allowed.IsMatch(name)) error = "Chỉ dùng chữ, số và khoảng trắng";
            else if (name.Contains("  ")) error = "Không dùng hai khoảng trắng liền nhau";
            else if (HasBannedWord(name)) error = HintBanned;
            return error != null ? Verdict.Invalid : Verdict.Valid;
        }

        // ============================================================
        //  TỪ CẤM
        // ============================================================

        /// <summary>
        /// Danh sách từ cấm — CHÉP từ <c>Server/worker/src/game/chatFilter.ts</c> (BANNED, lọc chat). HAI NƠI PHẢI GIỮ KHỚP:
        /// sửa danh sách bên máy chủ thì chép lại vào đây (và ngược lại). Cách ghi giống hệt bên đó: viết thường; nhiều từ cách
        /// nhau dấu cách = cụm từ đứng liền nhau; kết thúc bằng * = mọi từ BẮT ĐẦU bằng phần trước *. Chỉ so trọn từ.
        /// </summary>
        private static readonly string[] Banned =
        {
            // Tiếng Việt có dấu
            "địt", "đụ", "đéo", "lồn", "buồi", "cặc", "đĩ", "đù má", "đù mé", "đụ má", "địt mẹ", "địt con mẹ", "con cặc",
            "óc chó", "mất dạy",
            // Tiếng Việt không dấu / viết tắt
            "dit", "dit me", "dit con me", "du ma", "du me", "dm", "dmm", "đm", "đmm", "dcm", "đcm", "dcmm", "đcmm",
            "vcl", "vkl", "vl", "vcc", "clgt", "cmm", "cmnr", "oc cho", "mat day", "loz",
            // Tiếng Anh
            "fuck*", "motherfuck*", "shit*", "bitch*", "cunt*", "asshole*", "bastard*", "dick", "dickhead*", "pussy",
            "slut*", "whore*", "nigger*", "nigga*", "faggot*", "wtf",
        };

        private struct Pattern
        {
            public string[] words;
            public bool prefix;
        }

        private static readonly List<Pattern> Patterns = BuildPatterns();
        private static readonly Regex Word = new Regex(@"[\p{L}\p{N}]+");

        private static List<Pattern> BuildPatterns()
        {
            var list = new List<Pattern>();
            foreach (string raw in Banned)
            {
                string e = raw.Normalize(NormalizationForm.FormC).ToLowerInvariant().Trim();
                if (e.Length == 0) continue;
                bool prefix = e.EndsWith("*");
                if (prefix) e = e.Substring(0, e.Length - 1);
                list.Add(new Pattern { words = Regex.Split(e.Trim(), @"\s+"), prefix = prefix });
            }
            return list;
        }

        /// <summary>Tên có từ / cụm từ cấm (so trọn từ, như filterChat của máy chủ).</summary>
        public static bool HasBannedWord(string name)
        {
            var words = new List<string>();
            foreach (Match m in Word.Matches(name.Normalize(NormalizationForm.FormC))) words.Add(m.Value.ToLowerInvariant());
            for (int i = 0; i < words.Count; i++)
                foreach (var p in Patterns)
                {
                    int n = p.words.Length;
                    if (i + n > words.Count) continue;
                    bool ok = true;
                    for (int k = 0; k < n && ok; k++)
                    {
                        bool last = k == n - 1;
                        ok = last && p.prefix ? words[i + k].StartsWith(p.words[k], System.StringComparison.Ordinal) : words[i + k] == p.words[k];
                    }
                    if (ok) return true;
                }
            return false;
        }
    }
}
