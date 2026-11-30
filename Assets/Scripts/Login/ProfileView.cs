using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>
    /// Đặt tên lần đầu, mọi cách đăng nhập kể cả khách (HANDOFF Đăng nhập mục 5.6): pill "Đã đăng nhập bằng…", ô tên
    /// + xúc xắc gợi ý, dòng gợi ý (gõ xong 0,45 s mới hỏi máy chủ), ô tích đồng ý (mặc định chưa tích),
    /// BẮT ĐẦU CHƠI (luôn bấm được, mờ khi chưa đủ) → Hướng dẫn màn 1. Quy tắc tên dùng chung <see cref="NameRules"/>.
    /// </summary>
    public class ProfileView : LoginView
    {
        /// <summary>Danh sách gợi ý của nút xúc xắc (mục 5.6) — thêm tên ở đây.</summary>
        public static readonly string[] Suggestions =
        {
            "Capy Quýt", "Bánh Bao", "Xu Vàng 7", "Capy Lười", "Đậu Hũ", "Mít Tơ Capy", "Capy Búa Gỗ", "Quýt Nhỏ 22",
        };

        public TextMeshProUGUI providerText;
        public InputBox nameBox;
        public TextMeshProUGUI counter;
        public Button diceButton;
        public TextMeshProUGUI hint;
        [Tooltip("Dau tich xanh truoc \"Dung duoc ten nay\" — Baloo 2 khong co ky tu ✓")]
        public GameObject hintCheck;
        public Button agreeButton;
        public Image agreeBox;
        public Sprite agreeOn;
        public Sprite agreeOff;
        public GameObject agreeCheck;
        public Button termsLink;
        public Button privacyLink;
        public ActionButton startButton;
        public Button switchLink;

        private const float CheckDelay = 0.45f;

        private enum NameState { Empty, Invalid, Checking, Taken, Ok }

        private NameState state;
        private string error;
        private string checkedName;
        private int token;
        private float checkAt = -1f;
        private bool agreed;

        protected override void Wire()
        {
            nameBox.input.characterLimit = NameRules.MaxLength;
            nameBox.input.onValueChanged.AddListener(_ => OnTyped());
            diceButton.onClick.AddListener(Dice);
            agreeButton.onClick.AddListener(() => { agreed = !agreed; Refresh(); });
            termsLink.onClick.AddListener(() => LegalLinks.Open(LegalLinks.TermsUrl, "Điều khoản dịch vụ"));
            privacyLink.onClick.AddListener(() => LegalLinks.Open(LegalLinks.PrivacyUrl, "Chính sách bảo mật"));
            startButton.button.onClick.AddListener(Submit);
            switchLink.onClick.AddListener(SwitchAccount);
        }

        /// <summary><paramref name="suggested"/> hợp lệ theo quy tắc thì điền sẵn, không thì để trống.</summary>
        public void Begin(string suggested)
        {
            providerText.text = ProviderLine();
            agreed = false;
            string s = NameRules.Normalize(suggested);
            bool ok = s.Length <= NameRules.MaxLength && NameRules.Check(s, out _) == NameRules.Verdict.Valid;
            nameBox.Set(ok ? s : string.Empty);
            OnTyped();
        }

        private static string ProviderLine()
        {
            var links = GameServices.Account.Links;
            if (links.Count == 0) return "Tài khoản khách · chỉ lưu trên máy này";
            var l = links[0];
            switch (l.provider)
            {
                case AuthProvider.Google: return "Đã đăng nhập bằng Google · " + l.label;
                case AuthProvider.Facebook: return "Đã đăng nhập bằng Facebook";
                case AuthProvider.Apple: return "Đã đăng nhập bằng Apple · email ẩn";
                default: return "Đã tạo tài khoản bằng Email · " + l.label;
            }
        }

        private void OnTyped()
        {
            string raw = nameBox.Text;
            counter.text = raw.Length + "/" + NameRules.MaxLength;
            string name = NameRules.Normalize(raw);
            token++;
            checkedName = null;
            checkAt = -1f;
            var verdict = NameRules.Check(name, out error);
            if (verdict == NameRules.Verdict.Empty) state = NameState.Empty;
            else if (verdict == NameRules.Verdict.Invalid) state = NameState.Invalid;
            else
            {
                state = NameState.Checking;
                checkAt = Time.realtimeSinceStartup + CheckDelay;
            }
            Refresh();
        }

        private void Update()
        {
            if (checkAt < 0f || Time.realtimeSinceStartup < checkAt) return;
            checkAt = -1f;
            string name = NameRules.Normalize(nameBox.Text);
            int t = token;
            GameServices.Account.CheckName(name, taken =>
            {
                if (t != token || this == null) return;
                checkedName = name;
                state = taken ? NameState.Taken : NameState.Ok;
                Refresh();
            });
        }

        private void Refresh()
        {
            switch (state)
            {
                case NameState.Empty: Hint(NameRules.HintEmpty, MessageColors.Neutral, false); break;
                case NameState.Invalid: Hint(error, MessageColors.Error, false); break;
                case NameState.Checking: Hint("Đang kiểm tra tên…", MessageColors.Neutral, false); break;
                case NameState.Taken: Hint(NameRules.HintTaken, MessageColors.Error, false); break;
                default: Hint(NameRules.HintOk, MessageColors.Ok, true); break;
            }
            nameBox.SetError(state == NameState.Invalid || state == NameState.Taken);
            agreeBox.sprite = agreed ? agreeOn : agreeOff;
            agreeCheck.SetActive(agreed);
            startButton.SetDim(state != NameState.Ok || !agreed);
        }

        private void Hint(string text, Color color, bool check)
        {
            hint.text = text;
            hint.color = color;
            hintCheck.SetActive(check);
        }

        private void Dice()
        {
            string current = nameBox.Text;
            var pool = new System.Collections.Generic.List<string>();
            foreach (var s in Suggestions) if (s != current) pool.Add(s);
            if (pool.Count == 0) return;
            nameBox.input.text = pool[Random.Range(0, pool.Count)];   // gọi onValueChanged → kiểm tra như khi gõ
        }

        private void Submit()
        {
            if (screen.Busy) return;
            switch (state)
            {
                case NameState.Invalid:
                case NameState.Taken:
                    screen.Toast(hint.text);
                    return;
                case NameState.Checking:
                    screen.Toast("Đợi kiểm tra tên xong nhé");
                    return;
                case NameState.Empty:
                    screen.Toast("Đặt tên từ 3 đến 12 ký tự trước đã");
                    return;
            }
            if (!agreed) { screen.Toast("Hãy đồng ý Điều khoản và Chính sách bảo mật để bắt đầu"); return; }

            // Kiểm lại lúc bấm (mục 3.3): có thể có người vừa lấy tên này.
            string name = checkedName;
            screen.Run(startButton.label, "ĐANG TẠO NHÂN VẬT…", cb => GameServices.Account.CreateProfile(name, cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        screen.EnterGame(LoginDestination.Tutorial);
                        break;
                    case AuthStatus.NameTaken:
                        state = NameState.Taken;
                        Refresh();
                        break;
                    case AuthStatus.TooManyAttempts:
                        screen.Toast(AuthText.TooManyText);
                        break;
                    case AuthStatus.SessionExpired:
                    case AuthStatus.WrongCredentials:   // tài khoản không còn (UserNotFound)
                        GameServices.Account.Logout();
                        screen.ToHub("Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại nhé.");
                        break;
                    default:
                        screen.UnexpectedError("CreateProfile", r.status);
                        break;
                }
            });
        }

        private void SwitchAccount()
        {
            if (screen.Busy) return;
            GameServices.Account.Logout();
            screen.ToHub();
            screen.Toast("Đã thoát. Chọn cách đăng nhập khác nhé");
        }
    }
}
