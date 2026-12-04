#nullable enable
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Base;

namespace ZombieGame.UI
{
    /// <summary>
    /// Who is at the base, what they are doing, and how the last day went.
    /// </summary>
    /// <remarks>
    /// A colony that works invisibly is a colony nobody can run. The list is the whole interface
    /// to the job system for now: it says who is picked, where each person is, and — the line
    /// that matters most — how many are standing about doing nothing.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ColonyPresenter : MonoBehaviour
    {
        [Tooltip("The colony being reported on.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("Who is picked to be given a job.")]
        [SerializeField]
        private JobAssigner? _assigner;

        [Tooltip("The plot, for naming the building somebody is working in.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("The list of people.")]
        [SerializeField]
        private Text? _roster;

        [Tooltip("The line about the last day.")]
        [SerializeField]
        private Text? _day;

        [Tooltip("The button that calls it a day.")]
        [SerializeField]
        private Button? _endDay;

        [Tooltip("The night. With one, ending the day starts it instead of turning the day over.")]
        [SerializeField]
        private NightWatch? _night;

        [Tooltip("Where the night writes, up where a mission writes its objective.")]
        [SerializeField]
        private Text? _nightLine;

        private readonly StringBuilder _text = new();

        /// <summary>What the roster currently says. For tests.</summary>
        public string RosterText => _roster == null ? string.Empty : _roster.text;

        /// <summary>What the day line currently says. For tests.</summary>
        public string DayText => _day == null ? string.Empty : _day.text;

        private void Start()
        {
            if (_endDay != null)
            {
                _endDay.onClick.AddListener(OnEndDay);
            }
        }

        private void OnDestroy()
        {
            if (_endDay != null)
            {
                _endDay.onClick.RemoveListener(OnEndDay);
            }
        }

        /// <summary>
        /// Calls it a day — which, where there is a night to get through, means starting it.
        /// </summary>
        /// <remarks>
        /// The button says the same thing either way, because from the player's side it is the
        /// same decision: this is as much as I am doing today. Who turns the day over is the
        /// night's business, once the last of them is down.
        /// </remarks>
        private void OnEndDay()
        {
            if (_night != null)
            {
                _night.EndDay();
                return;
            }

            if (_colony != null)
            {
                _colony.EndDay();
            }
        }

        private void Update()
        {
            Colony? colony = _colony == null ? null : _colony.Colony;
            if (colony is null)
            {
                return;
            }

            ShowRoster(colony);
            ShowDay(colony);
        }

        private void ShowRoster(Colony colony)
        {
            if (_roster == null)
            {
                return;
            }

            _text.Clear();
            _text.Append("COLONY  ").Append(colony.Count).Append(" / ").Append(colony.Capacity)
                .Append(" BEDS");

            if (colony.Homeless > 0)
            {
                _text.Append("   ").Append(colony.Homeless).Append(" SLEEPING ROUGH");
            }

            Survivor? picked = _assigner == null ? null : _assigner.Picked;
            foreach (Survivor survivor in colony.People)
            {
                _text.Append('\n');
                _text.Append(picked is not null && picked.Id == survivor.Id ? "> " : "  ");
                _text.Append(survivor.Name.ToUpperInvariant());
                _text.Append("  ").Append(JobOf(survivor));
            }

            _roster.text = _text.ToString();
        }

        private string JobOf(Survivor survivor)
        {
            if (survivor.IsIdle)
            {
                return "IDLE";
            }

            if (_siteView == null)
            {
                return "WORKING";
            }

            foreach (PlacedBuilding building in _siteView.Site.Buildings)
            {
                if (building.Id == survivor.Workplace && building.Definition != null)
                {
                    string name = building.Definition.DisplayName.ToUpperInvariant();
                    return building.Rung is { HasWork: true }
                        ? $"{name} {building.Level}"
                        : $"{name} {building.Level} (NO WORK YET)";
                }
            }

            return "WORKING";
        }

        private void ShowDay(Colony colony)
        {
            if (_day == null || _colony == null)
            {
                return;
            }

            // While they are on the plot there is one thing worth saying, and it is how many are
            // left. Yesterday's harvest can wait until morning.
            // It goes up where a mission writes its objective, not along the bottom: the bottom
            // of a night belongs to the health and stamina bars, and the day line ran straight
            // through the stamina label.
            if (_night != null && _night.IsNight)
            {
                _text.Clear();
                _text.Append("NIGHT ").Append(_night.Night);
                _text.Append("   ").Append(_night.Left).Append(" STILL STANDING");
                _text.Append("   HOLD THE PLOT");

                if (_nightLine != null)
                {
                    _nightLine.text = _text.ToString();
                }

                if (_endDay != null)
                {
                    _endDay.interactable = false;
                }

                return;
            }

            if (_nightLine != null && _nightLine.text.Length > 0)
            {
                _nightLine.text = string.Empty;
            }

            if (_endDay != null && !_endDay.interactable)
            {
                _endDay.interactable = true;
            }

            if (_colony.DaysLived == 0)
            {
                // Nothing has happened yet, so there is no day to report. PROJECT.md 4.2.5:
                // the row carries the day, not an explanation of Tab.
                _day.text = string.Empty;
                return;
            }

            DayReport report = _colony.LastReport;
            _text.Clear();

            // The plot was lost, which outranks everything else that happened. Said in what it
            // cost rather than as a verdict: a larder that is suddenly empty with no explanation
            // reads as a bug, and the player has to know going down was what did it.
            if (_night != null && _night.Overrun)
            {
                _text.Append("OVERRUN   ");
                if (_night.FoodLost > 0 || _night.MaterialsLost > 0)
                {
                    _text.Append("THEY TOOK ").Append(_night.FoodLost).Append(" FOOD AND ")
                        .Append(_night.MaterialsLost).Append(" SALVAGE   ");
                }
            }

            // Before the day's figures, because it is the only thing on this line that cannot
            // be worked out again tomorrow. A colony that loses somebody in the dark and is
            // told about it in a number of workers is a colony that has lost nobody.
            if (_night != null && _night.Taken.Count > 0)
            {
                _text.Append("THE NIGHT TOOK ");
                for (int i = 0; i < _night.Taken.Count; i++)
                {
                    if (i > 0)
                    {
                        _text.Append(i == _night.Taken.Count - 1 ? " AND " : ", ");
                    }

                    _text.Append(_night.Taken[i].ToUpperInvariant());
                }

                _text.Append("   ");
            }

            // What the ring cost, after who it cost. A hole in a fence is news the player has
            // to act on in the morning, because it is still a hole when the sun goes down.
            if (_night != null && _night.Wrecked.Count > 0)
            {
                _text.Append("THEY CHEWED THROUGH ");
                for (int i = 0; i < _night.Wrecked.Count; i++)
                {
                    if (i > 0)
                    {
                        _text.Append(i == _night.Wrecked.Count - 1 ? " AND " : ", ");
                    }

                    _text.Append(_night.Wrecked[i].ToUpperInvariant());
                }

                _text.Append("   ");
            }

            _text.Append("DAY ").Append(_colony.DaysLived);
            _text.Append("   ").Append(report.Worked).Append(" WORKED, ")
                .Append(report.Idle).Append(" IDLE");
            _text.Append("   POWER ").Append(report.Power.Met).Append('/')
                .Append(report.Power.Wanted);

            // The three ways a day can go wrong, said plainly. A colony that is quietly failing
            // is one the player cannot fix.
            if (report.Darkened > 0)
            {
                _text.Append("   ").Append(report.Darkened).Append(" DARK");
            }

            if (report.WentHungry > 0)
            {
                _text.Append("   ").Append(report.WentHungry).Append(" HUNGRY");
            }

            if (report.WentThirsty > 0)
            {
                _text.Append("   ").Append(report.WentThirsty).Append(" THIRSTY");
            }

            if (report.Fed && report.Darkened == 0)
            {
                _text.Append("   +").Append(report.FoodGrown).Append(" FOOD");
            }

            _day.text = _text.ToString();
        }
    }
}
