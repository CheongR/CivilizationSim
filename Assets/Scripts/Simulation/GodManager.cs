using CivilizationSim.Core;
using CivilizationSim.Society;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 플레이어 (GameConcept.md 4.2). 모든 개입이 비용을 내는 창구다.
    ///
    /// 2026-10-21 (v2 2차 개정): 플레이어에게는 따로 쌓이는 자원("신력")이 없다. 플레이어의 행동 자원은 **믿음** —
    /// 플레이어 부족 사람들이 무언가를 함께 믿는 힘(<see cref="Tribe.BeliefPool"/>)이고, 플레이어는 그것을 빌려 쓴다.
    /// 사람들이 플레이어를 몰라도 쓸 수 있다. 믿음의 증감 규칙과 믿음 내용은 Society/BeliefSystem이 맡는다.
    ///
    /// **효율 규칙**(4.2): 개입마다 태그(꿈, 동물·사슴…)가 있고, 그 문명의 믿음 내용과 맞으면 싸고 강하다 —
    /// <see cref="GetCost"/> / <see cref="GetEffectMultiplier"/>.
    ///
    /// 플레이어는 Tribe가 아니다(부족을 조종하는 클래스가 아님). 다른 신의 존재 여부는 미확정이라 지금은 플레이어 하나뿐이다.
    /// </summary>
    public class GodManager : MonoBehaviour
    {
        public const int PlayerGodId = 1;

        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private GodConfig config;

        private Tribe playerTribe;

        public GodConfig Config => config;

        /// <summary>지금 빌려 쓸 수 있는 믿음(화면 표시용 정수).</summary>
        public int Belief => PlayerTribe != null ? Mathf.FloorToInt(PlayerTribe.BeliefPool) : 0;
        public int MaxBelief => beliefSystem != null && beliefSystem.Config != null ? Mathf.RoundToInt(beliefSystem.Config.MaxBelief) : 0;

        /// <summary>플레이어의 거점 — 시작 지점(이후 성소). 안개의 첫 시야 근원이다. M0ScenarioSetup이 정한다.</summary>
        public Vector2Int SanctumPosition { get; private set; }
        public bool HasSanctum { get; private set; }

        public void SetSanctum(Vector2Int position)
        {
            SanctumPosition = position;
            HasSanctum = true;
        }

        /// <summary>플레이어가 믿음을 빌려 쓰는 부족 — 플레이어 부족. 아직 없으면 null.</summary>
        public Tribe PlayerTribe
        {
            get
            {
                if (playerTribe == null && tribeManager != null)
                {
                    for (int i = 0; i < tribeManager.Tribes.Count; i++)
                    {
                        if (tribeManager.Tribes[i].IsPlayerControlled)
                        {
                            playerTribe = tribeManager.Tribes[i];
                            break;
                        }
                    }
                }

                return playerTribe;
            }
        }

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();

            if (config == null)
            {
                Debug.LogWarning($"{nameof(GodManager)}에 {nameof(GodConfig)}가 연결되지 않았습니다. 개입 비용·시야를 읽을 수 없습니다.", this);
            }
        }

        /// <summary>이 개입의 실제 비용 — 기본 비용 x 맞는 믿음 내용의 비용 배율(올림, 최소 1).</summary>
        public int GetCost(int baseCost, BeliefTag tags)
        {
            if (baseCost <= 0)
            {
                return 0;
            }

            float multiplier = PlayerTribe != null ? PlayerTribe.GetCostMultiplier(tags) : 1f;

            // 어긋난 개입은 비싸다(4.2 "맞지 않으면 비싸고 약하다")
            if (PlayerTribe != null && beliefSystem != null && beliefSystem.Config != null && PlayerTribe.IsMismatchedAnimal(tags))
            {
                multiplier *= beliefSystem.Config.MismatchCostMultiplier;
            }

            return Mathf.Max(1, Mathf.CeilToInt(baseCost * multiplier));
        }

        /// <summary>이 개입의 효과 배율 — 맞는 믿음 내용이 있으면 1보다 크다.</summary>
        public float GetEffectMultiplier(BeliefTag tags)
        {
            if (PlayerTribe == null)
            {
                return 1f;
            }

            float multiplier = PlayerTribe.GetEffectMultiplier(tags);

            if (beliefSystem != null && beliefSystem.Config != null && PlayerTribe.IsMismatchedAnimal(tags))
            {
                multiplier *= beliefSystem.Config.MismatchEffectMultiplier;
            }

            return multiplier;
        }

        public bool CanAfford(int cost)
        {
            return PlayerTribe != null && cost <= PlayerTribe.BeliefPool;
        }

        /// <summary>개입 비용을 낸다. 모자라면 아무것도 깎지 않고 false.</summary>
        public bool TrySpend(int cost)
        {
            return beliefSystem != null && beliefSystem.TrySpend(PlayerTribe, cost);
        }

        /// <summary>믿음을 보탠다(시련 보상 등). 상한을 넘지 않는다.</summary>
        public void AddBelief(int amount)
        {
            beliefSystem?.AddBelief(PlayerTribe, amount);
        }
    }
}
