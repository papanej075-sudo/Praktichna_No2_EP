namespace StudentLabSystem.Ports;

/// <summary>
/// Симуляція порту вводу/виводу з буфером 64 байти.
/// </summary>
public class Port : ICloneable
{
    public const int BufferSize = 64;

    public int PortNumber { get; }
    public byte[] DataBuffer { get; }
    public bool IsOpen { get; private set; }
    public string DeviceName { get; }

    public Port(int portNumber, string deviceName)
    {
        if (portNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(portNumber));
        }

        if (string.IsNullOrWhiteSpace(deviceName))
        {
            throw new ArgumentException("Назва пристрою не може бути порожньою.", nameof(deviceName));
        }

        PortNumber = portNumber;
        DeviceName = deviceName.Trim();
        DataBuffer = new byte[BufferSize];
        IsOpen = false;
    }

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        Array.Clear(DataBuffer, 0, DataBuffer.Length);
    }

    public void Close()
    {
        IsOpen = false;
    }

    public int Write(byte[] data, int offset = 0)
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException($"Порт {PortNumber} закритий.");
        }

        ArgumentNullException.ThrowIfNull(data);

        var bytesToWrite = Math.Min(data.Length - offset, BufferSize);
        if (bytesToWrite <= 0)
        {
            return 0;
        }

        Array.Copy(data, offset, DataBuffer, 0, bytesToWrite);
        return bytesToWrite;
    }

    public byte[] Read(int count = BufferSize)
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException($"Порт {PortNumber} закритий.");
        }

        count = Math.Clamp(count, 0, BufferSize);
        var result = new byte[count];
        Array.Copy(DataBuffer, result, count);
        return result;
    }

    public object Clone()
    {
        var clone = new Port(PortNumber, DeviceName);
        clone.RestoreState(IsOpen, DataBuffer);
        return clone;
    }

    internal void RestoreState(bool isOpen, byte[]? buffer)
    {
        IsOpen = isOpen;
        if (buffer is not null && buffer.Length == BufferSize)
        {
            Array.Copy(buffer, DataBuffer, BufferSize);
        }
    }
}
