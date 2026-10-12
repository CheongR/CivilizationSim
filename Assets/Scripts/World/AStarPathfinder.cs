using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 필수 3 "경로 탐색"의 두 번째 단계(CLAUDE.md 7번 "경로 탐색 도입 순서") — 물/산 같은
    /// 통행 불가 타일(`TileData.IsWalkable`)을 피해서 걷는 4방향 A*. 대각선은 쓰지 않는다
    /// (코너 커팅 같은 추가 규칙이 필요 없어 단순하다 — "가장 단순한 방법" 우선 원칙).
    ///
    /// Open list를 정렬된 자료구조(우선순위 큐) 대신 평범한 List로 선형 탐색한다 — 맵이
    /// 200x200이라도 실제 경로 하나의 탐색 범위는 보통 수십~수백 타일 수준이라 이 정도로도
    /// 충분하고, 더 복잡한 자료구조는 지금 필요 없다(7번 "지나치게 복잡한 패턴 지양").
    /// 느려지면 그때 이진 힙으로 바꾼다.
    /// </summary>
    public static class AStarPathfinder
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        /// <summary>
        /// start에서 goal까지 가는 경로(타일 좌표 목록, start는 제외하고 goal은 포함)를 찾는다.
        /// 못 찾으면(막혀 있거나 maxNodes를 넘기면) false.
        /// </summary>
        public static bool TryFindPath(WorldGenerator world, Vector2Int start, Vector2Int goal, out List<Vector2Int> path, int maxNodes = 4000)
        {
            path = null;

            if (world == null || !world.HasGeneratedWorld || !world.IsWalkable(goal))
            {
                return false;
            }

            if (start == goal)
            {
                path = new List<Vector2Int>();
                return true;
            }

            List<Vector2Int> open = new List<Vector2Int> { start };
            HashSet<Vector2Int> openSet = new HashSet<Vector2Int> { start };
            HashSet<Vector2Int> closed = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            Dictionary<Vector2Int, int> gScore = new Dictionary<Vector2Int, int> { [start] = 0 };
            int visited = 0;

            while (open.Count > 0)
            {
                if (++visited > maxNodes)
                {
                    return false; // 너무 오래 걸리면 포기 — 길이 없다고 취급(막다른 맵 등 안전장치)
                }

                Vector2Int current = PopLowestF(open, gScore, goal);
                openSet.Remove(current);

                if (current == goal)
                {
                    path = ReconstructPath(cameFrom, current);
                    return true;
                }

                closed.Add(current);

                for (int i = 0; i < Directions.Length; i++)
                {
                    Vector2Int neighbor = current + Directions[i];

                    if (closed.Contains(neighbor) || !world.IsWalkable(neighbor))
                    {
                        continue;
                    }

                    int tentativeG = gScore[current] + 1;

                    if (gScore.TryGetValue(neighbor, out int existingG) && tentativeG >= existingG)
                    {
                        continue;
                    }

                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;

                    if (openSet.Add(neighbor))
                    {
                        open.Add(neighbor);
                    }
                }
            }

            return false;
        }

        private static Vector2Int PopLowestF(List<Vector2Int> open, Dictionary<Vector2Int, int> gScore, Vector2Int goal)
        {
            int bestIndex = 0;
            int bestF = int.MaxValue;

            for (int i = 0; i < open.Count; i++)
            {
                int f = gScore[open[i]] + Heuristic(open[i], goal);

                if (f < bestF)
                {
                    bestF = f;
                    bestIndex = i;
                }
            }

            Vector2Int result = open[bestIndex];
            open.RemoveAt(bestIndex);
            return result;
        }

        private static int Heuristic(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private static List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
        {
            List<Vector2Int> reversed = new List<Vector2Int> { current };

            while (cameFrom.TryGetValue(current, out Vector2Int previous))
            {
                current = previous;
                reversed.Add(current);
            }

            reversed.Reverse();

            if (reversed.Count > 0)
            {
                reversed.RemoveAt(0); // start 제거 — 호출부는 "다음부터 밟을 타일들"만 필요
            }

            return reversed;
        }
    }
}
