using System;

namespace FurniFlow
{
    public enum RoomType
    {
        // Residential Typologies
        LivingRoom,
        MasterBedroom,
        Bedroom,
        DiningRoom,
        Kitchen,
        Study,
        Bathroom,
        Balcony,

        // Commercial & Institutional Typologies
        Office,
        ManagerCabin,
        MeetingRoom,
        Reception,
        Library,
        Auditorium,
        Pantry,
        CommercialToilet
    }

    public struct NbcRoomSpec
    {
        public bool IsCommercial;
        public double MinAreaSqM;
        public double MinWidthM;
        public double DoorWidthM;
        public double DoorClearDepthM;
        public double MinWindowRatio;       // NBC 2016: >= 1/10 (10%) habitable, >= 1/10 office/library
        public double MinWindowAreaSqM;     // >= 1.0 sq.m habitable/kitchen, >= 0.37 sq.m toilet
        public double DefaultWindowHeightM;
        public double DefaultWindowWidthM;
        public double OccupantLoadSqMPerPerson; // NBC 2016 Part 4 Table 3 occupant load factor
        public string StandardRef;
    }

    /// <summary>
    /// Indian Building Standards based on National Building Code of India (NBC 2016, Part 3 & Part 4)
    /// covering both Residential and Commercial/Institutional interior ergonomics.
    /// </summary>
    public static class BuildingStandards
    {
        // Residential ergonomic clearances (meters)
        public const double MainEntryClearanceM = 1.00;
        public const double WardrobeHingedClearM = 0.90;
        public const double WardrobeSlidingClearM = 0.75;
        public const double BedFootClearanceM = 0.90;
        public const double BedSideIdealM = 0.60;
        public const double BedSideCompactM = 0.45;
        public const double DiningAllRoundIdealM = 0.90;
        public const double DiningAllRoundMinM = 0.70;
        public const double KitchenAisleIdealM = 1.20;
        public const double KitchenAisleMinM = 1.05;
        public const double CoffeeTableLegroomM = 0.45;
        public const double WindowBufferDepthM = 0.55;
        public const double MaxSingleSidedDaylightM = 5.50;

        // Commercial ergonomic & NBC Part 4 egress clearances (meters)
        public const double CommercialMainAisleM = 1.20;     // Accessible commercial corridor / auditorium egress
        public const double OfficeChairPulloutM = 1.10;      // Back-to-back or single workstation chair aisle
        public const double MeetingAllRoundClearM = 1.10;    // Conference table 4-sided pull-out & circulation
        public const double LibraryStackAisleM = 1.10;       // NBC / accessible bookstack aisle
        public const double AuditoriumRowPitchM = 0.95;      // Comfortable auditorium row spacing (950mm)
        public const double AuditoriumSeatWidthM = 0.55;     // Standard auditorium seat width (550mm)
        public const double ReceptionQueueClearM = 1.50;     // Visitor queue space in front of reception desk
        public const double CommercialToiletAisleM = 1.35;   // Commercial restroom circulation corridor

        public static RoomType ClassifyRoom(string name)
        {
            string t = (name ?? "bedroom").Trim().ToLowerInvariant();

            // Commercial & Institutional keywords first (more specific)
            if (t.Contains("auditorium") || t.Contains("theatre") || t.Contains("theater") || t.Contains("lecture") || t.Contains("seminar") || t.Contains("av hall"))
                return RoomType.Auditorium;
            if (t.Contains("library") || t.Contains("reading") || t.Contains("archive") || t.Contains("book"))
                return RoomType.Library;
            if (t.Contains("meeting") || t.Contains("conference") || t.Contains("boardroom") || t.Contains("board room") || t.Contains("huddle"))
                return RoomType.MeetingRoom;
            if (t.Contains("reception") || t.Contains("lobby") || t.Contains("waiting") || t.Contains("foyer") || t.Contains("front desk"))
                return RoomType.Reception;
            if (t.Contains("pantry") || t.Contains("cafeteria") || t.Contains("breakout") || t.Contains("break room") || t.Contains("cafe") || t.Contains("tea"))
                return RoomType.Pantry;
            if (t.Contains("cabin") || t.Contains("director") || t.Contains("manager") || t.Contains("executive") || t.Contains("md room") || t.Contains("ceo"))
                return RoomType.ManagerCabin;
            if (t.Contains("office") || t.Contains("workstation") || t.Contains("workspace") || t.Contains("cowork") || t.Contains("studio") || t.Contains("staff"))
                return RoomType.Office;
            if (t.Contains("restroom") || t.Contains("public toilet") || t.Contains("commercial toilet") ||
                t.Contains("gents") || t.Contains("ladies") || t.Contains("men's") || t.Contains("women's") ||
                t.Contains("male toilet") || t.Contains("female toilet") || t.Contains("toilets") || t.Contains("washrooms"))
                return RoomType.CommercialToilet;

            // Residential keywords
            if (t.Contains("living") || t.Contains("lounge") || t.Contains("hall") || t.Contains("drawing"))
                return RoomType.LivingRoom;
            if (t.Contains("dining"))
                return RoomType.DiningRoom;
            if (t.Contains("kitchen"))
                return RoomType.Kitchen;
            if (t.Contains("study") || t.Contains("home office"))
                return RoomType.Study;
            if (t.Contains("bath") || t.Contains("toilet") || t.Contains("wc") || t.Contains("washroom") || t.Contains("powder"))
                return RoomType.Bathroom;
            if (t.Contains("balcony") || t.Contains("verandah") || t.Contains("sitout") || t.Contains("utility") || t.Contains("terrace"))
                return RoomType.Balcony;
            if (t.Contains("master"))
                return RoomType.MasterBedroom;

            return RoomType.Bedroom;
        }

