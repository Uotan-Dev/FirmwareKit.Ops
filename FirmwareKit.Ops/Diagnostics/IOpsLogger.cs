using FirmwareKit.Ops.Models;

namespace FirmwareKit.Ops.Diagnostics;

/// <summary>
/// <para>OPS 库中日志操作的接口。</para>
/// Interface for logging operations in the OPS library.
/// </summary>
public interface IOpsLogger
{
    /// <summary>
    /// <para>记录追踪消息。</para>
    /// Log a trace message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    void Trace(string message);

    /// <summary>
    /// <para>记录调试消息。</para>
    /// Log a debug message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    void Debug(string message);

    /// <summary>
    /// <para>记录信息消息。</para>
    /// Log an information message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    void Information(string message);

    /// <summary>
    /// <para>记录警告消息。</para>
    /// Log a warning message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    void Warning(string message);

    /// <summary>
    /// <para>记录警告消息及关联的异常信息。</para>
    /// Log a warning message with an associated exception.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    /// <param name="exception">
    /// <para>与警告关联的异常。</para>
    /// The exception associated with the warning.
    /// </param>
    void Warning(string message, Exception exception);

    /// <summary>
    /// <para>记录错误消息。</para>
    /// Log an error message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    void Error(string message);

    /// <summary>
    /// <para>记录错误消息及关联的异常信息。</para>
    /// Log an error message with an associated exception.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    /// <param name="exception">
    /// <para>与错误关联的异常。</para>
    /// The exception associated with the error.
    /// </param>
    void Error(string message, Exception exception);
}
