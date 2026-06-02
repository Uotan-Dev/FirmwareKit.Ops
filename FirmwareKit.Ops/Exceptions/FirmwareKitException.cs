namespace FirmwareKit;

/// <summary>
/// <para>FirmwareKit 相关异常的基类。各子项目独立定义此基类，格式子异常继承自本项目内的 FirmwareKitException。</para>
/// Base class for FirmwareKit-related exceptions. Each subproject independently defines this base class,
/// and format-specific exceptions inherit from the FirmwareKitException within the same project.
/// </summary>
[Serializable]
public class FirmwareKitException : Exception
{
    /// <summary>
    /// <para>使用指定的错误消息初始化 <see cref="FirmwareKitException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="FirmwareKitException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">
    /// <para>描述错误的错误消息。</para>
    /// The error message that describes the error.
    /// </param>
    public FirmwareKitException(string message) : base(message) { }

    /// <summary>
    /// <para>使用指定的错误消息和内部异常初始化 <see cref="FirmwareKitException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="FirmwareKitException"/> class with a specified error message and inner exception.
    /// </summary>
    /// <param name="message">
    /// <para>描述错误的错误消息。</para>
    /// The error message that describes the error.
    /// </param>
    /// <param name="innerException">
    /// <para>导致当前异常的异常。</para>
    /// The exception that is the cause of the current exception.
    /// </param>
    public FirmwareKitException(string message, Exception innerException) : base(message, innerException) { }

#if NETFRAMEWORK || NETSTANDARD2_0
    /// <summary>
    /// <para>使用序列化数据初始化 <see cref="FirmwareKitException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="FirmwareKitException"/> class with serialized data.
    /// </summary>
    /// <param name="info">
    /// <para>包含序列化对象数据的对象。</para>
    /// The object that holds the serialized object data.
    /// </param>
    /// <param name="context">
    /// <para>有关源或目标的上下文信息。</para>
    /// The contextual information about the source or destination.
    /// </param>
    protected FirmwareKitException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
#endif
}
