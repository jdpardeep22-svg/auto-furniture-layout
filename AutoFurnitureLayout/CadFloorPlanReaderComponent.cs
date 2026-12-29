using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Grasshopper.Kernel;
using Rhino;
using Rhino.DocObjects;
using Rhino.FileIO;
using Rhino.Geometry;

namespace FurniFlow
{
    /// <summary>
    /// Production-grade CAD Floor Plan Reader for Rhino Grasshopper.
    /// Reads .3DM (via File3dm), .DWG/.DXF (via OpenHeadless), Active Rhino Document,
    /// OR direct Grasshopper wall curves. Automatically:
    /// - Explodes nested AutoCAD block instances recursively
    /// - Reconstructs closed room polygons even from OPEN AutoCAD wall lines using CreateBooleanRegions + door-gap bridging
    /// - Pairs room polygons with Text / TextDot room labels (using visual bounding-box centers)
    /// - Clusters multi-line CAD door/window blocks into clean single openings
    /// - Skips baked FF_* layers so there is never a feedback loop
    /// </summary>
    public class CadFloorPlanReaderComponent : GH_Component
    {
        public CadFloorPlanReaderComponent()
            : base(
                "FurniFlow CAD Reader",
                "FF_CAD",
                "Imports a floor plan from a CAD file (.dwg/.dxf/.3dm) or the active Rhino document — extracts Rooms (even from open wall lines!), Room Tags, Doors, Windows, and Columns automatically.",
                "Architecture",
                "FurniFlow")
        {
        }

        public override Guid ComponentGuid => new Guid("D4E81A53-2F90-4C17-A8B2-71F9E3C64B11");

        protected override Bitmap Icon => IconFactory.CreateCadReaderIcon();

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("FilePath", "Path", "Optional path to a .dwg, .dxf, or .3dm CAD file. Leave blank to read directly from the open Rhino document!", GH_ParamAccess.item, "");
            pManager[0].Optional = true;

            pManager.AddTextParameter("RoomLayer", "RLyr", "Keywords for Room/Wall layers (default: room,boundary,area,space,zone,wall).", GH_ParamAccess.item, "room,boundary,area,space,zone,wall");
            pManager[1].Optional = true;

            pManager.AddTextParameter("DoorLayer", "DLyr", "Keywords for Door layers (default: door,entry).", GH_ParamAccess.item, "door,entry");
            pManager[2].Optional = true;

            pManager.AddTextParameter("WindowLayer", "WLyr", "Keywords for Window layers (default: win,glaz,vent).", GH_ParamAccess.item, "win,glaz,vent");
            pManager[3].Optional = true;

            pManager.AddTextParameter("ColumnLayer", "CLyr", "Keywords for Column/Shaft layers (default: col,pillar,struct,shaft).", GH_ParamAccess.item, "col,pillar,struct,shaft");
            pManager[4].Optional = true;

            pManager.AddBooleanParameter("Refresh", "Ref", "Attach a Grasshopper Button to re-scan the CAD file or active Rhino document after edits.", GH_ParamAccess.item, false);
            pManager[5].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Boundaries", "B", "Detected closed room boundary curves -> wire straight into FurniFlow Boundaries.", GH_ParamAccess.list);
            pManager.AddTextParameter("RoomNames", "N", "Matched room tag names (Bedroom, Office, Meeting Room, etc.) -> wire straight into FurniFlow RoomNames.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Doors", "D", "Clustered door opening curves/points -> wire straight into FurniFlow Doors.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Windows", "Win", "Clustered window opening curves/points -> wire straight into FurniFlow Windows.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Columns", "Col", "Detected column/shaft curves -> wire straight into FurniFlow Columns.", GH_ParamAccess.list);
            pManager.AddTextParameter("Summary", "Info", "Import diagnostic summary (source, units, rooms, matched tags, openings).", GH_ParamAccess.list);
        }

        private class ExtractedTag
        {
            public string RawText;
            public string CleanName;
            public Point3d Position;
            public bool IsKnownRoomWord;
        }

        private class CandidateRoom
        {
            public Curve Curve;
            public double AreaM2;
            public bool OnExplicitRoomLayer;
            public Point3d TestPoint;
            public string MatchedName;
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string filePath = "";
            string roomKeysRaw = "room,boundary,area,space,zone,wall";
            string doorKeysRaw = "door,entry";
            string winKeysRaw = "win,glaz,vent";
            string colKeysRaw = "col,pillar,struct,shaft";
            bool refresh = false;

