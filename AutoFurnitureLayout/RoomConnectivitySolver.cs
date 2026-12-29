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

            double tolDoc = 0.28 * fromMeters;      // Tolerates 230mm brick/partition walls between CAD room polygons
            double minSharedDoc = 0.95 * fromMeters;

            var roomSegs = new List<Line[]>();
            var roomCentroidsWorld = new List<Point3d>();

            for (int i = 0; i < rooms.Count; i++)
            {
                if (GeomUtil.TryGetCleanPolyline(rooms[i].BoundaryCurveDocUnits, out Polyline poly))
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
                        out Point3d doorPtA, out Point3d doorPtB, out Line overlapA, out Line overlapB))
                    {
                        result.RoomSharedWallSegsDoc[i].Add(overlapA);
                        result.RoomSharedWallSegsDoc[j].Add(overlapB);

                        if (!ShouldRoomsConnect(rooms[i].Type, rooms[j].Type))
                            continue;

                        double doorW = Math.Min(
                            BuildingStandards.GetSpec(rooms[i].Type, false).DoorWidthM,
                            BuildingStandards.GetSpec(rooms[j].Type, false).DoorWidthM);

                        result.RoomDoorPointsDocUnits[i].Add(new OpeningPointDoc { PointDoc = doorPtA, WidthM = doorW });
                        result.RoomDoorPointsDocUnits[j].Add(new OpeningPointDoc { PointDoc = doorPtB, WidthM = doorW });

                        Point3d midDoor = (doorPtA + doorPtB) * 0.5;
                        var flowPoly = new PolylineCurve(new[] { roomCentroidsWorld[i], midDoor, roomCentroidsWorld[j] });
                        result.FlowCurvesDocUnits.Add(flowPoly);
                        result.FlowCurvesDocUnits.Add(new Circle(Plane.WorldXY, midDoor, 0.30 * fromMeters).ToNurbsCurve());

                        AddLocalFlowLine(rooms[i], i, doorPtA, fromMeters, result);
                        AddLocalFlowLine(rooms[j], j, doorPtB, fromMeters, result);
                    }
                }
            }

            return result;
        }

        private static bool ShouldRoomsConnect(RoomType a, RoomType b)
        {
            bool aToilet = (a == RoomType.Bathroom || a == RoomType.CommercialToilet);
            bool bToilet = (b == RoomType.Bathroom || b == RoomType.CommercialToilet);
            bool aFood = (a == RoomType.Kitchen || a == RoomType.DiningRoom || a == RoomType.Pantry);
            bool bFood = (b == RoomType.Kitchen || b == RoomType.DiningRoom || b == RoomType.Pantry);

            // Never open a toilet directly into a kitchen, dining room, or pantry
            if ((aToilet && bFood) || (bToilet && aFood)) return false;
            // Never open a toilet directly into another toilet
            if (aToilet && bToilet) return false;
            // Avoid opening an auditorium directly into a toilet
            if ((aToilet && b == RoomType.Auditorium) || (bToilet && a == RoomType.Auditorium)) return false;

            return true;
        }

        private static bool TryFindSharedWall(
            Line[] segsA, Line[] segsB, double tolDoc, double minSharedDoc,
            out Point3d doorPtA, out Point3d doorPtB, out Line overlapA, out Line overlapB)
        {
            doorPtA = Point3d.Unset;
            doorPtB = Point3d.Unset;
            overlapA = Line.Unset;
            overlapB = Line.Unset;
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
                        Point3d a0 = la.From + dirA * ovStart;
                        Point3d a1 = la.From + dirA * ovEnd;
                        overlapA = new Line(a0, a1);
                        double doorT = ovStart + Math.Min(ovLen * 0.5, Math.Max(0.75 * minSharedDoc, ovLen * 0.36));
                        doorPtA = la.From + dirA * doorT;

                        // Project cleanly onto wall B (supports wall-thickness gap between CAD room boundaries)
                        doorPtB = lb.ClosestPoint(doorPtA, true);
                        overlapB = new Line(lb.ClosestPoint(a0, true), lb.ClosestPoint(a1, true));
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
