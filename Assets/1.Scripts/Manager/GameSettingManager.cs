using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;

public class GameSettingManager : MonoBehaviour
{
    [System.Serializable]
    public class SettingSnapshot
    {
        public int gameplaySettingsVersion = 1;
        public int width = 1920;
        public int height = 1080;
        public bool fullscreen = true;
        // UnityEngine.FullScreenMode 값입니다. -1이면 fullscreen 값으로 정합니다(이 값이 없던 씬·파일 호환).
        public int screenMode = -1;
        public bool vSync;
        // 0 이하면 프레임 제한 없음입니다.
        public int targetFrameRate = -1;
        // 주사율(분자/분모)입니다. 분자가 0 이하면 지정하지 않고 Unity가 고릅니다(이 값이 없던 씬·파일 호환).
        public int refreshRateNumerator;
        public int refreshRateDenominator = 1;
        public float masterVolume = 1f;
        public float bgmVolume = 1f;
        public float sfxVolume = 1f;
        public float mouseSensitivity = 1f;
        public bool cameraKickEnabled = true;
        // 켜면 조준 키를 한 번 눌러 조준하고 다시 눌러 풀니다. 끄면 누르고 있는 동안만 조준합니다.
        public bool aimToggleEnabled;
        // 켜면 '타이틀로 돌아가기' 때마다 설정과 진행을 처음 상태로 되돌립니다(데모 시연용). 초기화해도 이 값은 남습니다.
        public bool demoResetOnTitle;
        public SettingsLanguage language;
    }

    public static GameSettingManager Instance { get; private set; }

    [Header("Display Settings")]
    [SerializeField] private SettingSnapshot currentSettings = new SettingSnapshot();

