using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace StudentLabSystem.Models;

public class Student : ICloneable
{
    public const int LabCount = 10;

    private string _fullName = string.Empty;
    private DateTime _dateOfBirth;
    private double _averageGrade;
    private StudentStatus _status = StudentStatus.Active;
    private string? _personalEmail;

    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public required string RecordBookNumber { get; init; }
    public DateTime EnrollmentDate { get; init; } = DateTime.Today;
    public GradeJournal Journal { get; } = new();
    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// Одновимірний масив оцінок за 10 лабораторних робіт.
    /// </summary>
    public byte[] LabGrades { get; } = new byte[LabCount];

    /// <summary>
    /// Прив'язка до порту (лабораторне місце). -1 — не прив'язано.
    /// </summary>
    public int PortRow { get; private set; } = -1;
    public int PortCol { get; private set; } = -1;

    [JsonIgnore]
    public bool HasPortAssignment => PortRow >= 0 && PortCol >= 0;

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

    [JsonIgnore]
    public int Age => CalculateAge();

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

    public StudentStatus Status
    {
        get => _status;
        private set => _status = value;
    }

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

    [JsonInclude]
    public string Id => RecordBookNumber;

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

    public void AddLabGrade(int labNumber, byte grade)
    {
        if (labNumber is < 1 or > LabCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(labNumber), $"Номер лабораторної має бути від 1 до {LabCount}.");
        }

        if (grade > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(grade), "Оцінка не може перевищувати 100.");
        }

        LabGrades[labNumber - 1] = grade;
    }

    public double GetAverageLabGrade()
    {
        var filled = LabGrades.Where(g => g > 0).ToArray();
        return filled.Length == 0 ? 0 : Math.Round(filled.Average(g => (double)g), 2);
    }

    /// <summary>
    /// Сортування одновимірного масиву оцінок (за зростанням, ненульові спочатку).
    /// </summary>
    public byte[] GetSortedLabGrades()
    {
        var copy = (byte[])LabGrades.Clone();
        Array.Sort(copy);
        return copy;
    }

    public int GetCompletedLabCount() => LabGrades.Count(g => g > 0);

    internal void LoadLabGrades(byte[]? grades)
    {
        if (grades is null || grades.Length != LabCount)
        {
            return;
        }

        Array.Copy(grades, LabGrades, LabCount);
    }

    internal byte[] GetLabGradesForSerialization() => (byte[])LabGrades.Clone();

    public void AssignToPort(int row, int col)
    {
        PortRow = row;
        PortCol = col;
    }

    public void ClearPortAssignment()
    {
        PortRow = -1;
        PortCol = -1;
    }

    public void UpdateAverageGrade(double newGrade) => AverageGrade = newGrade;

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

    public int GetYearsToGraduation()
    {
        const int programYears = 4;
        var graduationDate = EnrollmentDate.AddYears(programYears);
        var remaining = graduationDate.Year - DateTime.Today.Year;
        return graduationDate.Date < DateTime.Today ? 0 : Math.Max(0, remaining);
    }

    public void ChangeStatus(StudentStatus newStatus) => Status = newStatus;

    public void ShowDetailedInfo()
    {
        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 50));
        sb.AppendLine($"  Студент: {FullName}");
        sb.AppendLine($"  Залікова: {RecordBookNumber}");
        sb.AppendLine($"  Дата народження: {DateOfBirth:dd.MM.yyyy} (вік: {Age})");
        sb.AppendLine($"  Email: {PersonalEmail ?? "—"}");
        sb.AppendLine($"  Зараховано: {EnrollmentDate:dd.MM.yyyy}");
        sb.AppendLine($"  Статус: {StatusToUkrainian(Status)}");
        sb.AppendLine($"  Середній бал: {AverageGrade:F2}");
        sb.AppendLine($"  До випуску (орієнт.): {GetYearsToGraduation()} р.");
        sb.AppendLine($"  Відмінник: {(IsExcellent() ? "Так" : "Ні")}");
        sb.AppendLine($"  Академ. заборгованість: {(IsFailing() ? "Так" : "Ні")}");

        sb.AppendLine("  Лабораторні оцінки (масив):");
        for (var i = 0; i < LabCount; i++)
        {
            var grade = LabGrades[i];
            sb.Append("    ЛР").Append(i + 1).Append(": ");
            sb.AppendLine(grade > 0 ? grade.ToString() : "—");
        }

        sb.Append("  Середній бал лабораторних: ").AppendLine(GetAverageLabGrade().ToString("F2"));
        sb.Append("  Відсортований масив оцінок: ");
        sb.AppendLine(string.Join(", ", GetSortedLabGrades().Where(g => g > 0)));

        if (HasPortAssignment)
        {
            sb.AppendLine($"  Лабораторне місце: ряд {PortRow}, колонка {PortCol}");
        }
        else
        {
            sb.AppendLine("  Лабораторне місце: не прив'язано");
        }

        if (Journal.HasGrades)
        {
            sb.AppendLine("  Оцінки за предметами:");
            foreach (var (subject, grade) in Journal.Grades)
            {
                sb.Append("    • ").Append(subject).Append(": ").AppendLine(grade.ToString("F2"));
            }
        }

        if (!string.IsNullOrWhiteSpace(Notes))
        {
            sb.Append("  Нотатки: ").AppendLine(Notes);
        }

        sb.AppendLine(new string('=', 50));
        Console.Write(sb.ToString());
    }

    public static string StatusToUkrainian(StudentStatus status) => status switch
    {
        StudentStatus.Active => "Активний",
        StudentStatus.AcademicLeave => "Академічна відпустка",
        StudentStatus.Expelled => "Відрахований",
        StudentStatus.Graduated => "Випускник",
        _ => status.ToString()
    };

    public object Clone()
    {
        var clone = new Student
        {
            RecordBookNumber = RecordBookNumber,
            EnrollmentDate = EnrollmentDate,
            FullName = FullName,
            DateOfBirth = DateOfBirth,
            PersonalEmail = PersonalEmail,
            Notes = Notes
        };
        clone.UpdateAverageGrade(AverageGrade);
        clone.ChangeStatus(Status);
        clone.LoadLabGrades(GetLabGradesForSerialization());
        clone.Journal.LoadGrades(Journal.GetGradesForSerialization());
        if (HasPortAssignment)
        {
            clone.AssignToPort(PortRow, PortCol);
        }

        return clone;
    }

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
