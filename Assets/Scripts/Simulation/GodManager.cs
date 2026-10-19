using System.Collections.Generic;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 플레이어 신의 상태(신력)를 들고 있는 곳 (GameConcept.md 4.2).
    ///
    /// 신력은 신의 유일한 자원이다. 하루마다 믿는 자의 수와 믿음 깊이에 비례해 쌓이고,
    /// 빙의·꿈 같은 개입이 <see cref="TrySpend"/>로 소모한다. 시작 시 믿는 자가 없으므로
    /// 처음에는 시작 신력만으로 개입해야 한다 — 그게 "첫 알아차림"을 만들어야 하는 압력이 된다.
    ///
    /// 신은 Tribe가 아니다(부족을 조종하는 클래스가 아님). 부족 쪽에서는 Tribe.WorshipTargetId가
    /// <see cref="PlayerGodId"/>를 가리키는 것으로 "이 신을 섬긴다"를 표현한다.
    /// 다른 신의 존재 여부는 미확정이라 지금은 플레이어 신 하나뿐이다.
    /// </summary>
    public class GodManager : MonoBehaviour
    {
        public const int PlayerGodId = 1;

        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private GodConfig config;

        private int divinePower;
        // 하루 획득량이 소수점이라(믿음/100 비례) 정수로 반영하기 전까지 여기 모아둔다 — TribeManager 권위 누적과 같은 방식.
        private float pendingGain;

        public int DivinePower => divinePower;
        public int MaxDivinePower => config != null ? config.MaxDivinePower : 0;
        public GodConfig Config => config;

        /// <summary>신이 깃든 땅 — 시작 지점(이후 성소). 안개의 첫 시야 근원이다. M0ScenarioSetup이 정한다.</summary>
        public Vector2Int SanctumPosition { get; private set; }
        public bool HasSanctum { get; private set; }

        public void SetSanctum(Vector2Int position)
        {
            SanctumPosition = position;
            HasSanctum = true;
        }

        private void Awake()
        {
            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }

            if (config == null)
            {
                Debug.LogWarning($"{nameof(GodManager)}에 {nameof(GodConfig)}가 연결되지 않았습니다. 신력이 0으로 고정됩니다.", this);
                return;
            }

            divinePower = config.StartingDivinePower;
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }
        }

        public bool CanAfford(int cost)
        {
            return cost <= divinePower;
        }

        /// <summary>개입 비용을 낸다. 모자라면 아무것도 깎지 않고 false.</summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0 || !CanAfford(cost))
            {
                return false;
            }

            divinePower -= cost;
            return true;
        }

        /// <summary>예언 실현·기도 응답처럼 한 번에 크게 오르는 경우 (4.2). 상한을 넘지 않는다.</summary>
        public void AddDivinePower(int amount)
        {
            if (config == null || amount <= 0)
            {
                return;
            }

            divinePower = Mathf.Min(config.MaxDivinePower, divinePower + amount);
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || humanManager == null)
            {
                return;
            }

            pendingGain += config.BaseDivinePowerPerDay + CalculateDailyGain(humanManager.Humans);
            int wholeGain = Mathf.FloorToInt(pendingGain);

            if (wholeGain > 0)
            {
                pendingGain -= wholeGain;
                AddDivinePower(wholeGain);
            }
        }

        private float CalculateDailyGain(IReadOnlyList<Human> humans)
        {
            float gain = 0f;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.IsBeliever)
                {
                    gain += config.DivinePowerPerBelieverPerDay * (human.Belief / 100f);
                }
            }

            return gain;
        }
    }
}
