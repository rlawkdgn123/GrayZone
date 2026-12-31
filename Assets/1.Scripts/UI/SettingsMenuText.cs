using System.Collections.Generic;
using TMPro;

/// <summary>런타임 설정 화면의 번역 문구와 현재 화면의 텍스트를 연결합니다. 일본어·중국어 문구는 <see cref="LocalizationTable"/>에서 읽습니다.</summary>
internal sealed class SettingsMenuText
{
    private static readonly Dictionary<string, string> English = new()
    {
        ["이어서 하기"] = "Resume",
        ["설정"] = "Settings",
        ["타이틀로 돌아가기"] = "Return to Title",
        ["비디오"] = "Video",
        ["오디오"] = "Audio",
        ["전투"] = "Combat",
        ["기타"] = "Other",
        ["언어"] = "Language",
        ["난이도 선택"] = "Select Difficulty",
        ["보통"] = "Normal",
        ["어려움"] = "Hard",
        ["적당한 긴장감 속에서\n도전을 즐길 수 있습니다."] = "A balanced challenge.\nStay on your toes.",
        ["한층 까다로운 도전으로\n실력을 시험할 수 있습니다."] = "A tougher challenge.\nTest your skills.",
        ["되돌리기"] = "Revert",
        ["변경사항 저장"] = "Save",
        ["뒤로가기"] = "Back",
        ["돌아가기"] = "Back",
        ["데모용 초기화"] = "Demo Reset",
        ["타이틀로 돌아갈 때 비디오 설정을 유지하고 설정과 진행을 초기화합니다. 시연용입니다."] = "Resets settings and progress on return to the title screen while keeping video settings. For demos.",
        ["설정 초기화"] = "Reset Settings",
        ["저장 초기화"] = "Reset Saves",
        ["전체 초기화"] = "Reset All",
        ["모든 설정을 초기화하시겠습니까?"] = "Reset settings to defaults?",
        ["모든 저장내역을 초기화하시겠습니까?"] = "Delete all saved games?",
        ["모든 설정과 저장내역을 초기화하시겠습니까?"] = "Reset settings and delete all saved games?",
        ["저장 초기화: 게임 저장 내역(자동 저장 포함)을 지워 처음 게임을 시작하는 상태로 만듭니다. 설정은 그대로입니다."] = "Reset Saves: Deletes all saved games, including autosaves. Keeps your settings.",
        ["전체 초기화: 설정 초기화와 저장 초기화를 함께 진행합니다."] = "Reset All: Resets settings and deletes all saved games.",
        ["저장이 되지 않았습니다. 저장 하시겠습니까?"] = "Save your changes before leaving?",
        ["저장하기"] = "Save",
        ["나가기"] = "Discard",
        ["초기화"] = "Reset",
        ["예"] = "Yes",
        ["아니오"] = "No",
        ["모니터"] = "Monitor",
        ["모니터가 하나뿐이면 바꿀 수 없습니다."] = "Only one monitor is available.",
        ["해상도"] = "Resolution",
        ["주사율은 전체 화면에서만 그대로 적용됩니다."] = "Refresh rate applies in exclusive fullscreen only.",
        ["화면 모드"] = "Display Mode",
        ["전체 화면"] = "Fullscreen",
        ["테두리 없는 전체 화면"] = "Borderless Fullscreen",
        ["창 모드"] = "Windowed",
        ["수직 동기화"] = "VSync",
        ["수직 동기화가 켜져 있으면 모니터 주사율을 따릅니다."] = "VSync uses the monitor's refresh rate.",
        ["최대 프레임 제한"] = "Frame Rate Limit",
        ["사용자 지정"] = "Custom",
        ["제한 없음"] = "Unlimited",
        ["모니터 해상도"] = "Desktop",
        ["전투 일반"] = "General",
        ["캐릭터 조준선"] = "Unit Reticle",
        ["투척물 조준선"] = "Throwables",
        ["마우스 감도"] = "Mouse Sensitivity",
        ["카메라 킥 사용"] = "Camera Kick",
        ["끄면 사격 시 카메라 롤·FOV 시각 효과를 표시하지 않습니다."] = "Turn off to disable camera roll and FOV effects when firing.",
        ["조준(ADS) 토글"] = "Toggle ADS",
        ["켜면 우클릭을 한 번 눌러 조준하고, 다시 누르면 풉니다. 끄면 누르고 있는 동안만 조준합니다."] = "Right-click to toggle aiming. Turn off to hold right-click to aim.",
        ["전체 음량"] = "Master Volume",
        ["배경음"] = "Music",
        ["효과음"] = "Sound Effects",
        ["캐릭터마다 따로 저장되며, 조작 캐릭터를 바꾸면 그 캐릭터의 조준선으로 바뀝니다."] = "Each character has a separate crosshair. It changes when you switch characters.",
        ["캐릭터"] = "Character",
        ["조준선 커스텀"] = "Crosshair Style",
        ["동적 크로스헤어 사용"] = "Dynamic Reticle",
        ["반동·조준에 따라 벌어지고 줄어듭니다."] = "Expands and contracts with recoil and aiming.",
        ["투척물 커스텀"] = "Throwable Style",
        ["내부 (중앙)"] = "Inner",
        ["외부 (주변)"] = "Outer",
        ["비조준"] = "Hip Fire",
        ["조준 (ADS)"] = "ADS",
        ["전투 씬에서만 조준선을 설정할 수 있습니다."] = "Crosshair settings are only available in combat scenes.",
        ["기본값으로 설정"] = "Restore Defaults",
        ["이 캐릭터 기본값으로 설정"] = "Restore Defaults",
        ["없음"] = "None",
        ["점"] = "Dot",
        ["원형"] = "Circle",
        ["둥근 십자"] = "Round +",
        ["사각 십자"] = "Square",
        ["모양"] = "Shape",
        ["점 크기"] = "Dot Size",
        ["원 크기"] = "Circle Size",
        ["원 두께"] = "Circle Stroke",
        ["색상"] = "Fill Color",
        ["테두리 두께"] = "Outline Width",
        ["테두리 색"] = "Outline Color",
        ["색상 불투명도"] = "Fill Opacity",
        ["테두리 불투명도"] = "Outline Alpha",
        ["중앙 간격"] = "Center Gap",
        ["선 길이"] = "Line Length",
        ["선 두께"] = "Line Width",
        ["모서리 둥글기"] = "Corner Radius",
        ["조준선 미리보기"] = "Crosshair Preview",
        ["모든 캐릭터 공용"] = "All Characters",
        ["게임 화면과 같은 크기입니다."] = "Shown at actual size.",
        ["게임 화면과 같은 크기입니다. 쏘지 않을 때 모습이며 반동·조준에 따라 움직입니다."] = "Actual size at rest. Changes with recoil and aiming.",
        ["게임 화면과 같은 크기입니다. 조준 중에는 항상 이 모습입니다."] = "Actual size while aiming.",
        ["게임 화면과 같은 크기입니다. 비조준 중에는 항상 이 모습입니다."] = "Actual size when hip firing.",
        ["나린"] = "Narin",
        ["청솔"] = "Cheongsol",
        ["서하"] = "Seoha",
        ["설정 초기화: 비디오·오디오·전투·조준선 설정을 처음 값으로 되돌리고 바로 저장합니다. 언어는 유지됩니다."] = "Reset Settings: Restores and saves default video, audio, combat, and crosshair settings. Keeps your language.",
        [DemoTitleReset.ConfirmMessage] = "Reset demo settings and saves while keeping video settings?",
    };

