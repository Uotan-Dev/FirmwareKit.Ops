namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>指定 OPS 固件包打包操作的当前阶段。</para>
/// Specifies the current phase of an OPS firmware package packing operation.
/// </summary>
public enum OpsPackPhase
{
    /// <summary>
    /// <para>打包操作正在初始化。</para>
    /// The packing operation is initializing.
    /// </summary>
    Initializing = 0,

    /// <summary>
    /// <para>正在写入文件头部。</para>
    /// Writing the file header.
    /// </summary>
    WritingHeader = 1,

    /// <summary>
    /// <para>正在写入条目数据。</para>
    /// Writing entry data.
    /// </summary>
    WritingEntries = 2,

    /// <summary>
    /// <para>打包操作已完成。</para>
    /// The packing operation has completed.
    /// </summary>
    Completed = 3
}
