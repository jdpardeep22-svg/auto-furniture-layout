using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace FurniFlow
{
    public class FurniFlowInfo : GH_AssemblyInfo
    {
        public override string Name => "FurniFlow";
        public override string Description => "Complete Residential & Commercial architectural furniture automation suite for Rhino Grasshopper: Direct CAD floor plan import (including open walls), NBC 2016 standards, window/daylight rules, configurable furniture typologies, BOQ & Rhino.Inside.Revit export.";
        public override Guid Id => new Guid("A4F28E11-7C39-4B8F-9D1A-5E3C2B841F09");
        public override string AuthorName => "Akshada";
        public override string AuthorContact => "";
        public override Bitmap Icon => IconFactory.CreateMainIcon();
    }
}
