using System.Text;

namespace StudentLabSystem.Logging;

public class PortLogger
{
    private readonly StringBuilder _log = new();

    public void Log(string op, int port, string details) =>
        _log.Append('[').Append(DateTime.Now.ToString("HH:mm:ss")).Append("] #").Append(port).Append(' ').Append(op).Append(": ").AppendLine(details);

    public string GetFullLog() => _log.Length == 0 ? "(порожньо)" : _log.ToString();
    public void SaveLogToFile(string path = "port_log.txt") => File.WriteAllText(path, _log.ToString());

    public string GenerateLargeReport(int n = 120)
    {
        var r = new StringBuilder($"=== Звіт {n} записів ===\n");
        for (var i = 0; i < n; i++)
            r.AppendLine($"#{i + 1} порт {i % 256} {((i % 3) switch { 0 => "OPEN", 1 => "WRITE", _ => "READ" })}");
        r.Append("Довжина: ").AppendLine(r.Length.ToString());
        return r.ToString();
    }

    public void SaveLargeReport(string path = "large_report.txt", int n = 120) =>
        File.WriteAllText(path, GenerateLargeReport(n));
}
