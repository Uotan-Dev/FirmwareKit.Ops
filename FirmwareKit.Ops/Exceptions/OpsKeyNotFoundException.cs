namespace FirmwareKit.Ops.Exceptions;

/// <summary>
/// <para>当找不到所需的 OPS 解密密钥时抛出的异常。</para>
/// Exception thrown when a required OPS decryption key cannot be found.
/// </summary>
[Serializable]
public sealed class OpsKeyNotFoundException : OpsException
{
    /// <summary>
    /// <para>使用指定的错误消息初始化 <see cref="OpsKeyNotFoundException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsKeyNotFoundException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">
    /// <para>描述密钥未找到错误的错误消息。</para>
    /// The error message that describes the key-not-found error.
    /// </param>
    public OpsKeyNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// <para>使用指定的错误消息和内部异常初始化 <see cref="OpsKeyNotFoundException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsKeyNotFoundException"/> class with a specified error message and inner exception.
    /// </summary>
    /// <param name="message">
    /// <para>描述密钥未找到错误的错误消息。</para>
    /// The error message that describes the key-not-found error.
    /// </param>
    /// <param name="innerException">
    /// <para>导致当前异常的异常。</para>
    /// The exception that is the cause of the current exception.
    /// </param>
    public OpsKeyNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

#if NETFRAMEWORK || NETSTANDARD2_0
    /// <summary>
    /// <para>使用序列化数据初始化 <see cref="OpsKeyNotFoundException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsKeyNotFoundException"/> class with serialized data.
    /// </summary>
    private OpsKeyNotFoundException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context)
    {
    }
#endif
}
