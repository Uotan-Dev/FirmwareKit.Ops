namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>提供创建或打包OPS固件文件的配置选项，包括版本、块大小、加密模式和密钥设置。</para>
/// Provides configuration options for creating or packing an OPS firmware file,
/// including version, chunk size, encryption mode, and key settings.
/// </summary>
public sealed class OpsPackOptions
{
    /// <summary>
    /// <para>获取或初始化OPS格式版本号。默认值为1。</para>
    /// Gets or initializes the OPS format version number. Default is 1.
    /// </summary>
    public uint Version { get; init; } = 1;

    /// <summary>
    /// <para>获取或初始化用于数据对齐的块大小（字节）。默认值为0x200（512字节）。</para>
    /// Gets or initializes the chunk size in bytes used for data alignment. Default is 0x200 (512 bytes).
    /// </summary>
    public uint ChunkSize { get; init; } = 0x200;

    /// <summary>
    /// <para>获取或初始化打包OPS文件时应用的加密模式。默认值为None。</para>
    /// Gets or initializes the encryption mode to apply when packing the OPS file. Default is None.
    /// </summary>
    public OpsEncryptionMode EncryptionMode { get; init; } = OpsEncryptionMode.None;

    /// <summary>
    /// <para>获取或初始化要使用的密钥表中加密密钥的索引。默认值为0。</para>
    /// Gets or initializes the index of the encryption key to use from the key table. Default is 0.
    /// </summary>
    public int KeyIndex { get; init; }

    /// <summary>
    /// <para>获取或初始化要使用的自定义加密密钥，替代密钥表中的密钥。
    /// 为null时，将使用密钥表中KeyIndex对应的密钥。</para>
    /// Gets or initializes a custom encryption key to use instead of a key from the key table.
    /// When null, the key at KeyIndex in the key table will be used.
    /// </summary>
    public byte[]? CustomKey { get; init; }
}
