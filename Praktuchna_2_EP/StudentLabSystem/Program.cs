using System.Globalization;
using System.Text;
using StudentLabSystem.Logging;
using StudentLabSystem.Models;
using StudentLabSystem.Ports;

namespace StudentLabSystem;

internal static class Program
{
    const string DataFile = "lab_system_data.json";
    static StudentGroup _g = DefaultGroup();
    static readonly PortLogger _log = new();

    static void Main()
    {
        Console.OutputEncoding = Console.InputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== Система групи + лаб. порти (ПР №2) ===\nГрупа: " + _g.Name);
        for (var run = true; run;)
        {
            PrintMenu();
            try
            {
                run = (Console.ReadLine()?.Trim()) switch
                {
                    "0" => false,
                    "1" => Cmd(CmdStudent),
                    "2" => Cmd(CmdLabList),
                    "3" => Cmd(() => { _g.PortMatrix.Initialize(); _log.Log("INIT", 0, "16x16"); Console.WriteLine("OK"); }),
                    "4" => Cmd(CmdPortToggle),
                    "5" => Cmd(CmdPortWrite),
                    "6" => Cmd(CmdPortRead),
                    "7" => Cmd(() => { _g.PortMatrix.EnsureInit(); Console.Write(_g.PortMatrix.GetFullMatrixState() + _g.PortMatrix.ScanMatrix()); }),
                    "8" => Cmd(CmdAssign),
                    "9" => Cmd(CmdLabSim),
                    "10" => Cmd(() => { Console.Write(_log.GetFullLog()); if (Io.Ask("Зберегти port_log.txt? y/n") == "y") _log.SaveLogToFile(); }),
                    "11" => Cmd(CmdSearch),
                    "12" => Cmd(CmdSaveLoad),
                    "13" => Cmd(CmdStats),
                    "14" => Cmd(() => { var n = Io.Int("Записів", 120); var r = _log.GenerateLargeReport(n); Console.WriteLine(r[..Math.Min(1500, r.Length)]); _log.SaveLargeReport("large_report.txt", n); }),
                    _ => Cmd(() => Console.WriteLine("Невірний пункт."))
                };
            }
            catch (Exception ex) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("Помилка: " + ex.Message); Console.ResetColor(); }
            if (run) { Console.WriteLine("\nEnter..."); Console.ReadLine(); }
        }
    }

    static bool Cmd(Action a) { a(); return true; }

    static void PrintMenu()
    {
        var m = new StringBuilder("\n1-дод/видал 2-лаб.оцінки 3-ініт матриця 4-відкр/закр порт\n");
        m.Append("5-запис 6-читання 7-стан матриці 8-прив'язка 9-симуляція ЛР\n");
        m.Append("10-лог 11-пошук 12-json 13-статистика 14-звіт 0-вихід\nПункт: ");
        Console.Write(m);
    }

    static StudentGroup DefaultGroup()
    {
        var g = new StudentGroup();
        var s = new Student { RecordBookNumber = "12345678", FullName = "Іваненко Петро Сергійович", DateOfBirth = new(2004, 5, 15) };
        s.UpdateAverageGrade(85); s.AddLabGrade(1, 90);
        g.AddStudent(s);
        return g;
    }

    static void CmdStudent()
    {
        if (Io.Ask("1-додати 2-видалити") == "1")
        {
            var id = Io.Line("Залікова 8 цифр");
            Student.ValidateRecordBookNumber(id);
            if (_g.FindStudent(id) != null) throw new InvalidOperationException("Існує");
            var s = new Student { RecordBookNumber = id, FullName = Io.Line("ПІБ"), DateOfBirth = Io.Date("Народження dd.MM.yyyy") };
            s.UpdateAverageGrade(Io.Dbl("Бал", 0, 100));
            _g.AddStudent(s);
            Console.WriteLine("Додано.");
        }
        else Console.WriteLine(_g.RemoveStudent(Io.Line("Залікова")) ? "Видалено." : "Не знайдено.");
    }

    static void CmdLabList()
    {
        var sb = new StringBuilder();
        foreach (var s in _g.Students.OrderBy(x => x.FullName))
            sb.AppendLine($"{s.FullName}: лаб.сер.={s.GetAverageLabGrade():F1} [{string.Join(",", s.LabGrades.Where(x => x > 0))}]");
        Console.Write(sb.Length > 0 ? sb : "Порожньо\n");
    }

    static (int r, int c) IoPort()
    {
        var r = Io.Int("Ряд 0-15");
        var c = Io.Int("Кол 0-15");
        PortMatrix.Validate(r, c);
        return (r, c);
    }

    static void CmdPortToggle()
    {
        _g.PortMatrix.EnsureInit();
        var (r, c) = IoPort();
        var p = _g.PortMatrix.GetPort(r, c);
        if (Io.Ask("1-відкрити 2-закрити") == "1") { _g.PortMatrix.OpenPort(r, c); _log.Log("OPEN", p.PortNumber, $"{r},{c}"); }
        else { _g.PortMatrix.ClosePort(r, c); _log.Log("CLOSE", p.PortNumber, $"{r},{c}"); }
    }

    static void CmdPortWrite()
    {
        _g.PortMatrix.EnsureInit();
        var (r, c) = IoPort();
        var n = _g.PortMatrix.WriteToPort(r, c, Encoding.UTF8.GetBytes(Io.Line("Текст")));
        _log.Log("WRITE", r * 16 + c, $"{n} байт");
        Console.WriteLine($"Записано {n}");
    }

    static void CmdPortRead()
    {
        _g.PortMatrix.EnsureInit();
        var (r, c) = IoPort();
        var d = _g.PortMatrix.ReadFromPort(r, c);
        Console.WriteLine(Encoding.UTF8.GetString(d).TrimEnd('\0'));
        _log.Log("READ", r * 16 + c, "");
    }

    static void CmdAssign()
    {
        _g.PortMatrix.EnsureInit();
        var s = _g.FindStudent(Io.Line("Залікова")) ?? throw new InvalidOperationException("Не знайдено");
        var (r, c) = IoPort();
        _g.AssignStudentToPort(s, r, c);
        Console.WriteLine($"Прив'язано ({r},{c})");
    }

    static void CmdLabSim()
    {
        _g.PortMatrix.EnsureInit();
        var s = _g.FindStudent(Io.Line("Залікова")) ?? throw new InvalidOperationException("Не знайдено");
        if (!s.HasPort) throw new InvalidOperationException("Прив'яжіть до порту (п.8)");
        var lab = Io.Int($"ЛР 1-{Student.LabCount}");
        var gr = (byte)Io.Dbl("Оцінка", 0, 100);
        s.AddLabGrade(lab, gr);
        if (!_g.PortMatrix.GetPort(s.PortRow, s.PortCol).IsOpen) _g.PortMatrix.OpenPort(s.PortRow, s.PortCol);
        _g.PortMatrix.WriteToPort(s.PortRow, s.PortCol, Encoding.UTF8.GetBytes($"LAB{lab}|{gr}"));
        _log.Log("LAB", s.PortRow * 16 + s.PortCol, $"{s.FullName} ЛР{lab}={gr}");
        Console.WriteLine($"OK, лаб.сер.={s.GetAverageLabGrade():F2}");
    }

    static void CmdSearch()
    {
        switch (Io.Ask("1-залікова 2-ПІБ 3-порт# 4-пристрій"))
        {
            case "1": (_g.FindStudent(Io.Line("Залікова")) ?? throw new()).ShowDetailedInfo(); break;
            case "2": (_g.FindStudent(Io.Line("ПІБ"), false) ?? throw new InvalidOperationException("Не знайдено")).ShowDetailedInfo(); break;
            case "3":
                _g.PortMatrix.EnsureInit();
                var p = _g.PortMatrix.FindPortByNumber(Io.Int("Порт 0-255"));
                Console.WriteLine(p is null ? "Немає" : $"#{p.PortNumber} {p.DeviceName} {(p.IsOpen ? "відкр." : "закр.")}");
                break;
            case "4":
                _g.PortMatrix.EnsureInit();
                foreach (var (r, c, port) in _g.PortMatrix.FindOpenPortsByDevice(Io.Line("Назва")))
                    Console.WriteLine($"({r},{c}) #{port.PortNumber} {port.DeviceName}");
                break;
        }
    }

    static void CmdSaveLoad()
    {
        var path = Io.Line($"Файл (Enter={DataFile})");
        if (string.IsNullOrWhiteSpace(path)) path = DataFile;
        if (Io.Ask("1-зберегти 2-завантажити") == "1") { _g.SaveToFile(path); Console.WriteLine("OK " + Path.GetFullPath(path)); }
        else { _g = StudentGroup.LoadFromFile(path); Console.WriteLine($"OK {_g.GroupSize} студ."); }
    }

    static void CmdStats()
    {
        _g.ShowStatistics();
        foreach (var s in _g.GetStudentsByPortStatus(true))
            Console.WriteLine($"  {s.FullName} → ({s.PortRow},{s.PortCol})");
    }
}

static class Io
{
    public static string Line(string p) { Console.Write(p + ": "); return Read() ?? throw new ArgumentException("Порожньо"); }
    public static string Ask(string p) { Console.Write(p + ": "); return Console.ReadLine()?.Trim() ?? ""; }
    public static int Int(string p, int def = 0) { Console.Write(p + ": "); var s = Console.ReadLine()?.Trim(); return string.IsNullOrEmpty(s) ? def : int.Parse(s); }
    public static double Dbl(string p, double a, double b) { var v = double.Parse(Line(p).Replace(',', '.'), CultureInfo.InvariantCulture); if (v < a || v > b) throw new ArgumentException(); return v; }
    public static DateTime Date(string p) => DateTime.ParseExact(Line(p), "dd.MM.yyyy", CultureInfo.InvariantCulture);
    static string Read() { var s = Console.ReadLine()?.Trim(); return string.IsNullOrWhiteSpace(s) ? null! : s; }
}
