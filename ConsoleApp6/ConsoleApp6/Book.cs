using System;

namespace ConsoleApp6;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public int Year { get; set; }
    public decimal Price { get; set; }
    public DateTime AddedAt { get; set; }
    public bool IsAvailable { get; set; }
}
