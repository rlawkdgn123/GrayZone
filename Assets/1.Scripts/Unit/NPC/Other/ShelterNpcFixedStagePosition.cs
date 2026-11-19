using UnityEngine;

/// <summary>
/// 방어전 클리어 횟수에 따라 셸터 NPC를 두 고정 위치 사이에서 전환합니다.
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class ShelterNpcFixedStagePosition : MonoBehaviour
{
    [Header("Stage")]
    [Tooltip("이 클리어 횟수 이상이면 두 번째 고정 위치를 사용합니다.")]
    [Min(0)]
    [SerializeField] private int m_afterClearMinCount = 1;

    [Header("After Clear Position")]
    [SerializeField] private Vector3 m_afterClearPosition;
    [SerializeField] private Vector3 m_afterClearEulerAngles;

    private Vector3 m_beforeClearPosition;
    private Quaternion m_beforeClearRotation;
    private int m_appliedClearCount = -1;

    private void Awake()
    {
        m_beforeClearPosition = transform.position;
        m_beforeClearRotation = transform.rotation;
    }

    private void OnEnable()
    {
        m_appliedClearCount = -1;
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void OnValidate()
    {
        m_afterClearMinCount = Mathf.Max(0, m_afterClearMinCount);
    }

    private void Refresh()
    {
        GameDataManager gameData = GameDataManager.Instance;
        int clearCount = gameData != null ? gameData.DefenseClearCount : 0;
        if (clearCount == m_appliedClearCount)
        {
            return;
        }

        m_appliedClearCount = clearCount;
        if (clearCount >= m_afterClearMinCount)
        {
            transform.SetPositionAndRotation(
                m_afterClearPosition,
                Quaternion.Euler(m_afterClearEulerAngles));
        }
        else
        {
            transform.SetPositionAndRotation(m_beforeClearPosition, m_beforeClearRotation);
        }
    }
}
