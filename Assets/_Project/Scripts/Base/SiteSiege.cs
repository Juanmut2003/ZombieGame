#nullable enable
using System;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Events;

namespace ZombieGame.Base
{
    /// <summary>
    /// What the wave does to the walls: anything shoving at a structure chews through it.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4. The horde knows only that a step was refused and where — see
    /// <see cref="ZombieState.Blocked"/> — because a wall map has nothing to say about what the
    /// wall is made of. This is the other half: the plot is asked what stands on that cell, and
    /// if it is something with hit points it loses some.
    /// A fence the colony can hide behind for ever is not a defence, it is an ending. A fence
    /// that buys a night and costs materials in the morning is a decision, which is what
    /// walling a plot is supposed to be.
    /// One pass over the horde each physics step and nothing allocated in it: the whole point of
    /// the manager holding its zombies in an array is that this kind of question can be asked of
    /// three hundred of them without noticing.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class SiteSiege : MonoBehaviour
    {
        [Tooltip("The plot whose structures are being chewed.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("The horde. Its blocked bodies are the ones doing the chewing.")]
        [SerializeField]
        private ZombieDirector? _director;

        [Tooltip("Where the buildings in the scene live, for redrawing the one being chewed.")]
        [SerializeField]
        private Transform? _built;

        [Tooltip("Where the chewing rate comes from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        private WallSiege? _siege;
        private EventBus? _bus;

        /// <summary>How many structures the wave has been through since the last reckoning.</summary>
        public int Broken => _siege?.Broken ?? 0;

        private void Start()
        {
            if (_balance == null)
            {
                Debug.LogWarning("[Siege] no BalanceConfig; using the defaults.");
                _balance = BalanceConfig.CreateDefault();
            }

            GameServices.TryGet(out _bus);
        }

        /// <summary>Starts the count of broken structures again. For the morning.</summary>
        public void Reckoned() => _siege?.Reckoned();

        private void FixedUpdate()
        {
            if (_siteView == null || _director == null)
            {
                return;
            }

            ReadOnlySpan<ZombieState> horde = _director.Manager.States;
            if (horde.Length == 0)
            {
                return;
            }

            BuildSite site = _siteView.Site;
            _siege ??= new WallSiege(site);

            float bite = _balance!.WallChewPerSecond * Time.fixedDeltaTime;
            if (bite <= 0f)
            {
                return;
            }

            for (int i = 0; i < horde.Length; i++)
            {
                if (!horde[i].Blocked)
                {
                    continue;
                }

                Vector2Int cell = site.CellAt(horde[i].BlockedAt);
                int id = site.OccupantAt(cell.x, cell.y);
                if (id == 0)
                {
                    // The plot's own edge, or a cell blocked as bad ground. Nothing there to eat.
                    continue;
                }

                ChewResult what = _siege.Chew(id, bite);
                if (what == ChewResult.Nothing)
                {
                    continue;
                }

                // Only when whole hit points landed, which for one zombie is a few times a
                // second rather than every step.
                Redraw(site, id);

                if (what == ChewResult.Broken)
                {
                    Fell(site, id);
                }
            }
        }

        /// <summary>Shows what has been taken out of one structure.</summary>
        private void Redraw(BuildSite site, int id)
        {
            PlacedBuilding? standing = site.Find(id);
            BuildingView? view = BuildingViews.Find(_built, id);
            if (standing is null || view == null)
            {
                return;
            }

            view.Show(standing.Value, site);
        }

        /// <summary>Says out loud that the wave is through something.</summary>
        private void Fell(BuildSite site, int id)
        {
            PlacedBuilding? gone = site.Find(id);
            string what = gone?.Definition == null
                ? "A WALL"
                : gone.Value.Definition!.DisplayName.ToUpperInvariant();

            if (_bus is null)
            {
                // The bus is looked up late on purpose: a plot built as the scene comes up can
                // easily get here before whoever registers it has had its Awake.
                GameServices.TryGet(out _bus);
            }

            _bus?.Publish(new StructureBrokenEvent(id, what, atNight: true));
        }
    }
}
