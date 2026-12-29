using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino;
using Rhino.Geometry;

namespace FurniFlow
{
    public class FurniFlowComponent : GH_Component
    {
        private readonly List<ViewportLabel> _viewportLabels = new List<ViewportLabel>();
        private BoundingBox _clippingBox = BoundingBox.Empty;

        private struct ViewportLabel
        {
            public string Text;
            public Point3d Position;
            public Color Color;
            public int PixelSize;
        }

        public FurniFlowComponent()
            : base(
                "FurniFlow",
                "FurniFlow",
                "Complete Residential & Commercial furniture layout automation: CAD floor plan ready, NBC 2016 standards, window/daylight rules, configurable furniture typologies (L-Sofa, 3+2, etc.), BOQ & Revit export.",
                "Architecture",
                "FurniFlow")
        {
        }

        public override Guid ComponentGuid => new Guid("C9A42E81-5B17-4D63-9F2A-8E11C64B7D02");

        protected override Bitmap Icon => IconFactory.CreateMainIcon();

        public override BoundingBox ClippingBox => _clippingBox;

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Boundaries", "B", "Closed planar room/floor boundary curve(s) from Grasshopper or FurniFlow CAD Reader.", GH_ParamAccess.list);
            pManager.AddTextParameter("RoomNames", "N", "Room type(s): Bedroom, Living, Dining, Kitchen, Study, Bathroom, Office, Cabin, Meeting Room, Reception, Library, Auditorium, Pantry, Commercial Toilet — OR templates: 1BHK, 2BHK, 3BHK, OfficeFloor, Institution.", GH_ParamAccess.list);

            pManager.AddNumberParameter("MinAreas", "A", "Optional minimum target area(s) in sq. meters (defaults to NBC 2016).", GH_ParamAccess.list);
            pManager[2].Optional = true;

            pManager.AddNumberParameter("RoomWidths", "W", "Optional minimum room width(s) in meters (defaults to NBC 2016).", GH_ParamAccess.list);
            pManager[3].Optional = true;

            pManager.AddGeometryParameter("Doors", "D", "Optional Doors as Points or wall Line/Curve segments (auto-connected from CAD Reader or inter-room solver).", GH_ParamAccess.list);
            pManager[4].Optional = true;

            pManager.AddGeometryParameter("Windows", "Win", "Optional Windows as wall Line/Curve segments or Points (NBC 2016 daylight & glare protection).", GH_ParamAccess.list);
            pManager[5].Optional = true;

            pManager.AddGeometryParameter("Columns", "Col", "Optional structural Columns/Shafts as Curves, Rectangles, Breps, or Points.", GH_ParamAccess.list);
            pManager[6].Optional = true;

            pManager.AddIntegerParameter("Option", "Opt", "Layout option: 0 = Auto-Best Score; 1, 2, 3, 4 = explore alternate layouts.", GH_ParamAccess.item, 0);
            pManager[7].Optional = true;

            pManager.AddTextParameter("Style", "Sty", "Density/Style preset: Compact, Standard (default), or Luxury.", GH_ParamAccess.item, "Standard");
            pManager[8].Optional = true;

            pManager.AddTextParameter("FurnOptions", "Ovr", "Optional Furniture Typology Options (connect FurniFlow Options component, OR type e.g. L-Sofa, 3+2 Sofa, 3+1+1 Sofa, U-Sofa, TwinBeds, Round4, SlidingWardrobe, BenchPods, Oval, CenterAisle).", GH_ParamAccess.list);
            pManager[9].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Rooms", "R", "Room boundary curves.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Furniture", "F", "2D architectural furniture plan blocks.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Openings", "Opn", "2D architectural CAD Door swing arcs and Window glazing symbols.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Clearances", "C", "NBC door clearances, window daylight buffers, 4-sided dining/meeting clearances, and circulation aisles.", GH_ParamAccess.list);
            pManager.AddCurveParameter("FlowPaths", "Flw", "Detected inter-room connectivity doorways and circulation flow paths.", GH_ParamAccess.list);
            pManager.AddTextParameter("Labels", "L", "Room summaries, seating counts, placed furniture, and layout scores.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Areas", "A", "Computed area of each room in sq. meters.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Scores", "Scr", "Automated layout quality score (0-100) per room.", GH_ParamAccess.list);
            pManager.AddTextParameter("Compliance", "NBC", "Indian Standard (NBC 2016 Part 3 & 4) compliance report.", GH_ParamAccess.list);
            pManager.AddPlaneParameter("RevitPlanes", "RPln", "Placement planes for Rhino.Inside.Revit.", GH_ParamAccess.list);
            pManager.AddTextParameter("RevitData", "RDat", "Structured Revit & BOQ payload (Room|Category|FamilyName|WidthM|DepthM|RotationDeg|Seats).", GH_ParamAccess.list);
            pManager.AddTextParameter("Warnings", "W", "NBC 2016 non-compliance, daylight, obstruction, or clearance warnings.", GH_ParamAccess.list);
        }

