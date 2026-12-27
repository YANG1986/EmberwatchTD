using System;
using UnityEngine;

namespace Emberwatch
{
    /// <summary>A polyline route sampled in metres. Shared by road rendering, enemies and tests.</summary>
    public sealed class PathRoute
    {
        private readonly Vector2[] _points;
        private readonly float[] _cumulative;

        public PathRoute(Vector2[] points)
        {
            if (points == null || points.Length < 2)
            {
                throw new ArgumentException("A route needs at least two points.");
            }

            _points = new Vector2[points.Length];
            Array.Copy(points, _points, points.Length);
            _cumulative = new float[_points.Length];
            float total = 0f;
            _cumulative[0] = 0f;
            for (int i = 1; i < _points.Length; i++)
            {
                total += Vector2.Distance(_points[i - 1], _points[i]);
                _cumulative[i] = total;
            }

            TotalLength = total;
        }

        public float TotalLength { get; }
        public int PointCount => _points.Length;

        public Vector2 GetPoint(int index)
        {
            return _points[Mathf.Clamp(index, 0, _points.Length - 1)];
        }

        /// <summary>Returns the XZ point and unit travel direction at a distance in metres.</summary>
        public Vector2 Sample(float distance, out Vector2 direction)
        {
            float d = Mathf.Clamp(distance, 0f, TotalLength);
            for (int i = 1; i < _points.Length; i++)
            {
                if (d <= _cumulative[i] + 0.0001f || i == _points.Length - 1)
                {
                    Vector2 a = _points[i - 1];
                    Vector2 b = _points[i];
                    float len = Mathf.Max(0.0001f, _cumulative[i] - _cumulative[i - 1]);
                    direction = (b - a) / len;
                    return Vector2.Lerp(a, b, Mathf.Clamp01((d - _cumulative[i - 1]) / len));
                }
            }

            direction = Vector2.right;
            return _points[_points.Length - 1];
        }

        public Vector2 SampleAtProgress(float normalizedProgress, out Vector2 direction)
        {
            return Sample(Mathf.Clamp01(normalizedProgress) * TotalLength, out direction);
        }
    }

    /// <summary>Single source of truth for the board: path, pads, spawn and portal positions.</summary>
    public static class ArenaLayout
    {
        public const float HalfWidth = 13.5f;
        public const float HalfDepth = 9f;
        // v3 lotus pedestal top (2.5 m footprint, authored height ratio ≈0.148, sunk 0.005 m).
        public const float PadTopY = 0.37f;
        public const float PathTopY = 0.11f;

        public static readonly Vector2[] WaypointData =
        {
            new Vector2(-12f, 3.5f),
            new Vector2(-6f, 3.5f),
            new Vector2(-6f, -3.5f),
            new Vector2(0f, -3.5f),
            new Vector2(0f, 3.5f),
            new Vector2(6f, 3.5f),
            new Vector2(6f, -3.5f),
            new Vector2(12f, -3.5f)
        };

        public static readonly Vector2[] PadData =
        {
            new Vector2(-9.2f, 0.0f),
            new Vector2(-3.0f, 0.0f),
            new Vector2(-3.0f, -5.7f),
            new Vector2(3.0f, 0.0f),
            new Vector2(9.2f, 0.0f),
            new Vector2(3.0f, 5.7f)
        };

        public static readonly PathRoute Route = new PathRoute(WaypointData);

        public static Vector2 SpawnPoint
        {
            get { return new Vector2(-12.75f, 3.5f); }
        }

        public static Vector2 PortalPoint
        {
            get { return new Vector2(12.65f, -3.5f); }
        }

        public static Vector3 ToWorld(Vector2 xz, float y = 0f)
        {
            return new Vector3(xz.x, y, xz.y);
        }

        public static Vector2 FromWorld(Vector3 xyz)
        {
            return new Vector2(xyz.x, xyz.z);
        }

        /// <summary>Distance from point to nearest point on the path, in metres.</summary>
        public static float DistanceToPath(Vector2 point)
        {
            float best = float.MaxValue;
            for (int i = 1; i < WaypointData.Length; i++)
            {
                Vector2 a = WaypointData[i - 1];
                Vector2 b = WaypointData[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                Vector2 closest = a + ab * t;
                best = Mathf.Min(best, Vector2.Distance(point, closest));
            }

            return best;
        }

        /// <summary>The closest point on the polyline, used to make new towers face the road.</summary>
        public static Vector2 NearestPathPoint(Vector2 point)
        {
            float bestDistance = float.MaxValue;
            Vector2 bestPoint = WaypointData[0];
            for (int i = 1; i < WaypointData.Length; i++)
            {
                Vector2 a = WaypointData[i - 1];
                Vector2 b = WaypointData[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                Vector2 closest = a + ab * t;
                float distance = Vector2.Distance(point, closest);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestPoint = closest;
                }
            }

            return bestPoint;
        }
    }
}
