namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS加密密钥检测尝试的结果，指示是否找到匹配密钥及其详细信息。</para>
/// Represents the result of an OPS encryption key detection attempt,
/// indicating whether a matching key was found and its details.
/// </summary>
public sealed class OpsKeyDetectionResult
{
    /// <summary>
    /// <para>获取或初始化一个值，指示是否检测到了匹配的解密密钥。</para>
    /// Gets or initializes a value indicating whether a matching decryption key was detected.
    /// </summary>
    public bool Found { get; init; }

    /// <summary>
    /// <para>获取或初始化匹配密钥在密钥表中的从零开始的索引，如果未找到则为-1。</para>
    /// Gets or initializes the zero-based index of the matched key in the key table,
    /// or -1 if no key was found.
    /// </summary>
    public int KeyIndex { get; init; } = -1;

    /// <summary>
    /// <para>获取或初始化匹配密钥的描述名称，如果未找到则为空字符串。</para>
    /// Gets or initializes the descriptive name of the matched key,
    /// or an empty string if no key was found.
    /// </summary>
    public string KeyName { get; init; } = string.Empty;

    /// <summary>
    /// <para>获取或初始化匹配的加密密钥字节，如果未找到则为null。</para>
    /// Gets or initializes the matched encryption key bytes,
    /// or null if no key was found.
    /// </summary>
    public byte[]? Key { get; init; }
}
