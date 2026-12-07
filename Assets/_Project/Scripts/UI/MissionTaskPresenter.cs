#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Missions;

namespace ZombieGame.UI
{
    /// <summary>
    /// Writes what a run is for onto the task card under the map.
    /// </summary>
    /// <remarks>
    /// The same card the base writes its orders on, so a player who learned to read the colony's
    /// list already knows where to look in a zone. The judgement is all in
    /// <see cref="MissionTasks"/>; this listens for the run's events and hands the lines over.
    /// It starts the card blank rather than guessing: a zone opened on its own, with no mission
    /// behind it, has nothing to ask for and should say nothing.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class MissionTaskPresenter : MonoBehaviour
    {
        /// <summary>What the heading says.</summary>
        public const string Heading = "SURVIVOR TASKS";

        [Tooltip("The card the objectives are written on.")]
        [SerializeField]
        private TaskCardView? _card;

        private EventBus? _bus;

        private void Start()
        {
            if (_card != null)
            {
                _card.Hide();
            }

            GameServices.TryGet(out _bus);
            if (_bus is null)
            {
                Debug.LogWarning("[HUD] no event bus; the task card will stay empty.");
                return;
            }

            _bus.Subscribe<MissionProgressEvent>(OnProgress);
            _bus.Subscribe<MissionEndedEvent>(OnEnded);
        }

        private void OnDestroy()
        {
            if (_bus is null)
            {
                return;
            }

            _bus.Unsubscribe<MissionProgressEvent>(OnProgress);
            _bus.Unsubscribe<MissionEndedEvent>(OnEnded);
        }

        /// <summary>Writes the card, for tests and for the first draw.</summary>
        public void Show(int carried, int wanted, MissionState state, float hold)
        {
            if (_card == null)
            {
                return;
            }

            _card.Reveal();
            _card.Show(Heading, MissionTasks.Describe(carried, wanted, state, hold));
        }

        /// <summary>
        /// Leaves the card showing how the run actually ended.
        /// </summary>
        /// <remarks>
        /// The debrief says the verdict; the card keeps the two lines, so a player reading "OUT,
        /// BUT SHORT" can see which of the two it was short on.
        /// </remarks>
        public void ShowResult(MissionEndedEvent ended)
        {
            MissionState state = ended.Outcome switch
            {
                MissionOutcome.Extracted => MissionState.Extracted,
                MissionOutcome.ExtractedShort => MissionState.Extracted,
                MissionOutcome.SquadLost => MissionState.Failed,
                _ => MissionState.Running,
            };

            Show(ended.Banked, ended.Wanted, state, 1f);
        }

        private void OnProgress(MissionProgressEvent progress) =>
            Show(
                progress.Carried,
                progress.Wanted,
                progress.State,
                progress.ExtractionFraction);

        private void OnEnded(MissionEndedEvent ended) => ShowResult(ended);
    }
}
