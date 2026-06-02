using FirmwareKit.Ops.Models;
using System.Buffers.Binary;
using System.Text;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>OpsEntry 类的单元测试。</para>
/// Unit tests for the OpsEntry class.
/// </summary>
public class OpsEntryTests
{
    /// <summary>
    /// <para>验证从有效字节数据解析的 OpsEntry 返回正确的字段值。</para>
    /// Verifies that OpsEntry parsed from valid byte data returns correct field values.
    /// </summary>
    [Fact]
    public void FromBytes_ValidData_ReturnsCorrectEntry()
    {
        var data = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0, 4), 42);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4, 4), 0x100);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(8, 4), 512);
        var nameBytes = Encoding.ASCII.GetBytes("test_entry");
        nameBytes.AsSpan().CopyTo(data.AsSpan(12, nameBytes.Length));

        var entry = OpsEntry.FromBytes(data);

        Assert.Equal(42u, entry.Id);
        Assert.Equal(0x100u, entry.Offset);
        Assert.Equal(512u, entry.Size);
        Assert.Equal("test_entry", entry.Name);
    }

    /// <summary>
    /// <para>验证当传入不足 32 字节的数据时，FromBytes 抛出 ArgumentException。</para>
    /// Verifies that FromBytes throws ArgumentException when data is less than 32 bytes.
    /// </summary>
    [Fact]
    public void FromBytes_InsufficientData_ThrowsArgumentException()
    {
        var data = new byte[31];

        Assert.Throws<ArgumentException>(() => OpsEntry.FromBytes(data));
    }

    /// <summary>
    /// <para>验证将 OpsEntry 写入字节再读回后，所有字段值保持一致。</para>
    /// Verifies that writing an OpsEntry to bytes and reading it back produces equal field values.
    /// </summary>
    [Fact]
    public void WriteTo_ValidEntry_RoundTrip()
    {
        var original = new OpsEntry
        {
            Id = 7,
            Offset = 0x200,
            Size = 256,
            Name = "boot"
        };

        var buffer = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        original.WriteTo(buffer);

        var parsed = OpsEntry.FromBytes(buffer);

        Assert.Equal(original.Id, parsed.Id);
        Assert.Equal(original.Offset, parsed.Offset);
        Assert.Equal(original.Size, parsed.Size);
        Assert.Equal(original.Name, parsed.Name);
    }

    /// <summary>
    /// <para>验证名称字段中的空字符终止符被正确截断。</para>
    /// Verifies that null-terminated names in the name field are correctly truncated.
    /// </summary>
    [Fact]
    public void FromBytes_NullTerminatedName_TruncatesCorrectly()
    {
        var data = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0, 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4, 4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(8, 4), 0);

        var nameBytes = Encoding.ASCII.GetBytes("hello");
        nameBytes.AsSpan().CopyTo(data.AsSpan(12, nameBytes.Length));
        data[12 + nameBytes.Length] = 0;
        for (int i = 12 + nameBytes.Length + 1; i < 12 + OpsConstants.ENTRY_NAME_SIZE; i++)
            data[i] = 0xFF;

        var entry = OpsEntry.FromBytes(data);

        Assert.Equal("hello", entry.Name);
    }
}
