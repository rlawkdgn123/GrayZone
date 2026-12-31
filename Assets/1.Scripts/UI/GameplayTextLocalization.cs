using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 화면에 표시되는 한국어 TMP 문구를 고른 언어로 바꿉니다. 원문을 기억해 두었다가 언어를 바꾸면 되돌리거나 다시 번역합니다.
/// </summary>
/// <remarks>영어 표는 이 파일에, 일본어·중국어 표는 <see cref="LocalizationTable"/>에 있습니다. 번역이 없으면 영어, 영어도 없으면 원문입니다.</remarks>
internal static class GameplayTextLocalization
{
    private static readonly Dictionary<string, string> English = new()
    {
        ["조작법 열기"] = "Open Controls",
        ["이 게임의 <color=#FFCD29><b>목표</b></color>는 <color=#FFCD29>정해진 시간 동안 몰려오는 적들을 전부 처치</color>하고 <color=#FFCD29>셸터를 지켜내는 것</color>입니다. <b>조작키</b>는 <sprite name=\"Key_H\">를 눌러서 언제든지 <b>확인</b>하실 수 있습니다."] = "Your <color=#FFCD29><b>goal</b></color> is to\n<color=#FFCD29>defeat every enemy that attacks within the time limit</color>\nand <color=#FFCD29>protect the shelter</color>.\n\nPress <sprite name=\"Key_H\"> at any time to view the <b>controls</b>.",
        ["<color=#FFCD29><b>정비 단계</b></color>에서는 각 <color=#FFCD29><b>정해진 위치</b>에 설치 할 수 있는 <b>함정</b></color>이 표시 됩니다. 설치하고 싶은 함정에 위치해서 <sprite name=\"Key_F\">를 눌러 <sprite name=\"TrapResource\"><color=#FFCD29>자원을 소모하여 <b>설치</b></color> 할 수 있습니다."] = "During the <color=#FFCD29><b>preparation phase</b></color>,\n<color=#FFCD29><b>traps</b> you can build</color> are shown at <color=#FFCD29><b>set locations</b></color>.\n\nStand at a trap and press <sprite name=\"Key_F\">\nto spend <sprite name=\"TrapResource\"><color=#FFCD29>materials and <b>build</b></color> it.",
        ["보유한 자원을 활용하여 <color=#FFCD29><b>함정</b>을 설치</color>하고 <color=#FFCD29>팀원들의 <b>능력</b>을 이용</color>해 몰려오는 모든 위협을 제거하세요. 모든 정비를 마치셨으면 <sprite name=\"Key_Z\">를 3초간 눌러 시작합니다."] = "Use your materials to <color=#FFCD29>build <b>traps</b></color>\nand <color=#FFCD29>your squad's <b>skills</b></color> to eliminate every threat.\n\nWhen you are ready, hold <sprite name=\"Key_Z\"> for 3 seconds to begin.",
        ["시작하려면"] = "To start",
        ["새 게임"] = "New Game",
        ["불러오기"] = "Load Game",
        ["설정"] = "Settings",
        ["크레딧"] = "Credits",
        ["나가기"] = "Quit",
        ["바로 읽기"] = "Reveal text",
        ["대사 넘기기"] = "Next line",
        ["필요한 제작 아이템은 든든히 챙겨 가"] = "Pack the supplies\nyou'll need.",
        ["준비가 끝나면 정문 앞 경비 담당자에게 가면 돼."] = "When you're ready,\nsee the guard at\nthe main gate.",
        ["회색 안개가 행운을 가져다주길…"] = "May the gray mist\nbring you luck…",
        ["모아 온 재료로 제작 아이템을 구매하거나 제조실을 업그레이드할 수 있어."] = "Use the materials you found\nto buy supplies or upgrade\nthe workshop.",
        ["강화 인간이라도 준비가 허술하면 위험할 거야."] = "Even enhanced humans\nneed to come prepared.",
        ["어디 불편한 곳이 있는 거야?"] = "Anything hurting?",
        ["강화 인간이라도 전투가 끝나면 몸 상태를 확인하는 걸 잊지 마."] = "Even enhanced humans\nneed a checkup after a fight.",
        ["돌아왔구나. 어디 불편한 곳은 없어?"] = "You're back.\nAny aches or pains?",
        ["다음 전투 전에 대원들 몸 상태도 확인해 줘. 치료가 필요하면 내가 돌볼게."] = "Check the squad before\nthe next fight. I'll treat\nanyone who's hurt.",
        ["깜박한 건 없지? 문밖에선 내가 대신 챙겨 줄 수 없거든."] = "Got everything? Once you're\noutside, I can't fetch it\nfor you.",
        ["준비됐으면 나한테 말해. 출격을 도와줄게."] = "Ready? Talk to me and I'll\nget you through the gate.",
        ["점검은 끝났어?"] = "All checked out?",
        ["지난 전투에서 얻은 자원으로 전투 업그레이드를 마쳤다면 출격해도 좋아."] = "Spend what you earned\non combat upgrades,\nthen head out.",
        ["이번에도 우리가 이겨 낼 거야!"] = "We'll make it through\nthis one too!",
        ["이곳은 짙은 회색 안개 지대라 변이체의 시야를 가려 줄 테니까."] = "The thick gray mist here\nkeeps the Mutants\nfrom seeing us.",
        ["다른 곳도 별일 없겠지? 조금 더 둘러봐야겠어."] = "I hope the others are safe.\nI'll take another look\naround.",
        ["여긴 우리의 마지막 터전이야."] = "This is the last home\nwe have.",
        ["나도 너희처럼 직접 나서서 지킬 수 있으면 좋을 텐데…"] = "I wish I could get out there\nand defend it with you…",
        ["전투 업그레이드해서 지정 사수로 배치해 줘."] = "Get the combat upgrade\nand assign me as a marksman.",
        ["이번엔 우리도 엄호 사격으로 힘을 보태고 싶어!"] = "Let us give you some\ncovering fire this time!",
        ["강화 인간인 너희 셋의 힘이 필요해."] = "We need all three of you.\nWe need your enhanced\nabilities.",
        ["밖에서는 상황에 맞춰 내가 지시를 전할 거야. 준비가 되면 정문의 준경에게 말을 걸어 줘."] = "I'll be on the radio.\nFind Jungyeong at the gate\nwhen you're ready.",
        ["이번 공격도 막아내느라 다들 고생 많았어."] = "Good work holding off\nthat attack, everyone.",
        ["다음 공격에 쓸 물건부터 챙겨. 출격 준비가 끝나면 정문에서 준경을 만나 줘."] = "Stock up for the next fight,\nthen meet Jungyeong\nat the main gate.",
        ["나린 언니, 난 준비 다 됐다구!"] = "Narin, I'm all set!",
        ["아까 내 솜씨 봤지? 다음에도 기대해도 좋아!"] = "Saw what I did out there?\nJust wait till next time!",
        ["저도 준비는 마쳤어요. 다 같이 무사히 돌아오면 좋겠네요."] = "I'm ready too. I hope we all\nmake it back safely.",
        ["같이 돌아와서 다행이에요. 저도 이제야 한숨 돌리겠네요."] = "I'm glad we all made it back.\nI can finally catch my breath.",
        ["출격에 쓸 제작 아이템부터 살펴볼까? 제조실 업그레이드도 할 수 있어."] = "Need supplies for the mission? We can upgrade the workshop, too.",
        ["필요한 제작 아이템을 골라 봐. 가지고 있는 재료로 구매할 수 있어."] = "Pick what you need. You can pay with materials.",
        ["제조실을 업그레이드하면 다음 전투를 준비할 때도 도움이 될 거야."] = "An upgraded workshop will help us prepare for the next fight.",
        ["대원들 상태부터 살펴볼래? 아니면 의료실 업그레이드를 할 거야?"] = "Want to check on the squad or upgrade the infirmary?",
        ["대원을 치료 슬롯에 배치하고 진료를 시작해 줘. 내가 잘 돌볼게."] = "Assign someone to a bed and start treatment. I'll take care of them.",
        ["지금은 치료가 필요한 대원이 없네. 전투 후엔 몸 상태를 꼭 확인해 줘."] = "No one needs treatment. Check back after the next fight.",
        ["지금은 쓸 수 있는 치료 슬롯이 없어. 대원들이 무리하지 않게 살펴봐 줘."] = "No beds are available. Make sure the squad takes it easy.",
        ["다친 대원을 더 돌볼 수 있도록 의료실을 업그레이드해 줄래?"] = "Could you upgrade the infirmary? I'd like to treat more of our wounded.",
        ["전투 업그레이드를 할지 바로 출격할지 정해 줘."] = "Want to upgrade our defenses or head out now?",
        ["우리의 보금자리가 무너지지 않게 부탁해. 그리고 꼭 무사히 돌아와."] = "Keep our home safe. And come back in one piece.",
        ["함정을 선택해서 재료를 지급하면 방어선을 강화할 수 있어. 강화할 항목을 골라 줘."] = "Choose a trap and spend materials to strengthen our defenses.",
        ["수류탄은 광범위의 적을 섬멸하기에 적절한 아이템이지"] = "A grenade can clear\na whole group of enemies.",
        ["전투에 나가기전에 준비하고 가는게 어때"] = "How about stocking up\nbefore you head out?",
        ["기본 총기데미지 증가"] = "Increases base firearm damage",
        ["캐릭터 최대 생명력 증가"] = "Increases max HP",
        ["제작시설"] = "Workshop",
        ["의료시설"] = "Infirmary",
        ["화염 범위와 지속시간 증가"] = "Larger, longer-lasting flames",
        ["가시 함정 데미지 증가"] = "More spike damage",
        ["스파이크 데미지 증가"] = "More spike damage",
        ["폭발 범위 증가"] = "Larger blast radius",
        ["폭발 데미지 증가"] = "More blast damage",
        ["이동 속도 감소 강화"] = "Slows enemies further",
        ["도트딜 데미지 증가"] = "More damage over time",
        ["건강"] = "Healthy",
        ["중상"] = "Severe Injury",
        ["치명상"] = "Critical",
        ["알 수 없음"] = "Unknown",
        ["레벨"] = "Level",
        ["최대"] = "Max",
        ["블로터"] = "Bloater",
        ["스크래처"] = "Scratcher",
        ["변이체"] = "Mutant",
        ["뮤턴트"] = "Mutant",
        ["크러셔"] = "Crusher",
        ["하울러"] = "Howler",
        ["스토커"] = "Stalker",
        ["제한 없음"] = "Unlimited",
        ["모든 캐릭터 공용"] = "All Characters",
        ["Trap을 업그레이드하지 못했습니다."] = "Could not upgrade the fire barrel.",
        ["Spike를 업그레이드하지 못했습니다."] = "Could not upgrade the spike trap.",
        ["Explosive를 업그레이드하지 못했습니다."] = "Could not upgrade the mine.",
        ["Shooter를 업그레이드하지 못했습니다."] = "Could not upgrade fire support.",
        ["Wire를 업그레이드하지 못했습니다."] = "Could not upgrade the barbed wire.",
        ["기획"] = "Game Design",
        ["김장후 김정현"] = "Janghu Kim\nJunghyeon Kim",
        ["조민기 이영해 조현정"] = "Mingi Jo\nYeonghae Lee\nHyeonjeong Jo",
        ["하영화"] = "Yeonghwa Ha",
        ["아트"] = "Art",
        ["프로그래머"] = "Programming",
        ["돌아가기"] = "Back",
        ["가시 함정"] = "Spike Trap",
        ["강화"] = "Boost",
        ["개당 재료"] = "Cost per Item",
        ["건설 재료"] = "Build Parts",
        ["경상"] = "Minor Injury",
        ["구매 수량"] = "Quantity",
        ["구매 후 잔여"] = "After Purchase",
        ["누구부터 진료 해줄까?"] = "Who needs treatment?",
        ["레벨 달성 시 잠금해제"] = "Level Locked",
        ["만들고 싶은 게 있어?"] = "Need something made?",
        ["방어 강화 재료"] = "Defense Parts",
        ["사용 가능"] = "Available",
        ["설명"] = "Description",
        ["소유한 재료"] = "In Stock",
        ["수류탄"] = "Grenade",
        ["시설 업그레이드시 해제"] = "Upgrade to Unlock",
        ["아이템"] = "Items",
        ["어떤걸 원해?"] = "What do you need?",
        ["업그레이드"] = "Upgrade",
        ["여기에 설명이 들어간다"] = "Description",
        ["예나"] = "Yena",
        ["석진"] = "Seokjin",
        ["준경"] = "Jungyeong",
        ["진호"] = "Jinho",
        ["을 사용하여 의료실을 업그레이드 하시겠어요?"] = "to upgrade the Infirmary?",
        ["의료실"] = "Infirmary",
        ["의료실 담당자"] = "Medic",
        ["의료실 업그레이드"] = "Infirmary Upgrade",
        ["이름"] = "Name",
        ["자원 50"] = "50 Materials",
        ["전투 업그레이드"] = "Combat Upgrades",
        ["전투출격 Battle"] = "Deploy",
        ["정말 출격 하실건가요?"] = "Deploy now?",
        ["정문"] = "Main Gate",
        ["제작"] = "Craft",
        ["제작 재료"] = "Craft Parts",
        ["제조실"] = "Workshop",
        ["제조실 담당자"] = "Crafter",
        ["제조실 업그레이드"] = "Workshop Upgrade",
        ["지뢰"] = "Mine",
        ["지불할 재료"] = "Cost",
        ["지원 사격"] = "Fire Support",
        ["지원 사격 인원 한 명을 더 배치합니다."] = "Adds one support unit.",
        ["진료"] = "Treat",
        ["진료 시작"] = "Start Treatment",
        ["찰과상"] = "Abrasion",
        ["철조망"] = "Barbed Wire",
        ["총 필요 재료"] = "Total Cost",
        ["최대레벨입니다"] = "Max Level",
        ["출격"] = "Deploy",
        ["출격 담당자"] = "Dispatch",
        ["출격 준비 됐어?"] = "Ready to deploy?",
        ["취소"] = "Cancel",
        ["치료 대상"] = "Patient",
        ["치료 슬롯"] = "Bed",
        ["치료 슬롯 01"] = "Bed 01",
        ["치료 슬롯 02"] = "Bed 02",
        ["치료 슬롯 03"] = "Bed 03",
        ["치료 슬롯 1개 해금"] = "Unlocks one bed",
        ["치료가 필요해?"] = "Need treatment?",
        ["치료할 대상 없음"] = "No Patients",
        ["함정 선택"] = "Select Trap",
        ["함정 설치 재료"] = "Trap Materials",
        ["화염병"] = "Molotov",
        ["화염통"] = "Fire Barrel",
        ["회복약"] = "Medkit",
        ["회복포션"] = "Medkit",
        ["Space바를 누르면 SKIP"] = "Press Space to Skip",
        ["구역 이동 중"] = "Traveling",
        ["초기화 중"] = "Initializing",
        ["로딩 중"] = "Loading",
        ["HP를 회복한다"] = "Restores HP.",
        ["큰 데미지를 준다"] = "Deals heavy damage.",
        ["지역에 큰 데미지를 준다"] = "Deals heavy damage in an area.",
        ["[C] 전술 가속"] = "[C] Tactical Boost",
        ["[P] 튜토리얼 건너뛰기"] = "[P] Skip Tutorial",
        ["길게 눌러서 구조"] = "Hold to Rescue",
        ["나린"] = "Narin",
        ["청솔"] = "Cheongsol",
        ["서하"] = "Seoha",
        ["남은 공세"] = "Waves",
        ["다음 공세까지"] = "Next Wave",
        ["다음 공세에 대비하십시오"] = "Prepare for the wave.",
        ["다음 페이지로"] = "Next Page",
        ["데모 종료"] = "Demo Complete",
        ["마지막 저장 지점 부터"] = "Last Checkpoint",
        ["비어 있음"] = "Empty",
        ["쉘터로 복귀"] = "Return",
        ["쉘터로 복귀합니다"] = "Returning to Shelter",
        ["신속 기동"] = "Rapid Advance",
        ["업그레이드 코스트"] = "Upgrade Cost",
        ["업그레이드 효과"] = "Effect",
        ["업그레이드에 필요한 자원이 부족합니다"] = "Not enough materials to upgrade.",
        ["외곽 방어선"] = "Perimeter",
        ["외곽 방어선이 공격받고 있습니다."] = "Perimeter under attack.",
        ["잠김"] = "Locked",
        ["적 처치 수"] = "Kills",
        ["처치한 적 수"] = "Kills",
        ["정비 건너뛰기"] = "Skip Preparation",
        ["정비 시간"] = "Preparation Time",
        ["정비 시간이 시작됩니다"] = "Preparation has begun.",
        ["정상"] = "Normal",
        ["타이틀로"] = "To Title",
        ["튜토리얼"] = "Tutorial",
        ["팀원 전체의 이동속도와 행동속도를 증가시킵니다"] = "Increases movement and action speed for the whole squad.",
        ["플레이해 주셔서 감사합니다."] = "Thanks for playing.",
        ["함정 설치 자원"] = "Trap Materials",
        ["함정과 전투 상태를 점검하십시오"] = "Check traps and gear.",
        ["확정"] = "Confirm",
        ["획득 자원"] = "Loot",
        ["캐릭터 상태"] = "Status",
        ["이곳은 미션 오브젝트입니다."] = "This is a mission objective.",
        ["키 사용법이 표시됩니다."] = "The controls will appear on screen.",
        ["가만히 있으세요. 제가 치료해드릴게요!"] = "Hold still. I'll patch you up!",
        ["그래. 수리에 집중해 줘. 우리가 지켜 줄게."] = "Right. Focus on the repairs. We'll cover you.",
        ["그럼 방어선 정비를 계속하자."] = "Let's get back to preparing the defenses.",
        ["그럼 오른쪽 터널부터 가볼까요?"] = "Shall we check the tunnel on the right first?",
        ["나랑 서하가 양쪽을 맡을게. 솔이는 정문을 수리해 줘."] = "Seoha and I will cover both sides. Cheongsol, repair the main gate.",
        ["나린! 들려? 지금 긴급한 상황이야! 대규모 변이체가 접근 중인 게 확인되었어! 정비는 어디까지 끝났어?"] = "Narin, do you copy? This is urgent. A large group of Mutants is approaching! How far along are the repairs?",
        ["너무 아프시면 꼭 말씀해주셔야 해요!"] = "Tell me if it hurts too much!",
        ["놈들이 오기 전에 수리를 마쳐야 해. 다른 방면 상황은 내가 확인할게. 너희는 그쪽 방어선을 지켜 줘."] = "Finish the repairs before they arrive. I'll check the other fronts. Hold your defensive line.",
        ["다들 준비해. 정문을 지키자."] = "Get ready, everyone. Hold the main gate.",
        ["둘 다 자리 잡았지? 그럼 수리는 나한테 맡겨!"] = "You're both in position? Then leave the repairs to me!",
        ["든든하네요. 적이 몰려와도 잘 막아낼 수 있겠는걸요."] = "That's reassuring. We can hold them off when they come.",
        ["무리하지 마. 상태가 나빠지면 바로 말해."] = "Don't push yourself. Tell me if you feel worse.",
        ["무슨 일이야?"] = "What happened?",
        ["빨리 가보죠!"] = "Let's get moving!",
        ["생각보다 손상이 적네. 좋아, 수리 끝!"] = "Less damage than I expected. All right, repairs are done!",
        ["수리 완료 확인했어. 이제 접근하는 변이체를 막아 줘. 다음 정비 시간에는 함정과 정문 상태를 다시 확인하고."] = "Repairs confirmed. Hold off the approaching Mutants. Check the traps and main gate during the next break.",
        ["알겠어. 서하, 포착된 변이체들을 확인해 줘."] = "Copy. Seoha, check on those Mutants.",
        ["어때, 내 특수탄? 제법이지?"] = "What do you think of my special ammo? Pretty good, huh?",
        ["여기는 상황실. 방어선 인근에서 소수의 변이체 반응을 확인했어. 먼저 처리하고 정비를 시작해 줘."] = "Command here. We've detected a few Mutants near the perimeter. Clear them out before you start repairs.",
        ["우선 처치는 완료했어요. 걸으실 수 있으시겠어요?"] = "That's the first aid done. Can you walk?",
        ["으윽... 이 자식들이 갑자기 나타나서 지뢰 폭발에 같이 휘말렸어..."] = "Ugh... They came out of nowhere. I got caught in the mine blast.",
        ["응, 걸을 수 있어. 고마워!"] = "Yeah, I can walk. Thanks!",
        ["이거 대단하다구! 잘 봐?"] = "This is going to be great. Watch closely!",
        ["이동 중 적 발견! 블로터야. 변이체는 유형마다 움직임과 위협 방식이 다르니 방심하지 마."] = "Enemy spotted! It's a Bloater. Each Mutant moves and attacks differently, so stay sharp.",
        ["이제 남은 건 다리 쪽이야. 이동하자."] = "Only the bridge sector is left. Let's move.",
        ["이제 정문만 수리하면 돼. 마치고 복귀하자."] = "Only the main gate needs repairs now. Finish up and head back.",
        ["이쪽은 걱정 말아요."] = "Don't worry about us.",
        ["잠깐, 언니! 이번엔 내가 할게. 보여 줄 게 있거든!"] = "Wait! My turn. I've got something to show you!",
        ["저도 같이 확인할게요."] = "I'll check with you.",
        ["전방에 셋. 처리할게."] = "Three up ahead. I'll handle them.",
        ["좋아, 가보자고!"] = "All right, let's go!",
        ["좋아. 다리쪽 설치랑 보수는 내가 맡을게!"] = "Okay. I'll set up and repair the traps by the bridge!",
        ["좋아. 이제 합류해서 적을 막자."] = "Good. Regroup and hold them off.",
        ["좋아. 이쯤에 함정들을 배치하고, 닳은 것들은 수리하자."] = "Good. Set traps around here and repair any damaged ones.",
        ["터널 안쪽에도 적이 더 있어요. 조심해요."] = "There are more enemies inside the tunnel. Be careful.",
        ["한 곳에 몰렸어. 수류탄으로 처리하자."] = "They're grouped up. Use a grenade.",
        ["함께 막아내요."] = "We'll hold them off together.",
        ["함정 설치는 끝난 것 같네. 이동하자."] = "Looks like the traps are set. Let's move.",
        ["함정 설치는 끝났어. 정문 수리를 해야 해."] = "The traps are in place. We need to repair the main gate.",
        ["헤헤, 그렇지? 그럼 이제 정비하러 가자!"] = "Heh, right? Now let's get those repairs done!",
        ["확인했어."] = "Copy that.",
        ["효과적이네."] = "That worked.",
        ["- 다운된 동료에게 다가가 F키를 길게 눌러 구조합니다. - 서하의 스킬로도 구조할 수 있습니다. - 제한 시간 안에 구조하지 못하면 그 동료는 이번 전투에서 이탈합니다."] = "- Near a downed ally, <color=#FFCD29>hold</color> <key=F> <color=#FFCD29>to rescue</color> them.<line-height=75px>\n- Seoha's skill can also rescue allies.<line-height=75px>\n- If not rescued in time, the ally is <color=#FFCD29>out</color> of<line-height=55px>\nthis battle.",
        ["- 마우스 우클릭으로 조준합니다. - 마우스 좌클릭으로 사격합니다. - 캐릭터마다 특징이 다른 총기를 사용합니다."] = "- <color=#FFCD29><font=\"GmarketSansTTFBold SDF\">Right-click</font></color> to <color=#FFCD29><font=\"GmarketSansTTFBold SDF\">aim</font></color>.<line-height=75px>\n- <color=#FFCD29><font=\"GmarketSansTTFBold SDF\">Left-click</font></color> to <color=#FFCD29><font=\"GmarketSansTTFBold SDF\">fire</font></color>.<line-height=75px>\n- <color=#FFCD29>Each character</color> uses a <color=#FFCD29>different weapon</color>.",
        ["- 목표 지점을 조준하고 Q 또는 E를 눌러 동료에게 위치 사수를 지시합니다. - 조작 중인 캐릭터를 제외한 두 동료에게 각각 지시할 수 있습니다. - 표시된 두 지점에 동료를 한 명씩 배치하세요."] = "- <color=#FFCD29>Aim at a spot</color>, then press <key=Qkey> or <key=Ekey> to<line-height=55px>\norder an ally to <color=#FFCD29>hold position</color>.<line-height=75px>\n- You can give <color=#FFCD29>separate orders</color> to the two allies<line-height=55px>\nyou are not controlling.<line-height=75px>\n- Place one ally at each marked spot.",
        ["- 방어전은 정비와 전투를 반복하며 진행됩니다. - 전투 시간이 끝나도 남은 적을 모두 처치해야 전투 단계가 끝납니다. - 정문이 파괴되지 않도록 지키세요."] = "- Prep and combat phases alternate.<line-height=75px>\n- When time runs out, <color=#FFCD29>defeat all remaining<line-height=55px>\nenemies to end combat</color>.<line-height=75px>\n- Keep the main gate from being destroyed.",
        ["- 정문에 다가가 F키를 누르고 있으면 수리합니다. - 한 번 수리할 때마다 함정 재료 10개를 사용해 내구도를 10%씩 회복합니다."] = "- Near the main gate, <color=#FFCD29>hold</color> <key=F> <color=#FFCD29>to repair</color> it.<line-height=75px>\n- <color=#FFCD29>Each repair</color> uses <key=Trap_Resources_icon> <color=#FFCD29>10 trap materials</color> and<line-height=55px>\n<color=#FFCD29>restores 10% durability</color>.",
        ["- 정문은 방어전에서 지켜야 할 대상입니다. - 정문이 파괴되지 않도록 지키는 것이 목표입니다. - 표시된 경로를 따라 정문으로 이동하세요."] = "- <color=#FFCD29>The main gate is what you must defend</color>.<line-height=75px>\n- Your goal is to keep it from being destroyed.<line-height=75px>\n- Follow the marked path to the main gate.",
        ["- 청사진이나 손상된 함정에 다가가 F키로 설치·수리합니다(함정 재료 사용). - 철조망: 적을 느리게 합니다. - 지뢰: 밟은 적 주변에 큰 폭발 피해를 줍니다. - 화염통: 쏘거나 폭발에 휘말리면 불길을 남깁니다. - 가시 함정: 밟은 적을 경직시키고 큰 피해를 줍니다."] = "- Hold <key=F> at a blueprint or damaged trap<line-height=55px>\nto <color=#FFCD29>build or repair</color>. (Uses trap materials)<line-height=75px>\n- <font=\"GmarketSansTTFBold SDF\">Barbed Wire</font>: Slows enemies.<line-height=75px>\n- <font=\"GmarketSansTTFBold SDF\">Mine</font>: Heavy blast damage around it.<line-height=75px>\n- <font=\"GmarketSansTTFBold SDF\">Fire Barrel</font>: Leaves flames when hit.<line-height=75px>\n- <font=\"GmarketSansTTFBold SDF\">Spike Trap</font>: Heavy damage and stagger.",
        ["- 키보드 상단 1~3번 키로 조작할 캐릭터를 변경합니다. - 캐릭터마다 사용하는 무기와 스킬이 다릅니다. - 변이체는 유형마다 움직임과 공격 방식이 다릅니다. 유형에 맞는 캐릭터로 바꿔 대응합니다. - 2번을 눌러 청솔로 변경하세요."] = "- Press <key=1,2,3> to <color=#FFCD29>switch characters</color>.<line-height=75px>\n- Weapons and skills differ by character.<line-height=75px>\n- Mutant types move and attack differently.<line-height=55px>\nSwitch to a character suited to each type.<line-height=75px>\n- Press <key=2key> to <color=#FFCD29>switch to Cheongsol</color>.",
        ["- C키로 현재 캐릭터의 스킬을 사용합니다. - 스킬은 캐릭터마다 다르며, 쓰고 나면 쿨타임이 지나야 다시 쓸 수 있습니다. - 청솔의 스킬은 범위 피해와 화상을 주는 특수탄 장전입니다."] = "- Press <key=C> to <color=#FFCD29>use your character's skill</color>.<line-height=75px>\n- Each character has a different skill. After use,<line-height=55px>\nit must cool down before you can use it again.<line-height=75px>\n- Cheongsol loads special rounds that deal<line-height=55px>\narea damage and burn enemies.",
        ["- G키를 통해 투척물 모드로 전환합니다. - 투척물 모드에서 좌클릭으로 투척합니다. - 투척물 모드에서 마우스 휠 스크롤과 탭 키를 통해 투척물 변경이 가능합니다. - 투척물은 소모품으로, 쉘터 제조실에서 제작하실 수 있습니다."] = "- Press <key=G> to <color=#FFCD29>enter or exit throwable mode</color>.<line-height=75px>\n- In throwable mode, <color=#FFCD29>left-click to throw</color>.<line-height=75px>\n- Use the <color=#FFCD29>mouse wheel</color> or <key=Tabkey> to<line-height=55px>\nswitch throwables.<line-height=75px>\n- Throwables are consumable.<line-height=55px>\n<color=#FFCD29>Craft them in the shelter workshop</color>.",
        ["- Q 또는 E를 길게 누르면 해당 동료가 위치 사수를 멈추고 복귀합니다. - CapsLock을 누르면 두 동료를 한 번에 복귀시킵니다."] = "Hold Q or E to recall the corresponding ally.\nPress Caps Lock to recall both allies.",
        ["- WASD로 이동합니다. - Shift를 누르고 있으면 달립니다. - Ctrl로 앉고, Space로 점프합니다."] = "- <key=WASD> to <color=#FFCD29>move</color>.<line-height=75px>\n- Hold <key=Shift> to <color=#FFCD29>sprint</color>.<line-height=75px>\n- <key=Ctrl> to <color=#FFCD29>crouch</color>, <key=Space> to <color=#FFCD29>jump</color>.",
        ["01. 이동"] = "01. Movement",
        ["02. 사격"] = "02. Shooting",
        ["03. 투척물"] = "03. Throwables",
        ["04. 캐릭터 변경"] = "04. Switch Characters",
        ["05. 청솔 스킬"] = "05. Cheongsol's Skill",
        ["06. 함정 설치 및 동료 구조"] = "06. Traps and Rescue",
        ["07. 정문 이동"] = "07. Go to the Main Gate",
        ["08. 위치 사수 명령"] = "08. Hold Position",
        ["09. 정문 수리"] = "09. Repair the Gate",
        ["10. 위치 사수 복귀"] = "10. Recall Allies",
        ["11. 방어전 진입"] = "11. Start the Defense",
        ["2번을 눌러 청솔로 변경하세요."] = "Press 2 to switch to Cheongsol.",
        ["동료 구조"] = "Rescue an Ally",
        ["동료 구조 (F 길게 누르기 : 구조)"] = "Rescue (hold F)",
        ["두 목표 지점에 동료를 한 명씩 배치하세요."] = "Place one ally at each marked position.",
        ["마커를 따라 다음 지점으로 이동하세요."] = "Follow the marker to the next location.",
        ["목표 위치로 이동하세요."] = "Move to the objective.",
        ["방어선 정비"] = "Prepare Defenses",
        ["방어선 정비 (F : 설치 / 수리)"] = "Prepare defenses (F: build / repair)",
        ["방어전"] = "Defense",
        ["방어전 (Q / E : 위치 사수 지시, C : 스킬, G : 투척물)"] = "Defense (Q/E: hold position, C: skill, G: throwables)",
        ["변이체를 모두 처치하세요."] = "Eliminate all Mutants.",
        ["사격"] = "Shooting",
        ["사격 (우클릭 : 조준, 좌클릭 : 사격)"] = "Right-click to aim. Left-click to fire.",
        ["스킬"] = "Skill",
        ["스킬 사용 (C : 스킬 사용)"] = "Use Skill (C)",
        ["아악!!"] = "Aah!",
        ["오른쪽 터널로 이동하세요."] = "Move to the tunnel on the right.",
        ["우측 상단 미션 오브젝트를 확인하세요."] = "Check the objective at the top right.",
        ["위치 사수"] = "Hold Position",
        ["위치 사수 (조준 후 Q / E : 동료에게 위치 사수 지시)"] = "Aim, then press Q or E to order an ally to hold.",
        ["위치 사수 복귀"] = "Recall Allies",
        ["위치 사수 복귀 (Q / E 길게 누르기 : 복귀, CapsLock : 모두 복귀)"] = "Hold Q/E to recall one ally. Caps Lock recalls both.",
        ["위치 사수 중인 동료들을 복귀시키세요."] = "Recall the allies holding position.",
        ["이동"] = "Movement",
        ["이동 (WASD : 이동, Shift : 달리기, Ctrl: 앉기, Space: 점프)"] = "WASD: move · Shift: sprint · Ctrl: crouch · Space: jump",
        ["이동 (WASD : 이동, Shift : 달리기)"] = "WASD: move · Shift: sprint",
        ["적에게 사격하세요."] = "Shoot the enemy.",
        ["정문 수리 (F 누르고 있기 : 수리)"] = "Repair the gate (hold F)",
        ["정문으로 이동하세요."] = "Move to the main gate.",
        ["정문을 수리하세요"] = "Repair the main gate.",
        ["정문을 수리하세요."] = "Repair the main gate.",
        ["정문을 지키며 남은 적을 모두 처치하세요."] = "Protect the gate and clear the remaining enemies.",
        ["짜잔! 새로 만든 특수탄이야!"] = "Ta-da! I made some new special ammo!",
        ["청솔 스킬 (우클릭 : 조준, 좌클릭 : 특수탄 사격)"] = "Cheongsol's skill (right-click: aim, left-click: fire)",
        ["청솔을 구조하세요."] = "Rescue Cheongsol.",
        ["청솔의 특수탄으로 블로터를 처치하세요."] = "Use Cheongsol's special ammo to defeat the Bloater.",
        ["캐릭터 변경 (상단 1~3번)"] = "Switch characters (1–3)",
        ["캐릭터 변경 (키보드 상단 1~3 : 캐릭터 변경, 2 : 청솔)"] = "1–3: switch characters · 2: Cheongsol",
        ["투척물"] = "Throwables",
        ["투척물 (G : 투척물 모드 진입/해제, 좌클릭 : 투척, 휠 스크롤 / Tab : 투척물 변경)"] = "G: toggle throwables · Left-click: throw · Wheel/Tab: cycle",
        ["투척물을 선택해 사용하고, 적을 모두 처치하세요."] = "Select and use a throwable, then defeat all enemies.",
        ["튜토리얼이 끝났습니다. 전투를 준비하세요"] = "Tutorial complete. Prepare for combat.",
        ["표시를 따라 함정을 설치 및 수리하세요."] = "Follow the markers to build and repair traps.",
        ["함정을 설치 및 수리하세요."] = "Build and repair traps.",
        ["C를 눌러 스킬을 사용하세요."] = "Press C to use your skill.",
        ["C를 눌러 스킬을 활성화하세요."] = "Press C to activate your skill.",
        ["F를 길게 누르면 안내를 넘깁니다."] = "Hold F to continue.",
        ["를 길게 누르면 안내를 넘깁니다."] = "Hold to continue",
        ["G키를 눌러 수류탄을 투척하세요"] = "Press G, then left-click to throw a grenade.",
        ["G키를 다시 눌러 투척물을 집어넣으실 수 있습니다."] = "Press G again to put away your throwable.",
        ["Q/E(꾹) 또는 CapsLock으로 동료를 복귀시키세요."] = "Hold Q/E or press Caps Lock to recall allies.",
        ["Q/E를 눌러 위치를 명령하세요"] = "Press Q or E to order an ally to hold position.",
        ["도현"] = "Dohyeon",
        ["쉘터 리더"] = "Shelter Leader",
        ["셸터 리더"] = "Shelter Leader",
        ["탐사대원"] = "Scout",
        ["캐릭터 변경"] = "Switch Characters",
        ["위치 사수 복귀 (Q / E 길게 누르기)"] = "Recall allies (hold Q/E)",
        ["사용 완료"] = "Used",
        ["치료 완료"] = "Treatment Complete",
        ["안녕하세요."] = "Hello.",
        ["오늘도 무사하길."] = "Stay safe out there.",
        ["제작 화면을 열 수 없습니다."] = "Cannot open the crafting screen.",
        ["제작 시작 중 오류가 발생했습니다."] = "Could not start crafting.",
        ["제작에 필요한 재료가 부족합니다."] = "Not enough crafting materials.",
        ["이미 제작 중인 슬롯입니다."] = "This slot is already crafting.",
        ["잠긴 제작 슬롯입니다."] = "This crafting slot is locked.",
        ["아직 해금되지 않은 레시피입니다."] = "This recipe is still locked.",
        ["제작 수량을 확인하세요."] = "Check the crafting quantity.",
        ["캐릭터 선택 목록을 찾을 수 없습니다."] = "Character selection is unavailable.",
        ["출격 캐릭터를 정확히 3명 선택해야 합니다."] = "Select exactly three characters to deploy.",
        ["출격 캐릭터 3명을 확정했습니다."] = "Three characters confirmed for deployment.",
        ["출격하지 못했습니다. 캐릭터 확정과 씬 설정을 확인하세요."] = "Could not deploy. Check the squad and scene settings.",
        ["출격 캐릭터는 최대 3명까지 선택할 수 있습니다."] = "You can deploy up to three characters.",
        ["전투 씬으로 이동하지 못했습니다."] = "Could not enter the combat area.",
        ["업그레이드 완료"] = "Upgrade Complete",
        ["감염체가 몰려옵니다. 거점을 지키세요. 라운드가 끝나면 잠시 휴식이 주어집니다."] = "The infected are closing in. Hold your position.\n\nYou'll get a short break between waves.",
        ["적의 진입속도를 늦추고 소량의 데미지를 줍니다"] = "Slows enemies and deals light damage.",
        ["위치 사수(Q,E)"] = "Hold Position (Q, E)",
        ["투척물이 부족합니다!"] = "Out of throwables!",
        ["방어선에서 너무 떨어졌어. 복귀하자."] = "We're too far from the line. Let's head back.",
        ["너무 멀리 온것 같은데? 이러다 혼나겠다..돌아가자!"] = "Did we go too far? We're gonna get in trouble... Let's go back!",
        ["조금 멀어진 것 같네요, 돌아가야겠어요."] = "We've strayed a little far. We should head back.",
        ["공세 종료까지"] = "Wave Ends In",
        ["전투시간"] = "Combat Time",
        ["휴식시간"] = "Break Time",
        ["전투가 시작됩니다"] = "Combat has begun.",
        ["방어전이 종료되었습니다. 귀환하십시오."] = "Defense complete. Return to the shelter.",
        ["외곽 방어선을 수비하세요"] = "Defend the Perimeter",
        ["몰려드는 적을 저지하십시오."] = "Hold off the incoming enemies.",
        ["정문이 손상되고 있습니다."] = "The main gate is taking damage.",
        ["정문이 곧 무너집니다!"] = "The main gate is about to fall!",
        ["정문이 파괴되었습니다."] = "The main gate was destroyed.",
        ["스쿼드 전원이 전투에서 이탈했습니다."] = "The entire squad is out of action.",
        ["소모 없음"] = "No Cost",
        ["자원이 부족합니다!"] = "Not enough materials!",
        ["외곽 방어선이 위험합니다!"] = "The perimeter is in danger!",
        ["전투이탈"] = "Out",
        ["부상"] = "Injured",
        ["화염 탄환"] = "Flame Rounds",
        ["강력한 화염 탄환을 장전합니다."] = "Loads powerful flame rounds.",
        ["특수탄 장전 중"] = "Loading Special Rounds",
        ["응급 치료"] = "First Aid",
        ["전체 팀원을 회복 또는 구조합니다."] = "Heals or rescues the whole squad.",
        ["클레이모어"] = "Claymore",
        ["밟히면 정면으로 폭발해 앞쪽 적에게 피해를 줍니다"] = "Explodes forward when triggered, damaging enemies in front.",
        ["쏘거나 폭발에 휘말리면 불길을 남깁니다."] = "Leaves flames when shot or caught in an explosion.",
        ["쏘거나 폭발에 휘말리면 불길을 남깁니다. 받는 사격 피해는 1로 고정됩니다."] = "Leaves flames when shot or caught in an explosion.\nTakes only 1 damage per shot.",
        ["화염 지대"] = "Fire Zone",
        ["범위 안에 머무는 적에게 지속 화염 피해를 줍니다"] = "Burns enemies that stay inside the area.",
        ["밟은 적 주변을 폭발시켜 큰 피해를 줍니다"] = "Explodes when stepped on, dealing heavy area damage.",
        ["밟은 적에게 경직과 함께 큰 피해를 줍니다."] = "Staggers enemies that step on it and deals heavy damage.",
        ["획득"] = "Pick Up",
        ["상호작용"] = "Interact",
        ["의무실"] = "Infirmary",
        ["25 소모"] = "Costs 25",
        ["설치"] = "Build",
        ["수리"] = "Repair",
        ["정문 수리"] = "Repair Gate",
        ["내구도가 가득 찼습니다"] = "Durability full",
        ["선택버튼"] = "Select",
        ["출격버튼"] = "Deploy",
        ["이 게임의 목표는 정해진 시간동안 몰 려오는 적들을 전부 처치하고 셸터를 지켜내는 것입니다. 조작키는 키를 눌러서 언제든 확인하실 수 있습니다."] = "Defeat the incoming enemies and defend the shelter until time runs out.\n\nYou can check the controls at any time.",
        ["<line-height=39px>정비를 마치셨으면 <sprite name=\"Key_Z\">를 3초간 눌러 바로 공세를 시작합니다."] = "<line-height=39px>Hold <sprite name=\"Key_Z\"> for 3 seconds to start the wave when ready.",
    };

