using System.Collections.Generic;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    public class HumanManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingHealth = 100;
        [SerializeField, Range(0, 100)] private int startingHunger = 20;

        [Header("스폰 뭉치기 (미확정 값 — CLAUDE.md 6번. 바꿀 곳은 여기 하나뿐)")]
        // 기본값 1이면 5명이 3x3 타일 안에서만 스폰되므로, 서로 간 최대 거리가 4타일을
        // 넘지 않는다 — SettlementManager의 기본 foundingRadius(4)와 정확히 맞아떨어져서
        // 정착지 조건의 "인원이 모였는가" 부분은 항상 통과하게 만드는 값이다.
        [SerializeField, Min(0)] private int spawnClusterRadius = 1;

        private readonly List<Human> humans = new List<Human>();
        private int nextHumanId;

        public IReadOnlyList<Human> Humans => humans;
        public int TotalPopulation => CountAliveHumans();

        public Human CreateHuman(Vector2Int position)
        {
            Human human = new Human(nextHumanId, position)
            {
                Health = startingHealth,
                Hunger = startingHunger,
                Name = HumanNames.ForId(nextHumanId)
            };

            nextHumanId++;
            humans.Add(human);
            return human;
        }

        /// <summary>
        /// 시작 유닛을 맵 전체에 완전 무작위로 흩뿌리지 않고, 자원이 좋은 지점 하나를
        /// 골라 그 주변 <see cref="spawnClusterRadius"/> 반경 안에 뭉쳐서 스폰한다.
        /// 한 부족으로 시작하는 사람들이니 이미 모여있는 게 자연스럽고,
        /// 무엇보다 <see cref="Society.SettlementManager"/>의 foundingRadius(기본 4타일) 안에
        /// 들어와야 정착지가 실제로 생길 수 있다 — 완전 무작위 스폰이면 서로 너무 멀어서
        /// 정착지 조건이 사실상 안 맞았다.
        /// </summary>
        public List<Human> SpawnRandomHumans(WorldGenerator world, int count, int seed)
        {
            List<Human> spawnedHumans = new List<Human>();

            if (world == null || !world.HasGeneratedWorld || count <= 0)
            {
                return spawnedHumans;
            }

            System.Random random = new System.Random(seed);
            Vector2Int? center = FindResourceRichSpawnCenter(world, random);

            if (center == null)
            {
                return spawnedHumans;
            }

            int attemptsRemaining = Mathf.Max(100, count * 50);

            while (spawnedHumans.Count < count && attemptsRemaining > 0)
            {
                attemptsRemaining--;

                int offsetX = random.Next(-spawnClusterRadius, spawnClusterRadius + 1);
                int offsetY = random.Next(-spawnClusterRadius, spawnClusterRadius + 1);
                Vector2Int position = center.Value + new Vector2Int(offsetX, offsetY);

                if (!world.IsDryGround(position))
                {
                    continue;
                }

                spawnedHumans.Add(CreateHuman(position));
            }

            return spawnedHumans;
        }

        /// <summary>
        /// 시작 부족 여럿의 무리를 만든다(부족 고르기). 첫 무리는 자원이 좋은 곳, 나머지는 그 둘레 regionRadius 안에서
        /// 다른 무리와 minSpacing 넘게 떨어진 곳 가운데 자원이 좋은 곳. 자리를 못 찾은 무리는 빠진다.
        /// </summary>
        public List<List<Human>> SpawnHumanGroups(WorldGenerator world, int groupCount, int groupSize, int minSpacing, int regionRadius, int seed,
            Vector2Int? firstCenter = null)
        {
            List<List<Human>> groups = new List<List<Human>>();

            if (world == null || !world.HasGeneratedWorld || groupCount <= 0 || groupSize <= 0)
            {
                return groups;
            }

            System.Random random = new System.Random(seed);
            // 첫 무리는 맵 안쪽에서 고른다 — 가장자리에 걸리면 나머지 무리가 들어갈 땅이 모자란다.
            // 떠났다 돌아온 땅이면 옛 터에 선다(firstCenter)
            int margin = Mathf.Min(regionRadius / 2, Mathf.Min(world.Width, world.Height) / 4);
            Vector2Int? first = firstCenter ?? FindResourceRichSpawnCenter(world, random, margin);

            if (first == null)
            {
                return groups;
            }

            List<Vector2Int> centers = new List<Vector2Int> { first.Value };

            while (centers.Count < groupCount)
            {
                Vector2Int? next = FindSpacedSpawnCenter(world, random, first.Value, regionRadius, minSpacing, centers);

                if (next == null)
                {
                    break;
                }

                centers.Add(next.Value);
            }

            for (int g = 0; g < centers.Count; g++)
            {
                List<Human> group = new List<Human>();
                int attemptsRemaining = Mathf.Max(100, groupSize * 50);

                while (group.Count < groupSize && attemptsRemaining > 0)
                {
                    attemptsRemaining--;
                    Vector2Int position = centers[g] + new Vector2Int(random.Next(-spawnClusterRadius, spawnClusterRadius + 1), random.Next(-spawnClusterRadius, spawnClusterRadius + 1));

                    if (world.IsDryGround(position))
                    {
                        group.Add(CreateHuman(position));
                    }
                }

                if (group.Count > 0)
                {
                    groups.Add(group);
                }
            }

            return groups;
        }

        private static Vector2Int? FindSpacedSpawnCenter(WorldGenerator world, System.Random random, Vector2Int regionCenter, int regionRadius, int minSpacing, List<Vector2Int> taken)
        {
            const int candidateCount = 80;
            const int resourceCheckRadius = 5;
            Vector2Int? best = null;
            int bestScore = -1;

            for (int i = 0; i < candidateCount; i++)
            {
                Vector2Int candidate = regionCenter + new Vector2Int(random.Next(-regionRadius, regionRadius + 1), random.Next(-regionRadius, regionRadius + 1));

                if (!world.IsDryGround(candidate) || (candidate - regionCenter).sqrMagnitude > regionRadius * regionRadius)
                {
                    continue;
                }

                bool tooClose = false;

                for (int t = 0; t < taken.Count; t++)
                {
                    if ((taken[t] - candidate).sqrMagnitude < minSpacing * minSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                {
                    continue;
                }

                int score = SumNearbyResources(world, candidate, resourceCheckRadius);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>
        /// 후보 지점 여러 개를 뽑아 그중 주변 자원(식량+나무)이 가장 많은 곳을 스폰 중심으로 고른다.
        /// 정착지 조건(<see cref="Society.SettlementManager"/>의 requiredNearbyFood/Wood)을
        /// 넉넉히 만족할 가능성을 높이기 위한 것 — 완전 무작위 지점이면 산·언덕처럼
        /// 자원이 적은 곳이 걸릴 수 있다.
        /// </summary>
        private static Vector2Int? FindResourceRichSpawnCenter(WorldGenerator world, System.Random random, int margin = 0)
        {
            const int candidateCount = 40;
            const int resourceCheckRadius = 5;

            Vector2Int? best = null;
            int bestScore = -1;

            for (int i = 0; i < candidateCount; i++)
            {
                Vector2Int candidate = new Vector2Int(random.Next(margin, world.Width - margin), random.Next(margin, world.Height - margin));

                if (!world.IsDryGround(candidate))
                {
                    continue;
                }

                int score = SumNearbyResources(world, candidate, resourceCheckRadius);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private static int SumNearbyResources(WorldGenerator world, Vector2Int center, int radius)
        {
            int total = 0;

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    if (world.TryGetTileData(new Vector2Int(x, y), out TileData tile))
                    {
                        total += tile.FoodAmount + tile.WoodAmount;
                    }
                }
            }

            return total;
        }

        public Human GetHuman(int humanId)
        {
            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].Id == humanId)
                {
                    return humans[i];
                }
            }

            return null;
        }

        public List<Human> GetUnassignedHumansNear(Vector2Int center, int maxDistance)
        {
            List<Human> results = new List<Human>();

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.HasTribe)
                {
                    continue;
                }

                if (GetManhattanDistance(center, human.Position) <= maxDistance)
                {
                    results.Add(human);
                }
            }

            return results;
        }

        private int CountAliveHumans()
        {
            int count = 0;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive)
                {
                    count++;
                }
            }

            return count;
        }

        private static int GetManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
