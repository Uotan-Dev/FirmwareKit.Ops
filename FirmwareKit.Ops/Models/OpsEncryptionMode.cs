namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>指定OPS固件数据使用的加密模式。</para>
/// Specifies the encryption mode used for OPS firmware data.
/// </summary>
public enum OpsEncryptionMode
{
    /// <summary>
    /// <para>无加密；数据以明文形式存储。</para>
    /// No encryption; data is stored in plain text.
    /// </summary>
    None = 0,

    /// <summary>
    /// <para>基于SBox的流密码加密（使用密钥派生的替换盒进行XOR运算）。</para>
    /// SBox-based stream cipher encryption (XOR with a key-derived substitution box).
    /// </summary>
    SBox = 1,

    /// <summary>
    /// <para>AES-ECB（电子密码本）分组密码加密。</para>
    /// AES-ECB (Electronic Codebook) block cipher encryption.
    /// </summary>
    AesEcb = 2
}
