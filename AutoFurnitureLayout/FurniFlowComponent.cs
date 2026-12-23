using System;
using System.Collections.Generic;
using System.Drawing;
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
                "Indian Standard (NBC 2016) residential furniture automation: polygons/L-shapes, windows & daylight rules, inter-room flow, 4-sided dining, columns, multi-option scoring, and Revit-ready outputs.",
                "Architecture",
                "FurniFlow")
        {
        }

        public override Guid ComponentGuid => new Guid("C9A42E81-5B17-4D63-9F2A-8E11C64B7D02");

        protected override Bitmap Icon => IconFactory.CreateFurniFlowIcon();

        public override BoundingBox ClippingBox => _clippingBox;

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Boundaries", "B", "One or more closed planar room/apartment curves (rectangles, L-shapes, polygons, or circles).", GH_ParamAccess.list);
            pManager.AddTextParameter("RoomNames", "N", "Room type(s): Bedroom, Master Bedroom, Living Room, Dining Room, Kitchen, Study, Bathroom, Balcony — or templates: 1BHK, 2BHK, 3BHK.", GH_ParamAccess.list);

            pManager.AddNumberParameter("MinAreas", "A", "Optional minimum target area(s) in sq. meters (defaults to NBC 2016 minimums).", GH_ParamAccess.list);
            pManager[2].Optional = true;

            pManager.AddNumberParameter("RoomWidths", "W", "Optional minimum room width(s) in meters (defaults to NBC 2016 minimums).", GH_ParamAccess.list);
            pManager[3].Optional = true;

            pManager.AddGeometryParameter("Doors", "D", "Optional entry/balcony/room doors as Points OR wall Line/Curve segments (inter-room doors are also auto-detected).", GH_ParamAccess.list);
            pManager[4].Optional = true;

            pManager.AddGeometryParameter("Windows", "Win", "Optional windows as wall Line/Curve segments OR center Points (checked against NBC 2016 1/10th rule; wardrobes & TVs never block windows).", GH_ParamAccess.list);
            pManager[5].Optional = true;

            pManager.AddGeometryParameter("Columns", "Col", "Optional structural columns/shafts as Curves, Rectangles, Breps, or Points inside rooms (strict clash avoidance).", GH_ParamAccess.list);
            pManager[6].Optional = true;

            pManager.AddIntegerParameter("Option", "Opt", "Layout option: 0 = Auto-select highest-scoring layout; 1, 2, 3, 4 = explore alternate layouts.", GH_ParamAccess.item, 0);
            pManager[7].Optional = true;

            pManager.AddTextParameter("Style", "Sty", "Design style preset: Compact, Standard (default), or Luxury.", GH_ParamAccess.item, "Standard");
            pManager[8].Optional = true;

            pManager.AddTextParameter("Overrides", "Ovr", "Optional manual overrides (e.g., KingBed, QueenBed, SingleBed, NoDesk, NoDining, AddDining, LKitchen, Tub, Shower, 4Seater, 6Seater, 8Seater).", GH_ParamAccess.list);
            pManager[9].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Rooms", "R", "Room boundary curves.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Furniture", "F", "2D architectural furniture plan blocks.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Openings", "Opn", "2D architectural CAD symbols for Doors (with 90-deg swing arcs) and Windows (glazed sills).", GH_ParamAccess.list);
            pManager.AddCurveParameter("Clearances", "C", "NBC door clearances, window daylight buffers, 4-sided dining clearances, and 900mm circulation zones.", GH_ParamAccess.list);
            pManager.AddCurveParameter("FlowPaths", "Flw", "Detected inter-room connectivity doors and circulation flow paths.", GH_ParamAccess.list);
            pManager.AddTextParameter("Labels", "L", "Room summaries, placed furniture, and layout quality scores.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Areas", "A", "Computed area of each room in sq. meters.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Scores", "Scr", "Automated layout quality score (0-100) per room.", GH_ParamAccess.list);
            pManager.AddTextParameter("Compliance", "NBC", "Indian Standard (NBC 2016 Part 3) compliance report for area, width, daylight/ventilation, and circulation.", GH_ParamAccess.list);
            pManager.AddPlaneParameter("RevitPlanes", "RPln", "Placement planes for Rhino.Inside.Revit (Add Component by Location).", GH_ParamAccess.list);
            pManager.AddTextParameter("RevitData", "RDat", "Structured Revit family mapping (Room|Category|FamilyName|WidthM|DepthM|RotationDeg).", GH_ParamAccess.list);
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
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Please connect one or more closed Boundary curves.");
                return;
            }

            boundaries = boundaries.Where(c => c != null && c.IsClosed).ToList();
            if (boundaries.Count == 0)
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

            DesignStyle style = ParseStyle(styleText);
            var overrides = new HashSet<string>(
                overrideStrings.Where(s => !string.IsNullOrWhiteSpace(s))
                               .Select(s => s.Trim().ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "")));

            // Auto-detect Rhino document units and work internally in meters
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

            // Step 1: Build RoomCells (multi-polygon floor plans, single shapes, or 1BHK/2BHK/3BHK BSP templates)
            List<RoomCell> rooms = RoomSubdivider.CreateRooms(
                boundaries, roomNames, minAreas, roomWidths, toMeters, fromMeters, outWarnings);

            // Step 2: Detect shared walls, exterior walls, inter-room doors & circulation flow paths
            ConnectivityResult connectivity = RoomConnectivitySolver.AnalyzeConnectivity(rooms, fromMeters);
            outFlowPaths.AddRange(connectivity.FlowCurvesDocUnits);

            bool isSingleRoomUnit = rooms.Count == 1;
            bool userProvidedAnyWindows = userWindowGoos.Any(g => g != null);

            // Step 3: Solve each room with NBC 2016 standards, window/daylight logic & multi-option scoring
            for (int rIdx = 0; rIdx < rooms.Count; rIdx++)
            {
                RoomCell room = rooms[rIdx];
                outRooms.Add(room.BoundaryCurveDocUnits);
                outAreas.Add(Math.Round(room.AreaSqM, 2));
                _clippingBox.Union(room.BoundaryCurveDocUnits.GetBoundingBox(false));

                NbcRoomSpec nbcSpec = IndianStandards.GetSpec(room.Type, isSingleRoomUnit);

                // Collect manual doors + auto-detected inter-room doors
                List<OpeningInput> localDoors = ExtractOpeningsForRoom(userDoorGoos, room, toMeters, nbcSpec.DoorWidthM, 0.70);
                if (connectivity.RoomDoorPointsDocUnits.TryGetValue(rIdx, out List<OpeningPointDoc> sharedDoors))
                {
                    foreach (OpeningPointDoc sd in sharedDoors)
                    {
                        AddUniqueLocalOpening(localDoors, sd.PointDoc, sd.WidthM, room, toMeters, 0.70, isAuto: true);
                    }
                }

                // Collect manual windows (curves or points)
                List<OpeningInput> localWindows = ExtractOpeningsForRoom(userWindowGoos, room, toMeters, nbcSpec.DefaultWindowWidthM, 0.70);

                // Collect structural columns / shafts
                List<OrientedBox2D> localColumns = MapColumnsToLocal(userColumnGoos, room, toMeters);

                // Collect interior flow lines & shared wall indices
                List<Line> localFlowLines = connectivity.RoomInternalFlowMeters.TryGetValue(rIdx, out List<Line> fLines)
                    ? fLines
                    : new List<Line>();

                List<Line> sharedWallLinesDoc = connectivity.RoomSharedWallSegsDoc.TryGetValue(rIdx, out List<Line> swLines)
                    ? swLines
                    : new List<Line>();

                PlacementResult result = FurniturePlacementEngine.PopulateRoomOptimized(
                    room, nbcSpec, localDoors, localWindows, localColumns, localFlowLines,
                    sharedWallLinesDoc, toMeters, userProvidedAnyWindows, optionIndex, style, overrides);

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
                    outRevitData.Add($"{room.Name}|{rec.Category}|{rec.FamilyName}|{rec.WidthM:F2}|{rec.DepthM:F2}|{rotDeg:F1}");
                }

                // Register live Rhino viewport labels
                Point3d roomCenterWorld = room.CentroidMeters;
                roomCenterWorld.Transform(finalXform);
                _viewportLabels.Add(new ViewportLabel
                {
                    Text = $"{room.Name.ToUpperInvariant()}\n{room.AreaSqM:F1} sq.m | Score {result.Score:F0}/100",
                    Position = roomCenterWorld,
                    Color = Color.FromArgb(20, 48, 92),
                    PixelSize = 13
                });

                foreach (ItemTag tag in result.ItemTagsMeters)
                {
                    Point3d ptW = tag.Position;
                    ptW.Transform(finalXform);
                    Color col = tag.TagKind == 2
                        ? Color.FromArgb(15, 130, 175)   // Window / Daylight label (teal-blue)
                        : (tag.TagKind == 1
                            ? Color.FromArgb(195, 65, 35) // Door / Column clearance label (red-orange)
                            : Color.FromArgb(40, 40, 40)); // Furniture label (charcoal)

                    _viewportLabels.Add(new ViewportLabel
                    {
                        Text = tag.Label,
                        Position = ptW,
                        Color = col,
                        PixelSize = tag.TagKind == 0 ? 11 : 9
                    });
                }

                string itemList = result.PlacedItemNames.Count > 0
                    ? string.Join(", ", result.PlacedItemNames)
                    : "None";

                outScores.Add(Math.Round(result.Score, 1));
                outLabels.Add($"{room.Name} ({room.AreaSqM:F1} sq.m | Opt #{result.ChosenOptionIndex + 1} | Score {result.Score:F0}/100) -> {itemList}");
                outCompliance.Add(result.ComplianceSummary);
                outWarnings.AddRange(result.Warnings);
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
                args.Display.Draw2dText(
                    lbl.Text,
                    lbl.Color,
                    lbl.Position,
                    true,
                    lbl.PixelSize);
            }
        }

        private static DesignStyle ParseStyle(string s)
        {
            string t = (s ?? "standard").Trim().ToLowerInvariant();
            if (t.Contains("compact") || t.Contains("minimal") || t.Contains("small")) return DesignStyle.Compact;
            if (t.Contains("lux") || t.Contains("premium") || t.Contains("large")) return DesignStyle.Luxury;
            return DesignStyle.Standard;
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
                        if (lenM >= 0.45 && lenM <= 5.0)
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
                            if (ex.PointMeters.DistanceTo(onWall) < 0.40)
                                return;
                        }
                        list.Add(new OpeningInput
                        {
                            PointMeters = onWall,
                            WidthMeters = widthM,
                            IsAutoGenerated = isAuto
                        });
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
                    Point3d p = ptDoc;
                    p.Transform(xform);
                    p.Z = 0;
                    if (room.LocalBoundaryMeters.Contains(p, Plane.WorldXY, 0.20) != PointContainment.Outside)
                    {
                        cols.Add(new OrientedBox2D(new Point3d(p.X - 0.20, p.Y - 0.20, 0), Vector3d.XAxis, Vector3d.YAxis, 0.40, 0.40));
                    }
                    continue;
                }

                Curve crv = null;
                if (GH_Convert.ToCurve(goo, ref crv, GH_Conversion.Both) && crv != null)
                {
                    Curve copy = crv.DuplicateCurve();
                    copy.Transform(xform);
                    BoundingBox bb = copy.GetBoundingBox(true);
                    if (bb.IsValid)
                    {
                        double w = Math.Max(0.25, bb.Max.X - bb.Min.X);
                        double d = Math.Max(0.25, bb.Max.Y - bb.Min.Y);
                        Point3d center = new Point3d((bb.Min.X + bb.Max.X) * 0.5, (bb.Min.Y + bb.Max.Y) * 0.5, 0);
                        if (room.LocalBoundaryMeters.Contains(center, Plane.WorldXY, 0.25) != PointContainment.Outside)
                        {
                            cols.Add(new OrientedBox2D(new Point3d(bb.Min.X, bb.Min.Y, 0), Vector3d.XAxis, Vector3d.YAxis, w, d));
                        }
                    }
                    continue;
                }

                // Fallback for Brep / Box / Mesh
                GeometryBase gb = GH_Convert.ToGeometryBase(goo);
                if (gb != null)
                {
                    GeometryBase copy = gb.Duplicate();
                    copy.Transform(xform);
                    BoundingBox bb = copy.GetBoundingBox(true);
                    if (bb.IsValid)
                    {
                        double w = Math.Max(0.25, bb.Max.X - bb.Min.X);
                        double d = Math.Max(0.25, bb.Max.Y - bb.Min.Y);
                        Point3d center = new Point3d((bb.Min.X + bb.Max.X) * 0.5, (bb.Min.Y + bb.Max.Y) * 0.5, 0);
                        if (room.LocalBoundaryMeters.Contains(center, Plane.WorldXY, 0.25) != PointContainment.Outside)
                        {
                            cols.Add(new OrientedBox2D(new Point3d(bb.Min.X, bb.Min.Y, 0), Vector3d.XAxis, Vector3d.YAxis, w, d));
                        }
                    }
                }
            }
            return cols;
        }
    }
}
