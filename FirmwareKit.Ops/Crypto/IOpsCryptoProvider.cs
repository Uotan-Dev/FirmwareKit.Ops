using FirmwareKit.Ops.Models;

namespace FirmwareKit.Ops.Crypto;

/// <summary>
/// <para>提供OPS固件加密和解密操作的抽象，支持包括SBox流密码和AES-ECB在内的多种加密模式。
/// 遵循设计规范的 keyId 参数模式，同时提供 OPS 特有的 mode/key/variant 重载以支持精细控制。</para>
/// Provides an abstraction for OPS firmware encryption and decryption operations,
/// supporting multiple encryption modes including SBox stream cipher and AES-ECB.
/// Follows the design specification's keyId parameter pattern, while providing
/// OPS-specific mode/key/variant overloads for fine-grained control.
/// </summary>
public interface IOpsCryptoProvider
{
    /// <summary>
    /// <para>使用指定的密钥标识符解密数据。keyId 为 null 时由实现自动推断密钥。</para>
    /// Decrypts data using the specified key identifier. When keyId is null, the implementation auto-detects the key.
    /// </summary>
    /// <param name="data">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="keyId">
    /// <para>密钥标识符（如 "MainKey"、"MBox5"）；为 null 时自动推断密钥。</para>
    /// The key identifier (e.g., "MainKey", "MBox5"); when null, the key is auto-detected.
    /// </param>
    /// <returns>
    /// <para>解密后的数据字节数组。</para>
    /// The decrypted data as a byte array.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="data"/> 为 null。</para>
    /// <paramref name="data"/> is null.
    /// </exception>
    byte[] Decrypt(byte[] data, string? keyId = null);

    /// <summary>
    /// <para>使用指定的密钥标识符加密数据。</para>
    /// Encrypts data using the specified key identifier.
    /// </summary>
    /// <param name="data">
    /// <para>要加密的明文数据。</para>
    /// The plain data to encrypt.
    /// </param>
    /// <param name="keyId">
    /// <para>密钥标识符；为 null 时使用默认密钥。</para>
    /// The key identifier; when null, the default key is used.
    /// </param>
    /// <returns>
    /// <para>加密后的数据字节数组。</para>
    /// The encrypted data as a byte array.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="data"/> 为 null。</para>
    /// <paramref name="data"/> is null.
    /// </exception>
    byte[] Encrypt(byte[] data, string? keyId = null);

    /// <summary>
    /// <para>从流中读取加密数据并使用指定的密钥标识符进行解密，将结果写入输出流。</para>
    /// Reads encrypted data from a stream, decrypts it using the specified key identifier,
    /// and writes the result to the output stream.
    /// </summary>
    /// <param name="input">
    /// <para>包含加密数据的输入流。</para>
    /// The input stream containing encrypted data.
    /// </param>
    /// <param name="output">
    /// <para>要写入解密数据的输出流。</para>
    /// The output stream to write decrypted data to.
    /// </param>
    /// <param name="keyId">
    /// <para>密钥标识符；为 null 时自动推断密钥。</para>
    /// The key identifier; when null, the key is auto-detected.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="input"/> 或 <paramref name="output"/> 为 null。</para>
    /// <paramref name="input"/> or <paramref name="output"/> is null.
    /// </exception>
    void Decrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// <para>从输入流读取数据并使用指定的密钥标识符加密，将结果写入输出流。</para>
    /// Reads data from the input stream, encrypts it using the specified key identifier,
    /// and writes the result to the output stream.
    /// </summary>
    /// <param name="input">
    /// <para>包含明文数据的输入流。</para>
    /// The input stream containing plain data.
    /// </param>
    /// <param name="output">
    /// <para>要写入加密数据的输出流。</para>
    /// The output stream to write encrypted data to.
    /// </param>
    /// <param name="keyId">
    /// <para>密钥标识符；为 null 时使用默认密钥。</para>
    /// The key identifier; when null, the default key is used.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="input"/> 或 <paramref name="output"/> 为 null。</para>
    /// <paramref name="input"/> or <paramref name="output"/> is null.
    /// </exception>
    void Encrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// <para>自动推断密钥并解密数据，无需调用方提供密钥标识符。
    /// 实现方自行决定密钥推断策略（内置密钥表、暴力枚举、格式特征推断等）。</para>
    /// Auto-detects the key and decrypts data without requiring a key identifier from the caller.
    /// The implementation decides the key detection strategy (built-in key table, brute-force enumeration, format signature inference, etc.).
    /// </summary>
    /// <param name="data">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <returns>
    /// <para>解密后的数据字节数组。</para>
    /// The decrypted data as a byte array.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="data"/> 为 null。</para>
    /// <paramref name="data"/> is null.
    /// </exception>
    byte[] AutoDecrypt(byte[] data);

    /// <summary>
    /// <para>自动推断密钥并从流中解密数据，将结果写入输出流。</para>
    /// Auto-detects the key and decrypts data from a stream, writing the result to the output stream.
    /// </summary>
    /// <param name="input">
    /// <para>包含加密数据的输入流。</para>
    /// The input stream containing encrypted data.
    /// </param>
    /// <param name="output">
    /// <para>要写入解密数据的输出流。</para>
    /// The output stream to write decrypted data to.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="input"/> 或 <paramref name="output"/> 为 null。</para>
    /// <paramref name="input"/> or <paramref name="output"/> is null.
    /// </exception>
    void AutoDecrypt(Stream input, Stream output, CancellationToken cancellationToken = default);

