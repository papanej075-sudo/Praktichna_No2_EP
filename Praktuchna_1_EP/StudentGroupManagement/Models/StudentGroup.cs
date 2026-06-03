using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudentGroupManagement.Models;

/// <summary>
/// DTO для збереження групи студентів у JSON-файл.
/// </summary>
public class StudentGroupData
{
    public string Name { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int Course { get; set; }
    public List<StudentData> Students { get; set; } = [];
}

/// <summary>
/// DTO для серіалізації одного студента.
/// </summary>
public class StudentData
{
    public string RecordBookNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public double AverageGrade { get; set; }
    public StudentStatus Status { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public string? PersonalEmail { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Dictionary<string, double> Grades { get; set; } = [];
}

/// <summary>
/// Навчальна група студентів з операціями управління та збереженням у файл.
/// </summary>
public class StudentGroup
{
    private readonly List<Student> _students = [];

    private string _name = "ІПЗ-XX";
    private string _specialty = "Комп'ютерні науки";
    private int _course = 1;

    public string Name
    {
        get => _name;
        set => _name = string.IsNullOrWhiteSpace(value) ? _name : value.Trim();
    }

    public string Specialty
    {
        get => _specialty;
        set => _specialty = string.IsNullOrWhiteSpace(value) ? _specialty : value.Trim();
    }

    public int Course
    {
        get => _course;
        set
        {
            if (value is < 1 or > 6)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Курс має бути від 1 до 6.");
            }

            _course = value;
        }
    }

    /// <summary>
    /// Кількість студентів у групі (обчислювана властивість).
    /// </summary>
    public int GroupSize => _students.Count;

    /// <summary>
    /// Середній бал групи (обчислювана властивість).
    /// </summary>
    public double AverageGroupGrade =>
        _students.Count == 0 ? 0 : Math.Round(_students.Average(s => s.AverageGrade), 2);

    public IReadOnlyList<Student> Students => _students.AsReadOnly();

    public void AddStudent(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);
        Student.ValidateRecordBookNumber(student.RecordBookNumber);

        if (_students.Any(s => s.RecordBookNumber == student.RecordBookNumber))
        {
            throw new InvalidOperationException(
                $"Студент із заліковою {student.RecordBookNumber} вже існує в групі.");
        }

        _students.Add(student);
    }

    public bool RemoveStudent(string recordBookNumber)
    {
        var student = FindStudent(recordBookNumber);
        if (student is null)
        {
            return false;
        }

        _students.Remove(student);
        return true;
    }

    public Student? FindStudent(string recordBookNumber)
    {
        if (string.IsNullOrWhiteSpace(recordBookNumber))
        {
            return null;
        }

        return _students.FirstOrDefault(s =>
            s.RecordBookNumber.Equals(recordBookNumber.Trim(), StringComparison.Ordinal));
    }

    public Student? FindStudent(string fullName, bool exactMatch)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return null;
        }

        var query = fullName.Trim();

        return exactMatch
            ? _students.FirstOrDefault(s =>
                s.FullName.Equals(query, StringComparison.OrdinalIgnoreCase))
            : _students.FirstOrDefault(s =>
                s.FullName.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    public List<Student> GetExcellentStudents() =>
        _students.Where(s => s.IsExcellent()).OrderByDescending(s => s.AverageGrade).ToList();

    public List<Student> GetStudentsByStatus(StudentStatus status) =>
        _students.Where(s => s.Status == status).OrderBy(s => s.FullName).ToList();

    public List<Student> GetFailingStudents() =>
        _students.Where(s => s.IsFailing()).OrderBy(s => s.AverageGrade).ToList();

    public double GetExcellentPercentage()
    {
        if (_students.Count == 0)
        {
            return 0;
        }

        return Math.Round((double)GetExcellentStudents().Count / _students.Count * 100, 1);
    }

    public void ShowStatistics()
    {
        Console.WriteLine(new string('=', 50));
        Console.WriteLine($"  Статистика групи «{Name}»");
        Console.WriteLine($"  Спеціальність: {Specialty}, курс: {Course}");
        Console.WriteLine($"  Кількість студентів: {GroupSize}");
        Console.WriteLine($"  Середній бал групи: {AverageGroupGrade:F2}");
        Console.WriteLine($"  Відмінників: {GetExcellentStudents().Count} ({GetExcellentPercentage():F1}%)");
        Console.WriteLine($"  З балом < 60: {GetFailingStudents().Count}");

        var byStatus = Enum.GetValues<StudentStatus>()
            .Select(st => new { Status = st, Count = GetStudentsByStatus(st).Count })
            .Where(x => x.Count > 0);

        Console.WriteLine("  За статусами:");
        foreach (var item in byStatus)
        {
            Console.WriteLine($"    • {Student.StatusToUkrainian(item.Status)}: {item.Count}");
        }

        Console.WriteLine(new string('=', 50));
    }

    public void SaveToFile(string filePath)
    {
        var data = new StudentGroupData
        {
            Name = Name,
            Specialty = Specialty,
            Course = Course,
            Students = _students.Select(s => new StudentData
            {
                RecordBookNumber = s.RecordBookNumber,
                FullName = s.FullName,
                DateOfBirth = s.DateOfBirth,
                AverageGrade = s.AverageGrade,
                Status = s.Status,
                EnrollmentDate = s.EnrollmentDate,
                PersonalEmail = s.PersonalEmail,
                Notes = s.Notes,
                Grades = s.Journal.GetGradesForSerialization()
            }).ToList()
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        var json = JsonSerializer.Serialize(data, options);
        File.WriteAllText(filePath, json);
    }

    public static StudentGroup LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл не знайдено.", filePath);
        }

        var json = File.ReadAllText(filePath);
        var options = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter() }
        };

        var data = JsonSerializer.Deserialize<StudentGroupData>(json, options)
                   ?? throw new InvalidOperationException("Некоректний формат файлу.");

        var group = new StudentGroup
        {
            Name = data.Name,
            Specialty = data.Specialty,
            Course = data.Course
        };

        foreach (var sd in data.Students)
        {
            Student.ValidateRecordBookNumber(sd.RecordBookNumber);

            var student = new Student
            {
                RecordBookNumber = sd.RecordBookNumber,
                EnrollmentDate = sd.EnrollmentDate,
                FullName = sd.FullName,
                DateOfBirth = sd.DateOfBirth,
                PersonalEmail = sd.PersonalEmail,
                Notes = sd.Notes
            };

            student.Journal.LoadGrades(sd.Grades);
            if (student.Journal.HasGrades)
            {
                student.SyncAverageFromJournal();
            }
            else
            {
                student.UpdateAverageGrade(sd.AverageGrade);
            }

            student.ChangeStatus(sd.Status);
            group.AddStudent(student);
        }

        return group;
    }
}
