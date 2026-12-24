using System.Collections;
using UnityEngine;

/// <summary>일정 시간 동안 전 스쿼드의 이동·행동 속도를 높이는 나린의 스킬입니다.</summary>
public sealed class NarinTeamHasteSkill : CharacterSkill
{
    private const string HasteResourcePath = "StatusEffects/NarinTeamHaste";
    private const string ActivationVisualResourcePath = "StatusEffectVisuals/NarinHasteActivation";

    [Tooltip("이 스킬의 밸런스 수치 SO입니다(쿨타임). 비어 있으면 인스펙터 값을 그대로 씁니다. " +
             "가속 수치와 지속시간은 아래 상태효과 SO가 소유합니다.")]
    [SerializeField] private NarinTeamHasteSkillSO m_balanceSO;

    [Tooltip("전 스쿼드에 적용할 이동·행동속도 상태효과입니다. 비어 있으면 Resources 기본 에셋을 사용합니다.")]
    [SerializeField] private StatusEffectDefinitionSO m_hasteEffect;

    [Tooltip("신속 기동 발동 순간 각 팀원에게 한 번 재생할 VFX입니다. 비어 있으면 Resources 기본 에셋을 사용합니다.")]
    [SerializeField] private StatusEffectVisualSO m_activationVisual;

    [Header("Screen Feedback")]
    [Tooltip("스킬이 활성화된 동안 메인 카메라 앞에 표시할 속도선 화면 효과입니다.")]
    [SerializeField] private GameObject m_screenSpeedVisualPrefab;
    [Tooltip("속도선이 완전히 나타나는 데 걸리는 시간입니다.")]
    [Min(0.0f)]
    [SerializeField] private float m_screenSpeedFadeInDuration = 0.18f;
    [Tooltip("스킬 종료 후 속도선이 사라지는 데 걸리는 시간입니다.")]
    [Min(0.0f)]
    [SerializeField] private float m_screenSpeedFadeOutDuration = 0.25f;
    [Tooltip("속도선의 최대 불투명도입니다. 전투 시야를 가리지 않도록 낮게 유지합니다.")]
    [Range(0.0f, 1.0f)]
    [SerializeField] private float m_screenSpeedOpacity = 0.32f;

    private Coroutine m_effectRoutine;
    private float m_effectEndTime;
    private ScreenSpeedVignetteController m_screenSpeedVisual;

    protected override ScriptableObject BalanceSource => m_balanceSO;

    public override CharacterSkillType SkillType => CharacterSkillType.NarinTeamHaste;
    public override string DisplayName => "신속 기동";
    public override string Description => "팀원 전체의 이동속도와 행동속도를 증가시킵니다";
    public override bool IsActive => m_effectRoutine != null;
    public override float ActiveDuration => ResolveHasteEffect() != null ? ResolveHasteEffect().Duration : 0.0f;
    public override float ActiveRemaining => IsActive ? Mathf.Max(0.0f, m_effectEndTime - Time.time) : 0.0f;
    public override string HudDetailText => IsActive
        ? $"지속 시간 {ActiveRemaining:0.0} / {ActiveDuration:0.0}초"
        : $"지속 시간 {ActiveDuration:0.0}초";

    protected override bool ActivateSkill(SquadManager squadManager)
    {
        StatusEffectDefinitionSO effect = ResolveHasteEffect();
        if (effect == null || squadManager.SquadMembers == null || squadManager.SquadMembers.Count == 0)
        {
            return false;
        }

        m_effectEndTime = Time.time + ActiveDuration;
        squadManager.ApplySquadStatusEffect(effect, Faction.Player, gameObject);
        PlayActivationVisual(squadManager);
        PlayScreenSpeedVisual();
        m_effectRoutine = StartCoroutine(RunEffect());
        return true;
    }

    private IEnumerator RunEffect()
    {
        if (ActiveDuration > 0.0f)
        {
            yield return new WaitForSeconds(ActiveDuration);
        }

        FinishEffect();
    }

    private void OnDisable()
    {
        if (m_effectRoutine != null)
        {
            StopCoroutine(m_effectRoutine);
            m_effectRoutine = null;
            m_effectEndTime = 0.0f;
            NotifyStateChanged();
        }

        StopScreenSpeedVisual(true);
    }

    private void FinishEffect()
    {
        StopScreenSpeedVisual(false);
        m_effectRoutine = null;
        m_effectEndTime = 0.0f;
        NotifyStateChanged();
    }

    private StatusEffectDefinitionSO ResolveHasteEffect()
    {
        if (m_hasteEffect == null)
        {
            m_hasteEffect = Resources.Load<StatusEffectDefinitionSO>(HasteResourcePath);
        }

        return m_hasteEffect;
    }

    private void PlayActivationVisual(SquadManager squadManager)
    {
        StatusEffectVisualSO visual = ResolveActivationVisual();
        if (visual == null || squadManager == null || squadManager.SquadMembers == null)
        {
            return;
        }

        for (int i = 0; i < squadManager.SquadMembers.Count; i++)
        {
            SquadMemberController member = squadManager.SquadMembers[i];
            if (member != null)
            {
                member.StatusEffects.PlayVisual(visual);
            }
        }
    }

    private StatusEffectVisualSO ResolveActivationVisual()
    {
        if (m_activationVisual == null)
        {
            m_activationVisual = Resources.Load<StatusEffectVisualSO>(ActivationVisualResourcePath);
        }

        return m_activationVisual;
    }

    private void PlayScreenSpeedVisual()
    {
        Camera targetCamera = Camera.main;
        if (m_screenSpeedVisualPrefab == null || targetCamera == null)
        {
            return;
        }

        StopScreenSpeedVisual(true);
        GameObject instance = Instantiate(m_screenSpeedVisualPrefab, targetCamera.transform, false);
        instance.name = m_screenSpeedVisualPrefab.name + " (Runtime)";

        m_screenSpeedVisual = instance.GetComponent<ScreenSpeedVignetteController>();
        if (m_screenSpeedVisual == null)
        {
            m_screenSpeedVisual = instance.AddComponent<ScreenSpeedVignetteController>();
        }

        m_screenSpeedVisual.Prepare(targetCamera);
        m_screenSpeedVisual.Play(m_screenSpeedOpacity, m_screenSpeedFadeInDuration);
    }

    private void StopScreenSpeedVisual(bool immediate)
    {
        if (m_screenSpeedVisual == null)
        {
            return;
        }

        ScreenSpeedVignetteController visual = m_screenSpeedVisual;
        m_screenSpeedVisual = null;
        if (immediate)
        {
            visual.StopImmediate();
        }
        else
        {
            visual.Stop(m_screenSpeedFadeOutDuration);
        }
    }
}
