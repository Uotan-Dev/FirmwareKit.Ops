namespace FirmwareKit.Ops.Exceptions;

/// <summary>
/// <para>当 OPS 文件格式验证失败时抛出的异常。</para>
/// Exception thrown when OPS file format validation fails.
/// </summary>
[Serializable]
public sealed class InvalidOpsFormatException : OpsException
{
    /// <summary>
    /// <para>获取格式无效的文件路径。</para>
    /// Gets the file path of the file with invalid format.
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    /// <para>使用指定的错误消息初始化 <see cref="InvalidOpsFormatException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="InvalidOpsFormatException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">
    /// <para>描述格式错误的错误消息。</para>
    /// The error message that describes the format error.
    /// </param>
    public InvalidOpsFormatException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// <para>使用指定的错误消息和内部异常初始化 <see cref="InvalidOpsFormatException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="InvalidOpsFormatException"/> class with a specified error message and inner exception.
    /// </summary>
    /// <param name="message">
    /// <para>描述格式错误的错误消息。</para>
    /// The error message that describes the format error.
    /// </param>
    /// <param name="innerException">
    /// <para>导致当前异常的异常。</para>
    /// The exception that is the cause of the current exception.
    /// </param>
    public InvalidOpsFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// <para>使用指定的错误消息和文件路径初始化 <see cref="InvalidOpsFormatException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="InvalidOpsFormatException"/> class with a specified error message and file path.
    /// </summary>
    /// <param name="message">
    /// <para>描述格式错误的错误消息。</para>
    /// The error message that describes the format error.
    /// </param>
    /// <param name="filePath">
    /// <para>格式无效的文件路径。</para>
    /// The file path of the file with invalid format.
    /// </param>
    public InvalidOpsFormatException(string message, string? filePath)
        : base(message)
    {
        FilePath = filePath;
    }

#if NETFRAMEWORK || NETSTANDARD2_0
    /// <summary>
    /// <para>使用序列化数据初始化 <see cref="InvalidOpsFormatException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="InvalidOpsFormatException"/> class with serialized data.
    /// </summary>
    private InvalidOpsFormatException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context)
    {
        FilePath = info.GetString(nameof(FilePath));
    }
#endif
}
