#nullable enable
using UnityEngine;
using ZombieGame.Core.Rendering;

namespace ZombieGame.Missions
{
    /// <summary>
    /// One end of a staircase: walk onto it and you are on the next floor.
    /// </summary>
    /// <remarks>
    /// A distance check rather than a trigger collider, for the reason <see cref="ExtractionPoint"/>
    /// is one: the squad is a transform, and "is anyone standing here" needs no collider on the
    /// right layer. The squad is put down on a free cell <i>beside</i> the other end, outside this
    /// radius, so arriving never triggers the staircase it arrived by; going back is a step onto
    /// it on purpose.
    /// Only the squad uses stairs. Zombies stay on the floor they were placed on: the floors lie
    /// far enough apart that nothing on one can see or hear another.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StairPoint : MonoBehaviour
    {
        [Tooltip("Who takes the stairs. Usually the MC.")]
        [SerializeField]
        private Transform? _squad;

        [Tooltip("Where the squad is put down: the free cell beside the other end.")]
        [SerializeField]
        private Vector2 _landing;

        [Tooltip("The camera, so it can be held inside the floor the squad arrives on.")]
        [SerializeField]
        private CameraFollow? _camera;

        [Tooltip("The ground of the floor the stairs lead to, in world units.")]
        [SerializeField]
        private Rect _arrivalGround;

        [Tooltip("How close the squad has to be to the middle of the cell. Under one cell, so the landing is outside it.")]
        [SerializeField]
        [Min(0.1f)]
        private float _radius = 0.55f;

        private Rigidbody2D? _body;
        private RigidbodyInterpolation2D _interpolation;
        private int _restoreAfterFrames;

        /// <summary>Where the squad comes out.</summary>
        public Vector2 Landing => _landing;

        /// <summary>Tells the stairs who to carry, for scenes wired at runtime.</summary>
        public void Watch(Transform squad) => _squad = squad;

        private void Update()
        {
            if (_restoreAfterFrames > 0 && --_restoreAfterFrames == 0 && _body != null)
            {
                // Interpolation was off for the jump; on again, or the player's movement loses its smoothing.
                _body.interpolation = _interpolation;
            }

            if (_squad == null)
            {
                return;
            }

            Vector2 gap = (Vector2)_squad.position - (Vector2)transform.position;
            if (gap.sqrMagnitude > _radius * _radius)
            {
                return;
            }

            Carry(_squad);
        }

        private void Carry(Transform squad)
        {
            var landing3 = new Vector3(_landing.x, _landing.y, squad.position.z);

            // An interpolated body that is moved would be drawn sliding across the world for a
            // frame, a hundred and sixty units of it. Switched off for the jump and back on after.
            _body = squad.GetComponent<Rigidbody2D>();
            if (_body != null)
            {
                if (_restoreAfterFrames == 0)
                {
                    _interpolation = _body.interpolation;
                }

                _body.interpolation = RigidbodyInterpolation2D.None;
                _body.position = _landing;
                _body.linearVelocity = Vector2.zero;
                _restoreAfterFrames = 3;
            }

            squad.position = landing3;
            Physics2D.SyncTransforms();

            if (_camera != null)
            {
                _camera.KeepInside(_arrivalGround);
                _camera.SnapToTarget();
            }
        }

#if UNITY_EDITOR
        /// <summary>Draws the staircase and where it leads, so it can be checked by eye.</summary>
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.8f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, _radius);
            Gizmos.DrawLine(transform.position, new Vector3(_landing.x, _landing.y, 0f));
        }
#endif
    }
}
