using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件文件的头部，包含有关文件结构、加密模式和完整性校验和的元数据。</para>
/// Represents the header of an OPS firmware file, containing metadata
/// about the file structure, encryption mode, and integrity checksum.
/// </summary>
public sealed class OpsHeader
{
    /// <summary>
    /// <para>获取标识OPS文件格式的魔术字节。</para>
    /// Gets the magic bytes identifying the OPS file format.
    /// </summary>
    public string Magic { get; init; } = OpsConstants.OPS_MAGIC;

    /// <summary>
    /// <para>获取OPS格式版本号。</para>
    /// Gets the OPS format version number.
    /// </summary>
    public uint Version { get; init; }

    /// <summary>
    /// <para>获取头部的字节大小。</para>
    /// Gets the size of the header in bytes.
    /// </summary>
    public uint HeaderSize { get; init; }

    /// <summary>
    /// <para>获取文件的总字节大小。</para>
    /// Gets the total file size in bytes.
    /// </summary>
    public uint FileSize { get; init; }

    /// <summary>
    /// <para>获取OPS文件中的条目数量。</para>
    /// Gets the number of entries in the OPS file.
    /// </summary>
    public uint EntryCount { get; init; }

    /// <summary>
    /// <para>获取头部中的标志字段。</para>
    /// Gets the flags field from the header.
    /// </summary>
    public uint Flags { get; init; }

    /// <summary>
    /// <para>获取用于数据对齐的块大小（字节）。</para>
    /// Gets the chunk size used for data alignment in bytes.
    /// </summary>
    public uint ChunkSize { get; init; }

    /// <summary>
    /// <para>获取应用于OPS文件数据的加密模式。</para>
    /// Gets the encryption mode applied to the OPS file data.
    /// </summary>
    public OpsEncryptionMode Mode { get; init; }

    /// <summary>
    /// <para>获取用于头部完整性验证的16字节校验和。</para>
    /// Gets the 16-byte checksum for header integrity verification.
    /// </summary>
    public byte[] Checksum { get; init; } = new byte[OpsConstants.HEADER_CHECKSUM_SIZE];

    /// <summary>
    /// <para>获取用于未来扩展的4字节保留字段。</para>
    /// Gets the 4-byte reserved field for future use.
    /// </summary>
    public byte[] Reserved { get; init; } = new byte[OpsConstants.HEADER_RESERVED_SIZE];

    /// <summary>
    /// <para>获取一个值，指示头部是否包含有效的OPS魔术签名。</para>
    /// Gets a value indicating whether the header contains a valid OPS magic signature.
    /// </summary>
    public bool IsValid => Magic == OpsConstants.OPS_MAGIC;

