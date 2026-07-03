using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Tafsir
{
    public long Id { get; set; }

    public long Ayahid { get; set; }

    public string Language { get; set; } = null!;

    public string Scholar { get; set; } = null!;

    public string Text { get; set; } = null!;

    public virtual Ayah Ayah { get; set; } = null!;
}
