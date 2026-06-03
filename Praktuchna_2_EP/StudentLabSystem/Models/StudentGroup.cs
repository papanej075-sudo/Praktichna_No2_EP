using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using StudentLabSystem.Ports;

namespace StudentLabSystem.Models;

public class StudentGroupData
{
    public string Name { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int Course { get; set; }
    public List<StudentData> Students { get; set; } = [];
    public bool PortMatrixInitialized { get; set; }
    public List<PortStateData>? Ports { get; set; }
}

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
    public byte[] LabGrades { get; set; } = new byte[Student.LabCount];
    public int PortRow { get; set; } = -1;
    public int PortCol { get; set; } = -1;
}

public class PortStateData
{
    public int Row { get; set; }
    public int Col { get; set; }
    public int PortNumber { get; set; }
    public bool IsOpen { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public byte[] DataBuffer { get; set; } = new byte[Port.BufferSize];
}

public class StudentGroup
{
    private readonly List<Student> _students = [];

    private string _name = "ІПЗ-XX";
    private string _specialty = "Комп'ютерні науки";
    private int _course = 1;

    public PortMatrix PortMatrix { get; } = new();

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

    public int GroupSize => _students.Count;

    public double AverageGroupGrade =>
        _students.Count == 0 ? 0 : Math.Round(_students.Average(s => s.AverageGrade), 2);

    public double AverageLabGradeAll =>
        _students.Count == 0 ? 0 : Math.Round(_students.Average(s => s.GetAverageLabGrade()), 2);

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

    public void AssignStudentToPort(Student student, int row, int col)
    {
        ArgumentNullException.ThrowIfNull(student);
        PortMatrix.EnsureInitialized();
        PortMatrix.ValidateCoordinates(row, col);

        if (!_students.Contains(student))
        {
            throw new InvalidOperationException("Студент не належить до цієї групи.");
        }

        var occupant = _students.FirstOrDefault(s =>
            s != student && s.PortRow == row && s.PortCol == col);

        if (occupant is not null)
        {
            throw new InvalidOperationException(
                $"Порт ({row}, {col}) вже зайнятий студентом {occupant.FullName}.");
        }

        student.AssignToPort(row, col);
    }

    /// <summary>
    /// Студенти, прив'язані до портів з заданим статусом (відкритий/закритий).
    /// </summary>
    public List<Student> GetStudentsByPortStatus(bool isOpen)
    {
        if (!PortMatrix.IsInitialized)
        {
            return [];
        }

        return _students
            .Where(s => s.HasPortAssignment)
            .Where(s =>
            {
                var port = PortMatrix.GetPort(s.PortRow, s.PortCol);
                return port.IsOpen == isOpen;
            })
            .OrderBy(s => s.FullName)
            .ToList();
    }

    public List<Student> GetExcellentStudents() =>
        _students.Where(s => s.IsExcellent()).OrderByDescending(s => s.AverageGrade).ToList();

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
        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 50));
        sb.AppendLine($"  Статистика групи «{Name}»");
        sb.AppendLine($"  Спеціальність: {Specialty}, курс: {Course}");
        sb.AppendLine($"  Кількість студентів: {GroupSize}");
        sb.AppendLine($"  Середній бал групи: {AverageGroupGrade:F2}");
        sb.AppendLine($"  Середній бал лабораторних: {AverageLabGradeAll:F2}");
        sb.AppendLine($"  Відмінників: {GetExcellentStudents().Count} ({GetExcellentPercentage():F1}%)");
        sb.AppendLine($"  З балом < 60: {GetFailingStudents().Count}");

        if (PortMatrix.IsInitialized)
        {
            sb.Append("  Активних (відкритих) портів: ");
            sb.Append(PortMatrix.CountOpenPorts());
            sb.Append(" / ");
            sb.AppendLine((PortMatrix.Rows * PortMatrix.Cols).ToString());
        }

        sb.AppendLine(new string('=', 50));
        Console.Write(sb.ToString());
    }

    public void SaveToFile(string filePath)
    {
        var data = new StudentGroupData
        {
            Name = Name,
            Specialty = Specialty,
            Course = Course,
            PortMatrixInitialized = PortMatrix.IsInitialized,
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
                Grades = s.Journal.GetGradesForSerialization(),
                LabGrades = s.GetLabGradesForSerialization(),
                PortRow = s.PortRow,
                PortCol = s.PortCol
            }).ToList()
        };

        if (PortMatrix.IsInitialized)
        {
            data.Ports = [];
            for (var row = 0; row < PortMatrix.Rows; row++)
            {
                for (var col = 0; col < PortMatrix.Cols; col++)
                {
                    var port = PortMatrix.GetPort(row, col);
                    data.Ports.Add(new PortStateData
                    {
                        Row = row,
                        Col = col,
                        PortNumber = port.PortNumber,
                        IsOpen = port.IsOpen,
                        DeviceName = port.DeviceName,
                        DataBuffer = (byte[])port.DataBuffer.Clone()
                    });
                }
            }
        }

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        File.WriteAllText(filePath, JsonSerializer.Serialize(data, options));
    }

    public static StudentGroup LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл не знайдено.", filePath);
        }

        var options = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter() }
        };

        var data = JsonSerializer.Deserialize<StudentGroupData>(File.ReadAllText(filePath), options)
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
            student.LoadLabGrades(sd.LabGrades);

            if (student.Journal.HasGrades)
            {
                student.SyncAverageFromJournal();
            }
            else
            {
                student.UpdateAverageGrade(sd.AverageGrade);
            }

            student.ChangeStatus(sd.Status);

            if (sd.PortRow >= 0 && sd.PortCol >= 0)
            {
                student.AssignToPort(sd.PortRow, sd.PortCol);
            }

            group.AddStudent(student);
        }

        if (data.PortMatrixInitialized)
        {
            group.PortMatrix.Initialize();
            if (data.Ports is not null)
            {
                foreach (var ps in data.Ports)
                {
                    var port = group.PortMatrix.GetPort(ps.Row, ps.Col);
                    port.RestoreState(ps.IsOpen, ps.DataBuffer);
                }
            }
        }

        return group;
    }
}
