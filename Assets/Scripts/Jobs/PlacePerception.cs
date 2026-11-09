using System;
using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// 사람이 눈에 띄는 장소를 처음 보는 순간 (3계층 N10 "처음 들어간 장소"). 사람과 장소 한 쌍마다 한 번만 알린다.
    /// MonoBehaviour가 아니다 — JobAssignmentSystem이 갖고 같은 Tick에서 돌린다(씬 배선 없음).
    /// </summary>
    public class PlacePerception
    {
        private readonly HashSet<long> seen = new HashSet<long>();

        public void Tick(IReadOnlyList<Human> humans, IReadOnlyList<Landmark> landmarks, float radius, Action<Human, Landmark> onFirstSeen)
        {
            float radiusSq = radius * radius;

            for (int h = 0; h < humans.Count; h++)
            {
                Human human = humans[h];

                if (!human.IsAlive)
                {
                    continue;
                }

                for (int l = 0; l < landmarks.Count; l++)
                {
                    Landmark landmark = landmarks[l];

                    if ((landmark.Position - human.Position).sqrMagnitude <= radiusSq
                        && seen.Add(((long)human.Id << 32) | (uint)landmark.Id))
                    {
                        onFirstSeen?.Invoke(human, landmark);
                    }
                }
            }
        }
    }
}
