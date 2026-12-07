#nullable enable
using UnityEngine;

namespace ZombieGame.Characters
{
    /// <summary>
    /// Lifts a figure's drawing off the ground it is standing on, and sets it down again.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4. For the watchtower, and anything else drawn from the side rather than
    /// as a room seen from above: the survivor walks to the foot of it like anybody walking to
    /// work, and then the picture of them rises to the platform. The body never leaves the
    /// ground, so nothing has to be taught to climb, nothing can be left hanging half way up a
    /// ladder, and the walls keep stopping them exactly as they did before.
    /// Only the sprite child moves. Moving the actor itself would fight the physics that is
    /// steering it, and lifting the whole object would carry its collider up a tower where the
    /// ground is.
    /// An actor already sorts above every building (see <c>SortingBands</c>), so a lifted figure
    /// draws over the tower's rail without anything here touching sorting.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterPerch : MonoBehaviour
    {
        [Tooltip("The child that holds the sprite. Everything else stays where it is.")]
        [SerializeField]
        private Transform? _drawing;

        [Tooltip("How long the climb takes, in seconds. The same going down.")]
        [SerializeField]
        [Min(0.01f)]
        private float _climbSeconds = 0.5f;

        private Vector2 _wanted;
        private Vector2 _shown;
        private Vector3 _ground;
        private bool _known;

        /// <summary>
        /// Where the drawing is being lifted to, in world units. Zero is the ground.
        /// </summary>
        public Vector2 Wanted => _wanted;

        /// <summary>Where the drawing is right now, part way up or down.</summary>
        public Vector2 Shown => _shown;

        /// <summary>True once the drawing has reached the lift it was asked for.</summary>
        public bool IsUp => _wanted != Vector2.zero && (_shown - _wanted).sqrMagnitude < 0.0001f;

        /// <summary>
        /// Asks for the drawing to sit this far from the body. Zero sets it back on the ground.
        /// </summary>
        public void LiftTo(Vector2 offset) => _wanted = offset;

        /// <summary>Sets the drawing back down.</summary>
        public void Drop() => _wanted = Vector2.zero;

        private void Awake()
        {
            if (_drawing == null)
            {
                return;
            }

            // The drawing's own place on the actor, whatever that is — some figures hang their
            // sprite a little off the middle. The lift is added to it rather than replacing it.
            _ground = _drawing.localPosition;
            _known = true;
        }

        private void LateUpdate()
        {
            if (_drawing == null || !_known)
            {
                return;
            }

            if (_shown != _wanted)
            {
                // Moved at a fixed pace rather than eased towards the target, so that going up
                // and coming down take the same half second however far it is — an ease would
                // crawl the last tenth of a unit and leave them hanging below the rail.
                float step = Mathf.Max(_wanted.magnitude, _shown.magnitude)
                    / Mathf.Max(0.01f, _climbSeconds) * Time.deltaTime;

                _shown = Vector2.MoveTowards(_shown, _wanted, Mathf.Max(step, 0.001f));
            }

            // In LateUpdate so it lands after the gait has drawn the frame: a sprite swap that
            // reset the child's position would otherwise put them back on the ground for a frame
            // every time their foot changed.
            _drawing.localPosition = new Vector3(
                _ground.x + _shown.x, _ground.y + _shown.y, _ground.z);
        }
    }
}
