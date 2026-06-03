using System.Text.Json.Serialization;

namespace StudentLabSystem.Models;

public class GradeJournal
{
    private readonly Dictionary<string, double> _grades = new(StringComparer.OrdinalIgnoreCase);

    [JsonInclude]
    public IReadOnlyDictionary<string, double> Grades => _grades;

    public void SetGrade(string subject, double grade)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Назва предмета не може бути порожньою.", nameof(subject));
        }

        ValidateGrade(grade);
        _grades[subject.Trim()] = Math.Round(grade, 2);
    }

    public bool RemoveGrade(string subject) => _grades.Remove(subject.Trim());

    public double RecalculateAverage() =>
        _grades.Count == 0 ? 0 : Math.Round(_grades.Values.Average(), 2);

    public bool HasGrades => _grades.Count > 0;

    internal Dictionary<string, double> GetGradesForSerialization() => new(_grades);

    internal void LoadGrades(Dictionary<string, double>? grades)
    {
        _grades.Clear();
        if (grades is null)
        {
            return;
        }

        foreach (var (subject, grade) in grades)
        {
            ValidateGrade(grade);
            _grades[subject] = Math.Round(grade, 2);
        }
    }

    private static void ValidateGrade(double grade)
    {
        if (grade is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(grade), "Оцінка має бути від 0 до 100.");
        }
    }
}
