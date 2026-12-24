using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 전환 진입점입니다. 어떤 UI/시스템에서도 씬 이름만 지정해 재사용할 수 있습니다.
/// </summary>
/// <remarks>
/// 가벼운 로딩 씬(<see cref="LoadingSceneName"/>)으로 먼저 넘어가 이전 씬을 내린 뒤,
/// 로딩 씬의 <see cref="LoadingSceneController"/>가 목표 씬을 비동기로 불러옵니다.
/// 이전 씬과 목표 씬이 메모리에 함께 올라가지 않게 하려는 구성입니다.
/// 로딩 씬이 Build Settings에 없으면 예전처럼 목표 씬을 바로 불러옵니다.
/// </remarks>
public static class SceneTransitionController
{
    /// <summary>중간에 거쳐 갈 로딩 씬 이름입니다.</summary>
    public const string LoadingSceneName = "LoadingScene";

    /// <summary>로딩 씬이 불러올 목표 씬 이름입니다. 로딩 씬이 읽고 비웁니다.</summary>
    public static string PendingSceneName { get; private set; }

    private const string BackupDirectory = "Assets/0.Scenes/EnglishBackup/";

    internal static bool IsEnglishBackupScene(Scene scene)
    {
        return scene.IsValid() && scene.path.StartsWith(BackupDirectory, System.StringComparison.Ordinal);
    }

#if UNITY_EDITOR
    // The default build list contains Final. Play Mode can open the backup directly by asset path.
    private static string GetBackupScenePath(string sceneName)
    {
        if (!IsEnglishBackupScene(SceneManager.GetActiveScene()))
            return null;

        string path = BackupDirectory + sceneName + ".unity";
        return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null ? path : null;
    }
#endif

    internal static AsyncOperation LoadTargetAsync(string sceneName, LoadSceneMode mode)
    {
#if UNITY_EDITOR
        if (GetBackupScenePath(sceneName) is string backupPath)
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(backupPath, new LoadSceneParameters(mode));
#endif
        return SceneManager.LoadSceneAsync(sceneName, mode);
    }

    private static void LoadSingle(string sceneName)
    {
#if UNITY_EDITOR
        if (GetBackupScenePath(sceneName) is string backupPath)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(backupPath, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(sceneName);
    }

    private static (DefaultSaveData Settings, GameDifficulty Difficulty)? s_pendingNewGame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingTransition()
    {
        PendingSceneName = null;
        s_pendingNewGame = null;
    }

    public static void LoadScene(string sceneName)
    {
        LoadScene(sceneName, null);
    }

    internal static void LoadScene(string sceneName, (DefaultSaveData Settings, GameDifficulty Difficulty)? newGame)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[SceneTransitionController] Scene name is empty.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(LoadingSceneName))
        {
            if (!newGame.HasValue || MainSceneSaveManager.StartNewGame(newGame.Value.Settings, newGame.Value.Difficulty))
            {
                LoadSingle(sceneName);
            }

            return;
        }

        PendingSceneName = sceneName;
        s_pendingNewGame = newGame;
        LoadSingle(LoadingSceneName);
    }

    /// <summary>로딩 씬이 목표 씬 이름을 가져가면서 비웁니다. 없으면 null입니다.</summary>
    internal static string TakePendingSceneName(out (DefaultSaveData Settings, GameDifficulty Difficulty)? newGame)
    {
        string sceneName = PendingSceneName;
        newGame = s_pendingNewGame;
        ResetPendingTransition();
        return sceneName;
    }
}
