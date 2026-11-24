using System.Collections;
using TMPro;
using UnityEngine;

namespace Coinpybara.Settings
{
    /// <summary>Thông báo nhanh trên mọi hộp của pop-up Cài đặt (HANDOFF mục 3.7): pill navy viền vàng, tự ẩn sau 2 giây.</summary>
    public class SettingsToast : MonoBehaviour
    {
        public GameObject pill;
        public TextMeshProUGUI text;
        public float seconds = 2f;

        private Coroutine routine;

        public void Show(string message)
        {
            if (routine != null) StopCoroutine(routine);
            text.text = message;
            pill.SetActive(true);
            pill.transform.SetAsLastSibling();
            routine = StartCoroutine(HideLater());
        }

        public void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            pill.SetActive(false);
        }

        private IEnumerator HideLater()
        {
            yield return new WaitForSecondsRealtime(seconds);
            pill.SetActive(false);
            routine = null;
        }
    }
}
