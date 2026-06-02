namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>提供OPS固件文件格式的常量，包括头部大小、加密参数和库中使用的结构偏移量。</para>
/// Provides constants for the OPS firmware file format, including header sizes,
/// encryption parameters, and structural offsets used throughout the library.
/// </summary>
public static class OpsConstants
{
    /// <summary>
    /// <para>标识OPS固件文件的魔术字节（"OPS\0"）。</para>
    /// Magic bytes identifying an OPS firmware file ("OPS\0").
    /// </summary>
    public const string OPS_MAGIC = "OPS\0";

    /// <summary>
    /// <para>OPS头部的字节大小。</para>
    /// Size of the OPS header in bytes.
    /// </summary>
    public const int HEADER_SIZE = 52;

    /// <summary>
    /// <para>OPS条目头部的字节大小。</para>
    /// Size of an OPS entry header in bytes.
    /// </summary>
    public const int ENTRY_HEADER_SIZE = 32;

    /// <summary>
    /// <para>用于加密和解密的AES块大小（字节）。</para>
    /// AES block size in bytes used for encryption and decryption.
    /// </summary>
    public const int AES_BLOCK_SIZE = 16;

    /// <summary>
    /// <para>OPS固件的默认扇区大小（字节）。</para>
    /// Default sector size in bytes for OPS firmware.
    /// </summary>
    public const int SECTOR_SIZE = 0x200;

    /// <summary>
    /// <para>包含元数据的OPS页脚大小（字节）。</para>
    /// Size of the OPS footer containing metadata in bytes.
    /// </summary>
    public const int FOOTER_SIZE = 0x200;

    /// <summary>
    /// <para>条目名称字段的最大字节大小（以空字符结尾的ASCII）。</para>
    /// Maximum size in bytes for an entry name field (null-terminated ASCII).
    /// </summary>
    public const int ENTRY_NAME_SIZE = 20;

    /// <summary>
    /// <para>头部校验和字段的字节大小。</para>
    /// Size of the header checksum field in bytes.
    /// </summary>
    public const int HEADER_CHECKSUM_SIZE = 16;

    /// <summary>
    /// <para>头部保留字段的字节大小。</para>
    /// Size of the header reserved field in bytes.
    /// </summary>
    public const int HEADER_RESERVED_SIZE = 4;
}
