using FirmwareKit.Ops.Models;
using System.Buffers.Binary;
using System.Text;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>OpsHeader 类的单元测试。</para>
/// Unit tests for the OpsHeader class.
/// </summary>
public class OpsHeaderTests
{
    /// <summary>
    /// <para>验证从有效字节数据解析的 OpsHeader 返回正确的字段值。</para>
    /// Verifies that OpsHeader parsed from valid byte data returns correct field values.
    /// </summary>
    [Fact]
    public void FromBytes_ValidData_ReturnsCorrectHeader()
    {
        var data = new byte[OpsConstants.HEADER_SIZE];
        Encoding.ASCII.GetBytes("OPS\0").AsSpan().CopyTo(data.AsSpan(0, 4));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4, 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(8, 4), 52);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(12, 4), 1024);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(16, 4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(20, 4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(24, 4), 0x200);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(28, 4), 1);

        var header = OpsHeader.FromBytes(data);

        Assert.Equal("OPS\0", header.Magic);
        Assert.Equal(1u, header.Version);
        Assert.Equal(52u, header.HeaderSize);
        Assert.Equal(1024u, header.FileSize);
        Assert.Equal(3u, header.EntryCount);
        Assert.Equal(0u, header.Flags);
        Assert.Equal(0x200u, header.ChunkSize);
        Assert.Equal(OpsEncryptionMode.SBox, header.Mode);
    }

    /// <summary>
    /// <para>验证当传入不足 52 字节的数据时，FromBytes 抛出 ArgumentException。</para>
    /// Verifies that FromBytes throws ArgumentException when data is less than 52 bytes.
    /// </summary>
    [Fact]
    public void FromBytes_InsufficientData_ThrowsArgumentException()
    {
        var data = new byte[51];

        Assert.Throws<ArgumentException>(() => OpsHeader.FromBytes(data));
    }

    /// <summary>
    /// <para>验证将 OpsHeader 写入字节再读回后，所有字段值保持一致。</para>
    /// Verifies that writing an OpsHeader to bytes and reading it back produces equal field values.
    /// </summary>
    [Fact]
    public void WriteTo_ValidHeader_RoundTrip()
    {
        var original = new OpsHeader
        {
            Magic = OpsConstants.OPS_MAGIC,
            Version = 2,
            HeaderSize = 52,
            FileSize = 2048,
            EntryCount = 5,
            Flags = 1,
            ChunkSize = 0x200,
            Mode = OpsEncryptionMode.AesEcb,
            Checksum = new byte[OpsConstants.HEADER_CHECKSUM_SIZE],
            Reserved = new byte[OpsConstants.HEADER_RESERVED_SIZE]
        };

        original.Checksum[0] = 0xAB;
        original.Reserved[0] = 0xCD;

        var buffer = new byte[OpsConstants.HEADER_SIZE];
        original.WriteTo(buffer);

        var parsed = OpsHeader.FromBytes(buffer);

        Assert.Equal(original.Magic, parsed.Magic);
        Assert.Equal(original.Version, parsed.Version);
        Assert.Equal(original.HeaderSize, parsed.HeaderSize);
        Assert.Equal(original.FileSize, parsed.FileSize);
        Assert.Equal(original.EntryCount, parsed.EntryCount);
        Assert.Equal(original.Flags, parsed.Flags);
        Assert.Equal(original.ChunkSize, parsed.ChunkSize);
        Assert.Equal(original.Mode, parsed.Mode);
        Assert.Equal(original.Checksum, parsed.Checksum);
        Assert.Equal(original.Reserved, parsed.Reserved);
    }

    /// <summary>
    /// <para>验证当魔术字节为正确的 "OPS\0" 时，IsValid 返回 true。</para>
    /// Verifies that IsValid returns true when magic bytes are the correct "OPS\0".
    /// </summary>
    [Fact]
    public void IsValid_CorrectMagic_ReturnsTrue()
    {
        var header = new OpsHeader { Magic = OpsConstants.OPS_MAGIC };

        Assert.True(header.IsValid);
    }

    /// <summary>
    /// <para>验证当魔术字节不正确时，IsValid 返回 false。</para>
    /// Verifies that IsValid returns false when magic bytes are incorrect.
    /// </summary>
    [Fact]
    public void IsValid_WrongMagic_ReturnsFalse()
    {
        var header = new OpsHeader { Magic = "BAD\0" };

        Assert.False(header.IsValid);
    }
}
