using System.Text;

namespace StudentLabSystem.Ports;

public class PortMatrix
{
    public const int Rows = 16, Cols = 16;
    private readonly Port[,] _m = new Port[Rows, Cols];

    public bool IsInitialized => _m[0, 0] is not null;

    public void Initialize()
    {
        for (var r = 0; r < Rows; r++)
            for (var c = 0; c < Cols; c++)
                _m[r, c] = new Port(r * Cols + c, $"LabDevice-R{r:D2}C{c:D2}");
    }

    public void EnsureInit() { if (!IsInitialized) throw new PortException("Ініціалізуйте матрицю (п.3)."); }

    public static void Validate(int r, int c)
    {
        if (r is < 0 or >= Rows || c is < 0 or >= Cols)
            throw new IndexOutOfRangeException($"({r},{c}) поза 16×16.");
    }

    Port At(int r, int c) { EnsureInit(); Validate(r, c); return _m[r, c]; }

    public Port GetPort(int r, int c) => At(r, c);
    public void OpenPort(int r, int c) => At(r, c).Open();
    public void ClosePort(int r, int c) => At(r, c).Close();

    public int WriteToPort(int r, int c, byte[] data)
    {
        var p = At(r, c);
        if (!p.IsOpen) throw new PortException($"Порт ({r},{c}) закритий.", r, c);
        return p.Write(data);
    }

    public byte[] ReadFromPort(int r, int c) => At(r, c).Read();

    public string ScanMatrix()
    {
        var sb = new StringBuilder("=== Скан 16×16 ===\n");
        var n = 0;
        ForEach((r, c, p) => { if (!p.IsOpen) return; n++; sb.AppendLine($"{r},{c} #{p.PortNumber} {p.DeviceName}"); });
        sb.Append(n == 0 ? "(немає відкритих)\n" : $"Відкритих: {n}\n");
        return sb.ToString();
    }

    public string GetFullMatrixState()
    {
        var sb = new StringBuilder("\n   " + string.Join("", Enumerable.Range(0, Cols).Select(c => $"{c,2}")) + "\n");
        for (var r = 0; r < Rows; r++)
        {
            sb.Append($"{r,2}|");
            for (var c = 0; c < Cols; c++) sb.Append(_m[r, c].IsOpen ? " O" : " .");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public List<(int R, int C, Port P)> FindOpenPortsByDevice(string q)
    {
        var list = new List<(int, int, Port)>();
        if (string.IsNullOrWhiteSpace(q)) return list;
        ForEach((r, c, p) => { if (p.IsOpen && p.DeviceName.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)) list.Add((r, c, p)); });
        return list;
    }

    public int CountOpenPorts() { var n = 0; if (!IsInitialized) return 0; ForEach((_, _, p) => { if (p.IsOpen) n++; }); return n; }
    public Port? FindPortByNumber(int n) => !IsInitialized || n is < 0 or >= 256 ? null : _m[n / Cols, n % Cols];

    void ForEach(Action<int, int, Port> act)
    {
        EnsureInit();
        for (var r = 0; r < Rows; r++)
            for (var c = 0; c < Cols; c++)
                act(r, c, _m[r, c]);
    }
}
