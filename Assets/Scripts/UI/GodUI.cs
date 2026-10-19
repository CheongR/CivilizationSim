using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// M0 신의 UI 한 묶음 (GameConcept.md 11장 "UI": 신력·개입 바·시련 목록·연출).
    /// - 아래 가운데: 개입 바 [빙의] [꿈] + 상태 안내 한 줄
    /// - 개입 바 위: 꿈 고르기 창(감정 4종) — 부족민 한 명을 선택한 상태에서 [꿈]을 누르면 열린다
    /// - 오른쪽 위: 지금 시련(제목, 남은 날)
    /// - 위 가운데: 큰 순간 알림(꿈을 꾸었다, 이상한 일, 알아차림, 시련 결과) — 몇 초 뒤 사라진다
    ///
    /// SimulationHud/UnitInfoUI와 같은 방식으로 화면 전체를 덮는 빈 RectTransform 하나만 있으면 되고,
    /// 나머지는 코드로 만든다. 빈 영역은 Image가 없어 마우스 클릭을 막지 않는다.
    /// M0 임시 UI — 키 배치·최종 레이아웃은 미확정(UIControls.md v2 반영 항목).
    /// </summary>
    public class GodUI : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private DreamSystem dreamSystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private UnitSelector unitSelector;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField, Min(1f)] private float bannerSeconds = 5f;

        private Font font;
        private Text possessButtonText;
        private Text dreamButtonText;
        private Text statusText;
        private GameObject dreamPopup;
        private Text dreamPopupTitle;
        private Text trialTitleText;
        private Text trialBodyText;
        private GameObject bannerPanel;
        private Text bannerText;
        private readonly Queue<string> bannerQueue = new Queue<string>();
        private float bannerTimer;
        private string transientStatus;
        private float transientStatusTimer;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            dreamSystem = dreamSystem != null ? dreamSystem : FindAnyObjectByType<DreamSystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            unitSelector = unitSelector != null ? unitSelector : FindAnyObjectByType<UnitSelector>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            font = UITheme.Font;
            BuildUi();
        }

        private void OnEnable()
        {
            if (possessionSystem != null)
            {
                possessionSystem.PossessionStarted += HandlePossessionStarted;
                possessionSystem.PossessionEnded += HandlePossessionEnded;
                possessionSystem.PossessionRejected += ShowTransientStatus;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived += HandleDreamReceived;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.StrangeExperienceGained += HandleStrangeExperience;
                awarenessSystem.HumanNoticedGod += HandleNoticed;
            }

            if (trialSystem != null)
            {
                trialSystem.TrialStarted += HandleTrialStarted;
                trialSystem.TrialSucceeded += HandleTrialSucceeded;
                trialSystem.TrialFailed += HandleTrialFailed;
            }
        }

        private void OnDisable()
        {
            if (possessionSystem != null)
            {
                possessionSystem.PossessionStarted -= HandlePossessionStarted;
                possessionSystem.PossessionEnded -= HandlePossessionEnded;
                possessionSystem.PossessionRejected -= ShowTransientStatus;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived -= HandleDreamReceived;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.StrangeExperienceGained -= HandleStrangeExperience;
                awarenessSystem.HumanNoticedGod -= HandleNoticed;
            }

            if (trialSystem != null)
            {
                trialSystem.TrialStarted -= HandleTrialStarted;
                trialSystem.TrialSucceeded -= HandleTrialSucceeded;
                trialSystem.TrialFailed -= HandleTrialFailed;
            }
        }

        private void Update()
        {
            RefreshButtons();
            RefreshStatus();
            RefreshTrial();
            UpdateBanner();
        }

        // ---------- 버튼 동작 ----------

        private void OnPossessClicked()
        {
            if (possessionSystem == null)
            {
                return;
            }

            CloseDreamPopup();

            if (possessionSystem.IsPossessing)
            {
                possessionSystem.Release();
            }
            else if (possessionSystem.IsTargeting)
            {
                possessionSystem.CancelTargeting();
            }
            else
            {
                possessionSystem.BeginTargeting();
            }
        }

        private void OnDreamClicked()
        {
            if (dreamPopup.activeSelf)
            {
                CloseDreamPopup();
                return;
            }

            possessionSystem?.CancelTargeting();
            Human target = GetSingleSelectedHuman();

            if (target == null)
            {
                ShowTransientStatus("먼저 꿈을 보낼 부족민 한 명을 클릭하세요");
                return;
            }

            dreamPopupTitle.text = $"{target.Name}에게 보낼 꿈 (신력 {dreamSystem?.Cost})";
            dreamPopup.SetActive(true);
        }

        private void OnEmotionChosen(DreamEmotion emotion)
        {
            Human target = GetSingleSelectedHuman();
            string block = dreamSystem != null ? dreamSystem.GetBlockReason(target, emotion) : "꿈을 보낼 수 없다";

            if (block != null || !dreamSystem.TrySendDream(target, emotion))
            {
                ShowTransientStatus(block ?? "꿈을 보낼 수 없다");
                return;
            }

            CloseDreamPopup();
            ShowTransientStatus($"오늘 밤 {target.Name}의 꿈에 {DreamEmotionText.DisplayName(emotion)}을(를) 심었다. 내일 아침 깨어난다.");
        }

        private void CloseDreamPopup()
        {
            if (dreamPopup != null)
            {
                dreamPopup.SetActive(false);
            }
        }

        private Human GetSingleSelectedHuman()
        {
            if (unitSelector == null || humanManager == null || unitSelector.SelectedCount != 1)
            {
                return null;
            }

            foreach (int id in unitSelector.SelectedHumanIds)
            {
                return humanManager.GetHuman(id);
            }

            return null;
        }

        // ---------- 이벤트 → 알림 ----------

        private void HandlePossessionStarted(Animal animal)
        {
            AnimalSpecies species = animalManager?.GetSpecies(animal);
            Banner($"당신은 {species?.DisplayName}에게 깃들었다.");
        }

        private void HandlePossessionEnded(Animal animal, bool killed)
        {
            if (killed)
            {
                AnimalSpecies species = animalManager?.GetSpecies(animal);
                Banner($"깃들어 있던 {KoreanText.IGa(species != null ? species.DisplayName : "동물")} 쓰러졌다. 신력을 잃었다.");
            }
        }

        private void HandleDreamReceived(Human human)
        {
            Banner($"{KoreanText.EunNeun(human.Name)} 이상한 꿈을 꾸었다 — {DreamEmotionText.Scene(human.ActiveDream)}.");
        }

        private void HandleStrangeExperience(Human human, string reason)
        {
            Banner($"{human.Name}: \"{reason}\"");
        }

        private void HandleNoticed(Human human, string reason)
        {
            Banner($"{KoreanText.EunNeun(human.Name)} 하늘을 올려다보았다.\n무언가가 있다.");
        }

        private void HandleTrialStarted()
        {
            if (trialSystem != null && trialSystem.Attempt > 1)
            {
                Banner($"세계가 다시 묻는다 — {trialSystem.Title}");
            }
        }

        private void HandleTrialSucceeded()
        {
            Banner("시련 달성 — 첫 신도가 생겼다.\n(M0 완료: 이름 없는 존재 → 첫 신도)");
        }

        private void HandleTrialFailed()
        {
            Banner("시련 실패 — 아무도 당신을 알아차리지 못했다.");
        }

        private void ShowTransientStatus(string message)
        {
            transientStatus = message;
            transientStatusTimer = 3f;
        }

        // ---------- 갱신 ----------

        private void RefreshButtons()
        {
            if (possessionSystem != null)
            {
                possessButtonText.text = possessionSystem.IsPossessing ? "빙의 해제"
                    : possessionSystem.IsTargeting ? "빙의 취소"
                    : $"빙의 (신력 {possessionSystem.StartCost}+)";
            }

            if (dreamSystem != null)
            {
                dreamButtonText.text = $"꿈 (신력 {dreamSystem.Cost})";
            }
        }

        private void RefreshStatus()
        {
            if (transientStatusTimer > 0f)
            {
                transientStatusTimer -= Time.deltaTime;
                statusText.text = transientStatus;
                return;
            }

            if (possessionSystem != null && possessionSystem.IsPossessing)
            {
                AnimalSpecies species = animalManager?.GetSpecies(possessionSystem.Possessed);
                statusText.text = $"{species?.DisplayName}에게 깃듦 — 남은 {Mathf.CeilToInt(possessionSystem.TimeLeft)}초 · WASD/방향키 이동 · 우클릭/Esc 해제";
            }
            else if (possessionSystem != null && possessionSystem.IsTargeting)
            {
                statusText.text = "빙의할 동물을 클릭하세요 (보이는 곳만) · 우클릭/Esc 취소";
            }
            else
            {
                Human selected = GetSingleSelectedHuman();
                statusText.text = selected != null
                    ? $"{selected.Name} 선택됨 — [꿈]으로 감정을 심을 수 있다"
                    : "부족민을 클릭해 고르거나, [빙의]로 동물에 깃드세요";
            }
        }

        private void RefreshTrial()
        {
            if (trialSystem == null || !trialSystem.HasTrial)
            {
                trialTitleText.text = "시련 없음";
                trialBodyText.text = "";
                return;
            }

            trialTitleText.text = $"시련: {trialSystem.Title}";
            trialBodyText.text = trialSystem.IsCompleted
                ? "달성했다."
                : $"{trialSystem.Description}\n남은 날: {trialSystem.DaysLeft}일";
        }

        private void Banner(string message)
        {
            bannerQueue.Enqueue(message);
        }

        private void UpdateBanner()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;

                if (bannerTimer <= 0f)
                {
                    bannerPanel.SetActive(false);
                }

                return;
            }

            if (bannerQueue.Count == 0)
            {
                return;
            }

            bannerText.text = bannerQueue.Dequeue();
            bannerPanel.SetActive(true);
            // 밀린 알림이 많으면 짧게 보여준다
            bannerTimer = bannerQueue.Count > 1 ? bannerSeconds * 0.5f : bannerSeconds;
        }

        // ---------- UI 만들기 ----------

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // 아래 가운데: 개입 바
            RectTransform bar = CreatePanel(root, "InterventionBar", new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(560f, 96f));
            Button possess = CreateButton(bar, "PossessButton", new Vector2(-140f, 18f), new Vector2(250f, 40f), out possessButtonText);
            possess.onClick.AddListener(OnPossessClicked);
            Button dream = CreateButton(bar, "DreamButton", new Vector2(140f, 18f), new Vector2(250f, 40f), out dreamButtonText);
            dream.onClick.AddListener(OnDreamClicked);
            statusText = CreateText(bar, "Status", new Vector2(0f, -26f), new Vector2(540f, 30f), 14, UITheme.TextSecondary, TextAnchor.MiddleCenter);

            // 개입 바 위: 꿈 고르기
            RectTransform popup = CreatePanel(root, "DreamPopup", new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(560f, 250f));
            dreamPopup = popup.gameObject;
            dreamPopupTitle = CreateText(popup, "Title", new Vector2(0f, 100f), new Vector2(520f, 30f), 16, UITheme.TextAccent, TextAnchor.MiddleCenter);
            DreamEmotion[] emotions = { DreamEmotion.Courage, DreamEmotion.Fear, DreamEmotion.Anger, DreamEmotion.Calm };

            for (int i = 0; i < emotions.Length; i++)
            {
                DreamEmotion emotion = emotions[i];
                Button button = CreateButton(popup, $"Dream_{emotion}", new Vector2(0f, 58f - i * 44f), new Vector2(520f, 38f), out Text label);
                label.text = $"{DreamEmotionText.DisplayName(emotion)} — {DreamEmotionText.EffectHint(emotion)}";
                button.onClick.AddListener(() => OnEmotionChosen(emotion));
            }

            dreamPopup.SetActive(false);

            // 오른쪽 위: 시련
            // 맨 위 자원 바(ResourceBarUI) 아래로 내린다.
            RectTransform trial = CreatePanel(root, "TrialPanel", new Vector2(1f, 1f), new Vector2(-16f, -16f - ResourceBarUI.Height), new Vector2(330f, 120f));
            trialTitleText = CreateText(trial, "TrialTitle", new Vector2(0f, 36f), new Vector2(306f, 30f), 15, UITheme.TextAccent, TextAnchor.MiddleLeft);
            trialBodyText = CreateText(trial, "TrialBody", new Vector2(0f, -14f), new Vector2(306f, 70f), 13, UITheme.TextPrimary, TextAnchor.UpperLeft);

            // 위 가운데: 큰 알림
            RectTransform banner = CreatePanel(root, "Banner", new Vector2(0.5f, 1f), new Vector2(0f, -90f - ResourceBarUI.Height), new Vector2(640f, 84f));
            bannerPanel = banner.gameObject;
            bannerText = CreateText(banner, "BannerText", Vector2.zero, new Vector2(610f, 74f), 20, UITheme.TextPrimary, TextAnchor.MiddleCenter);
            bannerPanel.SetActive(false);
        }

        /// <summary>anchor 한 점에 붙는 패널. pivot을 anchor와 같게 둬서 position이 "그 모서리에서의 거리"가 되게 한다.</summary>
        private RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            UITheme.ApplyPanelStyle(go, UITheme.PanelFill);
            return rect;
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, out Text label)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            label = CreateText(rect, "Label", Vector2.zero, size, 15, UITheme.ButtonText, TextAnchor.MiddleCenter);
            return button;
        }
    }
}
