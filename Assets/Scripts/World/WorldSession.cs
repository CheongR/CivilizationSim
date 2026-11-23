using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 한 판 동안 이어지는 세계의 상태 (재설계 계획 3.9 E). 세계 지도, 지금 무리가 있는 타일, 살핀 타일, 떠나온 땅에 남은 갈래,
    /// 그리고 다른 타일로 옮겨 갈 때 들고 가는 것(<see cref="Arrival"/>)을 갖는다.
    /// 먼 땅으로 떠나면 씬을 다시 열어 그 타일의 지형 지도를 새로 만든다 — 씬이 바뀌어도 남아야 해서 정적 상태로 둔다.
    /// 떠나온 땅은 <see cref="Memories"/>에 사람이 바꾼 것만 남긴다(돌아오면 다시 만들고 덮는다). "처음부터"와 Play 시작 때 비운다.
    /// </summary>
    public static class WorldSession
    {
        /// <summary>타일을 얼마나 아는가.</summary>
        public const byte Unknown = 0;
        /// <summary>멀리서 본 타일 — 바이옴 색만 안다.</summary>
        public const byte Seen = 1;
        /// <summary>살피고 온 타일 — 자세히 알고, 그리로 떠날 수 있다.</summary>
        public const byte Scouted = 2;

        /// <summary>떠나온 땅에 남은 갈래(수치로만 있다).</summary>
        public sealed class LeftBand
        {
            public int Tile;
            public double Population;
            public int HuntLean;
            public int LeftYear;
            public string Name;
            /// <summary>떠날 때 남은 사람 수. 돌아오면 떠나온 땅의 기록(RegionMemory)에서 이 수로 시작해 연 단위 함수로 따라잡는다.</summary>
            public int StartPopulation;
        }

        /// <summary>다른 타일로 옮겨 가는 무리가 들고 가는 것. 새 지형 지도가 만들어진 뒤 한 번 쓰고 비운다.</summary>
        public sealed class ArrivalData
        {
            public int Population;
            public int Food;
            public int Wood;
            public int Stone;
            public int Ore;
            public int HuntLean;
            public int Day;
            public int EraSkips;
            public string TribeName;
            public int FromTile;
            /// <summary>가는 땅에 남아 있던 갈래가 떠날 때의 사람 수(그 땅의 기록이 있을 때). 따라잡기가 끝나면 남은 수만큼 무리에 더한다.</summary>
            public int StayersAtLeave;
            /// <summary>가는 땅의 기록을 떠난 뒤 흐른 해(따라잡기).</summary>
            public int CatchUpYears;
            /// <summary>가는 땅에 기록이 있으면 그 땅의 마지막 터에 선다.</summary>
            public bool HasSite;
            public Vector2Int Site;
        }

        public static HexWorld World { get; private set; }
        public static int CurrentTile { get; private set; } = -1;
        /// <summary>시작 타일 — 기준 기후(RegionCoreConfig)와 씬의 시드를 그대로 쓰는 타일.</summary>
        public static int HomeTile { get; private set; } = -1;
        public static byte[] Known { get; private set; }
        public static List<LeftBand> LeftBands { get; } = new List<LeftBand>();
        public static ArrivalData Arrival { get; set; }
        /// <summary>떠나온 땅의 기록(타일 번호 → 기록). 그 땅으로 돌아가면 쓰고 지운다.</summary>
        public static Dictionary<int, RegionMemory> Memories { get; } = new Dictionary<int, RegionMemory>();
        /// <summary>시작 타일의 지형 지도 시드(씬의 WorldGenerator에 적힌 값).</summary>
        public static int HomeRegionSeed { get; private set; }
        public static bool HasWorld => World != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            World = null;
            CurrentTile = -1;
            HomeTile = -1;
            Known = null;
            LeftBands.Clear();
            Memories.Clear();
            Arrival = null;
            HomeRegionSeed = 0;
        }

        /// <summary>세계가 아직 없으면 만든다. 시작 타일은 기준 기후에 가장 가까운, 들어가 살 수 있는 타일이다.</summary>
        public static void EnsureWorld(int worldSeed, HexWorld.Settings settings, RegionClimate baseClimate, int homeRegionSeed)
        {
            if (World != null)
            {
                return;
            }

            World = new HexWorld(worldSeed, settings);
            Known = new byte[World.Count];
            HomeRegionSeed = homeRegionSeed;
            double precipitation = 0.0;
            double temperature = 0.0;

            for (int i = 0; i < RegionClimate.SeasonCount; i++)
            {
                precipitation += baseClimate.PrecipitationMm[i];
                temperature += baseClimate.TemperatureC[i] / RegionClimate.SeasonCount;
            }

            HomeTile = World.FindClosestClimate(precipitation, temperature);
            CurrentTile = HomeTile;
            Reveal(CurrentTile);
        }

        /// <summary>그 타일을 살핀 것으로 하고, 이웃 타일은 멀리서 본 것으로 한다.</summary>
        public static void Reveal(int tile)
        {
            if (World == null || tile < 0 || tile >= World.Count)
            {
                return;
            }

            Known[tile] = Scouted;

            for (int d = 0; d < HexWorld.NeighborCount; d++)
            {
                int next = World.Neighbor(tile, d);

                if (next >= 0 && Known[next] < Seen)
                {
                    Known[next] = Seen;
                }
            }
        }

        public static void MoveTo(int tile)
        {
            CurrentTile = tile;
            Reveal(tile);
        }

        /// <summary>지금 타일의 지형 지도를 만들 시드. 시작 타일은 씬에 적힌 시드를 그대로 쓴다.</summary>
        public static int CurrentRegionSeed => World == null || CurrentTile == HomeTile ? HomeRegionSeed : World.RegionSeed(CurrentTile);

        /// <summary>지금 타일의 기후 입력. 시작 타일은 기준 기후 그대로다.</summary>
        public static RegionClimate CurrentClimate(RegionClimate baseClimate)
        {
            return World == null || CurrentTile == HomeTile ? baseClimate : World.ToRegionClimate(CurrentTile, baseClimate, HomeTile);
        }
    }
}