        public static bool IsCommercialType(RoomType type)
        {
            return type == RoomType.Office || type == RoomType.ManagerCabin || type == RoomType.MeetingRoom ||
                   type == RoomType.Reception || type == RoomType.Library || type == RoomType.Auditorium ||
                   type == RoomType.Pantry || type == RoomType.CommercialToilet;
        }

        public static NbcRoomSpec GetSpec(RoomType type, bool isSingleRoomUnit)
        {
            switch (type)
            {
                // ---- RESIDENTIAL (NBC 2016 Part 3) ----
                case RoomType.LivingRoom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 9.5, MinWidthM = 2.4,
                        DoorWidthM = 1.00, DoorClearDepthM = 1.00,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.35, DefaultWindowWidthM = 1.80,
                        OccupantLoadSqMPerPerson = 12.5,
                        StandardRef = "NBC 2016 Pt.3 (Living: >=9.5m2, W>=2.4m, Door>=1.0m, Win>=1/10)"
                    };

                case RoomType.MasterBedroom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 9.5, MinWidthM = 2.4,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.95,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.50,
                        OccupantLoadSqMPerPerson = 12.5,
                        StandardRef = "NBC 2016 Pt.3 (Master Bed: >=9.5m2, W>=2.4m, Door>=0.9m, Win>=1/10)"
                    };

                case RoomType.Bedroom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false,
                        MinAreaSqM = isSingleRoomUnit ? 9.5 : 7.5,
                        MinWidthM = isSingleRoomUnit ? 2.4 : 2.1,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.95,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.35,
                        OccupantLoadSqMPerPerson = 12.5,
                        StandardRef = isSingleRoomUnit
                            ? "NBC 2016 Pt.3 (Bedroom: >=9.5m2, W>=2.4m, Win>=1/10)"
                            : "NBC 2016 Pt.3 (2nd Bedroom: >=7.5m2, W>=2.1m, Door>=0.9m)"
                    };