    private static readonly Dictionary<TMP_Text, LocalizedLabel> Translated = new();
    private static readonly HashSet<TMP_Text> KeepsAuthoredSize = new();
    private static readonly (Regex Pattern, string Text)[] Formats =
    {
        (new Regex(@"^을 사용하여 (.+?)(?:을|를) 업그레이드 하시겠어요\?$"), "to upgrade the $1?"),
        (new Regex(@"^(\d+)레벨 아이템 해금$"), "Unlocks level $1 items"),
        (new Regex(@"^지원 사격 인원 \+(\d+)$"), "Fire support +$1"),
        (new Regex(@"^(\d+)일$"), "$1d"),
        (new Regex(@"^(.+) x(\d+)$"), "$1 ×$2"),
        (new Regex(@"^(.+) Lv\.(\d+)$"), "$1\nLv. $2"),
        (new Regex(@"^F를 누르고 있으면 함정 재료를 사용해 내구도를 ([0-9.]+)%씩 회복합니다\.$"), "Hold F to spend trap materials and restore $1% durability."),
        (new Regex(@"^(.+) \(내구도\s*:\s*(.+)\)$"), "$1 (Durability: $2)"),
        (new Regex(@"^(.+) ([0-9]+)개 제작 완료\s*·\s*보유 ([0-9]+) → ([0-9]+)$"), "Crafted $2 × $1 · Stock $3 → $4"),
        (new Regex(@"^남은 제작 횟수:\s*(.+)$"), "Crafts Left: $1"),
        (new Regex(@"^남은 일자:\s*(.+)$"), "Days Left: $1"),
        (new Regex(@"^남은 수량:\s*(.+)$"), "Remaining: $1"),
        (new Regex(@"^남은 적\s+(\d+)$"), "Enemies Left: $1"),
        (new Regex(@"^목표\s+(\d+)$"), "Objective $1"),
        (new Regex(@"^자원\s+(\d+)$"), "$1 Materials"),
        (new Regex(@"^이름\s*:\s*(.+)$"), "Name: $1"),
        (new Regex(@"^상태\s*:\s*(.+)$"), "Status: $1"),
        (new Regex(@"^지속 시간\s+([0-9.]+)초$"), "Duration: $1s"),
        (new Regex(@"^쿨타임\s+([0-9.]+\s*/\s*[0-9.]+)초$"), "Cooldown: $1s"),
        (new Regex(@"^위치 사수\(Q,E\)\s+(.+)$"), "Hold Position (Q, E)\n$1"),
        (new Regex(@"^(\d+) 소모$"), "Costs $1"),
        (new Regex(@"^(.+) \(일회성\)$"), "$1 (Single Use)"),
        (new Regex(@"^지속 시간\s+([0-9.]+ / [0-9.]+)초$"), "Duration: $1s"),
        (new Regex(@"^원격 구조 중\s+([0-9.]+)초$"), "Remote Rescue: $1s"),
        (new Regex(@"^회복량 ([0-9.]+)% \(구조 시 회복량 ([0-9.]+)\)$"), "Heals $1% ($2 HP on rescue)"),
        (new Regex(@"^화염 탄환 (\d+ / \d+)$"), "Flame Rounds $1"),
        (new Regex(@"^\[(.+)\] 튜토리얼 건너뛰기$"), "[$1] Skip Tutorial"),
        (new Regex(@"^\[([^\]]+)\] (화염 탄환|신속 기동|응급 치료)$"), "[$1] $2"),
        (new Regex(@"^(.+) x(\d+) 획득$"), "Pick up $1 ×$2"),
        (new Regex(@"^(.+) 획득$"), "Pick up $1"),
        (new Regex(@"^(.+?) <color=#([0-9A-Fa-f]{8})>(.+)</color>$"), "$1  <color=#$2>$3</color>"),
    };

