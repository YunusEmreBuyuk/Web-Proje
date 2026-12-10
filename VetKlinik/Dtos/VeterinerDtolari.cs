namespace VetKlinik.Dtos
{
    // API entity yerine bu siniflari donuyor.
    // boylece sifre, kullanici id gibi alanlar disari cikmiyor ve dongusel iliski (veteriner -> hizmet -> veteriner) olmuyor

    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public List<string> UzmanlikAlanlari { get; set; } = new List<string>();
        public string? KlinikAdi { get; set; }
        public List<string> Hizmetler { get; set; } = new List<string>();
    }

    public class UygunHekimDto
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = "";
        public string UzmanlikAlani { get; set; } = "";
        public List<string> BosSaatler { get; set; } = new List<string>();
    }
}
