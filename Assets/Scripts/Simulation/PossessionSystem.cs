using System;
using CivilizationSim.Core;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 빙의 — 플레이어의 유일한 직접 조작 (GameConcept.md 4.3, M0 확정 사항 6번).
    ///
    /// 흐름: [빙의] 버튼 → 빙의 대상 고르기 모드(MapInteractionMode.Possess) → 보이는 동물을 왼쪽 클릭 →
    /// 시작 비용을 내고 빙의 → WASD/방향키로 그 동물을 움직인다(카메라가 따라감) → 시간이 다 되거나,
    /// 믿음이 바닥나거나, 오른쪽 클릭/Esc를 누르거나, 동물이 사냥당하면 끝난다.
    /// 빙의 중에는 믿음이 PossessionSecondsPerBelief초마다 1씩 든다(시간당 소모). 시작 비용과 시간당 소모 모두
    /// 그 동물에 맞는 믿음 내용(예: "사슴이 굶주린 사람을 이끈다" — 사슴·사냥 태그)이 있으면 싸진다(4.2).
    /// 사슴을 믿는 부족이라도 늑대 빙의는 싸지지 않는다 — 믿음 내용의 태그를 "동물" 전체가 아니라 그 짐승에 둔다.
    /// 같은 무리의 동물들은 빙의된 동물을 따라온다(AnimalManager) — 사슴 무리를 사냥꾼 쪽으로 이끌 수 있다.
    ///
    /// 빙의한 동물이 사냥당하면 믿음을 잃는다. 그 사냥이 "플레이어가 이끈 사냥"으로 해석되는지는 AwarenessSystem이 판단한다.
    /// </summary>
    public class PossessionSystem : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private MapInteractionModeController modeController;
        [SerializeField] private SimulationManager simulationManager;
        [Tooltip("클릭 지점에서 이 거리(타일) 안의 동물을 집는다.")]
        [SerializeField, Min(0.1f)] private float clickRadius = 0.9f;

        private Camera cam;
        private Animal possessed;
        private float timeLeft;
        private float drainTimer;
        /// <summary>이번 빙의 동안 시간에 따라 쓴 믿음(시작 비용 제외) — 떠날 때 기록에 남긴다.</summary>
        private int drainedBelief;

        public Animal Possessed => possessed;
        public bool IsPossessing => possessed != null;
        public bool IsTargeting => modeController != null && modeController.Mode == MapInteractionMode.Possess;
        public float TimeLeft => timeLeft;

        /// <summary>빙의 시작(동물).</summary>
        public event Action<Animal> PossessionStarted;
        /// <summary>빙의 끝(동물, 사냥당해서 끝났는가).</summary>
        public event Action<Animal, bool> PossessionEnded;
        /// <summary>대상 고르기 중 안내가 필요한 실패(믿음 부족, 보이지 않는 곳 등).</summary>
        public event Action<string> PossessionRejected;

        private void Awake()
        {
            if (godManager == null)
            {
                godManager = FindAnyObjectByType<GodManager>();
            }

            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindAnyObjectByType<FogOfWar>();
            }

            if (cameraController == null)
            {
                cameraController = FindAnyObjectByType<CameraController>();
            }

            if (modeController == null)
            {
                modeController = FindAnyObjectByType<MapInteractionModeController>();
            }

            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            cam = Camera.main;
        }

        /// <summary>빙의 시작의 기본 비용(믿음 내용 할인 전). 버튼 표시용 — 실제 비용은 <see cref="GetStartCost"/>.</summary>
        public int StartCost => godManager != null && godManager.Config != null ? godManager.Config.PossessionStartCost : 0;

        /// <summary>
        /// 빙의라는 개입의 태그 — 모든 동물은 "동물", 사슴은 "사슴"·"사냥"도. 이 태그가 부족의 믿음 내용과 맞으면 싸다.
        /// </summary>
        public BeliefTag GetTags(Animal animal)
        {
            AnimalSpecies species = animal != null && animalManager != null ? animalManager.GetSpecies(animal) : null;
            return species != null ? species.BeliefTags : BeliefTag.Animal;
        }

        public int GetStartCost(Animal animal)
        {
            return godManager != null ? godManager.GetCost(StartCost, GetTags(animal)) : StartCost;
        }

        /// <summary>시간당 소모 간격 — 맞는 믿음 내용이 있으면 비용 배율만큼 간격이 길어진다(=덜 든다).</summary>
        private float GetSecondsPerBelief(Animal animal)
        {
            float seconds = godManager.Config.PossessionSecondsPerBelief;
            Society.Tribe tribe = godManager.PlayerTribe;
            float multiplier = tribe != null ? tribe.GetCostMultiplier(GetTags(animal)) : 1f;
            return seconds / Mathf.Max(0.1f, multiplier);
        }

        public void BeginTargeting()
        {
            if (possessed == null && modeController != null)
            {
                modeController.SetMode(MapInteractionMode.Possess);
            }
        }

        public void CancelTargeting()
        {
            if (IsTargeting)
            {
                modeController.SetMode(MapInteractionMode.Select);
            }
        }

        public void Release()
        {
            End(killed: false);
        }

        private void Update()
        {
            if (possessed != null)
            {
                UpdatePossession();
            }
            else if (IsTargeting)
            {
                UpdateTargeting();
            }
        }

        private void UpdateTargeting()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                CancelTargeting();
                return;
            }

            if (!Input.GetMouseButtonDown(0) || IsPointerOverUi())
            {
                return;
            }

            if (cam == null)
            {
                cam = Camera.main;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            Animal target = animalManager != null ? animalManager.FindNearestAnimal(world - new Vector2(0.5f, 0.5f), clickRadius) : null;

            if (target == null || (fogOfWar != null && !fogOfWar.IsVisible(target.Tile)))
            {
                PossessionRejected?.Invoke("보이는 동물을 클릭하세요 (우클릭: 취소)");
                return;
            }

            TryPossess(target);
        }

        public bool TryPossess(Animal target)
        {
            if (target == null || !target.IsAlive || possessed != null || godManager == null || godManager.Config == null)
            {
                return false;
            }

            AnimalSpecies targetSpecies = animalManager != null ? animalManager.GetSpecies(target) : null;
            DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();

            // 1단계 위기: 마을로 오는 늑대 무리에는 신격과 상관없이 깃들 수 있다 — 그 위기를 막을 수단이어야 해서(CrisisConfig)
            CrisisSystem crisis = FindAnyObjectByType<CrisisSystem>();
            bool crisisException = crisis != null && crisis.AllowsPossession(target);

            if (!crisisException && targetSpecies != null && divinity != null && (int)divinity.Rank < targetSpecies.MinDivinityRank)
            {
                PossessionRejected?.Invoke($"아직 {targetSpecies.DisplayName}처럼 큰 짐승에는 깃들 수 없다 ({DivinityText.Rank((DivinityRank)targetSpecies.MinDivinityRank)}부터)");
                return false;
            }

            // 아직 머물 부족을 고르지 않았으면 빌려 쓸 믿음이 없다 — 고르는 동안의 빙의는 믿음이 들지 않고 시간 제한도 없다(부족 고르기)
            int startCost = IsChoosingTribe ? 0 : GetStartCost(target);

            if (startCost > 0 && !godManager.TrySpend(startCost))
            {
                PossessionRejected?.Invoke("믿음이 모자란다");
                return false;
            }

            drainedBelief = 0;

            possessed = target;
            possessed.IsPossessed = true;
            possessed.HasTarget = false;
            timeLeft = godManager.Config.PossessionMaxSeconds
                * (divinity != null && divinity.HasPower(DivinePower.LongPossession) ? 1f + divinity.Config.PossessionTimeBonus : 1f);
            drainTimer = GetSecondsPerBelief(possessed);
            modeController?.SetMode(MapInteractionMode.Select);

            AnimalSpecies species = animalManager.GetSpecies(possessed);
            simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.Possession,
                $"당신은 {animalManager.GetDisplayName(possessed)}에게 깃들었다.",
                intervention: DivineInterventionType.Possession, interventionTargetId: possessed.Id,
                changes: new[] { new SimulationEventChange("Belief", -startCost) }));

            PossessionStarted?.Invoke(possessed);
            return true;
        }

        private void UpdatePossession()
        {
            if (!possessed.IsAlive)
            {
                End(killed: true);
                return;
            }

            possessed.PossessInput = ReadMoveInput();
            cameraController?.SetFollowTarget(possessed.Position + new Vector2(0.5f, 0.5f));

            if (IsChoosingTribe)
            {
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
                {
                    End(killed: false);
                }

                return; // 고르는 동안은 믿음이 줄지 않고 시간 제한도 없다
            }

            timeLeft -= Time.deltaTime;
            drainTimer -= Time.deltaTime;

            if (drainTimer <= 0f)
            {
                drainTimer += GetSecondsPerBelief(possessed);

                if (!godManager.TrySpend(1))
                {
                    End(killed: false);
                    return;
                }

                drainedBelief++;
            }

            if (timeLeft <= 0f || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                End(killed: false);
            }
        }

        /// <summary>아직 머물 부족이 없다 — 플레이어 부족이 정해지기 전(부족 고르기).</summary>
        public bool IsChoosingTribe => godManager != null && godManager.PlayerTribe == null;

        private void End(bool killed)
        {
            if (possessed == null)
            {
                return;
            }

            Animal animal = possessed;
            possessed = null;
            animal.IsPossessed = false;
            animal.PossessInput = Vector2.zero;
            animal.LastPossessedTime = Time.time;
            cameraController?.ClearFollowTarget();

            if (killed && godManager != null && godManager.Config != null)
            {
                int loss = Mathf.Min(godManager.Belief, godManager.Config.PossessedDeathBeliefLoss);
                godManager.TrySpend(loss);
                AnimalSpecies species = animalManager.GetSpecies(animal);
                simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.Possession,
                    $"당신이 깃든 {KoreanText.IGa(species != null ? species.DisplayName : "동물")} 사냥당했다. 믿음 -{loss}.",
                    intervention: DivineInterventionType.Possession, interventionTargetId: animal.Id,
                    changes: new[] { new SimulationEventChange("Belief", -loss) }));
            }
            else
            {
                AnimalSpecies species = animalManager != null ? animalManager.GetSpecies(animal) : null;
                simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.Possession,
                    $"당신은 {animalManager.GetDisplayName(animal)}에게서 떠났다.",
                    intervention: DivineInterventionType.Possession, interventionTargetId: animal.Id,
                    changes: drainedBelief > 0 ? new[] { new SimulationEventChange("Belief", -drainedBelief) } : null));
            }

            PossessionEnded?.Invoke(animal, killed);
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;

            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
            {
                input.x -= 1f;
            }

            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
            {
                input.x += 1f;
            }

            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
            {
                input.y -= 1f;
            }

            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
            {
                input.y += 1f;
            }

            return input;
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