    [Header("Audio Mixer (선택)")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string masterVolumeParam = "MasterVolume";
    [SerializeField] private string bgmVolumeParam = "BgmVolume";
    [SerializeField] private string sfxVolumeParam = "SfxVolume";

    [Header("Crosshair")]
    [Tooltip("조준선 기본값 템플릿입니다. 설정 화면의 기본값 버튼과, 저장값이 없는 캐릭터의 첫 값으로 씁니다. 비어 있으면 Resources 기본 에셋을 사용합니다.")]
    [SerializeField] private DefaultCrosshairSettings m_defaultCrosshairSettings;

    // 사용자가 저장한 조준선 값입니다. 다른 설정과 같은 파일(SettingData.crosshair)에 들어갑니다.
    private SettingData.CrosshairSettingData m_crosshairSettings = new SettingData.CrosshairSettingData();

    // 저장 파일을 읽기 전, 씬에 지정된 처음 설정값입니다. 설정을 기본값으로 되돌릴 때 씁니다.
    private SettingSnapshot m_initialSettings;

    private const float MuteDb = -80f;
    private const float MaxDb = 0f;
    public const float MinMouseSensitivity = 0.01f;
    public const float MaxMouseSensitivity = 10f;

    /// <summary>게임 화면 비율(16:9)입니다. 해상도는 항상 이 비율로 맞춥니다.</summary>
    public const float TargetAspect = 16f / 9f;

    // 1366x768처럼 16:9에 가까운 해상도도 16:9로 봅니다.
    private const float AspectTolerance = 0.01f;

    /// <summary>해상도가 16:9인지 봅니다.</summary>
    public static bool IsTargetAspect(int width, int height)
    {
        return width > 0 && height > 0 && Mathf.Abs((float)width / height - TargetAspect) <= AspectTolerance;
    }

    /// <summary>주어진 크기 안에 들어가는 가장 큰 16:9 해상도입니다. 이미 16:9면 그대로 돌려줍니다.</summary>
    /// <remarks>1920x1200(16:10) 모니터는 1920x1080이 됩니다. 전체 화면에서 남는 부분은 Unity가 검은 띠로 채웁니다.</remarks>
    public static Vector2Int FitToTargetAspect(int width, int height)
    {
        if (width <= 0 || height <= 0 || IsTargetAspect(width, height))
        {
            return new Vector2Int(width, height);
        }

        if ((float)width / height > TargetAspect)
        {
            return new Vector2Int(Mathf.RoundToInt(height * TargetAspect), height);
        }

        return new Vector2Int(width, Mathf.RoundToInt(width / TargetAspect));
    }

    public float MasterVolume => currentSettings.masterVolume;
    public float BgmVolume => currentSettings.bgmVolume;
    public float SfxVolume => currentSettings.sfxVolume;
    public int ResolutionWidth => currentSettings.width;
    public int ResolutionHeight => currentSettings.height;
    public bool IsFullscreen => currentSettings.fullscreen;
    public FullScreenMode ScreenMode => ResolveScreenMode(currentSettings);
    public bool VSyncEnabled => currentSettings.vSync;
    public int TargetFrameRate => currentSettings.targetFrameRate;
    /// <summary>저장된 주사율입니다. 지정하지 않았으면 numerator가 0입니다.</summary>
    public RefreshRate RefreshRate => new RefreshRate { numerator = (uint)Mathf.Max(0, currentSettings.refreshRateNumerator), denominator = (uint)Mathf.Max(1, currentSettings.refreshRateDenominator) };
    public float MouseSensitivity => currentSettings.mouseSensitivity;
    public bool CameraKickEnabled => currentSettings.cameraKickEnabled;
    /// <summary>조준(ADS)을 누를 때마다 켜고 끄는 방식이면 true, 누르고 있는 동안만 조준하면 false입니다.</summary>
    public bool AimToggleEnabled => currentSettings.aimToggleEnabled;

    /// <summary>켜져 있으면 '타이틀로 돌아가기' 때마다 설정과 진행을 처음 상태로 되돌립니다. 설정 화면 기타 탭의 데모용 초기화입니다.</summary>
    /// <remarks><see cref="DemoTitleReset.IsAvailable"/>이 꺼져 있으면 저장 파일에 켜져 있어도 항상 false입니다.</remarks>
    public bool DemoResetOnTitle => DemoTitleReset.IsAvailable && currentSettings.demoResetOnTitle;
    public SettingsLanguage Language => currentSettings.language;

    /// <summary>조준선 기본값 템플릿입니다. 씬에 지정하지 않았으면 Resources 기본 에셋을 읽습니다. 둘 다 없으면 null입니다.</summary>
    public DefaultCrosshairSettings DefaultCrosshairSettings
    {
        get
        {
            if (m_defaultCrosshairSettings == null)
            {
                m_defaultCrosshairSettings = DefaultCrosshairSettings.LoadFromResources();
            }

            return m_defaultCrosshairSettings;
        }
    }

    /// <summary>사용자가 저장한 조준선 값의 사본입니다.</summary>
    public SettingData.CrosshairSettingData GetCrosshairSettings()
    {
        return m_crosshairSettings.Clone();
    }

    /// <summary>조준선 값을 기록합니다. 파일에는 <see cref="SaveSettings"/>를 호출할 때 함께 저장됩니다.</summary>
    public void SetCrosshairSettings(SettingData.CrosshairSettingData settings)
    {
        m_crosshairSettings = settings != null ? settings.Clone() : new SettingData.CrosshairSettingData();
    }

    private void Awake()
    {
        if (TryRejectDuplicateOrInvalidRoot())
        {
            return;
        }

        Instance = this;
        NormalizeGameplaySettings(currentSettings);
        m_initialSettings = CreateSnapshot();

        if (!LoadSettings())
        {
            ApplySnapshot(currentSettings);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetResolution(int width, int height, bool fullscreen)
    {
        if (width <= 0 || height <= 0)
        {
            Debug.LogWarning($"[GameSettingManager] Invalid resolution: {width}x{height}");
            return;
        }

        currentSettings.width = width;
        currentSettings.height = height;
        SyncScreenModeWithFullscreen(fullscreen);

        ApplyDisplayMode(ResolveScreenMode(currentSettings));
    }

    public void SetFullscreen(bool isFullscreen)
    {
        SyncScreenModeWithFullscreen(isFullscreen);
        Screen.fullScreenMode = ResolveScreenMode(currentSettings);
    }

    /// <summary>해상도와 주사율을 함께 바꿉니다. 화면 모드는 그대로 둡니다.</summary>
    /// <remarks>
    /// 주사율은 배타적 전체 화면에서만 모니터에 그대로 적용됩니다. 테두리 없는 전체 화면과 창 모드는 바탕화면 주사율을 따릅니다.
    /// numerator가 0이면 주사율을 지정하지 않습니다.
    /// </remarks>
    public void SetDisplayMode(int width, int height, RefreshRate refreshRate)
    {
        if (width <= 0 || height <= 0)
        {
            Debug.LogWarning($"[GameSettingManager] Invalid resolution: {width}x{height}");
            return;
        }

        currentSettings.width = width;
        currentSettings.height = height;
        currentSettings.refreshRateNumerator = (int)refreshRate.numerator;
        currentSettings.refreshRateDenominator = refreshRate.denominator > 0 ? (int)refreshRate.denominator : 1;
        ApplyDisplayMode(ResolveScreenMode(currentSettings));
    }

    /// <summary>모니터를 옮긴 뒤 지금 설정된 해상도·주사율·화면 모드를 다시 적용합니다. 설정값은 바꾸지 않습니다.</summary>
    /// <remarks>전체 화면(독점)은 옮기기가 끝났다고 알린 뒤에도 Unity가 해상도를 한 번 더 바꾸므로 잠깐 기다렸다가 적용합니다.</remarks>
    public void ReapplyDisplayModeAfterMove()
    {
        StartCoroutine(ReapplyAfterDelay());
    }

    private IEnumerator ReapplyAfterDelay()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        ApplyDisplayMode(ResolveScreenMode(currentSettings));
    }

    /// <summary>Alt+Enter로 전체 화면과 창 모드가 바뀌었으면 설정값을 지금 화면에 맞춥니다. 파일에는 저장하지 않습니다.</summary>
    public void SyncDisplayModeFromScreen()
    {
#if !UNITY_EDITOR
        bool isFullscreen = Screen.fullScreenMode != FullScreenMode.Windowed;
        if (isFullscreen == (ScreenMode != FullScreenMode.Windowed))
        {
            return;
        }

        SyncScreenModeWithFullscreen(isFullscreen);
        if (isFullscreen)
        {
            // Alt+Enter는 모니터 기본 해상도로 전체 화면을 만듭니다.
            Vector2Int size = FitToTargetAspect(Screen.width, Screen.height);
            currentSettings.width = size.x;
            currentSettings.height = size.y;
            currentSettings.refreshRateNumerator = 0;
            currentSettings.refreshRateDenominator = 1;
        }
#endif
    }

    /// <summary>저장된 해상도·주사율과 주어진 화면 모드로 화면을 맞춥니다.</summary>
    /// <remarks>
    /// 해상도는 16:9로 맞춰 적용하고 저장값도 고칩니다. 예전 저장 파일이나 기본값(1024x768 등)이 16:9가 아니어도 화면 비율은 바뀌지 않습니다.
    /// 테두리 없는 전체 화면은 모니터 비율이 다르면 Unity가 위아래나 좌우에 검은 띠를 넣고, 창 모드는 창 크기를 바꿀 수 없어 그대로 16:9입니다.
    /// </remarks>
    private void ApplyDisplayMode(FullScreenMode mode)
    {
        Vector2Int size = FitToTargetAspect(currentSettings.width, currentSettings.height);
        currentSettings.width = size.x;
        currentSettings.height = size.y;

        if (mode == FullScreenMode.Windowed)
        {
            size = FitWindowToWorkArea(size);

            // 전체 화면(독점)에서 막 빠져나올 때는 작업 영역이 정확하지 않아, 모니터가 원래 해상도로 돌아온 뒤 한 번 더 맞춥니다.
            if (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen && isActiveAndEnabled)
            {
                StartCoroutine(RefitWindowAfterExclusive());
            }
        }

        if (currentSettings.refreshRateNumerator > 0)
        {
            Screen.SetResolution(size.x, size.y, mode, RefreshRate);
        }
        else
        {
            Screen.SetResolution(size.x, size.y, mode);
        }
    }

    private IEnumerator RefitWindowAfterExclusive()
    {
        yield return new WaitForSecondsRealtime(1f);
        if (ScreenMode == FullScreenMode.Windowed && Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            ApplyDisplayMode(FullScreenMode.Windowed);
        }
    }

    /// <summary>창 모드에서 제목 표시줄까지 모니터 작업 영역 안에 들어가도록 창 크기를 16:9로 줄입니다. 이미 들어가면 그대로입니다.</summary>
    /// <remarks>
    /// 모니터와 같은 해상도를 창으로 띄우면 제목 표시줄이 화면 밖으로 나가고 창 안쪽 높이가 잘려 16:9가 깨집니다.
    /// 저장된 해상도는 바꾸지 않으므로 전체 화면으로 돌아가면 고른 해상도를 그대로 씁니다.
    /// </remarks>
    private static Vector2Int FitWindowToWorkArea(Vector2Int size)
    {
        DisplayInfo display = Screen.mainWindowDisplayInfo;
        RectInt workArea = display.workArea;
        if (workArea.width <= 0 || workArea.height <= 0)
        {
            return size;
        }

        // 전체 화면(독점)에서 막 빠져나온 때는 작업 영역이 이전 해상도 기준으로 들어와 모니터 크기에 맞게 환산합니다.
        // 작업 표시줄은 가로나 세로 한쪽만 줄이므로, 두 방향이 함께 작을 때만 1보다 커집니다.
        float modeRatio = Mathf.Max(1f, Mathf.Min((float)display.width / workArea.width, (float)display.height / workArea.height));

        // 창 테두리와 제목 표시줄 크기는 화면 배율에 비례합니다(100%에서 가로 약 16px, 세로 약 40px).
        float scale = Mathf.Max(1f, Screen.dpi / 96f) * modeRatio;
        int maxWidth = Mathf.FloorToInt(workArea.width * modeRatio) - Mathf.CeilToInt(16f * scale);
        int maxHeight = Mathf.FloorToInt(workArea.height * modeRatio) - Mathf.CeilToInt(40f * scale);
        return size.x <= maxWidth && size.y <= maxHeight ? size : FitToTargetAspect(maxWidth, maxHeight);
    }

    /// <summary>화면 모드(전체 화면, 테두리 없는 전체 화면, 창 모드)를 바꿉니다. 해상도는 그대로 둡니다.</summary>
    public void SetScreenMode(FullScreenMode mode)
    {
        currentSettings.screenMode = (int)mode;
        currentSettings.fullscreen = mode != FullScreenMode.Windowed;
        ApplyDisplayMode(mode);
    }

    /// <summary>수직 동기화를 켜고 끕니다. 켜져 있으면 프레임 제한(<see cref="SetTargetFrameRate"/>)은 무시됩니다.</summary>
    public void SetVSync(bool enabled)
    {
        currentSettings.vSync = enabled;
        QualitySettings.vSyncCount = enabled ? 1 : 0;
    }

    /// <summary>최대 프레임을 정합니다. 0 이하면 제한하지 않습니다.</summary>
    public void SetTargetFrameRate(int frameRate)
    {
        currentSettings.targetFrameRate = frameRate > 0 ? frameRate : -1;
        Application.targetFrameRate = currentSettings.targetFrameRate;
    }

    /// <summary>
    /// 전체 화면 여부만 받는 기존 호출을 화면 모드와 맞춥니다. 창 모드로 바꾸거나, 창 모드에서 전체 화면으로 돌아오면
    /// 화면 모드를 그에 맞게 고칩니다. 이미 전체 화면 계열이면 고른 종류(전체 화면/테두리 없는 전체 화면)를 유지합니다.
    /// </summary>
    private void SyncScreenModeWithFullscreen(bool fullscreen)
    {
        currentSettings.fullscreen = fullscreen;
        if (!fullscreen)
        {
            currentSettings.screenMode = (int)FullScreenMode.Windowed;
        }
        else if (currentSettings.screenMode == (int)FullScreenMode.Windowed)
        {
            currentSettings.screenMode = -1;
        }
    }

    /// <summary>저장된 화면 모드를 돌려줍니다. 값이 없으면 전체 화면 여부로 정합니다(Unity 기본 전체 화면은 테두리 없는 전체 화면).</summary>
    private static FullScreenMode ResolveScreenMode(SettingSnapshot settings)
    {
        if (settings.screenMode >= 0 && System.Enum.IsDefined(typeof(FullScreenMode), settings.screenMode))
        {
            return (FullScreenMode)settings.screenMode;
        }

        return settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    public void SetMasterVolume(float volume)
    {
        currentSettings.masterVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(masterVolumeParam, currentSettings.masterVolume);
        ApplyFmodVolume(SoundCategory.Master, currentSettings.masterVolume);
    }

    public void SetBgmVolume(float volume)
    {
        currentSettings.bgmVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(bgmVolumeParam, currentSettings.bgmVolume);
        ApplyFmodVolume(SoundCategory.Bgm, currentSettings.bgmVolume);
    }

    public void SetSfxVolume(float volume)
    {
        currentSettings.sfxVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(sfxVolumeParam, currentSettings.sfxVolume);
        ApplyFmodVolume(SoundCategory.Sfx, currentSettings.sfxVolume);
    }

    /// <summary>
    /// FMOD 소리 볼륨은 씬의 <see cref="SoundManager"/>가 VCA로 적용합니다.
    /// SoundManager가 없는 씬에서는 값만 보관되고, SoundManager가 생기면 Start에서 이 값을 읽어 갑니다.
    /// </summary>
    private static void ApplyFmodVolume(SoundCategory category, float volume)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVolume(category, volume);
        }
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        float clamped = Mathf.Clamp(sensitivity, MinMouseSensitivity, MaxMouseSensitivity);
        currentSettings.mouseSensitivity = Mathf.Round(clamped * 100f) / 100f;
        currentSettings.gameplaySettingsVersion = 1;
    }

    public void SetCameraKickEnabled(bool enabled)
    {
        currentSettings.cameraKickEnabled = enabled;
        currentSettings.gameplaySettingsVersion = 1;
    }

    public void SetAimToggleEnabled(bool enabled)
    {
        currentSettings.aimToggleEnabled = enabled;
        currentSettings.gameplaySettingsVersion = 1;
    }

    public void SetDemoResetOnTitle(bool enabled)
    {
        currentSettings.demoResetOnTitle = enabled;
    }

    public void SetLanguage(SettingsLanguage language)
    {
        currentSettings.language = LocalizationTable.Validate(language);
        GameplayTextLocalization.ApplyLanguage(currentSettings.language);
    }

    // Applies all currently cached display/audio values.
    public void ApplySettings()
    {
        SetResolution(currentSettings.width, currentSettings.height, currentSettings.fullscreen);
        SetVSync(currentSettings.vSync);
        SetTargetFrameRate(currentSettings.targetFrameRate);
        SetMasterVolume(currentSettings.masterVolume);
        SetBgmVolume(currentSettings.bgmVolume);
        SetSfxVolume(currentSettings.sfxVolume);
        SetMouseSensitivity(currentSettings.mouseSensitivity);
        SetCameraKickEnabled(currentSettings.cameraKickEnabled);
        SetAimToggleEnabled(currentSettings.aimToggleEnabled);
    }

    /// <summary>
    /// 모든 설정을 처음 값으로 되돌리고 파일에 저장합니다. 설정 화면에서 기본값을 고르고 저장한 것과 같은 결과입니다.
    /// </summary>
    /// <remarks>
    /// 화면·소리·조작 값은 저장 파일을 읽기 전 씬에 지정된 값으로 되돌립니다. 조준선은 모든 캐릭터와 투척물에
    /// 기본값 템플릿(<see cref="DefaultCrosshairSettings"/>) 값을 채워 저장합니다. 템플릿에 없는 캐릭터는 저장하지 않아
    /// 다음 실행 때 씬 값을 기본값으로 씁니다. 데모용 초기화에서는 비디오 설정을 유지할 수 있습니다.
    /// </remarks>
    public bool ResetToDefaultsAndSave(bool preserveVideoSettings = false)
    {
        // 초기화 뒤에도 플레이어가 메뉴를 읽고 데모를 반복할 수 있도록 두 값을 유지합니다.
        bool demoResetOnTitle = DemoResetOnTitle;
        SettingsLanguage language = Language;
        ApplySnapshot(m_initialSettings ?? new SettingSnapshot(), applyVideoSettings: !preserveVideoSettings);
        SetDemoResetOnTitle(demoResetOnTitle);
        SetLanguage(language);

        SettingData.CrosshairSettingData crosshair = new SettingData.CrosshairSettingData();
        DefaultCrosshairSettings defaults = DefaultCrosshairSettings;
        if (defaults != null)
        {
            foreach (PlayerbleCharacterId characterId in System.Enum.GetValues(typeof(PlayerbleCharacterId)))
            {
                if (characterId != PlayerbleCharacterId.Unknown
                    && defaults.TryGetCharacterStyle(characterId, out CrosshairStyle style))
                {
                    crosshair.characters.Add(new SettingData.CharacterCrosshairEntry { characterId = characterId, style = style });
                }
            }

            if (defaults.TryGetThrowableStyle(out CrosshairStyle throwable))
            {
                crosshair.hasThrowable = true;
                crosshair.throwable = throwable;
            }
        }

        m_crosshairSettings = crosshair;
        return SaveSettings();
    }

    // Saves only SettingData to disk.
    public bool SaveSettings()
    {
        SettingData data = CreateSettingData();
        string path = SaveFilePaths.GetSettingPath();

        try
        {
            SaveFilePaths.EnsureSaveDirectory();
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GameSettingManager] SaveSettings failed. Path: {path}. Error: {ex.Message}");
            return false;
        }
    }

