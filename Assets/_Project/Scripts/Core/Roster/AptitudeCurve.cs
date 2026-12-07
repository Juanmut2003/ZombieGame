#nullable enable
using System;
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// What one point of an attribute is worth, PROJECT.md §3.1.
    /// </summary>
    /// <remarks>
    /// These are the numbers that decide whether the twenty points a player spends at creation
    /// are a decision or a formality. Too small and two very different characters play the same;
    /// too large and one attribute is the only right answer. Tuning that is a designer's job, so
    /// it lives in an asset and not in C#.
    /// Everything here is a multiplier around one. A character of entirely ordinary attributes
    /// comes out at one across the board and plays exactly as the game is balanced, which is
    /// what lets every system apply this without being rebalanced around it.
    /// </remarks>
    [CreateAssetMenu(fileName = "AptitudeCurve", menuName = "ZombieGame/Aptitude Curve", order = 45)]
    public sealed class AptitudeCurve : ScriptableObject
    {
        /// <summary>One knack and what a point of its attribute moves it by.</summary>
        [Serializable]
        private struct Weight
        {
            [Tooltip("What this weight is for.")]
            public Knack Knack;

            [Tooltip("How much one point above the ordinary moves the multiplier.")]
            public float PerPoint;
        }

        [Tooltip("The attribute value counted as ordinary, which multiplies by one.")]
        [SerializeField]
        [Min(1)]
        private int _ordinary = 5;

        [Tooltip("How far down any multiplier can be pushed.")]
        [SerializeField]
        [Min(0.05f)]
        private float _least = 0.6f;

        [Tooltip("How far up any multiplier can be pushed.")]
        [SerializeField]
        [Min(1f)]
        private float _most = 1.6f;

        [Tooltip("What a point is worth, per knack.")]
        [SerializeField]
        private Weight[] _weights = Array.Empty<Weight>();

        /// <summary>The attribute value counted as ordinary.</summary>
        public int Ordinary => _ordinary;

        /// <summary>How far down any multiplier can be pushed.</summary>
        public float Least => _least;

        /// <summary>How far up any multiplier can be pushed.</summary>
        public float Most => _most;

        /// <summary>What one point above the ordinary is worth for a knack.</summary>
        public float PerPoint(Knack knack)
        {
            foreach (Weight weight in _weights)
            {
                if (weight.Knack == knack)
                {
                    return weight.PerPoint;
                }
            }

            // A knack nobody has given a weight is one that does nothing, which is the safe way
            // round: a missing line in an asset should not quietly multiply damage by zero.
            return 0f;
        }

        /// <summary>
        /// What a knack multiplies by at an attribute value, before traits.
        /// </summary>
        public float Raw(Knack knack, int attributeValue) =>
            1f + ((attributeValue - _ordinary) * PerPoint(knack));

        /// <summary>Holds a multiplier inside what the game was balanced to survive.</summary>
        public float Hold(float multiplier) =>
            Mathf.Clamp(multiplier, _least, Mathf.Max(_least, _most));
    }
}