            DA.GetData(0, ref filePath);
            DA.GetData(1, ref roomKeysRaw);
            DA.GetData(2, ref doorKeysRaw);
            DA.GetData(3, ref winKeysRaw);
            DA.GetData(4, ref colKeysRaw);
            DA.GetData(5, ref refresh);

            string[] allRoomWallKeys = SplitKeywords(roomKeysRaw);
            string[] explicitRoomKeys = allRoomWallKeys.Where(k => !k.Contains("wall")).ToArray();
            string[] wallKeys = allRoomWallKeys.Where(k => k.Contains("wall")).ToArray();
            if (wallKeys.Length == 0) wallKeys = new[] { "wall" };
            string[] doorKeys = SplitKeywords(doorKeysRaw);
            string[] winKeys = SplitKeywords(winKeysRaw);
            string[] colKeys = SplitKeywords(colKeysRaw);

            var outBoundaries = new List<Curve>();
            var outRoomNames = new List<string>();
            var outDoors = new List<GeometryBase>();
            var outWindows = new List<GeometryBase>();
            var outColumns = new List<GeometryBase>();
            var outSummary = new List<string>();

            RhinoDoc activeDoc = RhinoDoc.ActiveDoc;
            UnitSystem targetUnit = (activeDoc != null && activeDoc.ModelUnitSystem != UnitSystem.None && activeDoc.ModelUnitSystem != UnitSystem.Unset)
                ? activeDoc.ModelUnitSystem
                : UnitSystem.Millimeters;

            var candidateRooms = new List<CandidateRoom>();
            var openWallCurves = new List<Curve>();
            var doorBridgeLines = new List<Curve>();
            var tags = new List<ExtractedTag>();
            var rawDoorGeoms = new List<GeometryBase>();
            var rawWinGeoms = new List<GeometryBase>();
            var rawColGeoms = new List<GeometryBase>();

            string sourceLabel = "Active Rhino Document";
            UnitSystem srcUnit = targetUnit;

