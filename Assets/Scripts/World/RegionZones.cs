using System;
using System.Collections.Generic;

namespace CivilizationSim.World
{
    /// <summary>
    /// 구역별 풍부도 (재설계 계획 3.2, R2). Unity를 참조하지 않는다.
    /// 지역을 ZoneSize×ZoneSize칸 구역으로 나누고, 구역마다 사람이 거둘 수 있는 식물성 식량(열매·씨앗·뿌리)의 양을 든다.
    /// 채워지는 양은 구역 안 칸들의 RegionVegetation.PlantFood 합이라서 식생·계절·그해의 수분을 그대로 따른다.
    /// 거두지 않은 식량은 조금씩 상해서, 한 구역에 쌓이는 양은 대략 한 계절 치에서 멈추고 겨울에는 줄어든다.
    /// 나무는 따로 쌓지 않는다 — 서 있는 나무의 양은 식생(숲·덤불)에서 바로 읽고, 베면 식생이 바뀐다(RegionVegetation.Cut).
    ///
    /// 구역의 양은 지도에 숫자로 보여 주지 않는다(CLAUDE.md 3번 원칙 4). 대신 구역마다 미리 정해 둔 "열매 자리" 칸 가운데
    /// 지금 양으로 채울 수 있는 만큼만 열매가 달린다(HasFruit) — 넉넉한 구역일수록 열매 달린 칸이 많이 보인다.
    /// 사람은 열매 달린 칸으로 걸어가 한 번 거둘 양(ZoneFoodPortion)을 구역에서 덜어 간다.
    /// </summary>
    public sealed class RegionZones
    {
        private readonly RegionTerrain terrain;
        private readonly RegionVegetation vegetation;
        private readonly RegionCoreSettings settings;

        private int[][] patchTiles = Array.Empty<int[]>();
        private readonly int[] fruitCount;
        private readonly int[] cursor;
        private readonly double[] seasonYield;
        private readonly double[] wood;
        private int yieldSeason = -1;
        private bool yieldDirty = true;
        private bool woodDirty = true;
        private readonly List<int> changedTiles = new List<int>();

        /// <summary>구역 한 변의 칸 수.</summary>
        public int ZoneSize { get; }
        public int ZonesX { get; }
        public int ZonesY { get; }
        public int ZoneCount => ZonesX * ZonesY;
        /// <summary>구역마다 지금 거둘 수 있는 식물성 식량(게임의 식량 단위).</summary>
        public double[] Food { get; }
        /// <summary>칸마다 지금 열매가 달려 있는가.</summary>
        public bool[] HasFruit { get; }
        /// <summary>칸마다 열매 자리인가(열매가 달릴 수 있는 칸).</summary>
        public bool[] IsPatch { get; }
        /// <summary>열매 자리가 정해졌는가(BuildPatches를 불렀는가).</summary>
        public bool HasPatches => patchTiles.Length > 0;
        /// <summary>켜면 열매가 달리거나 없어진 칸을 ChangedTiles에 모은다(게임 화면이 읽어 간다). headless에서는 꺼 둔다.</summary>
        public bool TrackChanges { get; set; }
        /// <summary>열매 상태가 바뀐 칸. 읽은 쪽이 Clear한다.</summary>
        public List<int> ChangedTiles => changedTiles;

        public RegionZones(RegionTerrain terrain, RegionVegetation vegetation, RegionCoreSettings settings)
        {
            this.terrain = terrain;
            this.vegetation = vegetation;
            this.settings = settings;
            ZoneSize = Math.Max(1, settings.ZoneSize);
            ZonesX = (terrain.Width + ZoneSize - 1) / ZoneSize;
            ZonesY = (terrain.Height + ZoneSize - 1) / ZoneSize;
            Food = new double[ZoneCount];
            HasFruit = new bool[terrain.TileCount];
            IsPatch = new bool[terrain.TileCount];
            fruitCount = new int[ZoneCount];
            cursor = new int[ZoneCount];
            seasonYield = new double[ZoneCount];
            wood = new double[ZoneCount];
        }

        /// <summary>칸이 속한 구역.</summary>
        public int ZoneOf(int tile)
        {
            return ZoneAt(tile % terrain.Width, tile / terrain.Width);
        }

        public int ZoneAt(int x, int y)
        {
            return y / ZoneSize * ZonesX + x / ZoneSize;
        }

