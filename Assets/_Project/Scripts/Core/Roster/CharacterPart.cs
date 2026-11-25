#nullable enable
using System;
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// One layer of a figure — a pair of legs, a torso, a head — drawn in every view.
    /// </summary>
    /// <remarks>
    /// Every part is cut from the same grid of frames, so any head sits on any body over any
    /// legs. That is the whole point: a colony of twenty people does not need twenty drawings
    /// of a person, it needs a few heads and a few coats. The frame counts have to match across
    /// parts of every kind or a figure walking would come apart, which is why the parts are cut
    /// by a script and not assembled by hand.
    /// </remarks>
    [CreateAssetMenu(
        fileName = "CharacterPart",
        menuName = "ZombieGame/Character Part",
        order = 41)]
    public sealed class CharacterPart : ScriptableObject
    {
        [Tooltip("Which layer this is. Decides what it is drawn over.")]
        [SerializeField]
        private CharacterPartKind _kind = CharacterPartKind.Body;

        [Tooltip("What the creator calls it.")]
        [SerializeField]
        private string _displayName = "Part";

        [Tooltip("Facing the camera. The first frame is the one they stand in.")]
        [SerializeField]
        private Sprite[] _front = Array.Empty<Sprite>();

        [Tooltip("Walking away from the camera.")]
        [SerializeField]
        private Sprite[] _back = Array.Empty<Sprite>();

        [Tooltip("Walking left.")]
        [SerializeField]
        private Sprite[] _left = Array.Empty<Sprite>();

        [Tooltip("Walking right.")]
        [SerializeField]
        private Sprite[] _right = Array.Empty<Sprite>();

        /// <summary>Which layer this is.</summary>
        public CharacterPartKind Kind => _kind;

        /// <summary>What the creator calls it.</summary>
        public string DisplayName => _displayName;

        /// <summary>The name a saved character stores to find this part again.</summary>
        public string Id => name;

        /// <summary>Facing the camera.</summary>
        public Sprite[] Front => _front;

        /// <summary>Walking away from the camera.</summary>
        public Sprite[] Back => _back;

        /// <summary>Walking left.</summary>
        public Sprite[] Left => _left;

        /// <summary>Walking right.</summary>
        public Sprite[] Right => _right;

        /// <summary>True when there is enough here to put the layer on screen.</summary>
        public bool CanBeDrawn => _front.Length > 0;

        /// <summary>The drawings for a view, falling back to the front when it has none.</summary>
        public Sprite[] ViewFor(CharacterView view) =>
            CharacterViews.Pick(view, _front, _back, _left, _right);
    }
}
