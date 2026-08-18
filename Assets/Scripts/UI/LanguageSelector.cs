using UnityEngine;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class LanguageSelector : MonoBehaviour
{
    public TMP_Dropdown languageDropdown;

    public void ChangeLanguage(int index)
    {
        // 이벤트에서 받은 값 말고 Dropdown의 실제 현재 값을 다시 읽음
        int currentIndex = languageDropdown.value;

        Locale locale;

        if (currentIndex == 0)
        {
            locale = LocalizationSettings.AvailableLocales
                .GetLocale(new LocaleIdentifier("ko-KR"));
        }
        else
        {
            locale = LocalizationSettings.AvailableLocales
                .GetLocale(new LocaleIdentifier("en-US"));
        }

        if (locale != null)
        {
            LocalizationSettings.SelectedLocale = locale;

            Debug.Log("Dropdown 값: " + currentIndex);
            Debug.Log("현재 언어 변경됨: " + locale.LocaleName);
        }
    }
}