            try
            {
                double toMeters = RhinoMath.UnitScale(targetUnit, UnitSystem.Meters);

                if (!string.IsNullOrWhiteSpace(filePath))
                {
                    string cleanPath = filePath.Trim().Trim('"');
                    if (!File.Exists(cleanPath))
                    {
                        AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"CAD file not found: {cleanPath}");
                        outSummary.Add($"ERROR: File not found -> {cleanPath}");
                        SetOutputs(DA, outBoundaries, outRoomNames, outDoors, outWindows, outColumns, outSummary);
                        return;
                    }

                    sourceLabel = Path.GetFileName(cleanPath);
                    string ext = Path.GetExtension(cleanPath).ToLowerInvariant();

                    if (ext == ".3dm")
                    {
                        // Crash-free File3dm reader (never touches headless RhinoDoc)
                        using (File3dm f3dm = File3dm.Read(cleanPath))
                        {
                            if (f3dm == null)
                            {
                                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Could not read 3DM file: {sourceLabel}");
                                outSummary.Add($"ERROR: Could not read {sourceLabel}");
                                SetOutputs(DA, outBoundaries, outRoomNames, outDoors, outWindows, outColumns, outSummary);
                                return;
                            }

                            srcUnit = f3dm.Settings.ModelUnitSystem;
                            if (srcUnit == UnitSystem.None || srcUnit == UnitSystem.Unset) srcUnit = targetUnit;
                            double toTarget = RhinoMath.UnitScale(srcUnit, targetUnit);
                            Transform scaleX = Math.Abs(toTarget - 1.0) > 1e-6 ? Transform.Scale(Point3d.Origin, toTarget) : Transform.Identity;

                            foreach (File3dmObject fobj in f3dm.Objects)
                            {
                                if (fobj == null || !fobj.Attributes.Visible) continue;
                                Layer lyrObj = f3dm.AllLayers.FindIndex(fobj.Attributes.LayerIndex);
                                string lyrPath = lyrObj?.FullPath ?? lyrObj?.Name ?? "";
                                if (IsFurniFlowBakedLayer(lyrPath)) continue;

                                ClassifyGeometry(fobj.Geometry, lyrPath, scaleX, toMeters,
                                    explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                                    candidateRooms, openWallCurves, doorBridgeLines, tags,
                                    rawDoorGeoms, rawWinGeoms, rawColGeoms);
                            }
                        }
                    }
                    else
                    {
                        // DWG / DXF / other CAD formats: OpenHeadless first, fallback to CreateHeadless+Import
                        RhinoDoc headDoc = null;
                        try
                        {
                            headDoc = RhinoDoc.OpenHeadless(cleanPath);
                            if (headDoc == null)
                            {
                                headDoc = RhinoDoc.CreateHeadless(null);
                                if (headDoc != null && !headDoc.Import(cleanPath))
                                {
                                    headDoc.Dispose();
                                    headDoc = null;
                                }
                            }

                            if (headDoc == null)
                            {
                                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Could not import CAD file '{sourceLabel}'. Open or Import it in Rhino directly and leave FilePath blank!");
                                outSummary.Add($"ERROR: Could not import {sourceLabel}. Tip: File -> Import in Rhino, then leave FilePath empty.");
                                SetOutputs(DA, outBoundaries, outRoomNames, outDoors, outWindows, outColumns, outSummary);
                                return;
                            }

                            srcUnit = headDoc.ModelUnitSystem;
                            if (srcUnit == UnitSystem.None || srcUnit == UnitSystem.Unset)
                                srcUnit = SmartGuessUnitFromDoc(headDoc, targetUnit);

                            double toTarget = RhinoMath.UnitScale(srcUnit, targetUnit);
                            Transform scaleX = Math.Abs(toTarget - 1.0) > 1e-6 ? Transform.Scale(Point3d.Origin, toTarget) : Transform.Identity;

                            ScanRhinoDoc(headDoc, scaleX, toMeters,
                                explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                                candidateRooms, openWallCurves, doorBridgeLines, tags,
                                rawDoorGeoms, rawWinGeoms, rawColGeoms);
                        }
                        finally
                        {
                            if (headDoc != null) headDoc.Dispose();
                        }
                    }
                }
                else
                {
                    if (activeDoc == null)
                    {
                        AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No active Rhino document found.");
                        return;
                    }

                    srcUnit = activeDoc.ModelUnitSystem;
                    if (srcUnit == UnitSystem.None || srcUnit == UnitSystem.Unset) srcUnit = targetUnit;

                    ScanRhinoDoc(activeDoc, Transform.Identity, toMeters,
                        explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                        candidateRooms, openWallCurves, doorBridgeLines, tags,
                        rawDoorGeoms, rawWinGeoms, rawColGeoms);
                }

                // =====================================================================
                // ROOM EXTRACTION PIPELINE (Closed Polygons + Open-Wall Boolean Regions!)
                // =====================================================================
                var explicitLayerRooms = candidateRooms.Where(r => r.OnExplicitRoomLayer).ToList();
                List<CandidateRoom> workingRooms = explicitLayerRooms.Count > 0
                    ? explicitLayerRooms
                    : candidateRooms.Where(r => r.AreaM2 >= 2.0 && r.AreaM2 <= 1800.0).ToList();

