using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FirmwareKit.Ops.Helpers;
using FirmwareKit.Ops.Models;
using FirmwareKit.Ops.Reader;

namespace FirmwareKit.Ops.Crypto;

/// <summary>
/// <para>提供高级OPS加密密钥检测策略，包括SBox变体搜索、Shannon熵验证和多策略密钥枚举。</para>
/// Provides advanced OPS encryption key detection strategies including
/// SBox variant search, Shannon entropy validation, and
/// multi-strategy key enumeration.
/// </summary>
public static class OpsKeyDetector
{
    private const int AesBlockSize = 16;
    private const int MaxSBoxVariants = 256;

    /// <summary>
    /// <para>尝试使用所有可用策略检测SBox加密的OPS文件的加密密钥（或等效的SBox表）。</para>
    /// Attempts to detect the encryption key (or equivalent SBox table) for an SBox-encrypted OPS file using all available strategies.
    /// </summary>
    /// <param name="encryptedData">
    /// <para>SBox加密的原始数据。</para>
    /// The raw SBox-encrypted data.
    /// </param>
    /// <returns>
    /// <para>包含检测结果的 <see cref="OpsKeyDetectionResult"/> 对象；如果未找到则 Found 为 false。</para>
    /// An <see cref="OpsKeyDetectionResult"/> object containing the detection result; Found is false if nothing was found.
    /// </returns>
    public static OpsKeyDetectionResult DetectSBoxKey(byte[] encryptedData)
    {
        Guard.ThrowIfNull(encryptedData);

        if (encryptedData.Length == 0)
            return new OpsKeyDetectionResult { Found = false };

        var result = TryExtendedVariantSearch(encryptedData);
        if (result.Found)
            return result;

        return new OpsKeyDetectionResult { Found = false };
    }

    /// <summary>
    /// <para>尝试使用所有可用策略检测AES-ECB加密的OPS文件的加密密钥。</para>
    /// Attempts to detect the encryption key for an AES-ECB-encrypted OPS file using all available strategies.
    /// </summary>
    /// <param name="encryptedData">
    /// <para>AES-ECB加密的原始数据（长度必须是16的倍数）。</para>
    /// The raw AES-ECB-encrypted data (length must be a multiple of 16).
    /// </param>
    /// <returns>
    /// <para>包含检测结果的 <see cref="OpsKeyDetectionResult"/> 对象；如果未找到则 Found 为 false。</para>
    /// An <see cref="OpsKeyDetectionResult"/> object containing the detection result; Found is false if nothing was found.
    /// </returns>
    public static OpsKeyDetectionResult DetectAesEcbKey(byte[] encryptedData)
    {
        Guard.ThrowIfNull(encryptedData);

        if (encryptedData.Length == 0)
            return new OpsKeyDetectionResult { Found = false };

        if (encryptedData.Length % AesBlockSize != 0)
            return new OpsKeyDetectionResult { Found = false };

        var result = TryFullKeyTable(encryptedData);
        if (result.Found)
            return result;

        result = TryTruncatedMboxKeys(encryptedData);
        if (result.Found)
            return result;

        return new OpsKeyDetectionResult { Found = false };
    }

    /// <summary>
    /// <para>使用Shannon熵分析验证解密后的数据是否为有效的固件内容。</para>
    /// Validates whether decrypted data represents valid firmware content using Shannon entropy analysis.
    /// </summary>
    /// <param name="data">
    /// <para>待验证的数据字节序列。</para>
    /// The data bytes to validate.
    /// </param>
    /// <returns>
    /// <para>如果数据看起来像有效固件内容则为true；否则为false。</para>
    /// True if data appears to be valid firmware content; otherwise false.
    /// </returns>
    public static bool ValidateByEntropy(byte[] data)
    {
        Guard.ThrowIfNull(data);

        if (data.Length < 16)
            return false;

        double entropy = CalculateEntropy(data);

        if (entropy < 3.0)
            return true;

        if (entropy < 5.0 && HasRecognizableStructure(data))
            return true;

        return false;
    }

    /// <summary>
    /// <para>扩展SBox变体搜索范围至256个变体，并使用熵验证加速筛选。</para>
    /// Extends SBox variant search to 256 variants with entropy-based fast filtering.
    /// </summary>
    internal static OpsKeyDetectionResult TryExtendedVariantSearch(byte[] encryptedData)
    {
        int quickCheckLength = Math.Min(4096, encryptedData.Length);
        var quickCheckData = new byte[quickCheckLength];
        Array.Copy(encryptedData, quickCheckData, quickCheckLength);

        for (int variant = 0; variant < MaxSBoxVariants; variant++)
        {
            try
            {
                var decrypted = OpsSBoxCipher.Decrypt(quickCheckData, null, variant);
                if (ValidateByEntropy(decrypted))
                {
                    return new OpsKeyDetectionResult
                    {
                        Found = true,
                        KeyIndex = variant,
                        KeyName = $"SBoxVariant{variant}",
                        Key = Encoding.UTF8.GetBytes("OnePlus#@!$^&*()_+")
                    };
                }
            }
            catch
            {
            }
        }

        return new OpsKeyDetectionResult { Found = false };
    }

