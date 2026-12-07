namespace VetKlinik.Models
{
    // DayOfWeek ingilizce oldugu icin ekranda turkce gostermek icin
    public static class Gunler
    {
        public static string TurkceAd(DayOfWeek gun)
        {
            switch (gun)
            {
                case DayOfWeek.Monday: return "Pazartesi";
                case DayOfWeek.Tuesday: return "Salı";
                case DayOfWeek.Wednesday: return "Çarşamba";
                case DayOfWeek.Thursday: return "Perşembe";
                case DayOfWeek.Friday: return "Cuma";
                case DayOfWeek.Saturday: return "Cumartesi";
                default: return "Pazar";
            }
        }

        // listelerde pazartesiden baslasin diye (DayOfWeek'te pazar 0)
        public static int Sira(DayOfWeek gun)
        {
            return gun == DayOfWeek.Sunday ? 7 : (int)gun;
        }

        public static List<DayOfWeek> HaftaninGunleri()
        {
            return new List<DayOfWeek>
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };
        }
    }
}
