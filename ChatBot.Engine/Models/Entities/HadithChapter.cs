using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Hadithchapter
{
    public int Id { get; set; }

    public int Bookid { get; set; }

    public int Chapternumber { get; set; }

    public string? Titleenglish { get; set; }

    public string? Titleurdu { get; set; }

    public string? Titlearabic { get; set; }

    public virtual Hadithbook Book { get; set; } = null!;

    public virtual ICollection<Hadith> Hadiths { get; set; } = new List<Hadith>();
}
