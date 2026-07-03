using System;
using System.Collections.Generic;
using Pgvector;

namespace ChatBot.Engine.Models.Entities;

public partial class Embedding
{
    public long Id { get; set; }

    public string Sourcetype { get; set; } = null!;

    public long Sourceid { get; set; }

    public string Model { get; set; } = null!;

    public string Content { get; set; } = null!;

    public Vector Vector { get; set; } = null!;

    public DateTime Createdat { get; set; }
}
