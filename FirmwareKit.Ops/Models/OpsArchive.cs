namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示完整解析OPS固件文件的结果，包含头部、所有条目和已提取的文件数据。</para>
/// Represents the result of fully parsing an OPS firmware file, containing
/// the header, all entries, and any extracted file data.
/// </summary>
public sealed class OpsArchive
{
    private readonly Dictionary<string, byte[]> _extractedFiles = new();

    /// <summary>
    /// <para>获取或设置包含文件元数据的已解析OPS头部。</para>
    /// Gets or sets the parsed OPS header containing file metadata.
    /// </summary>
    public OpsHeader Header { get; init; } = new();

    /// <summary>
    /// <para>获取或设置OPS文件中包含的条目列表。</para>
    /// Gets or sets the list of entries contained within the OPS file.
    /// </summary>
    public IReadOnlyList<OpsEntry> Entries { get; init; } = Array.Empty<OpsEntry>();

    /// <summary>
    /// <para>获取已提取文件的只读字典，以条目名称为键，字节数组包含原始文件数据。</para>
    /// Gets a read-only dictionary of extracted files, keyed by entry name,
    /// with byte arrays containing the raw file data.
    /// </summary>
    public IReadOnlyDictionary<string, byte[]> ExtractedFiles => _extractedFiles;

    /// <summary>
    /// <para>将提取的文件数据添加到内部字典中。</para>
    /// Adds extracted file data to the internal dictionary.
    /// </summary>
    /// <param name="name">
    /// <para>条目名称，作为字典的键。</para>
    /// The entry name used as the dictionary key.
    /// </param>
    /// <param name="data">
    /// <para>包含文件原始数据的字节数组。</para>
    /// The byte array containing the raw file data.
    /// </param>
    internal void AddExtractedFile(string name, byte[] data) => _extractedFiles[name] = data;
}
