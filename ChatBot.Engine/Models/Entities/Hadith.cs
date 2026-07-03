using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Hadith
{
    public long Id { get; set; }

    public int Bookid { get; set; }

    public int Chapterid { get; set; }

    public string Hadithnumber { get; set; } = null!;

    public string? Narratorenglish { get; set; }

    public string? Narratorurdu { get; set; }

    public string? Narratorarabic { get; set; }

    public string? Textenglish { get; set; }

    public string? Texturdu { get; set; }

    public string? Textarabic { get; set; }

    public string? Volume { get; set; }

    public string? Grade { get; set; }

    public virtual Hadithbook Book { get; set; } = null!;

    public virtual Hadithchapter Chapter { get; set; } = null!;
}