        protected override void BeforeSolveInstance()
        {
            _viewportLabels.Clear();
            _clippingBox = BoundingBox.Empty;
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var boundaries = new List<Curve>();
            var roomNames = new List<string>();
            var minAreas = new List<double>();
            var roomWidths = new List<double>();
            var userDoorGoos = new List<IGH_GeometricGoo>();
            var userWindowGoos = new List<IGH_GeometricGoo>();
            var userColumnGoos = new List<IGH_GeometricGoo>();
            var overrideStrings = new List<string>();
            int optionIndex = 0;
            string styleText = "Standard";

            if (!DA.GetDataList(0, boundaries) || boundaries.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Connect one or more closed Boundary curves (or wire from FurniFlow CAD Reader).");
                return;
            }

            // Sanitize & auto-close tiny CAD endpoint gaps (<= 5% of perimeter)
            var cleanBoundaries = new List<Curve>();
            foreach (Curve rawC in boundaries)
            {
                if (rawC == null || !rawC.IsValid) continue;
                Curve c = rawC.DuplicateCurve();
                if (!c.IsClosed && c.PointAtStart.DistanceTo(c.PointAtEnd) < c.GetLength() * 0.05)
                    c.MakeClosed(c.PointAtStart.DistanceTo(c.PointAtEnd) * 1.1 + 0.01);
                if (c.IsClosed)
                    cleanBoundaries.Add(c);
            }

            if (cleanBoundaries.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "All Boundary curves must be closed planar curves.");
                return;
            }

            if (!DA.GetDataList(1, roomNames) || roomNames.Count == 0)
                roomNames.Add("Bedroom");

            DA.GetDataList(2, minAreas);
            DA.GetDataList(3, roomWidths);
            DA.GetDataList(4, userDoorGoos);
            DA.GetDataList(5, userWindowGoos);
            DA.GetDataList(6, userColumnGoos);
            DA.GetData(7, ref optionIndex);
            DA.GetData(8, ref styleText);
            DA.GetDataList(9, overrideStrings);

            FurnitureConfig cfg = FurnitureConfig.Parse(styleText, overrideStrings);

            // Auto-detect Rhino document units with Smart Scale Guard for beginner meter sliders in mm templates!
            UnitSystem docUnit = RhinoDoc.ActiveDoc?.ModelUnitSystem ?? UnitSystem.Millimeters;
            if (docUnit == UnitSystem.None || docUnit == UnitSystem.Unset)
                docUnit = UnitSystem.Millimeters;

            double toMeters = RhinoMath.UnitScale(docUnit, UnitSystem.Meters);
            double fromMeters = RhinoMath.UnitScale(UnitSystem.Meters, docUnit);

            var outRooms = new List<Curve>();
            var outFurniture = new List<Curve>();
            var outOpenings = new List<Curve>();
            var outClearances = new List<Curve>();
            var outFlowPaths = new List<Curve>();
            var outLabels = new List<string>();
            var outAreas = new List<double>();
            var outScores = new List<double>();
            var outCompliance = new List<string>();
            var outRevitPlanes = new List<Plane>();
            var outRevitData = new List<string>();
            var outWarnings = new List<string>();

