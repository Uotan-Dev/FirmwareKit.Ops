namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示 OPS 固件包打包操作的进度。</para>
/// Represents the progress of an OPS firmware package packing operation.
/// </summary>
/// <param name="TotalFiles">
/// <para>要打包的文件总数。</para>
/// The total number of files to pack.
/// </param>
/// <param name="CompletedFiles">
/// <para>已成功打包的文件数量。</para>
/// The number of files that have been successfully packed.
/// </param>
/// <param name="CurrentFileName">
/// <para>当前正在打包的文件名称。</para>
/// The name of the file currently being packed.
/// </param>
/// <param name="Phase">
/// <para>当前打包操作的阶段。</para>
/// The current phase of the packing operation.
/// </param>
public sealed record OpsPackProgress(int TotalFiles, int CompletedFiles, string CurrentFileName = "", OpsPackPhase Phase = OpsPackPhase.Initializing);
