namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示OPS固件文件提取操作的进度，跟踪条目总数、已完成数量和当前正在处理的条目。</para>
/// Represents the progress of an OPS firmware file extraction operation,
/// tracking the total number of entries, completed count, and current entry being processed.
/// </summary>
/// <param name="TotalEntries">
/// <para>要提取的条目总数。</para>
/// The total number of entries to extract.
/// </param>
/// <param name="CompletedEntries">
/// <para>已成功提取的条目数量。</para>
/// The number of entries that have been successfully extracted.
/// </param>
/// <param name="CurrentEntryName">
/// <para>当前正在提取的条目名称。</para>
/// The name of the entry currently being extracted.
/// </param>
public sealed record OpsExtractProgress(int TotalEntries, int CompletedEntries, string CurrentEntryName = "");