            // Smart Unit Guard: if Rhino is in Millimeters/Centimeters, check if user drew meter-sized sliders (e.g. 5 x 4)
            BoundingBox allBb = BoundingBox.Empty;
            foreach (Curve c in cleanBoundaries) allBb.Union(c.GetBoundingBox(true));
            if (allBb.IsValid)
            {
                double maxRawSpan = Math.Max(allBb.Max.X - allBb.Min.X, allBb.Max.Y - allBb.Min.Y);
                double maxMeters = maxRawSpan * toMeters;
                if (docUnit == UnitSystem.Millimeters && maxMeters < 0.45 && maxRawSpan >= 1.2 && maxRawSpan <= 250.0)
                {
                    toMeters = 1.0;
                    fromMeters = 1.0;
                    outWarnings.Add($"[Units Auto-Fix] Rhino file is in Millimeters, but boundary size ({GeomUtil.F1(maxRawSpan)} units) looks like Meters — automatically interpreted as Meters!");
                }
                else if (docUnit == UnitSystem.Centimeters && maxMeters < 0.45 && maxRawSpan >= 1.2 && maxRawSpan <= 80.0)
                {
                    toMeters = 1.0;
                    fromMeters = 1.0;
                    outWarnings.Add($"[Units Auto-Fix] Rhino file is in Centimeters, but boundary size ({GeomUtil.F1(maxRawSpan)} units) looks like Meters — automatically interpreted as Meters!");
                }
            }

            List<RoomCell> rooms = RoomSubdivider.CreateRooms(
                cleanBoundaries, roomNames, minAreas, roomWidths, toMeters, fromMeters, outWarnings);

            ConnectivityResult connectivity = RoomConnectivitySolver.AnalyzeConnectivity(rooms, fromMeters);
            outFlowPaths.AddRange(connectivity.FlowCurvesDocUnits);

            bool isSingleRoomUnit = rooms.Count == 1;
            bool userProvidedAnyWindows = userWindowGoos.Any(g => g != null);

            for (int rIdx = 0; rIdx < rooms.Count; rIdx++)
            {
                RoomCell room = rooms[rIdx];
                try
                {
                    outRooms.Add(room.BoundaryCurveDocUnits);
                    outAreas.Add(Math.Round(room.AreaSqM, 2));
                    _clippingBox.Union(room.BoundaryCurveDocUnits.GetBoundingBox(false));

                    NbcRoomSpec nbcSpec = BuildingStandards.GetSpec(room.Type, isSingleRoomUnit);

                    List<OpeningInput> localDoors = ExtractOpeningsForRoom(userDoorGoos, room, toMeters, nbcSpec.DoorWidthM, 0.70);
                    if (connectivity.RoomDoorPointsDocUnits.TryGetValue(rIdx, out List<OpeningPointDoc> sharedDoors))
                    {
                        foreach (OpeningPointDoc sd in sharedDoors)
                            AddUniqueLocalOpening(localDoors, sd.PointDoc, sd.WidthM, room, toMeters, 0.70, isAuto: true);
                    }

                    List<OpeningInput> localWindows = ExtractOpeningsForRoom(userWindowGoos, room, toMeters, nbcSpec.DefaultWindowWidthM, 0.70);
                    List<OrientedBox2D> localColumns = MapColumnsToLocal(userColumnGoos, room, toMeters);

                    List<Line> localFlowLines = connectivity.RoomInternalFlowMeters.TryGetValue(rIdx, out List<Line> fLines)
                        ? fLines : new List<Line>();
                    List<Line> sharedWallLinesDoc = connectivity.RoomSharedWallSegsDoc.TryGetValue(rIdx, out List<Line> swLines)
                        ? swLines : new List<Line>();

                    PlacementResult result = FurniturePlacementEngine.PopulateRoomOptimized(
                        room, nbcSpec, localDoors, localWindows, localColumns, localFlowLines,
                        sharedWallLinesDoc, toMeters, userProvidedAnyWindows, optionIndex, cfg);

                    Transform scaleToDoc = Transform.Scale(Point3d.Origin, fromMeters);
                    Transform toWorld = Transform.PlaneToPlane(Plane.WorldXY, room.WorldPlaneDocUnits);
                    Transform finalXform = toWorld * scaleToDoc;

                    foreach (Curve c in result.FurnitureCurvesMeters)
                    {
                        Curve copy = c.DuplicateCurve();
                        copy.Transform(finalXform);
                        outFurniture.Add(copy);
                    }

                    foreach (Curve c in result.OpeningCurvesMeters)
                    {
                        Curve copy = c.DuplicateCurve();
                        copy.Transform(finalXform);
                        outOpenings.Add(copy);
                    }

                    foreach (Curve c in result.ClearanceCurvesMeters)
                    {
                        Curve copy = c.DuplicateCurve();
                        copy.Transform(finalXform);
                        outClearances.Add(copy);
                    }

                    foreach (PlacedFurnitureRecord rec in result.RevitRecords)
                    {
                        Plane worldPln = rec.LocalPlaneMeters;
                        worldPln.Transform(finalXform);
                        double rotDeg = Math.Atan2(worldPln.XAxis.Y, worldPln.XAxis.X) * (180.0 / Math.PI);
                        outRevitPlanes.Add(worldPln);
                        outRevitData.Add($"{room.Name}|{rec.Category}|{rec.FamilyName}|{GeomUtil.F2(rec.WidthM)}|{GeomUtil.F2(rec.DepthM)}|{GeomUtil.F1(rotDeg)}|{rec.SeatCapacity}");
                    }

                    Point3d roomCenterWorld = room.CentroidMeters;
                    roomCenterWorld.Transform(finalXform);
                    string seatBadge = result.TotalSeats > 0 ? $" | {result.TotalSeats}P" : "";
                    _viewportLabels.Add(new ViewportLabel
                    {
                        Text = $"{room.Name.ToUpperInvariant()}\n{GeomUtil.F1(room.AreaSqM)}m2{seatBadge} | Score {result.Score.ToString("F0", CultureInfo.InvariantCulture)}",
                        Position = roomCenterWorld,
                        Color = Color.FromArgb(20, 48, 92),
                        PixelSize = 13
                    });

                    foreach (ItemTag tag in result.ItemTagsMeters)
                    {
                        Point3d ptW = tag.Position;
                        ptW.Transform(finalXform);
                        Color col = tag.TagKind == 2
                            ? Color.FromArgb(15, 130, 175)
                            : (tag.TagKind == 1 ? Color.FromArgb(195, 65, 35) : Color.FromArgb(40, 40, 40));

                        _viewportLabels.Add(new ViewportLabel
                        {
                            Text = tag.Label,
                            Position = ptW,
                            Color = col,
                            PixelSize = tag.TagKind == 0 ? 11 : 9
                        });
                    }

                    string itemList = result.PlacedItemNames.Count > 0 ? string.Join(", ", result.PlacedItemNames) : "None";
                    outScores.Add(Math.Round(result.Score, 1));
                    outLabels.Add($"{room.Name} ({GeomUtil.F1(room.AreaSqM)}m2{seatBadge} | Opt #{result.ChosenOptionIndex + 1} | Score {result.Score.ToString("F0", CultureInfo.InvariantCulture)}/100) -> {itemList}");
                    outCompliance.Add(result.ComplianceSummary);
                    outWarnings.AddRange(result.Warnings);
                }
                catch (Exception ex)
                {
                    outWarnings.Add($"[{room?.Name ?? "Room"}] Skipped due to invalid geometry: {ex.Message}");
                }
            }

