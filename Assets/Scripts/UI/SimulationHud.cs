using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    public class SimulationHud : MonoBehaviour
    {
        [SerializeField] private SimulationManager simulationManager = null;
        [SerializeField] private Text summaryText = null;
        [SerializeField] private Text tribeText = null;
        [SerializeField] private Text eventLogText = null;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private readonly StringBuilder builder = new StringBuilder();
        private float refreshTimer;

        private void Awake()
        {
            if (simulationManager == null)
            {
                simulationManager = UnityEngine.Object.FindAnyObjectByType<SimulationManager>();
            }
        }

        private void Update()
        {
            refreshTimer -= Time.deltaTime;

            if (refreshTimer > 0f)
            {
                return;
            }

            refreshTimer = refreshInterval;
            Refresh();
        }

        private void Refresh()
        {
            if (simulationManager == null)
            {
                return;
            }

            RefreshSummary();
            RefreshTribes();
            RefreshEvents();
        }

        private void RefreshSummary()
        {
            if (summaryText == null)
            {
                return;
            }

            builder.Clear();
            builder.Append("Day: ").Append(simulationManager.CurrentDay).AppendLine();
            builder.Append("Population: ").Append(simulationManager.TotalPopulation).AppendLine();
            builder.Append("Tribes: ").Append(simulationManager.Tribes.Count).AppendLine();
            builder.Append("Federations: ").Append(simulationManager.Federations.Count);
            summaryText.text = builder.ToString();
        }

        private void RefreshTribes()
        {
            if (tribeText == null)
            {
                return;
            }

            builder.Clear();

            for (int i = 0; i < simulationManager.Tribes.Count; i++)
            {
                Tribe tribe = simulationManager.Tribes[i];
                builder.Append(tribe.Name)
                    .Append(" | Pop ")
                    .Append(tribe.Population)
                    .Append(" | Food ")
                    .Append(tribe.StoredFood)
                    .Append(" | Wood ")
                    .Append(tribe.StoredWood)
                    .Append(" | Sat ")
                    .Append(tribe.Satisfaction)
                    .Append(" | Ctrl ")
                    .Append(tribe.Control)
                    .AppendLine();
            }

            tribeText.text = builder.ToString();
        }

        private void RefreshEvents()
        {
            if (eventLogText == null)
            {
                return;
            }

            builder.Clear();

            for (int i = 0; i < simulationManager.Events.Count; i++)
            {
                SimulationEvent simulationEvent = simulationManager.Events[i];
                builder.Append("Day ")
                    .Append(simulationEvent.Day)
                    .Append(": ")
                    .Append(simulationEvent.Message)
                    .AppendLine();
            }

            eventLogText.text = builder.ToString();
        }
    }
}
