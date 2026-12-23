using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace FurniFlow
{
    public static class FurnitureBlockLibrary
    {
        // =====================================================================
        // ARCHITECTURAL OPENING SYMBOLS (DOORS & WINDOWS)
        // =====================================================================
        public static List<Curve> CreateDoorSymbol(Plane plane, double w)
        {
            double leafT = 0.045;
            var crvs = new List<Curve>
            {
                Rect(0, 0, leafT, w), // Open door leaf
                new Arc(new Plane(Point3d.Origin, Vector3d.XAxis, Vector3d.YAxis), w, Math.PI * 0.5).ToNurbsCurve() // 90-deg swing arc
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateWindowSymbol(Plane plane, double w)
        {
            double sill = 0.14;
            var crvs = new List<Curve>
            {
                Rect(0, -sill * 0.5, w, sill * 0.5),   // Window frame box on wall
                Line(0, 0, w, 0),                      // Center glazing line
                Line(0.05, -sill * 0.5, 0.05, sill * 0.5),
                Line(w - 0.05, -sill * 0.5, w - 0.05, sill * 0.5)
            };
            return Orient(crvs, plane);
        }

        // =====================================================================
        // FURNITURE & FIXTURE 2D PLAN BLOCKS
        // =====================================================================
        public static List<Curve> CreateBed(Plane plane, double w, double d, bool isDouble)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0, 0, w, 0.08),
                Line(0, d * 0.36, w, d * 0.36),
                Line(0, d * 0.44, w, d * 0.44)
            };

            double pY0 = 0.14, pY1 = 0.52;
            if (isDouble)
            {
                double gap = 0.08;
                double pW = (w - 3 * gap) * 0.5;
                crvs.Add(Rect(gap, pY0, gap + pW, pY1));
                crvs.Add(Rect(2 * gap + pW, pY0, w - gap, pY1));
            }
            else
            {
                crvs.Add(Rect(0.14, pY0, w - 0.14, pY1));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateSideTable(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Circ(w * 0.5, d * 0.5, Math.Min(w, d) * 0.28)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateWardrobe(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0.05, d * 0.5, w - 0.05, d * 0.5)
            };

            int doors = Math.Max(2, (int)Math.Round(w / 0.60));
            double leafW = w / doors;
            for (int i = 0; i < doors; i++)
            {
                double x0 = i * leafW;
                double x1 = x0 + leafW;
                if (i > 0) crvs.Add(Line(x0, 0, x0, d));
                crvs.Add(Line(x0 + 0.02, d - 0.03, x1 - 0.02, d - 0.03));
                crvs.Add(Line((x0 + x1) * 0.5, d, (x0 + x1) * 0.5, d + 0.04));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateStudyDesk(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(w * 0.32, 0.08, w * 0.68, 0.30),
                Rect(w * 0.5 - 0.24, d + 0.05, w * 0.5 + 0.24, d + 0.50),
                Rect(w * 0.5 - 0.26, d + 0.44, w * 0.5 + 0.26, d + 0.54)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateSofa(Plane plane, double w, double d)
        {
            double arm = 0.16, back = 0.20;
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0, 0, arm, d),
                Rect(w - arm, 0, w, d),
                Rect(arm, 0, w - arm, back)
            };

            int cushions = w >= 2.0 ? 3 : 2;
            double seatW = (w - 2 * arm) / cushions;
            for (int i = 1; i < cushions; i++)
                crvs.Add(Line(arm + i * seatW, back, arm + i * seatW, d));

            return Orient(crvs, plane);
        }

        public static List<Curve> CreateLShapedSofa(Plane plane, double w, double totalD)
        {
            double mainD = 0.90, chaiseW = 0.90, arm = 0.16, back = 0.20;
            var crvs = new List<Curve>
            {
                new PolylineCurve(new[]
                {
                    new Point3d(0, 0, 0),
                    new Point3d(w, 0, 0),
                    new Point3d(w, totalD, 0),
                    new Point3d(w - chaiseW, totalD, 0),
                    new Point3d(w - chaiseW, mainD, 0),
                    new Point3d(0, mainD, 0),
                    new Point3d(0, 0, 0)
                }),
                Rect(0, 0, arm, mainD),
                Rect(w - arm, 0, w, mainD),
                Rect(arm, 0, w - arm, back),
                Line(w - chaiseW, back, w - chaiseW, mainD),
                Line((w - chaiseW + arm) * 0.5, back, (w - chaiseW + arm) * 0.5, mainD)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateArmchair(Plane plane, double w, double d)
        {
            double arm = 0.12, back = 0.16;
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0, 0, arm, d),
                Rect(w - arm, 0, w, d),
                Rect(arm, 0, w - arm, back)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateCoffeeTable(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0.06, 0.06, w - 0.06, d - 0.06)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateTvUnit(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(w * 0.15, 0.08, w * 0.85, 0.16)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateFreestandingDiningSet(Plane plane, double w, double d, int seats)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0.06, 0.06, w - 0.06, d - 0.06)
            };

            double cw = 0.44, cd = 0.42, tuck = 0.10;
            int sideCount = (seats >= 8) ? 3 : 2;
            bool headChairs = (seats >= 6);

            for (int i = 0; i < sideCount; i++)
            {
                double cx = w * ((i + 0.5) / sideCount);
                crvs.Add(Rect(cx - cw * 0.5, -cd + tuck, cx + cw * 0.5, tuck));
                crvs.Add(Rect(cx - cw * 0.5, d - tuck, cx + cw * 0.5, d + cd - tuck));
            }

            if (headChairs)
            {
                double cy = d * 0.5;
                crvs.Add(Rect(-cd + tuck, cy - cw * 0.5, tuck, cy + cw * 0.5));
                crvs.Add(Rect(w - tuck, cy - cw * 0.5, w + cd - tuck, cy + cw * 0.5));
            }

            return Orient(crvs, plane);
        }

        public static List<Curve> CreateKitchenCounter(Plane plane, double w, double d)
        {
            // Safe proportional coordinates so sink and 4-burner hob NEVER overlap even on compact 1.5m counters
            double sinkX0 = 0.14;
            double sinkX1 = Math.Min(0.84, w * 0.42);
            double hobX0 = Math.Max(sinkX1 + 0.16, w - 0.76);
            double hobX1 = Math.Min(w - 0.14, hobX0 + 0.60);
            double hobMidX = (hobX0 + hobX1) * 0.5;
            double hobSpan = (hobX1 - hobX0) * 0.26;

            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                // Sink bowl
                Rect(sinkX0, 0.08, sinkX1, d - 0.08),
                Rect(sinkX0 + 0.04, 0.12, sinkX1 - 0.04, d - 0.12),
                // 4-Burner Hob
                Rect(hobX0, 0.08, hobX1, d - 0.08),
                Circ(hobMidX - hobSpan, 0.21, 0.06),
                Circ(hobMidX + hobSpan, 0.21, 0.07),
                Circ(hobMidX - hobSpan, d - 0.21, 0.07),
                Circ(hobMidX + hobSpan, d - 0.21, 0.055)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreatePrepCounter(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0.05, d - 0.06, w - 0.05, d - 0.06)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateFridge(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0, d - 0.06, w, d - 0.06),
                Line(0, 0, w, d - 0.06),
                Line(w, 0, 0, d - 0.06)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateShower(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0, 0, w, d),
                Line(w, 0, 0, d),
                Circ(w * 0.5, d * 0.5, 0.05),
                // Glass wet/dry partition screen along open edge
                Line(0, d + 0.02, w * 0.65, d + 0.02)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateBathtub(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0.08, 0.08, w - 0.08, d - 0.08),
                Circ(0.24, d * 0.5, 0.045)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateVanityBasin(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(w * 0.22, 0.08, w * 0.78, d - 0.08),
                Circ(w * 0.5, d * 0.45, 0.035)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateWc(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0.04, 0, w - 0.04, 0.18),
                new Ellipse(new Plane(new Point3d(w * 0.5, 0.42, 0), Vector3d.XAxis, Vector3d.YAxis), w * 0.42, 0.23).ToNurbsCurve()
            };
            return Orient(crvs, plane);
        }

        private static Curve Rect(double x0, double y0, double x1, double y1) =>
            new Rectangle3d(Plane.WorldXY, new Interval(x0, x1), new Interval(y0, y1)).ToNurbsCurve();

        private static Curve Line(double x0, double y0, double x1, double y1) =>
            new LineCurve(new Point3d(x0, y0, 0), new Point3d(x1, y1, 0));

        private static Curve Circ(double cx, double cy, double r) =>
            new Circle(Plane.WorldXY, new Point3d(cx, cy, 0), r).ToNurbsCurve();

        private static List<Curve> Orient(List<Curve> curves, Plane targetPlane)
        {
            Transform xform = Transform.PlaneToPlane(Plane.WorldXY, targetPlane);
            foreach (Curve c in curves)
                c.Transform(xform);
            return curves;
        }
    }
}
