using UnityEngine;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class LanguageSelector : MonoBehaviour
{
    // 여러 패널에 있는 언어 드롭다운들
    public TMP_Dropdown[] languageDropdowns;

    public void ChangeLanguage(int index)
    {
        Locale locale;

        if (index == 0)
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

            // 모든 드롭다운 값을 똑같이 맞춤
            foreach (TMP_Dropdown dropdown in languageDropdowns)
            {
                if (dropdown != null)
                {
                    dropdown.SetValueWithoutNotify(index);
                }
            }

            Debug.Log("현재 언어 변경됨: " + locale.LocaleName);
        }
    }
}