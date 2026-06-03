using System.Text;
using StudentLabSystem.Exceptions;

namespace StudentLabSystem.Ports;

/// <summary>
/// Матриця портів 16×16 (двовимірний масив).
/// </summary>
public class PortMatrix
{
    public const int Rows = 16;
    public const int Cols = 16;

    private readonly Port[,] _matrix;

    public PortMatrix()
    {
        _matrix = new Port[Rows, Cols];
    }

    public void Initialize()
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Cols; col++)
            {
                var portNumber = row * Cols + col;
                _matrix[row, col] = new Port(portNumber, $"LabDevice-R{row:D2}C{col:D2}");
            }
        }
    }

    public bool IsInitialized => _matrix[0, 0] is not null;

    public void EnsureInitialized()
    {
        if (!IsInitialized)
        {
            throw new PortException("Матрицю портів не ініціалізовано. Виконайте Initialize().");
        }
    }

    public static void ValidateCoordinates(int row, int col)
    {
        if (row is < 0 or >= Rows || col is < 0 or >= Cols)
        {
            throw new IndexOutOfRangeException(
                $"Координати ({row}, {col}) поза межами матриці {Rows}×{Cols}.");
        }
    }

    public Port GetPort(int row, int col)
    {
        EnsureInitialized();
        ValidateCoordinates(row, col);
        return _matrix[row, col];
    }

    public void OpenPort(int row, int col)
    {
        EnsureInitialized();
        ValidateCoordinates(row, col);
        _matrix[row, col].Open();
    }

    public void ClosePort(int row, int col)
    {
        EnsureInitialized();
        ValidateCoordinates(row, col);
        _matrix[row, col].Close();
    }

    public int WriteToPort(int row, int col, byte[] data)
    {
        EnsureInitialized();
        ValidateCoordinates(row, col);
        var port = _matrix[row, col];

        if (!port.IsOpen)
        {
            throw new PortException($"Порт ({row}, {col}) закритий.", row, col);
        }

        return port.Write(data);
    }

    public byte[] ReadFromPort(int row, int col, int count = Port.BufferSize)
    {
        EnsureInitialized();
        ValidateCoordinates(row, col);
        var port = _matrix[row, col];

        if (!port.IsOpen)
        {
            throw new PortException($"Порт ({row}, {col}) закритий.", row, col);
        }

        return port.Read(count);
    }

    /// <summary>
    /// Сканує матрицю та повертає форматований звіт (StringBuilder).
    /// </summary>
    public string ScanMatrix()
    {
        EnsureInitialized();
        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 70));
        sb.AppendLine("  СКАНУВАННЯ МАТРИЦІ ПОРТІВ 16×16");
        sb.AppendLine(new string('=', 70));
        sb.AppendLine($"{"Ряд",-4} {"Кол",-4} {"№",-5} {"Статус",-10} {"Пристрій",-20}");
        sb.AppendLine(new string('-', 70));

        var openCount = 0;
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Cols; col++)
            {
                var port = _matrix[row, col];
                if (port.IsOpen)
                {
                    openCount++;
                    sb.AppendLine(
                        $"{row,-4} {col,-4} {port.PortNumber,-5} {"ВІДКРИТИЙ",-10} {port.DeviceName,-20}");
                }
            }
        }

        if (openCount == 0)
        {
            sb.AppendLine("  (немає відкритих портів)");
        }

        sb.AppendLine(new string('-', 70));
        sb.AppendLine($"  Відкритих портів: {openCount} / {Rows * Cols}");
        sb.AppendLine(new string('=', 70));
        return sb.ToString();
    }

    /// <summary>
    /// Повний стан матриці для виведення в консоль.
    /// </summary>
    public string GetFullMatrixState()
    {
        EnsureInitialized();
        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine("     " + string.Join(" ", Enumerable.Range(0, Cols).Select(c => $"{c,2}")));
        sb.AppendLine("    " + new string('-', Cols * 3 + 1));

        for (var row = 0; row < Rows; row++)
        {
            sb.Append($"{row,2} |");
            for (var col = 0; col < Cols; col++)
            {
                var symbol = _matrix[row, col].IsOpen ? 'O' : '.';
                sb.Append($" {symbol,2}");
            }

            sb.AppendLine();
        }

        sb.AppendLine("  Легенда: O — відкритий, . — закритий");
        return sb.ToString();
    }

    /// <summary>
    /// Пошук у двовимірній матриці: всі відкриті порти певного пристрою.
    /// </summary>
    public List<(int Row, int Col, Port Port)> FindOpenPortsByDevice(string deviceNamePart)
    {
        EnsureInitialized();
        if (string.IsNullOrWhiteSpace(deviceNamePart))
        {
            return [];
        }

        var query = deviceNamePart.Trim();
        var results = new List<(int, int, Port)>();

        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Cols; col++)
            {
                var port = _matrix[row, col];
                if (port.IsOpen &&
                    port.DeviceName.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add((row, col, port));
                }
            }
        }

        return results;
    }

    public int CountOpenPorts()
    {
        if (!IsInitialized)
        {
            return 0;
        }

        var count = 0;
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Cols; col++)
            {
                if (_matrix[row, col].IsOpen)
                {
                    count++;
                }
            }
        }

        return count;
    }

    public Port? FindPortByNumber(int portNumber)
    {
        if (!IsInitialized || portNumber is < 0 or >= Rows * Cols)
        {
            return null;
        }

        var row = portNumber / Cols;
        var col = portNumber % Cols;
        return _matrix[row, col];
    }
}
