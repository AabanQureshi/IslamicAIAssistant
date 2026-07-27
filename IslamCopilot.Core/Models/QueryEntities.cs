namespace IslamCopilot.Core.Models
{
    public class QueryEntities
    {
        public int? Surah { get; set; }

        public int? Ayah { get; set; }

        public int? Juz { get; set; }

        public int? Manzil { get; set; }

        public int? Ruku { get; set; }

        // Hadith
        public string? Book { get; set; }

        public int? Chapter { get; set; }
        public string? Topic { get; set; }

        public string? HadithNumber { get; set; }

        public string? Scholar { get; set; }
    }
}
