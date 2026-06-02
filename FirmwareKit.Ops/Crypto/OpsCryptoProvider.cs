using System.Security.Cryptography;
using FirmwareKit.Ops.Helpers;
using FirmwareKit.Ops.Models;
using FirmwareKit.Ops.Reader;
using FirmwareKit.Ops.Exceptions;

namespace FirmwareKit.Ops.Crypto;

/// <summary>
/// <para>提供OPS固件加密和解密操作，将SBox模式委托给<see cref="OpsSBoxCipher"/>，将AesEcb模式委托给AES-ECB实现。
/// 同时实现设计规范要求的 keyId 参数模式，将字符串密钥标识符映射到内置密钥表。</para>
/// Provides OPS firmware encryption and decryption operations, delegating to
/// <see cref="OpsSBoxCipher"/> for SBox mode or AES-ECB for AesEcb mode.
/// Also implements the design specification's keyId parameter pattern, mapping string key identifiers
/// to the built-in key table.
/// </summary>
public sealed class OpsCryptoProvider : IOpsCryptoProvider
{
    private static readonly Dictionary<string, (int Index, OpsEncryptionMode Mode)> KeyIdMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MainKey"] = (0, OpsEncryptionMode.AesEcb),
        ["MBox5"] = (1, OpsEncryptionMode.AesEcb),
        ["SBox0"] = (0, OpsEncryptionMode.SBox),
        ["SBox1"] = (1, OpsEncryptionMode.SBox),
        ["SBox2"] = (2, OpsEncryptionMode.SBox),
        ["SBox3"] = (3, OpsEncryptionMode.SBox),
        ["SBox4"] = (4, OpsEncryptionMode.SBox),
        ["SBox5"] = (5, OpsEncryptionMode.SBox),
    };

    /// <summary>
    /// <para>使用指定的密钥标识符解密数据。keyId 为 null 时由实现自动推断密钥。</para>
    /// Decrypts data using the specified key identifier. When keyId is null, the implementation auto-detects the key.
    /// </summary>
    /// <param name="data">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="keyId">
    /// <para>密钥标识符（如 "MainKey"、"MBox5"、"SBox0"）；为 null 时自动推断密钥。</para>
    /// The key identifier (e.g., "MainKey", "MBox5", "SBox0"); when null, the key is auto-detected.
    /// </param>
    /// <returns>
    /// <para>解密后的数据字节数组。</para>
    /// The decrypted data as a byte array.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="data"/> 为 null。</para>
    /// <paramref name="data"/> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <para><paramref name="keyId"/> 不是已知的密钥标识符。</para>
    /// <paramref name="keyId"/> is not a known key identifier.
    /// </exception>
    public byte[] Decrypt(byte[] data, string? keyId = null)
    {
        Guard.ThrowIfNull(data);

        if (keyId is null)
            return AutoDecrypt(data);

        if (!KeyIdMap.TryGetValue(keyId, out var mapping))
            throw new ArgumentException($"Unknown key identifier: {keyId}", nameof(keyId));

        var key = OpsKeyProvider.GetKey(mapping.Index);
        return Decrypt(data, mapping.Mode, key, mapping.Index);
    }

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
    /// <exception cref="ArgumentException">
    /// <para><paramref name="keyId"/> 不是已知的密钥标识符。</para>
    /// <paramref name="keyId"/> is not a known key identifier.
    /// </exception>
    public byte[] Encrypt(byte[] data, string? keyId = null)
    {
        Guard.ThrowIfNull(data);

        if (keyId is null)
            return Encrypt(data, OpsEncryptionMode.AesEcb, null, 0);

        if (!KeyIdMap.TryGetValue(keyId, out var mapping))
            throw new ArgumentException($"Unknown key identifier: {keyId}", nameof(keyId));

        var key = OpsKeyProvider.GetKey(mapping.Index);
        return Encrypt(data, mapping.Mode, key, mapping.Index);
    }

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
    public void Decrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(input);
        Guard.ThrowIfNull(output);

        if (keyId is null)
        {
            DecryptStreamAuto(input, output);
            return;
        }

        if (!KeyIdMap.TryGetValue(keyId, out var mapping))
            throw new ArgumentException($"Unknown key identifier: {keyId}", nameof(keyId));

        var key = OpsKeyProvider.GetKey(mapping.Index);
        DecryptStream(input, output, mapping.Mode, key, mapping.Index);
    }

    /// <summary>
    /// <para>从输入流读取数据并使用指定的密钥标识符加密，将结果写入输出流。
    /// 采用流式处理，避免一次性加载整个文件到内存。</para>
    /// Reads data from the input stream, encrypts it using the specified key identifier,
    /// and writes the result to the output stream using streaming to avoid loading the entire file into memory.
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
    public void Encrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(input);
        Guard.ThrowIfNull(output);

        if (keyId is null)
        {
            EncryptStream(input, output, OpsEncryptionMode.AesEcb, null, 0);
            return;
        }

        if (!KeyIdMap.TryGetValue(keyId, out var mapping))
            throw new ArgumentException($"Unknown key identifier: {keyId}", nameof(keyId));

        var key = OpsKeyProvider.GetKey(mapping.Index);
        EncryptStream(input, output, mapping.Mode, key, mapping.Index);
    }

    /// <summary>
    /// <para>自动推断密钥并解密数据，无需调用方提供密钥标识符。
    /// 依次尝试SBox密钥检测和AES-ECB已知密钥枚举。</para>
    /// Auto-detects the key and decrypts data without requiring a key identifier from the caller.
    /// Tries SBox key detection and AES-ECB known key enumeration in sequence.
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
    /// <exception cref="OpsDecryptionException">
    /// <para>无法自动推断密钥或解密失败。</para>
    /// Unable to auto-detect the key or decryption failed.
    /// </exception>
    public byte[] AutoDecrypt(byte[] data)
    {
        Guard.ThrowIfNull(data);

        var sboxResult = OpsKeyDetector.DetectSBoxKey(data);
        if (sboxResult.Found && sboxResult.Key != null)
            return Decrypt(data, OpsEncryptionMode.SBox, sboxResult.Key, sboxResult.KeyIndex);

        if (TryDecryptWithKnownKeys(data, out var aesDecrypted, out _))
            return aesDecrypted;

        throw new OpsDecryptionException("Unable to auto-detect the encryption key for the provided data.");
    }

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
    public void AutoDecrypt(Stream input, Stream output, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(input);
        Guard.ThrowIfNull(output);

        DecryptStreamAuto(input, output);
    }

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
    public bool IsSupported(string keyId)
    {
        return !string.IsNullOrEmpty(keyId) && KeyIdMap.ContainsKey(keyId);
    }

    /// <summary>
    /// <para>使用指定的加密模式、可选密钥和变体解密给定的加密数据。此重载为 OPS 格式特有。</para>
    /// Decrypts the specified encrypted data using the given encryption mode, optional key, and variant.
    /// This overload is OPS-format-specific.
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
    /// <para>可选的解密密钥；如果为null，则在适用时使用默认密钥。</para>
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
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="encryptedData"/> 为 null。</para>
    /// <paramref name="encryptedData"/> is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para><paramref name="mode"/> 不是有效的加密模式。</para>
    /// <paramref name="mode"/> is not a valid encryption mode.
    /// </exception>
    public byte[] Decrypt(byte[] encryptedData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
    {
        Guard.ThrowIfNull(encryptedData);

        return mode switch
        {
            OpsEncryptionMode.None => (byte[])encryptedData.Clone(),
            OpsEncryptionMode.SBox => OpsSBoxCipher.Decrypt(encryptedData, key, variant),
            OpsEncryptionMode.AesEcb => AesHelper.DecryptEcb(encryptedData, key!),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode,
                $"Unsupported encryption mode: {mode}")
        };
    }

    /// <summary>
    /// <para>使用指定的加密模式、可选密钥和变体加密给定的明文数据。此重载为 OPS 格式特有。</para>
    /// Encrypts the specified plain data using the given encryption mode, optional key, and variant.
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
    /// <para>可选的加密密钥；如果为null，则在适用时使用默认密钥。</para>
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
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="plainData"/> 为 null。</para>
    /// <paramref name="plainData"/> is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para><paramref name="mode"/> 不是有效的加密模式。</para>
    /// <paramref name="mode"/> is not a valid encryption mode.
    /// </exception>
    public byte[] Encrypt(byte[] plainData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
    {
        Guard.ThrowIfNull(plainData);

        return mode switch
        {
            OpsEncryptionMode.None => (byte[])plainData.Clone(),
            OpsEncryptionMode.SBox => OpsSBoxCipher.Encrypt(plainData, key, variant),
            OpsEncryptionMode.AesEcb => AesHelper.EncryptEcb(plainData, key!),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode,
                $"Unsupported encryption mode: {mode}")
        };
    }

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
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="encryptedData"/> 为 null。</para>
    /// <paramref name="encryptedData"/> is null.
    /// </exception>
    public bool AutoDecrypt(byte[] encryptedData, OpsEncryptionMode mode, out byte[] decryptedData, out int matchedKeyIndex)
    {
        Guard.ThrowIfNull(encryptedData);

        if (mode == OpsEncryptionMode.None)
        {
            decryptedData = (byte[])encryptedData.Clone();
            matchedKeyIndex = -1;
            return true;
        }

        if (mode == OpsEncryptionMode.AesEcb)
        {
            return TryDecryptWithKnownKeys(encryptedData, out decryptedData, out matchedKeyIndex);
        }

        if (mode == OpsEncryptionMode.SBox)
        {
            var result = OpsKeyDetector.DetectSBoxKey(encryptedData);
            if (result.Found && result.Key != null)
            {
                decryptedData = Decrypt(encryptedData, mode, result.Key, result.KeyIndex);
                matchedKeyIndex = result.KeyIndex;
                return true;
            }
        }

        decryptedData = Array.Empty<byte>();
        matchedKeyIndex = -1;
        return false;
    }

    /// <summary>
    /// <para>尝试通过使用<see cref="OpsKeyProvider"/>中的所有已知密钥来解密指定的加密数据，
    /// 并根据已知文件签名验证结果。</para>
    /// Attempts to decrypt the specified encrypted data by trying all known keys from
    /// <see cref="OpsKeyProvider"/>, and validates the result against known file signatures.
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
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="encryptedData"/> 为 null。</para>
    /// <paramref name="encryptedData"/> is null.
    /// </exception>
    public bool TryDecryptWithKnownKeys(byte[] encryptedData, out byte[] decryptedData, out int matchedKeyIndex)
    {
        Guard.ThrowIfNull(encryptedData);

        var keys = OpsKeyProvider.GetAllKeys();
        for (int i = 0; i < keys.Count; i++)
        {
            try
            {
                var candidate = AesHelper.DecryptEcb(encryptedData, keys[i]);
                if (IsValidDecryption(candidate))
                {
                    decryptedData = candidate;
                    matchedKeyIndex = i;
                    return true;
                }
            }
            catch (CryptographicException)
            {
            }
            catch (ArgumentException)
            {
            }
        }

        decryptedData = Array.Empty<byte>();
        matchedKeyIndex = -1;
        return false;
    }

    /// <summary>
    /// <para>从流中读取加密数据并使用指定的加密模式、可选密钥和变体进行解密。此重载为 OPS 格式特有。</para>
    /// Reads encrypted data from a stream and decrypts it using the given encryption mode, optional key, and variant.
    /// This overload is OPS-format-specific.
    /// </summary>
    /// <param name="encryptedStream">
    /// <para>包含加密数据的流。</para>
    /// The stream containing the encrypted data.
    /// </param>
    /// <param name="length">
    /// <para>要从流中读取和解密的字节长度。</para>
    /// The number of bytes to read and decrypt from the stream.
    /// </param>
    /// <param name="mode">
    /// <para>用于解密数据的加密模式。</para>
    /// The encryption mode used to decrypt the data.
    /// </param>
    /// <param name="key">
    /// <para>可选的解密密钥；如果为null，则在适用时使用默认密钥。</para>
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
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="encryptedStream"/> 为 null。</para>
    /// <paramref name="encryptedStream"/> is null.
    /// </exception>
    public byte[] Decrypt(Stream encryptedStream, int length, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
    {
        Guard.ThrowIfNull(encryptedStream);

        var buffer = new byte[length];
        OpsStreamHelper.ReadExact(encryptedStream, buffer, 0, length);
        return Decrypt(buffer, mode, key, variant);
    }

    /// <summary>
    /// <para>将明文数据加密后写入指定流。此重载为 OPS 格式特有。</para>
    /// Encrypts the plain data and writes the result to the specified stream.
    /// This overload is OPS-format-specific.
    /// </summary>
    /// <param name="outputStream">
    /// <para>要写入加密数据的目标流。</para>
    /// The target stream to write the encrypted data to.
    /// </param>
    /// <param name="plainData">
    /// <para>要加密的明文数据。</para>
    /// The plain data to encrypt.
    /// </param>
    /// <param name="mode">
    /// <para>用于加密数据的加密模式。</para>
    /// The encryption mode used to encrypt the data.
    /// </param>
    /// <param name="key">
    /// <para>可选的加密密钥；如果为null，则在适用时使用默认密钥。</para>
    /// The optional encryption key; if null, a default key is used where applicable.
    /// </param>
    /// <param name="variant">
    /// <para>用于密钥派生的密钥变体索引（默认为0）。</para>
    /// The key variant index for key derivation (default is 0).
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="outputStream"/> 或 <paramref name="plainData"/> 为 null。</para>
    /// <paramref name="outputStream"/> or <paramref name="plainData"/> is null.
    /// </exception>
    public void Encrypt(Stream outputStream, byte[] plainData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
    {
        Guard.ThrowIfNull(outputStream);

        var encrypted = Encrypt(plainData, mode, key, variant);
        outputStream.Write(encrypted, 0, encrypted.Length);
    }

    /// <summary>
    /// <para>确定此提供者是否支持指定的加密模式。</para>
    /// Determines whether this provider supports the specified encryption mode.
    /// </summary>
    /// <param name="mode">
    /// <para>要检查的加密模式。</para>
    /// The encryption mode to check.
    /// </param>
    /// <returns>
    /// <para>如果支持指定的加密模式，则为 <c>true</c>；否则为 <c>false</c>。</para>
    /// <c>true</c> if the specified encryption mode is supported; otherwise, <c>false</c>.
    /// </returns>
    public bool IsSupported(OpsEncryptionMode mode)
    {
        return mode switch
        {
            OpsEncryptionMode.None => true,
            OpsEncryptionMode.SBox => true,
            OpsEncryptionMode.AesEcb => true,
            _ => false
        };
    }

    private static bool IsValidDecryption(byte[] data)
    {
        if (data.Length < 4)
            return false;

        if (ByteHelper.HasKnownSignature(data))
            return true;

        if (ByteHelper.IsZeroBlock(data, Math.Min(data.Length, 16)))
            return true;

        return ByteHelper.IsPrintableAscii(data, Math.Min(data.Length, 32));
    }

    private void DecryptStream(Stream input, Stream output, OpsEncryptionMode mode, byte[]? key, int variant)
    {
        if (mode == OpsEncryptionMode.None)
        {
            input.CopyTo(output);
            return;
        }

        var remaining = (int)(input.Length - input.Position);
        var buffer = new byte[remaining];
        OpsStreamHelper.ReadExact(input, buffer, 0, buffer.Length);
        var decrypted = Decrypt(buffer, mode, key, variant);
        output.Write(decrypted, 0, decrypted.Length);
    }

    private void EncryptStream(Stream input, Stream output, OpsEncryptionMode mode, byte[]? key, int variant)
    {
        if (mode == OpsEncryptionMode.None)
        {
            input.CopyTo(output);
            return;
        }

        var remaining = (int)(input.Length - input.Position);
        var buffer = new byte[remaining];
        OpsStreamHelper.ReadExact(input, buffer, 0, buffer.Length);
        var encrypted = Encrypt(buffer, mode, key, variant);
        output.Write(encrypted, 0, encrypted.Length);
    }

    private void DecryptStreamAuto(Stream input, Stream output)
    {
        var remaining = (int)(input.Length - input.Position);
        var buffer = new byte[remaining];
        OpsStreamHelper.ReadExact(input, buffer, 0, buffer.Length);
        var decrypted = AutoDecrypt(buffer);
        output.Write(decrypted, 0, decrypted.Length);
    }
}
