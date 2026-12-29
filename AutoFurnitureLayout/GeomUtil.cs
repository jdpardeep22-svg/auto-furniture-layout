using System;
using System.Globalization;
using Rhino.Geometry;

namespace FurniFlow
{
    public static class GeomUtil
    {
        public static double Clamp(double val, double min, double max)
        {
            if (max < min) return min;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        public static string F1(double v) => v.ToString("F1", CultureInfo.InvariantCulture);
        public static string F2(double v) => v.ToString("F2", CultureInfo.InvariantCulture);

        /// <summary>
        /// Safely extracts a Polyline from any closed/open curve (rectangles, polylines,
        /// degree-1 NURBS, or slightly filleted/curved CAD boundaries).
        /// </summary>
        public static bool TryGetCleanPolyline(Curve crv, out Polyline poly)
        {
            poly = null;
            if (crv == null) return false;

            if (crv.TryGetPolyline(out poly) && poly != null && poly.SegmentCount >= 3)
                return true;

            // Approximate gently curved or filleted boundaries into clean architectural wall segments
            PolylineCurve plc = crv.ToPolyline(0.05, 0.05, 0.25, 0.0);
            if (plc != null && plc.TryGetPolyline(out poly) && poly != null && poly.SegmentCount >= 3)
                return true;

            return false;
        }
    }
}
