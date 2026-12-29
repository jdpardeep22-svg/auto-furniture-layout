using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Grasshopper.Kernel;

namespace FurniFlow
{
    public class FurnitureOptionsComponent : GH_Component
    {
        public FurnitureOptionsComponent()
            : base(
                "FurniFlow Options",
                "FF_Opt",
                "Interactive Furniture Typology selector (L-Sofa, 3+2 Sofa, 3+1+1, U-Sofa, Twin Beds, Round Dining, Office Pods, Conference U-Shape, Auditorium Aisles, etc.). Wire output to FurniFlow -> FurnOptions.",
                "Architecture",
                "FurniFlow")
        {
        }

        public override Guid ComponentGuid => new Guid("E7B34C92-1A6D-4F08-9C51-6D2E8F43A205");

        protected override Bitmap Icon => IconFactory.CreateOptionsIcon();

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("SofaType", "Sofa", "0=Auto | 1=L-Sofa | 2=3+2 Sofa | 3=3+1+1 Sofa | 4=U-Sofa | 5=Compact Single (accepts integer/float slider or name).", GH_ParamAccess.item, "0");
            pManager[0].Optional = true;

            pManager.AddTextParameter("BedType", "Bed", "0=Auto | 1=King | 2=Queen | 3=Single | 4=Twin Beds.", GH_ParamAccess.item, "0");
            pManager[1].Optional = true;

            pManager.AddTextParameter("DiningType", "Din", "0=Auto | 1=4-Seater Rect | 2=6-Seater Rect | 3=8-Seater Rect | 4=Round 4P | 5=Round 6P.", GH_ParamAccess.item, "0");
            pManager[2].Optional = true;

            pManager.AddTextParameter("KitchenType", "Kit", "0=Auto | 1=Straight | 2=L-Shape | 3=Parallel | 4=Island.", GH_ParamAccess.item, "0");
            pManager[3].Optional = true;

            pManager.AddTextParameter("OfficeType", "Off", "0=Auto | 1=Bench Pods | 2=Linear Rows | 3=Executive Cabin.", GH_ParamAccess.item, "0");
            pManager[4].Optional = true;

            pManager.AddTextParameter("MeetingType", "Mtg", "0=Auto | 1=Boardroom Rect | 2=Oval | 3=U-Shape.", GH_ParamAccess.item, "0");
            pManager[5].Optional = true;

            pManager.AddTextParameter("LibraryType", "Lib", "0=Auto | 1=Stacks + Reading | 2=Reading Hall | 3=Archive Stacks.", GH_ParamAccess.item, "0");
            pManager[6].Optional = true;

            pManager.AddTextParameter("AuditType", "Aud", "0=Auto | 1=Center Aisle | 2=Twin Side Aisles | 3=Classroom Tables.", GH_ParamAccess.item, "0");
            pManager[7].Optional = true;

            pManager.AddTextParameter("WardrobeBath", "Ext", "0=Auto | 1=Sliding Wardrobe | 2=Bathtub | 3=Shower | 4=Commercial Multi-Stall | 5=No Desk | 6=Add Dining.", GH_ParamAccess.item, "0");
            pManager[8].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("FurnOptions", "Ovr", "Connect directly to FurniFlow -> FurnOptions.", GH_ParamAccess.list);
            pManager.AddTextParameter("ActivePreset", "Info", "Human-readable summary of your active furniture typology choices.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string sSofa = "0", sBed = "0", sDin = "0", sKit = "0", sOff = "0", sMtg = "0", sLib = "0", sAud = "0", sExt = "0";
            DA.GetData(0, ref sSofa);
            DA.GetData(1, ref sBed);
            DA.GetData(2, ref sDin);
            DA.GetData(3, ref sKit);
            DA.GetData(4, ref sOff);
            DA.GetData(5, ref sMtg);
            DA.GetData(6, ref sLib);
            DA.GetData(7, ref sAud);
            DA.GetData(8, ref sExt);

            var options = new List<string>();
            var summary = new List<string>();

            AddMapped(sSofa, new[] { "Auto", "L-Sofa", "3+2 Sofa", "3+1+1 Sofa", "U-Sofa", "CompactSofa" }, "Sofa", options, summary);
            AddMapped(sBed, new[] { "Auto", "KingBed", "QueenBed", "SingleBed", "TwinBeds" }, "Bed", options, summary);
            AddMapped(sDin, new[] { "Auto", "4Seater", "6Seater", "8Seater", "Round4", "Round6" }, "Dining", options, summary);
            AddMapped(sKit, new[] { "Auto", "StraightKitchen", "LKitchen", "ParallelKitchen", "IslandKitchen" }, "Kitchen", options, summary);
            AddMapped(sOff, new[] { "Auto", "BenchPods", "LinearRows", "ExecutiveCabin" }, "Office", options, summary);
            AddMapped(sMtg, new[] { "Auto", "Boardroom", "Oval", "UShape" }, "Meeting", options, summary);
            AddMapped(sLib, new[] { "Auto", "StacksAndReading", "ReadingHall", "ArchiveStacks" }, "Library", options, summary);
            AddMapped(sAud, new[] { "Auto", "CenterAisle", "TwinAisles", "ClassroomTables" }, "Auditorium", options, summary);
            AddMapped(sExt, new[] { "Auto", "SlidingWardrobe", "Bathtub", "Shower", "MultiStall", "NoDesk", "AddDining" }, "Extra", options, summary);

            DA.SetDataList(0, options);
            DA.SetData(1, summary.Count > 0 ? string.Join(" | ", summary) : "All Auto (Smart NBC 2016 Defaults)");
        }

        private static void AddMapped(string input, string[] table, string label, List<string> options, List<string> summary)
        {
            string trimmed = (input ?? "0").Trim();
            // Supports BOTH integer sliders ("2") AND floating-point sliders ("2.0", "2.000")!
            if (double.TryParse(trimmed, NumberStyles.Any, CultureInfo.InvariantCulture, out double dVal))
            {
                int idx = (int)Math.Round(dVal);
                if (idx > 0 && idx < table.Length)
                {
                    options.Add(table[idx]);
                    summary.Add($"{label}={table[idx]}");
                }
            }
            else if (!string.IsNullOrEmpty(trimmed) && !trimmed.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                options.Add(trimmed);
                summary.Add($"{label}={trimmed}");
            }
        }
    }
}
