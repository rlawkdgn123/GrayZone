using UnityEngine;

/// <summary>
/// 히트스캔으로 확정된 발사점과 탄착점 사이를 파티클 프리팹 자체가 이동하게 합니다.
/// </summary>
/// <remarks>
/// 피해 판정은 변경하지 않습니다. 탄착점에 도착하면 파티클을 즉시 지우고 오브젝트를
/// 비활성화하며, 실제 재사용 시점은 <see cref="WeaponFeedbackEmitter"/>의 개인 풀이 관리합니다.
/// </remarks>
public sealed class ProjectileTrailVisual : MonoBehaviour
{
    [Tooltip("발사점에서 탄착점까지 이동하는 시각 속도(m/s)입니다.")]
    [Min(1.0f)]
    [SerializeField] private float m_speed = 600.0f;

    [Header("Particle Appearance")]
    [Tooltip("원본 파티클의 형태를 전투용 트레이서 규격으로 정규화합니다.")]
    [SerializeField] private bool m_overrideParticleAppearance = true;

    [Tooltip("근거리에서 보이는 탄환 선분의 기준 길이(m)입니다.")]
    [Min(0.05f)]
    [SerializeField] private float m_nearStreakLength = 2.2f;

    [Tooltip("원거리에서 보이는 탄환 선분의 최대 길이(m)입니다.")]
    [Min(0.05f)]
    [SerializeField] private float m_farStreakLength = 9.6f;

    [Tooltip("탄환 선분이 최대 길이에 도달하는 탄착 거리(m)입니다.")]
    [Min(0.1f)]
    [SerializeField] private float m_farStreakDistance = 100.0f;

    [Tooltip("탄환 선분의 두께(m)입니다.")]
    [Min(0.005f)]
    [SerializeField] private float m_streakThickness = 0.06f;

    [Tooltip("탄환 선분의 기본 색상입니다. HDR 발광은 원본 파티클 머티리얼을 그대로 사용합니다.")]
    [SerializeField] private Color m_streakColor = new Color(1.0f, 0.82f, 0.55f, 0.84f);

    private ParticleSystem[] m_particles;
    private TrailRenderer[] m_trails;
    private Vector3 m_start;
    private Vector3 m_end;
    private float m_duration;
    private float m_elapsed;
    private bool m_waitForInitialRender;
    private bool m_configured;

    private void Awake()
    {
        CacheVisuals();
    }

    private void OnEnable()
    {
        CacheVisuals();
        m_waitForInitialRender = false;
        m_configured = false;
    }

    private void OnDisable()
    {
        m_waitForInitialRender = false;
        m_configured = false;
    }

    /// <summary>이번 발사의 확정된 총구 위치와 탄착점을 적용합니다.</summary>
    public void Configure(Vector3 start, Vector3 end)
    {
        CacheVisuals();

        Vector3 delta = end - start;
        float distance = delta.magnitude;
        if (distance <= 0.0001f)
        {
            Complete();
            return;
        }

        Vector3 direction = delta / distance;
        float visibleLength = ResolveVisibleLength(distance);
        float centerOffset = visibleLength * 0.5f;

        // 파티클 피벗이 중앙이므로 선분 중심을 앞으로 옮겨 꼬리 끝을 실제 총구에 맞춥니다.
        m_start = start + direction * centerOffset;
        m_end = end - direction * centerOffset;
        m_elapsed = 0.0f;
        m_duration = Vector3.Distance(m_start, m_end) / Mathf.Max(1.0f, m_speed);
        m_waitForInitialRender = true;

        transform.SetPositionAndRotation(m_start, Quaternion.LookRotation(direction, Vector3.up));
        PrepareParticles(visibleLength);
        m_configured = true;
    }

    private void Update()
    {
        if (!m_configured)
        {
            return;
        }

        // 발사 설정은 LateUpdate에서 들어오므로 다음 Update도 한 번 건너뛰어 총구 위치가 실제로 렌더되게 합니다.
        if (m_waitForInitialRender)
        {
            m_waitForInitialRender = false;
            return;
        }

        m_elapsed += Time.deltaTime;
        float travel01 = m_duration > 0.0f ? Mathf.Clamp01(m_elapsed / m_duration) : 1.0f;
        transform.position = Vector3.LerpUnclamped(m_start, m_end, travel01);

        if (travel01 >= 1.0f)
        {
            Complete();
        }
    }

    private void CacheVisuals()
    {
        m_particles ??= GetComponentsInChildren<ParticleSystem>(true);
        m_trails ??= GetComponentsInChildren<TrailRenderer>(true);
    }

    private float ResolveVisibleLength(float distance)
    {
        float nearLength = Mathf.Max(0.05f, m_nearStreakLength);
        float farLength = Mathf.Max(nearLength, m_farStreakLength);
        float distance01 = Mathf.Clamp01(distance / Mathf.Max(0.1f, m_farStreakDistance));
        return Mathf.Min(distance, Mathf.Lerp(nearLength, farLength, distance01));
    }

    private void PrepareParticles(float visibleLength)
    {
        if (m_particles == null)
        {
            return;
        }

        visibleLength = Mathf.Max(0.05f, visibleLength);
        float visibleThickness = Mathf.Max(0.005f, m_streakThickness);

        for (int i = 0; i < m_particles.Length; i++)
        {
            ParticleSystem particle = m_particles[i];
            if (particle == null)
            {
                continue;
            }

            if (m_overrideParticleAppearance)
            {
                ParticleSystem.MainModule main = particle.main;
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(visibleLength);
                main.startSizeY = new ParticleSystem.MinMaxCurve(visibleThickness);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(visibleThickness);
                main.startColor = new ParticleSystem.MinMaxGradient(m_streakColor);
            }

            // 풀에서 재사용할 때 이미 방출된 원본 파티클이 이전 색상이나 크기로 남지 않게 합니다.
            particle.Clear(true);
            particle.Play(true);
        }
    }

    private void Complete()
    {
        m_waitForInitialRender = false;
        m_configured = false;
        transform.position = m_end;

        if (m_particles != null)
        {
            for (int i = 0; i < m_particles.Length; i++)
            {
                m_particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        if (m_trails != null)
        {
            for (int i = 0; i < m_trails.Length; i++)
            {
                m_trails[i].Clear();
            }
        }

        gameObject.SetActive(false);
    }
}