                case RoomType.DiningRoom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 7.5, MinWidthM = 2.1,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.90,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.50,
                        OccupantLoadSqMPerPerson = 1.8,
                        StandardRef = "NBC 2016 Pt.3 (Dining: >=7.5m2, W>=2.1m, 4-sided 850-900mm clearance)"
                    };

                case RoomType.Kitchen:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 5.0, MinWidthM = 1.8,
                        DoorWidthM = 0.80, DoorClearDepthM = 0.85,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.05, DefaultWindowWidthM = 1.20,
                        OccupantLoadSqMPerPerson = 10.0,
                        StandardRef = "NBC 2016 Pt.3 (Kitchen: >=5.0m2, W>=1.8m, Aisle>=1.05m, Win>=1.0m2)"
                    };

                case RoomType.Study:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 7.5, MinWidthM = 2.1,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.90,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.20,
                        OccupantLoadSqMPerPerson = 10.0,
                        StandardRef = "NBC 2016 Pt.3 (Study: >=7.5m2, W>=2.1m, Daylight desk)"
                    };

                case RoomType.Bathroom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 2.8, MinWidthM = 1.2,
                        DoorWidthM = 0.75, DoorClearDepthM = 0.78,
                        MinWindowRatio = 0.0, MinWindowAreaSqM = 0.37,
                        DefaultWindowHeightM = 0.60, DefaultWindowWidthM = 0.65,
                        OccupantLoadSqMPerPerson = 0.0,
                        StandardRef = "NBC 2016 Pt.3 (Bath+WC: >=2.8m2, W>=1.2m, Door>=0.75m, Vent>=0.37m2)"
                    };

                case RoomType.Balcony:
                    return new NbcRoomSpec
                    {
                        IsCommercial = false, MinAreaSqM = 2.0, MinWidthM = 1.0,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.85,
                        MinWindowRatio = 0.0, MinWindowAreaSqM = 0.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.20,
                        OccupantLoadSqMPerPerson = 0.0,
                        StandardRef = "NBC 2016 Pt.3 (Balcony/Sitout: min depth >=1.0m)"
                    };

                // ---- COMMERCIAL & INSTITUTIONAL (NBC 2016 Part 3 & Part 4) ----
                case RoomType.Office:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 12.0, MinWidthM = 2.8,
                        DoorWidthM = 1.00, DoorClearDepthM = 1.10,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.5,
                        DefaultWindowHeightM = 1.50, DefaultWindowWidthM = 2.40,
                        OccupantLoadSqMPerPerson = 10.0,
                        StandardRef = "NBC 2016 Pt.3/4 (Business Office: 10m2/person, Aisle>=1.2m, Door>=1.0m)"
                    };

                case RoomType.ManagerCabin:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 9.5, MinWidthM = 2.7,
                        DoorWidthM = 0.90, DoorClearDepthM = 1.00,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.2,
                        DefaultWindowHeightM = 1.40, DefaultWindowWidthM = 1.80,
                        OccupantLoadSqMPerPerson = 10.0,
                        StandardRef = "NBC 2016 Pt.3/4 (Executive Cabin: >=9.5m2, W>=2.7m, Door>=0.9m)"
                    };

                case RoomType.MeetingRoom:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 12.0, MinWidthM = 3.0,
                        DoorWidthM = 1.00, DoorClearDepthM = 1.05,
                        MinWindowRatio = 0.08, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.40, DefaultWindowWidthM = 1.80,
                        OccupantLoadSqMPerPerson = 1.8,
                        StandardRef = "NBC 2016 Pt.4 (Meeting/Conference: 1.8m2/person, 1.1m 4-sided clearance)"
                    };

                case RoomType.Reception:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 12.0, MinWidthM = 3.0,
                        DoorWidthM = 1.20, DoorClearDepthM = 1.35,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 1.5,
                        DefaultWindowHeightM = 1.80, DefaultWindowWidthM = 2.40,
                        OccupantLoadSqMPerPerson = 3.0,
                        StandardRef = "NBC 2016 Pt.3/4 (Reception/Lobby: Door>=1.2m, Queue>=1.5m)"
                    };

                case RoomType.Library:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 18.0, MinWidthM = 3.6,
                        DoorWidthM = 1.20, DoorClearDepthM = 1.20,
                        MinWindowRatio = 0.10, MinWindowAreaSqM = 2.0,
                        DefaultWindowHeightM = 1.50, DefaultWindowWidthM = 2.40,
                        OccupantLoadSqMPerPerson = 6.0,
                        StandardRef = "NBC 2016 Pt.3/4 (Library: Stack Aisle>=1.1m, Daylight reading zone)"
                    };

                case RoomType.Auditorium:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 35.0, MinWidthM = 5.0,
                        DoorWidthM = 1.50, DoorClearDepthM = 1.50,
                        MinWindowRatio = 0.0, MinWindowAreaSqM = 0.0, // Mechanical HVAC & acoustic enclosure
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.20,
                        OccupantLoadSqMPerPerson = 1.4,
                        StandardRef = "NBC 2016 Pt.4 (Assembly/Auditorium: Egress Aisle>=1.2m, Pitch>=0.95m, Door>=1.5m)"
                    };

                case RoomType.Pantry:
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 6.0, MinWidthM = 2.0,
                        DoorWidthM = 0.90, DoorClearDepthM = 0.95,
                        MinWindowRatio = 0.08, MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20, DefaultWindowWidthM = 1.20,
                        OccupantLoadSqMPerPerson = 1.8,
                        StandardRef = "NBC 2016 Pt.3 (Commercial Pantry/Breakout: Aisle>=1.1m, Vent>=1.0m2)"
                    };

                default: // CommercialToilet
                    return new NbcRoomSpec
                    {
                        IsCommercial = true, MinAreaSqM = 6.0, MinWidthM = 2.0,
                        DoorWidthM = 0.90, DoorClearDepthM = 1.00,
                        MinWindowRatio = 0.0, MinWindowAreaSqM = 0.50,
                        DefaultWindowHeightM = 0.60, DefaultWindowWidthM = 0.90,
                        OccupantLoadSqMPerPerson = 0.0,
                        StandardRef = "NBC 2016 Pt.3 (Commercial Toilet: Corridor>=1.35m, Accessible stall >=1.5x1.75m)"
                    };
            }
        }
    }
}
