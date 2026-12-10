namespace VetKlinik.Dtos
{
    public class HayvanDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public string Tur { get; set; } = "";
        public string? Irk { get; set; }
        public DateTime DogumTarihi { get; set; }
        public string Yas { get; set; } = "";
        public double Kilo { get; set; }
    }

    public class AsiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = "";
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
    }

    // bir hayvanin asi gecmisi ve yaklasan asilari
    public class AsiTakvimiDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = "";
        public List<AsiDto> GecmisAsilar { get; set; } = new List<AsiDto>();
        public List<AsiDto> YaklasanAsilar { get; set; } = new List<AsiDto>();
        public List<AsiDto> GecikenAsilar { get; set; } = new List<AsiDto>();
    }
}