                // If NO closed rooms were found (classic AutoCAD open-wall floor plan!), reconstruct rooms from open walls!
                bool usedBooleanRegions = false;
                if (workingRooms.Count == 0 && openWallCurves.Count >= 3)
                {
                    double joinTolDoc = 0.05 / Math.Max(toMeters, 1e-6); // 50mm CAD gap tolerance
                    var regionInput = new List<Curve>(openWallCurves);
                    regionInput.AddRange(doorBridgeLines);

                    // Try point-guided BooleanRegions first if room text tags exist (ultra-clean!)
                    CurveBooleanRegions regions = null;
                    if (tags.Count > 0)
                    {
                        regions = Curve.CreateBooleanRegions(
                            regionInput, Plane.WorldXY, tags.Select(t => t.Position), false, joinTolDoc);
                    }
                    if (regions == null || regions.RegionCount == 0)
                    {
                        regions = Curve.CreateBooleanRegions(regionInput, Plane.WorldXY, false, joinTolDoc);
                    }

                    if (regions != null && regions.RegionCount > 0)
                    {
                        usedBooleanRegions = true;
                        for (int ri = 0; ri < regions.RegionCount; ri++)
                        {
                            Curve[] rCrvs = regions.RegionCurves(ri);
                            if (rCrvs == null || rCrvs.Length == 0) continue;
                            Curve outerLoop = rCrvs.OrderByDescending(c =>
                            {
                                var a = AreaMassProperties.Compute(c);
                                return a != null ? a.Area : 0.0;
                            }).First();

                            var amp = AreaMassProperties.Compute(outerLoop);
                            if (amp == null) continue;
                            double areaM2 = amp.Area * toMeters * toMeters;
                            if (areaM2 >= 2.0 && areaM2 <= 1800.0)
                            {
                                workingRooms.Add(new CandidateRoom
                                {
                                    Curve = outerLoop,
                                    AreaM2 = areaM2,
                                    OnExplicitRoomLayer = false,
                                    TestPoint = FindInteriorTestPoint(outerLoop, amp.Centroid)
                                });
                            }
                        }
                    }

                    // Fallback: simple Curve.JoinCurves on open walls
                    if (workingRooms.Count == 0)
                    {
                        Curve[] joined = Curve.JoinCurves(openWallCurves, joinTolDoc);
                        if (joined != null)
                        {
                            foreach (Curve jc in joined)
                            {
                                if (jc == null || !jc.IsClosed) continue;
                                var amp = AreaMassProperties.Compute(jc);
                                if (amp == null) continue;
                                double areaM2 = amp.Area * toMeters * toMeters;
                                if (areaM2 >= 2.0 && areaM2 <= 1800.0)
                                {
                                    workingRooms.Add(new CandidateRoom
                                    {
                                        Curve = jc,
                                        AreaM2 = areaM2,
                                        OnExplicitRoomLayer = false,
                                        TestPoint = FindInteriorTestPoint(jc, amp.Centroid)
                                    });
                                }
                            }
                        }
                    }
                }

                // Pair every candidate room with interior Text/TextDot room tags
                foreach (CandidateRoom room in workingRooms)
                {
                    var insideTags = tags
                        .Where(t => room.Curve.Contains(t.Position, Plane.WorldXY, 0.05) != PointContainment.Outside)
                        .OrderByDescending(t => t.IsKnownRoomWord ? 1 : 0)
                        .ToList();

                    if (insideTags.Count > 0)
                        room.MatchedName = insideTags[0].CleanName;
                }

                // When not using explicit room layers, prioritize tagged rooms so random closed CAD rectangles aren't treated as rooms
                if (explicitLayerRooms.Count == 0 && !usedBooleanRegions)
                {
                    var taggedRooms = workingRooms.Where(r => !string.IsNullOrEmpty(r.MatchedName)).ToList();
                    if (taggedRooms.Count > 0)
                        workingRooms = taggedRooms;
                }

                // Strip outer building envelope curves that strictly enclose 2+ inner rooms
                var finalRooms = new List<CandidateRoom>();
                foreach (CandidateRoom r in workingRooms.OrderBy(x => x.AreaM2))
                {
                    int enclosedCount = 0;
                    foreach (CandidateRoom other in workingRooms)
                    {
                        if (ReferenceEquals(r, other)) continue;
                        if (other.AreaM2 < r.AreaM2 * 0.90 &&
                            r.Curve.Contains(other.TestPoint, Plane.WorldXY, 0.05) == PointContainment.Inside)
                        {
                            enclosedCount++;
                        }
                    }
                    if (enclosedCount < 2)
                        finalRooms.Add(r);
                }

                // Deduplicate identical overlapping room boundaries
                var uniqueRooms = new List<CandidateRoom>();
                foreach (CandidateRoom r in finalRooms)
                {
                    bool dup = false;
                    foreach (CandidateRoom u in uniqueRooms)
                    {
                        if (Math.Abs(u.AreaM2 - r.AreaM2) < 0.15 && u.TestPoint.DistanceTo(r.TestPoint) * toMeters < 0.40)
                        {
                            dup = true; break;
                        }
                    }
                    if (!dup) uniqueRooms.Add(r);
                }

                for (int i = 0; i < uniqueRooms.Count; i++)
                {
                    outBoundaries.Add(uniqueRooms[i].Curve);
                    string nm = !string.IsNullOrEmpty(uniqueRooms[i].MatchedName)
                        ? uniqueRooms[i].MatchedName
                        : $"Room {i + 1}";
                    outRoomNames.Add(nm);
                }

