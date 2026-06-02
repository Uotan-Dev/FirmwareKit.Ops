namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件包验证操作的进度。</para>
/// Represents the progress of an OPS firmware package verification operation.
/// </summary>
/// <param name="TotalEntries">
/// <para>要验证的条目总数。</para>
/// The total number of entries to verify.
/// </param>
/// <param name="CompletedEntries">
/// <para>已完成验证的条目数量。</para>
/// The number of entries that have been verified.
/// </param>
/// <param name="CurrentEntryName">
/// <para>当前正在验证的条目名称。</para>
/// The name of the entry currently being verified.
/// </param>
public sealed record OpsVerifyProgress(int TotalEntries, int CompletedEntries, string CurrentEntryName = "");
