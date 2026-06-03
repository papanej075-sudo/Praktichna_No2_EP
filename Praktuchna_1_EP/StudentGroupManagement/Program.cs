using StudentGroupManagement.Models;

namespace StudentGroupManagement;

internal static class Program
{
    private const int PageSize = 10;
    private const string DefaultDataFile = "group_data.json";

    private static StudentGroup _group = CreateDefaultGroup();

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        Console.WriteLine("╔══════════════════════════════════════════════════╗");
        Console.WriteLine("║   Система управління навчальною групою студентів ║");
        Console.WriteLine("╚══════════════════════════════════════════════════╝");
        Console.WriteLine($"Поточна група: {_group.Name} ({_group.Specialty}, {_group.Course} курс)");

        var running = true;
        while (running)
        {
            ShowMenu();
            var choice = Console.ReadLine()?.Trim();

            try
            {
                running = choice switch
                {
                    "1" => ExecuteAndContinue(AddStudent),
                    "2" => ExecuteAndContinue(RemoveStudent),
                    "3" => ExecuteAndContinue(ShowAllStudents),
                    "4" => ExecuteAndContinue(SearchStudent),
                    "5" => ExecuteAndContinue(EditStudent),
                    "6" => ExecuteAndContinue(ShowExcellentAndFailing),
                    "7" => ExecuteAndContinue(ShowStatistics),
                    "8" => ExecuteAndContinue(SaveGroup),
                    "9" => ExecuteAndContinue(LoadGroup),
                    "0" => false,
                    _ => HandleInvalidChoice()
                };
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Помилка: {ex.Message}");
                Console.ResetColor();
            }

            if (running)
            {
                Console.WriteLine("\nНатисніть Enter для продовження...");
                Console.ReadLine();
            }
        }

