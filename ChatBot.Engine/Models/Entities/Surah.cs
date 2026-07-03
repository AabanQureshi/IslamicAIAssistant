using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Surah
{
    public int Id { get; set; }

    public int Number { get; set; }

    public string Namearabic { get; set; } = null!;

    public string Nametransliteration { get; set; } = null!;

    public string Nameenglish { get; set; } = null!;

    public string Revelationtype { get; set; } = null!;

    public int Totalayahs { get; set; }

    public int Revelationorder { get; set; }

    public int Rukus { get; set; }

    public int Startindex { get; set; }

    public virtual ICollection<Ayah> Ayahs { get; set; } = new List<Ayah>();

    public virtual ICollection<Quranmetadatum> Quranmetadata { get; set; } = new List<Quranmetadatum>();
}
