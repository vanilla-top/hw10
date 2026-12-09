using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp6;

public class BooksContext : DbContext
{
    public const string DbFileName = "books.db";
    public const string ConnectionString = "Data Source=" + DbFileName;

    public DbSet<Book> Books { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var builder = new SqliteConnectionStringBuilder(ConnectionString);
        builder.DataSource = Path.Combine(AppContext.BaseDirectory, DbFileName);
        optionsBuilder.UseSqlite(builder.ConnectionString);
    }
}
