namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件包验证操作的结果，包含整体验证状态和逐条目验证详情。</para>
/// Represents the result of an OPS firmware package verification operation,
/// containing the overall validation status and per-entry verification details.
/// </summary>
public sealed class OpsVerifyResult
{
    /// <summary>
    /// <para>获取或初始化一个值，指示整个固件包是否通过验证。</para>
    /// Gets or initializes a value indicating whether the entire firmware package passed verification.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// <para>获取或初始化逐条目验证结果的只读列表。</para>
    /// Gets or initializes the read-only list of per-entry verification results.
    /// </summary>
    public IReadOnlyList<OpsVerifyEntry> Entries { get; init; } = Array.Empty<OpsVerifyEntry>();
}
