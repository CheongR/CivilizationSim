using System.Collections.Generic;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Actors
{
    public class HumanManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingHealth = 100;
        [SerializeField, Range(0, 100)] private int startingHunger = 20;

        private readonly List<Human> humans = new List<Human>();
        private int nextHumanId;

        public IReadOnlyList<Human> Humans => humans;
        public int TotalPopulation => CountAliveHumans();

        public Human CreateHuman(Vector2Int position)
        {
            Human human = new Human(nextHumanId, position)
            {
                Health = startingHealth,
                Hunger = startingHunger
            };

            nextHumanId++;
            humans.Add(human);
            return human;
        }

        public List<Human> SpawnRandomHumans(WorldGenerator world, int count, int seed)
        {
            List<Human> spawnedHumans = new List<Human>();

            if (world == null || !world.HasGeneratedWorld || count <= 0)
            {
                return spawnedHumans;
            }

            System.Random random = new System.Random(seed);
            int attemptsRemaining = Mathf.Max(100, count * 50);

            while (spawnedHumans.Count < count && attemptsRemaining > 0)
            {
                attemptsRemaining--;

                Vector2Int position = new Vector2Int(random.Next(0, world.Width), random.Next(0, world.Height));

                if (!world.IsWalkable(position))
                {
                    continue;
                }

                spawnedHumans.Add(CreateHuman(position));
            }

            return spawnedHumans;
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