        /// <summary>
        /// 구역마다 열매 자리(열매가 달릴 수 있는 칸)를 정한다. 칸 좌표의 해시로 ZonePatchDensity 비율만큼 고르므로 시드가 같으면 자리도 같다.
        /// blocked가 true인 칸(사람이 설 수 없는 칸)과 물은 뺀다. 이미 달린 열매는 지우고 다시 맞춘다.
        /// </summary>
        public void BuildPatches(int seed, bool[] blocked = null)
        {
            List<int>[] lists = new List<int>[ZoneCount];

            for (int z = 0; z < lists.Length; z++)
            {
                lists[z] = new List<int>();
                fruitCount[z] = 0;
                cursor[z] = 0;
            }

            for (int i = 0; i < terrain.TileCount; i++)
            {
                if (HasFruit[i])
                {
                    HasFruit[i] = false;
                    NoteChanged(i);
                }

                IsPatch[i] = vegetation.Potential[i] != RegionVegetationType.Water && (blocked == null || !blocked[i])
                    && HashToUnit(i, seed) < settings.ZonePatchDensity;

                if (IsPatch[i])
                {
                    lists[ZoneOf(i)].Add(i);
                }
            }

            patchTiles = new int[ZoneCount][];

            for (int z = 0; z < lists.Length; z++)
            {
                // 칸 번호 순서로 달리면 구역의 아래 줄부터 채워져 줄무늬가 된다 — 해시 순서로 섞는다
                lists[z].Sort((a, b) => HashToUnit(a, seed ^ 0x51ed270b).CompareTo(HashToUnit(b, seed ^ 0x51ed270b)));
                patchTiles[z] = lists[z].ToArray();
                SyncFruit(z);
            }
        }

        /// <summary>식생이 바뀌었다(해 넘김·벌목·불) — 다음 계산 때 구역의 산출량과 나무를 다시 읽는다.</summary>
        public void MarkDirty()
        {
            yieldDirty = true;
            woodDirty = true;
        }

        /// <summary>그 계절 한 철 동안 이 구역에서 나는 식물성 식량(게임의 식량 단위).</summary>
        public double SeasonYield(int zone, int seasonIndex)
        {
            RefreshYield(seasonIndex);
            return seasonYield[zone];
        }

        /// <summary>평소 해(가뭄도 풍년도 아닌 해)라면 지금 식생으로 이 구역에서 한 해 동안 나는 식물성 식량. 터를 견줄 때 쓴다.</summary>
        public double NormalYearYield(int zone)
        {
            int x0 = zone % ZonesX * ZoneSize;
            int y0 = zone / ZonesX * ZoneSize;
            double sum = 0.0;

            for (int y = y0; y < Math.Min(terrain.Height, y0 + ZoneSize); y++)
            {
                for (int x = x0; x < Math.Min(terrain.Width, x0 + ZoneSize); x++)
                {
                    for (int season = 0; season < RegionClimate.SeasonCount; season++)
                    {
                        sum += vegetation.PlantFoodNormal(y * terrain.Width + x, season);
                    }
                }
            }

            return sum * settings.ZoneFoodScale;
        }

        /// <summary>이 구역에 서 있는 나무의 양(식생에서 읽는다).</summary>
        public double Wood(int zone)
        {
            if (woodDirty)
            {
                Array.Clear(wood, 0, wood.Length);

                for (int i = 0; i < terrain.TileCount; i++)
                {
                    wood[ZoneOf(i)] += vegetation.Wood(i);
                }

                woodDirty = false;
            }

            return wood[zone];
        }

        /// <summary>
        /// 시간이 흐른다. seasonFraction은 한 계절에 대한 비율(계절이 10일이면 하루에 0.1).
        /// 그만큼 식량이 자라고, 거두지 않은 식량은 한 계절에 ZoneFoodKeepPerSeason만 남는 속도로 상한다.
        /// </summary>
        public void Grow(int seasonIndex, double seasonFraction)
        {
            RefreshYield(seasonIndex);
            double keep = Math.Pow(Math.Max(0.0, Math.Min(1.0, settings.ZoneFoodKeepPerSeason)), seasonFraction);

            for (int z = 0; z < Food.Length; z++)
            {
                Food[z] = (Food[z] + seasonYield[z] * seasonFraction) * keep;
                SyncFruit(z);
            }
        }

