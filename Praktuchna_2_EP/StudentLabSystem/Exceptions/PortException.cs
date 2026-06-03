namespace StudentLabSystem.Exceptions;

/// <summary>
/// Виняток для операцій з портами вводу/виводу.
/// </summary>
public class PortException : Exception
{
    public int? Row { get; }
    public int? Col { get; }
    public int? PortNumber { get; }

    public PortException(string message) : base(message)
    {
    }

    public PortException(string message, int row, int col)
        : base(message)
    {
        Row = row;
        Col = col;
        PortNumber = row * 16 + col;
    }

    public PortException(string message, Exception inner) : base(message, inner)
    {
    }
}