    /// <summary>
    /// <para>尝试完整密钥表并支持首块快速验证以减少AES解密开销。</para>
    /// Tries full key table with first-block-only fast validation to reduce AES decryption overhead.
    /// </summary>
    internal static OpsKeyDetectionResult TryFullKeyTable(byte[] encryptedData)
    {
        var keys = OpsKeyProvider.GetAllKeys();
        var firstBlock = new byte[AesBlockSize];
        Array.Copy(encryptedData, firstBlock, AesBlockSize);

        for (int i = 0; i < keys.Count; i++)
        {
            try
            {
                var key = keys[i];
                if (key.Length != 16 && key.Length != 24 && key.Length != 32)
                    continue;

                var decryptedBlock = AesHelper.DecryptEcb(firstBlock, key);

                if (!IsLikelyValidHeader(decryptedBlock))
                    continue;

                var fullDecrypted = AesHelper.DecryptEcb(encryptedData, key);
                if (ValidateByEntropy(fullDecrypted))
                {
                    var entry = OpsKeyProvider.GetAllKeyEntries()[i];
                    return new OpsKeyDetectionResult
                    {
                        Found = true,
                        KeyIndex = entry.Index,
                        KeyName = entry.Name,
                        Key = entry.Key
                    };
                }
            }
            catch (CryptographicException)
            {
            }
            catch (ArgumentException)
            {
            }
        }

        return new OpsKeyDetectionResult { Found = false };
    }

    /// <summary>
    /// <para>尝试截断MBox密钥的前16/24字节作为AES密钥进行解密。</para>
    /// Tries truncated MBox keys (first 16/24 bytes) as AES decryption keys.
    /// </summary>
    internal static OpsKeyDetectionResult TryTruncatedMboxKeys(byte[] encryptedData)
    {
        var keys = OpsKeyProvider.GetAllKeys();
        var firstBlock = new byte[AesBlockSize];
        Array.Copy(encryptedData, firstBlock, AesBlockSize);

        for (int i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            if (key.Length <= 32)
                continue;

            int[] truncateLengths = { 16, 24, 32 };
            foreach (int len in truncateLengths)
            {
                if (key.Length < len)
                    continue;

                try
                {
                    var truncatedKey = new byte[len];
                    Array.Copy(key, truncatedKey, len);

                    var decryptedBlock = AesHelper.DecryptEcb(firstBlock, truncatedKey);
                    if (!IsLikelyValidHeader(decryptedBlock))
                        continue;

                    var fullDecrypted = AesHelper.DecryptEcb(encryptedData, truncatedKey);
                    if (ValidateByEntropy(fullDecrypted))
                    {
                        var entry = OpsKeyProvider.GetAllKeyEntries()[i];
                        return new OpsKeyDetectionResult
                        {
                            Found = true,
                            KeyIndex = entry.Index,
                            KeyName = $"{entry.Name}_Truncated{len}",
                            Key = truncatedKey
                        };
                    }
                }
                catch (CryptographicException)
                {
                }
                catch (ArgumentException)
                {
                }
            }
        }

        return new OpsKeyDetectionResult { Found = false };
    }

    private static bool IsLikelyValidHeader(byte[] block)
    {
        if (ByteHelper.HasKnownSignature(block))
            return true;

        if (ByteHelper.HasPrintableHeader(block))
            return true;

        return ByteHelper.IsZeroBlock(block, block.Length);
    }

    private static bool HasRecognizableStructure(byte[] data)
    {
        if (ByteHelper.HasKnownSignature(data))
            return true;

        int printableCount = 0;
        int zeroCount = 0;
        int checkLen = Math.Min(data.Length, 64);
        for (int i = 0; i < checkLen; i++)
        {
            byte b = data[i];
            if ((b >= 0x20 && b <= 0x7E) || b == 0x0A || b == 0x0D || b == 0x09)
                printableCount++;
            else if (b == 0x00)
                zeroCount++;
        }

        return printableCount > 0 && (printableCount + zeroCount) > checkLen * 0.6;
    }

    private static double CalculateEntropy(byte[] data)
    {
        int length = Math.Min(data.Length, 4096);
        var counts = new int[256];

        for (int i = 0; i < length; i++)
            counts[data[i]]++;

        double entropy = 0;
        double log2 = Math.Log(2);

        for (int i = 0; i < 256; i++)
        {
            if (counts[i] == 0)
                continue;

            double p = (double)counts[i] / length;
            entropy -= p * Math.Log(p) / log2;
        }

        return entropy;
    }
}