        /// <summary>시작할 때의 양을 정한다: 빈 상태에서 한 해(봄 → 겨울)를 돌린 양 — 겨울을 막 넘긴 땅에서 시작한다.</summary>
        public void Settle(int stepsPerSeason = 10)
        {
            Array.Clear(Food, 0, Food.Length);
            int steps = Math.Max(1, stepsPerSeason);

            for (int season = 0; season < RegionClimate.SeasonCount; season++)
            {
                for (int k = 0; k < steps; k++)
                {
                    Grow(season, 1.0 / steps);
                }
            }
        }

        /// <summary>열매 달린 칸에서 한 번 거둔다. 거둔 양을 돌려주고 그 칸의 열매는 없어진다. 열매가 없으면 0.</summary>
        public int TakeFruit(int tile)
        {
            if (tile < 0 || tile >= HasFruit.Length || !HasFruit[tile])
            {
                return 0;
            }

            int zone = ZoneOf(tile);
            int amount = (int)Math.Min(settings.ZoneFoodPortion, Math.Floor(Food[zone]));
            Food[zone] = Math.Max(0.0, Food[zone] - amount);
            HasFruit[tile] = false;
            fruitCount[zone]--;
            NoteChanged(tile);
            return Math.Max(0, amount);
        }

        /// <summary>구역에서 양으로 바로 덜어 낸다(칸을 거치지 않는 계산 — 검증과 연 단위 함수). 실제로 덜어 낸 양을 돌려준다.</summary>
        public double Take(int zone, double amount)
        {
            double taken = Math.Max(0.0, Math.Min(amount, Food[zone]));
            Food[zone] -= taken;
            SyncFruit(zone);
            return taken;
        }

        /// <summary>이 구역에 지금 열매가 달린 칸 수.</summary>
        public int FruitCount(int zone)
        {
            return fruitCount[zone];
        }

        /// <summary>이 구역의 열매 자리 수.</summary>
        public int PatchCount(int zone)
        {
            return zone < patchTiles.Length ? patchTiles[zone].Length : 0;
        }

        private void RefreshYield(int seasonIndex)
        {
            if (!yieldDirty && seasonIndex == yieldSeason)
            {
                return;
            }

            Array.Clear(seasonYield, 0, seasonYield.Length);

            for (int i = 0; i < terrain.TileCount; i++)
            {
                seasonYield[ZoneOf(i)] += vegetation.PlantFood(i, seasonIndex) * settings.ZoneFoodScale;
            }

            yieldSeason = seasonIndex;
            yieldDirty = false;
        }

        /// <summary>열매 달린 칸 수를 지금 양에 맞춘다: 양 ÷ 한 번 거둘 양만큼(열매 자리 수까지).</summary>
        private void SyncFruit(int zone)
        {
            if (zone >= patchTiles.Length)
            {
                return;
            }

            int[] patches = patchTiles[zone];
            int portion = Math.Max(1, settings.ZoneFoodPortion);
            int target = Math.Min(patches.Length, (int)(Food[zone] / portion));

            while (fruitCount[zone] < target)
            {
                // 다음 빈 자리에 열매가 달린다 — 방금 거둔 자리가 아니라 돌아가며 채워진다
                int tile = patches[cursor[zone] % patches.Length];
                cursor[zone] = (cursor[zone] + 1) % patches.Length;

                if (!HasFruit[tile])
                {
                    HasFruit[tile] = true;
                    fruitCount[zone]++;
                    NoteChanged(tile);
                }
            }

            for (int k = patches.Length - 1; k >= 0 && fruitCount[zone] > target; k--)
            {
                int tile = patches[(cursor[zone] + k) % patches.Length];

                if (HasFruit[tile])
                {
                    HasFruit[tile] = false;
                    fruitCount[zone]--;
                    NoteChanged(tile);
                }
            }
        }

        private void NoteChanged(int tile)
        {
            if (TrackChanges)
            {
                changedTiles.Add(tile);
            }
        }

        private static double HashToUnit(int value, int seed)
        {
            unchecked
            {
                uint h = (uint)value * 0x9e3779b1u ^ (uint)seed * 0x85ebca6bu;
                h ^= h >> 15;
                h *= 0x2c1b3c6du;
                h ^= h >> 12;
                h *= 0x297a2d39u;
                h ^= h >> 15;
                return h / 4294967296.0;
            }
        }
    }
}
