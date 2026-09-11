using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    public class JobManager : MonoBehaviour
    {
        private readonly List<Job> jobs = new List<Job>();
        private int nextJobId;

        public IReadOnlyList<Job> Jobs => jobs;

        public Job CreateJob(JobType type, Vector2Int targetTile, int workRequired = 3)
        {
            Job job = new Job(nextJobId, type, targetTile, workRequired);
            nextJobId++;
            jobs.Add(job);
            return job;
        }

        /// <summary>
        /// 주어진 작업 종류(type)로 한정해서 가장 가까운 미배정 Job을 찾아 예약한다.
        /// WorkPriorityManager가 정한 우선순위 순서대로 이 메서드를 호출하는 쪽(JobAssignmentSystem)이
        /// 어떤 종류를 먼저 찾을지 결정하므로, 여기서는 타입 필터링 + 거리 비교만 한다.
        /// </summary>
        public bool TryReserveNearestJobOfType(Vector2Int fromPosition, int humanId, JobType type, out Job reservedJob)
        {
            reservedJob = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < jobs.Count; i++)
            {
                Job job = jobs[i];

                if (job.Type != type || !job.IsAvailable)
                {
                    continue;
                }

                int distance = GetManhattanDistance(fromPosition, job.TargetTile);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    reservedJob = job;
                }
            }

            if (reservedJob == null)
            {
                return false;
            }

            return reservedJob.TryReserve(humanId);
        }

        public Job GetJob(int jobId)
        {
            for (int i = 0; i < jobs.Count; i++)
            {
                if (jobs[i].Id == jobId)
                {
                    return jobs[i];
                }
            }

            return null;
        }

        public void RemoveFinishedJobs()
        {
            jobs.RemoveAll(job => job.Status == JobStatus.Complete || job.Status == JobStatus.Cancelled);
        }

        private static int GetManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