    /// <summary>
    /// <para>使用小端字节序从只读字节跨度解析OpsHeader。
    /// 二进制布局为：Magic(4) + Version(4) + HeaderSize(4) + FileSize(4) +
    /// EntryCount(4) + Flags(4) + ChunkSize(4) + Mode(4) + Checksum(16) + Reserved(4) = 52字节。</para>
    /// Parses an OpsHeader from a read-only byte span using little-endian byte order.
    /// The binary layout is: Magic(4) + Version(4) + HeaderSize(4) + FileSize(4) +
    /// EntryCount(4) + Flags(4) + ChunkSize(4) + Mode(4) + Checksum(16) + Reserved(4) = 52 bytes.
    /// </summary>
    /// <param name="data">
    /// <para>包含头部数据的字节跨度（长度必须至少为HEADER_SIZE字节）。</para>
    /// The byte span containing the header data (must be at least HEADER_SIZE bytes).
    /// </param>
    /// <returns>
    /// <para>解析后的OpsHeader实例。</para>
    /// A parsed OpsHeader instance.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <para>当数据跨度小于HEADER_SIZE时抛出。</para>
    /// Thrown when the data span is smaller than HEADER_SIZE.
    /// </exception>
    public static OpsHeader FromBytes(ReadOnlySpan<byte> data)
    {
        if (data.Length < OpsConstants.HEADER_SIZE)
            throw new ArgumentException($"Data length must be at least {OpsConstants.HEADER_SIZE} bytes", nameof(data));

        return new OpsHeader
        {
            Magic = Encoding.ASCII.GetString(data.Slice(0, 4).ToArray()),
            Version = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4)),
            HeaderSize = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(8, 4)),
            FileSize = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(12, 4)),
            EntryCount = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(16, 4)),
            Flags = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(20, 4)),
            ChunkSize = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(24, 4)),
            Mode = (OpsEncryptionMode)BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(28, 4)),
            Checksum = data.Slice(32, OpsConstants.HEADER_CHECKSUM_SIZE).ToArray(),
            Reserved = data.Slice(48, OpsConstants.HEADER_RESERVED_SIZE).ToArray()
        };
    }

    /// <summary>
    /// <para>使用小端字节序将头部字段写入字节跨度。
    /// 目标跨度长度必须至少为HEADER_SIZE字节。</para>
    /// Writes the header fields to a byte span using little-endian byte order.
    /// The destination span must be at least HEADER_SIZE bytes in length.
    /// </summary>
    /// <param name="destination">
    /// <para>要写入头部数据的目标字节跨度。</para>
    /// The byte span to write the header data into.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <para>当目标跨度小于HEADER_SIZE时抛出。</para>
    /// Thrown when the destination span is smaller than HEADER_SIZE.
    /// </exception>
    public void WriteTo(Span<byte> destination)
    {
        if (destination.Length < OpsConstants.HEADER_SIZE)
            throw new ArgumentException($"Destination length must be at least {OpsConstants.HEADER_SIZE} bytes", nameof(destination));

        var magicBytes = Encoding.ASCII.GetBytes(Magic);
        magicBytes.AsSpan(0, Math.Min(magicBytes.Length, 4)).CopyTo(destination.Slice(0, 4));
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(4, 4), Version);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(8, 4), HeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(12, 4), FileSize);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(16, 4), EntryCount);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(20, 4), Flags);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(24, 4), ChunkSize);
        BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(28, 4), (uint)Mode);

        var checksumSpan = Checksum.AsSpan();
        var destChecksum = destination.Slice(32, OpsConstants.HEADER_CHECKSUM_SIZE);
        destChecksum.Clear();
        checksumSpan.Slice(0, Math.Min(checksumSpan.Length, OpsConstants.HEADER_CHECKSUM_SIZE)).CopyTo(destChecksum);

        var reservedSpan = Reserved.AsSpan();
        var destReserved = destination.Slice(48, OpsConstants.HEADER_RESERVED_SIZE);
        destReserved.Clear();
        reservedSpan.Slice(0, Math.Min(reservedSpan.Length, OpsConstants.HEADER_RESERVED_SIZE)).CopyTo(destReserved);
    }

    /// <summary>
    /// <para>计算OPS头部的校验和（MD5哈希），跳过Checksum字段本身。
    /// 校验和由头部字节[0..31]和[48..51]计算得出，跳过偏移量32处16字节的Checksum字段。</para>
    /// Computes the checksum (MD5 hash) of the OPS header, excluding the Checksum field itself.
    /// The checksum is computed from header bytes [0..31] and [48..51], skipping the 16-byte Checksum field at offset 32.
    /// </summary>
    /// <param name="header">
    /// <para>要计算校验和的OPS头部。</para>
    /// The OPS header to compute the checksum for.
    /// </param>
    /// <returns>
    /// <para>16字节的MD5哈希值。</para>
    /// A 16-byte MD5 hash value.
    /// </returns>
    public static byte[] ComputeChecksum(OpsHeader header)
    {
        var buffer = new byte[OpsConstants.HEADER_SIZE];
        header.WriteTo(buffer);

        using var md5 = MD5.Create();
        var ms = new MemoryStream();
        ms.Write(buffer, 0, 32);
        ms.Write(buffer, 48, OpsConstants.HEADER_SIZE - 48);
        ms.Position = 0;
        return md5.ComputeHash(ms);
    }

    /// <summary>
    /// <para>验证头部校验和是否匹配。
    /// 如果校验和字段全为零（未计算），则视为有效以保持向后兼容性。</para>
    /// Verifies whether the header checksum matches.
    /// If the checksum field is all zeros (not computed), it is treated as valid for backward compatibility.
    /// </summary>
    /// <returns>
    /// <para>如果校验和匹配返回 true；否则返回 false。如果校验和字段全为零（未计算），也返回 true。</para>
    /// True if the checksum matches; otherwise false. Also returns true if the checksum field is all zeros (not computed).
    /// </returns>
    public bool VerifyChecksum()
    {
        bool allZero = true;
        for (int i = 0; i < Checksum.Length; i++)
        {
            if (Checksum[i] != 0)
            {
                allZero = false;
                break;
            }
        }

        if (allZero)
            return true;

        var computed = ComputeChecksum(this);
        return computed.AsSpan().SequenceEqual(Checksum);
    }
}
