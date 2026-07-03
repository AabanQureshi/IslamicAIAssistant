using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Quranmetadatum
{
    public long Id { get; set; }

    public string Type { get; set; } = null!;

    public int Number { get; set; }

    public int Surahid { get; set; }

    public long Ayahid { get; set; }

    public virtual Ayah Ayah { get; set; } = null!;

    public virtual Surah Surah { get; set; } = null!;
}
