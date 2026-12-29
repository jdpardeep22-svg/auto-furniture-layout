using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace FurniFlow
{
    public static class FurnitureBlockLibrary
    {
        // =====================================================================
        // ARCHITECTURAL OPENINGS (DOORS & WINDOWS)
        // =====================================================================
        public static List<Curve> CreateDoorSymbol(Plane plane, double w)
        {
            double leafT = 0.045;
            var crvs = new List<Curve>
            {
                Rect(0, 0, leafT, w),
                new Arc(new Plane(Point3d.Origin, Vector3d.XAxis, Vector3d.YAxis), w, Math.PI * 0.5).ToNurbsCurve()
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateWindowSymbol(Plane plane, double w)
        {
            double sill = 0.14;
            var crvs = new List<Curve>
            {
                Rect(0, -sill * 0.5, w, sill * 0.5),
                Line(0, 0, w, 0),
                Line(0.05, -sill * 0.5, 0.05, sill * 0.5),
                Line(w - 0.05, -sill * 0.5, w - 0.05, sill * 0.5)
            };
            return Orient(crvs, plane);
        }

        // =====================================================================
        // RESIDENTIAL BLOCKS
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

        public static List<Curve> CreateWardrobe(Plane plane, double w, double d, bool sliding = false)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0.05, d * 0.5, w - 0.05, d * 0.5)
            };

            if (sliding)
            {
                // Sliding double-track door notation
                crvs.Add(Line(0.03, d - 0.05, w * 0.54, d - 0.05));
                crvs.Add(Line(w * 0.46, d - 0.02, w - 0.03, d - 0.02));
            }
            else
            {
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
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateStudyDesk(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(w * 0.30, 0.08, w * 0.70, 0.28), // Monitor / laptop
                Rect(w * 0.5 - 0.24, d + 0.05, w * 0.5 + 0.24, d + 0.48), // Chair seat
                Rect(w * 0.5 - 0.26, d + 0.42, w * 0.5 + 0.26, d + 0.52)  // Chair back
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
                    new Point3d(0, 0, 0), new Point3d(w, 0, 0), new Point3d(w, totalD, 0),
                    new Point3d(w - chaiseW, totalD, 0), new Point3d(w - chaiseW, mainD, 0),
                    new Point3d(0, mainD, 0), new Point3d(0, 0, 0)
                }),
                Rect(0, 0, arm, mainD),
                Rect(w - arm, 0, w, mainD),
                Rect(arm, 0, w - arm, back),
                Line(w - chaiseW, back, w - chaiseW, mainD),
                Line((w - chaiseW + arm) * 0.5, back, (w - chaiseW + arm) * 0.5, mainD)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateUShapedSofa(Plane plane, double w, double totalD)
        {
            double mainD = 0.90, wingW = 0.85, arm = 0.16, back = 0.20;
            var crvs = new List<Curve>
            {
                new PolylineCurve(new[]
                {
                    new Point3d(0, 0, 0), new Point3d(w, 0, 0), new Point3d(w, totalD, 0),
                    new Point3d(w - wingW, totalD, 0), new Point3d(w - wingW, mainD, 0),
                    new Point3d(wingW, mainD, 0), new Point3d(wingW, totalD, 0),
                    new Point3d(0, totalD, 0), new Point3d(0, 0, 0)
                }),
                Rect(0, 0, arm, totalD),
                Rect(w - arm, 0, w, totalD),
                Rect(arm, 0, w - arm, back),
                Line(wingW, back, wingW, mainD),
                Line(w - wingW, back, w - wingW, mainD)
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

        public static List<Curve> CreateRoundDiningSet(Plane plane, double dia, int seats)
        {
            double r = dia * 0.5;
            Point3d center = new Point3d(r, r, 0);
            var crvs = new List<Curve>
            {
                Circ(r, r, r),
                Circ(r, r, r - 0.06)
            };

            double cw = 0.42, cd = 0.40;
            for (int i = 0; i < seats; i++)
            {
                double ang = (2.0 * Math.PI * i) / seats;
                Vector3d rad = new Vector3d(Math.Cos(ang), Math.Sin(ang), 0);
                Vector3d tan = new Vector3d(-rad.Y, rad.X, 0);
                Point3d cOrigin = center + rad * (r - 0.06) - tan * (cw * 0.5);
                Plane cp = new Plane(cOrigin, tan, rad);
                var chair = new List<Curve> { Rect(0, 0, cw, cd), Rect(0, cd - 0.07, cw, cd) };
                crvs.AddRange(Orient(chair, cp));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateKitchenCounter(Plane plane, double w, double d)
        {
            double sinkX0 = 0.14;
            double sinkX1 = Math.Min(0.84, w * 0.42);
            double hobX0 = Math.Max(sinkX1 + 0.16, w - 0.76);
            double hobX1 = Math.Min(w - 0.14, hobX0 + 0.60);
            double hobMidX = (hobX0 + hobX1) * 0.5;
            double hobSpan = (hobX1 - hobX0) * 0.26;

            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(sinkX0, 0.08, sinkX1, d - 0.08),
                Rect(sinkX0 + 0.04, 0.12, sinkX1 - 0.04, d - 0.12),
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

        // =====================================================================
        // COMMERCIAL & INSTITUTIONAL BLOCKS
        // =====================================================================
        public static List<Curve> CreateWorkstationPod(Plane plane, int desksPerSide, bool backToBack, double deskW, double deskD)
        {
            double totalW = desksPerSide * deskW;
            double totalD = backToBack ? deskD * 2.0 : deskD;
            var crvs = new List<Curve>
            {
                Rect(0, 0, totalW, totalD)
            };

            if (backToBack)
                crvs.Add(Line(0, deskD, totalW, deskD)); // Center acoustic privacy screen

            for (int i = 0; i < desksPerSide; i++)
            {
                double x0 = i * deskW;
                if (i > 0) crvs.Add(Line(x0, 0, x0, totalD));

                // Side 1 monitor + chair (below Y=0)
                double cx = x0 + deskW * 0.5;
                crvs.Add(Rect(cx - 0.22, deskD - 0.20, cx + 0.22, deskD - 0.08));
                crvs.Add(Rect(cx - 0.23, -0.46, cx + 0.23, -0.06));
                crvs.Add(Rect(cx - 0.25, -0.52, cx + 0.25, -0.42));

                if (backToBack)
                {
                    // Side 2 monitor + chair (above Y=totalD)
                    crvs.Add(Rect(cx - 0.22, deskD + 0.08, cx + 0.22, deskD + 0.20));
                    crvs.Add(Rect(cx - 0.23, totalD + 0.06, cx + 0.23, totalD + 0.46));
                    crvs.Add(Rect(cx - 0.25, totalD + 0.42, cx + 0.25, totalD + 0.52));
                }
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateExecutiveDeskSet(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0.08, 0.08, w - 0.08, d - 0.08),
                Rect(w * 0.35, d * 0.30, w * 0.65, d * 0.52), // Monitor
                // Executive high-back chair behind desk (negative Y side)
                Rect(w * 0.5 - 0.28, -0.56, w * 0.5 + 0.28, -0.06),
                Rect(w * 0.5 - 0.30, -0.64, w * 0.5 + 0.30, -0.52),
                // Two visitor chairs in front of desk (positive Y side)
                Rect(w * 0.28 - 0.23, d + 0.08, w * 0.28 + 0.23, d + 0.52),
                Rect(w * 0.72 - 0.23, d + 0.08, w * 0.72 + 0.23, d + 0.52)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateConferenceTable(Plane plane, double w, double d, bool oval)
        {
            var crvs = new List<Curve>();
            if (oval)
            {
                crvs.Add(new Ellipse(new Plane(new Point3d(w * 0.5, d * 0.5, 0), Vector3d.XAxis, Vector3d.YAxis), w * 0.5, d * 0.5).ToNurbsCurve());
                crvs.Add(new Ellipse(new Plane(new Point3d(w * 0.5, d * 0.5, 0), Vector3d.XAxis, Vector3d.YAxis), w * 0.38, d * 0.25).ToNurbsCurve());
            }
            else
            {
                crvs.Add(Rect(0, 0, w, d));
                crvs.Add(Rect(0.25, d * 0.38, w - 0.25, d * 0.62)); // Power/data cable box strip
            }

            int perSide = Math.Max(2, (int)Math.Floor((w - 0.30) / 0.72));
            double cw = 0.46, cd = 0.44, tuck = 0.08;
            for (int i = 0; i < perSide; i++)
            {
                double cx = 0.15 + (w - 0.30) * ((i + 0.5) / perSide);
                crvs.Add(Rect(cx - cw * 0.5, -cd + tuck, cx + cw * 0.5, tuck));
                crvs.Add(Rect(cx - cw * 0.5, d - tuck, cx + cw * 0.5, d + cd - tuck));
            }
            // Head chairs at both ends
            crvs.Add(Rect(-cd + tuck, d * 0.5 - cw * 0.5, tuck, d * 0.5 + cw * 0.5));
            crvs.Add(Rect(w - tuck, d * 0.5 - cw * 0.5, w + cd - tuck, d * 0.5 + cw * 0.5));

            return Orient(crvs, plane);
        }

        public static List<Curve> CreateUShapeConference(Plane plane, double w, double d)
        {
            double armW = 0.65;
            var crvs = new List<Curve>
            {
                new PolylineCurve(new[]
                {
                    new Point3d(0, 0, 0), new Point3d(w, 0, 0), new Point3d(w, d, 0),
                    new Point3d(w - armW, d, 0), new Point3d(w - armW, armW, 0),
                    new Point3d(armW, armW, 0), new Point3d(armW, d, 0),
                    new Point3d(0, d, 0), new Point3d(0, 0, 0)
                })
            };

            double cw = 0.44, cd = 0.42;
            int sideSeats = Math.Max(2, (int)Math.Floor((d - armW) / 0.72));
            for (int i = 0; i < sideSeats; i++)
            {
                double cy = armW + (d - armW) * ((i + 0.5) / sideSeats);
                crvs.Add(Rect(-cd, cy - cw * 0.5, -0.04, cy + cw * 0.5));
                crvs.Add(Rect(w + 0.04, cy - cw * 0.5, w + cd, cy + cw * 0.5));
            }
            int topSeats = Math.Max(2, (int)Math.Floor(w / 0.75));
            for (int i = 0; i < topSeats; i++)
            {
                double cx = w * ((i + 0.5) / topSeats);
                crvs.Add(Rect(cx - cw * 0.5, -cd, cx + cw * 0.5, -0.04));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateReceptionDesk(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(0, d - 0.24, w, d), // Raised visitor transaction counter ledge
                Rect(w * 0.35, 0.14, w * 0.65, 0.32), // Reception PC
                // Staff chair behind desk (negative Y)
                Rect(w * 0.5 - 0.24, -0.48, w * 0.5 + 0.24, -0.05)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateBookStack(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Line(0, d * 0.5, w, d * 0.5) // Double-sided shelf spine
            };
            int bays = Math.Max(2, (int)Math.Round(w / 0.90));
            for (int i = 1; i < bays; i++)
                crvs.Add(Line(i * (w / bays), 0, i * (w / bays), d));
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateAuditoriumStage(Plane plane, double w, double d)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(w * 0.15, 0.08, w * 0.85, 0.18), // Projection screen
                Rect(w * 0.44, d - 0.65, w * 0.56, d - 0.20), // Speaker podium
                Line(0, d - 0.12, w, d - 0.12) // Stage edge step
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateAuditoriumSeat(Plane plane, double w, double d, bool withTable)
        {
            var crvs = new List<Curve>
            {
                Rect(0.03, 0.04, w - 0.03, d * 0.68),        // Seat cushion
                Rect(0.02, d * 0.68, w - 0.02, d * 0.86),    // Backrest
                Rect(0, 0.08, 0.05, d * 0.72),               // Left armrest
                Rect(w - 0.05, 0.08, w, d * 0.72)            // Right armrest
            };
            if (withTable)
                crvs.Add(Rect(0, -0.35, w, -0.04));          // Classroom writing desk in front
            return Orient(crvs, plane);
        }

        public static List<Curve> CreatePantryCounter(Plane plane, double w, double d)
        {
            double sinkX0 = 0.15;
            double sinkX1 = Math.Min(0.75, w * 0.38);
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d),
                Rect(sinkX0, 0.08, sinkX1, d - 0.08),        // Pantry sink
                Rect(w - 0.65, 0.10, w - 0.15, d - 0.10),    // Coffee machine / microwave bay
                Circ(w - 0.40, d * 0.5, 0.10)
            };
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateCommercialVanity(Plane plane, double w, double d)
        {
            int basins = Math.Max(2, (int)Math.Floor(w / 0.75));
            var crvs = new List<Curve> { Rect(0, 0, w, d) };
            for (int i = 0; i < basins; i++)
            {
                double cx = w * ((i + 0.5) / basins);
                crvs.Add(Rect(cx - 0.24, 0.08, cx + 0.24, d - 0.08));
                crvs.Add(Circ(cx, d * 0.46, 0.035));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreateCommercialWcStall(Plane plane, double w, double d, bool accessible)
        {
            var crvs = new List<Curve>
            {
                Rect(0, 0, w, d), // Cubicle partition walls
                // WC centered or offset for accessible transfer
                Rect(accessible ? 0.22 : w * 0.5 - 0.20, 0.04, accessible ? 0.62 : w * 0.5 + 0.20, 0.20),
                new Ellipse(new Plane(new Point3d(accessible ? 0.42 : w * 0.5, 0.44, 0), Vector3d.XAxis, Vector3d.YAxis), 0.18, 0.22).ToNurbsCurve()
            };
            // Cubicle door leaf & swing
            double doorW = accessible ? 0.90 : 0.65;
            crvs.Add(Line(0, d, doorW, d - 0.28));
            if (accessible)
            {
                // Wheelchair 1.5m turning circle reference
                crvs.Add(Circ(w * 0.58, d * 0.55, Math.Min(w, d) * 0.34));
            }
            return Orient(crvs, plane);
        }

        public static List<Curve> CreatePlanter(Plane plane, double dia)
        {
            double r = dia * 0.5;
            var crvs = new List<Curve>
            {
                Circ(r, r, r),
                Circ(r, r, r * 0.62),
                Line(r - r * 0.5, r, r + r * 0.5, r),
                Line(r, r - r * 0.5, r, r + r * 0.5)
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
