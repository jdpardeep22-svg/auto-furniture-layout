using System;
using System.Collections.Generic;
using System.Linq;

namespace FurniFlow
{
    public enum DesignStyle { Compact, Standard, Luxury }
    public enum SofaTypology { Auto, LShape, ThreePlusTwo, ThreePlusOneOne, UShape, CompactSingle }
    public enum BedTypology { Auto, King, Queen, Single, TwinBeds }
    public enum DiningTypology { Auto, Rect4, Rect6, Rect8, Round4, Round6 }
    public enum KitchenTypology { Auto, Straight, LShape, Parallel, Island }
    public enum OfficeTypology { Auto, BenchClusters, LinearRows, ExecutiveCabin }
    public enum MeetingTypology { Auto, BoardroomRect, Oval, UShape }
    public enum LibraryTypology { Auto, StacksAndReading, ReadingHall, ArchiveStacks }
    public enum AuditoriumTypology { Auto, CenterAisle, TwinSideAisles, ClassroomTables }
    public enum BathTypology { Auto, Shower, Bathtub, CommercialMultiStall }

    public class FurnitureConfig
    {
        public DesignStyle Style = DesignStyle.Standard;
        public SofaTypology Sofa = SofaTypology.Auto;
        public BedTypology Bed = BedTypology.Auto;
        public DiningTypology Dining = DiningTypology.Auto;
        public KitchenTypology Kitchen = KitchenTypology.Auto;
        public OfficeTypology Office = OfficeTypology.Auto;
        public MeetingTypology Meeting = MeetingTypology.Auto;
        public LibraryTypology Library = LibraryTypology.Auto;
        public AuditoriumTypology Auditorium = AuditoriumTypology.Auto;
        public BathTypology Bath = BathTypology.Auto;

        public bool SlidingWardrobe = false;
        public bool NoDesk = false;
        public bool NoDining = false;
        public bool ForceAddDining = false;

        public static FurnitureConfig Parse(string styleText, List<string> overrideList)
        {
            var cfg = new FurnitureConfig();

            string st = (styleText ?? "standard").Trim().ToLowerInvariant();
            if (st.Contains("compact") || st.Contains("minimal") || st.Contains("small"))
                cfg.Style = DesignStyle.Compact;
            else if (st.Contains("lux") || st.Contains("premium") || st.Contains("large"))
                cfg.Style = DesignStyle.Luxury;

            if (overrideList == null) return cfg;

            foreach (string raw in overrideList)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                // Allow comma/semicolon-separated bundles from FurniFlow Options component
                string[] parts = raw.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string k = part.Trim().ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
                    if (string.IsNullOrEmpty(k) || k == "auto" || k == "default") continue;

                    // Sofa typologies
                    if (k == "lsofa" || k == "ltypesofa" || k == "lshapedsofa" || k == "sectional")
                        cfg.Sofa = SofaTypology.LShape;
                    else if (k == "3+2" || k == "3+2sofa" || k == "3plus2" || k == "twosofa" || k == "twosofas" || k == "3and2")
                        cfg.Sofa = SofaTypology.ThreePlusTwo;
                    else if (k == "3+1+1" || k == "3+1+1sofa" || k == "3plus1plus1" || k == "sofachairs")
                        cfg.Sofa = SofaTypology.ThreePlusOneOne;
                    else if (k == "usofa" || k == "ushapedsofa" || k == "utypesofa")
                        cfg.Sofa = SofaTypology.UShape;
                    else if (k == "singlesofa" || k == "compactsofa" || k == "3seater")
                        cfg.Sofa = SofaTypology.CompactSingle;

                    // Bed typologies
                    else if (k == "king" || k == "kingbed") cfg.Bed = BedTypology.King;
                    else if (k == "queen" || k == "queenbed") cfg.Bed = BedTypology.Queen;
                    else if (k == "single" || k == "singlebed") cfg.Bed = BedTypology.Single;
                    else if (k == "twin" || k == "twinbed" || k == "twinbeds" || k == "twobeds") cfg.Bed = BedTypology.TwinBeds;

                    // Dining typologies
                    else if (k == "round4" || k == "round4seater" || k == "rounddining") cfg.Dining = DiningTypology.Round4;
                    else if (k == "round6" || k == "round6seater") cfg.Dining = DiningTypology.Round6;
                    else if (k == "4seater" || k == "4p" || k == "rect4") cfg.Dining = DiningTypology.Rect4;
                    else if (k == "6seater" || k == "6p" || k == "rect6") cfg.Dining = DiningTypology.Rect6;
                    else if (k == "8seater" || k == "8p" || k == "rect8") cfg.Dining = DiningTypology.Rect8;

                    // Kitchen typologies
                    else if (k == "straightkitchen" || k == "linearkitchen") cfg.Kitchen = KitchenTypology.Straight;
                    else if (k == "lkitchen" || k == "lshapedkitchen") cfg.Kitchen = KitchenTypology.LShape;
                    else if (k == "parallelkitchen" || k == "galleykitchen") cfg.Kitchen = KitchenTypology.Parallel;
                    else if (k == "islandkitchen" || k == "island") cfg.Kitchen = KitchenTypology.Island;

                    // Office typologies
                    else if (k == "bench" || k == "benchpods" || k == "clusters" || k == "pods") cfg.Office = OfficeTypology.BenchClusters;
                    else if (k == "linear" || k == "linearrows" || k == "rows") cfg.Office = OfficeTypology.LinearRows;
                    else if (k == "executive" || k == "cabin" || k == "executivecabin") cfg.Office = OfficeTypology.ExecutiveCabin;

                    // Meeting typologies
                    else if (k == "boardroom" || k == "rectmeeting") cfg.Meeting = MeetingTypology.BoardroomRect;
                    else if (k == "oval" || k == "ovalmeeting" || k == "boat") cfg.Meeting = MeetingTypology.Oval;
                    else if (k == "ushape" || k == "ushapemeeting" || k == "umeeting") cfg.Meeting = MeetingTypology.UShape;

                    // Library typologies
                    else if (k == "stacksandreading" || k == "mixedlibrary") cfg.Library = LibraryTypology.StacksAndReading;
                    else if (k == "readinghall" || k == "readingonly") cfg.Library = LibraryTypology.ReadingHall;
                    else if (k == "archivestacks" || k == "stacksonly") cfg.Library = LibraryTypology.ArchiveStacks;

                    // Auditorium typologies
                    else if (k == "centeraisle" || k == "centralaisle") cfg.Auditorium = AuditoriumTypology.CenterAisle;
                    else if (k == "twinaisles" || k == "sideaisles") cfg.Auditorium = AuditoriumTypology.TwinSideAisles;
                    else if (k == "classroom" || k == "classroomtables" || k == "lecture") cfg.Auditorium = AuditoriumTypology.ClassroomTables;

                    // Bathroom & extras
                    else if (k == "tub" || k == "bathtub") cfg.Bath = BathTypology.Bathtub;
                    else if (k == "shower") cfg.Bath = BathTypology.Shower;
                    else if (k == "multistall" || k == "commercialtoilet") cfg.Bath = BathTypology.CommercialMultiStall;
                    else if (k == "slidingwardrobe" || k == "sliding") cfg.SlidingWardrobe = true;
                    else if (k == "nodesk") cfg.NoDesk = true;
                    else if (k == "nodining") cfg.NoDining = true;
                    else if (k == "adddining") cfg.ForceAddDining = true;
                }
            }

            return cfg;
        }
    }
}
