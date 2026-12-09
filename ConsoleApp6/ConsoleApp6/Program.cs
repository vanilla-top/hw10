using System;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp6;

internal static class Program
{
    private const int TitleWidth = 26;
    private const int AuthorWidth = 20;

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        using var db = new BooksContext();

        try
        {
            db.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Не удалось создать или открыть базу данных: " + ex.Message);
            return;
        }

        Console.WriteLine("База данных готова. Файл: " + System.IO.Path.Combine(AppContext.BaseDirectory, BooksContext.DbFileName));

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Книги в библиотеке ===");
            Console.WriteLine("1. Показать список");
            Console.WriteLine("2. Добавить книгу");
            Console.WriteLine("3. Изменить книгу");
            Console.WriteLine("4. Удалить книгу");
            Console.WriteLine("0. Выход");
            Console.Write("Выберите пункт: ");

            var choice = (Console.ReadLine() ?? "").Trim();

            try
            {
                switch (choice)
                {
                    case "1":
                        ShowBooks(db);
                        break;
                    case "2":
                        AddBook(db);
                        break;
                    case "3":
                        EditBook(db);
                        break;
                    case "4":
                        DeleteBook(db);
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("Нет такого пункта меню.");
                        break;
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                Console.WriteLine("Запись не найдена или уже удалена. Обновите список и повторите.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при работе с базой данных: " + ex.Message);
            }
        }
    }

    private static void ShowBooks(BooksContext db)
    {
        Console.Write("Фильтр по названию или автору (Enter - без фильтра): ");
        var filter = (Console.ReadLine() ?? "").Trim();

        var books = db.Books
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Year)
            .ToList();

        if (filter.Length > 0)
        {
            books = books
                .Where(b => b.Title.Contains(filter, StringComparison.OrdinalIgnoreCase)
                            || b.Author.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (books.Count == 0)
        {
            Console.WriteLine("Записей нет.");
            return;
        }

        PrintHeader();
        foreach (var book in books)
        {
            PrintRow(book);
        }

        Console.WriteLine("Всего записей: " + books.Count);
    }

    private static void AddBook(BooksContext db)
    {
        var title = ReadRequired("Название: ");
        var author = ReadRequired("Автор: ");
        var isbn = ReadIsbn("ISBN (10 или 13 цифр): ", db, 0);
        var year = ReadInt("Год издания: ", 1400, DateTime.Now.Year + 1);
        var price = ReadDecimal("Цена: ", 0m, 1_000_000m);
        var addedAt = ReadDate("Дата поступления (дд.мм.гггг, Enter - сегодня): ", DateTime.Today);
        var isAvailable = ReadBool("Доступна читателям (д/н, Enter - да): ", true);

        var book = new Book
        {
            Title = title,
            Author = author,
            Isbn = isbn,
            Year = year,
            Price = price,
            AddedAt = addedAt,
            IsAvailable = isAvailable
        };

        db.Books.Add(book);

        try
        {
            db.SaveChanges();
            Console.WriteLine($"Книга добавлена, Id = {book.Id}.");
        }
        catch (Exception ex)
        {
            db.Entry(book).State = EntityState.Detached;
            Console.WriteLine("Не удалось сохранить книгу: " + ex.Message);
        }
    }

    private static void EditBook(BooksContext db)
    {
        var id = ReadInt("Id книги для изменения: ", 1, int.MaxValue);

        var book = db.Books.FirstOrDefault(b => b.Id == id);
        if (book == null)
        {
            Console.WriteLine($"Книга с Id = {id} не найдена.");
            return;
        }

        Console.WriteLine("Текущие данные:");
        PrintHeader();
        PrintRow(book);
        Console.WriteLine("Enter - оставить прежнее значение.");

        var title = ReadOptional($"Название [{book.Title}]: ");
        if (title != null)
        {
            book.Title = title;
        }

        var author = ReadOptional($"Автор [{book.Author}]: ");
        if (author != null)
        {
            book.Author = author;
        }

        var isbn = ReadOptionalIsbn($"ISBN [{book.Isbn}]: ", db, book.Id);
        if (isbn != null)
        {
            book.Isbn = isbn;
        }

        var year = ReadOptionalInt($"Год издания [{book.Year}]: ", 1400, DateTime.Now.Year + 1);
        if (year != null)
        {
            book.Year = year.Value;
        }

        var price = ReadOptionalDecimal($"Цена [{book.Price:0.00}]: ", 0m, 1_000_000m);
        if (price != null)
        {
            book.Price = price.Value;
        }

        var addedAt = ReadOptionalDate($"Дата поступления [{book.AddedAt:dd.MM.yyyy}]: ");
        if (addedAt != null)
        {
            book.AddedAt = addedAt.Value;
        }

        var isAvailable = ReadOptionalBool($"Доступна читателям [{(book.IsAvailable ? "д" : "н")}]: ");
        if (isAvailable != null)
        {
            book.IsAvailable = isAvailable.Value;
        }

        try
        {
            db.SaveChanges();
            Console.WriteLine("Данные книги обновлены.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Не удалось сохранить изменения: " + ex.Message);
        }
    }

    private static void DeleteBook(BooksContext db)
    {
        var id = ReadInt("Id книги для удаления: ", 1, int.MaxValue);

        var book = db.Books.FirstOrDefault(b => b.Id == id);
        if (book == null)
        {
            Console.WriteLine($"Книга с Id = {id} не найдена.");
            return;
        }

        Console.WriteLine("Будет удалена запись:");
        PrintHeader();
        PrintRow(book);

        if (!ReadBool("Подтвердить удаление (д/н): ", false))
        {
            Console.WriteLine("Удаление отменено.");
            return;
        }

        db.Books.Remove(book);

        try
        {
            db.SaveChanges();
            Console.WriteLine("Книга удалена.");
        }
        catch (DbUpdateConcurrencyException)
        {
            Console.WriteLine("Книга уже удалена другим пользователем.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Не удалось удалить книгу: " + ex.Message);
        }
    }

    private static void PrintHeader()
    {
        var lineWidth = 4 + 1 + TitleWidth + 1 + AuthorWidth + 1 + 15 + 1 + 5 + 1 + 9 + 1 + 12 + 1 + 9;
        Console.WriteLine(new string('-', lineWidth));
        Console.WriteLine(
            $"{Pad("Id", 4)} {Pad("Название", TitleWidth)} {Pad("Автор", AuthorWidth)} " +
            $"{Pad("ISBN", 15)} {Pad("Год", 5)} {Pad("Цена", 9)} {Pad("Дата", 12)} Доступна");
        Console.WriteLine(new string('-', lineWidth));
    }

    private static void PrintRow(Book book)
    {
        Console.WriteLine(
            $"{book.Id,4} {Pad(Cut(book.Title, TitleWidth), TitleWidth)} {Pad(Cut(book.Author, AuthorWidth), AuthorWidth)} " +
            $"{Pad(book.Isbn, 15)} {book.Year,5} {book.Price,9:0.00} {book.AddedAt,12:dd.MM.yyyy} {(book.IsAvailable ? "да" : "нет")}");
    }

    private static string Pad(string value, int width)
    {
        return value.PadRight(width);
    }

    private static string Cut(string value, int width)
    {
        if (value.Length <= width)
        {
            return value;
        }

        return value.Substring(0, width - 1) + "…";
    }

    private static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var value = (Console.ReadLine() ?? "").Trim();
            if (value.Length > 0)
            {
                return value;
            }

            Console.WriteLine("Поле не может быть пустым.");
        }
    }

    private static string? ReadOptional(string prompt)
    {
        Console.Write(prompt);
        var value = (Console.ReadLine() ?? "").Trim();
        return value.Length == 0 ? null : value;
    }

    private static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            var text = ReadRequired(prompt);
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Введите целое число от {min} до {max}.");
        }
    }

    private static int? ReadOptionalInt(string prompt, int min, int max)
    {
        while (true)
        {
            var text = ReadOptional(prompt);
            if (text == null)
            {
                return null;
            }

            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                if (value < min || value > max)
                {
                    Console.WriteLine($"Введите целое число от {min} до {max}.");
                    continue;
                }

                return value;
            }

            Console.WriteLine("Это не целое число.");
        }
    }

    private static decimal ReadDecimal(string prompt, decimal min, decimal max)
    {
        while (true)
        {
            var value = TryReadDecimal(ReadRequired(prompt));
            if (value == null)
            {
                Console.WriteLine("Это не число.");
                continue;
            }

            if (value < min || value > max)
            {
                Console.WriteLine($"Введите число от {min} до {max}.");
                continue;
            }

            return value.Value;
        }
    }

    private static decimal? ReadOptionalDecimal(string prompt, decimal min, decimal max)
    {
        while (true)
        {
            var text = ReadOptional(prompt);
            if (text == null)
            {
                return null;
            }

            var value = TryReadDecimal(text);
            if (value == null)
            {
                Console.WriteLine("Это не число.");
                continue;
            }

            if (value < min || value > max)
            {
                Console.WriteLine($"Введите число от {min} до {max}.");
                continue;
            }

            return value;
        }
    }

    private static decimal? TryReadDecimal(string text)
    {
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value))
        {
            return value;
        }

        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            return value;
        }

        return null;
    }

    private static string ReadIsbn(string prompt, BooksContext db, int excludeId)
    {
        while (true)
        {
            var isbn = NormalizeIsbn(ReadRequired(prompt));
            var error = ValidateIsbn(isbn, db, excludeId);
            if (error == null)
            {
                return isbn;
            }

            Console.WriteLine(error);
        }
    }

    private static string? ReadOptionalIsbn(string prompt, BooksContext db, int excludeId)
    {
        while (true)
        {
            var text = ReadOptional(prompt);
            if (text == null)
            {
                return null;
            }

            var isbn = NormalizeIsbn(text);
            var error = ValidateIsbn(isbn, db, excludeId);
            if (error == null)
            {
                return isbn;
            }

            Console.WriteLine(error);
        }
    }

    private static string NormalizeIsbn(string text)
    {
        return new string(text.Where(char.IsDigit).ToArray());
    }

    private static string? ValidateIsbn(string isbn, BooksContext db, int excludeId)
    {
        if (isbn.Length != 10 && isbn.Length != 13)
        {
            return "ISBN должен содержать 10 или 13 цифр.";
        }

        if (db.Books.Any(b => b.Isbn == isbn && b.Id != excludeId))
        {
            return "Книга с таким ISBN уже есть в каталоге.";
        }

        return null;
    }

    private static DateTime ReadDate(string prompt, DateTime defaultValue)
    {
        while (true)
        {
            Console.Write(prompt);
            var text = (Console.ReadLine() ?? "").Trim();
            if (text.Length == 0)
            {
                return defaultValue;
            }

            if (DateTime.TryParseExact(text, new[] { "dd.MM.yyyy", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }

            Console.WriteLine("Неверная дата. Формат: дд.мм.гггг.");
        }
    }

    private static DateTime? ReadOptionalDate(string prompt)
    {
        while (true)
        {
            var text = ReadOptional(prompt);
            if (text == null)
            {
                return null;
            }

            if (DateTime.TryParseExact(text, new[] { "dd.MM.yyyy", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }

            Console.WriteLine("Неверная дата. Формат: дд.мм.гггг.");
        }
    }

    private static bool ReadBool(string prompt, bool defaultValue)
    {
        while (true)
        {
            Console.Write(prompt);
            var text = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (text.Length == 0)
            {
                return defaultValue;
            }

            if (text == "д" || text == "да" || text == "y" || text == "yes" || text == "1")
            {
                return true;
            }

            if (text == "н" || text == "нет" || text == "n" || text == "no" || text == "0")
            {
                return false;
            }

            Console.WriteLine("Ответьте «д» или «н».");
        }
    }

    private static bool? ReadOptionalBool(string prompt)
    {
        while (true)
        {
            var text = ReadOptional(prompt);
            if (text == null)
            {
                return null;
            }

            text = text.ToLowerInvariant();
            if (text == "д" || text == "да" || text == "y" || text == "yes" || text == "1")
            {
                return true;
            }

            if (text == "н" || text == "нет" || text == "n" || text == "no" || text == "0")
            {
                return false;
            }

            Console.WriteLine("Ответьте «д» или «н».");
        }
    }
}
