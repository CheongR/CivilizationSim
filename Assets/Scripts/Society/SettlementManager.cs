using System.Collections.Generic;
using CivilizationSim.Actors;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class SettlementManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int minFounders = 3;
        [SerializeField, Min(1)] private int foundingRadius = 4;
        [SerializeField, Min(1)] private int resourceScanRadius = 5;
        [SerializeField, Min(0)] private int requiredNearbyFood = 16;
        [SerializeField, Min(0)] private int requiredNearbyWood = 10;

        private readonly List<Settlement> settlements = new List<Settlement>();
        private int nextSettlementId;

        public IReadOnlyList<Settlement> Settlements => settlements;

        public bool CanFoundSettlement(Vector2Int position, IReadOnlyList<Human> humans, WorldGenerator world, out List<Human> founders)
        {
            founders = new List<Human>();

            if (world == null || humans == null || !world.TryGetTileData(position, out TileData tile))
            {
                return false;
            }

            if (!tile.IsWalkable || tile.HasOwner || tile.HasBuilding)
            {
                return false;
            }

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.HasTribe)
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

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    Vector2Int position = new Vector2Int(x, y);

                    if (!world.TryGetTileData(position, out TileData tile))
                    {
                        continue;
                    }

                    total += countFood ? tile.FoodAmount : tile.WoodAmount;
                }
            }

            return total;
        }

        private static int GetManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
