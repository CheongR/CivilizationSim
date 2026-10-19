using System;
using CivilizationSim.Core;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 빙의 — 신의 유일한 직접 조작 (GameConcept.md 4.3, M0 확정 사항 6번).
    ///
    /// 흐름: [빙의] 버튼 → 빙의 대상 고르기 모드(MapInteractionMode.Possess) → 보이는 동물을 왼쪽 클릭 →
    /// 시작 비용을 내고 빙의 → WASD/방향키로 그 동물을 움직인다(카메라가 따라감) → 시간이 다 되거나,
    /// 신력이 바닥나거나, 오른쪽 클릭/Esc를 누르거나, 동물이 사냥당하면 끝난다.
    /// 빙의 중에는 신력이 PossessionSecondsPerPower초마다 1씩 든다(시간당 소모).
    /// 같은 무리의 동물들은 빙의된 동물을 따라온다(AnimalManager) — 사슴 무리를 사냥꾼 쪽으로 이끌 수 있다.
    ///
    /// 빙의한 동물이 사냥당하면 신력을 잃는다. 그 사냥이 "신이 이끈 사냥"으로 해석되는지는 AwarenessSystem이 판단한다.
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

        public Animal Possessed => possessed;
        public bool IsPossessing => possessed != null;
        public bool IsTargeting => modeController != null && modeController.Mode == MapInteractionMode.Possess;
        public float TimeLeft => timeLeft;

        /// <summary>빙의 시작(동물).</summary>
        public event Action<Animal> PossessionStarted;
        /// <summary>빙의 끝(동물, 사냥당해서 끝났는가).</summary>
        public event Action<Animal, bool> PossessionEnded;
        /// <summary>대상 고르기 중 안내가 필요한 실패(신력 부족, 보이지 않는 곳 등).</summary>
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

        public int StartCost => godManager != null && godManager.Config != null ? godManager.Config.PossessionStartCost : 0;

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

            if (!godManager.TrySpend(StartCost))
            {
                PossessionRejected?.Invoke("신력이 모자란다");
                return false;
            }

            possessed = target;
            possessed.IsPossessed = true;
            possessed.HasTarget = false;
            timeLeft = godManager.Config.PossessionMaxSeconds;
            drainTimer = godManager.Config.PossessionSecondsPerPower;
            modeController?.SetMode(MapInteractionMode.Select);

            AnimalSpecies species = animalManager.GetSpecies(possessed);
            simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.Possession,
                $"신이 {species?.DisplayName}에게 깃들었다.",
                intervention: DivineInterventionType.Possession, interventionTargetId: possessed.Id));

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

            timeLeft -= Time.deltaTime;
            drainTimer -= Time.deltaTime;

            if (drainTimer <= 0f)
            {
                drainTimer += godManager.Config.PossessionSecondsPerPower;

                if (!godManager.TrySpend(1))
                {
                    End(killed: false);
                    return;
                }
            }

            if (timeLeft <= 0f || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                End(killed: false);
            }
        }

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
                int loss = Mathf.Min(godManager.DivinePower, godManager.Config.PossessedDeathPowerLoss);
                godManager.TrySpend(loss);
                AnimalSpecies species = animalManager.GetSpecies(animal);
                simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.Possession,
                    $"신이 깃든 {KoreanText.IGa(species != null ? species.DisplayName : "동물")} 사냥당했다. 신력 -{loss}.",
                    intervention: DivineInterventionType.Possession, interventionTargetId: animal.Id,
                    changes: new[] { new SimulationEventChange("DivinePower", -loss) }));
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
