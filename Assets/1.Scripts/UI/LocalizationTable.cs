using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// 일본어·중국어 번역표를 <c>Resources/Localization</c>의 JSON에서 읽습니다.
/// </summary>
/// <remarks>
/// 키는 한국어 원문이고, 줄바꿈과 이어진 공백은 공백 하나로 줄여 비교합니다. 같은 한국어라도 설정 화면과 게임 화면의 뜻이
/// 다를 수 있어("나가기": 저장하지 않고 닫기 / 게임 종료) 표를 menu와 gameplay로 나눕니다.
/// 영어는 <see cref="SettingsMenuText"/>와 <see cref="GameplayTextLocalization"/> 코드 안의 표를 씁니다.
/// </remarks>
internal sealed class LocalizationTable
{
    private const string ResourceFolder = "Localization/";
    private static readonly Regex Whitespace = new(@"\s+");
    private static readonly Dictionary<SettingsLanguage, LocalizationTable> Loaded = new();

    private readonly Dictionary<string, string> m_gameplay = new();
    private readonly Dictionary<string, string> m_menu = new();
    private readonly List<string> m_formats = new();

    /// <summary>설정 화면 드롭다운에 표시할 이름입니다. 순서는 <see cref="SettingsLanguage"/> 값과 같습니다.</summary>
    internal static readonly string[] DisplayNames = { "한국어", "English", "日本語", "简体中文" };

    /// <summary>저장 파일에 알 수 없는 값이 있으면 한국어로 바꿉니다.</summary>
    internal static SettingsLanguage Validate(SettingsLanguage language)
    {
        return System.Enum.IsDefined(typeof(SettingsLanguage), language) ? language : SettingsLanguage.Korean;
    }

    internal static string NormalizeKey(string text)
    {
        return Whitespace.Replace(text.Trim(), " ");
    }

    internal static bool TryGetGameplay(SettingsLanguage language, string key, out string value)
    {
        value = null;
        return Get(language) is LocalizationTable table && table.m_gameplay.TryGetValue(key, out value);
    }

    internal static bool TryGetMenu(SettingsLanguage language, string key, out string value)
    {
        value = null;
        return Get(language) is LocalizationTable table && table.m_menu.TryGetValue(key, out value);
    }

    /// <summary>숫자가 들어가는 문구의 번역 틀입니다. 순서는 <see cref="GameplayTextLocalization"/>의 Formats와 같습니다.</summary>
    internal static bool TryGetFormat(SettingsLanguage language, int index, out string value)
    {
        LocalizationTable table = Get(language);
        bool found = table != null && index < table.m_formats.Count;
        value = found ? table.m_formats[index] : null;
        return found;
    }

    private static LocalizationTable Get(SettingsLanguage language)
    {
        string fileName = language switch
        {
            SettingsLanguage.Japanese => "ja",
            SettingsLanguage.ChineseSimplified => "zh-Hans",
            _ => null,
        };
        if (fileName == null)
        {
            return null;
        }

        if (Loaded.TryGetValue(language, out LocalizationTable table))
        {
            return table;
        }

        table = new LocalizationTable();
        Loaded[language] = table;
        TextAsset asset = Resources.Load<TextAsset>(ResourceFolder + fileName);
        if (asset == null)
        {
            Debug.LogError($"[LocalizationTable] 번역표 '{ResourceFolder}{fileName}'을 찾지 못해 영어로 표시합니다.");
            return table;
        }

        try
        {
            JObject root = JObject.Parse(asset.text);
            Read(root["gameplay"], table.m_gameplay);
            Read(root["menu"], table.m_menu);
            if (root["formats"] is JArray formats)
            {
                table.m_formats.AddRange(formats.Values<string>());
            }
        }
        catch (System.Exception error)
        {
            Debug.LogError($"[LocalizationTable] 번역표 '{fileName}'을 읽지 못했습니다: {error.Message}");
        }

        return table;
    }

    private static void Read(JToken source, Dictionary<string, string> target)
    {
        if (source is not JObject entries)
        {
            return;
        }

        foreach (JProperty entry in entries.Properties())
        {
            target[NormalizeKey(entry.Name)] = entry.Value.Value<string>();
        }
    }
}
