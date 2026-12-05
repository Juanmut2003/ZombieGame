#nullable enable
using UnityEngine;

namespace ZombieGame.World
{
    /// <summary>
    /// How a point in Europe becomes a point on the drawn map, and how far two of them are
    /// apart on the road. PROJECT.md §7.
    /// </summary>
    /// <remarks>
    /// The map art is drawn from real coastlines through one projection, and these are its
    /// numbers. They are an asset rather than constants because they belong to the picture: a
    /// redrawn map with a different frame changes every one of them, and nothing in C# should
    /// have to be recompiled when the artist moves the edge of the world.
    /// Keeping the projection here is what makes a pin honest. A node stores where it is, once,
    /// as longitude and latitude; where its pin hangs and how far the drive is both come out of
    /// that, so a place cannot be two hundred km away on the panel and somewhere else on the map.
    /// </remarks>
    [CreateAssetMenu(fileName = "MapProjection", menuName = "ZombieGame/Map Projection", order = 54)]
    public sealed class MapProjection : ScriptableObject
    {
        [Tooltip("How wide the drawn map is, in map units.")]
        [SerializeField]
        [Min(1f)]
        private float _width = 400f;

        [Tooltip("How tall the drawn map is, in map units.")]
        [SerializeField]
        [Min(1f)]
        private float _height = 276f;

        [Tooltip("The meridian the projection is centred on, in degrees east.")]
        [SerializeField]
        private float _centreLongitude = 15f;

        [Tooltip("Projected x at the left edge of the map.")]
        [SerializeField]
        private float _leftEdge = -25f;

        [Tooltip("Projected x at the right edge of the map.")]
        [SerializeField]
        private float _rightEdge = 28.6f;

        [Tooltip("Latitude along the top edge of the map, in degrees north.")]
        [SerializeField]
        private float _topLatitude = 71.6f;

        [Tooltip("Latitude along the bottom edge of the map, in degrees north.")]
        [SerializeField]
        private float _bottomLatitude = 34.6f;

        [Tooltip("How much longer a road is than the straight line it follows.")]
        [SerializeField]
        [Min(1f)]
        private float _roadFactor = 1.25f;

        /// <summary>How wide and tall the drawn map is, in map units.</summary>
        public Vector2 Size => new(_width, _height);

        /// <summary>How much longer a road is than the straight line it follows.</summary>
        public float RoadFactor => _roadFactor;

        /// <summary>
        /// Where a point in Europe lands on the drawn map, in map units from the top-left corner.
        /// </summary>
        /// <remarks>
        /// The same formula the map was drawn with: longitudes are squeezed together towards the
        /// pole by the cosine of their own latitude, so Scandinavia is not stretched across half
        /// the picture, and latitude runs straight down the frame.
        /// </remarks>
        public Vector2 PixelFor(float longitude, float latitude)
        {
            float projected =
                (longitude - _centreLongitude) * Mathf.Cos(latitude * Mathf.Deg2Rad);

            float across = Mathf.Approximately(_rightEdge, _leftEdge)
                ? 0f
                : (projected - _leftEdge) / (_rightEdge - _leftEdge) * _width;

            float down = Mathf.Approximately(_topLatitude, _bottomLatitude)
                ? 0f
                : (_topLatitude - latitude) / (_topLatitude - _bottomLatitude) * _height;

            return new Vector2(across, down);
        }

        /// <summary>
        /// Where a pin for that point hangs, measured from the middle of the map, with y up.
        /// </summary>
        /// <remarks>
        /// This is what a <c>RectTransform</c> wants: uGUI measures from the centre and counts
        /// upwards, while the projection counts down from the top-left like every image does.
        /// </remarks>
        public Vector2 PointFor(float longitude, float latitude)
        {
            Vector2 pixel = PixelFor(longitude, latitude);
            return new Vector2(pixel.x - (_width * 0.5f), (_height * 0.5f) - pixel.y);
        }

        /// <summary>True while a point falls inside the drawn map at all.</summary>
        public bool Holds(float longitude, float latitude)
        {
            Vector2 pixel = PixelFor(longitude, latitude);
            return pixel.x >= 0f && pixel.x < _width && pixel.y >= 0f && pixel.y < _height;
        }

        /// <summary>
        /// How far apart two points are in a straight line, in km.
        /// </summary>
        /// <remarks>
        /// Haversine on a sphere. Europe is small enough that a flat approximation would be
        /// close, but it is wrong by tens of km at the Moscow end, and a map that disagrees with
        /// itself about distances is one the player stops trusting.
        /// </remarks>
        public static float StraightKmBetween(
            float fromLongitude, float fromLatitude, float toLongitude, float toLatitude)
        {
            const float EarthRadiusKm = 6371f;

            float dLat = (toLatitude - fromLatitude) * Mathf.Deg2Rad;
            float dLon = (toLongitude - fromLongitude) * Mathf.Deg2Rad;
            float a = (Mathf.Sin(dLat * 0.5f) * Mathf.Sin(dLat * 0.5f))
                      + (Mathf.Cos(fromLatitude * Mathf.Deg2Rad)
                         * Mathf.Cos(toLatitude * Mathf.Deg2Rad)
                         * Mathf.Sin(dLon * 0.5f) * Mathf.Sin(dLon * 0.5f));

            return 2f * EarthRadiusKm * Mathf.Asin(Mathf.Sqrt(Mathf.Clamp01(a)));
        }

        /// <summary>
        /// How far the drive is between two points, in km, one way.
        /// </summary>
        /// <remarks>
        /// Roads bend, and a straight line between two cities is a number no driver recognises.
        /// One factor over the whole map rather than a road network, because there is no road
        /// network: this is the honest version of a guess, and it lives in the asset so it can be
        /// tuned without touching code.
        /// </remarks>
        public int RoadKmBetween(
            float fromLongitude, float fromLatitude, float toLongitude, float toLatitude)
        {
            float straight = StraightKmBetween(
                fromLongitude, fromLatitude, toLongitude, toLatitude);

            return Mathf.RoundToInt(straight * _roadFactor);
        }
    }
}
