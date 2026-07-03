using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Hadithbook
{
    public int Id { get; set; }

    public string Bookname { get; set; } = null!;

    public string Writername { get; set; } = null!;

    public string? Writerdeath { get; set; }

    public string Slug { get; set; } = null!;

    public int? Hadithscount { get; set; }

    public int? Chapterscount { get; set; }

    public virtual ICollection<Hadithchapter> Hadithchapters { get; set; } = new List<Hadithchapter>();

    public virtual ICollection<Hadith> Hadiths { get; set; } = new List<Hadith>();
}
