#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Base;
using ZombieGame.Core.Config;
using ZombieGame.Core.Tasks;

namespace ZombieGame.UI
{
    /// <summary>
    /// What the colony has been asked to do, and the button that takes the squad out.
    /// </summary>
    /// <remarks>
    /// The panel and the button belong together: three of the four things a new colony is asked
    /// for happen on the plot, and the fourth is the one that needs a way off it. Splitting them
    /// would leave the last line of the list pointing at a button somewhere else on the screen.
    /// All the judgement lives in <see cref="ColonyTasks"/>; this turns a list of them into text
    /// and keeps the button in step with whether the squad has already been out today.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ColonyTaskPresenter : MonoBehaviour
    {
        [Tooltip("The plot, for what is standing on it.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("The people, for who is working.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("The way out of the base.")]
        [SerializeField]
        private RaidLauncher? _raid;

        [Tooltip("What the squad came home with, if they were out.")]
        [SerializeField]
        private RaidReturn? _return;

        [Tooltip("Where the haul the objectives ask for comes from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        [Tooltip("The card the orders are written on.")]
        [SerializeField]
        private TaskCardView? _card;

        [Tooltip("The line under the card that says what the squad brought home.")]
        [SerializeField]
        private Text? _haul;

        [Tooltip("The button that sends the squad out.")]
        [SerializeField]
        private Button? _raidButton;

        [Tooltip("The label on that button.")]
        [SerializeField]
        private Text? _raidLabel;

        /// <summary>What the heading says once every order is ticked.</summary>
        public const string AllDoneHeading = "SURVIVOR TASKS   ALL DONE";

        /// <summary>What the heading says the rest of the time.</summary>
        public const string Heading = "SURVIVOR TASKS";

        /// <summary>What the card currently says. For tests.</summary>
        public string ListText => _card == null ? string.Empty : _card.Text;

        /// <summary>What the button currently says. For tests.</summary>
        public string RaidLabelText => _raidLabel == null ? string.Empty : _raidLabel.text;

        /// <summary>True while the button can be pressed.</summary>
        public bool RaidOffered => _raidButton != null && _raidButton.interactable;

        private void Start()
        {
            if (_raidButton != null)
            {
                _raidButton.onClick.AddListener(OnRaid);
            }
        }

        private void OnDestroy()
        {
            if (_raidButton != null)
            {
                _raidButton.onClick.RemoveListener(OnRaid);
            }
        }

        private void OnRaid()
        {
            if (_raid != null)
            {
                _raid.Go();
            }
        }

        private void Update()
        {
            if (_siteView == null)
            {
                return;
            }

            ShowList();
            ShowButton();
        }

        private void ShowList()
        {
            if (_card == null || _siteView == null)
            {
                return;
            }

            int wanted = _balance == null ? 0 : _balance.FirstRaidHaul;
            IReadOnlyList<TaskLine> tasks = ColonyTasks.Describe(
                _siteView.Site,
                _colony == null ? null : _colony.Colony,
                ColonyRuns.Current,
                wanted);

            _card.Show(TaskLines.AllDone(tasks) ? AllDoneHeading : Heading, tasks);

            if (_haul == null)
            {
                return;
            }

            // Under the card rather than on it: the card is the list of what to do, and what the
            // squad came home with is the answer to one of its lines rather than a line itself.
            _haul.text = _return != null && _return.CameHome ? _return.Line() : string.Empty;
        }

        private void ShowButton()
        {
            if (_raidButton == null)
            {
                return;
            }

            bool offered = _raid != null && _raid.CanGo;
            _raidButton.interactable = offered;

            if (_raidLabel != null)
            {
                _raidLabel.text = offered ? "HIT THE ROAD" : "BACK TOMORROW";
            }
        }
    }
}
