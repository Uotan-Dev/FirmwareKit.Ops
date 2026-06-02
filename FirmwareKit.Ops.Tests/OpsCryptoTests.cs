using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Models;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>OPS 加密和解密操作的单元测试。</para>
/// Unit tests for OPS encryption and decryption operations.
/// </summary>
public class OpsCryptoTests
{
    /// <summary>
    /// <para>验证 None 模式解密返回与输入相同的数据。</para>
    /// Verifies that None mode decryption returns the same data as input.
    /// </summary>
    [Fact]
    public void Decrypt_NoneMode_ReturnsSameData()
    {
        var provider = new OpsCryptoProvider();
        var data = new byte[] { 1, 2, 3, 4, 5 };

        var result = provider.Decrypt(data, OpsEncryptionMode.None);

        Assert.Equal(data, result);
    }

    /// <summary>
    /// <para>验证 None 模式加密返回与输入相同的数据。</para>
    /// Verifies that None mode encryption returns the same data as input.
    /// </summary>
    [Fact]
    public void Encrypt_NoneMode_ReturnsSameData()
    {
        var provider = new OpsCryptoProvider();
        var data = new byte[] { 1, 2, 3, 4, 5 };

        var result = provider.Encrypt(data, OpsEncryptionMode.None);

        Assert.Equal(data, result);
    }

    /// <summary>
    /// <para>验证 SBox 模式加密后解密能还原原始数据。</para>
    /// Verifies that SBox mode encryption followed by decryption restores the original data.
    /// </summary>
    [Fact]
    public void Decrypt_SBoxMode_RoundTrip()
    {
        var provider = new OpsCryptoProvider();
        var data = new byte[] { 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0x80 };

        var encrypted = provider.Encrypt(data, OpsEncryptionMode.SBox);
        var decrypted = provider.Decrypt(encrypted, OpsEncryptionMode.SBox);

        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证 SBox 模式加密后解密能还原原始数据（从加密方向测试）。</para>
    /// Verifies that SBox mode encryption followed by decryption restores the original data (tested from encryption direction).
    /// </summary>
    [Fact]
    public void Encrypt_SBoxMode_RoundTrip()
    {
        var provider = new OpsCryptoProvider();
        var data = new byte[] { 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF, 0x00, 0x11 };

        var encrypted = provider.Encrypt(data, OpsEncryptionMode.SBox);
        var decrypted = provider.Decrypt(encrypted, OpsEncryptionMode.SBox);

        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证 AES-ECB 模式加密后解密能还原原始数据。</para>
    /// Verifies that AES-ECB mode encryption followed by decryption restores the original data.
    /// </summary>
    [Fact]
    public void Decrypt_AesEcbMode_RoundTrip()
    {
        var provider = new OpsCryptoProvider();
        var key = new byte[] { 0xD1, 0xB5, 0xE3, 0x9E, 0x5E, 0xEA, 0x04, 0x96, 0x67, 0x1D, 0xD5, 0xAB, 0xD2, 0xAF, 0xCB, 0xAF };
        var data = new byte[16];
        for (int i = 0; i < 16; i++) data[i] = (byte)(i + 1);

        var encrypted = provider.Encrypt(data, OpsEncryptionMode.AesEcb, key);
        var decrypted = provider.Decrypt(encrypted, OpsEncryptionMode.AesEcb, key);

        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证 AES-ECB 模式加密后解密能还原原始数据（从加密方向测试）。</para>
    /// Verifies that AES-ECB mode encryption followed by decryption restores the original data (tested from encryption direction).
    /// </summary>
    [Fact]
    public void Encrypt_AesEcbMode_RoundTrip()
    {
        var provider = new OpsCryptoProvider();
        var key = new byte[] { 0xAA, 0x69, 0x82, 0x9E, 0x5D, 0xDE, 0xB1, 0x3D, 0x30, 0xBB, 0x81, 0xA3, 0x46, 0x65, 0xA3, 0xE1 };
        var data = new byte[32];
        for (int i = 0; i < 32; i++) data[i] = (byte)(i * 2);

        var encrypted = provider.Encrypt(data, OpsEncryptionMode.AesEcb, key);
        var decrypted = provider.Decrypt(encrypted, OpsEncryptionMode.AesEcb, key);

        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证使用已知密钥加密的数据能通过 TryDecryptWithKnownKeys 找到匹配密钥。</para>
    /// Verifies that data encrypted with a known key can be matched by TryDecryptWithKnownKeys.
    /// </summary>
    [Fact]
    public void TryDecryptWithKnownKeys_ValidData_ReturnsTrue()
    {
        var provider = new OpsCryptoProvider();
        var key = OpsKeyProvider.GetKey(0);
        var plainData = new byte[16];
        for (int i = 0; i < 16; i++) plainData[i] = 0;

        var encrypted = provider.Encrypt(plainData, OpsEncryptionMode.AesEcb, key);

        var result = provider.TryDecryptWithKnownKeys(encrypted, out var decryptedData, out var matchedKeyIndex);

        Assert.True(result);
        Assert.True(matchedKeyIndex >= 0);
        Assert.Equal(plainData, decryptedData);
    }

    /// <summary>
    /// <para>验证对无法解密的数据调用 TryDecryptWithKnownKeys 返回 false。</para>
    /// Verifies that TryDecryptWithKnownKeys returns false for data that cannot be decrypted with any known key.
    /// </summary>
    [Fact]
    public void TryDecryptWithKnownKeys_InvalidData_ReturnsFalse()
    {
        var provider = new OpsCryptoProvider();
        var randomKey = new byte[16];
        for (int i = 0; i < 16; i++) randomKey[i] = (byte)(0xFF - i);
        var plainData = new byte[16];
        for (int i = 0; i < 16; i++) plainData[i] = (byte)(i + 1);

        var encrypted = provider.Encrypt(plainData, OpsEncryptionMode.AesEcb, randomKey);

        var result = provider.TryDecryptWithKnownKeys(encrypted, out var decryptedData, out var matchedKeyIndex);

        Assert.False(result);
        Assert.Equal(-1, matchedKeyIndex);
        Assert.Empty(decryptedData);
    }
}
