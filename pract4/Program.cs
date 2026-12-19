using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

record Student(string Name, string Group);

record Grade(string StudentName, string Subject, int Score);

record RatingRow(
    int Place,
    string Name,
    string Group,
    double? Average,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note);

record RatingReport(DateTime CreatedAt, int StudentsCount, int GradesCount, List<RatingRow> Rating);

class Program
{
    static readonly List<Student> Students = new()
    {
        new("Бондаренко Ірина", "ПІ-24Б"),
        new("Гнатюк Максим", "КІ-24Б"),
        new("Дмитренко Олег", "БС-24б"),
        new("Коваль Анна", "ПІ-25б"),
        new("Левченко Софія", "КІ-25б"),
        new("Мельник Андрій", "БС-25б"),
        new("Петренко Юлія", "ПІ-26б"),
        new("Савчук Денис", "КІ-26б"),
        new("Ткаченко Марія", "БС-26б")
    };

    static List<Grade> _grades = new();

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.Unicode;

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Зведена відомість успішності ===");
            Console.WriteLine($"Завантажено оцінок: {_grades.Count}");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Завантажити оцінки (одночасно)");
            Console.WriteLine("3. Завантажити оцінки (послідовно)");
            Console.WriteLine("4. Рейтинг студентів");
            Console.WriteLine("5. Середній бал з кожного предмета в кожній групі");
            Console.WriteLine("6. Боржники");
            Console.WriteLine("7. Студенти групи з балом не нижче порогу");
            Console.WriteLine("8. Зберегти рейтинг у JSON");

            int choice = ReadInt("Ваш вибір: ", 1, 8);

