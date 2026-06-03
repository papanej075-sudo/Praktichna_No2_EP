using System.Globalization;
using System.Text;
using StudentLabSystem.Exceptions;
using StudentLabSystem.Logging;
using StudentLabSystem.Models;
using StudentLabSystem.Ports;

namespace StudentLabSystem;

internal static class Program
{
    private const int PageSize = 10;
    private const string DefaultDataFile = "lab_system_data.json";

    private static StudentGroup _group = CreateDefaultGroup();
    private static readonly PortLogger _portLogger = new();

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        var header = new StringBuilder();
        header.AppendLine("╔══════════════════════════════════════════════════════════╗");
        header.AppendLine("║  Система управління групою + лабораторні порти (ПР №2)  ║");
        header.AppendLine("╚══════════════════════════════════════════════════════════╝");
        Console.Write(header.ToString());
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
                    "1" => Run(AddOrRemoveStudentMenu),
                    "2" => Run(ShowStudentsWithLabGrades),
                    "3" => Run(InitializePortMatrix),
                    "4" => Run(TogglePort),
                    "5" => Run(WriteToPort),
                    "6" => Run(ReadFromPort),
                    "7" => Run(ShowPortMatrixState),
                    "8" => Run(AssignStudentToPort),
                    "9" => Run(SimulateLabWork),
                    "10" => Run(ViewPortLog),
                    "11" => Run(SearchMenu),
                    "12" => Run(SaveLoadMenu),
                    "13" => Run(ShowExtendedStatistics),
                    "14" => Run(GenerateLargeReportMenu),
                    "0" => false,
                    _ => RunInvalid()
                };
            }
            catch (IndexOutOfRangeException ex)
            {
                PrintError($"Індекс поза межами: {ex.Message}");
            }
            catch (PortException ex)
            {
                PrintError($"Помилка порту: {ex.Message}");
            }
            catch (Exception ex)
            {
                PrintError(ex.Message);
            }

            if (running)
            {
                Console.WriteLine("\nНатисніть Enter для продовження...");
                Console.ReadLine();
            }
        }

        Console.WriteLine("До побачення!");
    }

    private static bool Run(Action action)
    {
        action();
        return true;
    }

    private static bool RunInvalid()
    {
        Console.WriteLine("Невірний пункт меню.");
        return true;
    }

    private static void PrintError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Помилка: {message}");
        Console.ResetColor();
    }

    private static void ShowMenu()
    {
        var menu = new StringBuilder();
        menu.AppendLine();
        menu.AppendLine("┌────────────────────────────────────────────────────┐");
        menu.AppendLine("│                      МЕНЮ ПР №2                    │");
        menu.AppendLine("├────────────────────────────────────────────────────┤");
        menu.AppendLine("│  1.  Додати / видалити студента                    │");
        menu.AppendLine("│  2.  Студенти з оцінками лабораторних               │");
        menu.AppendLine("│  3.  Ініціалізувати матрицю портів 16×16            │");
        menu.AppendLine("│  4.  Відкрити / закрити порт                       │");
        menu.AppendLine("│  5.  Записати дані в порт                          │");
        menu.AppendLine("│  6.  Прочитати дані з порту                         │");
        menu.AppendLine("│  7.  Стан матриці портів (форматоване)             │");
        menu.AppendLine("│  8.  Прив'язати студента до порту                  │");
        menu.AppendLine("│  9.  Симулювати лабораторну роботу                 │");
        menu.AppendLine("│  10. Переглянути лог портів (StringBuilder)        │");
        menu.AppendLine("│  11. Пошук порту / студента                        │");
        menu.AppendLine("│  12. Зберегти / завантажити дані (JSON)            │");
        menu.AppendLine("│  13. Статистика (лаб. бали, активні порти)         │");
        menu.AppendLine("│  14. Згенерувати великий звіт (100+ записів)      │");
        menu.AppendLine("│  0.  Вийти                                         │");
        menu.AppendLine("└────────────────────────────────────────────────────┘");
        menu.Append("Оберіть пункт: ");
        Console.Write(menu.ToString());
    }

    private static StudentGroup CreateDefaultGroup()
    {
        var group = new StudentGroup
        {
            Name = "ІПЗ-21",
            Specialty = "122 — Комп'ютерні науки",
            Course = 2
        };

        var demo = new Student
        {
            RecordBookNumber = "12345678",
            FullName = "Іваненко Петро Сергійович",
            DateOfBirth = new DateTime(2004, 5, 15),
            EnrollmentDate = new DateTime(2022, 9, 1),
            PersonalEmail = "ivanenko@university.edu"
        };
        demo.UpdateAverageGrade(85);
        demo.AddLabGrade(1, 90);
        demo.AddLabGrade(2, 88);
        group.AddStudent(demo);
        return group;
    }

    private static void AddOrRemoveStudentMenu()
    {
        Console.WriteLine("\n1 — додати, 2 — видалити");
        Console.Write("Оберіть: ");
        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                AddStudent();
                break;
            case "2":
                RemoveStudent();
                break;
            default:
                throw new ArgumentException("Невірний вибір.");
        }
    }

    private static void AddStudent()
    {
        Console.WriteLine("\n--- Додавання студента ---");
        Console.Write("Номер залікової (8 цифр): ");
        var recordBook = ReadRequiredLine();
        Student.ValidateRecordBookNumber(recordBook);

        if (_group.FindStudent(recordBook) is not null)
        {
            throw new InvalidOperationException("Студент уже існує.");
        }

        Console.Write("ПІБ: ");
        var student = new Student
        {
            RecordBookNumber = recordBook,
            FullName = ReadRequiredLine(),
            DateOfBirth = ReadDate("Дата народження (dd.MM.yyyy): "),
            EnrollmentDate = ReadOptionalDate("Дата зарахування (Enter — сьогодні): ") ?? DateTime.Today
        };

        Console.Write("Email (Enter — пропустити): ");
        var email = Console.ReadLine()?.Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            student.PersonalEmail = email;
        }

        Console.Write("Середній бал (0-100): ");
        student.UpdateAverageGrade(ReadDouble(0, 100));

        _group.AddStudent(student);
        Console.WriteLine($"Студента «{student.FullName}» додано.");
    }

    private static void RemoveStudent()
    {
        Console.WriteLine("\n--- Видалення ---");
        Console.Write("Номер залікової: ");
        var ok = _group.RemoveStudent(ReadRequiredLine());
        Console.WriteLine(ok ? "Видалено." : "Не знайдено.");
    }

    private static void ShowStudentsWithLabGrades()
    {
        var sb = new StringBuilder();
        sb.AppendLine("\n--- Студенти та лабораторні оцінки ---");

        if (_group.GroupSize == 0)
        {
            sb.AppendLine("Група порожня.");
            Console.Write(sb.ToString());
            return;
        }

        foreach (var s in _group.Students.OrderBy(x => x.FullName))
        {
            sb.AppendLine(new string('-', 60));
            sb.Append("  ").AppendLine(s.FullName);
            sb.Append("  Залікова: ").AppendLine(s.RecordBookNumber);
            sb.Append("  Лаб. середній: ").AppendLine(s.GetAverageLabGrade().ToString("F2"));
            sb.Append("  Оцінки [масив]: ");
            sb.AppendLine(string.Join(", ",
                Enumerable.Range(0, Student.LabCount)
                    .Select(i => s.LabGrades[i] > 0 ? $"ЛР{i + 1}={s.LabGrades[i]}" : null)
                    .Where(x => x is not null)));
            sb.Append("  Відсортовано: ").AppendLine(
                string.Join(", ", s.GetSortedLabGrades().Where(g => g > 0)));
        }

        Console.Write(sb.ToString());
    }

    private static void InitializePortMatrix()
    {
        _group.PortMatrix.Initialize();
        _portLogger.LogOperation("INIT", 0, "Матриця портів 16×16 ініціалізована");
        Console.WriteLine("Матрицю портів 16×16 успішно ініціалізовано.");
    }

    private static void TogglePort()
    {
        _group.PortMatrix.EnsureInitialized();
        var (row, col) = ReadPortCoordinates();
        Console.WriteLine("1 — відкрити, 2 — закрити");
        var action = Console.ReadLine()?.Trim();
        var port = _group.PortMatrix.GetPort(row, col);

        switch (action)
        {
            case "1":
                _group.PortMatrix.OpenPort(row, col);
                _portLogger.LogOperation("OPEN", port.PortNumber, $"({row},{col}) {port.DeviceName}");
                Console.WriteLine($"Порт ({row}, {col}) відкрито.");
                break;
            case "2":
                _group.PortMatrix.ClosePort(row, col);
                _portLogger.LogOperation("CLOSE", port.PortNumber, $"({row},{col})");
                Console.WriteLine($"Порт ({row}, {col}) закрито.");
                break;
            default:
                throw new ArgumentException("Невірний вибір.");
        }
    }

    private static void WriteToPort()
    {
        _group.PortMatrix.EnsureInitialized();
        var (row, col) = ReadPortCoordinates();
        Console.Write("Текст для запису в буфер порту: ");
        var text = ReadRequiredLine();
        var data = System.Text.Encoding.UTF8.GetBytes(text);
        var written = _group.PortMatrix.WriteToPort(row, col, data);
        var port = _group.PortMatrix.GetPort(row, col);
        _portLogger.LogOperation("WRITE", port.PortNumber, $"{written} байт: {text}");
        Console.WriteLine($"Записано {written} байт у порт ({row}, {col}).");
    }

    private static void ReadFromPort()
    {
        _group.PortMatrix.EnsureInitialized();
        var (row, col) = ReadPortCoordinates();
        var data = _group.PortMatrix.ReadFromPort(row, col);
        var port = _group.PortMatrix.GetPort(row, col);
        var text = System.Text.Encoding.UTF8.GetString(data).TrimEnd('\0');
        _portLogger.LogOperation("READ", port.PortNumber, $"({row},{col})");
        Console.WriteLine($"Дані з порту ({row}, {col}): «{text}»");
        Console.WriteLine($"Hex: {BitConverter.ToString(data.Take(16).ToArray())}");
    }

    private static void ShowPortMatrixState()
    {
        _group.PortMatrix.EnsureInitialized();
        Console.Write(_group.PortMatrix.GetFullMatrixState());
        Console.WriteLine();
        Console.Write(_group.PortMatrix.ScanMatrix());
    }

    private static void AssignStudentToPort()
    {
        _group.PortMatrix.EnsureInitialized();
        Console.Write("Номер залікової студента: ");
        var student = _group.FindStudent(ReadRequiredLine())
                      ?? throw new InvalidOperationException("Студента не знайдено.");
        var (row, col) = ReadPortCoordinates();
        _group.AssignStudentToPort(student, row, col);
        var port = _group.PortMatrix.GetPort(row, col);
        _portLogger.LogOperation("ASSIGN", port.PortNumber,
            $"Студент {student.FullName} → ({row},{col})");
        Console.WriteLine($"Студента прив'язано до порту ({row}, {col}).");
    }

    private static void SimulateLabWork()
    {
        _group.PortMatrix.EnsureInitialized();
        Console.Write("Номер залікової: ");
        var student = _group.FindStudent(ReadRequiredLine())
                      ?? throw new InvalidOperationException("Студента не знайдено.");

        if (!student.HasPortAssignment)
        {
            throw new InvalidOperationException("Спочатку прив'яжіть студента до порту (п. 8).");
        }

        Console.Write($"Номер лабораторної (1-{Student.LabCount}): ");
        var labNum = int.Parse(ReadRequiredLine(), CultureInfo.InvariantCulture);

        Console.Write("Оцінка (0-100): ");
        var grade = (byte)ReadDouble(0, 100);
        student.AddLabGrade(labNum, grade);

        var payload = System.Text.Encoding.UTF8.GetBytes(
            $"LAB{labNum}|{student.RecordBookNumber}|{grade}|{DateTime.Now:O}");
        var row = student.PortRow;
        var col = student.PortCol;

        if (!_group.PortMatrix.GetPort(row, col).IsOpen)
        {
            _group.PortMatrix.OpenPort(row, col);
            _portLogger.LogOperation("OPEN", row * 16 + col, "Авто-відкриття для лабораторної");
        }

        _group.PortMatrix.WriteToPort(row, col, payload);
        var port = _group.PortMatrix.GetPort(row, col);
        _portLogger.LogOperation("LAB_SIM", port.PortNumber,
            $"{student.FullName} — ЛР{labNum}, оцінка {grade}");

        var sb = new StringBuilder();
        sb.AppendLine("Лабораторну роботу симульовано:");
        sb.AppendLine($"  Оцінка збережена в LabGrades[{labNum - 1}] = {grade}");
        sb.AppendLine($"  Дані записано в порт ({row}, {col})");
        sb.Append("  Середній бал лабораторних: ").AppendLine(student.GetAverageLabGrade().ToString("F2"));
        Console.Write(sb.ToString());
    }

    private static void ViewPortLog()
    {
        Console.WriteLine("\n--- Лог портів ---");
        Console.Write(_portLogger.GetFullLog());
        Console.WriteLine();
        Console.Write("Зберегти лог у файл port_log.txt? (y/n): ");
        if (Console.ReadLine()?.Trim().ToLowerInvariant() == "y")
        {
            _portLogger.SaveLogToFile();
            Console.WriteLine("Збережено: port_log.txt");
        }
    }

    private static void SearchMenu()
    {
        Console.WriteLine("\n1 — студент за заліковою");
        Console.WriteLine("2 — студент за ПІБ");
        Console.WriteLine("3 — порт за номером");
        Console.WriteLine("4 — відкриті порти за назвою пристрою");
        Console.Write("Оберіть: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                Console.Write("Залікова: ");
                var byRecord = _group.FindStudent(ReadRequiredLine());
                if (byRecord is null)
                {
                    Console.WriteLine("Не знайдено.");
                }
                else
                {
                    byRecord.ShowDetailedInfo();
                }

                break;
            case "2":
                Console.Write("ПІБ (частковий): ");
                var found = _group.FindStudent(ReadRequiredLine(), exactMatch: false);
                if (found is null)
                {
                    Console.WriteLine("Не знайдено.");
                }
                else
                {
                    found.ShowDetailedInfo();
                }

                break;
            case "3":
                _group.PortMatrix.EnsureInitialized();
                Console.Write("Номер порту (0-255): ");
                var num = int.Parse(ReadRequiredLine(), CultureInfo.InvariantCulture);
                var port = _group.PortMatrix.FindPortByNumber(num);
                if (port is null)
                {
                    Console.WriteLine("Порт не знайдено.");
                }
                else
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"Порт #{port.PortNumber}: {port.DeviceName}");
                    sb.Append("Статус: ").AppendLine(port.IsOpen ? "відкритий" : "закритий");
                    Console.Write(sb.ToString());
                }

                break;
            case "4":
                _group.PortMatrix.EnsureInitialized();
                Console.Write("Частина назви пристрою: ");
                var query = ReadRequiredLine();
                var matches = _group.PortMatrix.FindOpenPortsByDevice(query);
                var result = new StringBuilder();
                result.AppendLine($"Знайдено відкритих портів: {matches.Count}");
                foreach (var (row, col, p) in matches)
                {
                    result.Append("  (").Append(row).Append(',').Append(col).Append(") #")
                        .Append(p.PortNumber).Append(" — ").AppendLine(p.DeviceName);
                }

                Console.Write(result.Length > 0 ? result.ToString() : "Нічого не знайдено.\n");
                break;
            default:
                throw new ArgumentException("Невірний пункт.");
        }
    }

    private static void SaveLoadMenu()
    {
        Console.WriteLine("1 — зберегти, 2 — завантажити");
        Console.Write("Оберіть: ");
        var choice = Console.ReadLine()?.Trim();
        Console.Write($"Шлях (Enter — {DefaultDataFile}): ");
        var path = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(path))
        {
            path = DefaultDataFile;
        }

        switch (choice)
        {
            case "1":
                _group.SaveToFile(path);
                _portLogger.LogOperation("SAVE", 0, path);
                Console.WriteLine($"Збережено: {Path.GetFullPath(path)}");
                break;
            case "2":
                _group = StudentGroup.LoadFromFile(path);
                _portLogger.LogOperation("LOAD", 0, path);
                Console.WriteLine($"Завантажено групу «{_group.Name}» ({_group.GroupSize} студентів).");
                break;
            default:
                throw new ArgumentException("Невірний вибір.");
        }
    }

    private static void ShowExtendedStatistics()
    {
        _group.ShowStatistics();

        var openStudents = _group.GetStudentsByPortStatus(isOpen: true);
        var sb = new StringBuilder();
        sb.AppendLine("\nСтуденти на відкритих портах:");
        if (openStudents.Count == 0)
        {
            sb.AppendLine("  (немає)");
        }
        else
        {
            foreach (var s in openStudents)
            {
                sb.Append("  • ").Append(s.FullName);
                sb.Append(" — порт (").Append(s.PortRow).Append(',').Append(s.PortCol).AppendLine(")");
            }
        }

        Console.Write(sb.ToString());
    }

    private static void GenerateLargeReportMenu()
    {
        Console.Write("Кількість записів (Enter — 120): ");
        var input = Console.ReadLine()?.Trim();
        var count = string.IsNullOrWhiteSpace(input) ? 120 : int.Parse(input, CultureInfo.InvariantCulture);
        var report = _portLogger.GenerateLargeReport(count);
        Console.WriteLine(report[..Math.Min(report.Length, 2000)]);
        if (report.Length > 2000)
        {
            Console.WriteLine($"... (усього {report.Length} символів, повний звіт у файлі)");
        }

        _portLogger.SaveLargeReportToFile("large_report.txt", count);
        Console.WriteLine("Файл large_report.txt створено.");
    }

    private static (int Row, int Col) ReadPortCoordinates()
    {
        Console.Write("Ряд (0-15): ");
        var row = int.Parse(ReadRequiredLine(), CultureInfo.InvariantCulture);
        Console.Write("Колонка (0-15): ");
        var col = int.Parse(ReadRequiredLine(), CultureInfo.InvariantCulture);
        PortMatrix.ValidateCoordinates(row, col);
        return (row, col);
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
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var value) || value < min || value > max)
        {
            throw new ArgumentException($"Введіть число від {min} до {max}.");
        }

        return value;
    }

    private static DateTime ReadDate(string prompt)
    {
        Console.Write(prompt);
        return ParseDate(ReadRequiredLine());
    }

    private static DateTime? ReadOptionalDate(string prompt)
    {
        Console.Write(prompt);
        var input = Console.ReadLine()?.Trim();
        return string.IsNullOrWhiteSpace(input) ? null : ParseDate(input);
    }

    private static DateTime ParseDate(string input)
    {
        if (!DateTime.TryParseExact(input, "dd.MM.yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            throw new ArgumentException("Формат дати: dd.MM.yyyy.");
        }

        return date;
    }
}
