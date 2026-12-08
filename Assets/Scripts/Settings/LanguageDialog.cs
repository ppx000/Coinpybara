using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Hộp NGÔN NGỮ 640×500 (HANDOFF Cài đặt mục 3.6 c): danh sách lấy từ <see cref="SettingsService.Languages"/>,
    /// ngôn ngữ chưa có bản dịch ghi "Sắp ra mắt", mờ, không bấm được. Chọn là lưu ngay (chưa có hệ thống dịch).
    /// </summary>
    public class LanguageDialog : MonoBehaviour
    {
        public GameObject root;
        public RectTransform list;
        public LanguageRow rowTemplate;
        public Button doneButton;

        /// <summary>Đã đổi ngôn ngữ (ô chọn ở tab Chung ghi lại tên).</summary>
        public event Action Changed;

        private readonly List<LanguageRow> rows = new List<LanguageRow>();

        private void Awake()
        {
            doneButton.onClick.AddListener(Hide);
            rowTemplate.gameObject.SetActive(false);
        }

        public void Show()
        {
            root.SetActive(true);
            if (rows.Count == 0)
                foreach (var lang in SettingsService.Languages)
                {
                    var row = Instantiate(rowTemplate, list);
                    row.name = "Dong_" + lang.code;
                    row.gameObject.SetActive(true);
                    string code = lang.code;
                    row.button.onClick.AddListener(() => Pick(code));
                    rows.Add(row);
                }
            Refresh();
        }

        public void Hide() => root.SetActive(false);

        private void Pick(string code)
        {
            if (code == SettingsService.Language) return;
            SettingsService.Language = code;
            Refresh();
            Changed?.Invoke();
        }

        private void Refresh()
        {
            string current = SettingsService.Language;
            for (int i = 0; i < rows.Count; i++)
            {
                var lang = SettingsService.Languages[i];
                bool on = lang.code == current;
                rows[i].Bind(lang.name, on ? "Đang dùng" : lang.available ? string.Empty : "Sắp ra mắt", on, lang.available);
            }
        }
    }
}
