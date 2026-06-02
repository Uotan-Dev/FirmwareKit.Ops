namespace FirmwareKit.Ops.Diagnostics;

/// <summary>
/// <para>OPS 操作的日志级别枚举，用于控制日志输出的详细程度。</para>
/// Log level enum for OPS operations, used to control the verbosity of log output.
/// </summary>
/// <remarks>
/// <para>日志级别按严重程度递增排列，数值越小表示越详细的日志输出。</para>
/// Log levels are ordered by increasing severity; lower values indicate more verbose log output.
/// <para>设置最低日志级别后，仅输出该级别及更高级别的日志消息。</para>
/// After setting a minimum log level, only log messages at that level and above will be output.
/// </remarks>
/// <example>
/// <para>以下示例展示如何使用 <see cref="OpsLogLevel"/> 枚举设置最低日志级别：</para>
/// The following example shows how to use the <see cref="OpsLogLevel"/> enum to set the minimum log level:
/// <code>
/// var logger = new ConsoleOpsLogger();
/// logger.MinLogLevel = OpsLogLevel.Warning;
/// </code>
/// </example>
public enum OpsLogLevel
{
    /// <summary>
    /// <para>追踪级别，用于输出最详细的诊断信息，通常仅在开发调试时启用。</para>
    /// Trace level, used for the most detailed diagnostic information, typically enabled only during development and debugging.
    /// </summary>
    Trace = 0,

    /// <summary>
    /// <para>调试级别，用于输出开发调试所需的诊断信息。</para>
    /// Debug level, used for diagnostic information needed during development and debugging.
    /// </summary>
    Debug = 1,

    /// <summary>
    /// <para>信息级别，用于输出常规运行信息，为默认的最低日志级别。</para>
    /// Information level, used for general operational messages; this is the default minimum log level.
    /// </summary>
    Information = 2,

    /// <summary>
    /// <para>警告级别，用于输出可能影响系统正常运行的潜在问题。</para>
    /// Warning level, used for potential issues that may affect normal system operation.
    /// </summary>
    Warning = 3,

    /// <summary>
    /// <para>错误级别，用于输出导致操作失败或功能异常的严重问题。</para>
    /// Error level, used for critical issues that cause operation failures or functional abnormalities.
    /// </summary>
    Error = 4
}
