#nullable enable
using UnityEngine;
using ZombieGame.Core.Clock;

namespace ZombieGame.Core.Rendering
{
    /// <summary>
    /// Keeps the camera on whatever it has been told to watch.
    /// </summary>
    /// <remarks>
    /// Runs in <c>LateUpdate</c>, after everything has moved for this frame: following in
    /// <c>Update</c> would chase last frame's position and show up as a camera that judders one
    /// frame behind the player.
    /// Snapping to the pixel grid is deliberately not done here — the Pixel Perfect Camera
    /// component does it for the whole view, and a second snap on top would fight it.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CameraFollow : MonoBehaviour
    {
        [Tooltip("What to keep in view. Usually the main character.")]
        [SerializeField]
        private Transform? _target;

        [Tooltip("How fast the camera closes the gap, per second. 0 pins it in place.")]
        [SerializeField]
        [Min(0f)]
        private float _sharpness = 8f;

        [Tooltip("How far the target may drift from the centre before the camera follows.")]
        [SerializeField]
        [Min(0f)]
        private float _deadzoneRadius = 0.5f;

        [Tooltip("Keep the view inside the ground below. Off lets the camera go anywhere.")]
        [SerializeField]
        private bool _bounded;

        [Tooltip("The ground the view has to stay inside, in world units.")]
        [SerializeField]
        private Rect _ground;

        private GameClock? _clock;
        private Camera? _camera;

        /// <summary>The ground the view is held inside. Empty while the camera is unbounded.</summary>
        public Rect Ground => _bounded ? _ground : Rect.zero;

        /// <summary>Gives the camera a ground to stay inside, or takes the limit away.</summary>
        public void KeepInside(Rect ground, bool bounded = true)
        {
            _ground = ground;
            _bounded = bounded;
        }

        private void Awake() => _camera = GetComponent<Camera>();

        /// <summary>What the camera is watching. Null parks it where it stands.</summary>
        public Transform? Target
        {
            get => _target;
            set => _target = value;
        }

        // Start rather than Awake, so the bootstrap has had its own Awake to register the clock.
        private void Start() => GameServices.TryGet(out _clock);

        private void LateUpdate()
        {
            // Unity's own operator rather than `is null`, which does not see a destroyed object:
            // a target that has been torn down — a scene changing underneath the camera, a
            // pooled body returned — leaves a live wrapper around nothing, and asking it for a
            // position throws every single frame from then on.
            if (_target == null)
            {
                return;
            }

            // A paused game should hold still. The pause lives in the clock, never in
            // Time.timeScale, so the camera has to ask rather than rely on deltaTime going to zero.
            if (_clock is { IsPaused: true })
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 next = CameraFollowMath.Advance(
                new Vector2(position.x, position.y),
                new Vector2(_target.position.x, _target.position.y),
                new CameraFollowSettings(_sharpness, _deadzoneRadius),
                Time.deltaTime);

            next = Held(next);

            // The z stays put: in a 2D scene it is the camera's distance from the world, not
            // something the follow has any business changing.
            transform.position = new Vector3(next.x, next.y, position.z);
        }

        /// <summary>
        /// Puts a wanted position back inside the ground, if there is one.
        /// </summary>
        /// <remarks>
        /// The half-view is read from the camera every time rather than cached: the Pixel
        /// Perfect Camera rewrites the orthographic size whenever the window changes, and a
        /// limit worked out from last resolution's view shows the void at this one's.
        /// </remarks>
        private Vector2 Held(Vector2 wanted)
        {
            if (!_bounded || _camera == null)
            {
                return wanted;
            }

            float half = _camera.orthographicSize;
            return CameraFollowMath.Inside(
                wanted, _ground, new Vector2(half * _camera.aspect, half));
        }

        /// <summary>Puts the camera on its target immediately, with no easing.</summary>
        /// <remarks>Used when a scene starts or the view jumps somewhere else entirely.</remarks>
        public void SnapToTarget()
        {
            if (_target == null)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            Vector3 position = transform.position;
            Vector2 on = Held(new Vector2(_target.position.x, _target.position.y));
            transform.position = new Vector3(on.x, on.y, position.z);
        }
    }
}