        Console.WriteLine("До побачення!");
    }

    private static bool ExecuteAndContinue(Action action)
    {
        action();
        return true;
    }

    private static bool HandleInvalidChoice()
    {
        Console.WriteLine("Невірний пункт меню. Спробуйте ще раз.");
        return true;
    }

    private static void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("┌─────────────────────────────────────────────┐");
        Console.WriteLine("│                    МЕНЮ                     │");
        Console.WriteLine("├─────────────────────────────────────────────┤");
        Console.WriteLine("│  1. Додати студента                         │");
        Console.WriteLine("│  2. Видалити студента                       │");
        Console.WriteLine("│  3. Вивести всіх студентів (по 10)          │");
        Console.WriteLine("│  4. Пошук студента                          │");
        Console.WriteLine("│  5. Редагування даних студента              │");
        Console.WriteLine("│  6. Відмінники / студенти з балом < 60      │");
        Console.WriteLine("│  7. Статистика групи                        │");
        Console.WriteLine("│  8. Зберегти групу у файл                   │");
        Console.WriteLine("│  9. Завантажити групу з файлу               │");
        Console.WriteLine("│  0. Вийти                                   │");
        Console.WriteLine("└─────────────────────────────────────────────┘");
        Console.Write("Оберіть пункт: ");
    }

    private static StudentGroup CreateDefaultGroup() => new()
    {
        Name = "ІПЗ-21",
        Specialty = "122 — Комп'ютерні науки",
        Course = 2
    };

    private static void AddStudent()
    {
        Console.WriteLine("\n--- Додавання студента ---");

        Console.Write("Номер залікової (8 цифр): ");
        var recordBook = ReadRequiredLine();

        if (_group.FindStudent(recordBook) is not null)
        {
            throw new InvalidOperationException("Студент з таким номером залікової вже існує.");
        }

        Student.ValidateRecordBookNumber(recordBook);

        Console.Write("ПІБ: ");
        var fullName = ReadRequiredLine();

        Console.Write("Дата народження (dd.MM.yyyy): ");
        var birthDate = ReadDate();

        Console.Write("Email (Enter — пропустити): ");
        var email = Console.ReadLine()?.Trim();

        Console.Write("Дата зарахування (dd.MM.yyyy, Enter — сьогодні): ");
        var enrollmentInput = Console.ReadLine()?.Trim();
        var enrollmentDate = string.IsNullOrWhiteSpace(enrollmentInput)
            ? DateTime.Today
            : ParseDate(enrollmentInput);

        Console.Write("Середній бал (0-100): ");
        var grade = ReadDouble(0, 100);

        Console.Write("Нотатки (Enter — пропустити): ");
        var notes = Console.ReadLine()?.Trim() ?? string.Empty;

        var student = new Student
        {
            RecordBookNumber = recordBook,
            EnrollmentDate = enrollmentDate,
            FullName = fullName,
            DateOfBirth = birthDate,
            PersonalEmail = string.IsNullOrWhiteSpace(email) ? null : email,
            Notes = notes
        };

        student.UpdateAverageGrade(grade);

        Console.WriteLine("Додати оцінки за предметами? (y/n): ");
        if (Console.ReadLine()?.Trim().ToLowerInvariant() == "y")
        {
            AddGradesToJournal(student);
            student.SyncAverageFromJournal();
        }

        _group.AddStudent(student);
        Console.WriteLine($"Студента «{student.FullName}» успішно додано.");
    }

    private static void AddGradesToJournal(Student student)
    {
        while (true)
        {
            Console.Write("Назва предмета (Enter — завершити): ");
            var subject = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(subject))
            {
                break;
            }

            Console.Write($"Оцінка за «{subject}» (0-100): ");
            var grade = ReadDouble(0, 100);
            student.Journal.SetGrade(subject, grade);
        }
    }

    private static void RemoveStudent()
    {
        Console.WriteLine("\n--- Видалення студента ---");
        Console.Write("Номер залікової: ");
        var recordBook = ReadRequiredLine();

        if (_group.RemoveStudent(recordBook))
        {
            Console.WriteLine("Студента успішно видалено.");
        }
        else
        {
            Console.WriteLine("Студента не знайдено.");
        }
    }

    private static void ShowAllStudents()
    {
        Console.WriteLine("\n--- Список студентів ---");

        if (_group.GroupSize == 0)
        {
            Console.WriteLine("Група порожня.");
            return;
        }

        var students = _group.Students.OrderBy(s => s.FullName).ToList();
        var totalPages = (int)Math.Ceiling(students.Count / (double)PageSize);
        var currentPage = 1;

        while (true)
        {
            Console.WriteLine($"\nСторінка {currentPage}/{totalPages} (усього: {students.Count})");
            Console.WriteLine(new string('-', 70));
            Console.WriteLine($"{"№",-4} {"Залікова",-10} {"ПІБ",-25} {"Бал",6} {"Статус",-15}");
            Console.WriteLine(new string('-', 70));

            var pageItems = students.Skip((currentPage - 1) * PageSize).Take(PageSize);
            var index = (currentPage - 1) * PageSize + 1;
            foreach (var s in pageItems)
            {
                Console.WriteLine(
                    $"{index,-4} {s.RecordBookNumber,-10} {Truncate(s.FullName, 25),-25} {s.AverageGrade,6:F1} {Student.StatusToUkrainian(s.Status),-15}");
                index++;
            }

            if (totalPages == 1)
            {
                break;
            }

            Console.WriteLine("\n[n] — наступна, [p] — попередня, [q] — вихід");
            var nav = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (nav == "n" && currentPage < totalPages)
            {
                currentPage++;
            }
            else if (nav == "p" && currentPage > 1)
            {
                currentPage--;
            }
            else if (nav == "q")
            {
                break;
            }
        }
    }

    private static void SearchStudent()
    {
        Console.WriteLine("\n--- Пошук студента ---");
        Console.WriteLine("1 — за номером залікової");
        Console.WriteLine("2 — за ПІБ (точний збіг)");
        Console.WriteLine("3 — за ПІБ (частковий збіг)");
        Console.Write("Оберіть тип: ");
        var type = Console.ReadLine()?.Trim();

        Student? found = type switch
        {
            "1" => SearchByRecordBook(),
            "2" => SearchByName(exact: true),
            "3" => SearchByName(exact: false),
            _ => throw new ArgumentException("Невірний тип пошуку.")
        };

        if (found is null)
        {
            Console.WriteLine("Студента не знайдено.");
        }
        else
        {
            found.ShowDetailedInfo();
        }
    }

    private static Student? SearchByRecordBook()
    {
        Console.Write("Номер залікової: ");
        return _group.FindStudent(ReadRequiredLine());
    }

    private static Student? SearchByName(bool exact)
    {
        Console.Write("ПІБ: ");
        return _group.FindStudent(ReadRequiredLine(), exact);
    }

    private static void EditStudent()
    {
        Console.WriteLine("\n--- Редагування студента ---");
        Console.Write("Номер залікової: ");
        var student = _group.FindStudent(ReadRequiredLine())
                      ?? throw new InvalidOperationException("Студента не знайдено.");

        Console.WriteLine("Що редагувати?");
        Console.WriteLine("1 — ПІБ");
        Console.WriteLine("2 — Email");
        Console.WriteLine("3 — Середній бал");
        Console.WriteLine("4 — Статус");
        Console.WriteLine("5 — Нотатки");
        Console.WriteLine("6 — Оцінки за предметами");
        Console.Write("Оберіть: ");
        var choice = Console.ReadLine()?.Trim();

        switch (choice)
        {
            case "1":
                Console.Write("Нове ПІБ: ");
                student.FullName = ReadRequiredLine();
                break;
            case "2":
                Console.Write("Новий email (Enter — очистити): ");
                student.PersonalEmail = Console.ReadLine()?.Trim();
                break;
            case "3":
                Console.Write("Новий середній бал: ");
                student.UpdateAverageGrade(ReadDouble(0, 100));
                break;
            case "4":
                student.ChangeStatus(ReadStatus());
                break;
            case "5":
                Console.Write("Нотатки: ");
                student.Notes = Console.ReadLine()?.Trim() ?? string.Empty;
                break;
            case "6":
                AddGradesToJournal(student);
                student.SyncAverageFromJournal();
                break;
            default:
                throw new ArgumentException("Невірний пункт.");
        }

        Console.WriteLine("Дані оновлено.");
        student.ShowDetailedInfo();
    }

    private static void ShowExcellentAndFailing()
    {
        Console.WriteLine("\n--- Відмінники (бал >= 90) ---");
        var excellent = _group.GetExcellentStudents();
        if (excellent.Count == 0)
        {
            Console.WriteLine("Відмінників немає.");
        }
        else
        {
            foreach (var s in excellent)
            {
                Console.WriteLine($"  • {s.FullName} — {s.AverageGrade:F2} ({s.RecordBookNumber})");
            }
        }

        Console.WriteLine("\n--- Студенти з балом < 60 ---");
        var failing = _group.GetFailingStudents();
        if (failing.Count == 0)
        {
            Console.WriteLine("Таких студентів немає.");
        }
        else
        {
            foreach (var s in failing)
            {
                Console.WriteLine($"  • {s.FullName} — {s.AverageGrade:F2} ({s.RecordBookNumber})");
            }
        }
    }

    private static void ShowStatistics() => _group.ShowStatistics();

    private static void SaveGroup()
    {
        Console.WriteLine("\n--- Збереження ---");
        Console.Write($"Шлях до файлу (Enter — {DefaultDataFile}): ");
        var path = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(path))
        {
            path = DefaultDataFile;
        }

        _group.SaveToFile(path);
        Console.WriteLine($"Групу збережено у файл: {Path.GetFullPath(path)}");
    }

    private static void LoadGroup()
    {
        Console.WriteLine("\n--- Завантаження ---");
        Console.Write($"Шлях до файлу (Enter — {DefaultDataFile}): ");
        var path = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(path))
        {
            path = DefaultDataFile;
        }

        _group = StudentGroup.LoadFromFile(path);
        Console.WriteLine($"Групу «{_group.Name}» завантажено ({_group.GroupSize} студентів).");
    }

    private static StudentStatus ReadStatus()
    {
        Console.WriteLine("Статус: 1-Активний, 2-Академ. відпустка, 3-Відрахований, 4-Випускник");
        Console.Write("Оберіть: ");
        return Console.ReadLine()?.Trim() switch
        {
            "1" => StudentStatus.Active,
            "2" => StudentStatus.AcademicLeave,
            "3" => StudentStatus.Expelled,
            "4" => StudentStatus.Graduated,
            _ => throw new ArgumentException("Невірний статус.")
        };
    }

    private static string ReadRequiredLine()
    {
        var line = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new ArgumentException("Поле не може бути порожнім.");
        }

        return line;
    }

    private static double ReadDouble(double min, double max)
    {
        var input = ReadRequiredLine();
        if (!double.TryParse(input.Replace(',', '.'),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out var value) || value < min || value > max)
        {
            throw new ArgumentException($"Введіть число від {min} до {max}.");
        }

        return value;
    }

    private static DateTime ReadDate()
    {
        var input = ReadRequiredLine();
        return ParseDate(input);
    }

    private static DateTime ParseDate(string input)
    {
        if (!DateTime.TryParseExact(input, "dd.MM.yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var date))
        {
            throw new ArgumentException("Некоректний формат дати. Використовуйте dd.MM.yyyy.");
        }

        return date;
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
}
