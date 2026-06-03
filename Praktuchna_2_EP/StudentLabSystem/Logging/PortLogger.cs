using System.Text;

namespace StudentLabSystem.Logging;

/// <summary>
/// Логування операцій з портами через StringBuilder.
/// </summary>
public class PortLogger
{
    private readonly StringBuilder _log = new();
    private readonly object _sync = new();

    public int EntryCount { get; private set; }

    public void LogOperation(string operation, int portNumber, string details)
    {
        lock (_sync)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            _log.Append('[').Append(timestamp).Append("] ");
            _log.Append("Порт #").Append(portNumber).Append(" | ");
            _log.Append(operation).Append(" | ");
            _log.AppendLine(details);
            EntryCount++;
        }
    }

    public string GetFullLog()
    {
        lock (_sync)
        {
            if (_log.Length == 0)
            {
                return "(лог порожній)";
            }

            return _log.ToString();
        }
    }

    public void SaveLogToFile(string filePath = "port_log.txt")
    {
        lock (_sync)
        {
            File.WriteAllText(filePath, _log.ToString());
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _log.Clear();
            EntryCount = 0;
        }
    }

    /// <summary>
    /// Генерація великого звіту (100+ записів) для демонстрації StringBuilder.
    /// </summary>
    public string GenerateLargeReport(int recordCount = 120)
    {
        var report = new StringBuilder();
        report.AppendLine(new string('=', 60));
        report.AppendLine($"  ВЕЛИКИЙ ЗВІТ ПОРТІВ ({recordCount} записів)");
        report.AppendLine(new string('=', 60));

        for (var i = 0; i < recordCount; i++)
        {
            report.Append("Запис #").Append(i + 1).Append(": ");
            report.Append("Порт ").Append(i % 256);
            var operation = (i % 3) switch { 0 => "OPEN", 1 => "WRITE", _ => "READ" };
            report.Append(", операція ").Append(operation);
            report.Append(", деталі: симуляція лабораторії ");
            report.AppendLine(DateTime.Now.AddSeconds(-i).ToString("HH:mm:ss"));
        }

        report.AppendLine(new string('=', 60));
        report.Append("Довжина звіту (символів): ").AppendLine(report.Length.ToString());
        return report.ToString();
    }

    public void SaveLargeReportToFile(string filePath = "large_report.txt", int recordCount = 120)
    {
        var content = GenerateLargeReport(recordCount);
        File.WriteAllText(filePath, content);
    }
}
