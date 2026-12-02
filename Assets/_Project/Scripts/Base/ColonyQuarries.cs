#nullable enable
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;

namespace ZombieGame.Base
{
    /// <summary>
    /// Who is standing on the plot tonight, and what it costs the colony when one of them falls.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §6: a wave that breaches the walls kills or wounds residents. Before this the
    /// horde walked at the MC alone, so the colony watched the fighting from two metres away and
    /// could not be hurt by it — which made the night a chore with no outcome rather than the
    /// thing the whole base is built against.
    /// It sits on the colony's side of the fence on purpose. The horde is handed positions and
    /// numbers and hands damage back by number; nothing in <c>AI</c> learns what a colonist is,
    /// and nothing here learns how a zombie decides anything.
    /// The MC is in the list like everybody else but is not killed off here: a run ending with
    /// the player's death is the Exodus of §4.5 and a screen of its own.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ColonyQuarries : MonoBehaviour, IQuarrySource
    {
        /// <summary>The number the MC answers to. Negative, so no survivor can collide with it.</summary>
        private const int TheMc = -1;

        [Tooltip("The colony that loses somebody when one of its people goes down.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("The player's own figure.")]
        [SerializeField]
        private Transform? _mc;

        [Tooltip("Every figure standing for one of the colony's people.")]
        [SerializeField]
        private SurvivorBody[] _bodies = System.Array.Empty<SurvivorBody>();

        [Tooltip("How wide a person is, for the sight and bite tests.")]
        [SerializeField]
        [Min(0.05f)]
        private float _personRadius = 0.25f;

        private readonly List<Standing> _standing = new();
        private CharacterVitals? _mcVitals;
        private EventBus? _bus;

        /// <summary>How many people the horde could go for right now.</summary>
        public int Count
        {
            get
            {
                int alive = _mcVitals is { IsAlive: true } ? 1 : 0;
                foreach (Standing person in _standing)
                {
                    if (person.Vitals.IsAlive)
                    {
                        alive++;
                    }
                }

                return alive;
            }
        }

        /// <summary>How many of the colony's people the night has taken so far.</summary>
        public int Lost { get; private set; }

        /// <summary>Raised the moment the MC goes down, once.</summary>
        public event System.Action? McWentDown;

        /// <summary>Brings the MC round, badly hurt. PROJECT.md §3.4.</summary>
        /// <returns>False when they were never down.</returns>
        public bool ReviveTheMc(float fraction) =>
            _mcVitals is not null && _mcVitals.Revive(fraction);

        private void Awake()
        {
            // Cached here rather than asked for each step: the bodies are put in the scene when
            // it is built and never replaced, and a GetComponent per person per frame is the
            // sort of thing that is free with three of them and not with thirty.
            if (_mc != null)
            {
                _mcVitals = _mc.GetComponent<CharacterVitals>();
                if (_mcVitals is null)
                {
                    Debug.LogWarning("[Night] the MC has no vitals; the horde cannot hurt them.");
                }
            }

            foreach (SurvivorBody body in _bodies)
            {
                if (body == null)
                {
                    continue;
                }

                var vitals = body.GetComponent<CharacterVitals>();
                if (vitals == null)
                {
                    Debug.LogWarning($"[Night] {body.name} has no vitals; they cannot be hurt.");
                    continue;
                }

                _standing.Add(new Standing(body, vitals));
            }
        }

        /// <summary>Everybody still on their feet.</summary>
        public void Collect(List<Quarry> into)
        {
            into.Clear();

            if (_mc != null && _mcVitals is { IsAlive: true })
            {
                into.Add(new Quarry(_mc.position, _personRadius, TheMc));
            }

            foreach (Standing person in _standing)
            {
                // The dead are left out rather than added and skipped later. A body still in the
                // list is one the horde keeps crowding round for the rest of the night instead
                // of walking on to whoever is still alive.
                if (!person.Vitals.IsAlive || !person.Body.gameObject.activeInHierarchy)
                {
                    continue;
                }

                into.Add(new Quarry(
                    person.Body.transform.position, _personRadius, person.Body.Answers));
            }
        }

        /// <summary>Passes a bite on, and settles what it means if it was the last one.</summary>
        public void Hurt(int ownerId, DamageInfo damage)
        {
            if (ownerId == TheMc)
            {
                if (_mcVitals is null || !_mcVitals.IsAlive)
                {
                    return;
                }

                _mcVitals.TakeDamage(damage);

                // PROJECT.md §3.4, Survival: the MC going down is not the end of the run. It
                // is the end of the night, and the colony pays for the half of it that was
                // never fought. Said once, by the only object that watches their health.
                if (!_mcVitals.IsAlive)
                {
                    McWentDown?.Invoke();
                }

                return;
            }

            foreach (Standing person in _standing)
            {
                if (person.Body.Answers != ownerId)
                {
                    continue;
                }

                if (!person.Vitals.IsAlive)
                {
                    return;
                }

                person.Vitals.TakeDamage(damage);
                if (!person.Vitals.IsAlive)
                {
                    Fallen(person);
                }

                return;
            }
        }

        /// <summary>
        /// Somebody is dead: out of the colony, off the plot, and said out loud.
        /// </summary>
        /// <remarks>
        /// In that order. Taking them out of the colony first means the job they held is free
        /// before anything reacts to the death, so a listener that goes looking for somebody to
        /// fill it does not find the dead still holding it.
        /// </remarks>
        private void Fallen(Standing person)
        {
            int id = person.Body.Answers;
            Colony? colony = _colony == null ? null : _colony.Colony;
            Survivor? lost = colony?.Lose(id);

            Lost++;
            person.Body.gameObject.SetActive(false);

            if (_bus is null)
            {
                GameServices.TryGet(out _bus);
            }

            _bus?.Publish(new SurvivorDiedEvent(
                id,
                lost is null ? person.Body.name : lost.Name,
                lost is null ? 0 : person.Body.Workplace,
                atNight: true));
        }

        /// <summary>One of the colony's people and the figure standing for them.</summary>
        private readonly struct Standing
        {
            public Standing(SurvivorBody body, CharacterVitals vitals)
            {
                Body = body;
                Vitals = vitals;
            }

            public SurvivorBody Body { get; }

            public CharacterVitals Vitals { get; }
        }
    }
}
