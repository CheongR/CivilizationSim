using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class SettlementManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int minFounders = 3;
        [SerializeField, Min(1)] private int foundingRadius = 4;
        [SerializeField, Min(1)] private int resourceScanRadius = 5;

        /// <summary>정착지를 세울 때 사람들이 모여 있어야 하는 거리(맨해튼). 월드 표시의 "정착 범위" 원에도 쓴다(2026-11-02).</summary>
        public int FoundingRadius => foundingRadius;
        [SerializeField, Min(0)] private int requiredNearbyFood = 16;
        [SerializeField, Min(0)] private int requiredNearbyWood = 10;

        private readonly List<Settlement> settlements = new List<Settlement>();
        private int nextSettlementId;

        public IReadOnlyList<Settlement> Settlements => settlements;

        /// <summary>
        /// 이미 존재하는 <paramref name="tribe"/>가 <paramref name="position"/> 주변에
        /// 정착지를 세울 수 있는지 검사한다. founders는 그 부족 소속 인원 중
        /// 반경 안에 있는 사람들이다 (5번 "확정된 설계 결정": 부족이 먼저 있고
        /// 그 소속 인원이 모여서 정착지를 세운다 — 정착지가 부족을 만들지 않는다).
        /// </summary>
        public bool CanFoundSettlement(Tribe tribe, Vector2Int position, IReadOnlyList<Human> humans, WorldGenerator world, out List<Human> founders)
        {
            founders = new List<Human>();

            if (tribe == null || world == null || humans == null || !world.TryGetTileData(position, out TileData tile))
            {
                return false;
            }

            if (!tile.IsWalkable || tile.HasOwner || tile.HasBuilding || !world.IsDryGround(position))
            {
                return false;
            }

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.TribeId != tribe.Id)
                {
                    continue;
                }

                if (GetManhattanDistance(position, human.Position) <= foundingRadius)
                {
                    founders.Add(human);
                }
            }

            if (founders.Count < minFounders)
            {
                return false;
            }

            int nearbyFood = CountNearbyResource(world, position, resourceScanRadius, true);
            int nearbyWood = CountNearbyResource(world, position, resourceScanRadius, false);

            return nearbyFood >= requiredNearbyFood && nearbyWood >= requiredNearbyWood;
        }

        public Settlement CreateSettlement(Vector2Int position, string name, IEnumerable<Human> founders)
        {
            Settlement settlement = new Settlement(nextSettlementId, name, position);
            nextSettlementId++;

            if (founders != null)
            {
                foreach (Human founder in founders)
                {
                    settlement.AddResident(founder.Id);
                }
            }

            settlements.Add(settlement);
            return settlement;
        }

        /// <summary>정착지를 없앤다 — 그 부족이 사람 유닛 없이 수치 부족이 될 때(부족 고르기). 없앴으면 true.</summary>
        public bool RemoveSettlement(int settlementId)
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].Id == settlementId)
                {
                    settlements.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public Settlement GetSettlement(int settlementId)
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].Id == settlementId)
                {
                    return settlements[i];
                }
            }

            return null;
        }

        private static int CountNearbyResource(WorldGenerator world, Vector2Int center, int radius, bool countFood)
        {
            int total = 0;
            double yearly = 0.0;
            RegionSimulation region = world.Region;

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    Vector2Int position = new Vector2Int(x, y);

                    if (!world.TryGetTileData(position, out TileData tile))
                    {
                        continue;
                    }

                    if (!countFood)
                    {
                        total += tile.WoodAmount;
                    }
                    else if (region != null)
                    {
                        // 지역 코어가 있으면 지금 달린 열매(계절마다 달라짐)가 아니라 그 땅이 평소 한 해에 내는 양으로 본다
                        for (int season = 0; season < RegionClimate.SeasonCount; season++)
                        {
                            yearly += region.Vegetation.PlantFoodNormal(y * world.Width + x, season);
                        }
                    }
                    else
                    {
                        total += tile.FoodAmount;
                    }
                }
            }

            return region != null && countFood ? (int)(yearly * region.Settings.ZoneFoodScale) : total;
        }

        private static int GetManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
