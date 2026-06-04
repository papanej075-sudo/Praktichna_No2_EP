using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using StudentLabSystem.Ports;

namespace StudentLabSystem.Models;

public class StudentGroup
{
    private readonly List<Student> _list = [];
    public PortMatrix PortMatrix { get; } = new();
    public string Name { get; set; } = "ІПЗ-21";
    public string Specialty { get; set; } = "Комп'ютерні науки";
    public int Course { get; set; } = 2;
    public int GroupSize => _list.Count;
    public IReadOnlyList<Student> Students => _list;

    public void AddStudent(Student s)
    {
        Student.ValidateRecordBookNumber(s.RecordBookNumber);
        if (_list.Any(x => x.RecordBookNumber == s.RecordBookNumber))
            throw new InvalidOperationException("Дублікат залікової.");
        _list.Add(s);
    }

    public bool RemoveStudent(string id) => _list.Remove(FindStudent(id)!);
    public Student? FindStudent(string id) =>
        string.IsNullOrWhiteSpace(id) ? null : _list.FirstOrDefault(s => s.RecordBookNumber == id.Trim());

    public Student? FindStudent(string name, bool exact) =>
        string.IsNullOrWhiteSpace(name) ? null : _list.FirstOrDefault(s =>
            exact ? s.FullName.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)
                  : s.FullName.Contains(name.Trim(), StringComparison.OrdinalIgnoreCase));

    public void AssignStudentToPort(Student s, int r, int c)
    {
        PortMatrix.EnsureInit();
        PortMatrix.Validate(r, c);
        if (_list.FirstOrDefault(x => x != s && x.PortRow == r && x.PortCol == c) is { } o)
            throw new InvalidOperationException($"Порт зайнятий: {o.FullName}");
        s.AssignToPort(r, c);
    }

    public List<Student> GetStudentsByPortStatus(bool open) =>
        !PortMatrix.IsInitialized ? [] : _list.Where(s => s.HasPort && PortMatrix.GetPort(s.PortRow, s.PortCol).IsOpen == open).ToList();

    public void ShowStatistics()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Група {Name} | {GroupSize} студ. | бал {(_list.Count == 0 ? 0 : _list.Average(s => s.AverageGrade)):F2}");
        sb.AppendLine($"Лаб. середній: {(_list.Count == 0 ? 0 : _list.Average(s => s.GetAverageLabGrade())):F2}");
        if (PortMatrix.IsInitialized) sb.AppendLine($"Відкритих портів: {PortMatrix.CountOpenPorts()}/256");
        Console.Write(sb);
    }

    static readonly JsonSerializerOptions JsonOpt = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public void SaveToFile(string path)
    {
        var dto = new GroupDto
        {
            Name = Name,
            Specialty = Specialty,
            Course = Course,
            MatrixInit = PortMatrix.IsInitialized,
            Students = _list.Select(s => new StudentDto
            {
                RecordBookNumber = s.RecordBookNumber,
                FullName = s.FullName,
                DateOfBirth = s.DateOfBirth,
                AverageGrade = s.AverageGrade,
                Status = s.Status,
                EnrollmentDate = s.EnrollmentDate,
                PersonalEmail = s.PersonalEmail,
                Notes = s.Notes,
                Grades = s.Journal.Export(),
                LabGrades = s.ExportLabGrades(),
                PortRow = s.PortRow,
                PortCol = s.PortCol
            }).ToList()
        };
        if (PortMatrix.IsInitialized)
        {
            dto.Ports = [];
            for (var r = 0; r < 16; r++)
                for (var c = 0; c < 16; c++)
                {
                    var p = PortMatrix.GetPort(r, c);
                    dto.Ports.Add(new PortDto(r, c, p.IsOpen, (byte[])p.DataBuffer.Clone()));
                }
        }
        File.WriteAllText(path, JsonSerializer.Serialize(dto, JsonOpt));
    }

    public static StudentGroup LoadFromFile(string path)
    {
        var d = JsonSerializer.Deserialize<GroupDto>(File.ReadAllText(path), JsonOpt)
                ?? throw new InvalidOperationException("Некоректний JSON.");
        var g = new StudentGroup { Name = d.Name, Specialty = d.Specialty, Course = d.Course };
        foreach (var sd in d.Students)
        {
            var s = new Student { RecordBookNumber = sd.RecordBookNumber, FullName = sd.FullName, DateOfBirth = sd.DateOfBirth, EnrollmentDate = sd.EnrollmentDate, PersonalEmail = sd.PersonalEmail, Notes = sd.Notes };
            s.Journal.Import(sd.Grades);
            s.LoadLabGrades(sd.LabGrades);
            s.UpdateAverageGrade(sd.AverageGrade);
            s.ChangeStatus(sd.Status);
            if (sd.PortRow >= 0) s.AssignToPort(sd.PortRow, sd.PortCol);
            g.AddStudent(s);
        }
        if (d.MatrixInit)
        {
            g.PortMatrix.Initialize();
            foreach (var p in d.Ports ?? []) g.PortMatrix.GetPort(p.R, p.C).Restore(p.Open, p.Buffer);
        }
        return g;
    }

    class GroupDto
    {
        public string Name { get; set; } = "";
        public string Specialty { get; set; } = "";
        public int Course { get; set; }
        public bool MatrixInit { get; set; }
        public List<StudentDto> Students { get; set; } = [];
        public List<PortDto>? Ports { get; set; }
    }

    class StudentDto
    {
        public string RecordBookNumber { get; set; } = "";
        public string FullName { get; set; } = "";
        public DateTime DateOfBirth { get; set; }
        public double AverageGrade { get; set; }
        public StudentStatus Status { get; set; }
        public DateTime EnrollmentDate { get; set; }
        public string? PersonalEmail { get; set; }
        public string Notes { get; set; } = "";
        public Dictionary<string, double> Grades { get; set; } = [];
        public byte[] LabGrades { get; set; } = new byte[Student.LabCount];
        public int PortRow { get; set; } = -1;
        public int PortCol { get; set; } = -1;
    }

    record PortDto(int R, int C, bool Open, byte[] Buffer);
}