    private readonly List<(TMP_Text Label, string Korean)> m_labels = new();

    public SettingsLanguage Language { get; private set; }

    /// <summary>지정한 언어의 문구입니다. 일본어·중국어 번역이 없으면 영어, 영어도 없으면 한국어 원문을 돌려줍니다.</summary>
    private static string In(SettingsLanguage language, string korean)
    {
        if (language == SettingsLanguage.Korean || string.IsNullOrEmpty(korean))
        {
            return korean;
        }

        if (LocalizationTable.TryGetMenu(language, LocalizationTable.NormalizeKey(korean), out string value))
        {
            return value;
        }

        return English.TryGetValue(korean, out string english) ? english : korean;
    }

    public string Translate(string korean)
    {
        return In(Language, korean);
    }

    public void Bind(TMP_Text label, string korean)
    {
        if (English.ContainsKey(korean))
        {
            m_labels.Add((label, korean));
        }

        label.text = Translate(korean);
    }

    public bool SetLanguage(SettingsLanguage language)
    {
        if (Language == language)
        {
            return false;
        }

        Language = language;
        m_labels.RemoveAll(entry => entry.Label == null);
        foreach (var entry in m_labels)
        {
            entry.Label.text = Translate(entry.Korean);
        }

        return true;
    }
}
