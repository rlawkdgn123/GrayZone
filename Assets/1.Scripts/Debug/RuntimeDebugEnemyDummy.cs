using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 런타임 디버그 트레이너가 만든 고정 사격 더미임을 표시하고 행동·사망을 막습니다.
/// </summary>
/// <remarks>
/// 적 프리팹의 히트박스와 체력은 그대로 사용하므로 실제 사격 판정과 히트 피드백을 확인할 수 있습니다.
/// 체력은 과녁 규칙으로 1에서 멈추며, AI와 이동 컴포넌트만 비활성화합니다.
/// </remarks>
[DisallowMultipleComponent]
public sealed class RuntimeDebugEnemyDummy : MonoBehaviour
{
    /// <summary>더미 설정을 적용합니다. 생성 직후 한 번 호출합니다.</summary>
    public void Initialize()
    {
        EnemyHealth health = GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.ExcludeFromCombatStats = true;
            health.SetTargetKillRule(true, TutorialTargetKillRule.Never);
        }

        EnemyController controller = GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        EnemyTargetSensor sensor = GetComponent<EnemyTargetSensor>();
        if (sensor != null)
        {
            sensor.enabled = false;
        }

        EnemyAttack attack = GetComponent<EnemyAttack>();
        if (attack != null)
        {
            attack.enabled = false;
        }

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            agent.enabled = false;
        }
    }
}
