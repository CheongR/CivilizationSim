using System;
using System.Collections.Generic;
using System.IO;
using CivilizationSim.Society;
using CivilizationSim.UI;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 저장 최소형 (재설계 계획 R5, 2.2 "저장: 시드 + 시뮬레이션 상태 + 흔적"). F5로 적고 F9로 이어 간다. 저장 칸은 하나다.
    /// 땅은 시드로 다시 만들 수 있어서 적지 않는다 — 사람이 바꾼 것만 적는다(떠난 땅의 기록 RegionMemory와 같은 형식):
    /// - 세계: 세계 시드(확인용), 무리가 있는 타일, 아는 타일, 남은 갈래, 떠나온 땅의 기록들
    /// - 지금 땅: 식생·사슴, 흔적 기록, 길, 다 지은 건물, 무덤 터
    /// - 플레이어 부족: 이름, 사람 수, 창고, 의존, 도구 단계, 날짜, 넘긴 시대 수
    /// - 이웃 부족(수치): 이름, 사람 수, 자리, 먹을 것, 도구 단계
    /// 불러오면 먼 땅에서 옮겨 올 때와 같은 길로 씬을 다시 연다(WorldSession.Arrival). 사람 개개인(이름·나이)과
    /// 2층 상태(믿음·지도자·씨족·숙고·기대)는 적지 않는다 — 불러온 무리는 같은 수의 새 사람으로 선다.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        private const int Magic = 0x53564943; // "CIVS"
        private const int Version = 2; // 2: 흔적 기록에 개간 자리
        private const string FileName = "save1.civ";

        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private WorldMapSystem worldMapSystem;
        [SerializeField] private EraTransition eraTransition;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [Tooltip("저장·불러오기 알림이 떠 있는 시간(초, 멈춘 동안에도 흐른다).")]
        [SerializeField, Min(0.5f)] private float noticeSeconds = 2.5f;

        /// <summary>이웃 부족 하나(수치).</summary>
        private sealed class NeighborData
        {
            public string Name;
            public int Population;
            public Vector2Int Site;
            public int Food;
            public int ToolTier;
        }

        // 씬을 다시 연 뒤 플레이어 부족이 선 다음에 세울 이웃 부족. 씬이 바뀌어도 남아야 해서 정적이다
        private static List<NeighborData> pendingNeighbors;

        private Text notice;
        private float noticeTimer;

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool HasSave => File.Exists(SavePath);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pendingNeighbors = null;
        }

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            worldMapSystem = worldMapSystem != null ? worldMapSystem : FindAnyObjectByType<WorldMapSystem>();
            eraTransition = eraTransition != null ? eraTransition : FindAnyObjectByType<EraTransition>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5))
            {
                Show(Save(out string reason) ? "여기까지 적어 두었다" : reason);
            }
            else if (Input.GetKeyDown(KeyCode.F9))
            {
                if (!Load(out string reason))
                {
                    Show(reason);
                }
            }

            RestorePendingNeighbors();

            if (notice != null && noticeTimer > 0f)
            {
                noticeTimer -= Time.unscaledDeltaTime;

                if (noticeTimer <= 0f)
                {
                    notice.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>지금 판을 저장 칸에 적는다. 안 되면 화면에 보일 이유를 돌려준다.</summary>
        public bool Save(out string reason)
        {
            reason = null;
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (tribe == null || clock == null || worldMapSystem == null || !WorldSession.HasWorld)
            {
                reason = "아직 적어 둘 판이 없다 — 부족을 고른 뒤에 적을 수 있다";
                return false;
            }

            if (eraTransition != null && eraTransition.IsSkipping)
            {
                reason = "해가 지나가는 중에는 적을 수 없다";
                return false;
            }

            RegionMemory land = worldMapSystem.CaptureCurrentLand(tribe, true);

            if (land == null)
            {
                reason = "땅이 아직 만들어지지 않았다";
                return false;
            }

            string temp = SavePath + ".tmp";

            try
            {
                using (BinaryWriter writer = new BinaryWriter(File.Create(temp)))
                {
                    writer.Write(Magic);
                    writer.Write(Version);

                    // 세계
                    writer.Write(WorldSession.WorldSeed);
                    writer.Write(WorldSession.CurrentTile);
                    writer.Write(WorldSession.Known.Length);
                    writer.Write(WorldSession.Known);
                    writer.Write(WorldSession.LeftBands.Count);

                    foreach (WorldSession.LeftBand band in WorldSession.LeftBands)
                    {
                        writer.Write(band.Tile);
                        writer.Write(band.Population);
                        writer.Write(band.StartPopulation);
                        writer.Write(band.HuntLean);
                        writer.Write(band.LeftYear);
                        writer.Write(band.Name ?? string.Empty);
                    }

                    writer.Write(WorldSession.Memories.Count);

                    foreach (RegionMemory memory in WorldSession.Memories.Values)
                    {
                        memory.Write(writer);
                    }

                    // 지금 땅
                    land.Write(writer);

                    // 플레이어 부족
                    writer.Write(tribe.Name ?? string.Empty);
                    writer.Write(CountAlive(tribe));
                    writer.Write(tribe.TotalFood);
                    writer.Write(tribe.StoredWood);
                    writer.Write(tribe.StoredStone);
                    writer.Write(tribe.StoredOre);
                    writer.Write(tribe.Orders != null ? tribe.Orders.HuntLean : 0);
                    writer.Write((int)tribe.ToolTier);
                    writer.Write(clock.CurrentDay);
                    writer.Write(eraTransition != null ? eraTransition.SkipCount : 0);

                    // 이웃 부족(수치)
                    List<Tribe> neighbors = new List<Tribe>();
                    IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

                    for (int i = 0; i < tribes.Count; i++)
                    {
                        if (tribes[i] != tribe && tribes[i].IsNumeric && !tribes[i].Dissolved && tribes[i].Population > 0)
                        {
                            neighbors.Add(tribes[i]);
                        }
                    }

                    writer.Write(neighbors.Count);

                    foreach (Tribe neighbor in neighbors)
                    {
                        writer.Write(neighbor.Name ?? string.Empty);
                        writer.Write(neighbor.Population);
                        writer.Write(neighbor.SettlementPosition.x);
                        writer.Write(neighbor.SettlementPosition.y);
                        writer.Write(neighbor.StoredFood);
                        writer.Write((int)neighbor.ToolTier);
                    }
                }

                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                File.Move(temp, SavePath);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SaveSystem] 저장 실패: {exception}");
                reason = "적어 두지 못했다";
                return false;
            }
        }

        /// <summary>저장 칸의 판을 이어 간다 — 씬을 다시 연다. 안 되면 화면에 보일 이유를 돌려준다.</summary>
        public bool Load(out string reason)
        {
            reason = null;

            if (!HasSave)
            {
                reason = "적어 둔 판이 없다";
                return false;
            }

            if (eraTransition != null && eraTransition.IsSkipping)
            {
                reason = "해가 지나가는 중에는 불러올 수 없다";
                return false;
            }

            try
            {
                using (BinaryReader reader = new BinaryReader(File.OpenRead(SavePath)))
                {
                    if (reader.ReadInt32() != Magic || reader.ReadInt32() != Version)
                    {
                        reason = "읽을 수 없는 저장 파일이다";
                        return false;
                    }

                    int worldSeed = reader.ReadInt32();

                    if (WorldSession.HasWorld && worldSeed != WorldSession.WorldSeed)
                    {
                        reason = "다른 세계의 저장 파일이다";
                        return false;
                    }

                    int currentTile = reader.ReadInt32();
                    byte[] known = reader.ReadBytes(reader.ReadInt32());
                    int bandCount = reader.ReadInt32();
                    List<WorldSession.LeftBand> bands = new List<WorldSession.LeftBand>();

                    for (int i = 0; i < bandCount; i++)
                    {
                        bands.Add(new WorldSession.LeftBand
                        {
                            Tile = reader.ReadInt32(),
                            Population = reader.ReadDouble(),
                            StartPopulation = reader.ReadInt32(),
                            HuntLean = reader.ReadInt32(),
                            LeftYear = reader.ReadInt32(),
                            Name = reader.ReadString(),
                        });
                    }

                    int memoryCount = reader.ReadInt32();
                    List<RegionMemory> memories = new List<RegionMemory>();

                    for (int i = 0; i < memoryCount; i++)
                    {
                        memories.Add(RegionMemory.Read(reader));
                    }

                    RegionMemory land = RegionMemory.Read(reader);
                    land.Tile = currentTile;

                    WorldSession.ArrivalData arrival = new WorldSession.ArrivalData
                    {
                        TribeName = reader.ReadString(),
                        Population = reader.ReadInt32(),
                        Food = reader.ReadInt32(),
                        Wood = reader.ReadInt32(),
                        Stone = reader.ReadInt32(),
                        Ore = reader.ReadInt32(),
                        HuntLean = reader.ReadInt32(),
                        ToolTier = reader.ReadInt32(),
                        Day = reader.ReadInt32(),
                        EraSkips = reader.ReadInt32(),
                        FromTile = currentTile,
                        FromSave = true,
                        HasSite = land.LastSite.x >= 0,
                        Site = land.LastSite,
                    };

                    int neighborCount = reader.ReadInt32();
                    List<NeighborData> neighbors = new List<NeighborData>();

                    for (int i = 0; i < neighborCount; i++)
                    {
                        neighbors.Add(new NeighborData
                        {
                            Name = reader.ReadString(),
                            Population = reader.ReadInt32(),
                            Site = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                            Food = reader.ReadInt32(),
                            ToolTier = reader.ReadInt32(),
                        });
                    }

                    if (arrival.Population <= 0)
                    {
                        reason = "적어 둔 판에 살아 있는 사람이 없다";
                        return false;
                    }

                    memories.Add(land); // 지금 땅도 떠난 땅의 기록처럼 덮는다(따라잡을 해는 없다)
                    WorldSession.PrepareRestore(currentTile, known, bands, memories);
                    WorldSession.Arrival = arrival;
                    pendingNeighbors = neighbors;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SaveSystem] 불러오기 실패: {exception}");
                reason = "적어 둔 판을 읽지 못했다";
                return false;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return true;
        }

        /// <summary>불러온 판에서 플레이어 부족이 선 뒤에 이웃 부족(수치)을 다시 세운다.</summary>
        private void RestorePendingNeighbors()
        {
            if (pendingNeighbors == null || tribeManager == null || tribeManager.GetPlayerTribe() == null || WorldSession.Arrival != null)
            {
                return;
            }

            List<NeighborData> neighbors = pendingNeighbors;
            pendingNeighbors = null;

            for (int i = 0; i < neighbors.Count; i++)
            {
                NeighborData data = neighbors[i];
                Tribe neighbor = tribeManager.CreateTribe(false, data.Name);

                if (rivalTribeSystem != null)
                {
                    rivalTribeSystem.AdoptAsNeighbor(neighbor, data.Population, data.Site);
                }
                else
                {
                    neighbor.IsNumeric = true;
                    neighbor.Population = data.Population;
                    neighbor.SettlementPosition = data.Site;
                }

                neighbor.StoredFood = data.Food;
                neighbor.ToolTier = (ToolTier)data.ToolTier;
            }

            Show("적어 둔 판을 이어 간다");
        }

        private int CountAlive(Tribe tribe)
        {
            int count = 0;

            if (humanManager != null)
            {
                IReadOnlyList<Human> humans = humanManager.Humans;

                for (int i = 0; i < humans.Count; i++)
                {
                    if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>화면 위쪽 가운데에 짧은 알림을 띄운다(멈춘 동안에도 사라진다).</summary>
        private void Show(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (notice == null)
            {
                Canvas canvas = FindOverlayCanvas();

                if (canvas == null)
                {
                    Debug.Log("[SaveSystem] " + message);
                    return;
                }

                GameObject go = new GameObject("SaveNotice", typeof(RectTransform));
                go.transform.SetParent(canvas.transform, false);
                RectTransform rect = (RectTransform)go.transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -72f);
                rect.sizeDelta = new Vector2(520f, 28f);
                notice = UITheme.StyleText(go.AddComponent<Text>(), UITheme.TextRole.Value);
                notice.alignment = TextAnchor.MiddleCenter;
                notice.raycastTarget = false;
                UITheme.AddShadow(notice);
            }

            notice.text = message;
            notice.gameObject.SetActive(true);
            notice.transform.SetAsLastSibling();
            noticeTimer = noticeSeconds;
        }

        /// <summary>화면 UI가 모여 있는 캔버스(자식이 가장 많은 Overlay 캔버스).</summary>
        private static Canvas FindOverlayCanvas()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            Canvas best = null;

            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].isRootCanvas && canvases[i].renderMode == RenderMode.ScreenSpaceOverlay
                    && (best == null || canvases[i].transform.childCount > best.transform.childCount))
                {
                    best = canvases[i];
                }
            }

            return best;
        }
    }
}
