using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace FurniFlow
{
    public struct OpeningPointDoc
    {
        public Point3d PointDoc;
        public double WidthM;
    }

    public class ConnectivityResult
    {
        public Dictionary<int, List<OpeningPointDoc>> RoomDoorPointsDocUnits { get; } = new Dictionary<int, List<OpeningPointDoc>>();
        public Dictionary<int, List<Line>> RoomInternalFlowMeters { get; } = new Dictionary<int, List<Line>>();
        public Dictionary<int, List<Line>> RoomSharedWallSegsDoc { get; } = new Dictionary<int, List<Line>>();
        public List<Curve> FlowCurvesDocUnits { get; } = new List<Curve>();
    }

    /// <summary>
    /// Detects shared walls between adjacent rooms (so exterior walls can be identified for natural windows),
    /// places Indian-standard connecting doorways, and builds inter-room circulation flow paths.
    /// </summary>
    public static class RoomConnectivitySolver
    {
        public static ConnectivityResult AnalyzeConnectivity(List<RoomCell> rooms, double fromMeters)
        {
            var result = new ConnectivityResult();
            if (rooms == null || rooms.Count == 0) return result;

            for (int i = 0; i < rooms.Count; i++)
            {
                result.RoomDoorPointsDocUnits[i] = new List<OpeningPointDoc>();
                result.RoomInternalFlowMeters[i] = new List<Line>();
                result.RoomSharedWallSegsDoc[i] = new List<Line>();
            }

            if (rooms.Count < 2) return result;

            double tolDoc = 0.18 * fromMeters;      // Shared wall tolerance (~180mm to tolerate wall thickness)
            double minSharedDoc = 0.95 * fromMeters;

            var roomSegs = new List<Line[]>();
            var roomCentroidsWorld = new List<Point3d>();

            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i].BoundaryCurveDocUnits.TryGetPolyline(out Polyline poly))
                    roomSegs.Add(poly.GetSegments());
                else
                    roomSegs.Add(Array.Empty<Line>());

                Transform toWorld = Transform.PlaneToPlane(Plane.WorldXY, rooms[i].WorldPlaneDocUnits)
                                  * Transform.Scale(Point3d.Origin, fromMeters);
                Point3d cW = rooms[i].CentroidMeters;
                cW.Transform(toWorld);
                roomCentroidsWorld.Add(cW);
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                for (int j = i + 1; j < rooms.Count; j++)
                {
                    if (TryFindSharedWall(roomSegs[i], roomSegs[j], tolDoc, minSharedDoc,
                        out Point3d doorPt, out Line overlapSeg))
                    {
                        // Always record shared wall overlap so auto-window logic knows this is an INTERIOR wall
                        result.RoomSharedWallSegsDoc[i].Add(overlapSeg);
                        result.RoomSharedWallSegsDoc[j].Add(overlapSeg);

                        if (!ShouldRoomsConnect(rooms[i].Type, rooms[j].Type))
                            continue;

                        // Use Indian Standard door width for the narrower/service room being entered
                        double doorW = Math.Min(
                            IndianStandards.GetSpec(rooms[i].Type, false).DoorWidthM,
                            IndianStandards.GetSpec(rooms[j].Type, false).DoorWidthM);

                        result.RoomDoorPointsDocUnits[i].Add(new OpeningPointDoc { PointDoc = doorPt, WidthM = doorW });
                        result.RoomDoorPointsDocUnits[j].Add(new OpeningPointDoc { PointDoc = doorPt, WidthM = doorW });

                        var flowPoly = new PolylineCurve(new[] { roomCentroidsWorld[i], doorPt, roomCentroidsWorld[j] });
                        result.FlowCurvesDocUnits.Add(flowPoly);
                        result.FlowCurvesDocUnits.Add(new Circle(Plane.WorldXY, doorPt, 0.30 * fromMeters).ToNurbsCurve());

                        AddLocalFlowLine(rooms[i], i, doorPt, fromMeters, result);
                        AddLocalFlowLine(rooms[j], j, doorPt, fromMeters, result);
                    }
                }
            }

            return result;
        }

        private static bool ShouldRoomsConnect(RoomType a, RoomType b)
        {
            // Never connect a Bathroom directly to a Kitchen or Dining Room (Indian residential hygiene/Vastu rule)
            if ((a == RoomType.Bathroom && (b == RoomType.Kitchen || b == RoomType.DiningRoom)) ||
                (b == RoomType.Bathroom && (a == RoomType.Kitchen || a == RoomType.DiningRoom)))
                return false;

            // Never connect two Bathrooms directly
            if (a == RoomType.Bathroom && b == RoomType.Bathroom)
                return false;

            return true;
        }

        private static bool TryFindSharedWall(
            Line[] segsA, Line[] segsB, double tolDoc, double minSharedDoc,
            out Point3d doorMidpoint, out Line overlapSeg)
        {
            doorMidpoint = Point3d.Unset;
            overlapSeg = Line.Unset;
            double bestOverlap = 0.0;

            foreach (Line la in segsA)
            {
                if (la.Length < minSharedDoc) continue;
                Vector3d dirA = la.Direction;
                dirA.Z = 0;
                if (!dirA.Unitize()) continue;

                foreach (Line lb in segsB)
                {
                    if (lb.Length < minSharedDoc) continue;
                    Vector3d dirB = lb.Direction;
                    dirB.Z = 0;
                    if (!dirB.Unitize()) continue;

                    if (Math.Abs(Vector3d.Multiply(dirA, dirB)) < 0.98) continue;

                    double dist = la.DistanceTo(lb.From, false);
                    if (dist > tolDoc) continue;

                    double tB0 = Vector3d.Multiply(lb.From - la.From, dirA);
                    double tB1 = Vector3d.Multiply(lb.To - la.From, dirA);
                    double bMin = Math.Min(tB0, tB1);
                    double bMax = Math.Max(tB0, tB1);

                    double ovStart = Math.Max(0.0, bMin);
                    double ovEnd = Math.Min(la.Length, bMax);
                    double ovLen = ovEnd - ovStart;

                    if (ovLen >= minSharedDoc && ovLen > bestOverlap)
                    {
                        bestOverlap = ovLen;
                        Point3d p0 = la.From + dirA * ovStart;
                        Point3d p1 = la.From + dirA * ovEnd;
                        overlapSeg = new Line(p0, p1);
                        double doorT = ovStart + Math.Min(ovLen * 0.5, Math.Max(0.75 * minSharedDoc, ovLen * 0.36));
                        doorMidpoint = la.From + dirA * doorT;
                    }
                }
            }

            return bestOverlap >= minSharedDoc;
        }

        private static void AddLocalFlowLine(
            RoomCell room, int roomIndex, Point3d doorWorldDoc, double fromMeters, ConnectivityResult result)
        {
            double toMeters = 1.0 / fromMeters;
            if (room.WorldPlaneDocUnits.ClosestParameter(doorWorldDoc, out double u, out double v))
            {
                Point3d doorLocalM = new Point3d(u * toMeters, v * toMeters, 0);
                result.RoomInternalFlowMeters[roomIndex].Add(new Line(doorLocalM, room.CentroidMeters));
            }
        }
    }
}
