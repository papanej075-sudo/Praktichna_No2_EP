using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace StudentLabSystem.Models;

public enum StudentStatus { Active, AcademicLeave, Expelled, Graduated }

public class GradeJournal
{
    private readonly Dictionary<string, double> _grades = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, double> Grades => _grades;
    public bool HasGrades => _grades.Count > 0;
    public void SetGrade(string subject, double grade)
    {
        if (string.IsNullOrWhiteSpace(subject) || grade is < 0 or > 100) throw new ArgumentException();
        _grades[subject.Trim()] = Math.Round(grade, 2);
    }
    public double RecalculateAverage() => _grades.Count == 0 ? 0 : Math.Round(_grades.Values.Average(), 2);
    internal Dictionary<string, double> Export() => new(_grades);
    internal void Import(Dictionary<string, double>? g)
    {
        _grades.Clear();
        if (g is null) return;
        foreach (var (k, v) in g) _grades[k] = Math.Round(v, 2);
    }
}

public class Student : ICloneable
{
    public const int LabCount = 10;
    private static readonly Regex EmailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public required string RecordBookNumber { get; init; }
    public DateTime EnrollmentDate { get; init; } = DateTime.Today;
    public GradeJournal Journal { get; } = new();
    public string Notes { get; set; } = "";
    public byte[] LabGrades { get; } = new byte[LabCount];
    public int PortRow { get; private set; } = -1;
    public int PortCol { get; private set; } = -1;

    private string _name = "";
    private DateTime _birth;
    private double _avg;
    private StudentStatus _status = StudentStatus.Active;
    private string? _email;

    [JsonIgnore] public bool HasPort => PortRow >= 0;
    public string FullName { get => _name; set { var t = value?.Trim() ?? ""; if (t.Length < 5) throw new ArgumentException(); _name = t; } }
    public DateTime DateOfBirth { get => _birth; set => _birth = value.Date > DateTime.Today ? throw new ArgumentException() : value.Date; }
    public double AverageGrade { get => _avg; private set => _avg = Math.Round(Math.Clamp(value, 0, 100), 2); }
    public StudentStatus Status { get => _status; private set => _status = value; }
    public string? PersonalEmail { get => _email; set { if (value is null || value.Trim() == "") _email = null; else if (!EmailRx.IsMatch(value.Trim())) throw new ArgumentException(); else _email = value.Trim(); } }

    public static void ValidateRecordBookNumber(string n)
    {
        var t = n?.Trim() ?? "";
        if (t.Length != 8 || !t.All(char.IsDigit)) throw new ArgumentException("Залікова — 8 цифр.");
    }

    public void AddLabGrade(int lab, byte grade)
    {
        if (lab is < 1 or > LabCount || grade > 100) throw new ArgumentOutOfRangeException();
        LabGrades[lab - 1] = grade;
    }

    public double GetAverageLabGrade()
    {
        var g = LabGrades.Where(x => x > 0).ToArray();
        return g.Length == 0 ? 0 : Math.Round(g.Average(x => (double)x), 2);
    }

    public byte[] GetSortedLabGrades() { var c = (byte[])LabGrades.Clone(); Array.Sort(c); return c; }
    internal void LoadLabGrades(byte[]? g) { if (g?.Length == LabCount) Array.Copy(g, LabGrades, LabCount); }
    internal byte[] ExportLabGrades() => (byte[])LabGrades.Clone();
    public void AssignToPort(int r, int c) { PortRow = r; PortCol = c; }
    public void UpdateAverageGrade(double v) => AverageGrade = v;
    public void SyncAverageFromJournal() { if (Journal.HasGrades) AverageGrade = Journal.RecalculateAverage(); }
    public void ChangeStatus(StudentStatus s) => Status = s;
    public bool IsExcellent() => AverageGrade >= 90;
    public bool IsFailing() => AverageGrade < 60;

    public void ShowDetailedInfo()
    {
        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 50));
        sb.AppendLine($"  {FullName} | {RecordBookNumber} | бал {AverageGrade:F2}");
        sb.AppendLine($"  Лаб. середній: {GetAverageLabGrade():F2} | порт: {(HasPort ? $"({PortRow},{PortCol})" : "—")}");
        for (var i = 0; i < LabCount; i++)
            sb.AppendLine($"    ЛР{i + 1}: {(LabGrades[i] > 0 ? LabGrades[i].ToString() : "—")}");
        sb.AppendLine(new string('=', 50));
        Console.Write(sb);
    }

    public object Clone()
    {
        var c = new Student { RecordBookNumber = RecordBookNumber, EnrollmentDate = EnrollmentDate, FullName = FullName, DateOfBirth = DateOfBirth, PersonalEmail = PersonalEmail, Notes = Notes };
        c.UpdateAverageGrade(AverageGrade);
        c.ChangeStatus(Status);
        c.LoadLabGrades(ExportLabGrades());
        c.Journal.Import(Journal.Export());
        if (HasPort) c.AssignToPort(PortRow, PortCol);
        return c;
    }
}
