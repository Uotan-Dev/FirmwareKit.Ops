namespace FirmwareKit.Ops.Diagnostics;

/// <summary>
/// <para>空日志记录器实现，不执行任何操作。用作默认日志记录器以避免空引用。</para>
/// Null logger implementation that does nothing. Used as the default logger to avoid null references.
/// </summary>
public sealed class NullOpsLogger : IOpsLogger
{
    /// <summary>
    /// <para>NullOpsLogger 的单例实例。</para>
    /// Singleton instance of NullOpsLogger.
    /// </summary>
    public static NullOpsLogger Instance { get; } = new NullOpsLogger();

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    public void Trace(string message) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    public void Debug(string message) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    public void Information(string message) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    public void Warning(string message) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    /// <param name="exception">
    /// <para>要忽略的异常。</para>
    /// The exception to ignore.
    /// </param>
    public void Warning(string message, Exception exception) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    public void Error(string message) { }

    /// <summary>
    /// <para>不执行任何操作。</para>
    /// Does nothing.
    /// </summary>
    /// <param name="message">
    /// <para>要忽略的消息。</para>
    /// The message to ignore.
    /// </param>
    /// <param name="exception">
    /// <para>要忽略的异常。</para>
    /// The exception to ignore.
    /// </param>
    public void Error(string message, Exception exception) { }
}
