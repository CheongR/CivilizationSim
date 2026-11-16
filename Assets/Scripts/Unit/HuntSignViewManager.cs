using System.Collections.Generic;
using CivilizationSim.Jobs;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 징조와 사냥을 눈에 보이게 하는 뷰 전용 컴포넌트 (2026-10-21 사용자 피드백: "사슴을 조작하다 사람한테 부딪히니
    /// 갑자기 사냥을 깨달은 느낌", "플레이어가 조종하는 사슴을 사냥하는 건 플레이어가 이끄는 느낌이 아니다").
    ///
    /// 보여주는 것 — "플레이어가 빙의한 짐승 → 사람이 알아챔 → 따라감 → 사냥감을 봄 → 사냥 → 결과"의 인과 사슬:
    /// - 플레이어가 빙의한 짐승 발밑의 빛(맥동). 빙의가 끝난 뒤 사람들이 그 자리를 둘러보는 동안 서서히 사라진다.
    /// - 따라가는 사람 머리 위 금빛 "!"와 짐승까지의 금빛 점선 / 사냥하는 사람 머리 위 붉은 창끝과 사냥감까지의 붉은 점선.
    /// - 사람 위로 떠오르는 짧은 말: "…저 사슴은?"(알아챔), "이끈 곳에 사냥감이!"(따라가다 발견), "사냥감이다!"(스스로 발견),
    ///   "+25 식량"(성공), "놓쳤다…"(실패).
    /// 안개로 안 보이는 곳은 그리지 않는다(원칙 4). 데이터는 읽기만 한다.
    /// </summary>
    public class HuntSignViewManager : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private BehaviorConfig behaviorConfig;

        [Header("모양")]
        [SerializeField] private Color signColor = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private Color huntColor = new Color(0.95f, 0.3f, 0.22f);
        [SerializeField] private Color successColor = new Color(0.55f, 0.95f, 0.45f);
        [SerializeField] private Color failColor = new Color(0.75f, 0.75f, 0.75f);
        [Tooltip("짐승의 움직임을 이상하게 보기 시작한 사람 머리 위 '?'의 색.")]
        [SerializeField] private Color suspectColor = new Color(0.82f, 0.82f, 0.78f);
        [SerializeField, Min(0.01f)] private float lineWidth = 0.08f;
        [SerializeField] private Vector2 iconOffset = new Vector2(0.42f, 0.62f);
        [SerializeField, Min(0.1f)] private float floatSeconds = 1.8f;
        [SerializeField] private int sortingOrder = 6;
        [Tooltip("떠오르는 말은 안개(50) 위에 그린다 — 보이는 곳에서만 만들므로 가려질 일이 없다.")]
        [SerializeField] private int textSortingOrder = 60;

        private Material lineMaterial;
        private Sprite auraSprite;
        private Sprite signIconSprite;
        private Sprite huntIconSprite;
        private Sprite suspectIconSprite;
        private SpriteRenderer aura;
        private int lastSignAnimalId = -1;
        private readonly List<LineRenderer> linePool = new List<LineRenderer>();
        private readonly Dictionary<int, SpriteRenderer> icons = new Dictionary<int, SpriteRenderer>();
        private readonly List<FloatingText> floating = new List<FloatingText>();

        private class FloatingText
        {
            public TextMesh Mesh;
            public TextMesh Shadow;
            public Vector3 Start;
            public float Age;
        }

        private void Awake()
        {
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            jobManager = jobManager != null ? jobManager : FindAnyObjectByType<JobManager>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            movementSystem = movementSystem != null ? movementSystem : FindAnyObjectByType<HumanMovementSystem>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            BuildAssets();
        }

        private void OnEnable()
        {
            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.SignNoticed += HandleSignNoticed;
                jobAssignmentSystem.FollowStarted += HandleFollowStarted;
                jobAssignmentSystem.SignLedToPrey += HandleSignLedToPrey;
                jobAssignmentSystem.HuntStarted += HandleHuntStarted;
                jobAssignmentSystem.HuntSucceeded += HandleHuntSucceeded;
                jobAssignmentSystem.HuntFailed += HandleHuntFailed;
            }
        }

        private void OnDisable()
        {
            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.SignNoticed -= HandleSignNoticed;
                jobAssignmentSystem.FollowStarted -= HandleFollowStarted;
                jobAssignmentSystem.SignLedToPrey -= HandleSignLedToPrey;
                jobAssignmentSystem.HuntStarted -= HandleHuntStarted;
                jobAssignmentSystem.HuntSucceeded -= HandleHuntSucceeded;
                jobAssignmentSystem.HuntFailed -= HandleHuntFailed;
            }
        }

        private void LateUpdate()
        {
            if (humanManager == null || animalManager == null || jobManager == null)
            {
                return;
            }

            UpdateAura();
            UpdateLinesAndIcons();
            UpdateFloatingTexts();
        }

        // ---------- 플레이어가 빙의한 짐승의 빛 ----------

        private void UpdateAura()
        {
            Animal sign = null;
            float strength = 0f;
            float linger = behaviorConfig != null ? behaviorConfig.FollowLingerSeconds : 6f;
            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive)
                {
                    continue;
                }

                if (animal.IsPossessed)
                {
                    sign = animal;
                    strength = 1f;
                    break;
                }

                // 빙의가 막 끝난 짐승 — 사람들이 그 자리를 둘러보는 동안 빛이 사그라든다.
                float since = Time.time - animal.LastPossessedTime;

                if (animal.Id == lastSignAnimalId && since < linger)
                {
                    sign = animal;
                    strength = 1f - since / linger;
                }
            }

            bool visible = sign != null && (fogOfWar == null || fogOfWar.IsVisible(sign.Tile));
            aura.enabled = visible;

            if (!visible)
            {
                return;
            }

            if (sign.IsPossessed)
            {
                lastSignAnimalId = sign.Id;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            aura.transform.position = new Vector3(sign.Position.x + 0.5f, sign.Position.y + 0.35f, 0f);
            aura.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1.35f, pulse);
            Color color = signColor;
            color.a = Mathf.Lerp(0.45f, 0.85f, pulse) * strength;
            aura.color = color;
        }

        // ---------- 따라감 / 사냥 선과 머리 위 표시 ----------

        private void UpdateLinesAndIcons()
        {
            int lineIndex = 0;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];
                SpriteRenderer icon = GetOrCreateIcon(human.Id);
                icon.enabled = false;

                if (!human.IsAlive || (fogOfWar != null && !fogOfWar.IsVisible(human.Position)))
                {
                    continue;
                }

                Job job = human.HasJob ? jobManager.GetJob(human.CurrentJobId) : null;

                if (job == null || (job.Type != JobType.FollowSign && job.Type != JobType.Hunt))
                {
                    ShowSuspicion(human, icon);
                    continue;
                }

                Animal target = animalManager.GetAnimal(job.TargetAnimalId);

                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                bool following = job.Type == JobType.FollowSign;
                Vector3 from = GetHumanWorldPosition(human);
                icon.enabled = true;
                icon.sprite = following ? signIconSprite : huntIconSprite;
                icon.color = following ? signColor : huntColor;
                float bob = Mathf.Sin(Time.time * 6f + human.Id) * 0.04f;
                icon.transform.position = from + new Vector3(iconOffset.x, iconOffset.y + bob, 0f);

                if (fogOfWar != null && !fogOfWar.IsVisible(target.Tile))
                {
                    continue; // 짐승이 안 보이면 선도 긋지 않는다
                }

                LineRenderer line = GetLine(lineIndex++);
                Vector3 to = new Vector3(target.Position.x + 0.5f, target.Position.y + 0.5f, 0f);
                line.SetPosition(0, from);
                line.SetPosition(1, to);
                Color color = following ? signColor : huntColor;
                color.a = following ? 0.7f : 0.85f;
                line.startColor = color;
                line.endColor = color;
                // 점선이 짐승 쪽으로 흘러가게 — "이끌린다"는 방향이 보이도록
                line.material.mainTextureOffset = new Vector2(-Time.time * 2f, 0f);
                line.enabled = true;
            }

            for (int i = lineIndex; i < linePool.Count; i++)
            {
                linePool[i].enabled = false;
            }
        }

        /// <summary>
        /// 짐승의 움직임을 이상하게 보기 시작한 사람(이상함 값 ≥ 의심 임계값) 머리 위의 회색 "?" — "눈길을 끎" 단계(SignPerception.md 8장).
        /// 알아챘지만 따라가지 않기로 한 사람도 계속 "?"로 보인다.
        /// </summary>
        private void ShowSuspicion(Human human, SpriteRenderer icon)
        {
            if (jobAssignmentSystem == null
                || !jobAssignmentSystem.SignPerception.TryGetStrongest(human.Id, out _, out float value)
                || value < (behaviorConfig != null ? behaviorConfig.SignSuspectThreshold : 30f))
            {
                return;
            }

            icon.enabled = true;
            icon.sprite = suspectIconSprite;
            icon.color = suspectColor;
            float bob = Mathf.Sin(Time.time * 3f + human.Id) * 0.03f;
            icon.transform.position = GetHumanWorldPosition(human) + new Vector3(iconOffset.x, iconOffset.y + bob, 0f);
        }

        private Vector3 GetHumanWorldPosition(Human human)
        {
            if (movementSystem != null && movementSystem.TryGetPrecisePosition(human.Id, out Vector2 precise))
            {
                return new Vector3(precise.x + 0.5f, precise.y + 0.5f, 0f);
            }

            return new Vector3(human.Position.x + 0.5f, human.Position.y + 0.5f, 0f);
        }

        // ---------- 떠오르는 말 ----------

        /// <summary>알아챈 순간 — 어떤 움직임을 보았는지 말로 띄운다. 플레이어가 어떤 움직임이 통했는지 배우는 수단이다.</summary>
        private void HandleSignNoticed(Human human, Animal sign, SignCue cue)
        {
            AnimalSpecies species = animalManager.GetSpecies(sign);
            string name = species != null ? species.DisplayName : "짐승";
            string copula = CivilizationSim.Core.KoreanText.HasFinalConsonant(name) ? "이다" : "다";
            string message = cue == SignCue.Trail
                ? $"{CivilizationSim.Core.KoreanText.IGa(name)} 따라온다"
                : $"사람을 피하지 않는 {name}{copula}";
            Say(human, message, signColor);
        }

        private void HandleFollowStarted(Human human, Animal sign)
        {
            Say(human, "따라가 본다", signColor);
        }

        private void HandleSignLedToPrey(Human human, Animal sign, Animal prey)
        {
            Say(human, "이끈 곳에 사냥감이!", new Color(1f, 0.65f, 0.3f));
        }

        private void HandleHuntStarted(Human human, Animal prey)
        {
            Say(human, "사냥감이다!", new Color(1f, 0.65f, 0.3f));
        }

        private void HandleHuntSucceeded(Human human, Animal animal, int meat)
        {
            Say(human, $"+{meat} 식량", successColor);
        }

        private void HandleHuntFailed(Human human, Animal animal)
        {
            Say(human, "놓쳤다…", failColor);
        }

        private void Say(Human human, string message, Color color)
        {
            if (fogOfWar != null && !fogOfWar.IsVisible(human.Position))
            {
                return;
            }

            Vector3 start = GetHumanWorldPosition(human) + new Vector3(0f, 0.75f, 0f);

            // 같은 자리에 아직 떠 있는 말이 있으면 그 위로 쌓는다 — 같은 칸의 두 사람 말이 겹쳐 읽을 수 없었다(2026-10-21 스크린샷).
            for (int i = 0; i < floating.Count; i++)
            {
                if (Mathf.Abs(floating[i].Start.x - start.x) < 1.5f && Mathf.Abs(floating[i].Start.y - start.y) < 0.3f)
                {
                    start.y += 0.32f;
                    i = -1; // 새 높이에서 처음부터 다시 검사
                }
            }

            // 어두운 그림자를 살짝 비껴 깔아 풀밭·숲 위에서도 읽히게 한다
            TextMesh shadow = CreateTextMesh(message, new Color(0.08f, 0.06f, 0.04f, 0.9f), textSortingOrder);
            TextMesh mesh = CreateTextMesh(message, color, textSortingOrder + 1);
            shadow.transform.position = start + ShadowOffset;
            mesh.transform.position = start;
            floating.Add(new FloatingText { Mesh = mesh, Shadow = shadow, Start = start });
        }

        private static readonly Vector3 ShadowOffset = new Vector3(0.03f, -0.03f, 0f);

        private TextMesh CreateTextMesh(string message, Color color, int order)
        {
            GameObject go = new GameObject("FloatingText");
            go.transform.SetParent(transform, false);
            TextMesh mesh = go.AddComponent<TextMesh>();
            Font font = CivilizationSim.UI.UITheme.Font;
            mesh.font = font;
            mesh.text = message;
            mesh.fontSize = 48;
            mesh.characterSize = 0.045f;
            mesh.anchor = TextAnchor.LowerCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }

        private void UpdateFloatingTexts()
        {
            for (int i = floating.Count - 1; i >= 0; i--)
            {
                FloatingText text = floating[i];
                text.Age += Time.deltaTime;
                float t = text.Age / floatSeconds;

                if (t >= 1f || text.Mesh == null)
                {
                    if (text.Mesh != null)
                    {
                        Destroy(text.Mesh.gameObject);
                    }

                    if (text.Shadow != null)
                    {
                        Destroy(text.Shadow.gameObject);
                    }

                    floating.RemoveAt(i);
                    continue;
                }

                float alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                Vector3 position = text.Start + new Vector3(0f, t * 0.6f, 0f);
                text.Mesh.transform.position = position;
                Color color = text.Mesh.color;
                color.a = alpha;
                text.Mesh.color = color;

                if (text.Shadow != null)
                {
                    text.Shadow.transform.position = position + ShadowOffset;
                    Color shadowColor = text.Shadow.color;
                    shadowColor.a = alpha * 0.9f;
                    text.Shadow.color = shadowColor;
                }
            }
        }

        // ---------- 오브젝트 · 코드 생성 그림 ----------

        private LineRenderer GetLine(int index)
        {
            while (linePool.Count <= index)
            {
                GameObject go = new GameObject("SignLine");
                go.transform.SetParent(transform, false);
                LineRenderer line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.widthMultiplier = lineWidth;
                line.textureMode = LineTextureMode.Tile;
                // 선마다 재질을 따로(텍스처 흐름 오프셋을 각자 움직이므로) — 많아야 사람 수만큼이다.
                line.material = new Material(lineMaterial);
                line.sortingOrder = sortingOrder;
                line.numCapVertices = 2;
                line.enabled = false;
                linePool.Add(line);
            }

            return linePool[index];
        }

        private SpriteRenderer GetOrCreateIcon(int humanId)
        {
            if (icons.TryGetValue(humanId, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject($"ActionIcon_{humanId}");
            go.transform.SetParent(transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder + 1;
            renderer.enabled = false;
            icons[humanId] = renderer;
            return renderer;
        }

        private void BuildAssets()
        {
            // 점선 텍스처(4x1: 칠한 칸 2, 빈 칸 2). 선의 색은 LineRenderer 색으로 곱한다.
            Texture2D dash = new Texture2D(4, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            dash.SetPixels(new[] { Color.white, Color.white, Color.clear, Color.clear });
            dash.Apply();
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            shader = shader != null ? shader : Shader.Find("Sprites/Default");
            lineMaterial = new Material(shader) { mainTexture = dash };

            auraSprite = MakeSprite(32, (x, y, c) =>
            {
                // 납작한 타원 고리 — 짐승 발밑의 빛
                float dx = (x - c) / c;
                float dy = (y - c) / (c * 0.55f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = 1f - Mathf.Abs(d - 0.75f) / 0.25f;
                float glow = d < 0.75f ? 0.25f * (1f - d / 0.75f) : 0f;
                float a = Mathf.Clamp01(Mathf.Max(ring, glow));
                return new Color(1f, 1f, 1f, a);
            });

            aura = new GameObject("SignAura").AddComponent<SpriteRenderer>();
            aura.transform.SetParent(transform, false);
            aura.sprite = auraSprite;
            aura.sortingOrder = 1; // 짐승(2)·사람(1)과 같은 높이 이하 — 발밑에 깔린다
            aura.enabled = false;

            // 금빛 "!" — 징조를 알아채고 따라가는 중
            signIconSprite = MakeSprite(12, (x, y, c) =>
            {
                bool bar = x >= 4 && x <= 7 && y >= 4 && y <= 11;
                bool dot = x >= 4 && x <= 7 && y >= 0 && y <= 2;
                bool outline = (x >= 3 && x <= 8 && ((y >= 3 && y <= 11) || (y >= 0 && y <= 3))) && !bar && !dot;
                return bar || dot ? Color.white : outline ? new Color(0.12f, 0.1f, 0.08f, 1f) : Color.clear;
            });

            // 회색 "?" — 짐승의 움직임을 이상하게 보기 시작함
            suspectIconSprite = MakeSprite(12, (x, y, c) =>
            {
                bool top = y >= 10 && y <= 11 && x >= 4 && x <= 7;
                bool left = x >= 2 && x <= 3 && y >= 8 && y <= 9;
                bool right = x >= 8 && x <= 9 && y >= 6 && y <= 9;
                bool middle = y >= 5 && y <= 6 && x >= 6 && x <= 7;
                bool stem = x >= 5 && x <= 6 && y >= 3 && y <= 5;
                bool dot = x >= 5 && x <= 6 && y >= 0 && y <= 1;
                return top || left || right || middle || stem || dot ? Color.white : Color.clear;
            });

            // 붉은 창끝(위를 향한 삼각형) — 사냥 중
            huntIconSprite = MakeSprite(12, (x, y, c) =>
            {
                float half = (11 - y) * 0.5f; // 위로 갈수록 좁다
                bool inside = y >= 2 && Mathf.Abs(x - 5.5f) <= half * 0.9f;
                bool edge = y >= 1 && Mathf.Abs(x - 5.5f) <= half * 0.9f + 1f && !inside;
                bool shaft = y < 2 && x >= 5 && x <= 6;
                return inside || shaft ? Color.white : edge ? new Color(0.12f, 0.1f, 0.08f, 1f) : Color.clear;
            });
        }

        private static Sprite MakeSprite(int size, System.Func<int, int, float, Color> pixel)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, pixel(x, y, center));
                }
            }

            texture.Apply();
            // 사람 스프라이트와 같은 PPU 32 — 32px = 1칸
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
