using System.Text;
using System.Text.RegularExpressions;

namespace Coinpybara.Account
{
    /// <summary>
    /// Quy tắc tên người chơi (HANDOFF Cài đặt mục 3.6a) dùng chung cho hộp Đổi tên và màn Đặt tên lần đầu.
    /// Xét trên tên đã bỏ khoảng trắng đầu / cuối và chuẩn hoá NFC. Kiểm tra trùng tên là việc của máy chủ.
    /// </summary>
    public static class NameRules
    {
        public const int MaxLength = 12;
        public const int MinLength = 3;

        public const string HintEmpty = "Từ 3 đến 12 ký tự: chữ, số và khoảng trắng";
        public const string HintTaken = "Tên này đã có người dùng";
        public const string HintOk = "Dùng được tên này";

        public enum Verdict { Empty, Invalid, Valid }

        private static readonly Regex Allowed = new Regex(@"^[\p{L}\p{N} ]+$");

        /// <summary>Bàn phím có thể gõ chữ có dấu dạng tổ hợp (chữ + dấu rời) — gộp lại trước khi xét.</summary>
        public static string Normalize(string raw) => (raw ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);

        /// <summary>Xét theo thứ tự của bảng mục 3.6a. <paramref name="error"/> = câu báo khi Invalid.</summary>
        public static Verdict Check(string name, out string error)
        {
            error = null;
            if (name.Length == 0) return Verdict.Empty;
            if (name.Length < MinLength) error = "Tên cần ít nhất 3 ký tự";
            else if (!Allowed.IsMatch(name)) error = "Chỉ dùng chữ, số và khoảng trắng";
            else if (name.Contains("  ")) error = "Không dùng hai khoảng trắng liền nhau";
            return error != null ? Verdict.Invalid : Verdict.Valid;
        }
    }
}
