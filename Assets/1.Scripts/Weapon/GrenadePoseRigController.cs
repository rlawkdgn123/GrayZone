using UnityEngine;
using UnityEngine.Animations.Rigging;

/// <summary>
/// 수류탄을 들고 조준하는 동안 캐릭터별 오른팔 보정 리그를 블렌딩합니다.
/// </summary>
/// <remarks>
/// 총기용 Hand/Aim Rig는 <see cref="AimController"/>가 투척 모드에서 끕니다.
/// 이 컴포넌트는 그 리그를 재사용하지 않고 수류탄 전용 리그만 별도로 제어합니다.
/// 실제 투척 상태에서는 보정을 빠르게 내려 전신 투척 애니메이션을 그대로 사용합니다.
/// </remarks>
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerInputController))]
public sealed class GrenadePoseRigController : MonoBehaviour
{
    private const string GrenadeActionLayerName = "Grenade Action Layer";

    private static readonly int GrenadeModeHash = Animator.StringToHash("IsGrenadeMode");
    private static readonly int GrenadeThrowHash = Animator.StringToHash("Grenade Throw");
    private static readonly int GrenadeCrouchThrowHash = Animator.StringToHash("Grenade Crouch Throw");

    [Header("Grenade Rig")]
    [Tooltip("수류탄을 들고 있는 자세만 보정하는 전용 Rig입니다.")]
    [SerializeField] private Rig m_grenadeRig;

    [Tooltip("투척 모드 진입 시 수류탄 리그가 완전히 적용되는 시간입니다.")]
    [Min(0.0f)]
    [SerializeField] private float m_blendInDuration = 0.18f;

    [Tooltip("실제 투척 또는 투척 모드 해제 시 수류탄 리그가 빠지는 시간입니다.")]
    [Min(0.0f)]
    [SerializeField] private float m_blendOutDuration = 0.05f;

    private Animator m_animator;
    private PlayerInputController m_input;
    private int m_grenadeActionLayerIndex = -1;
    private float m_weight;

    private void Awake()
    {
        CacheReferences();
        ApplyWeight(0.0f);
    }

    private void OnEnable()
    {
        CacheReferences();
    }

    private void OnDisable()
    {
        m_weight = 0.0f;
        ApplyWeight(0.0f);
    }

    private void OnValidate()
    {
        m_blendInDuration = Mathf.Max(0.0f, m_blendInDuration);
        m_blendOutDuration = Mathf.Max(0.0f, m_blendOutDuration);
    }

    private void Update()
    {
        if (m_grenadeRig == null || m_animator == null || m_input == null)
        {
            return;
        }

        bool grenadeModeActive = m_input.ThrowMode
            && m_animator.GetBool(GrenadeModeHash)
            && m_grenadeActionLayerIndex >= 0;
        float targetWeight = grenadeModeActive && !IsThrowAnimationActive() ? 1.0f : 0.0f;
        float duration = targetWeight > m_weight ? m_blendInDuration : m_blendOutDuration;
        float step = duration <= 0.0f ? 1.0f : Time.deltaTime / duration;

        m_weight = Mathf.MoveTowards(m_weight, targetWeight, step);
        ApplyWeight(m_weight);
    }

    private void CacheReferences()
    {
        m_animator ??= GetComponent<Animator>();
        m_input ??= GetComponent<PlayerInputController>();

        if (m_animator != null)
        {
            m_grenadeActionLayerIndex = m_animator.GetLayerIndex(GrenadeActionLayerName);
        }
    }

    private bool IsThrowAnimationActive()
    {
        AnimatorStateInfo current = m_animator.GetCurrentAnimatorStateInfo(m_grenadeActionLayerIndex);
        if (IsThrowState(current))
        {
            return true;
        }

        return m_animator.IsInTransition(m_grenadeActionLayerIndex)
            && IsThrowState(m_animator.GetNextAnimatorStateInfo(m_grenadeActionLayerIndex));
    }

    private static bool IsThrowState(AnimatorStateInfo state)
    {
        return state.shortNameHash == GrenadeThrowHash
            || state.shortNameHash == GrenadeCrouchThrowHash;
    }

    private void ApplyWeight(float value)
    {
        if (m_grenadeRig != null)
        {
            m_grenadeRig.weight = Mathf.Clamp01(value);
        }
    }
}
