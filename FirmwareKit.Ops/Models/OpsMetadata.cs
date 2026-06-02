namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>提供OPS固件文件的元信息，组合解析后的头部、条目列表、文件路径和加密元数据。</para>
/// Provides metadata of an OPS firmware file, combining
/// the parsed header, entry list, file path, and encryption metadata.
/// </summary>
public sealed class OpsMetadata
{
    /// <summary>
    /// <para>获取格式名称（"OPS"）。</para>
    /// Gets the format name ("OPS").
    /// </summary>
    public string FormatName { get; init; } = "OPS";

    /// <summary>
    /// <para>获取包含文件元数据的已解析OPS头部。</para>
    /// Gets the parsed OPS header containing file metadata.
    /// </summary>
    public OpsHeader Header { get; init; } = new();

    /// <summary>
    /// <para>获取OPS文件中包含的条目列表。</para>
    /// Gets the list of entries contained within the OPS file.
    /// </summary>
    public IReadOnlyList<OpsEntry> Entries { get; init; } = Array.Empty<OpsEntry>();

    /// <summary>
    /// <para>获取OPS固件文件的文件路径。</para>
    /// Gets the file path of the OPS firmware file.
    /// </summary>
    public string FilePath { get; init; } = string.Empty;

    /// <summary>
    /// <para>获取OPS文件使用的加密模式。</para>
    /// Gets the encryption mode used by the OPS file.
    /// </summary>
    public OpsEncryptionMode EncryptionMode { get; init; }

    /// <summary>
    /// <para>获取OPS文件的总字节大小。</para>
    /// Gets the total size of the OPS file in bytes.
    /// </summary>
    public long FileSize { get; init; }

    /// <summary>
    /// <para>获取条目数量。</para>
    /// Gets the number of entries.
    /// </summary>
    public int EntryCount => Entries.Count;
}
