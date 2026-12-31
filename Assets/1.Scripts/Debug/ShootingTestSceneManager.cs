/// <summary>
/// 사격 테스트 씬에 필요한 전투 씬 연결만 제공하는 개발자용 씬 컨트롤러입니다.
/// </summary>
/// <remarks>
/// 라운드, 미션, 보상, 필드 인벤토리 같은 실제 게임 흐름은 연결하지 않습니다.
/// 적 사망 처리 설정과 입력 모드, 팀 AI의 가시 적 인식만 제공합니다.
/// </remarks>
public sealed class ShootingTestSceneManager : CombatSceneManager
{
    protected override bool UsesEffectManager => false;
    protected override bool UsesAudioManager => false;
    protected override bool UsesNoiseManager => false;
    protected override bool UsesSquadInventory => false;

    /// <summary>테스트로 생성한 가시 적은 선제 교전 여부와 관계없이 팀원이 공격할 수 있습니다.</summary>
    public override SquadEnemyAwareness SquadEnemyAwareness => SquadEnemyAwareness.AnyVisible;
}
