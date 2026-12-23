using System;

namespace FurniFlow
{
    public enum RoomType
    {
        LivingRoom,
        MasterBedroom,
        Bedroom,
        DiningRoom,
        Kitchen,
        Study,
        Bathroom,
        Balcony
    }

    public struct NbcRoomSpec
    {
        public double MinAreaSqM;
        public double MinWidthM;
        public double DoorWidthM;
        public double DoorClearDepthM;
        public double MinWindowRatio;     // NBC 2016: >= 1/10 (10%) of floor area for habitable rooms
        public double MinWindowAreaSqM;   // NBC 2016: >= 1.0 sq.m (habitable/kitchen), >= 0.37 sq.m (bath/WC)
        public double DefaultWindowHeightM;
        public double DefaultWindowWidthM;
        public string StandardRef;
    }

    /// <summary>
    /// Indian residential interior standards based on National Building Code of India (NBC 2016, Part 3)
    /// and standard Indian residential ergonomic clearances.
    /// </summary>
    public static class IndianStandards
    {
        // Standard Indian Residential Clearances (meters)
        public const double MainEntryClearanceM = 1.00;       // 1000 mm clear approach/swing at main entry
        public const double WardrobeSwingClearM = 0.90;       // 900 mm hinged wardrobe & dressing aisle
        public const double BedFootClearanceM = 0.90;         // 900 mm walkway at foot of bed
        public const double BedSideIdealM = 0.60;             // 600 mm ideal side access around double bed
        public const double BedSideCompactM = 0.45;           // 450 mm compact side access around double bed
        public const double DiningAllRoundIdealM = 0.90;      // 900 mm chair pull-out + walk behind on all 4 sides
        public const double DiningAllRoundMinM = 0.70;        // 700 mm tight chair pull-out on all 4 sides
        public const double KitchenAisleIdealM = 1.20;        // 1200 mm modular Indian kitchen working aisle
        public const double KitchenAisleMinM = 1.05;          // 1050 mm minimum kitchen working aisle
        public const double KitchenHeatBufferM = 0.45;        // 450 mm gap between hob/stove and refrigerator
        public const double CoffeeTableLegroomM = 0.45;       // 450 mm sofa-to-coffee-table reach
        public const double WindowBufferDepthM = 0.55;        // 550 mm curtain / sill / daylight clearance in front of windows
        public const double MaxSingleSidedDaylightM = 5.20;   // NBC / daylight thumb rule (~2.5x window head height)

        public static RoomType ClassifyRoom(string name)
        {
            string t = (name ?? "bedroom").Trim().ToLowerInvariant();
            if (t.Contains("living") || t.Contains("lounge") || t.Contains("hall") || t.Contains("drawing"))
                return RoomType.LivingRoom;
            if (t.Contains("dining"))
                return RoomType.DiningRoom;
            if (t.Contains("kitchen") || t.Contains("pantry"))
                return RoomType.Kitchen;
            if (t.Contains("study") || t.Contains("office") || t.Contains("work"))
                return RoomType.Study;
            if (t.Contains("bath") || t.Contains("toilet") || t.Contains("wc") || t.Contains("washroom") || t.Contains("powder"))
                return RoomType.Bathroom;
            if (t.Contains("balcony") || t.Contains("verandah") || t.Contains("sitout") || t.Contains("utility"))
                return RoomType.Balcony;
            if (t.Contains("master"))
                return RoomType.MasterBedroom;
            return RoomType.Bedroom;
        }

        public static NbcRoomSpec GetSpec(RoomType type, bool isSingleRoomUnit)
        {
            switch (type)
            {
                case RoomType.LivingRoom:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 9.5,
                        MinWidthM = 2.4,
                        DoorWidthM = 1.00,
                        DoorClearDepthM = 1.00,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.35,
                        DefaultWindowWidthM = 1.80,
                        StandardRef = "NBC 2016 Pt.3 (Habitable: >=9.5m2, W>=2.4m, Door>=1.0m, Win>=1/10 floor)"
                    };

                case RoomType.MasterBedroom:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 9.5,
                        MinWidthM = 2.4,
                        DoorWidthM = 0.90,
                        DoorClearDepthM = 0.95,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20,
                        DefaultWindowWidthM = 1.50,
                        StandardRef = "NBC 2016 Pt.3 (Primary Bedroom: >=9.5m2, W>=2.4m, Door>=0.9m, Win>=1/10 floor)"
                    };

                case RoomType.Bedroom:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = isSingleRoomUnit ? 9.5 : 7.5,
                        MinWidthM = isSingleRoomUnit ? 2.4 : 2.1,
                        DoorWidthM = 0.90,
                        DoorClearDepthM = 0.95,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20,
                        DefaultWindowWidthM = 1.35,
                        StandardRef = isSingleRoomUnit
                            ? "NBC 2016 Pt.3 (Single Habitable: >=9.5m2, W>=2.4m)"
                            : "NBC 2016 Pt.3 (2nd Habitable: >=7.5m2, W>=2.1m, Door>=0.9m)"
                    };

                case RoomType.DiningRoom:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 7.5,
                        MinWidthM = 2.1,
                        DoorWidthM = 0.90,
                        DoorClearDepthM = 0.90,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20,
                        DefaultWindowWidthM = 1.50,
                        StandardRef = "NBC 2016 Pt.3 (Dining: >=7.5m2, W>=2.1m, 4-sided 850-900mm clearance)"
                    };

                case RoomType.Kitchen:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 5.0,
                        MinWidthM = 1.8,
                        DoorWidthM = 0.80,
                        DoorClearDepthM = 0.85,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.05,
                        DefaultWindowWidthM = 1.20,
                        StandardRef = "NBC 2016 Pt.3 (Kitchen: >=5.0m2, W>=1.8m, Door>=0.8m, Win>=1.0m2)"
                    };

                case RoomType.Study:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 7.5,
                        MinWidthM = 2.1,
                        DoorWidthM = 0.90,
                        DoorClearDepthM = 0.90,
                        MinWindowRatio = 0.10,
                        MinWindowAreaSqM = 1.0,
                        DefaultWindowHeightM = 1.20,
                        DefaultWindowWidthM = 1.20,
                        StandardRef = "NBC 2016 Pt.3 (Study: >=7.5m2, W>=2.1m, Daylight desk alignment)"
                    };

                case RoomType.Bathroom:
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 2.8,
                        MinWidthM = 1.2,
                        DoorWidthM = 0.75,
                        DoorClearDepthM = 0.78,
                        MinWindowRatio = 0.0,
                        MinWindowAreaSqM = 0.37,
                        DefaultWindowHeightM = 0.60,
                        DefaultWindowWidthM = 0.65,
                        StandardRef = "NBC 2016 Pt.3 (Combined Bath+WC: >=2.8m2, W>=1.2m, Door>=0.75m, Vent>=0.37m2)"
                    };

                default: // Balcony / Utility
                    return new NbcRoomSpec
                    {
                        MinAreaSqM = 2.0,
                        MinWidthM = 1.0,
                        DoorWidthM = 0.90,
                        DoorClearDepthM = 0.85,
                        MinWindowRatio = 0.0,
                        MinWindowAreaSqM = 0.0,
                        DefaultWindowHeightM = 1.20,
                        DefaultWindowWidthM = 1.20,
                        StandardRef = "NBC 2016 Pt.3 (Balcony/Utility: min depth >=1.0m)"
                    };
            }
        }
    }
}