    private static readonly Regex Hangul = new("[가-힣]");
    private static readonly Regex LineHeightPrefix = new(@"^<line-height=[^>]*>");
    private static SettingsLanguage s_language;

    private sealed class LocalizedLabel
    {
        internal string Original;
        internal string Displayed;
        internal bool FitsToBounds;
        internal float OriginalMin;
        internal float OriginalMax;

        internal void RestoreLayout(TMP_Text label)
        {
            if (!FitsToBounds)
            {
                return;
            }

            label.enableAutoSizing = false;
            label.fontSizeMin = OriginalMin;
            label.fontSizeMax = OriginalMax;
            label.fontSize = OriginalSize;
            FitsToBounds = false;
        }

        internal float OriginalSize;
    }

    internal static event System.Action<SettingsLanguage> LanguageChanged;

    internal static SettingsLanguage Language => s_language;

    /// <summary>한국어 원문을 그대로 보여 주는 상태가 아니면 true입니다.</summary>
    internal static bool IsTranslating => s_language != SettingsLanguage.Korean;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Application.quitting -= StopListening;
        Application.quitting += StopListening;
        KeepsAuthoredSize.Clear();
        Translated.Clear();
        s_language = SettingsLanguage.Korean;
    }

    /// <summary>재생이 끝나면 번역을 멈춥니다.</summary>
    /// <remarks>에디터에서는 재생을 멈춰도 정적 이벤트가 남습니다. 해제하지 않으면 편집 중인 씬의 원문이 번역문으로 바뀝니다.</remarks>
    private static void StopListening()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadSavedLanguage()
    {
        try
        {
            string path = SaveFilePaths.GetSettingPath();
            if (File.Exists(path))
            {
                SettingData data = JsonUtility.FromJson<SettingData>(File.ReadAllText(path));
                ApplyLanguage(data?.gameplay?.language ?? SettingsLanguage.Korean);
            }
        }
        catch (System.Exception error)
        {
            Debug.LogWarning($"[GameplayTextLocalization] Could not load language: {error.Message}");
        }
    }

    // The title can be opened directly without the Bootstrap scene and its settings manager.
    internal static bool SaveStandaloneLanguage()
    {
        try
        {
            string path = SaveFilePaths.GetSettingPath();
            JObject settings = File.Exists(path)
                ? JObject.Parse(File.ReadAllText(path))
                : JObject.Parse(JsonUtility.ToJson(new SettingData()));
            if (settings["gameplay"] is not JObject gameplay)
            {
                gameplay = new JObject();
                settings["gameplay"] = gameplay;
            }

            gameplay["language"] = (int)Language;
            SaveFilePaths.EnsureSaveDirectory();
            File.WriteAllText(path, settings.ToString());
            return true;
        }
        catch (System.Exception error)
        {
            Debug.LogError($"[GameplayTextLocalization] Could not save language: {error.Message}");
            return false;
        }
    }

    internal static string Translate(string text)
    {
        if (!IsTranslating || string.IsNullOrEmpty(text) || !Hangul.IsMatch(text))
        {
            return text;
        }

        string key = LocalizationTable.NormalizeKey(text);
        if (TryLookup(key, out string value))
        {
            return value;
        }

        for (int formatIndex = 0; formatIndex < Formats.Length; formatIndex++)
        {
            var format = Formats[formatIndex];
            Match match = format.Pattern.Match(key);
            if (match.Success)
            {
                string template = LocalizationTable.TryGetFormat(s_language, formatIndex, out string localizedFormat)
                    ? localizedFormat
                    : format.Text;
                string translated = match.Result(template);
                for (int i = 1; i < match.Groups.Count; i++)
                {
                    // "25 소모 + 경고"처럼 이어 붙인 문구는 조각마다 다시 번역합니다.
                    string part = match.Groups[i].Value;
                    string localizedPart = Translate(part);
                    if (localizedPart != part)
                    {
                        translated = translated.Replace(part, localizedPart);
                    }
                }
                return translated;
            }
        }

        return text;
    }

    private static bool TryLookup(string key, out string value)
    {
        return LocalizationTable.TryGetGameplay(s_language, key, out value) || English.TryGetValue(key, out value);
    }

    /// <summary>언어를 바꾸고 지금 떠 있는 문구를 모두 다시 표시합니다.</summary>
    internal static void ApplyLanguage(SettingsLanguage language)
    {
        language = LocalizationTable.Validate(language);
        if (s_language == language)
        {
            return;
        }

        // 다른 번역에서 바로 바꿀 때도 한국어 원문에서 다시 번역하도록 먼저 되돌립니다.
        foreach (var binding in Translated)
        {
            if (binding.Key == null)
            {
                continue;
            }

            binding.Value.RestoreLayout(binding.Key);
            if (binding.Key.text == binding.Value.Displayed)
            {
                binding.Key.text = binding.Value.Original;
            }
        }

        Translated.Clear();
        s_language = language;
        LocalizationFonts.Apply(language);
        if (IsTranslating)
        {
            RefreshLabels();
        }

        LanguageChanged?.Invoke(Language);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsTranslating)
        {
            RefreshLabels();
        }
    }

    private static void RefreshLabels()
    {
        foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            UpdateText(label);
        }
    }

    private static void OnTextChanged(Object sender)
    {
        if (Application.isPlaying && IsTranslating && sender is TMP_Text label && label != null)
        {
            string before = label.text;
            UpdateText(label);
            if (label.text != before)
            {
                // 매 프레임 원문을 다시 쓰는 라벨도 이번 프레임부터 번역문으로 그립니다. 하지 않으면 원문이 화면에 남습니다.
                label.ForceMeshUpdate();
            }
        }
    }

    private static void OnSceneUnloaded(UnityEngine.SceneManagement.Scene scene)
    {
        KeepsAuthoredSize.RemoveWhere(label => label == null);
        if (Translated.Count == 0)
        {
            return;
        }

        var labels = new List<TMP_Text>(Translated.Keys);
        labels.RemoveAll(label => label != null);
        foreach (var label in labels)
        {
            Translated.Remove(label);
        }
    }

    // Measure the displayed translation before starting a reveal. A language change can also
    // replace the line while it is typing, so release the character limit when it finishes.
    internal static System.Collections.IEnumerator RevealLine(TMP_Text label, float charactersPerSecond, bool unscaled)
    {
        label.maxVisibleCharacters = 0;
        string measured = null;
        int count = 0;
        float visible = 0f;
        while (true)
        {
            if (measured != label.text)
            {
                measured = label.text;
                label.ForceMeshUpdate();
                count = label.textInfo.characterCount;
            }

            visible += charactersPerSecond * (unscaled ? Time.unscaledDeltaTime : Time.deltaTime);
            if (charactersPerSecond <= 0f || visible >= count)
                break;

            label.maxVisibleCharacters = Mathf.FloorToInt(visible);
            yield return null;
        }
        label.maxVisibleCharacters = int.MaxValue;
    }

    /// <summary>글자 길이에 맞춰 배경이 늘어나는 문구는 번역문이 길어도 글자 크기를 줄이지 않습니다.</summary>
    internal static void KeepAuthoredSize(TMP_Text label)
    {
        if (label == null || !KeepsAuthoredSize.Add(label))
        {
            return;
        }

        if (Translated.TryGetValue(label, out var binding))
        {
            binding.RestoreLayout(label);
        }
    }

    internal static string GetOriginalText(TMP_Text label)
    {
        return Translated.TryGetValue(label, out var binding) && label.text == binding.Displayed
            ? binding.Original
            : label.text;
    }

    private static void UpdateText(TMP_Text label)
    {
        string original = label.text;
        if (Translated.TryGetValue(label, out var previous) && original == previous.Displayed)
        {
            return;
        }

        // 튜토리얼 본문은 번역표의 원문 앞에 줄 간격 태그가 붙어 있습니다. 태그를 떼고 번역한 뒤 다시 붙입니다.
        Match lineHeight = LineHeightPrefix.Match(original ?? string.Empty);
        if (lineHeight.Success && Translate(original) == original)
        {
            SetText(label, original.Substring(lineHeight.Length), fitToBounds: false, prefix: lineHeight.Value);
            return;
        }

        SetText(label, original);
    }

    internal static void SetText(TMP_Text label, string original, string englishSource = null, bool fitToBounds = true, string prefix = "")
    {
        string localized = Translate(englishSource ?? original);
        if (englishSource != null && (!IsTranslating || localized == englishSource))
        {
            localized = original;
        }

        SetTranslated(label, prefix + original, prefix + localized, fitToBounds);
    }

    /// <summary>이미 번역을 마친 문구를 표시합니다. 언어를 바꾸면 <paramref name="original"/>로 되돌립니다.</summary>
    internal static void SetTranslated(TMP_Text label, string original, string localized, bool fitToBounds = true)
    {
        Translated.TryGetValue(label, out LocalizedLabel binding);
        binding?.RestoreLayout(label);
        if (localized == original)
        {
            Translated.Remove(label);
            label.text = original;
            return;
        }

        binding ??= new LocalizedLabel();
        binding.Original = original;
        binding.Displayed = localized;
        Translated[label] = binding;
        label.text = localized;

        // Keep the authored font and maximum size. Only fit translated labels whose text exceeds their bounds.
        if (!fitToBounds || KeepsAuthoredSize.Contains(label) || label.enableAutoSizing || label.font == null)
        {
            return;
        }

        Rect bounds = label.rectTransform.rect;
        Vector4 margin = label.margin;
        float width = bounds.width - margin.x - margin.z;
        float height = bounds.height - margin.y - margin.w;
        if (width <= 0f || height <= 0f)
        {
            return;
        }

        Vector2 preferred = label.GetPreferredValues(localized, width, float.PositiveInfinity);
        if (preferred.x <= width && preferred.y <= height)
        {
            return;
        }

        binding.FitsToBounds = true;
        binding.OriginalSize = label.fontSize;
        binding.OriginalMin = label.fontSizeMin;
        binding.OriginalMax = label.fontSizeMax;
        label.fontSizeMax = binding.OriginalSize;
        label.fontSizeMin = Mathf.Max(1f, binding.OriginalSize * 0.5f);
        label.enableAutoSizing = true;
    }
}
