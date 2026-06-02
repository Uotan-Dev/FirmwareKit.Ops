namespace FirmwareKit.Ops.Exceptions;

/// <summary>
/// <para>当 OPS 固件解密失败时抛出的异常。</para>
/// Exception thrown when OPS firmware decryption fails.
/// </summary>
[Serializable]
public sealed class OpsDecryptionException : OpsException
{
    /// <summary>
    /// <para>获取解密时使用的密钥索引，如果未指定则为 -1。</para>
    /// Gets the key index used during decryption, or -1 if not specified.
    /// </summary>
    public int KeyIndex { get; }

    /// <summary>
    /// <para>使用指定的错误消息初始化 <see cref="OpsDecryptionException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsDecryptionException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">
    /// <para>描述解密错误的错误消息。</para>
    /// The error message that describes the decryption error.
    /// </param>
    public OpsDecryptionException(string message)
        : base(message)
    {
        KeyIndex = -1;
    }

    /// <summary>
    /// <para>使用指定的错误消息和内部异常初始化 <see cref="OpsDecryptionException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsDecryptionException"/> class with a specified error message and inner exception.
    /// </summary>
    /// <param name="message">
    /// <para>描述解密错误的错误消息。</para>
    /// The error message that describes the decryption error.
    /// </param>
    /// <param name="innerException">
    /// <para>导致当前异常的异常。</para>
    /// The exception that is the cause of the current exception.
    /// </param>
    public OpsDecryptionException(string message, Exception innerException)
        : base(message, innerException)
    {
        KeyIndex = -1;
    }

    /// <summary>
    /// <para>使用指定的错误消息和密钥索引初始化 <see cref="OpsDecryptionException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsDecryptionException"/> class with a specified error message and key index.
    /// </summary>
    /// <param name="message">
    /// <para>描述解密错误的错误消息。</para>
    /// The error message that describes the decryption error.
    /// </param>
    /// <param name="keyIndex">
    /// <para>解密时使用的密钥索引。</para>
    /// The key index used during decryption.
    /// </param>
    public OpsDecryptionException(string message, int keyIndex)
        : base(message)
    {
        KeyIndex = keyIndex;
    }

#if NETFRAMEWORK || NETSTANDARD2_0
    /// <summary>
    /// <para>使用序列化数据初始化 <see cref="OpsDecryptionException"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsDecryptionException"/> class with serialized data.
    /// </summary>
    private OpsDecryptionException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context)
    {
        KeyIndex = info.GetInt32(nameof(KeyIndex));
    }
#endif
}
