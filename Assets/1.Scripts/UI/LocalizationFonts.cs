using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 게임 폰트(Gmarket Sans)에 없는 일본어·중국어 글자를 Noto Sans로 대신 그리게 합니다.
/// </summary>
/// <remarks>
/// TMP 폰트 에셋은 실행 중에 만듭니다. 에셋 파일로 두면 플레이할 때마다 글자가 추가되어 git 변경으로 남기 때문입니다.
/// 같은 한자라도 일본어와 중국어의 모양이 달라, 지금 언어에 맞는 폰트를 먼저 찾도록 순서를 바꿉니다.
/// </remarks>
internal static class LocalizationFonts
{
    private const string JapanesePath = "Localization/Fonts/NotoSansJP-Medium";
    private const string ChinesePath = "Localization/Fonts/NotoSansSC-Medium";
    private const int SamplingPointSize = 64;
    private const int AtlasPadding = 7;
    private const int AtlasSize = 2048;

    private static TMP_FontAsset s_japanese;
    private static TMP_FontAsset s_chinese;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        Release();
        Application.quitting -= Release;
        Application.quitting += Release;
    }

    /// <summary>대체 폰트를 준비하고 <paramref name="language"/>에 맞는 폰트를 먼저 찾게 합니다.</summary>
    internal static void Apply(SettingsLanguage language)
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (s_japanese == null)
        {
            s_japanese = Create(JapanesePath);
        }

        if (s_chinese == null)
        {
            s_chinese = Create(ChinesePath);
        }

        List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets ?? new List<TMP_FontAsset>();
        RemoveOwnFonts(fallbacks);
        bool chineseFirst = language == SettingsLanguage.ChineseSimplified;
        AddIfReady(fallbacks, chineseFirst ? s_chinese : s_japanese);
        AddIfReady(fallbacks, chineseFirst ? s_japanese : s_chinese);
        TMP_Settings.fallbackFontAssets = fallbacks;

        // TMP는 대체 폰트에서 찾은 글자를 원래 폰트의 조회표에 기억합니다. 지우지 않으면 언어를 바꿔도 이전 언어의 한자 모양이 남습니다.
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (font != null && font != s_japanese && font != s_chinese && font.characterLookupTable != null)
            {
                font.ReadFontAssetDefinition();
            }
        }
    }

    private static TMP_FontAsset Create(string path)
    {
        Font source = Resources.Load<Font>(path);
        TMP_FontAsset font = source != null
            ? TMP_FontAsset.CreateFontAsset(source, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize)
            : null;
        if (font == null)
        {
            Debug.LogError($"[LocalizationFonts] '{path}' 폰트를 준비하지 못했습니다. 일부 글자가 네모로 보일 수 있습니다.");
            return null;
        }

        font.name = source.name;
        return font;
    }

    private static void AddIfReady(List<TMP_FontAsset> fallbacks, TMP_FontAsset font)
    {
        if (font != null)
        {
            fallbacks.Add(font);
        }
    }

    private static void RemoveOwnFonts(List<TMP_FontAsset> fallbacks)
    {
        fallbacks.RemoveAll(font => font == null || font == s_japanese || font == s_chinese);
    }

    /// <summary>TMP 설정 에셋에 실행 중에 만든 폰트가 남지 않게 뺍니다.</summary>
    private static void Release()
    {
        if (TMP_Settings.instance != null && TMP_Settings.fallbackFontAssets != null)
        {
            RemoveOwnFonts(TMP_Settings.fallbackFontAssets);
        }

        s_japanese = null;
        s_chinese = null;
    }
}
