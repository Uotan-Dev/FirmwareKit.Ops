using System.Buffers.Binary;
using System.Text;

namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件文件中的单个条目，包括其标识符、偏移量、大小和名称。</para>
/// Represents a single entry within an OPS firmware file, including its
/// identifier, offset, size, and name.
/// </summary>
public sealed class OpsEntry
{
    /// <summary>
    /// <para>获取条目标识符。</para>
    /// Gets the entry identifier.
    /// </summary>
    public uint Id { get; init; }

    /// <summary>
    /// <para>获取OPS流中条目数据开始的偏移量。</para>
    /// Gets the offset within the OPS stream where the entry data begins.
    /// </summary>
    public uint Offset { get; init; }

    /// <summary>
    /// <para>获取条目数据的字节大小。</para>
    /// Gets the size of the entry data in bytes.
    /// </summary>
    public uint Size { get; init; }

    /// <summary>
    /// <para>获取条目的名称（以空字符结尾的ASCII，最多ENTRY_NAME_SIZE字节）。</para>
    /// Gets the name of the entry (null-terminated ASCII, up to ENTRY_NAME_SIZE bytes).
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// <para>获取或设置条目的原始数据负载。此属性仅在内部使用，不属于公共API规范。</para>
    /// Gets or sets the raw data payload of the entry. This property is for internal use only and is not part of the public API specification.
    /// </summary>
    internal byte[] Data { get; private set; } = Array.Empty<byte>();

    internal void SetData(byte[] data)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }

    /// <summary>
    /// <para>使用小端字节序从只读字节跨度解析OpsEntry头部。
    /// 二进制布局为：Id(4) + Offset(4) + Size(4) + Name(20字节以空字符结尾的ASCII) = 32字节。</para>
    /// Parses an OpsEntry header from a read-only byte span using little-endian byte order.
    /// The binary layout is: Id(4) + Offset(4) + Size(4) + Name(20 null-terminated ASCII) = 32 bytes.
    /// </summary>
    /// <param name="data">
    /// <para>包含条目头部数据的字节跨度（长度必须至少为ENTRY_HEADER_SIZE字节）。</para>
    /// The byte span containing the entry header data (must be at least ENTRY_HEADER_SIZE bytes).
    /// </param>
    /// <returns>
    /// <para>解析后的OpsEntry实例。</para>
    /// A parsed OpsEntry instance.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <para>当数据跨度小于ENTRY_HEADER_SIZE时抛出。</para>
    /// Thrown when the data span is smaller than ENTRY_HEADER_SIZE.
    /// </exception>
    public static OpsEntry FromBytes(ReadOnlySpan<byte> data)
    {
        if (data.Length < OpsConstants.ENTRY_HEADER_SIZE)
            throw new ArgumentException($"Data length must be at least {OpsConstants.ENTRY_HEADER_SIZE} bytes", nameof(data));

        var nameBytes = data.Slice(12, OpsConstants.ENTRY_NAME_SIZE);
        var nullIndex = nameBytes.IndexOf((byte)0);
        var nameSpan = nullIndex >= 0 ? nameBytes.Slice(0, nullIndex) : nameBytes;

        return new OpsEntry
        {
            Id = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0, 4)),
            Offset = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4)),
            Size = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(8, 4)),
            Name = Encoding.ASCII.GetString(nameSpan.ToArray())
        };
    }

    /// <summary>
    /// <para>使用小端字节序将条目头部字段写入字节跨度。
    /// 目标跨度长度必须至少为ENTRY_HEADER_SIZE字节。
    /// 名称以空字符结尾的ASCII写入，并填充至ENTRY_NAME_SIZE字节。</para>
    /// Writes the entry header fields to a byte span using little-endian byte order.
    /// The destination span must be at least ENTRY_HEADER_SIZE bytes in length.
    /// The name is written as null-terminated ASCII padded to ENTRY_NAME_SIZE bytes.
    /// </summary>
    /// <param name="destination">
    /// <para>要写入条目头部数据的目标字节跨度。</para>
    /// The byte span to write the entry header data into.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <para>当目标跨度小于ENTRY_HEADER_SIZE时抛出。</para>
    /// Thrown when the destination span is smaller than ENTRY_HEADER_SIZE.
    /// </exception>
    public void WriteTo(Span<byte> destination)
    {
        if (destination.Length < OpsConstants.ENTRY_HEADER_SIZE)
            throw new ArgumentException($"Destination length must be at least {OpsConstants.ENTRY_HEADER_SIZE} bytes", nameof(destination));

        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(0, 4), Id);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(4, 4), Offset);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(8, 4), Size);

        destination.Slice(12, OpsConstants.ENTRY_NAME_SIZE).Clear();
        var nameBytes = Encoding.ASCII.GetBytes(Name);
        var copyLength = Math.Min(nameBytes.Length, OpsConstants.ENTRY_NAME_SIZE - 1);
        nameBytes.AsSpan(0, copyLength).CopyTo(destination.Slice(12, copyLength));
    }
}
