namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件包提取操作的结果，包含提取的条目数量和输出目录路径。</para>
/// Represents the result of an OPS firmware package extraction operation,
/// containing the number of extracted entries and the output directory path.
/// </summary>
public sealed class OpsExtractResult
{
    /// <summary>
    /// <para>获取或初始化成功提取的条目数量。</para>
    /// Gets or initializes the number of successfully extracted entries.
    /// </summary>
    public int ExtractedCount { get; init; }

    /// <summary>
    /// <para>获取或初始化提取输出的目录路径。</para>
    /// Gets or initializes the output directory path for extraction.
    /// </summary>
    public string OutputDirectory { get; init; } = string.Empty;

    /// <summary>
    /// <para>获取或初始化解密失败的条目数量。</para>
    /// Gets or initializes the number of entries that failed to decrypt.
    /// </summary>
    public int FailedDecryptionCount { get; init; }
}
