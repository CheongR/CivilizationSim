using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 부족 고르기 — 게임을 시작하면 한 지역에 부족 2~4개가 스스로 살고(M0ScenarioConfig), 플레이어는 아직 어느 부족에도 머물지 않는다.
    /// 플레이어는 짐승에 깃들어(빙의, 이 동안은 믿음이 들지 않음) 땅과 부족들을 살피고, 깃든 짐승이 마음에 드는 부족의 정착지 곁에 있을 때
    /// Enter를 누르면 그 부족에 머문다. 그 부족이 플레이어 부족이 되고(Tribe.IsPlayerControlled — 3번 원칙 2), 성소가 그 정착지에 선다.
    /// 고르지 않은 부족은 사람 유닛이 빠지고 수치만 남는 이웃 부족이 된다(RivalTribeSystem.AdoptAsNeighbor, 7번 LOD).
    /// 고르는 것은 플레이어가 머물 곳이지 사람에게 내리는 명령이 아니다 — 사람들은 플레이어가 왔는지 모른다(3번 원칙 3).
    /// 위기·긴급 멈춤·첫 시련은 플레이어 부족이 정해진 뒤에 시작한다(CrisisSystem, UrgentEventSystem, TrialSystem이 플레이어 부족만 본다).
    /// </summary>
    public class TribeSelectionSystem : MonoBehaviour
    {
        [SerializeField] private M0ScenarioSetup scenarioSetup;
        [SerializeField] private GodManager godManager;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private CameraController cameraController;

        private readonly List<Tribe> candidates = new List<Tribe>();

        /// <summary>플레이어가 부족을 골랐다(고른 부족).</summary>
        public event Action<Tribe> TribeChosen;

        /// <summary>깃든 짐승 곁에 있어 지금 머물 수 있는 부족. 없으면 null.</summary>
        public Tribe NearbyCandidate { get; private set; }

        /// <summary>아직 플레이어 부족이 없고, 고를 부족이 남아 있다.</summary>
        public bool IsChoosing => godManager != null && godManager.PlayerTribe == null && Candidates.Count > 0;

        /// <summary>고를 수 있는 부족 — 사람 유닛으로 사는, 아직 아무도 머물지 않은 부족.</summary>
        public IReadOnlyList<Tribe> Candidates
        {
            get
            {
                candidates.Clear();

                if (tribeManager == null)
                {
                    return candidates;
                }

                for (int i = 0; i < tribeManager.Tribes.Count; i++)
                {
                    Tribe tribe = tribeManager.Tribes[i];

                    if (!tribe.IsNumeric && !tribe.Dissolved && !tribe.IsPlayerControlled && CountAlive(tribe) > 0)
                    {
                        candidates.Add(tribe);
                    }
                }

                return candidates;
            }
        }

        private int ChooseRadius => scenarioSetup != null && scenarioSetup.Config != null ? scenarioSetup.Config.ChooseRadius : 8;
        private int Day => simulationManager != null ? simulationManager.CurrentDay : 1;

        private void Awake()
        {
            scenarioSetup = scenarioSetup != null ? scenarioSetup : FindAnyObjectByType<M0ScenarioSetup>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            settlementManager = settlementManager != null ? settlementManager : FindAnyObjectByType<SettlementManager>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            cameraController = cameraController != null ? cameraController : FindAnyObjectByType<CameraController>();
        }

        private void Update()
        {
            NearbyCandidate = null;

            if (!IsChoosing || possessionSystem == null || !possessionSystem.IsPossessing || possessionSystem.Possessed == null)
            {
                return;
            }

            NearbyCandidate = FindNearby(possessionSystem.Possessed.Tile);

            if (NearbyCandidate != null && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                Choose(NearbyCandidate);
            }
        }

        /// <summary>그 부족에 머문다 — 플레이어 부족이 되고, 나머지 시작 부족은 이웃 부족(수치)이 된다. 이미 플레이어 부족이 있으면 false.</summary>
        public bool Choose(Tribe tribe)
        {
            if (tribe == null || godManager == null || godManager.PlayerTribe != null || tribe.IsNumeric || tribe.IsPlayerControlled)
            {
                return false;
            }

            List<Tribe> others = new List<Tribe>(Candidates);
            others.Remove(tribe);

            Vector2Int site = GetSite(tribe);
            tribe.IsPlayerControlled = true;
            // 플레이어 부족은 플레이어를 섬긴다(5번 "섬기는 대상"). 섬긴다고 믿는 건 아니다 — 사람들은 아직 플레이어를 모른다
            tribe.WorshipTargetId = GodManager.PlayerGodId;
            godManager.SetSanctum(site);
            possessionSystem?.Release();

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.TribeChosen,
                $"당신은 {tribe.Name} 곁에 머물기로 했다.", tribeId: tribe.Id, position: site));

            for (int i = 0; i < others.Count; i++)
            {
                BecomeNeighbor(others[i]);
            }

            cameraController?.FocusOn(new Vector2(site.x + 0.5f, site.y + 0.5f));
            TribeChosen?.Invoke(tribe);
            return true;
        }

        /// <summary>그 부족의 자리 — 정착지가 있으면 정착지, 없으면 살아 있는 사람들의 가운데.</summary>
        public Vector2Int GetSite(Tribe tribe)
        {
            if (SimulationIds.IsAssigned(tribe.SettlementId) && settlementManager != null)
            {
                Settlement settlement = settlementManager.GetSettlement(tribe.SettlementId);

                if (settlement != null)
                {
                    return settlement.Position;
                }
            }

            Vector2 sum = Vector2.zero;
            int count = 0;

            if (humanManager != null)
            {
                for (int i = 0; i < humanManager.Humans.Count; i++)
                {
                    Human human = humanManager.Humans[i];

                    if (human.IsAlive && human.TribeId == tribe.Id)
                    {
                        sum += human.Position;
                        count++;
                    }
                }
            }

            return count > 0 ? Vector2Int.RoundToInt(sum / count) : tribe.SettlementPosition;
        }

        /// <summary>살아 있는 사람 수.</summary>
        public int CountAlive(Tribe tribe)
        {
            int count = 0;

            if (humanManager == null)
            {
                return 0;
            }

            for (int i = 0; i < humanManager.Humans.Count; i++)
            {
                if (humanManager.Humans[i].IsAlive && humanManager.Humans[i].TribeId == tribe.Id)
                {
                    count++;
                }
            }

            return count;
        }

        private Tribe FindNearby(Vector2Int position)
        {
            Tribe best = null;
            float bestDistance = ChooseRadius + 0.5f;
            IReadOnlyList<Tribe> list = Candidates;

            for (int i = 0; i < list.Count; i++)
            {
                float distance = Vector2Int.Distance(GetSite(list[i]), position);

                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = list[i];
                }
            }

            return best;
        }

        /// <summary>사람 유닛을 빼고 수치만 남는 이웃 부족으로 바꾼다. 정착지와 건물도 지도에서 빠지고, 이웃 부족 표시가 그 자리에 선다.</summary>
        private void BecomeNeighbor(Tribe tribe)
        {
            Vector2Int site = GetSite(tribe);
            int population = 0;

            if (humanManager != null)
            {
                for (int i = 0; i < humanManager.Humans.Count; i++)
                {
                    Human human = humanManager.Humans[i];

                    if (human.IsAlive && human.TribeId == tribe.Id)
                    {
                        human.ClearJob();
                        human.Departed = true;
                        population++;
                    }
                }
            }

            if (SimulationIds.IsAssigned(tribe.SettlementId))
            {
                settlementManager?.RemoveSettlement(tribe.SettlementId);
            }

            buildingManager?.RemoveBuildingsOfTribe(tribe.Id, worldGenerator);
            tribe.LeaderId = SimulationIds.None;

            if (rivalTribeSystem != null)
            {
                rivalTribeSystem.AdoptAsNeighbor(tribe, population, site);
            }
            else
            {
                tribe.IsNumeric = true;
                tribe.Population = population;
                tribe.SettlementId = SimulationIds.None;
                tribe.SettlementPosition = site;
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Generic,
                $"{KoreanText.EunNeun(tribe.Name)} 제 땅에서 따로 살아간다.", tribeId: tribe.Id, position: site));
        }
    }
}
