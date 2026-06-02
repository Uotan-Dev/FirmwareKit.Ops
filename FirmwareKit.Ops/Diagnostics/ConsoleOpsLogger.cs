namespace FirmwareKit.Ops.Diagnostics;

/// <summary>
/// <para>将日志消息输出到控制台的日志记录器实现。</para>
/// Console-based logger implementation that outputs log messages to the console.
/// </summary>
public sealed class ConsoleOpsLogger : IOpsLogger
{
    private volatile int _minLogLevel;

    /// <summary>
    /// <para>初始化 <see cref="ConsoleOpsLogger"/> 类的新实例，默认最低日志级别为 Information。</para>
    /// Initializes a new instance of the <see cref="ConsoleOpsLogger"/> class with a default minimum log level of Information.
    /// </summary>
    public ConsoleOpsLogger()
    {
        _minLogLevel = (int)OpsLogLevel.Information;
    }

    /// <summary>
    /// <para>获取或设置要输出的最低日志级别。</para>
    /// Gets or sets the minimum log level to output.
    /// </summary>
    public OpsLogLevel MinLogLevel
    {
        get => (OpsLogLevel)_minLogLevel;
        set => _minLogLevel = (int)value;
    }

    /// <summary>
    /// <para>记录追踪消息。</para>
    /// Logs a trace message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    public void Trace(string message)
    {
        if ((int)OpsLogLevel.Trace >= _minLogLevel)
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Trace       ] {message}");
    }

    /// <summary>
    /// <para>记录调试消息。</para>
    /// Logs a debug message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    public void Debug(string message)
    {
        if ((int)OpsLogLevel.Debug >= _minLogLevel)
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Debug       ] {message}");
    }

    /// <summary>
    /// <para>记录信息消息。</para>
    /// Logs an information message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    public void Information(string message)
    {
        if ((int)OpsLogLevel.Information >= _minLogLevel)
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Information ] {message}");
    }

    /// <summary>
    /// <para>记录警告消息。</para>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    public void Warning(string message)
    {
        if ((int)OpsLogLevel.Warning >= _minLogLevel)
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Warning     ] {message}");
    }

    /// <summary>
    /// <para>记录警告消息及关联的异常信息。</para>
    /// Logs a warning message with an associated exception.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    /// <param name="exception">
    /// <para>与警告关联的异常。</para>
    /// The exception associated with the warning.
    /// </param>
    public void Warning(string message, Exception exception)
    {
        if ((int)OpsLogLevel.Warning >= _minLogLevel)
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Warning     ] {message}{Environment.NewLine}{exception}");
    }

    /// <summary>
    /// <para>记录错误消息。</para>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    public void Error(string message)
    {
        if ((int)OpsLogLevel.Error >= _minLogLevel)
            Console.Error.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Error       ] {message}");
    }

    /// <summary>
    /// <para>记录错误消息及关联的异常信息。</para>
    /// Logs an error message with an associated exception.
    /// </summary>
    /// <param name="message">
    /// <para>要记录的消息。</para>
    /// The message to log.
    /// </param>
    /// <param name="exception">
    /// <para>与错误关联的异常。</para>
    /// The exception associated with the error.
    /// </param>
    public void Error(string message, Exception exception)
    {
        if ((int)OpsLogLevel.Error >= _minLogLevel)
            Console.Error.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [Error       ] {message}{Environment.NewLine}{exception}");
    }
}