                // Cluster multi-line CAD door & window blocks into clean single openings!
                double clusterDistDoc = 0.80 / Math.Max(toMeters, 1e-6);
                outDoors.AddRange(ClusterOpenings(rawDoorGeoms, clusterDistDoc, toMeters, isDoor: true));
                outWindows.AddRange(ClusterOpenings(rawWinGeoms, clusterDistDoc, toMeters, isDoor: false));
                outColumns.AddRange(rawColGeoms);

                outSummary.Add($"Source: {sourceLabel} (Units: {srcUnit} -> {targetUnit})");
                outSummary.Add($"Detected Rooms: {outBoundaries.Count} | Matched Tags: {uniqueRooms.Count(r => !string.IsNullOrEmpty(r.MatchedName))}{(usedBooleanRegions ? " (Auto-Reconstructed from Open Walls!)" : "")}");
                outSummary.Add($"Detected Openings: {outDoors.Count} Doors, {outWindows.Count} Windows, {outColumns.Count} Columns");
                if (outBoundaries.Count == 0)
                    outSummary.Add("TIP: Draw closed room curves on a 'Room' layer (or open walls on a 'Wall' layer with Room Text inside each room).");
            }
            catch (Exception ex)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"CAD Reader error: {ex.Message}");
                outSummary.Add($"ERROR: {ex.Message}");
            }

            SetOutputs(DA, outBoundaries, outRoomNames, outDoors, outWindows, outColumns, outSummary);
        }

        private static void ScanRhinoDoc(
            RhinoDoc doc, Transform rootScale, double toMeters,
            string[] explicitRoomKeys, string[] wallKeys, string[] doorKeys, string[] winKeys, string[] colKeys,
            List<CandidateRoom> candidateRooms, List<Curve> openWallCurves, List<Curve> doorBridgeLines,
            List<ExtractedTag> tags, List<GeometryBase> doors, List<GeometryBase> windows, List<GeometryBase> columns)
        {
            foreach (RhinoObject obj in doc.Objects)
            {
                if (obj == null || obj.IsHidden || obj.IsDeleted) continue;
                string layerPath = GetLayerName(doc, obj.Attributes.LayerIndex);
                if (IsFurniFlowBakedLayer(layerPath)) continue;

                if (obj is InstanceObject instObj)
                {
                    ScanInstanceRecursive(doc, instObj, rootScale, layerPath, toMeters, 0,
                        explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                        candidateRooms, openWallCurves, doorBridgeLines, tags, doors, windows, columns);
                    continue;
                }

                ClassifyGeometry(obj.Geometry, layerPath, rootScale, toMeters,
                    explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                    candidateRooms, openWallCurves, doorBridgeLines, tags, doors, windows, columns);
            }
        }

        private static void ScanInstanceRecursive(
            RhinoDoc doc, InstanceObject instObj, Transform parentXform, string parentLayer, double toMeters, int depth,
            string[] explicitRoomKeys, string[] wallKeys, string[] doorKeys, string[] winKeys, string[] colKeys,
            List<CandidateRoom> candidateRooms, List<Curve> openWallCurves, List<Curve> doorBridgeLines,
            List<ExtractedTag> tags, List<GeometryBase> doors, List<GeometryBase> windows, List<GeometryBase> columns)
        {
            if (instObj == null || depth > 5) return;
            InstanceDefinition idef = instObj.InstanceDefinition;
            if (idef == null) return;

            Transform combined = parentXform * instObj.InstanceXform;
            string blockName = (idef.Name ?? "").ToLowerInvariant();
            RhinoObject[] defObjs = idef.GetObjects();
            if (defObjs == null) return;

            foreach (RhinoObject sub in defObjs)
            {
                if (sub == null || sub.IsHidden || sub.IsDeleted) continue;
                string subLayer = GetLayerName(doc, sub.Attributes.LayerIndex);
                string effectiveLayer = $"{parentLayer}::{subLayer}::{blockName}";

                if (sub is InstanceObject nestedInst)
                {
                    ScanInstanceRecursive(doc, nestedInst, combined, effectiveLayer, toMeters, depth + 1,
                        explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                        candidateRooms, openWallCurves, doorBridgeLines, tags, doors, windows, columns);
                    continue;
                }

                ClassifyGeometry(sub.Geometry, effectiveLayer, combined, toMeters,
                    explicitRoomKeys, wallKeys, doorKeys, winKeys, colKeys,
                    candidateRooms, openWallCurves, doorBridgeLines, tags, doors, windows, columns);
            }
        }

        private static void ClassifyGeometry(
            GeometryBase geom, string layerPath, Transform xform, double toMeters,
            string[] explicitRoomKeys, string[] wallKeys, string[] doorKeys, string[] winKeys, string[] colKeys,
            List<CandidateRoom> candidateRooms, List<Curve> openWallCurves, List<Curve> doorBridgeLines,
            List<ExtractedTag> tags, List<GeometryBase> doors, List<GeometryBase> windows, List<GeometryBase> columns)
        {
            if (geom == null) return;
            string lyr = (layerPath ?? "").ToLowerInvariant();

            // 1. TextEntity / TextDot room labels (uses VISUAL BoundingBox center so left-aligned CAD text lands inside the room!)
            if (geom is TextEntity te)
            {
                string raw = te.PlainText ?? "";
                BoundingBox tbb = te.GetBoundingBox(true);
                Point3d pos = tbb.IsValid ? tbb.Center : te.Plane.Origin;
                pos.Transform(xform);
                pos.Z = 0;
                TryAddTag(raw, pos, tags);
                return;
            }
            if (geom is TextDot td)
            {
                string raw = td.Text ?? "";
                Point3d pos = td.Point;
                pos.Transform(xform);
                pos.Z = 0;
                TryAddTag(raw, pos, tags);
                return;
            }

            // 2. Curves
            if (geom is Curve crv)
            {
                Curve copy = crv.DuplicateCurve();
                copy.Transform(xform);
                copy = Curve.ProjectToPlane(copy, Plane.WorldXY);
                if (copy == null) return;

                double lenM = copy.GetLength() * toMeters;
                if (lenM < 0.18) return;

                bool isDoorLayer = MatchesAny(lyr, doorKeys);
                bool isWinLayer = MatchesAny(lyr, winKeys);
                bool isColLayer = MatchesAny(lyr, colKeys);
                bool isExplicitRoom = MatchesAny(lyr, explicitRoomKeys);
                bool isWallLayer = MatchesAny(lyr, wallKeys);

                if (isDoorLayer)
                {
                    doors.Add(copy);
                    // Also record door chord line so open-wall BooleanRegions can seal doorways cleanly!
                    if (!copy.IsClosed && copy.TryGetArc(out Arc dArc, 0.05))
                    {
                        doorBridgeLines.Add(new LineCurve(dArc.Center, dArc.StartPoint));
                        doorBridgeLines.Add(new LineCurve(dArc.Center, dArc.EndPoint));
                    }
                    else if (!copy.IsClosed && lenM >= 0.60 && lenM <= 2.40)
                    {
                        doorBridgeLines.Add(new LineCurve(copy.PointAtStart, copy.PointAtEnd));
                    }
                    return;
                }

                if (isWinLayer)
                {
                    windows.Add(copy);
                    if (lenM >= 0.45 && lenM <= 5.0)
                        doorBridgeLines.Add(new LineCurve(copy.PointAtStart, copy.PointAtEnd));
                    return;
                }

                if (isColLayer)
                {
                    columns.Add(copy);
                    return;
                }

                // Auto-detect classic 90-degree CAD Door Swing Arcs even on layer "0" / generic layers!
                if (!copy.IsClosed && copy.TryGetArc(out Arc arc, 0.05))
                {
                    double rM = arc.Radius * toMeters;
                    double deg = arc.AngleDegrees;
                    if (rM >= 0.65 && rM <= 1.60 && deg >= 75.0 && deg <= 105.0)
                    {
                        Point3d mid = (arc.Center + arc.StartPoint) * 0.5;
                        doors.Add(new Rhino.Geometry.Point(mid));
                        doorBridgeLines.Add(new LineCurve(arc.Center, arc.StartPoint));
                        doorBridgeLines.Add(new LineCurve(arc.Center, arc.EndPoint));
                        return;
                    }
                }

                if (copy.IsClosed && copy.IsPlanar())
                {
                    AreaMassProperties amp = AreaMassProperties.Compute(copy);
                    if (amp == null) return;
                    double areaM2 = amp.Area * toMeters * toMeters;

                    if (areaM2 >= 1.8 && areaM2 <= 2500.0)
                    {
                        candidateRooms.Add(new CandidateRoom
                        {
                            Curve = copy,
                            AreaM2 = areaM2,
                            OnExplicitRoomLayer = isExplicitRoom,
                            TestPoint = FindInteriorTestPoint(copy, amp.Centroid)
                        });
                    }
                    else if (isWallLayer && lenM >= 0.50)
                    {
                        // Closed double-line wall outline in AutoCAD! Feed into wall curves for BooleanRegions!
                        openWallCurves.Add(copy);
                    }
                }
                else
                {
                    // Open curve: keep if on wall/room layer OR long enough to be a structural wall (>= 0.60m)
                    if (isWallLayer || isExplicitRoom || lenM >= 0.60)
                        openWallCurves.Add(copy);
                }
                return;
            }

            // 3. Points on Door / Window / Column layers
            if (geom is Rhino.Geometry.Point ptObj)
            {
                Point3d p = ptObj.Location;
                p.Transform(xform);
                p.Z = 0;
                if (MatchesAny(lyr, doorKeys)) doors.Add(new Rhino.Geometry.Point(p));
                else if (MatchesAny(lyr, winKeys)) windows.Add(new Rhino.Geometry.Point(p));
                else if (MatchesAny(lyr, colKeys)) columns.Add(new Rhino.Geometry.Point(p));
            }
        }

        /// <summary>
        /// Merges multi-line CAD door/window block fragments within clusterDistDoc into ONE clean opening curve/point.
        /// </summary>
        private static List<GeometryBase> ClusterOpenings(List<GeometryBase> raw, double clusterDistDoc, double toMeters, bool isDoor)
        {
            var clustered = new List<GeometryBase>();
            if (raw == null || raw.Count == 0) return clustered;

            var clusters = new List<List<GeometryBase>>();
            var centers = new List<Point3d>();

            foreach (GeometryBase g in raw)
            {
                if (g == null) continue;
                BoundingBox bb = g.GetBoundingBox(true);
                if (!bb.IsValid) continue;
                Point3d c = new Point3d(bb.Center.X, bb.Center.Y, 0);

                int found = -1;
                for (int i = 0; i < centers.Count; i++)
                {
                    if (centers[i].DistanceTo(c) <= clusterDistDoc)
                    {
                        found = i;
                        break;
                    }
                }

                if (found >= 0)
                {
                    clusters[found].Add(g);
                }
                else
                {
                    clusters.Add(new List<GeometryBase> { g });
                    centers.Add(c);
                }
            }

            foreach (List<GeometryBase> group in clusters)
            {
                BoundingBox grpBb = BoundingBox.Empty;
                foreach (GeometryBase g in group) grpBb.Union(g.GetBoundingBox(true));
                if (!grpBb.IsValid) continue;

                double dx = grpBb.Max.X - grpBb.Min.X;
                double dy = grpBb.Max.Y - grpBb.Min.Y;
                double spanM = Math.Max(dx, dy) * toMeters;

                Point3d center = new Point3d(grpBb.Center.X, grpBb.Center.Y, 0);
                double maxAllowedM = isDoor ? 2.40 : 5.00;
                if (spanM >= 0.45 && spanM <= maxAllowedM)
                {
                    // Represent the clustered block as ONE clean line spanning its true width along its dominant axis
                    if (dx >= dy)
                        clustered.Add(new LineCurve(new Point3d(grpBb.Min.X, center.Y, 0), new Point3d(grpBb.Max.X, center.Y, 0)));
                    else
                        clustered.Add(new LineCurve(new Point3d(center.X, grpBb.Min.Y, 0), new Point3d(center.X, grpBb.Max.Y, 0)));
                }
                else
                {
                    clustered.Add(new Rhino.Geometry.Point(center));
                }
            }

            return clustered;
        }

        private static UnitSystem SmartGuessUnitFromDoc(RhinoDoc doc, UnitSystem fallback)
        {
            BoundingBox bb = BoundingBox.Empty;
            int count = 0;
            foreach (RhinoObject obj in doc.Objects)
            {
                if (obj?.Geometry == null) continue;
                bb.Union(obj.Geometry.GetBoundingBox(false));
                if (++count > 200) break;
            }
            if (!bb.IsValid) return fallback;
            double span = Math.Max(bb.Max.X - bb.Min.X, bb.Max.Y - bb.Min.Y);
            if (span >= 1500.0) return UnitSystem.Millimeters;
            if (span >= 200.0) return UnitSystem.Centimeters;
            if (span >= 2.0) return UnitSystem.Meters;
            return fallback;
        }

        private static bool IsFurniFlowBakedLayer(string layerPath)
        {
            if (string.IsNullOrEmpty(layerPath)) return false;
            string l = layerPath.ToLowerInvariant();
            return l.Contains("ff_rooms") || l.Contains("ff_furniture") || l.Contains("ff_openings") ||
                   l.Contains("ff_clearances") || l.Contains("ff_flowpaths");
        }

        private static void SetOutputs(
            IGH_DataAccess DA,
            List<Curve> b, List<string> n, List<GeometryBase> d, List<GeometryBase> w, List<GeometryBase> c, List<string> s)
        {
            DA.SetDataList(0, b);
            DA.SetDataList(1, n);
            DA.SetDataList(2, d);
            DA.SetDataList(3, w);
            DA.SetDataList(4, c);
            DA.SetDataList(5, s);
        }

        private static void TryAddTag(string raw, Point3d pos, List<ExtractedTag> tags)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string chosen = "";
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (Regex.IsMatch(trimmed, @"^[\d\.\-\'""\s×xX]+(mm|cm|m|ft|sq\.?m|sq\.?ft|m2)?$", RegexOptions.IgnoreCase))
                    continue;
                if (trimmed.Length >= 2)
                {
                    chosen = trimmed;
                    break;
                }
            }
            if (string.IsNullOrEmpty(chosen)) return;

            string lower = chosen.ToLowerInvariant();
            bool known = lower.Contains("bed") || lower.Contains("living") || lower.Contains("hall") ||
                         lower.Contains("dining") || lower.Contains("kitchen") || lower.Contains("bath") ||
                         lower.Contains("toilet") || lower.Contains("wc") || lower.Contains("study") ||
                         lower.Contains("office") || lower.Contains("cabin") || lower.Contains("meeting") ||
                         lower.Contains("conference") || lower.Contains("reception") || lower.Contains("lobby") ||
                         lower.Contains("library") || lower.Contains("auditorium") || lower.Contains("pantry") ||
                         lower.Contains("balcony") || lower.Contains("washroom") || lower.Contains("restroom");

            tags.Add(new ExtractedTag
            {
                RawText = raw,
                CleanName = chosen,
                Position = pos,
                IsKnownRoomWord = known
            });
        }

        private static Point3d FindInteriorTestPoint(Curve c, Point3d centroid)
        {
            Point3d p0 = new Point3d(centroid.X, centroid.Y, 0);
            if (c.Contains(p0, Plane.WorldXY, 0.01) == PointContainment.Inside) return p0;
            BoundingBox bb = c.GetBoundingBox(true);
            for (int ix = 1; ix <= 5; ix++)
            {
                for (int iy = 1; iy <= 5; iy++)
                {
                    Point3d p = new Point3d(
                        bb.Min.X + (bb.Max.X - bb.Min.X) * (ix / 6.0),
                        bb.Min.Y + (bb.Max.Y - bb.Min.Y) * (iy / 6.0), 0);
                    if (c.Contains(p, Plane.WorldXY, 0.01) == PointContainment.Inside) return p;
                }
            }
            return p0;
        }

        private static string GetLayerName(RhinoDoc doc, int layerIndex)
        {
            if (doc == null || layerIndex < 0 || layerIndex >= doc.Layers.Count) return "";
            return doc.Layers[layerIndex]?.FullPath ?? doc.Layers[layerIndex]?.Name ?? "";
        }

        private static string[] SplitKeywords(string raw)
        {
            return (raw ?? "")
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim().ToLowerInvariant())
                .Where(s => s.Length > 0)
                .ToArray();
        }

        private static bool MatchesAny(string text, string[] keys)
        {
            foreach (string k in keys)
            {
                if (text.Contains(k)) return true;
            }
            return false;
        }
    }
}
