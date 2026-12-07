#nullable enable
using UnityEngine;

namespace ZombieGame.AI
{
    /// <summary>
    /// What the companion wants to do this frame, worked out from positions alone.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. A plain class with no <c>MonoBehaviour</c> in sight, because the awkward
    /// parts of a follower are all geometry — how close is too close, when is the MC in the line
    /// of fire, when is keeping up more important than shooting — and none of them need a scene
    /// to be settled. The component beside this does nothing but read the world into
    /// <see cref="Situation"/> and write the answer onto the input reader.
    /// Deliberately not a behaviour tree yet. §9 wants <c>order → threat → self-preservation →
    /// idle follow</c>, and that is the right shape once there are orders to sit at the top of
    /// it; with no orders, a tree of three fixed branches is a switch statement with ceremony.
    /// The order of the branches here is that order, so the tree can grow from it.
    /// </remarks>
    public static class CompanionPlan
    {
        /// <summary>How the companion behaves, in world units and seconds.</summary>
        public readonly struct Settings
        {
            public Settings(
                float followDistance,
                float crowdDistance,
                float sprintDistance,
                float engageRange,
                float backOffRange,
                float lineOfFireDegrees)
            {
                FollowDistance = followDistance;
                CrowdDistance = crowdDistance;
                SprintDistance = sprintDistance;
                EngageRange = engageRange;
                BackOffRange = backOffRange;
                LineOfFireDegrees = lineOfFireDegrees;
            }

            /// <summary>Past this far from the MC, catching up is the only job.</summary>
            public float FollowDistance { get; }

            /// <summary>Closer than this to the MC, step away: two bodies in a doorway is one too many.</summary>
            public float CrowdDistance { get; }

            /// <summary>Past this far, run rather than walk.</summary>
            public float SprintDistance { get; }

            /// <summary>The furthest they will shoot at something.</summary>
            public float EngageRange { get; }

            /// <summary>Closer than this, give ground while shooting rather than stand and be bitten.</summary>
            public float BackOffRange { get; }

            /// <summary>
            /// How wide the cone behind the MC counts as the line of fire, in degrees either side.
            /// </summary>
            public float LineOfFireDegrees { get; }
        }

        /// <summary>Everything the plan is allowed to know.</summary>
        public readonly struct Situation
        {
            public Situation(
                Vector2 self,
                Vector2 leader,
                Vector2 threat,
                bool hasThreat,
                bool canShoot)
            {
                Self = self;
                Leader = leader;
                Threat = threat;
                HasThreat = hasThreat;
                CanShoot = canShoot;
            }

            /// <summary>Where the companion is standing.</summary>
            public Vector2 Self { get; }

            /// <summary>Where the MC is standing.</summary>
            public Vector2 Leader { get; }

            /// <summary>The nearest thing worth shooting. Meaningless unless <see cref="HasThreat"/>.</summary>
            public Vector2 Threat { get; }

            /// <summary>Whether anything is close enough to be worth a thought.</summary>
            public bool HasThreat { get; }

            /// <summary>Whether there is a round in the gun. A companion with none keeps its distance.</summary>
            public bool CanShoot { get; }
        }

        /// <summary>What to write onto the input reader.</summary>
        public readonly struct Intent
        {
            public Intent(Vector2 move, bool sprint, bool shoot, Vector2 face)
            {
                Move = move;
                Sprint = sprint;
                Shoot = shoot;
                Face = face;
            }

            /// <summary>Which way to walk, already normalised, or zero to stand still.</summary>
            public Vector2 Move { get; }

            /// <summary>Whether to run. Loud, so only for catching up.</summary>
            public bool Sprint { get; }

            /// <summary>Whether to pull the trigger this frame.</summary>
            public bool Shoot { get; }

            /// <summary>Which way to point, whether or not they are shooting.</summary>
            public Vector2 Face { get; }
        }

        /// <summary>Sensible numbers for a test that does not care about them.</summary>
        public static Settings Default => new(
            followDistance: 3.2f,
            crowdDistance: 1.1f,
            sprintDistance: 7f,
            engageRange: 6.5f,
            backOffRange: 1.8f,
            lineOfFireDegrees: 22f);

