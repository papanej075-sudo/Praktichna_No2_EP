namespace StudentLabSystem.Ports;

public class PortException(string message, int? row = null, int? col = null) : Exception(message)
{
    public int? Row { get; } = row;
    public int? Col { get; } = col;
}

public class Port : ICloneable
{
    public const int BufferSize = 64;
    public int PortNumber { get; }
    public byte[] DataBuffer { get; } = new byte[BufferSize];
    public bool IsOpen { get; private set; }
    public string DeviceName { get; }

    public Port(int num, string device)
    {
        PortNumber = num;
        DeviceName = device.Trim();
    }

    public void Open() { IsOpen = true; Array.Clear(DataBuffer); }
    public void Close() => IsOpen = false;

    public int Write(byte[] data, int off = 0)
    {
        if (!IsOpen) throw new InvalidOperationException("Порт закритий.");
        var n = Math.Min(data.Length - off, BufferSize);
        if (n > 0) Array.Copy(data, off, DataBuffer, 0, n);
        return n;
    }

    public byte[] Read(int count = BufferSize)
    {
        if (!IsOpen) throw new InvalidOperationException("Порт закритий.");
        count = Math.Clamp(count, 0, BufferSize);
        var r = new byte[count];
        Array.Copy(DataBuffer, r, count);
        return r;
    }

    public object Clone() { var p = new Port(PortNumber, DeviceName); p.Restore(IsOpen, DataBuffer); return p; }
    internal void Restore(bool open, byte[]? buf) { IsOpen = open; if (buf?.Length == BufferSize) Array.Copy(buf, DataBuffer, BufferSize); }
}
