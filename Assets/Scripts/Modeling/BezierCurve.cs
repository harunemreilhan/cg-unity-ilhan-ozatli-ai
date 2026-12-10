using System.Collections.Generic;
using UnityEngine;

namespace Showroom.Modeling
{
    /// <summary>
    /// Custom De Casteljau Bezier curve implementation (Lecture 02 - Modeling).
    /// Supports arbitrary-degree Bezier segments and closed multi-segment spline loops
    /// used both for the cinematic camera rail and the procedural curved ceiling LED tube.
    /// </summary>
    public class BezierCurve : MonoBehaviour
    {
        [Tooltip("Control points in local space. Every 3 points after the first forms a cubic Bezier segment.")]
        public List<Vector3> controlPoints = new List<Vector3>();

        public bool closedLoop = true;

        public int SegmentCount
        {
            get
            {
                if (controlPoints == null || controlPoints.Count < 4) return 0;
                return (controlPoints.Count - 1) / 3;
            }
        }

        /// <summary>
        /// Pure De Casteljau recursive linear interpolation for a single Bezier segment.
        /// </summary>
        public static Vector3 EvaluateDeCasteljau(Vector3[] pts, float t)
        {
            t = Mathf.Clamp01(t);
            int n = pts.Length;
            Vector3[] work = new Vector3[n];
            for (int i = 0; i < n; i++) work[i] = pts[i];

            for (int r = 1; r < n; r++)
            {
                for (int i = 0; i < n - r; i++)
                {
                    work[i] = Vector3.Lerp(work[i], work[i + 1], t);
                }
            }
            return work[0];
        }

        /// <summary>
        /// Evaluates world-space position along the composite Bezier spline for normalized u in [0, 1].
        /// </summary>
        public Vector3 EvaluateWorld(float u)
        {
            int segs = SegmentCount;
            if (segs == 0) return transform.position;

            if (closedLoop)
            {
                u = Mathf.Repeat(u, 1f);
            }
            else
            {
                u = Mathf.Clamp01(u);
            }

            float scaled = u * segs;
            int segIdx = Mathf.Min(Mathf.FloorToInt(scaled), segs - 1);
            float localT = scaled - segIdx;

            int baseIdx = segIdx * 3;
            Vector3[] segPts = new Vector3[4]
            {
                controlPoints[baseIdx],
                controlPoints[baseIdx + 1],
                controlPoints[baseIdx + 2],
                controlPoints[baseIdx + 3]
            };

            Vector3 localPos = EvaluateDeCasteljau(segPts, localT);
            return transform.TransformPoint(localPos);
        }

        /// <summary>
        /// Evaluates normalized world-space tangent via finite difference along the De Casteljau curve.
        /// </summary>
        public Vector3 EvaluateTangentWorld(float u)
        {
            const float eps = 0.001f;
            Vector3 p0 = EvaluateWorld(u);
            Vector3 p1 = EvaluateWorld(u + eps);
            Vector3 dir = p1 - p0;
            return dir.sqrMagnitude > 1e-8f ? dir.normalized : transform.forward;
        }

        private void OnDrawGizmos()
        {
            if (SegmentCount == 0) return;
            Gizmos.color = new Color(0.1f, 0.85f, 1f, 0.9f);
            const int steps = 72;
            Vector3 prev = EvaluateWorld(0f);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 cur = EvaluateWorld(i / (float)steps);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
        }
    }
}
