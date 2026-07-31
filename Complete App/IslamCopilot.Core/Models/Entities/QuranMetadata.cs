using IslamCopilot.Core.Models.Enums;

namespace IslamCopilot.Core.Models.Entities
{
    public class QuranMetadata
    {
        public long Id { get; set; }

        public MetadataType Type { get; set; }

        public int Number { get; set; }

        public int SurahId { get; set; }

        public long AyahId { get; set; }

        public Surah Surah { get; set; } = null!;

        public Ayah Ayah { get; set; } = null!;
    }
}
