using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Translation
{
    public long Id { get; set; }

    public long Ayahid { get; set; }

    public string Language { get; set; } = null!;

    public string? Translator { get; set; }

    public string Text { get; set; } = null!;

    public virtual Ayah Ayah { get; set; } = null!;
}
