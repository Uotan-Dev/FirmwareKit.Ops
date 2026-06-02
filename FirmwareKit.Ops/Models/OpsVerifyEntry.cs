namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件包中单个条目的验证结果。</para>
/// Represents the verification result of a single entry in an OPS firmware package.
/// </summary>
public sealed class OpsVerifyEntry
{
    /// <summary>
    /// <para>获取或初始化条目名称。</para>
    /// Gets or initializes the entry name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// <para>获取或初始化一个值，指示该条目是否通过验证。</para>
    /// Gets or initializes a value indicating whether the entry passed verification.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// <para>获取或初始化验证失败时的错误消息，验证通过时为null。</para>
    /// Gets or initializes the error message when verification fails, or null when verification passes.
    /// </summary>
    public string? ErrorMessage { get; init; }
}