            switch (choice)
            {
                case 1: isRunning = false; break;
                case 2: await LoadParallelAsync(); break;
                case 3: await LoadSequentialAsync(); break;
                case 4: ShowRating(); break;
                case 5: ShowSubjectAverages(); break;
                case 6: ShowDebtors(); break;
                case 7: ShowGroupAboveThreshold(); break;
                case 8: await SaveRatingAsync(); break;
            }
        }

        Console.WriteLine("Роботу завершено.");
    }

    static async Task<List<Grade>> LoadMathAsync()
    {
        await Task.Delay(1500);
        const string s = "Вища математика";
        return new()
        {
            new("Бондаренко Ірина", s, 92), new("Гнатюк Максим", s, 55),
            new("Дмитренко Олег", s, 74), new("Коваль Анна", s, 88),
            new("Левченко Софія", s, 67), new("Мельник Андрій", s, 81),
            new("Петренко Юлія", s, 95), new("Савчук Денис", s, 48)
        };
    }

    static async Task<List<Grade>> LoadProgrammingAsync()
    {
        await Task.Delay(1000);
        const string s = "Програмування";
        return new()
        {
            new("Бондаренко Ірина", s, 97), new("Гнатюк Максим", s, 78),
            new("Дмитренко Олег", s, 85), new("Коваль Анна", s, 90),
            new("Мельник Андрій", s, 58), new("Петренко Юлія", s, 88),
            new("Савчук Денис", s, 71)
        };
    }

    static async Task<List<Grade>> LoadEnglishAsync()
    {
        await Task.Delay(2000);
        const string s = "Англійська мова";
        return new()
        {
            new("Бондаренко Ірина", s, 84), new("Гнатюк Максим", s, 62),
            new("Коваль Анна", s, 90), new("Левченко Софія", s, 76),
            new("Мельник Андрій", s, 69), new("Петренко Юлія", s, 91),
            new("Савчук Денис", s, 64), new("Дмитренко Олег", s, 59)
        };
    }

    static async Task LoadParallelAsync()
    {
        Console.WriteLine("Завантаження з трьох кафедр одночасно...");
        Stopwatch sw = Stopwatch.StartNew();

        List<Grade>[] results = await Task.WhenAll(LoadMathAsync(), LoadProgrammingAsync(), LoadEnglishAsync());

        sw.Stop();
        _grades = results.SelectMany(list => list).ToList();
        Console.WriteLine($"Отримано {_grades.Count} оцінок за {sw.ElapsedMilliseconds} мс.");
    }

    static async Task LoadSequentialAsync()
    {
        Console.WriteLine("Завантаження з трьох кафедр по черзі...");
        Stopwatch sw = Stopwatch.StartNew();

        List<Grade> grades = new();
        grades.AddRange(await LoadMathAsync());
        grades.AddRange(await LoadProgrammingAsync());
        grades.AddRange(await LoadEnglishAsync());

        sw.Stop();
        _grades = grades;
        Console.WriteLine($"Отримано {_grades.Count} оцінок за {sw.ElapsedMilliseconds} мс.");
    }

    static bool EnsureLoaded()
    {
        if (_grades.Count > 0)
            return true;

        Console.WriteLine("Спочатку завантажте оцінки (пункт 2 або 3).");
        return false;
    }
 
    static List<RatingRow> BuildRating()
    {
        return Students
            .GroupJoin(_grades,
                student => student.Name,
                grade => grade.StudentName,
                (student, grades) => new
                {
                    student.Name,
                    student.Group,
                    Average = grades.Any() ? Math.Round(grades.Average(g => g.Score), 2) : (double?)null
                })
            .OrderByDescending(x => x.Average.HasValue)
            .ThenByDescending(x => x.Average)
            .ThenBy(x => x.Name)
            .Select((x, i) => new RatingRow(i + 1, x.Name, x.Group, x.Average, x.Average.HasValue ? null : "немає оцінок"))
            .ToList();
    }

    static void ShowRating()
    {
        if (!EnsureLoaded()) return;

        foreach (RatingRow row in BuildRating())
        {
            string average = row.Average.HasValue ? $"{row.Average:F2}" : row.Note ?? "";
            Console.WriteLine($"{row.Place,2}. {row.Name,-20} {row.Group,-6} {average}");
        }
    }

    static void ShowSubjectAverages()
    {
        if (!EnsureLoaded()) return;

        var stats =
            from grade in _grades
            join student in Students on grade.StudentName equals student.Name
            group grade by new { student.Group, grade.Subject } into g
            orderby g.Key.Group, g.Key.Subject
            select new
            {
                g.Key.Group,
                g.Key.Subject,
                Count = g.Count(),
                Average = g.Average(x => x.Score)
            };

        string? currentGroup = null;
        foreach (var item in stats)
        {
            if (item.Group != currentGroup)
            {
                currentGroup = item.Group;
                Console.WriteLine($"\nГрупа {currentGroup}");
            }
            Console.WriteLine($"  {item.Subject,-18} середній бал {item.Average,6:F2} (оцінок: {item.Count})");
        }
    }

    static void ShowDebtors()
    {
        if (!EnsureLoaded()) return;

        var debtors = Students
            .Select(s => new
            {
                s.Name,
                s.Group,
                Grades = _grades.Where(g => g.StudentName == s.Name).ToList()
            })
            .Where(s => s.Grades.Any(g => g.Score < 60))
            .Select(s => new
            {
                s.Name,
                s.Group,
                Subjects = s.Grades.Where(g => g.Score < 60).Select(g => $"{g.Subject} ({g.Score})")
            })
            .OrderBy(s => s.Name)
            .ToList();

        if (debtors.Count == 0)
        {
            Console.WriteLine("Боржників немає.");
            return;
        }

        foreach (var d in debtors)
            Console.WriteLine($"{d.Name} ({d.Group}): {string.Join(", ", d.Subjects)}");
    }

    static void ShowGroupAboveThreshold()
    {
        if (!EnsureLoaded()) return;

        string group = ReadString("Назва групи: ").Trim();

        if (!Students.Any(s => s.Group.Equals(group, StringComparison.OrdinalIgnoreCase)))
        {
            Console.WriteLine("Групу не знайдено.");
            return;
        }

        int threshold = ReadInt("Поріг середнього балу (0-100): ", 0, 100);

        var result = BuildRating()
            .Where(r => r.Group.Equals(group, StringComparison.OrdinalIgnoreCase))
            .Where(r => r.Average >= threshold)
            .ToList();

        if (result.Count == 0)
        {
            Console.WriteLine("Немає студентів, що відповідають умові.");
            return;
        }

        foreach (RatingRow row in result)
            Console.WriteLine($"{row.Name,-20} {row.Average:F2}");
    }

    static async Task SaveRatingAsync()
    {
        if (!EnsureLoaded()) return;

        string path = ReadString("Ім'я файлу (Enter – rating.json): ").Trim();
        if (path.Length == 0)
            path = "rating.json";
        else if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            path += ".json";

        JsonSerializerOptions options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        RatingReport report = new(DateTime.Now, Students.Count, _grades.Count, BuildRating());

        try
        {
            string json = JsonSerializer.Serialize(report, options);
            await File.WriteAllTextAsync(path, json, new UTF8Encoding(false));
            Console.WriteLine($"Рейтинг збережено у файл {Path.GetFullPath(path)}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Помилка запису файлу: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Немає доступу до файлу: {ex.Message}");
        }
    }

    static string ReadString(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}
