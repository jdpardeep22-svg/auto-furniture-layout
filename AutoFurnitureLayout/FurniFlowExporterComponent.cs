using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Grasshopper.Kernel;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace FurniFlow
{
    public class FurniFlowExporterComponent : GH_Component
    {
        public FurniFlowExporterComponent()
            : base(
                "FurniFlow Export & Bake",
                "FF_Exp",
                "Generates a counted BOQ Furniture Schedule, exports Excel CSV & Revit JSON files, and bakes geometry to color-coded Rhino layers (FF_Rooms, FF_Furniture, FF_Openings, FF_Clearances, FF_FlowPaths).",
                "Architecture",
                "FurniFlow")
        {
        }

        public override Guid ComponentGuid => new Guid("F2C19B64-8E35-4A72-B61D-9A40E528C719");

        protected override Bitmap Icon => IconFactory.CreateExporterIcon();

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("RevitData", "RDat", "Connect FurniFlow -> RevitData to build BOQ & Revit export.", GH_ParamAccess.list);
            pManager[0].Optional = true;

            pManager.AddCurveParameter("Rooms", "R", "Optional: Connect FurniFlow -> Rooms for layered Rhino baking.", GH_ParamAccess.list);
            pManager[1].Optional = true;

            pManager.AddCurveParameter("Furniture", "F", "Optional: Connect FurniFlow -> Furniture for layered Rhino baking.", GH_ParamAccess.list);
            pManager[2].Optional = true;

            pManager.AddCurveParameter("Openings", "Opn", "Optional: Connect FurniFlow -> Openings (Doors/Windows) for layered Rhino baking.", GH_ParamAccess.list);
            pManager[3].Optional = true;

            pManager.AddCurveParameter("Clearances", "C", "Optional: Connect FurniFlow -> Clearances for layered Rhino baking.", GH_ParamAccess.list);
            pManager[4].Optional = true;

            pManager.AddCurveParameter("FlowPaths", "Flw", "Optional: Connect FurniFlow -> FlowPaths for layered Rhino baking.", GH_ParamAccess.list);
            pManager[5].Optional = true;

            pManager.AddTextParameter("ExportFolder", "Dir", "Optional folder path to save FurniFlow_BOQ_Schedule.csv & FurniFlow_Revit_Data.json (defaults to Desktop).", GH_ParamAccess.item, "");
            pManager[6].Optional = true;

            pManager.AddBooleanParameter("Export", "Exp", "Connect a Grasshopper Button to export Excel CSV + Revit JSON.", GH_ParamAccess.item, false);
            pManager[7].Optional = true;

            pManager.AddBooleanParameter("Bake", "Bake", "Connect a Grasshopper Button to bake geometry onto color-coded Rhino layers.", GH_ParamAccess.item, false);
            pManager[8].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("BOQ_Schedule", "BOQ", "Counted Bill of Quantities (Category | Family | Qty | Dimensions | Total Seats).", GH_ParamAccess.list);
            pManager.AddTextParameter("Status", "Log", "Export / Bake status messages.", GH_ParamAccess.list);
        }

        private class BoqRow
        {
            public string Category;
            public string Family;
            public string Size;
            public int Qty;
            public int TotalSeats;
            public HashSet<string> Rooms = new HashSet<string>();
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var revitData = new List<string>();
            var rooms = new List<Curve>();
            var furniture = new List<Curve>();
            var openings = new List<Curve>();
            var clearances = new List<Curve>();
            var flowPaths = new List<Curve>();
            string exportFolder = "";
            bool doExport = false;
            bool doBake = false;

            DA.GetDataList(0, revitData);
            DA.GetDataList(1, rooms);
            DA.GetDataList(2, furniture);
            DA.GetDataList(3, openings);
            DA.GetDataList(4, clearances);
            DA.GetDataList(5, flowPaths);
            DA.GetData(6, ref exportFolder);
            DA.GetData(7, ref doExport);
            DA.GetData(8, ref doBake);

            var boqMap = new Dictionary<string, BoqRow>(StringComparer.OrdinalIgnoreCase);
            var parsedRows = new List<string[]>();
            int grandTotalItems = 0;
            int grandTotalSeats = 0;

            foreach (string line in revitData)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = line.Split('|');
                if (parts.Length < 6) continue;
                parsedRows.Add(parts);

                string rm = parts[0].Trim();
                string cat = parts[1].Trim();
                string fam = parts[2].Trim();
                string size = $"{parts[3].Trim()}m x {parts[4].Trim()}m";
                int seats = (parts.Length >= 7 && int.TryParse(parts[6].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out int s)) ? s : 0;

                string key = $"{cat}|{fam}|{size}";
                if (!boqMap.TryGetValue(key, out BoqRow row))
                {
                    row = new BoqRow { Category = cat, Family = fam, Size = size };
                    boqMap[key] = row;
                }
                row.Qty++;
                row.TotalSeats += seats;
                row.Rooms.Add(rm);
                grandTotalItems++;
                grandTotalSeats += seats;
            }

            var outBoq = new List<string>
            {
                "Category | Revit Family | Qty | Size | Seats | Rooms"
            };

            foreach (BoqRow row in boqMap.Values.OrderBy(r => r.Category).ThenBy(r => r.Family))
            {
                outBoq.Add($"{row.Category} | {row.Family} | {row.Qty} | {row.Size} | {row.TotalSeats} | {string.Join(", ", row.Rooms)}");
            }
            outBoq.Add($"TOTAL: {grandTotalItems} Placed Units | {grandTotalSeats} Total Seats/Capacity");

            var status = new List<string>
            {
                $"BOQ Ready: {boqMap.Count} unique types, {grandTotalItems} units, {grandTotalSeats} seats."
            };

            if (doExport)
            {
                try
                {
                    string folder = string.IsNullOrWhiteSpace(exportFolder)
                        ? System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory)
                        : exportFolder.Trim().Trim('"');

                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string csvPath = Path.Combine(folder, "FurniFlow_BOQ_Schedule.csv");
                    var csv = new StringBuilder();
                    csv.AppendLine("Category,RevitFamily,Quantity,Dimensions,SeatCapacity,Rooms");
                    foreach (BoqRow row in boqMap.Values.OrderBy(r => r.Category).ThenBy(r => r.Family))
                    {
                        csv.AppendLine($"\"{row.Category}\",\"{row.Family}\",{row.Qty},\"{row.Size}\",{row.TotalSeats},\"{string.Join("; ", row.Rooms)}\"");
                    }
                    File.WriteAllText(csvPath, csv.ToString(), Encoding.UTF8);

                    string jsonPath = Path.Combine(folder, "FurniFlow_Revit_Data.json");
                    var json = new StringBuilder();
                    json.AppendLine("[");
                    for (int i = 0; i < parsedRows.Count; i++)
                    {
                        string[] p = parsedRows[i];
                        string comma = (i < parsedRows.Count - 1) ? "," : "";
                        int seats = (p.Length >= 7 && int.TryParse(p[6], NumberStyles.Any, CultureInfo.InvariantCulture, out int s)) ? s : 0;
                        string wNum = SafeJsonNum(p[3]);
                        string dNum = SafeJsonNum(p[4]);
                        string rNum = SafeJsonNum(p[5]);
                        json.AppendLine($"  {{\"room\":\"{Esc(p[0])}\",\"category\":\"{Esc(p[1])}\",\"family\":\"{Esc(p[2])}\",\"widthM\":{wNum},\"depthM\":{dNum},\"rotationDeg\":{rNum},\"seats\":{seats}}}{comma}");
                    }
                    json.AppendLine("]");
                    File.WriteAllText(jsonPath, json.ToString(), Encoding.UTF8);

                    status.Add($"[EXPORTED] CSV -> {csvPath}");
                    status.Add($"[EXPORTED] Revit JSON -> {jsonPath}");
                }
                catch (Exception ex)
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Export failed: {ex.Message}");
                    status.Add($"[ERROR] Export failed: {ex.Message}");
                }
            }

            if (doBake)
            {
                RhinoDoc doc = RhinoDoc.ActiveDoc;
                if (doc != null)
                {
                    int baked = 0;
                    baked += BakeCurvesToLayer(doc, rooms, "FF_Rooms", Color.FromArgb(30, 30, 30));
                    baked += BakeCurvesToLayer(doc, furniture, "FF_Furniture", Color.FromArgb(20, 95, 165));
                    baked += BakeCurvesToLayer(doc, openings, "FF_Openings", Color.FromArgb(15, 145, 175));
                    baked += BakeCurvesToLayer(doc, clearances, "FF_Clearances", Color.FromArgb(215, 85, 55));
                    baked += BakeCurvesToLayer(doc, flowPaths, "FF_FlowPaths", Color.FromArgb(45, 160, 85));
                    doc.Views.Redraw();
                    status.Add($"[BAKED] Added {baked} curves to Rhino layers (FF_Rooms, FF_Furniture, FF_Openings, FF_Clearances, FF_FlowPaths).");
                }
            }

            DA.SetDataList(0, outBoq);
            DA.SetDataList(1, status);
        }

        private static int BakeCurvesToLayer(RhinoDoc doc, List<Curve> curves, string layerName, Color color)
        {
            if (curves == null || curves.Count == 0) return 0;

            Layer layer = doc.Layers.FindName(layerName);
            int layerIdx = (layer != null) ? layer.Index : doc.Layers.Add(layerName, color);
            if (layerIdx < 0) return 0;

            var attr = new ObjectAttributes { LayerIndex = layerIdx };
            int count = 0;
            foreach (Curve c in curves)
            {
                if (c != null && doc.Objects.AddCurve(c, attr) != Guid.Empty)
                    count++;
            }
            return count;
        }

        private static string SafeJsonNum(string s)
        {
            string cleaned = (s ?? "0").Trim().Replace(',', '.');
            return double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out double d)
                ? d.ToString("0.##", CultureInfo.InvariantCulture)
                : "0";
        }

        private static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
