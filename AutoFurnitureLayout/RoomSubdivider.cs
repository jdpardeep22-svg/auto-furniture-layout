using System;
using System.Collections.Generic;
using System.Linq;
using Rhino.Geometry;

namespace FurniFlow
{
    public class RoomCell
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public RoomType Type { get; set; }
        public Plane WorldPlaneDocUnits { get; set; }
        public double BoundingLengthM { get; set; }
        public double BoundingWidthM { get; set; }
        public double AreaSqM { get; set; }
        public Point3d CentroidMeters { get; set; }
        public Curve LocalBoundaryMeters { get; set; }
        public Curve BoundaryCurveDocUnits { get; set; }
        public double UserMinAreaReq { get; set; }
        public double UserMinWidthReq { get; set; }
    }

    public static class RoomSubdivider
    {
        public static List<RoomCell> CreateRooms(
            List<Curve> boundaries,
            List<string> roomNames,
            List<double> minAreas,
            List<double> roomWidths,
            double toMeters,
            double fromMeters,
            List<string> warnings)
        {
            var rooms = new List<RoomCell>();
            List<string> expandedNames = ExpandTemplates(roomNames, boundaries.Count == 1);

            // CASE A: Multiple pre-defined room boundaries (from CAD Reader or Grasshopper curves)
            if (boundaries.Count > 1)
            {
                for (int i = 0; i < boundaries.Count; i++)
                {
                    string rName = i < expandedNames.Count ? expandedNames[i] : GuessRoomNameByIndex(i);
                    double reqArea = i < minAreas.Count ? minAreas[i] : 0;
                    double reqWidth = i < roomWidths.Count ? roomWidths[i] : 0;

                    RoomCell cell = BuildSingleRoomCell(i, boundaries[i], rName, reqArea, reqWidth, toMeters, warnings);
                    if (cell != null) rooms.Add(cell);
                }
                return rooms;
            }

            // CASE B: Single boundary with single room name (preserves exact shape: Rect, L-shape, Polygon, Circle)
            Curve outer = boundaries[0];
            if (expandedNames.Count == 1)
            {
                double reqArea = minAreas.Count > 0 ? minAreas[0] : 0;
                double reqWidth = roomWidths.Count > 0 ? roomWidths[0] : 0;
                RoomCell cell = BuildSingleRoomCell(0, outer, expandedNames[0], reqArea, reqWidth, toMeters, warnings);
                if (cell != null) rooms.Add(cell);
                return rooms;
            }

            // CASE C: Single outer floor plate with multiple rooms or template -> BSP Grid Subdivision
            Plane basePlane = GetAlignedPlane(outer);
            BoundingBox localBox = outer.GetBoundingBox(basePlane);
            Point3d originWorld = basePlane.PointAt(localBox.Min.X, localBox.Min.Y, 0);
            Plane frame = new Plane(originWorld, basePlane.XAxis, basePlane.YAxis);

            double totalL = (localBox.Max.X - localBox.Min.X) * toMeters;
            double totalW = (localBox.Max.Y - localBox.Min.Y) * toMeters;

            if (totalL < 1.2 || totalW < 1.2)
            {
                warnings.Add("Outer boundary is too small to subdivide into multiple rooms.");
                return rooms;
            }

            var specs = new List<RoomSpec>();
            for (int i = 0; i < expandedNames.Count; i++)
            {
                double weight = (i < minAreas.Count && minAreas[i] > 0)
                    ? minAreas[i]
                    : DefaultWeightForRoom(expandedNames[i]);

                specs.Add(new RoomSpec
                {
                    Index = i,
                    Name = expandedNames[i],
                    Weight = Math.Max(2.0, weight),
                    ReqArea = i < minAreas.Count ? minAreas[i] : 0,
                    ReqWidth = i < roomWidths.Count ? roomWidths[i] : 0
                });
            }

            var rects = new List<SubdividedRect>();
            SubdivideBsp(specs, 0, 0, totalL, totalW, rects);

            foreach (SubdividedRect sr in rects.OrderBy(r => r.Spec.Index))
            {
                Point3d subOrigin = frame.PointAt(sr.X * fromMeters, sr.Y * fromMeters, 0);
                Plane subPlane = new Plane(subOrigin, frame.XAxis, frame.YAxis);

                Curve docRect = new Rectangle3d(
                    subPlane,
                    new Interval(0, sr.W * fromMeters),
                    new Interval(0, sr.H * fromMeters)).ToNurbsCurve();

                Curve finalDocBoundary = docRect;
                if (!IsAxisAlignedRectangle(outer, totalL * fromMeters, totalW * fromMeters))
                {
                    Curve outerFlat = Curve.ProjectToPlane(outer, subPlane) ?? outer;
                    Curve[] clipped = Curve.CreateBooleanIntersection(docRect, outerFlat, 0.01);
                    if (clipped != null && clipped.Length > 0)
                    {
                        finalDocBoundary = clipped.OrderByDescending(c =>
                        {
                            var amp = AreaMassProperties.Compute(c);
                            return amp != null ? amp.Area : 0.0;
                        }).First();
                    }
                }

                RoomCell cell = BuildSingleRoomCell(
                    sr.Spec.Index, finalDocBoundary, sr.Spec.Name, sr.Spec.ReqArea, sr.Spec.ReqWidth, toMeters, warnings);
                if (cell != null) rooms.Add(cell);
            }

            return rooms;
        }

        private class RoomSpec
        {
            public int Index;
            public string Name;
            public double Weight;
            public double ReqArea;
            public double ReqWidth;
        }

        private struct SubdividedRect
        {
            public RoomSpec Spec;
            public double X, Y, W, H;
        }

        private static void SubdivideBsp(List<RoomSpec> specs, double x, double y, double w, double h, List<SubdividedRect> output)
        {
            if (specs.Count == 0) return;
            if (specs.Count == 1)
            {
                output.Add(new SubdividedRect { Spec = specs[0], X = x, Y = y, W = w, H = h });
                return;
            }

            double totalWeight = Math.Max(0.01, specs.Sum(s => s.Weight));
            double halfTarget = totalWeight * 0.5;
            var groupA = new List<RoomSpec>();
            var groupB = new List<RoomSpec>();
            double acc = 0.0;

            for (int i = 0; i < specs.Count; i++)
            {
                if (groupA.Count == 0 || (acc + specs[i].Weight * 0.5 <= halfTarget && i < specs.Count - 1))
                {
                    groupA.Add(specs[i]);
                    acc += specs[i].Weight;
                }
                else
                {
                    groupB.Add(specs[i]);
                }
            }

            double ratioA = GeomUtil.Clamp(groupA.Sum(s => s.Weight) / totalWeight, 0.15, 0.85);

            if (w >= h)
            {
                double wA = w * ratioA;
                SubdivideBsp(groupA, x, y, wA, h, output);
                SubdivideBsp(groupB, x + wA, y, w - wA, h, output);
            }
            else
            {
                double hA = h * ratioA;
                SubdivideBsp(groupA, x, y, w, hA, output);
                SubdivideBsp(groupB, x, y + hA, w, h - hA, output);
            }
        }

        private static RoomCell BuildSingleRoomCell(
            int id, Curve boundary, string name, double reqArea, double reqWidth, double toMeters, List<string> warnings)
        {
            Plane basePlane = GetAlignedPlane(boundary);
            BoundingBox localBox = boundary.GetBoundingBox(basePlane);
            Point3d originWorld = basePlane.PointAt(localBox.Min.X, localBox.Min.Y, 0);
            Plane roomOriginPlane = new Plane(originWorld, basePlane.XAxis, basePlane.YAxis);

            double lenM = (localBox.Max.X - localBox.Min.X) * toMeters;
            double widM = (localBox.Max.Y - localBox.Min.Y) * toMeters;

            if (lenM < 0.8 || widM < 0.8)
            {
                warnings.Add($"[{name}] Room boundary is too small ({lenM:F2}m x {widM:F2}m).");
                return null;
            }

            Curve localMeters = TransformToLocalMeters(boundary, roomOriginPlane, toMeters);
            double actualArea = ComputeArea(localMeters, lenM * widM);
            Point3d centroid = ComputeBestInteriorPoint(localMeters, lenM * 0.5, widM * 0.5);

            return new RoomCell
            {
                Id = id,
                Name = name,
                Type = BuildingStandards.ClassifyRoom(name),
                WorldPlaneDocUnits = roomOriginPlane,
                BoundingLengthM = lenM,
                BoundingWidthM = widM,
                AreaSqM = actualArea,
                CentroidMeters = centroid,
                LocalBoundaryMeters = localMeters,
                BoundaryCurveDocUnits = boundary.DuplicateCurve(),
                UserMinAreaReq = reqArea,
                UserMinWidthReq = reqWidth
            };
        }

        private static List<string> ExpandTemplates(List<string> inputs, bool allowTemplateExpansion)
        {
            if (!allowTemplateExpansion || inputs.Count != 1) return inputs;

            string key = (inputs[0] ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
            if (key == "1BHK")
                return new List<string> { "Living Room", "Kitchen", "Master Bedroom", "Bathroom" };
            if (key == "2BHK")
                return new List<string> { "Living Room", "Dining Room", "Kitchen", "Master Bedroom", "Bedroom 2", "Bathroom" };
            if (key == "3BHK")
                return new List<string> { "Living Room", "Dining Room", "Kitchen", "Master Bedroom", "Bedroom 2", "Study", "Bathroom" };
            if (key == "OFFICEFLOOR" || key == "COMMERCIALSUITE" || key == "OFFICESUITE")
                return new List<string> { "Reception", "Open Office", "Meeting Room", "Manager Cabin", "Pantry", "Commercial Toilet" };
            if (key == "INSTITUTION" || key == "ACADEMIC" || key == "CULTURALCENTER")
                return new List<string> { "Reception", "Library", "Auditorium", "Meeting Room", "Pantry", "Commercial Toilet" };

            return inputs;
        }

        private static double DefaultWeightForRoom(string name)
        {
            RoomType rt = BuildingStandards.ClassifyRoom(name);
            switch (rt)
            {
                case RoomType.Auditorium:       return 65.0;
                case RoomType.Office:           return 45.0;
                case RoomType.Library:          return 40.0;
                case RoomType.MeetingRoom:      return 24.0;
                case RoomType.Reception:        return 20.0;
                case RoomType.LivingRoom:       return 20.0;
                case RoomType.MasterBedroom:    return 16.0;
                case RoomType.ManagerCabin:     return 15.0;
                case RoomType.Bedroom:          return 13.0;
                case RoomType.DiningRoom:       return 12.0;
                case RoomType.Pantry:           return 12.0;
                case RoomType.CommercialToilet: return 11.0;
                case RoomType.Study:            return 9.5;
                case RoomType.Kitchen:          return 9.0;
                case RoomType.Bathroom:         return 4.5;
                default:                        return 6.0;
            }
        }

        private static string GuessRoomNameByIndex(int i)
        {
            string[] defaults = { "Living Room", "Master Bedroom", "Kitchen", "Dining Room", "Bathroom", "Study" };
            return defaults[i % defaults.Length];
        }

        private static Plane GetAlignedPlane(Curve boundary)
        {
            Plane basePlane = Plane.WorldXY;
            if (boundary.TryGetPlane(out Plane crvPlane))
                basePlane = crvPlane;

            if (basePlane.ZAxis.Z < 0)
                basePlane = new Plane(basePlane.Origin, basePlane.XAxis, -basePlane.YAxis);

            if (GeomUtil.TryGetCleanPolyline(boundary, out Polyline poly))
            {
                Line longest = poly.GetSegments().OrderByDescending(s => s.Length).First();
                Vector3d xAxis = longest.Direction;
                if (xAxis.Unitize())
                {
                    Vector3d yAxis = Vector3d.CrossProduct(basePlane.ZAxis, xAxis);
                    if (yAxis.Unitize())
                        basePlane = new Plane(longest.From, xAxis, yAxis);
                }
            }
            return basePlane;
        }

        private static bool IsAxisAlignedRectangle(Curve c, double wDoc, double hDoc)
        {
            var amp = AreaMassProperties.Compute(c);
            if (amp == null) return false;
            double boxArea = wDoc * hDoc;
            return Math.Abs(amp.Area - boxArea) / Math.Max(boxArea, 1e-6) < 0.02;
        }

        private static Curve TransformToLocalMeters(Curve worldCurve, Plane roomOriginPlane, double toMeters)
        {
            Curve c = worldCurve.DuplicateCurve();
            Transform toLocal = Transform.PlaneToPlane(roomOriginPlane, Plane.WorldXY);
            Transform scaleM = Transform.Scale(Point3d.Origin, toMeters);
            c.Transform(scaleM * toLocal);

            if (c.ClosedCurveOrientation(Plane.WorldXY) == CurveOrientation.Clockwise)
                c.Reverse();

            return c;
        }

        private static double ComputeArea(Curve localMeters, double fallback)
        {
            var amp = AreaMassProperties.Compute(localMeters);
            return (amp != null && amp.Area > 0.01) ? amp.Area : fallback;
        }

        private static Point3d ComputeBestInteriorPoint(Curve localMeters, double fallbackX, double fallbackY)
        {
            var amp = AreaMassProperties.Compute(localMeters);
            if (amp != null)
            {
                Point3d c = new Point3d(amp.Centroid.X, amp.Centroid.Y, 0);
                if (localMeters.Contains(c, Plane.WorldXY, 0.01) == PointContainment.Inside)
                {
                    if (localMeters.ClosestPoint(c, out double t) && localMeters.PointAt(t).DistanceTo(c) >= 0.45)
                        return c;
                }
            }

            BoundingBox bb = localMeters.GetBoundingBox(true);
            Point3d bestPt = new Point3d(fallbackX, fallbackY, 0);
            double bestDist = -1.0;

            for (int ix = 1; ix <= 9; ix++)
            {
                for (int iy = 1; iy <= 9; iy++)
                {
                    Point3d p = new Point3d(
                        bb.Min.X + (bb.Max.X - bb.Min.X) * (ix / 10.0),
                        bb.Min.Y + (bb.Max.Y - bb.Min.Y) * (iy / 10.0),
                        0);
                    if (localMeters.Contains(p, Plane.WorldXY, 0.01) == PointContainment.Inside)
                    {
                        if (localMeters.ClosestPoint(p, out double t))
                        {
                            double d = localMeters.PointAt(t).DistanceTo(p);
                            if (d > bestDist)
                            {
                                bestDist = d;
                                bestPt = p;
                            }
                        }
                    }
                }
            }
            return bestPt;
        }
    }
}
