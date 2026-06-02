using System.Security.Cryptography;

namespace FirmwareKit.Ops.Reader;

/// <summary>
/// <para>提供AES-ECB加密和解密的辅助方法，集中管理AES对象创建以减少重复代码。</para>
/// Provides AES-ECB encryption and decryption helper methods,
/// centralizing AES object creation to reduce code duplication.
/// </summary>
internal static class AesHelper
{
    private const int AesBlockSize = 16;

    /// <summary>
    /// <para>使用AES-ECB模式解密数据。</para>
    /// Decrypts data using AES-ECB mode.
    /// </summary>
    internal static byte[] DecryptEcb(byte[] encryptedData, byte[] key)
    {
        ValidateAesInput(encryptedData, key);

        using var aes = System.Security.Cryptography.Aes.Create();
        aes.Mode = System.Security.Cryptography.CipherMode.ECB;
        aes.Padding = System.Security.Cryptography.PaddingMode.None;
        aes.Key = key;

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(encryptedData, 0, encryptedData.Length);
    }

    /// <summary>
    /// <para>使用AES-ECB模式加密数据。</para>
    /// Encrypts data using AES-ECB mode.
    /// </summary>
    internal static byte[] EncryptEcb(byte[] plainData, byte[] key)
    {
        ValidateAesInput(plainData, key);

        using var aes = System.Security.Cryptography.Aes.Create();
        aes.Mode = System.Security.Cryptography.CipherMode.ECB;
        aes.Padding = System.Security.Cryptography.PaddingMode.None;
        aes.Key = key;

        using var encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(plainData, 0, plainData.Length);
    }

    private static void ValidateAesInput(byte[] data, byte[] key)
    {
        if (data.Length == 0 || data.Length % AesBlockSize != 0)
            throw new ArgumentException(
                $"Data length must be a non-zero multiple of {AesBlockSize} bytes.",
                nameof(data));

        if (key is null)
            throw new ArgumentNullException(nameof(key), "An encryption key is required for AES-ECB mode.");

        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
            throw new ArgumentException(
                "Key length must be 16, 24, or 32 bytes for AES.",
                nameof(key));
    }
}
