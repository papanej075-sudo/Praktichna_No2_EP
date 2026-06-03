using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace StudentGroupManagement.Models;

/// <summary>
/// Представляє студента навчальної групи з інкапсульованими даними та бізнес-логікою.
/// </summary>
public class Student
{
    private string _fullName = string.Empty;
    private DateTime _dateOfBirth;
    private double _averageGrade;
    private StudentStatus _status = StudentStatus.Active;
    private string? _personalEmail;

    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Унікальний 8-значний номер залікової книжки (required, init-only).
    /// </summary>
    public required string RecordBookNumber { get; init; }

    /// <summary>
    /// Дата зарахування (init-only — встановлюється один раз при створенні).
    /// </summary>
    public DateTime EnrollmentDate { get; init; } = DateTime.Today;

    /// <summary>
    /// Журнал оцінок (read-only посилання на об'єкт).
    /// </summary>
    public GradeJournal Journal { get; } = new();

    /// <summary>
    /// Довільні нотатки (auto-property без додаткової валідації).
    /// </summary>
    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// ПІБ студента з валідацією (full property).
    /// </summary>
    public string FullName
    {
        get => _fullName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("ПІБ не може бути порожнім.", nameof(value));
            }

            var trimmed = value.Trim();
            if (trimmed.Length < 5)
            {
                throw new ArgumentException("ПІБ має містити щонайменше 5 символів.", nameof(value));
            }

            _fullName = trimmed;
        }
    }

    /// <summary>
    /// Дата народження з обчислюваним віком (full property + read-only Age).
    /// </summary>
    public DateTime DateOfBirth
    {
        get => _dateOfBirth;
        set
        {
            if (value.Date > DateTime.Today)
            {
                throw new ArgumentException("Дата народження не може бути в майбутньому.", nameof(value));
            }

            if (CalculateAgeFrom(value) > 100)
            {
                throw new ArgumentException("Некоректна дата народження.", nameof(value));
            }

            _dateOfBirth = value.Date;
        }
    }

    /// <summary>
    /// Вік студента (read-only, обчислюється з DateOfBirth).
    /// </summary>
    [JsonIgnore]
    public int Age => CalculateAge();

    /// <summary>
    /// Середній бал (0–100) з округленням (full property).
    /// </summary>
    public double AverageGrade
    {
        get => _averageGrade;
        private set
        {
            if (value is < 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Середній бал має бути від 0 до 100.");
            }

            _averageGrade = Math.Round(value, 2);
        }
    }

    /// <summary>
    /// Академічний статус (private setter — змінюється через методи групи/логіки).
    /// </summary>
    public StudentStatus Status
    {
        get => _status;
        private set => _status = value;
    }

    /// <summary>
    /// Особистий email з валідацією формату (full property).
    /// </summary>
    public string? PersonalEmail
    {
        get => _personalEmail;
        set
        {
            if (value is null)
            {
                _personalEmail = null;
                return;
            }

            var trimmed = value.Trim();
            if (trimmed.Length == 0)
            {
                _personalEmail = null;
                return;
            }

            if (!EmailRegex.IsMatch(trimmed))
            {
                throw new ArgumentException("Некоректний формат email.", nameof(value));
            }

            _personalEmail = trimmed;
        }
    }

    /// <summary>
    /// Ідентифікатор для JSON-серіалізації (дублює RecordBookNumber).
    /// </summary>
    [JsonInclude]
    public string Id => RecordBookNumber;

    /// <summary>
    /// Перевіряє коректність 8-значного номера залікової.
    /// </summary>
    public static void ValidateRecordBookNumber(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new ArgumentException("Номер залікової не може бути порожнім.", nameof(number));
        }

        var trimmed = number.Trim();
        if (trimmed.Length != 8 || !trimmed.All(char.IsDigit))
        {
            throw new ArgumentException("Номер залікової має бути 8-значним числом.", nameof(number));
        }
    }

    /// <summary>
    /// Оновлює середній бал з урахуванням журналу оцінок або прямого значення.
    /// </summary>
    public void UpdateAverageGrade(double newGrade)
    {
        AverageGrade = newGrade;

        if (IsFailing() && Status == StudentStatus.Active)
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? "Увага: академічна заборгованість (бал < 60)."
                : Notes;
        }
    }

    /// <summary>
    /// Синхронізує середній бал із журналом предметів.
    /// </summary>
    public void SyncAverageFromJournal()
    {
        if (Journal.HasGrades)
        {
            AverageGrade = Journal.RecalculateAverage();
        }
    }

    public bool IsExcellent() => AverageGrade >= 90;

    public bool IsFailing() => AverageGrade < 60;

    public int CalculateAge() => CalculateAgeFrom(_dateOfBirth);

    /// <summary>
    /// Орієнтовна кількість років до закінчення навчання (4-річна програма бакалаврату).
    /// </summary>
    public int GetYearsToGraduation()
    {
        const int programYears = 4;
        var graduationDate = EnrollmentDate.AddYears(programYears);
        var remaining = graduationDate.Year - DateTime.Today.Year;

        if (graduationDate.Date < DateTime.Today)
        {
            return 0;
        }

        return Math.Max(0, remaining);
    }

    public void ChangeStatus(StudentStatus newStatus)
    {
        Status = newStatus;
    }

    /// <summary>
    /// Детальний вивід інформації про студента в консоль.
    /// </summary>
    public void ShowDetailedInfo()
    {
        Console.WriteLine(new string('=', 50));
        Console.WriteLine($"  Студент: {FullName}");
        Console.WriteLine($"  Залікова: {RecordBookNumber}");
        Console.WriteLine($"  Дата народження: {DateOfBirth:dd.MM.yyyy} (вік: {Age})");
        Console.WriteLine($"  Email: {PersonalEmail ?? "—"}");
        Console.WriteLine($"  Зараховано: {EnrollmentDate:dd.MM.yyyy}");
        Console.WriteLine($"  Статус: {StatusToUkrainian(Status)}");
        Console.WriteLine($"  Середній бал: {AverageGrade:F2}");
        Console.WriteLine($"  До випуску (орієнт.): {GetYearsToGraduation()} р.");
        Console.WriteLine($"  Відмінник: {(IsExcellent() ? "Так" : "Ні")}");
        Console.WriteLine($"  Академ. заборгованість: {(IsFailing() ? "Так" : "Ні")}");

        if (Journal.HasGrades)
        {
            Console.WriteLine("  Оцінки за предметами:");
            foreach (var (subject, grade) in Journal.Grades)
            {
                Console.WriteLine($"    • {subject}: {grade:F2}");
            }
        }

        if (!string.IsNullOrWhiteSpace(Notes))
        {
            Console.WriteLine($"  Нотатки: {Notes}");
        }

        Console.WriteLine(new string('=', 50));
    }

    public static string StatusToUkrainian(StudentStatus status) => status switch
    {
        StudentStatus.Active => "Активний",
        StudentStatus.AcademicLeave => "Академічна відпустка",
        StudentStatus.Expelled => "Відрахований",
        StudentStatus.Graduated => "Випускник",
        _ => status.ToString()
    };

    private static int CalculateAgeFrom(DateTime birthDate)
    {
        var today = DateTime.Today;
        var age = today.Year - birthDate.Year;
        if (birthDate.Date > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