    /// <summary>
    /// <para>确定此提供者是否支持指定的密钥标识符。</para>
    /// Determines whether this provider supports the specified key identifier.
    /// </summary>
    /// <param name="keyId">
    /// <para>要检查的密钥标识符。</para>
    /// The key identifier to check.
    /// </param>
    /// <returns>
    /// <para>如果支持指定的密钥标识符，则为 <c>true</c>；否则为 <c>false</c>。</para>
    /// <c>true</c> if the specified key identifier is supported; otherwise, <c>false</c>.
    /// </returns>
    bool IsSupported(string keyId);

    /// <summary>
    /// <para>使用指定的加密模式、可选密钥和变体解密数据。此重载为 OPS 格式特有，
    /// 提供比 keyId 更精细的加密控制。</para>
    /// Decrypts data using the specified encryption mode, optional key, and variant.
    /// This overload is OPS-format-specific, providing finer-grained encryption control than keyId.
    /// </summary>
    /// <param name="encryptedData">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="mode">
    /// <para>用于解密数据的加密模式。</para>
    /// The encryption mode used to decrypt the data.
    /// </param>
    /// <param name="key">
    /// <para>可选的解密密钥；如果为 null，则在适用时使用默认密钥。</para>
    /// The optional decryption key; if null, a default key is used where applicable.
    /// </param>
    /// <param name="variant">
    /// <para>用于密钥派生的密钥变体索引（默认为0）。</para>
    /// The key variant index for key derivation (default is 0).
    /// </param>
    /// <returns>
    /// <para>解密后的数据字节数组。</para>
    /// The decrypted data as a byte array.
    /// </returns>
    byte[] Decrypt(byte[] encryptedData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0);

    /// <summary>
    /// <para>使用指定的加密模式、可选密钥和变体加密数据。此重载为 OPS 格式特有。</para>
    /// Encrypts data using the specified encryption mode, optional key, and variant.
    /// This overload is OPS-format-specific.
    /// </summary>
    /// <param name="plainData">
    /// <para>要加密的明文数据。</para>
    /// The plain data to encrypt.
    /// </param>
    /// <param name="mode">
    /// <para>用于加密数据的加密模式。</para>
    /// The encryption mode used to encrypt the data.
    /// </param>
    /// <param name="key">
    /// <para>可选的加密密钥；如果为 null，则在适用时使用默认密钥。</para>
    /// The optional encryption key; if null, a default key is used where applicable.
    /// </param>
    /// <param name="variant">
    /// <para>用于密钥派生的密钥变体索引（默认为0）。</para>
    /// The key variant index for key derivation (default is 0).
    /// </param>
    /// <returns>
    /// <para>加密后的数据字节数组。</para>
    /// The encrypted data as a byte array.
    /// </returns>
    byte[] Encrypt(byte[] plainData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0);

    /// <summary>
    /// <para>自动检测并解密加密数据，尝试使用已知密钥表中的所有密钥进行解密。
    /// 此方法为 OPS 格式特有，返回详细的匹配信息。</para>
    /// Automatically detects and decrypts encrypted data by trying all known keys from the key table.
    /// This method is OPS-format-specific and returns detailed match information.
    /// </summary>
    /// <param name="encryptedData">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="mode">
    /// <para>加密模式。</para>
    /// The encryption mode.
    /// </param>
    /// <param name="decryptedData">
    /// <para>当此方法返回时，如果找到有效密钥，则包含解密后的数据；否则为空数组。</para>
    /// When this method returns, contains the decrypted data if a valid key was found; otherwise, an empty array.
    /// </param>
    /// <param name="matchedKeyIndex">
    /// <para>当此方法返回时，如果解密成功，则包含匹配密钥的从零开始的索引；否则为-1。</para>
    /// When this method returns, contains the zero-based index of the matched key if decryption succeeded; otherwise, -1.
    /// </param>
    /// <returns>
    /// <para>如果找到有效密钥且解密成功，则为 <c>true</c>；否则为 <c>false</c>。</para>
    /// <c>true</c> if a valid key was found and decryption succeeded; otherwise, <c>false</c>.
    /// </returns>
    bool AutoDecrypt(byte[] encryptedData, OpsEncryptionMode mode, out byte[] decryptedData, out int matchedKeyIndex);

    /// <summary>
    /// <para>尝试通过使用密钥提供程序中的所有已知密钥来解密指定的加密数据。</para>
    /// Attempts to decrypt the specified encrypted data by trying all known keys from the key provider.
    /// </summary>
    /// <param name="encryptedData">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="decryptedData">
    /// <para>当此方法返回时，如果找到有效密钥，则包含解密后的数据；否则为空数组。</para>
    /// When this method returns, contains the decrypted data if a valid key was found; otherwise, an empty array.
    /// </param>
    /// <param name="matchedKeyIndex">
    /// <para>当此方法返回时，如果解密成功，则包含匹配密钥的从零开始的索引；否则为-1。</para>
    /// When this method returns, contains the zero-based index of the matched key if decryption succeeded; otherwise, -1.
    /// </param>
    /// <returns>
    /// <para>如果找到有效密钥且解密成功，则为 <c>true</c>；否则为 <c>false</c>。</para>
    /// <c>true</c> if a valid key was found and decryption succeeded; otherwise, <c>false</c>.
    /// </returns>
    bool TryDecryptWithKnownKeys(byte[] encryptedData, out byte[] decryptedData, out int matchedKeyIndex);
}
