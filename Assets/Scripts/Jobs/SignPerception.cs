using System;
using System.Collections.Generic;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>사람이 짐승에게서 본 신호의 종류 (Docs/Design/SignPerception.md 4장).</summary>
    public enum SignCue
    {
        None,
        /// <summary>도주 거리 안에 들어와도 달아나지 않는다.</summary>
        Approach,
        /// <summary>걷는 사람 곁에 붙어 함께 움직인다.</summary>
        Trail,
    }

    /// <summary>
    /// 사람이 길잡이 짐승을 "보통 짐승과 다르다"고 알아채는 규칙 (Docs/Design/SignPerception.md).
    /// 사람은 짐승에 플레이어가 빙의했는지(Animal.IsPossessed)를 읽지 않는다 — 위치·달아나는 중인지처럼 눈에 보이는 것만 쓴다.
    /// 사람마다 짐승별 이상함 값을 두고, 작업 Tick마다 신호가 보이면 올리고 안 보이면 줄인다.
    /// MonoBehaviour가 아니다 — JobAssignmentSystem이 갖고 같은 Tick에서 돌린다(씬 배선 없음).
    /// </summary>
    public class SignPerception
    {
        // 사람 id → (짐승 id → 이상함 값)
        private readonly Dictionary<int, Dictionary<int, float>> suspicion = new Dictionary<int, Dictionary<int, float>>();
        // 사람 id → (짐승 id → 마지막으로 본 신호)
        private readonly Dictionary<int, Dictionary<int, SignCue>> lastCue = new Dictionary<int, Dictionary<int, SignCue>>();
        // 이미 알아챈 (사람, 짐승) — 값이 임계값 언저리를 오르내릴 때 알아챔이 거듭 울리지 않게. 의심 임계값 아래로 떨어지면 지운다
        private readonly HashSet<long> noticed = new HashSet<long>();
        // 따라붙음 판정용 위치 기록(고리 버퍼). 크기 = 구간 + 1
        private readonly Dictionary<int, Trail> humanTrails = new Dictionary<int, Trail>();
        private readonly Dictionary<int, Trail> animalTrails = new Dictionary<int, Trail>();
        private int tickIndex;

        private class Trail
        {
            public Vector2[] Positions;
            public int FirstTick;
            public int LastFleeTick = int.MinValue / 2;
        }

        /// <summary>
        /// 한 Tick을 돌린다. getSpecies: 짐승의 종 / multiplier: 그 사람이 그 종의 신호를 쌓는 배율 /
        /// onNoticed: 이상함 값이 알아챔 임계값을 넘어선 순간(사람, 짐승, 그때 본 신호). 의심 임계값 아래로 내려가기 전에는 다시 부르지 않는다.
        /// </summary>
        public void Tick(IReadOnlyList<Human> humans, IReadOnlyList<Animal> animals, BehaviorConfig config,
            Func<Animal, AnimalSpecies> getSpecies, Func<Human, AnimalSpecies, float> multiplier,
            Action<Human, Animal, SignCue> onNoticed)
        {
            tickIndex++;
            int window = config.SignTrailWindowTicks;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive)
                {
                    Record(humanTrails, humans[i].Id, humans[i].Position, window);
                }
            }

            for (int i = 0; i < animals.Count; i++)
            {
                AnimalSpecies species = animals[i].IsAlive ? getSpecies(animals[i]) : null;

                if (species != null && species.LeadsPeople)
                {
                    Trail trail = Record(animalTrails, animals[i].Id, animals[i].Position, window);

                    if (animals[i].IsFleeing)
                    {
                        trail.LastFleeTick = tickIndex;
                    }
                }
            }

            for (int h = 0; h < humans.Count; h++)
            {
                Human human = humans[h];

                if (!human.IsAlive)
                {
                    suspicion.Remove(human.Id);
                    lastCue.Remove(human.Id);
                    continue;
                }

                for (int a = 0; a < animals.Count; a++)
                {
                    Animal animal = animals[a];
                    AnimalSpecies species = getSpecies(animal);

                    if (species == null || !species.LeadsPeople)
                    {
                        continue;
                    }

                    SignCue cue = animal.IsAlive ? Observe(human, animal, species, config) : SignCue.None;
                    float gain = cue == SignCue.Approach ? config.SignApproachScore
                        : cue == SignCue.Trail ? config.SignTrailScore
                        : 0f;
                    UpdateValue(human, animal, cue, gain * multiplier(human, species), config, onNoticed);
                }
            }
        }

        /// <summary>이 사람이 이 짐승에 대해 가진 이상함 값. 없으면 0.</summary>
        public float Get(int humanId, int animalId)
        {
            return suspicion.TryGetValue(humanId, out Dictionary<int, float> byAnimal)
                && byAnimal.TryGetValue(animalId, out float value) ? value : 0f;
        }

        /// <summary>이 사람이 가장 이상하게 보는 짐승과 그 값. 아무것도 없으면 false.</summary>
        public bool TryGetStrongest(int humanId, out int animalId, out float value)
        {
            animalId = -1;
            value = 0f;

            if (!suspicion.TryGetValue(humanId, out Dictionary<int, float> byAnimal))
            {
                return false;
            }

            foreach (KeyValuePair<int, float> pair in byAnimal)
            {
                if (pair.Value > value)
                {
                    animalId = pair.Key;
                    value = pair.Value;
                }
            }

            return animalId >= 0;
        }

        public SignCue GetCue(int humanId, int animalId)
        {
            return lastCue.TryGetValue(humanId, out Dictionary<int, SignCue> byAnimal)
                && byAnimal.TryGetValue(animalId, out SignCue cue) ? cue : SignCue.None;
        }

        // ---------- 판정 ----------

        private SignCue Observe(Human human, Animal animal, AnimalSpecies species, BehaviorConfig config)
        {
            float distance = (animal.Position - (Vector2)human.Position).magnitude;

            if (distance > config.SignObserveRadius || animal.IsFleeing)
            {
                return SignCue.None; // 너무 멀거나, 달아나는 중 — 달아나는 건 보통 짐승의 행동이다
            }

            // 다가옴: 그 종의 도주 거리 안 — 보통 짐승의 도주 판정(AnimalManager.TryFlee)과 같은 거리. 여유를 두면 그 틈에 선 보통 새가 신호가 된다.
            if (species.FleeRadius > 0 && distance <= species.FleeRadius)
            {
                return SignCue.Approach;
            }

            return IsTrailing(human, animal, distance, config) ? SignCue.Trail : SignCue.None;
        }

        /// <summary>
        /// 따라붙음: 최근 구간 동안 사람이 SignTrailMinMove 넘게 걸었고, 짐승도 같은 쪽으로 그 절반 이상 움직였으며,
        /// 구간 처음과 지금 모두 SignTrailRadius 안에 있었다. 보통 새는 자기 배회 중심을 기준으로 움직여 사람을 따라오지 않는다.
        /// </summary>
        private bool IsTrailing(Human human, Animal animal, float distanceNow, BehaviorConfig config)
        {
            int window = config.SignTrailWindowTicks;

            // 구간 안에 달아난 적이 있으면 아니다 — 쫓는 사람 앞에서 같은 쪽으로 달아난 것은 "함께 움직임"이 아니다
            if (distanceNow > config.SignTrailRadius
                || (animalTrails.TryGetValue(animal.Id, out Trail animalTrail) && tickIndex - animalTrail.LastFleeTick <= window)
                || !TryGetPast(humanTrails, human.Id, window, out Vector2 humanPast)
                || !TryGetPast(animalTrails, animal.Id, window, out Vector2 animalPast))
            {
                return false;
            }

            Vector2 humanMove = (Vector2)human.Position - humanPast;
            float humanDistance = humanMove.magnitude;

            if (humanDistance < config.SignTrailMinMove)
            {
                return false; // 사람이 걷고 있지 않다 — 그 곁에 머무는 것만으로는 신호가 아니다
            }

            float along = Vector2.Dot(animal.Position - animalPast, humanMove / humanDistance);

            return along >= humanDistance * 0.5f && (animalPast - humanPast).magnitude <= config.SignTrailRadius;
        }

        private void UpdateValue(Human human, Animal animal, SignCue cue, float gain, BehaviorConfig config,
            Action<Human, Animal, SignCue> onNoticed)
        {
            if (!suspicion.TryGetValue(human.Id, out Dictionary<int, float> byAnimal))
            {
                if (gain <= 0f)
                {
                    return;
                }

                byAnimal = new Dictionary<int, float>();
                suspicion[human.Id] = byAnimal;
            }

            byAnimal.TryGetValue(animal.Id, out float before);

            if (before <= 0f && gain <= 0f)
            {
                return;
            }

            float after = gain > 0f
                ? Mathf.Min(config.SignNoticeThreshold, before + gain)
                : before - config.SignSuspicionDecay;

            long pair = ((long)human.Id << 32) | (uint)animal.Id;

            if (after < config.SignSuspectThreshold)
            {
                noticed.Remove(pair);
            }

            if (after <= 0f)
            {
                byAnimal.Remove(animal.Id);
                return;
            }

            byAnimal[animal.Id] = after;

            if (cue != SignCue.None)
            {
                if (!lastCue.TryGetValue(human.Id, out Dictionary<int, SignCue> cues))
                {
                    cues = new Dictionary<int, SignCue>();
                    lastCue[human.Id] = cues;
                }

                cues[animal.Id] = cue;
            }

            if (after >= config.SignNoticeThreshold && noticed.Add(pair))
            {
                onNoticed?.Invoke(human, animal, cue);
            }
        }

        // ---------- 위치 기록 ----------

        private Trail Record(Dictionary<int, Trail> trails, int id, Vector2 position, int window)
        {
            int size = window + 1;

            if (!trails.TryGetValue(id, out Trail trail) || trail.Positions.Length != size)
            {
                trail = new Trail { Positions = new Vector2[size], FirstTick = tickIndex };
                trails[id] = trail;
            }

            trail.Positions[tickIndex % size] = position;
            return trail;
        }

        private bool TryGetPast(Dictionary<int, Trail> trails, int id, int ticksAgo, out Vector2 position)
        {
            position = default;

            if (!trails.TryGetValue(id, out Trail trail) || tickIndex - ticksAgo < trail.FirstTick)
            {
                return false;
            }

            position = trail.Positions[(tickIndex - ticksAgo) % trail.Positions.Length];
            return true;
        }
    }
}
