using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace FurniFlow
{
    public class FurniFlowInfo : GH_AssemblyInfo
    {
        public override string Name => "FurniFlow";
        public override string Description => "Indian Standard (NBC 2016) residential furniture automation, window/daylight rules, inter-room circulation flow, multi-option optimizer, and Revit-ready planner for Rhino Grasshopper.";
        public override Guid Id => new Guid("A4F28E11-7C39-4B8F-9D1A-5E3C2B841F09");
        public override string AuthorName => "Akshada";
        public override string AuthorContact => "";
        public override Bitmap Icon => IconFactory.CreateFurniFlowIcon();
    }
}