        /// <summary>
        /// Works out this frame's move, in the order §9 lays down.
        /// </summary>
        /// <remarks>
        /// Catching up comes before shooting on purpose. A follower that stops to fight the
        /// moment anything appears is a follower the player loses in the second room, and the
        /// whole value of a second body is that it is near enough to matter.
        /// </remarks>
        public static Intent Decide(Situation now, Settings how)
        {
            Vector2 toLeader = now.Leader - now.Self;
            float leaderGap = toLeader.magnitude;

            Vector2 toThreat = now.Threat - now.Self;
            float threatGap = toThreat.magnitude;

            bool threatInReach = now.HasThreat && threatGap <= how.EngageRange;
            Vector2 face = threatInReach && threatGap > 0.001f
                ? toThreat / threatGap
                : Safe(toLeader, leaderGap);

            // 1. Keep up. Nothing else matters from out here, and a companion that is somewhere
            //    else in the building is not a companion.
            if (leaderGap > how.FollowDistance)
            {
                return new Intent(
                    Safe(toLeader, leaderGap),
                    leaderGap > how.SprintDistance,
                    shoot: false,
                    face);
            }

            bool clearShot = threatInReach && now.CanShoot
                && !LeaderIsInTheWay(now, toThreat, threatGap, how);

            // 2. Threat response: give ground when it is already on top of them, so a companion
            //    is not a free meal standing still, but keep shooting while backing off.
            if (threatInReach && threatGap < how.BackOffRange)
            {
                Vector2 away = threatGap > 0.001f ? -toThreat / threatGap : Vector2.zero;
                return new Intent(away, sprint: false, clearShot, face);
            }

            // 3. Self-preservation: out of the MC's line, and out of the doorway they are both
            //    trying to walk through. Stepping sideways rather than back keeps them in the
            //    fight instead of retreating out of it.
            if (threatInReach && now.CanShoot && !clearShot)
            {
                return new Intent(Sidestep(toThreat, toLeader), sprint: false, shoot: false, face);
            }

            if (leaderGap < how.CrowdDistance)
            {
                return new Intent(
                    Safe(-toLeader, leaderGap), sprint: false, clearShot, face);
            }

            // 4. Idle follow, which at this distance means standing and watching.
            return new Intent(Vector2.zero, sprint: false, clearShot, face);
        }

        /// <summary>
        /// Whether the MC is between the companion and what they would shoot at.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9 forbids shooting through the MC outright, so this is a hard gate rather
        /// than a penalty. Both the angle and the distance are checked: the MC standing in the
        /// same direction but twice as far away is not in the way of anything.
        /// </remarks>
        public static bool LeaderIsInTheWay(
            Situation now, Vector2 toThreat, float threatGap, Settings how)
        {
            Vector2 toLeader = now.Leader - now.Self;
            float leaderGap = toLeader.magnitude;

            if (leaderGap < 0.001f || threatGap < 0.001f || leaderGap > threatGap)
            {
                return false;
            }

            float cosine = Vector2.Dot(toLeader / leaderGap, toThreat / threatGap);
            return cosine >= Mathf.Cos(how.LineOfFireDegrees * Mathf.Deg2Rad);
        }

        /// <summary>
        /// Across the line of fire rather than along it: the short way out of somebody's way.
        /// </summary>
        /// <remarks>
        /// The side is chosen by which way the MC already is, so the companion goes round the
        /// near shoulder instead of crossing in front of them to reach the far one.
        /// </remarks>
        private static Vector2 Sidestep(Vector2 toThreat, Vector2 toLeader)
        {
            if (toThreat.sqrMagnitude < 0.000001f)
            {
                return Vector2.zero;
            }

            Vector2 across = new(-toThreat.y, toThreat.x);
            across.Normalize();
            return Vector2.Dot(across, toLeader) > 0f ? -across : across;
        }

        private static Vector2 Safe(Vector2 direction, float length) =>
            length < 0.001f ? Vector2.zero : direction / length;
    }
}