    // Loads SettingData from disk. Returns false when file is missing or invalid.
    public bool LoadSettings()
    {
        string path = SaveFilePaths.GetSettingPath();
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            SettingData data = JsonUtility.FromJson<SettingData>(json);
            if (data == null)
            {
                return false;
            }

            ApplySettingData(data);
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[GameSettingManager] LoadSettings failed. Path: {path}. Error: {ex.Message}");
            return false;
        }
    }

    public SettingSnapshot CreateSnapshot()
    {
        return new SettingSnapshot
        {
            gameplaySettingsVersion = 1,
            width = currentSettings.width,
            height = currentSettings.height,
            fullscreen = currentSettings.fullscreen,
            screenMode = currentSettings.screenMode,
            vSync = currentSettings.vSync,
            targetFrameRate = currentSettings.targetFrameRate,
            refreshRateNumerator = currentSettings.refreshRateNumerator,
            refreshRateDenominator = currentSettings.refreshRateDenominator,
            masterVolume = currentSettings.masterVolume,
            bgmVolume = currentSettings.bgmVolume,
            sfxVolume = currentSettings.sfxVolume,
            mouseSensitivity = currentSettings.mouseSensitivity,
            cameraKickEnabled = currentSettings.cameraKickEnabled,
            aimToggleEnabled = currentSettings.aimToggleEnabled,
            demoResetOnTitle = currentSettings.demoResetOnTitle,
            language = currentSettings.language
        };
    }

    public SettingData CreateSettingData()
    {
        SettingData data = new SettingData();
        data.display.width = currentSettings.width;
        data.display.height = currentSettings.height;
        data.display.fullscreen = currentSettings.fullscreen;
        data.display.screenMode = currentSettings.screenMode;
        data.display.vSync = currentSettings.vSync;
        data.display.targetFrameRate = currentSettings.targetFrameRate;
        data.display.refreshRateNumerator = currentSettings.refreshRateNumerator;
        data.display.refreshRateDenominator = currentSettings.refreshRateDenominator;
        data.audio.masterVolume = currentSettings.masterVolume;
        data.audio.bgmVolume = currentSettings.bgmVolume;
        data.audio.sfxVolume = currentSettings.sfxVolume;
        data.gameplay.mouseSensitivity = currentSettings.mouseSensitivity;
        data.gameplay.cameraKickEnabled = currentSettings.cameraKickEnabled;
        data.gameplay.aimToggleEnabled = currentSettings.aimToggleEnabled;
        data.gameplay.demoResetOnTitle = currentSettings.demoResetOnTitle;
        data.gameplay.language = currentSettings.language;
        data.crosshair = m_crosshairSettings.Clone();
        data.MarkUpdatedNow();
        return data;
    }

    public void ApplySnapshot(SettingSnapshot snapshot)
    {
        ApplySnapshot(snapshot, applyVideoSettings: true);
    }

    private void ApplySnapshot(SettingSnapshot snapshot, bool applyVideoSettings)
    {
        if (snapshot == null)
        {
            Debug.LogWarning("[GameSettingManager] Snapshot is null.");
            return;
        }

        NormalizeGameplaySettings(snapshot);

        if (applyVideoSettings)
        {
            // 전체 화면 종류는 SetResolution이 fullscreen 값과 맞춰 쓰므로 먼저 넣어 둡니다.
            currentSettings.screenMode = snapshot.screenMode;
            currentSettings.refreshRateNumerator = snapshot.refreshRateNumerator;
            currentSettings.refreshRateDenominator = snapshot.refreshRateDenominator;
            SetResolution(snapshot.width, snapshot.height, snapshot.fullscreen);
            SetVSync(snapshot.vSync);
            SetTargetFrameRate(snapshot.targetFrameRate);
        }

        SetMasterVolume(snapshot.masterVolume);
        SetBgmVolume(snapshot.bgmVolume);
        SetSfxVolume(snapshot.sfxVolume);
        SetMouseSensitivity(snapshot.mouseSensitivity);
        SetCameraKickEnabled(snapshot.cameraKickEnabled);
        SetAimToggleEnabled(snapshot.aimToggleEnabled);
        SetDemoResetOnTitle(snapshot.demoResetOnTitle);
        SetLanguage(snapshot.language);
    }

    public void ApplySettingData(SettingData data)
    {
        if (data == null)
        {
            Debug.LogWarning("[GameSettingManager] SettingData is null.");
            return;
        }

        if (data.display == null)
        {
            data.display = new SettingData.DisplaySettingData();
        }

        if (data.audio == null)
        {
            data.audio = new SettingData.AudioSettingData();
        }

        bool hasGameplaySettings = data.schemaVersion >= 2 && data.gameplay != null;
        if (data.gameplay == null)
        {
            data.gameplay = new SettingData.GameplaySettingData();
        }

        SettingSnapshot snapshot = new SettingSnapshot
        {
            gameplaySettingsVersion = 1,
            width = data.display.width,
            height = data.display.height,
            fullscreen = data.display.fullscreen,
            screenMode = data.display.screenMode,
            vSync = data.display.vSync,
            targetFrameRate = data.display.targetFrameRate,
            refreshRateNumerator = data.display.refreshRateNumerator,
            refreshRateDenominator = data.display.refreshRateDenominator,
            masterVolume = data.audio.masterVolume,
            bgmVolume = data.audio.bgmVolume,
            sfxVolume = data.audio.sfxVolume,
            mouseSensitivity = hasGameplaySettings ? data.gameplay.mouseSensitivity : 1f,
            cameraKickEnabled = !hasGameplaySettings || data.gameplay.cameraKickEnabled,
            aimToggleEnabled = hasGameplaySettings && data.gameplay.aimToggleEnabled,
            demoResetOnTitle = hasGameplaySettings && data.gameplay.demoResetOnTitle,
            language = data.gameplay.language
        };

        ApplySnapshot(snapshot);
        m_crosshairSettings = data.crosshair != null ? data.crosshair.Clone() : new SettingData.CrosshairSettingData();
    }

    private static void NormalizeGameplaySettings(SettingSnapshot snapshot)
    {
        if (snapshot == null || snapshot.gameplaySettingsVersion >= 1)
        {
            return;
        }

        // gameplaySettingsVersion이 없던 기존 Scene/Prefab 직렬화 값은 숫자와 bool이 0/false로 들어옵니다.
        // 새 옵션을 추가한 첫 실행에서 카메라 킥이 갑자기 꺼지지 않도록 명시적인 기본값으로 이관합니다.
        snapshot.gameplaySettingsVersion = 1;
        snapshot.mouseSensitivity = 1f;
        snapshot.cameraKickEnabled = true;
        snapshot.aimToggleEnabled = false;
    }

    private void ApplyMixerVolume(string parameterName, float normalizedVolume)
    {
        if (audioMixer == null || string.IsNullOrWhiteSpace(parameterName))
        {
            return;
        }

        float clamped = Mathf.Clamp01(normalizedVolume);
        float db = clamped <= 0.0001f ? MuteDb : Mathf.Clamp(Mathf.Log10(clamped) * 20f, MuteDb, MaxDb);
        audioMixer.SetFloat(parameterName, db);
    }

    private bool TryRejectDuplicateOrInvalidRoot()
    {
        GameManager rootManager = GetComponentInParent<GameManager>();
        if (rootManager == null)
        {
            Debug.LogWarning("[GameSettingManager] Parent GameManager not found. Destroying duplicate/orphan instance.");
            Destroy(gameObject);
            return true;
        }

        if (GameManager.Instance != null && rootManager != GameManager.Instance)
        {
            Destroy(gameObject);
            return true;
        }

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