            DA.SetDataList(0, outRooms);
            DA.SetDataList(1, outFurniture);
            DA.SetDataList(2, outOpenings);
            DA.SetDataList(3, outClearances);
            DA.SetDataList(4, outFlowPaths);
            DA.SetDataList(5, outLabels);
            DA.SetDataList(6, outAreas);
            DA.SetDataList(7, outScores);
            DA.SetDataList(8, outCompliance);
            DA.SetDataList(9, outRevitPlanes);
            DA.SetDataList(10, outRevitData);
            DA.SetDataList(11, outWarnings);
        }

        public override void DrawViewportWires(IGH_PreviewArgs args)
        {
            base.DrawViewportWires(args);
            if (Hidden || Locked) return;

            foreach (ViewportLabel lbl in _viewportLabels)
            {
                args.Display.Draw2dText(lbl.Text, lbl.Color, lbl.Position, true, lbl.PixelSize);
            }
        }

        private static List<OpeningInput> ExtractOpeningsForRoom(
            List<IGH_GeometricGoo> goos, RoomCell room, double toMeters, double defaultWidthM, double maxDistM)
        {
            var list = new List<OpeningInput>();
            if (goos == null) return list;

            foreach (IGH_GeometricGoo goo in goos)
            {
                if (goo == null) continue;
                Point3d ptDoc = Point3d.Unset;
                double widthM = defaultWidthM;

                if (GH_Convert.ToPoint3d(goo, ref ptDoc, GH_Conversion.Both))
                {
                    AddUniqueLocalOpening(list, ptDoc, widthM, room, toMeters, maxDistM, isAuto: false);
                }
                else
                {
                    Curve crv = null;
                    if (GH_Convert.ToCurve(goo, ref crv, GH_Conversion.Both) && crv != null)
                    {
                        ptDoc = crv.PointAtNormalizedLength(0.5);
                        double lenM = crv.GetLength() * toMeters;
                        if (lenM >= 0.45 && lenM <= 5.5)
                            widthM = lenM;
                        AddUniqueLocalOpening(list, ptDoc, widthM, room, toMeters, maxDistM, isAuto: false);
                    }
                }
            }
            return list;
        }

        private static void AddUniqueLocalOpening(
            List<OpeningInput> list, Point3d ptDoc, double widthM, RoomCell room, double toMeters, double maxDistM, bool isAuto)
        {
            if (!ptDoc.IsValid) return;
            if (room.WorldPlaneDocUnits.ClosestParameter(ptDoc, out double u, out double v))
            {
                var localPt = new Point3d(u * toMeters, v * toMeters, 0.0);
                if (room.LocalBoundaryMeters.ClosestPoint(localPt, out double t))
                {
                    Point3d onWall = room.LocalBoundaryMeters.PointAt(t);
                    if (onWall.DistanceTo(localPt) <= maxDistM)
                    {
                        foreach (OpeningInput ex in list)
                        {
                            if (ex.PointMeters.DistanceTo(onWall) < 0.40) return;
                        }
                        list.Add(new OpeningInput { PointMeters = onWall, WidthMeters = widthM, IsAutoGenerated = isAuto });
                    }
                }
            }
        }

        private static List<OrientedBox2D> MapColumnsToLocal(List<IGH_GeometricGoo> goos, RoomCell room, double toMeters)
        {
            var cols = new List<OrientedBox2D>();
            if (goos == null || goos.Count == 0) return cols;

            Transform toLocal = Transform.PlaneToPlane(room.WorldPlaneDocUnits, Plane.WorldXY);
            Transform scaleM = Transform.Scale(Point3d.Origin, toMeters);
            Transform xform = scaleM * toLocal;

            foreach (IGH_GeometricGoo goo in goos)
            {
                if (goo == null) continue;
                Point3d ptDoc = Point3d.Unset;
                if (GH_Convert.ToPoint3d(goo, ref ptDoc, GH_Conversion.Both))
                {
                    Point3d p = ptDoc; p.Transform(xform); p.Z = 0;
                    if (room.LocalBoundaryMeters.Contains(p, Plane.WorldXY, 0.20) != PointContainment.Outside)
                        cols.Add(new OrientedBox2D(new Point3d(p.X - 0.20, p.Y - 0.20, 0), Vector3d.XAxis, Vector3d.YAxis, 0.40, 0.40));
                    continue;
                }

                Curve crv = null;
                if (GH_Convert.ToCurve(goo, ref crv, GH_Conversion.Both) && crv != null)
                {
                    Curve copy = crv.DuplicateCurve(); copy.Transform(xform);
                    BoundingBox bb = copy.GetBoundingBox(true);
                    if (bb.IsValid)
                    {
                        double w = Math.Max(0.25, bb.Max.X - bb.Min.X);
                        double d = Math.Max(0.25, bb.Max.Y - bb.Min.Y);
                        Point3d center = new Point3d((bb.Min.X + bb.Max.X) * 0.5, (bb.Min.Y + bb.Max.Y) * 0.5, 0);
                        if (room.LocalBoundaryMeters.Contains(center, Plane.WorldXY, 0.25) != PointContainment.Outside)
                            cols.Add(new OrientedBox2D(new Point3d(bb.Min.X, bb.Min.Y, 0), Vector3d.XAxis, Vector3d.YAxis, w, d));
                    }
                    continue;
                }

                GeometryBase gb = GH_Convert.ToGeometryBase(goo);
                if (gb != null)
                {
                    GeometryBase copy = gb.Duplicate(); copy.Transform(xform);
                    BoundingBox bb = copy.GetBoundingBox(true);
                    if (bb.IsValid)
                    {
                        double w = Math.Max(0.25, bb.Max.X - bb.Min.X);
                        double d = Math.Max(0.25, bb.Max.Y - bb.Min.Y);
                        Point3d center = new Point3d((bb.Min.X + bb.Max.X) * 0.5, (bb.Min.Y + bb.Max.Y) * 0.5, 0);
                        if (room.LocalBoundaryMeters.Contains(center, Plane.WorldXY, 0.25) != PointContainment.Outside)
                            cols.Add(new OrientedBox2D(new Point3d(bb.Min.X, bb.Min.Y, 0), Vector3d.XAxis, Vector3d.YAxis, w, d));
                    }
                }
            }
            return cols;
        }
    }
}
