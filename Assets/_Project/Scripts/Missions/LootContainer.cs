#nullable enable
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Economy;
using ZombieGame.Waves;

namespace ZombieGame.Missions
{
    /// <summary>
    /// A shelf, a crate or a locker: something with supplies in it that takes a moment to go
    /// through.
    /// </summary>
    /// <remarks>
    /// The moment is the whole design. Loot that is picked up by walking over it would make a
    /// zone a race; loot that has to be stood next to, for seconds, with the noise it makes, is a
    /// decision about where the zombies are right now. That is the loop PROJECT.md §8 asks for.
    /// Searching is driven from outside — whoever is doing it advances the timer — so the same
    /// container works for the player, for a survivor sent to loot, and for a test.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LootContainer : MonoBehaviour
    {
        [Tooltip("What is inside, by store. The mission's loot table fills this in.")]
        [SerializeField]
        private ResourceAmount[] _contents =
        {
            new(ResourceKind.Materials, 2),
        };

        [Tooltip("And in rounds of ammunition.")]
        [SerializeField]
        [Min(0)]
        private int _ammo;

        [Tooltip("How long it takes to go through.")]
        [SerializeField]
        [Min(0.1f)]
        private float _searchSeconds = 1.5f;

        [Tooltip("How loud the rummaging is. Quiet, but not silent.")]
        [SerializeField]
        [Min(0f)]
        private float _noise = 0.8f;

        [Tooltip("What it looks like once it has been emptied.")]
        [SerializeField]
        private Sprite? _emptiedSprite;

        [Tooltip("The ring drawn round it while there is still something inside.")]
        [SerializeField]
        private SpriteRenderer? _marker;

        private SpriteRenderer? _renderer;
        private EventBus? _bus;
        private float _searched;

        /// <summary>True once there is nothing left in it.</summary>
        public bool IsEmpty { get; private set; }

        /// <summary>What is inside, by store.</summary>
        public IReadOnlyList<ResourceAmount> Contents => _contents;

        /// <summary>
        /// How many rounds are inside, which go to the gun rather than into the rucksack.
        /// </summary>
        public int Ammo => _ammo;

        /// <summary>What the display name of this container is, for the prompt.</summary>
        public string Label => IsEmpty ? "Empty" : "Search";

        /// <summary>How far through a search this is, 0 to 1.</summary>
        public float SearchFraction =>
            _searchSeconds <= 0f ? 1f : Mathf.Clamp01(_searched / _searchSeconds);

        /// <summary>
        /// Whether the ring saying "there is something in this one" is being drawn.
        /// </summary>
        /// <remarks>
        /// A container is now a cupboard, a shelf or a workbench rather than one unmistakable
        /// chest, which is what a looted building ought to look like — and which would leave the
        /// player trying every piece of furniture in a castle. So the ones with something in
        /// them are outlined, and emptying one takes its outline away: the room then reads as
        /// finished from the doorway, without a word of interface.
        /// </remarks>
        public bool IsMarked => _marker != null && _marker.enabled;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void Start() => GameServices.TryGet(out _bus);

        /// <summary>
        /// Spends a moment going through it, and empties it once the moment is up.
        /// </summary>
        /// <returns>True on the step it is emptied.</returns>
        public bool Advance(float deltaSeconds)
        {
            if (IsEmpty || deltaSeconds <= 0f)
            {
                return false;
            }

            _searched += deltaSeconds;
            if (_searched < _searchSeconds)
            {
                return false;
            }

            Empty();
            return true;
        }

        /// <summary>Forgets a half-finished search. Walking away costs the progress.</summary>
        public void Interrupt() => _searched = 0f;

        private void Empty()
        {
            IsEmpty = true;
            _searched = 0f;

            if (_emptiedSprite != null && _renderer is not null)
            {
                _renderer.sprite = _emptiedSprite;
            }

            if (_marker != null)
            {
                _marker.enabled = false;
            }

            _bus?.Publish(new LootTakenEvent(transform.position, _contents, _ammo));

            // Rummaging is heard. Not as far as a shot, but far enough that looting a shelf with
            // something standing on the other side of the wall is a decision.
            _bus?.Publish(new NoiseEvent(transform.position, _noise));
        }
    }
}
