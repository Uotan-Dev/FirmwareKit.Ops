namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>提供OPS固件包提取操作的配置选项。</para>
/// Provides configuration options for OPS firmware package extraction operations.
/// </summary>
public sealed class OpsExtractOptions
{
    /// <summary>
    /// <para>获取或初始化一个值，指示解密失败时是否抛出异常。
    /// 如果为false，解密失败时保留加密数据并记录警告。默认为false。</para>
    /// Gets or initializes a value indicating whether to throw an exception on decryption failure.
    /// If false, encrypted data is kept and a warning is logged on decryption failure. Default is false.
    /// </summary>
    public bool ThrowOnDecryptionFailure { get; init; }

    /// <summary>
    /// <para>获取或初始化一个值，指示是否在提取前覆盖已存在的文件。默认为true。</para>
    /// Gets or initializes a value indicating whether to overwrite existing files before extraction. Default is true.
    /// </summary>
    public bool Overwrite { get; init; } = true;

    /// <summary>
    /// <para>获取默认的提取选项实例。</para>
    /// Gets the default extract options instance.
    /// </summary>
    public static OpsExtractOptions Default { get; } = new();
}
