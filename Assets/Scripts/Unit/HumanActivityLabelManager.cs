using System.Collections.Generic;
using CivilizationSim.Jobs;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 유닛별 작업 텍스트(구현 계획 1단계 "표시: 유닛별 작업 텍스트") — 보이는 사람마다 발밑에 지금 하는 일을 짧게 쓴다.
    /// 머리 위는 꿈 표시(HumanViewManager)와 사냥 표시(HuntSignViewManager)가 쓰고 있어서 발밑에 둔다.
    /// HumanViewManager처럼 데이터(Human)를 읽기만 한다. 안개로 안 보이는 사람의 글자는 숨긴다.
    /// 작업은 플레이어 부족 사람만 보인다(정보 공개 규칙, CLAUDE.md 6.1).
    /// </summary>
    public class HumanActivityLabelManager : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private CivilizationSim.Society.TribeManager tribeManager;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private Vector2 labelOffset = new Vector2(0f, -0.42f);
        [SerializeField] private int sortingOrder = 30;
        [SerializeField] private Color textColor = new Color(1f, 0.97f, 0.88f);
        [SerializeField] private Color tiredColor = new Color(1f, 0.72f, 0.45f);
        [Tooltip("피로가 이 값 이상이면 글자 색을 바꿔 지친 것을 보여준다.")]
        [SerializeField, Range(0f, 100f)] private float tiredFatigue = 70f;

        private readonly Dictionary<int, TextMesh> labels = new Dictionary<int, TextMesh>();
        private readonly Dictionary<int, TextMesh> shadows = new Dictionary<int, TextMesh>();
        private static readonly Vector3 ShadowOffset = new Vector3(0.025f, -0.025f, 0f);

        private void Awake()
        {
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            movementSystem = movementSystem != null ? movementSystem : FindAnyObjectByType<HumanMovementSystem>();
            jobManager = jobManager != null ? jobManager : FindAnyObjectByType<JobManager>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<CivilizationSim.Society.TribeManager>();
        }

        private void LateUpdate()
        {
            if (humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;
            CivilizationSim.Society.Tribe playerTribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];
                bool isPlayerMember = playerTribe == null || human.TribeId == playerTribe.Id;
                bool visible = human.IsAlive && isPlayerMember && (fogOfWar == null || fogOfWar.IsVisible(human.Position));
                TextMesh label = GetOrCreate(labels, human.Id, textColor, sortingOrder + 1);
                TextMesh shadow = GetOrCreate(shadows, human.Id, new Color(0.08f, 0.06f, 0.04f, 0.85f), sortingOrder);
                label.gameObject.SetActive(visible);
                shadow.gameObject.SetActive(visible);

                if (!visible)
                {
                    continue;
                }

                string text = Describe(human);
                label.text = text;
                shadow.text = text;
                label.color = human.Fatigue >= tiredFatigue ? tiredColor : textColor;

                Vector3 at = ResolveWorldPosition(human) + (Vector3)labelOffset;
                label.transform.position = at;
                shadow.transform.position = at + ShadowOffset;
            }
        }

        /// <summary>발밑에 쓸 짧은 말. 1단계에서 보여야 하는 것 — 일·사냥·쉼·앓음·따라감.</summary>
        private string Describe(Human human)
        {
            if (human.Sick)
            {
                return "앓는 중";
            }

            if (human.Resting)
            {
                return human.HasMoveTarget ? "쉬러 감" : "쉬는 중";
            }

            if (human.NightGathering)
            {
                return human.HasMoveTarget ? "돌아가는 중"
                    : human.State == HumanState.Sleeping ? "자는 중"
                    : CivilizationSim.Core.SimulationIds.IsAssigned(human.TalkPartnerId) ? "대화" : "모닥불 곁";
            }

            Job job = jobManager != null && human.HasJob ? jobManager.GetJob(human.CurrentJobId) : null;

            if (job == null && human.OnScout)
            {
                return "정찰";
            }

            if (job == null && human.OnHuntTrip)
            {
                return "사냥 나감";
            }

            if (job != null)
            {
                switch (job.Type)
                {
                    case JobType.GatherFood: return "채집";
                    case JobType.ChopWood: return "나무 베기";
                    case JobType.Build: return "짓기";
                    case JobType.MineStone: return "돌 캐기";
                    case JobType.MineOre: return "광석 캐기";
                    case JobType.Farm: return "거두기";
                    case JobType.Hunt: return "사냥";
                    case JobType.FollowSign: return "따라감";
                    default: return "일";
                }
            }

            return human.HasMoveTarget ? "걷는 중" : "서성임";
        }

        private Vector3 ResolveWorldPosition(Human human)
        {
            // HumanViewManager.ResolveWorldPosition과 같은 규칙
            if (movementSystem != null && movementSystem.TryGetPrecisePosition(human.Id, out Vector2 precise))
            {
                return new Vector3(precise.x + 0.5f, precise.y + 0.5f, 0f);
            }

            return new Vector3(human.Position.x + 0.5f, human.Position.y + 0.5f, 0f);
        }

        private TextMesh GetOrCreate(Dictionary<int, TextMesh> map, int id, Color color, int order)
        {
            if (map.TryGetValue(id, out TextMesh existing))
            {
                return existing;
            }

            GameObject go = new GameObject("ActivityLabel_" + id);
            go.transform.SetParent(transform, false);
            TextMesh mesh = go.AddComponent<TextMesh>();
            Font font = CivilizationSim.UI.UITheme.Font;
            mesh.font = font;
            mesh.fontSize = 40;
            mesh.characterSize = 0.04f;
            mesh.anchor = TextAnchor.UpperCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.sortingOrder = order;
            map[id] = mesh;
            return mesh;
        }
    }
}
