using System.Text.Json.Serialization;

namespace StudentGroupManagement.Models;

/// <summary>
/// Журнал оцінок студента за предметами з автоматичним перерахунком середнього балу.
/// </summary>
public class GradeJournal
{
    private readonly Dictionary<string, double> _grades = new(StringComparer.OrdinalIgnoreCase);

    [JsonInclude]
    public IReadOnlyDictionary<string, double> Grades => _grades;

    /// <summary>
    /// Додає або оновлює оцінку за предметом (0–100).
    /// </summary>
    public void SetGrade(string subject, double grade)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Назва предмета не може бути порожньою.", nameof(subject));
        }

        ValidateGrade(grade);
        _grades[subject.Trim()] = Math.Round(grade, 2);
    }

    /// <summary>
    /// Видаляє оцінку за предметом.
    /// </summary>
    public bool RemoveGrade(string subject)
    {
        return _grades.Remove(subject.Trim());
    }

    /// <summary>
    /// Обчислює середній бал за всіма предметами в журналі.
    /// </summary>
    public double RecalculateAverage()
    {
        if (_grades.Count == 0)
        {
            return 0;
        }

        return Math.Round(_grades.Values.Average(), 2);
    }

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
            throw new ArgumentOutOfRangeException(nameof(grade), "Оцінка має бути в діапазоні від 0 до 100.");
        }
    }
}
