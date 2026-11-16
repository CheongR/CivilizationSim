using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    [Serializable]
    public class Tribe
    {
        public int Id;
        public string Name;
        public bool IsPlayerControlled;
        public int Population;
        public int SettlementId;
        public Vector2Int SettlementPosition;
        /// <summary>열매(채집한 야생 식량).</summary>
        public int StoredFood;
        /// <summary>고기(사냥). 열매보다 빨리 상한다.</summary>
        public int StoredMeat;
        public int StoredWood;
        public int StoredStone;
        public int StoredOre;
        public int StoredGrain;

        // 필수 9 "도구 3단계" — 직선 구조. 해금 판정은 ToolProgressionSystem이 맡는다.
        public ToolTier ToolTier;

        // 필수 20 "생계 구분" — 농경(밭)은 처음부터 열려있지 않고 "야생 곡물 발견"으로 해금된다.
        // 해금 조건은 TribeManager.TickTribeNeeds가 판정한다(지금은 식량 부족을 임시 트리거로
        // 쓴다 — 진짜 이벤트 선택지는 이벤트 발생기(필수 16)가 생기면 그쪽으로 옮길 ⚠ 임시).
        public bool FarmingUnlocked;

        /// <summary>"야생 곡물 발견" 이벤트를 이미 한 번 띄웠는지 — 수락/거절과 무관하게 다시 안 띄운다.</summary>
        public bool FarmingDiscoveryOffered;
        /// <summary>마지막으로 "야생 곡물 발견" 숙고가 열린 날 — 수렵채집을 택했어도 DeliberationConfig.GrainRediscoveryDays 뒤 다시 열린다.</summary>
        public int FarmingDiscoveryDay;
        public int Satisfaction;
        public int Control;
        public int FederationId;

        // 5번 "성향 시스템" — 각 0~100. 자동으로 움직이지 않는다(인구/만족도처럼 Tick마다
        // 변하는 수치가 아니라 "플레이어의 선택"으로만 바뀐다 — 아직 정복/회유/이벤트 선택지
        // 시스템이 없어서 지금은 Change* 메서드를 부르는 곳이 없다. 사회 체제 선택 화면(M1
        // 종료 지점)이 이 세 값을 조건으로 체제를 해금한다.
        public int Militancy;  // 무력
        public int Cohesion;   // 결속
        public int Tradition;  // 전통

        // 5번 "권위(Authority)" — 2026-10-28 지도자 개인 수치(Human.Authority)로 옮겼다(GameConcept.md 6.2).
        // 부족의 권위를 보고 싶으면 지도자의 권위를 본다(TribeManager.GetLeader).

        // Dictionary는 Unity가 Inspector/씬에 직렬화할 수 없는 타입이다(UAC1009 경고).
        // Tribe는 어디서도 [SerializeField]로 안 쓰고 항상 런타임에 코드로만 다루므로
        // 실제로는 문제 없지만, [NonSerialized]로 "이 필드는 Unity 직렬화 대상이 아니다"를
        // 명시해서 경고를 없앤다.
        [NonSerialized] public Dictionary<int, int> Relations;

        /// <summary>
        /// 잡(Job)이 없는 유휴 인원이 자유롭게 돌아다닐 수 있는 사각 구역(타일 좌표).
        /// 정착지가 생기면 TribeManager.AttachSettlement가 자동으로 정착지 중심 사각형을 잡아준다
        /// (<see cref="SetAutoWanderArea"/>). 아직 한 번도 안 정해졌으면(width/height 0) "구역 제한 없음"으로 취급한다.
        /// (2026-10-19 v2: 플레이어가 직접 구역을 지정하던 기능은 제거 — 사람의 활동 범위를 플레이어가 정하지 않는다)
        /// </summary>
        public RectInt WanderArea;

        /// <summary>
        /// 이 부족이 섬기는 대상(신)의 id. 플레이어 부족은 플레이어(<c>GodManager.PlayerGodId</c>),
        /// 타 부족은 비어 있거나(SimulationIds.None) 다른 대상. 분열로 떠난 부족이 플레이어를 계속 믿는지도 이 값으로 표현한다.
        /// (GameConcept.md 5장 "섬기는 대상" — 다른 신의 존재 여부는 미확정이라 필드만 먼저 둔다)
        /// </summary>
        public int WorshipTargetId = SimulationIds.None;

        /// <summary>
        /// 지도자(특수 유닛)의 Human id (GameConcept.md 4.13). 부족당 한 자리라 부족에 둔다.
        /// 집단 내 신뢰도(<c>Human.Trust</c>)가 가장 높은 사람이 맡고, 선정·교체는 LeadershipSystem이 한다.
        /// 지도자도 직접 조종할 수 없다 — 이 값은 "누구의 의견이 가장 무거운가"일 뿐이다.
        /// </summary>
        public int LeaderId = SimulationIds.None;

        public bool HasLeader => SimulationIds.IsAssigned(LeaderId);

        /// <summary>
        /// 부족이 짓기로 정했지만 아직 나무가 모자라 시작하지 못한 건물(없으면 null). BuildingPlannerSystem이 정하고,
        /// 그동안 JobAssignmentSystem이 나무 베기 점수를 올린다 — "창고가 아쉽다 → 나무를 모은다 → 짓는다".
        /// </summary>
        [NonSerialized] public BuildingType? PlannedBuilding;

        /// <summary>씨족 목록(필수 24). 사람은 Human.ClanId로 소속된다.</summary>
        [NonSerialized] public List<Clan> Clans = new List<Clan>();
        /// <summary>지금 도는 병에 대해 부족이 정한 대응(질병 숙고의 결과). 병이 그치면 None.</summary>
        public DiseasePolicy DiseasePolicy;
        /// <summary>사회 체제 갈림길에서 부족이 정한 체제(추장사회 입구). 정하기 전에는 None. 효과는 추장사회(구현 계획 6단계).</summary>
        public SocialSystem SocialSystem;
        /// <summary>지도자가 죽어 계승 숙고 중인가 — 그동안 LeadershipSystem은 지도자를 자동으로 세우지 않는다.</summary>
        public bool SuccessionPending;

        // ---- 타 부족(수치 시뮬레이션, 필수 11) — 개별 유닛 없이 수치로만 존재한다(7번 LOD). 같은 Tribe 클래스(원칙 2) ----
        /// <summary>개별 유닛이 없는 부족(인구·자원은 수치). 위치는 SettlementPosition(정착지 객체는 없다).</summary>
        public bool IsNumeric;
        /// <summary>플레이어 부족이 이 부족을 알게 됐는가(정찰 또는 접촉). 모르면 지도·정보에 나오지 않는다.</summary>
        public bool Known;
        /// <summary>도주 여지 — 정착지 둘레에서 닿는 땅의 칸 수(맵 생성 뒤 1회 BFS). 클수록 정복당하면 많이 달아난다.</summary>
        public int EscapeRoom;
        /// <summary>흡수되거나 흩어져 더 이상 없는 부족.</summary>
        public bool Dissolved;
        public int LastInteractionDay;

        /// <summary>무리 명령(터·의존·땅에 손대기·살피기). 모든 부족이 같은 구조로 갖고, 플레이어 부족의 값은 화면에서 바뀐다.</summary>
        public BandOrders Orders = new BandOrders();

        // 정찰 — 부족이 아는 사냥감 무리의 자리(JobAssignmentSystem의 정찰·사냥패). 행동 기억이라 저장하지 않는다.
        /// <summary>정찰꾼이 사냥감 무리를 보고 온 것이 있는가. 다음 날 사냥패가 떠나면 지운다.</summary>
        [NonSerialized] public bool HasHerdSighting;
        [NonSerialized] public Vector2Int HerdSightingTile;
        [NonSerialized] public int HerdSightingHerdId;
        [NonSerialized] public int HerdSightingDay;
        /// <summary>다음 정찰이 나갈 방향(8방향 가운데 몇 번째). 날마다 다음 방향으로 돈다.</summary>
        [NonSerialized] public int ScoutDirectionIndex = -1;
        /// <summary>방향(8방향)마다 다음 정찰이 나갈 거리(칸). 0이면 아직 가 보지 않은 방향 — BehaviorConfig.ScoutDistance로 간다. 끝까지 가서 무리를 못 본 방향은 ScoutDistanceStep만큼 늘어난다.</summary>
        [NonSerialized] public int[] ScoutReach = new int[8];
        /// <summary>방향(8방향)마다 정찰꾼이 사냥감 무리를 본 적이 있는가. 하나라도 있으면 정찰은 그 방향들만 돈다. 가 봤는데 무리가 없으면 지운다.</summary>
        [NonSerialized] public bool[] HerdKnownInDirection = new bool[8];
        /// <summary>HerdKnownInDirection이 켜진 방향에서 무리를 마지막으로 본 칸 — 그 방향의 다음 정찰은 이 칸으로 간다.</summary>
        [NonSerialized] public Vector2Int[] HerdKnownTile = new Vector2Int[8];
        /// <summary>정찰꾼이 마지막으로 "무리가 작다"(BehaviorConfig.HuntPartyMinHerd 미만)고 보고 온 날 — 그 뒤 한동안은 다시 살피러 가지 않는다.</summary>
        [NonSerialized] public int LastSmallHerdDay = -1000;
        /// <summary>마지막으로 사냥패가 떠난 날. 그 뒤 BehaviorConfig.HuntPartyCooldownDays 동안은 다시 보내지 않는다.</summary>
        [NonSerialized] public int LastHuntPartyDay = -1000;

        public Clan GetClan(int clanId)
        {
            for (int i = 0; i < Clans.Count; i++)
            {
                if (Clans[i].Id == clanId)
                {
                    return Clans[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 해석자가 읽어 부족에 퍼진 신탁의 뜻(4.3). 효과 기간 동안 부족 전체의 행동 점수에 얹힌다(JobAssignmentSystem).
        /// 실현 여부는 OracleSystem이 기간이 끝날 때 본다.
        /// </summary>
        public CivilizationSim.Simulation.OracleIntent ActiveOracle;
        public int OracleDaysLeft;
        public float OracleStrength = 1f;

        /// <summary>
        /// 믿음 — 이 부족 사람들이 무언가를 함께 믿는 힘의 크기(GameConcept.md 4.2). 플레이어의 행동 자원이지만 **플레이어의 것이 아니라
        /// 문명의 것**이라 부족에 둔다(타 부족도 같은 구조, 원칙 2). 플레이어는 GodManager를 통해 빌려 쓴다.
        /// 하루 몇 분의 1씩 움직여서 float. 증감 규칙은 BeliefSystem.
        /// </summary>
        public float BeliefPool;

        /// <summary>이 부족이 믿는 내용 목록(6.3). 분류는 없다 — 역사에서 생긴 문장들이 쌓인다.</summary>
        [NonSerialized] public List<BeliefContent> BeliefContents = new List<BeliefContent>();

        /// <summary>믿음 내용이 이 일에 얹는 행동 점수의 합(강도 비례). 예: "땅은 기른 자를 먹인다" → 농경 ↑.</summary>
        public float GetBeliefJobBonus(CivilizationSim.Jobs.JobType type)
        {
            float bonus = 0f;

            for (int i = 0; i < BeliefContents.Count; i++)
            {
                BeliefContentDefinition definition = BeliefContents[i].Definition;

                if (definition.JobBonus != 0f && definition.JobBonusType == type)
                {
                    bonus += definition.JobBonus * BeliefContents[i].Strength / 100f;
                }
            }

            return bonus;
        }

        public BeliefContent FindBeliefByOrigin(BeliefOrigin origin)
        {
            for (int i = 0; i < BeliefContents.Count; i++)
            {
                if (BeliefContents[i].Definition.Origin == origin)
                {
                    return BeliefContents[i];
                }
            }

            return null;
        }

        public BeliefContent FindBelief(BeliefContentDefinition definition)
        {
            for (int i = 0; i < BeliefContents.Count; i++)
            {
                if (BeliefContents[i].Definition == definition)
                {
                    return BeliefContents[i];
                }
            }

            return null;
        }

        /// <summary>이 태그의 개입 비용 배율 — 맞는 믿음 내용 중 가장 싼 것. 맞는 게 없으면 1.</summary>
        public float GetCostMultiplier(BeliefTag interventionTags)
        {
            float multiplier = 1f;

            for (int i = 0; i < BeliefContents.Count; i++)
            {
                if (BeliefContents[i].Definition.Matches(interventionTags))
                {
                    multiplier = Mathf.Min(multiplier, BeliefContents[i].CostMultiplier);
                }
            }

            return multiplier;
        }

        /// <summary>
        /// 어긋난 개입인가 — 이 부족이 특정 짐승(사슴·새·늑대)에 대한 믿음을 갖고 있는데, 이 개입의 짐승은 그 어느 것과도 맞지 않는다
        /// ("흰 사슴을 믿는 부족 앞의 검은 늑대", GameConcept.md 4.2). 짐승이 아닌 개입이나 짐승 믿음이 없는 부족은 어긋나지 않는다.
        /// </summary>
        public bool IsMismatchedAnimal(BeliefTag interventionTags)
        {
            const BeliefTag species = BeliefTag.Deer | BeliefTag.Bird | BeliefTag.Wolf;

            if ((interventionTags & species) == 0)
            {
                return false;
            }

            bool hasSpeciesBelief = false;

            for (int i = 0; i < BeliefContents.Count; i++)
            {
                BeliefContentDefinition definition = BeliefContents[i].Definition;

                if ((definition.Tags & species) == 0)
                {
                    continue;
                }

                hasSpeciesBelief = true;

                if (definition.Matches(interventionTags))
                {
                    return false;
                }
            }

            return hasSpeciesBelief;
        }

        /// <summary>이 태그의 개입 효과 배율 — 맞는 믿음 내용 중 가장 센 것. 맞는 게 없으면 1.</summary>
        public float GetEffectMultiplier(BeliefTag interventionTags)
        {
            float multiplier = 1f;

            for (int i = 0; i < BeliefContents.Count; i++)
            {
                if (BeliefContents[i].Definition.Matches(interventionTags))
                {
                    multiplier = Mathf.Max(multiplier, BeliefContents[i].EffectMultiplier);
                }
            }

            return multiplier;
        }

        public Tribe(int id, string name, int settlementId, Vector2Int settlementPosition, bool isPlayerControlled = false)
        {
            Id = id;
            Name = name;
            IsPlayerControlled = isPlayerControlled;
            SettlementId = settlementId;
            SettlementPosition = settlementPosition;
            Population = 0;
            StoredFood = 0;
            StoredMeat = 0;
            StoredWood = 0;
            StoredStone = 0;
            StoredOre = 0;
            StoredGrain = 0;
            FarmingUnlocked = false;
            FarmingDiscoveryOffered = false;
            ToolTier = ToolTier.Stone;
            Satisfaction = 50;
            Control = 60;
            FederationId = SimulationIds.None;
            Militancy = 0;
            Cohesion = 0;
            Tradition = 0;
            Relations = new Dictionary<int, int>();
        }

        public int GetRelationTo(int otherTribeId)
        {
            if (Relations.TryGetValue(otherTribeId, out int relation))
            {
                return relation;
            }

            return 0;
        }

        public void SetRelationTo(int otherTribeId, int value)
        {
            Relations[otherTribeId] = Mathf.Clamp(value, -100, 100);
        }

        public void ChangeRelationTo(int otherTribeId, int delta)
        {
            SetRelationTo(otherTribeId, GetRelationTo(otherTribeId) + delta);
        }

        public TribeRelationState GetRelationState(int otherTribeId)
        {
            int relation = GetRelationTo(otherTribeId);

            if (relation <= -50)
            {
                return TribeRelationState.Hostile;
            }

            if (relation >= 50)
            {
                return TribeRelationState.Friendly;
            }

            return TribeRelationState.Neutral;
        }

        /// <summary>
        /// 정착지가 새로 생기거나 위치가 바뀌었을 때 Tribe가 참조할 위치 정보만 동기화한다.
        /// 인구·자원은 5번 "확정된 설계 결정"(부족이 정착지보다 먼저 존재)에 따라
        /// Tribe가 직접 소유하므로, 여기서 Settlement 값으로 덮어쓰지 않는다.
        /// 인구는 <see cref="AddPopulation"/>, 자원은 <see cref="AddFood"/>/<see cref="AddWood"/> 참고.
        /// </summary>
        public void RecalculateFromSettlement(Settlement settlement)
        {
            if (settlement == null)
            {
                return;
            }

            SettlementId = settlement.Id;
            SettlementPosition = settlement.Position;
        }

        public void AddPopulation(int amount)
        {
            Population = Mathf.Max(0, Population + amount);
        }

        public void AddFood(int amount)
        {
            StoredFood = Mathf.Max(0, StoredFood + amount);
        }

        public void AddMeat(int amount)
        {
            StoredMeat = Mathf.Max(0, StoredMeat + amount);
        }

        /// <summary>창고에서 먹을 것을 덜어 낸다 — 빨리 상하는 고기부터, 다음 열매, 다음 곡물. 실제로 덜어 낸 양을 돌려준다.</summary>
        public int ConsumeFood(int need)
        {
            int fromMeat = Mathf.Min(StoredMeat, need);
            StoredMeat -= fromMeat;
            int fromFruit = Mathf.Min(StoredFood, need - fromMeat);
            StoredFood -= fromFruit;
            int fromGrain = Mathf.Min(StoredGrain, need - fromMeat - fromFruit);
            StoredGrain -= fromGrain;
            return fromMeat + fromFruit + fromGrain;
        }

        public void AddWood(int amount)
        {
            StoredWood = Mathf.Max(0, StoredWood + amount);
        }

        public void AddStone(int amount)
        {
            StoredStone = Mathf.Max(0, StoredStone + amount);
        }

        public void AddOre(int amount)
        {
            StoredOre = Mathf.Max(0, StoredOre + amount);
        }

        public void AddGrain(int amount)
        {
            StoredGrain = Mathf.Max(0, StoredGrain + amount);
        }

        /// <summary>식량 수요 계산에 쓰는 전체 식량 — 수렵채집(열매·고기)과 농경(곡물)을
        /// 합산한다. "둘 다 끝까지 유효한 길"이어야 하므로(5번) 소비·잉여 판정 모두 이 합계를 쓴다.</summary>
        public int TotalFood => StoredFood + StoredMeat + StoredGrain;

        /// <summary>다음 단계로 한 칸 올린다. 이미 철기면 아무 일도 안 한다(직선 구조, 끝에서 멈춤).</summary>
        public void AdvanceToolTier()
        {
            if (ToolTier < ToolTier.Iron)
            {
                ToolTier = (ToolTier)((int)ToolTier + 1);
            }
        }

        public void ChangeMilitancy(int delta)
        {
            Militancy = Mathf.Clamp(Militancy + delta, 0, 100);
        }

        public void ChangeCohesion(int delta)
        {
            Cohesion = Mathf.Clamp(Cohesion + delta, 0, 100);
        }

        public void ChangeTradition(int delta)
        {
            Tradition = Mathf.Clamp(Tradition + delta, 0, 100);
        }

        /// <summary>정착지 위치가 바뀔 때마다 호출된다.</summary>
        public void SetAutoWanderArea(Vector2Int center, int radius)
        {
            int size = Mathf.Max(1, radius) * 2 + 1;
            WanderArea = new RectInt(center.x - radius, center.y - radius, size, size);
        }
    }
}
