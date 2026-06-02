using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using FirmwareKit.Ops.Helpers;

namespace FirmwareKit.Ops.Crypto;

/// <summary>
/// <para>提供用于OPS固件数据的基于SBox的流密码加密和解密。该密码使用密钥派生的替换盒进行XOR运算，使加密和解密成为对称操作。</para>
/// Provides SBox-based stream cipher encryption and decryption for OPS firmware data.
/// The cipher uses XOR with a key-derived substitution box, making encryption and decryption symmetric operations.
/// </summary>
public static class OpsSBoxCipher
{
    private static readonly byte[] IdentitySBox =
        Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

    private static readonly byte[] DefaultKey =
        Encoding.UTF8.GetBytes("OnePlus#@!$^&*()_+");

    /// <summary>
    /// <para>SBox缓存，键为变体值（0-255），值为对应的替换盒。
    /// 由于变体值范围为0-255，缓存最多包含256个条目。</para>
    /// SBox cache where the key is the variant value (0-255) and the value is the corresponding substitution box.
    /// Since variant values range from 0-255, the cache contains at most 256 entries.
    /// </summary>
    private static readonly ConcurrentDictionary<int, byte[]> SBoxCache = new();

    /// <summary>
    /// <para>使用基于SBox的流密码和可选密钥及变体加密指定的数据。由于密码基于XOR运算，加密和解密是相同的操作。</para>
    /// Encrypts the specified data using the SBox-based stream cipher with an optional key and variant.
    /// Since the cipher is XOR-based, encryption and decryption are the same operation.
    /// </summary>
    /// <param name="data">
    /// <para>要加密的明文数据。</para>
    /// The plain data to encrypt.
    /// </param>
    /// <param name="key">
    /// <para>可选的密钥；如果为null，则使用默认的OnePlus密钥。</para>
    /// The optional key; if null, the default OnePlus key is used.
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
    /// <para>当<paramref name="data"/>为null时抛出。</para>
    /// Thrown when <paramref name="data"/> is null.
    /// </exception>
    public static byte[] Encrypt(byte[] data, byte[]? key = null, int variant = 0)
    {
        Guard.ThrowIfNull(data);

        var effectiveKey = key ?? DeriveKey(variant);
        var sbox = GetOrCreateSBox(effectiveKey, variant, key != null);
        var output = new byte[data.Length];

        for (int i = 0; i < data.Length; i++)
            output[i] = (byte)(data[i] ^ sbox[i % 256]);

        return output;
    }

    /// <summary>
    /// <para>使用基于SBox的流密码和可选密钥及变体解密指定的数据。由于密码基于XOR运算，此操作等效于<see cref="Encrypt"/>。</para>
    /// Decrypts the specified data using the SBox-based stream cipher with an optional key and variant.
    /// Since the cipher is XOR-based, this is equivalent to <see cref="Encrypt"/>.
    /// </summary>
    /// <param name="data">
    /// <para>要解密的加密数据。</para>
    /// The encrypted data to decrypt.
    /// </param>
    /// <param name="key">
    /// <para>可选的密钥；如果为null，则使用默认的OnePlus密钥。</para>
    /// The optional key; if null, the default OnePlus key is used.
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
    /// <para>当<paramref name="data"/>为null时抛出。</para>
    /// Thrown when <paramref name="data"/> is null.
    /// </exception>
    public static byte[] Decrypt(byte[] data, byte[]? key = null, int variant = 0)
    {
        return Encrypt(data, key, variant);
    }

    /// <summary>
    /// <para>清除SBox缓存，释放已缓存的替换盒。</para>
    /// Clears the SBox cache, releasing cached substitution boxes.
    /// </summary>
    public static void ClearCache()
    {
        SBoxCache.Clear();
    }

    /// <summary>
    /// <para>通过在基础密钥前添加变体特定的字节，从默认密钥派生指定变体的密钥。</para>
    /// Derives a key from the default key with the specified variant by prepending
    /// variant-specific bytes to the base key.
    /// </summary>
    /// <param name="variant">
    /// <para>用于密钥派生的变体索引。</para>
    /// The variant index for key derivation.
    /// </param>
    /// <returns>
    /// <para>派生的密钥字节，截断为最多32字节。</para>
    /// The derived key bytes, truncated to a maximum of 32 bytes.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para>当<paramref name="variant"/>小于0时抛出。</para>
    /// Thrown when <paramref name="variant"/> is less than 0.
    /// </exception>
    private static byte[] DeriveKey(int variant)
    {
        if (variant < 0)
            throw new ArgumentOutOfRangeException(nameof(variant));

        int prefixLength = Math.Min(variant, 32 - DefaultKey.Length);
        if (prefixLength <= 0)
            return DefaultKey;

        var result = new byte[Math.Min(DefaultKey.Length + prefixLength, 32)];
        for (int i = 0; i < prefixLength; i++)
            result[i] = (byte)(i ^ 0x5A);

        DefaultKey.AsSpan(0, Math.Min(DefaultKey.Length, result.Length - prefixLength))
            .CopyTo(result.AsSpan(prefixLength));

        return result;
    }

    private static byte[] GetOrCreateSBox(byte[] key, int variant, bool isCustomKey)
    {
        if (isCustomKey)
            return GenerateSBox(key);

        return SBoxCache.GetOrAdd(variant, _ => GenerateSBox(key));
    }

    /// <summary>
    /// <para>使用密钥调度算法从指定密钥生成256字节的替换盒。算法从恒等排列开始，并根据密钥字节交换条目。</para>
    /// Generates a 256-byte substitution box from the specified key using a key-scheduling algorithm.
    /// The algorithm starts with an identity permutation and swaps entries based on key bytes.
    /// </summary>
    /// <param name="key">
    /// <para>用于SBox生成的密钥。</para>
    /// The key used for SBox generation.
    /// </param>
    /// <returns>
    /// <para>256字节的SBox数组。</para>
    /// A 256-byte SBox array.
    /// </returns>
    private static byte[] GenerateSBox(byte[] key)
    {
        var sbox = new byte[256];
        Array.Copy(IdentitySBox, sbox, 256);
        for (int i = 255, j = 0; i > 0; i--)
        {
            j = (j + key[i % key.Length] + sbox[i]) & 0xFF;
            (sbox[i], sbox[j]) = (sbox[j], sbox[i]);
        }
        return sbox;
    }
}
