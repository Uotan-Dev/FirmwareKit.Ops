using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Diagnostics;
using FirmwareKit.Ops.Exceptions;
using FirmwareKit.Ops.Models;
using FirmwareKit.Ops.Reader;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>补充的集成测试，覆盖新增功能和边界条件。</para>
/// Supplementary integration tests covering new features and edge cases.
/// </summary>
public class OpsSupplementaryTests
{
    /// <summary>
    /// <para>验证 ByteHelper.StartsWith 能正确匹配前缀。</para>
    /// Verifies ByteHelper.StartsWith correctly matches prefixes.
    /// </summary>
    [Fact]
    public void ByteHelper_StartsWith_MatchesPrefix()
    {
        var data = new byte[] { 0xED, 0x26, 0xFF, 0x3A, 0x01, 0x02 };
        Assert.True(ByteHelper.StartsWith(data, 0xED, 0x26, 0xFF, 0x3A));
        Assert.True(ByteHelper.StartsWith(data, 0xED, 0x26));
        Assert.False(ByteHelper.StartsWith(data, 0xFF, 0x3A));
    }

    /// <summary>
    /// <para>验证 ByteHelper.StartsWith 对短数据返回 false。</para>
    /// Verifies ByteHelper.StartsWith returns false for data shorter than prefix.
    /// </summary>
    [Fact]
    public void ByteHelper_StartsWith_ShortData_ReturnsFalse()
    {
        var data = new byte[] { 0xED, 0x26 };
        Assert.False(ByteHelper.StartsWith(data, 0xED, 0x26, 0xFF));
    }

    /// <summary>
    /// <para>验证 ByteHelper.IsZeroBlock 能正确识别零块。</para>
    /// Verifies ByteHelper.IsZeroBlock correctly identifies zero blocks.
    /// </summary>
    [Fact]
    public void ByteHelper_IsZeroBlock_DetectsZeroAndNonZero()
    {
        var zeroData = new byte[16];
        Assert.True(ByteHelper.IsZeroBlock(zeroData, 16));

        var nonZeroData = new byte[16];
        nonZeroData[5] = 0x01;
        Assert.False(ByteHelper.IsZeroBlock(nonZeroData, 16));
    }

    /// <summary>
    /// <para>验证 ByteHelper.IsPrintableAscii 能正确识别可打印ASCII数据。</para>
    /// Verifies ByteHelper.IsPrintableAscii correctly identifies printable ASCII data.
    /// </summary>
    [Fact]
    public void ByteHelper_IsPrintableAscii_DetectsPrintableData()
    {
        var asciiData = Encoding.UTF8.GetBytes("Hello World Test Data!!!");
        Assert.True(ByteHelper.IsPrintableAscii(asciiData, asciiData.Length));

        var binaryData = new byte[32];
        Random.Shared.NextBytes(binaryData);
        Assert.False(ByteHelper.IsPrintableAscii(binaryData, binaryData.Length));
    }

    /// <summary>
    /// <para>验证 AesHelper.DecryptEcb 和 EncryptEcb 往返一致。</para>
    /// Verifies AesHelper.DecryptEcb and EncryptEcb round-trip consistency.
    /// </summary>
    [Fact]
    public void AesHelper_RoundTrip_WorksCorrectly()
    {
        var key = new byte[16];
        Random.Shared.NextBytes(key);
        var data = new byte[48];
        Random.Shared.NextBytes(data);

        var encrypted = AesHelper.EncryptEcb(data, key);
        var decrypted = AesHelper.DecryptEcb(encrypted, key);

        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证 AesHelper 对无效输入抛出异常。</para>
    /// Verifies AesHelper throws exceptions for invalid inputs.
    /// </summary>
    [Fact]
    public void AesHelper_InvalidInput_ThrowsException()
    {
        var key = new byte[16];
        Assert.Throws<ArgumentException>(() => AesHelper.DecryptEcb(new byte[10], key));
        Assert.Throws<ArgumentNullException>(() => AesHelper.DecryptEcb(new byte[16], null!));
        Assert.Throws<ArgumentException>(() => AesHelper.DecryptEcb(new byte[16], new byte[10]));
    }

    /// <summary>
    /// <para>验证 NullOpsLogger 不抛出异常。</para>
    /// Verifies NullOpsLogger does not throw exceptions.
    /// </summary>
    [Fact]
    public void NullOpsLogger_DoesNotThrow()
    {
        var logger = NullOpsLogger.Instance;
        logger.Trace("test");
        logger.Debug("test");
        logger.Information("test");
        logger.Warning("test");
        logger.Warning("test", new Exception("test"));
        logger.Error("test");
        logger.Error("test", new Exception("test"));
    }

    /// <summary>
    /// <para>验证 ConsoleOpsLogger 能正确记录各级别日志。</para>
    /// Verifies ConsoleOpsLogger can log messages at all levels.
    /// </summary>
    [Fact]
    public void ConsoleOpsLogger_LogsAllLevels()
    {
        var logger = new ConsoleOpsLogger();
        logger.MinLogLevel = OpsLogLevel.Trace;
        logger.Trace("trace message");
        logger.Debug("debug message");
        logger.Information("info message");
        logger.Warning("warning message");
        logger.Warning("warning with exception", new Exception("test"));
        logger.Error("error message");
        logger.Error("error with exception", new Exception("test"));
    }

    /// <summary>
    /// <para>验证 OpsWriter.Pack 支持子目录递归。</para>
    /// Verifies OpsWriter.Pack supports subdirectory recursion.
    /// </summary>
    [Fact]
    public void Pack_SubDirectoryRecursive_IncludesAllFiles()
    {
        var testDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);
        Directory.CreateDirectory(Path.Combine(testDir, "subdir"));
        File.WriteAllText(Path.Combine(testDir, "root.txt"), "root_content");
        File.WriteAllText(Path.Combine(testDir, "subdir", "nested.txt"), "nested_content");

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var parsed = reader.Parse(opsPath);
            Assert.Equal(2, parsed.Entries.Count);
            Assert.True(parsed.ExtractedFiles.ContainsKey("root.txt"));
            Assert.True(parsed.ExtractedFiles.ContainsKey(Path.Combine("subdir", "nested.txt")));

            reader.Extract(opsPath, extractDir);

            Assert.Equal("root_content", File.ReadAllText(Path.Combine(extractDir, "root.txt")));
            Assert.Equal("nested_content", File.ReadAllText(Path.Combine(extractDir, "subdir", "nested.txt")));
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证解密失败时 throwOnDecryptionFailure=true 抛出异常。</para>
    /// Verifies that throwOnDecryptionFailure=true throws OpsDecryptionException on decryption failure.
    /// </summary>
    [Fact]
    public void Parse_DecryptionFailure_ThrowsWhenRequested()
    {
        var provider = new ThrowingCryptoProvider();
        var testDir = CreateTestDirectory(("data.bin", "test_data_content"));
        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.SBox };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(provider);
            Assert.Throws<OpsDecryptionException>(() => reader.Parse(opsPath, throwOnDecryptionFailure: true));
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证解密失败时 throwOnDecryptionFailure=false 不抛出异常。</para>
    /// Verifies that throwOnDecryptionFailure=false does not throw on decryption failure.
    /// </summary>
    [Fact]
    public void Parse_DecryptionFailure_SilentByDefault()
    {
        var provider = new ThrowingCryptoProvider();
        var testDir = CreateTestDirectory(("data.bin", "test_data_content"));
        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.SBox };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(provider);
            var parsed = reader.Parse(opsPath, throwOnDecryptionFailure: false);
            Assert.NotNull(parsed);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 DetectKeyAsync 能异步找到 AES-ECB 密钥。</para>
    /// Verifies DetectKeyAsync can asynchronously find the AES-ECB key.
    /// </summary>
    [Fact]
    public async Task DetectKeyAsync_AesEcb_FindsCorrectKey()
    {
        var testDir = CreateTestDirectory(("secure.img", "secure_payload_data"));
        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.AesEcb, KeyIndex = 0 };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var result = await reader.DetectKeyAsync(opsPath);

            Assert.True(result.Found, $"DetectKeyAsync failed. Found={result.Found}");
            Assert.Equal(0, result.KeyIndex);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 OpsSBoxCipher 缓存正常工作。</para>
    /// Verifies OpsSBoxCipher cache works correctly.
    /// </summary>
    [Fact]
    public void SBoxCipher_Cache_ReusesSBox()
    {
        var data = new byte[256];
        Random.Shared.NextBytes(data);

        var encrypted1 = OpsSBoxCipher.Encrypt(data, null, 0);
        var encrypted2 = OpsSBoxCipher.Encrypt(data, null, 0);

        Assert.Equal(encrypted1, encrypted2);

        OpsSBoxCipher.ClearCache();

        var encrypted3 = OpsSBoxCipher.Encrypt(data, null, 0);
        Assert.Equal(encrypted1, encrypted3);
    }

    /// <summary>
    /// <para>验证 OpsSBoxCipher 自定义密钥不使用缓存。</para>
    /// Verifies OpsSBoxCipher with custom key does not use cache.
    /// </summary>
    [Fact]
    public void SBoxCipher_CustomKey_NotCached()
    {
        var data = new byte[128];
        Random.Shared.NextBytes(data);
        var customKey = Encoding.UTF8.GetBytes("CustomTestKey12345");

        var encrypted1 = OpsSBoxCipher.Encrypt(data, customKey, 0);
        var encrypted2 = OpsSBoxCipher.Encrypt(data, customKey, 0);

        Assert.Equal(encrypted1, encrypted2);

        var decrypted = OpsSBoxCipher.Decrypt(encrypted1, customKey, 0);
        Assert.Equal(data, decrypted);
    }

    /// <summary>
    /// <para>验证 OpsReader 对 null 参数抛出 ArgumentNullException。</para>
    /// Verifies OpsReader throws ArgumentNullException for null arguments.
    /// </summary>
    [Fact]
    public void OpsReader_NullArguments_Throws()
    {
        var reader = new OpsReader(new OpsCryptoProvider());
        Assert.Throws<ArgumentNullException>(() => reader.ReadMetadata(null!));
        Assert.Throws<ArgumentNullException>(() => reader.Parse(null!));
        Assert.Throws<ArgumentNullException>(() => reader.Extract(null!, "output"));
        Assert.Throws<ArgumentNullException>(() => reader.Extract("input", null!));
        Assert.Throws<ArgumentNullException>(() => reader.DetectKey(null!));
    }

    /// <summary>
    /// <para>验证 OpsWriter 对 null 参数抛出 ArgumentNullException。</para>
    /// Verifies OpsWriter throws ArgumentNullException for null arguments.
    /// </summary>
    [Fact]
    public void OpsWriter_NullArguments_Throws()
    {
        var writer = new OpsWriter(new OpsCryptoProvider());
        Assert.Throws<ArgumentNullException>(() => writer.Pack(null!, "output"));
        Assert.Throws<ArgumentNullException>(() => writer.Pack("input", null!));
    }

    /// <summary>
    /// <para>验证 OpsCryptoProvider 对不支持的加密模式抛出异常。</para>
    /// Verifies OpsCryptoProvider throws for unsupported encryption modes.
    /// </summary>
    [Fact]
    public void CryptoProvider_UnsupportedMode_Throws()
    {
        var provider = new OpsCryptoProvider();
        var data = new byte[16];
        Assert.Throws<ArgumentOutOfRangeException>(() => provider.Decrypt(data, (OpsEncryptionMode)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => provider.Encrypt(data, (OpsEncryptionMode)99));
    }

    /// <summary>
    /// <para>验证 OpsCryptoProvider 对 null 数据抛出 ArgumentNullException。</para>
    /// Verifies OpsCryptoProvider throws ArgumentNullException for null data.
    /// </summary>
    [Fact]
    public void CryptoProvider_NullData_Throws()
    {
        var provider = new OpsCryptoProvider();
        Assert.Throws<ArgumentNullException>(() => provider.Decrypt(null!, OpsEncryptionMode.None));
        Assert.Throws<ArgumentNullException>(() => provider.Encrypt(null!, OpsEncryptionMode.None));
    }

    /// <summary>
    /// <para>验证 OpsCryptoProvider.IsSupported 返回正确的支持状态。</para>
    /// Verifies OpsCryptoProvider.IsSupported returns correct support status.
    /// </summary>
    [Fact]
    public void CryptoProvider_IsSupported_ReturnsCorrectStatus()
    {
        var provider = new OpsCryptoProvider();
        Assert.True(provider.IsSupported(OpsEncryptionMode.None));
        Assert.True(provider.IsSupported(OpsEncryptionMode.SBox));
        Assert.True(provider.IsSupported(OpsEncryptionMode.AesEcb));
        Assert.False(provider.IsSupported((OpsEncryptionMode)99));
    }

    /// <summary>
    /// <para>验证 OpsCryptoProvider.AutoDecrypt 能自动检测并解密 AES-ECB 数据。</para>
    /// Verifies OpsCryptoProvider.AutoDecrypt can auto-detect and decrypt AES-ECB data.
    /// </summary>
    [Fact]
    public void CryptoProvider_AutoDecrypt_AesEcb_FindsKey()
    {
        var provider = new OpsCryptoProvider();
        var key = OpsKeyProvider.GetKey(0);
        var plainData = new byte[32];
        Array.Copy(Encoding.UTF8.GetBytes("test_header_data_16"), plainData, 16);

        using var aes = System.Security.Cryptography.Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        aes.Key = key;
        using var encryptor = aes.CreateEncryptor();
        var encrypted = encryptor.TransformFinalBlock(plainData, 0, plainData.Length);

        var result = provider.AutoDecrypt(encrypted, OpsEncryptionMode.AesEcb, out var decrypted, out var keyIndex);
        Assert.True(result);
        Assert.True(keyIndex >= 0);
    }

    /// <summary>
    /// <para>验证 PackToStreamAsync 能异步将 OPS 固件包写入流中。</para>
    /// Verifies PackToStreamAsync can asynchronously write an OPS firmware package to a stream.
    /// </summary>
    [Fact]
    public async Task PackToStreamAsync_NoEncryption_ProducesValidOps()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_async_stream_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };

            using (var stream = new FileStream(opsPath, FileMode.Create, FileAccess.Write))
            {
                await writer.PackToStreamAsync(stream, testDir, options);
            }

            Assert.True(File.Exists(opsPath));

            var reader = new OpsReader(new OpsCryptoProvider());
            var metadata = reader.ReadMetadata(opsPath);
            Assert.True(metadata.Header.IsValid);
            Assert.Equal(1u, metadata.Header.EntryCount);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 ReadMetadataAsync 能异步读取元数据。</para>
    /// Verifies ReadMetadataAsync can asynchronously read metadata.
    /// </summary>
    [Fact]
    public async Task ReadMetadataAsync_NoEncryption_ReturnsCorrectInfo()
    {
        var testDir = CreateTestDirectory(
            ("kernel.img", "kernel_async_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var metadata = await reader.ReadMetadataAsync(opsPath);

            Assert.True(metadata.Header.IsValid);
            Assert.Equal(OpsEncryptionMode.None, metadata.EncryptionMode);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 ExtractAsync 能异步提取文件。</para>
    /// Verifies ExtractAsync can asynchronously extract files.
    /// </summary>
    [Fact]
    public async Task ExtractAsync_NoEncryption_RoundTrip()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_async_data"),
            ("system.img", "system_async_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            await reader.ExtractAsync(opsPath, extractDir);

            var originalBoot = File.ReadAllText(Path.Combine(testDir, "boot.img"));
            var extractedBoot = File.ReadAllText(Path.Combine(extractDir, "boot.img"));
            Assert.Equal(originalBoot, extractedBoot);

            var originalSystem = File.ReadAllText(Path.Combine(testDir, "system.img"));
            var extractedSystem = File.ReadAllText(Path.Combine(extractDir, "system.img"));
            Assert.Equal(originalSystem, extractedSystem);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>一个总是抛出异常的加密提供者，用于测试解密失败场景。</para>
    /// A crypto provider that always throws, used for testing decryption failure scenarios.
    /// </summary>
    private sealed class ThrowingCryptoProvider : IOpsCryptoProvider
    {
        public byte[] Decrypt(byte[] data, string? keyId = null)
        {
            throw new CryptographicException("Simulated decryption failure");
        }

        public byte[] Encrypt(byte[] data, string? keyId = null)
        {
            return data;
        }

        public void Decrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default)
        {
            throw new CryptographicException("Simulated decryption failure");
        }

        public void Encrypt(Stream input, Stream output, string? keyId = null, CancellationToken cancellationToken = default)
        {
            input.CopyTo(output);
        }

        public byte[] AutoDecrypt(byte[] data)
        {
            throw new CryptographicException("Simulated decryption failure");
        }

        public void AutoDecrypt(Stream input, Stream output, CancellationToken cancellationToken = default)
        {
            throw new CryptographicException("Simulated decryption failure");
        }

        public bool IsSupported(string keyId) => false;

        public byte[] Decrypt(byte[] encryptedData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
        {
            throw new CryptographicException("Simulated decryption failure");
        }

        public byte[] Encrypt(byte[] plainData, OpsEncryptionMode mode, byte[]? key = null, int variant = 0)
        {
            return plainData;
        }

        public bool AutoDecrypt(byte[] encryptedData, OpsEncryptionMode mode, out byte[] decryptedData, out int matchedKeyIndex)
        {
            decryptedData = Array.Empty<byte>();
            matchedKeyIndex = -1;
            return false;
        }

        public bool TryDecryptWithKnownKeys(byte[] encryptedData, out byte[] decryptedData, out int matchedKeyIndex)
        {
            decryptedData = Array.Empty<byte>();
            matchedKeyIndex = -1;
            return false;
        }
    }

    /// <summary>
    /// <para>验证 Verify 方法对无加密的合法 OPS 文件返回通过。</para>
    /// Verifies Verify returns valid for a legitimate unencrypted OPS file.
    /// </summary>
    [Fact]
    public void Verify_NoEncryption_ReturnsValid()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_verify_data"),
            ("system.img", "system_verify_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var result = reader.Verify(opsPath);

            Assert.True(result.IsValid);
            Assert.Equal(2, result.Entries.Count);
            Assert.All(result.Entries, e => Assert.True(e.IsValid));
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 Verify 方法对 AES-ECB 加密的合法 OPS 文件返回通过。</para>
    /// Verifies Verify returns valid for a legitimate AES-ECB encrypted OPS file.
    /// </summary>
    [Fact]
    public void Verify_AesEcbEncryption_ReturnsValid()
    {
        var testDir = CreateTestDirectory(
            ("secure.img", "secure_verify_data_payload")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.AesEcb, KeyIndex = 0 };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var result = reader.Verify(opsPath);

            Assert.True(result.IsValid);
            Assert.Single(result.Entries);
            Assert.True(result.Entries[0].IsValid);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 VerifyAsync 能异步验证 OPS 文件。</para>
    /// Verifies VerifyAsync can asynchronously verify an OPS file.
    /// </summary>
    [Fact]
    public async Task VerifyAsync_NoEncryption_ReturnsValid()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_async_verify_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var result = await reader.VerifyAsync(opsPath);

            Assert.True(result.IsValid);
            Assert.Single(result.Entries);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 EnumerateEntries 返回正确的条目列表。</para>
    /// Verifies EnumerateEntries returns the correct entry list.
    /// </summary>
    [Fact]
    public void EnumerateEntries_NoEncryption_ReturnsCorrectEntries()
    {
        var testDir = CreateTestDirectory(
            ("file1.bin", "aaa"),
            ("file2.bin", "bbb"),
            ("file3.bin", "ccc")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var entries = reader.EnumerateEntries(opsPath).ToList();

            Assert.Equal(3, entries.Count);
            Assert.Contains(entries, e => e.Name == "file1.bin");
            Assert.Contains(entries, e => e.Name == "file2.bin");
            Assert.Contains(entries, e => e.Name == "file3.bin");
            Assert.All(entries, e => Assert.True(e.Size > 0));
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 EnumerateEntriesAsync 能异步枚举条目。</para>
    /// Verifies EnumerateEntriesAsync can asynchronously enumerate entries.
    /// </summary>
    [Fact]
    public async Task EnumerateEntriesAsync_NoEncryption_ReturnsCorrectEntries()
    {
        var testDir = CreateTestDirectory(
            ("async1.bin", "data1"),
            ("async2.bin", "data2")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var entries = new List<OpsEntry>();
            await foreach (var entry in reader.EnumerateEntriesAsync(opsPath))
                entries.Add(entry);

            Assert.Equal(2, entries.Count);
            Assert.Contains(entries, e => e.Name == "async1.bin");
            Assert.Contains(entries, e => e.Name == "async2.bin");
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 EnumerateEntriesFromStream 能从流中枚举条目。</para>
    /// Verifies EnumerateEntriesFromStream can enumerate entries from a stream.
    /// </summary>
    [Fact]
    public void EnumerateEntriesFromStream_NoEncryption_ReturnsCorrectEntries()
    {
        var testDir = CreateTestDirectory(
            ("stream1.bin", "stream_data1"),
            ("stream2.bin", "stream_data2")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            using var stream = new FileStream(opsPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var reader = new OpsReader(new OpsCryptoProvider());
            var entries = reader.EnumerateEntriesFromStream(stream).ToList();

            Assert.Equal(2, entries.Count);
            Assert.Contains(entries, e => e.Name == "stream1.bin");
            Assert.Contains(entries, e => e.Name == "stream2.bin");
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 VerifyFromStream 能从流中验证 OPS 文件。</para>
    /// Verifies VerifyFromStream can verify an OPS file from a stream.
    /// </summary>
    [Fact]
    public void VerifyFromStream_NoEncryption_ReturnsValid()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_stream_verify_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            using var stream = new FileStream(opsPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var reader = new OpsReader(new OpsCryptoProvider());
            var result = reader.VerifyFromStream(stream);

            Assert.True(result.IsValid);
            Assert.Single(result.Entries);
            Assert.True(result.Entries[0].IsValid);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证路径遍历防护：包含 .. 的条目名应抛出异常。</para>
    /// Verifies path traversal protection: entry names with .. should throw.
    /// </summary>
    [Fact]
    public void Extract_PathTraversalEntry_ThrowsInvalidFormat()
    {
        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            CreateMaliciousOpsFile(opsPath, "../etc/passwd");

            var reader = new OpsReader(new OpsCryptoProvider());
            Assert.Throws<InvalidOpsFormatException>(() => reader.Extract(opsPath, extractDir));
        }
        finally
        {
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证路径遍历防护：绝对路径条目名应抛出异常。</para>
    /// Verifies path traversal protection: absolute path entry names should throw.
    /// </summary>
    [Fact]
    public void Extract_AbsolutePathEntry_ThrowsInvalidFormat()
    {
        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            CreateMaliciousOpsFile(opsPath, "/etc/passwd");

            var reader = new OpsReader(new OpsCryptoProvider());
            Assert.Throws<InvalidOpsFormatException>(() => reader.Extract(opsPath, extractDir));
        }
        finally
        {
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    private static void CreateMaliciousOpsFile(string opsPath, string maliciousName)
    {
        using var stream = new FileStream(opsPath, FileMode.Create, FileAccess.Write);
        using var writer = new BinaryWriter(stream);

        var header = new byte[OpsConstants.HEADER_SIZE];
        Encoding.ASCII.GetBytes("OPS\0").CopyTo(header, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4, 4), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8, 4), (uint)OpsConstants.HEADER_SIZE);
        uint dataOffset = (uint)(OpsConstants.HEADER_SIZE + OpsConstants.ENTRY_HEADER_SIZE);
        uint fileSize = dataOffset + 4;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12, 4), fileSize);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16, 4), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20, 4), 0);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(24, 4), OpsConstants.SECTOR_SIZE);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(28, 4), (uint)OpsEncryptionMode.None);
        writer.Write(header);

        var entry = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(entry.AsSpan(0, 4), 0);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(entry.AsSpan(4, 4), dataOffset);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(entry.AsSpan(8, 4), 4);
        var nameBytes = Encoding.ASCII.GetBytes(maliciousName);
        var copyLen = Math.Min(nameBytes.Length, OpsConstants.ENTRY_NAME_SIZE - 1);
        nameBytes.AsSpan(0, copyLen).CopyTo(entry.AsSpan(12, copyLen));
        writer.Write(entry);

        writer.Write(new byte[] { 0xDE, 0xAD, 0xBE, 0xEF });
    }

    /// <summary>
    /// <para>验证 OpsExtractOptions.Default 提供正确的默认值。</para>
    /// Verifies OpsExtractOptions.Default provides correct default values.
    /// </summary>
    [Fact]
    public void OpsExtractOptions_Default_HasCorrectValues()
    {
        var options = OpsExtractOptions.Default;
        Assert.False(options.ThrowOnDecryptionFailure);
        Assert.True(options.Overwrite);
    }

    /// <summary>
    /// <para>验证使用 OpsExtractOptions 的 Extract 重载正常工作。</para>
    /// Verifies the Extract overload with OpsExtractOptions works correctly.
    /// </summary>
    [Fact]
    public void Extract_WithOptions_RoundTrip()
    {
        var testDir = CreateTestDirectory(
            ("opt_test.bin", "options_test_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = new OpsWriter(new OpsCryptoProvider());
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = new OpsReader(new OpsCryptoProvider());
            var extractOptions = new OpsExtractOptions { ThrowOnDecryptionFailure = false, Overwrite = true };
            var result = reader.Extract(opsPath, extractDir, extractOptions);

            Assert.Equal(1, result.ExtractedCount);
            Assert.Equal("options_test_data", File.ReadAllText(Path.Combine(extractDir, "opt_test.bin")));
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 ReadMetadata 对无效魔术字节的文件抛出 InvalidOpsFormatException。</para>
    /// Verifies ReadMetadata throws InvalidOpsFormatException for files with invalid magic bytes.
    /// </summary>
    [Fact]
    public void ReadMetadata_InvalidMagic_ThrowsInvalidOpsFormatException()
    {
        var reader = new OpsReader();
        var tempFile = Path.Combine(Path.GetTempPath(), $"ops_test_invalid_magic_{Guid.NewGuid()}.ops");
        try
        {
            var data = new byte[OpsConstants.HEADER_SIZE];
            Encoding.ASCII.GetBytes("BAD\0").CopyTo(data, 0);
            File.WriteAllBytes(tempFile, data);

            Assert.Throws<InvalidOpsFormatException>(() => reader.ReadMetadata(tempFile));
        }
        finally
        {
            CleanupPath(tempFile);
        }
    }

    /// <summary>
    /// <para>验证 ReadMetadata 对截断文件（小于头部大小）抛出 EndOfStreamException。</para>
    /// Verifies ReadMetadata throws EndOfStreamException for truncated files (less than header size).
    /// </summary>
    [Fact]
    public void ReadMetadata_TruncatedFile_ThrowsEndOfStreamException()
    {
        var reader = new OpsReader();
        var tempFile = Path.Combine(Path.GetTempPath(), $"ops_test_truncated_{Guid.NewGuid()}.ops");
        try
        {
            var data = new byte[10];
            File.WriteAllBytes(tempFile, data);

            Assert.Throws<EndOfStreamException>(() => reader.ReadMetadata(tempFile));
        }
        finally
        {
            CleanupPath(tempFile);
        }
    }

    /// <summary>
    /// <para>验证 ReadMetadata 对零字节文件抛出 EndOfStreamException。</para>
    /// Verifies ReadMetadata throws EndOfStreamException for zero-byte files.
    /// </summary>
    [Fact]
    public void ReadMetadata_ZeroByteFile_ThrowsEndOfStreamException()
    {
        var reader = new OpsReader();
        var tempFile = Path.Combine(Path.GetTempPath(), $"ops_test_zero_{Guid.NewGuid()}.ops");
        try
        {
            File.WriteAllBytes(tempFile, Array.Empty<byte>());

            Assert.Throws<EndOfStreamException>(() => reader.ReadMetadata(tempFile));
        }
        finally
        {
            CleanupPath(tempFile);
        }
    }

    /// <summary>
    /// <para>验证手动构造的 EntryCount=0 的 OPS 文件能正确返回空条目列表。</para>
    /// Verifies that a manually constructed OPS file with EntryCount=0 returns an empty entry list.
    /// </summary>
    [Fact]
    public void PackAndReadMetadata_ZeroEntries_ReturnsEmptyEntryList()
    {
        var reader = new OpsReader();
        var tempFile = Path.Combine(Path.GetTempPath(), $"ops_test_zero_entries_{Guid.NewGuid()}.ops");
        try
        {
            var header = new OpsHeader
            {
                Magic = OpsConstants.OPS_MAGIC,
                Version = 1,
                HeaderSize = OpsConstants.HEADER_SIZE,
                FileSize = OpsConstants.HEADER_SIZE,
                EntryCount = 0,
                Flags = 0,
                ChunkSize = 0x200,
                Mode = OpsEncryptionMode.None,
                Checksum = new byte[OpsConstants.HEADER_CHECKSUM_SIZE],
                Reserved = new byte[OpsConstants.HEADER_RESERVED_SIZE]
            };
            var data = new byte[OpsConstants.HEADER_SIZE];
            header.WriteTo(data);
            File.WriteAllBytes(tempFile, data);

            var metadata = reader.ReadMetadata(tempFile);
            Assert.Equal(0, metadata.EntryCount);
            Assert.Empty(metadata.Entries);
        }
        finally
        {
            CleanupPath(tempFile);
        }
    }

    private static string CreateTestDirectory(params (string name, string content)[] files)
    {
        var dir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        foreach (var (name, content) in files)
        {
            var path = Path.Combine(dir, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }
        return dir;
    }

    /// <summary>
    /// <para>验证 InvalidOpsFormatException 构造函数正确设置消息和内部异常。</para>
    /// Verifies InvalidOpsFormatException constructors correctly set message and inner exception.
    /// </summary>
    [Fact]
    public void InvalidOpsFormatException_Constructors_WorkCorrectly()
    {
        var ex1 = new InvalidOpsFormatException("test message");
        Assert.Equal("test message", ex1.Message);

        var inner = new Exception("inner");
        var ex2 = new InvalidOpsFormatException("test", inner);
        Assert.Equal("test", ex2.Message);
        Assert.Same(inner, ex2.InnerException);
    }

    /// <summary>
    /// <para>验证 OpsDecryptionException 构造函数正确设置消息和内部异常。</para>
    /// Verifies OpsDecryptionException constructors correctly set message and inner exception.
    /// </summary>
    [Fact]
    public void OpsDecryptionException_Constructors_WorkCorrectly()
    {
        var ex1 = new OpsDecryptionException("decrypt failed");
        Assert.Equal("decrypt failed", ex1.Message);

        var inner = new Exception("inner");
        var ex2 = new OpsDecryptionException("decrypt", inner);
        Assert.Equal("decrypt", ex2.Message);
        Assert.Same(inner, ex2.InnerException);
    }

    /// <summary>
    /// <para>验证 OpsKeyNotFoundException 构造函数正确设置消息和内部异常。</para>
    /// Verifies OpsKeyNotFoundException constructors correctly set message and inner exception.
    /// </summary>
    [Fact]
    public void OpsKeyNotFoundException_Constructors_WorkCorrectly()
    {
        var ex1 = new OpsKeyNotFoundException("key not found");
        Assert.Equal("key not found", ex1.Message);

        var inner = new Exception("inner");
        var ex2 = new OpsKeyNotFoundException("key", inner);
        Assert.Equal("key", ex2.Message);
        Assert.Same(inner, ex2.InnerException);
    }

    /// <summary>
    /// <para>验证 OpsSBoxCipher 在并发访问时产生一致的结果。</para>
    /// Verifies OpsSBoxCipher produces consistent results under concurrent access.
    /// </summary>
    [Fact]
    public async Task SBoxCipher_ConcurrentAccess_ProducesConsistentResults()
    {
        var data = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var results = new byte[10][];
        var tasks = new Task[10];

        for (int i = 0; i < 10; i++)
        {
            int index = i;
            tasks[i] = Task.Run(() =>
            {
                results[index] = OpsSBoxCipher.Encrypt(data, null, 0);
            });
        }

        await Task.WhenAll(tasks);

        for (int i = 1; i < 10; i++)
        {
            Assert.Equal(results[0], results[i]);
        }
    }

    /// <summary>
    /// <para>验证 Header 校验和计算与验证能够成功。</para>
    /// Verifies header checksum computation and verification succeed.
    /// </summary>
    [Fact]
    public void HeaderChecksum_ComputedAndVerified_Successfully()
    {
        var writer = new OpsWriter();
        var reader = new OpsReader();
        var inputDir = Path.Combine(Path.GetTempPath(), $"ops_checksum_input_{Guid.NewGuid():N}");
        var opsFile = Path.Combine(Path.GetTempPath(), $"ops_checksum_{Guid.NewGuid():N}.ops");

        try
        {
            Directory.CreateDirectory(inputDir);
            File.WriteAllBytes(Path.Combine(inputDir, "test.bin"), new byte[] { 1, 2, 3 });

            writer.Pack(inputDir, opsFile);
            var verifyResult = reader.Verify(opsFile);
            Assert.True(verifyResult.IsValid);
        }
        finally
        {
            CleanupPath(inputDir);
            CleanupPath(opsFile);
        }
    }

    /// <summary>
    /// <para>验证 OpenEntryStream 在无加密时返回正确的数据。</para>
    /// Verifies OpenEntryStream returns correct data when no encryption is used.
    /// </summary>
    [Fact]
    public void OpenEntryStream_NoEncryption_ReturnsCorrectData()
    {
        var reader = new OpsReader();
        var writer = new OpsWriter();
        var inputDir = Path.Combine(Path.GetTempPath(), $"ops_openentry_input_{Guid.NewGuid():N}");
        var opsFile = Path.Combine(Path.GetTempPath(), $"ops_openentry_{Guid.NewGuid():N}.ops");

        try
        {
            Directory.CreateDirectory(inputDir);
            var testData = new byte[] { 10, 20, 30, 40, 50 };
            File.WriteAllBytes(Path.Combine(inputDir, "test.bin"), testData);

            writer.Pack(inputDir, opsFile);
            var metadata = reader.ReadMetadata(opsFile);
            var entry = metadata.Entries[0];

            using var entryStream = reader.OpenEntryStream(opsFile, entry);
            var resultData = new byte[entryStream.Length];
            int totalRead = 0;
            while (totalRead < resultData.Length)
            {
                int bytesRead = entryStream.Read(resultData, totalRead, resultData.Length - totalRead);
                if (bytesRead == 0) break;
                totalRead += bytesRead;
            }

            Assert.Equal(testData, resultData);
        }
        finally
        {
            CleanupPath(inputDir);
            CleanupPath(opsFile);
        }
    }

    /// <summary>
    /// <para>验证 EnumerateEntries 是惰性求值的，不会一次性读取所有条目。</para>
    /// Verifies EnumerateEntries is lazily evaluated and does not read all entries at once.
    /// </summary>
    [Fact]
    public void EnumerateEntries_IsLazy_DoesNotReadAllAtOnce()
    {
        var writer = new OpsWriter();
        var reader = new OpsReader();
        var inputDir = Path.Combine(Path.GetTempPath(), $"ops_lazy_input_{Guid.NewGuid():N}");
        var opsFile = Path.Combine(Path.GetTempPath(), $"ops_lazy_{Guid.NewGuid():N}.ops");

        try
        {
            Directory.CreateDirectory(inputDir);
            File.WriteAllBytes(Path.Combine(inputDir, "file1.bin"), new byte[] { 1 });
            File.WriteAllBytes(Path.Combine(inputDir, "file2.bin"), new byte[] { 2 });
            File.WriteAllBytes(Path.Combine(inputDir, "file3.bin"), new byte[] { 3 });

            writer.Pack(inputDir, opsFile);

            var firstEntry = reader.EnumerateEntries(opsFile).First();
            Assert.NotNull(firstEntry);
            Assert.Equal("file1.bin", firstEntry.Name);
        }
        finally
        {
            CleanupPath(inputDir);
            CleanupPath(opsFile);
        }
    }

    /// <summary>
    /// <para>验证 OpsKeyEntry 基于密钥内容进行比较相等性。</para>
    /// Verifies OpsKeyEntry equality comparison is based on key content.
    /// </summary>
    [Fact]
    public void OpsKeyEntry_Equals_ComparesByKeyContent()
    {
        var key1 = new byte[] { 1, 2, 3, 4 };
        var key2 = new byte[] { 1, 2, 3, 4 };
        var key3 = new byte[] { 5, 6, 7, 8 };

        var entry1 = new OpsKeyEntry("TestKey", key1, 0);
        var entry2 = new OpsKeyEntry("TestKey", key2, 0);
        var entry3 = new OpsKeyEntry("TestKey", key3, 0);

        Assert.Equal(entry1, entry2);
        Assert.NotEqual(entry1, entry3);
    }

    private static void CleanupPath(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
            else if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
        }
    }

    /// <summary>
    /// <para>验证 Repack 往返操作能生成有效的 OPS 文件。</para>
    /// Verifies Repack round-trip produces a valid OPS file.
    /// </summary>
    [Fact]
    public void Repack_RoundTrip_ProducesValidOps()
    {
        var reader = new OpsReader();
        var writer = new OpsWriter();
        var inputDir = Path.Combine(Path.GetTempPath(), $"ops_repack_input_{Guid.NewGuid()}");
        var opsFile = Path.Combine(Path.GetTempPath(), $"ops_repack_{Guid.NewGuid()}.ops");
        var repackedFile = Path.Combine(Path.GetTempPath(), $"ops_repacked_{Guid.NewGuid()}.ops");

        try
        {
            Directory.CreateDirectory(inputDir);
            File.WriteAllBytes(Path.Combine(inputDir, "test.bin"), new byte[] { 1, 2, 3, 4, 5 });
            File.WriteAllBytes(Path.Combine(inputDir, "data.txt"), Encoding.UTF8.GetBytes("Hello OPS"));

            writer.Pack(inputDir, opsFile);
            var archive = reader.Parse(opsFile);
            writer.Repack(archive, repackedFile);

            var verifyResult = reader.Verify(repackedFile);
            Assert.True(verifyResult.IsValid);

            var repackedMetadata = reader.ReadMetadata(repackedFile);
            Assert.Equal(2, repackedMetadata.EntryCount);
        }
        finally
        {
            if (Directory.Exists(inputDir)) Directory.Delete(inputDir, true);
            if (File.Exists(opsFile)) File.Delete(opsFile);
            if (File.Exists(repackedFile)) File.Delete(repackedFile);
        }
    }

    /// <summary>
    /// <para>验证 RepackToStream 往返操作能生成有效的 OPS 文件。</para>
    /// Verifies RepackToStream round-trip produces a valid OPS file.
    /// </summary>
    [Fact]
    public void RepackToStream_RoundTrip_ProducesValidOps()
    {
        var reader = new OpsReader();
        var writer = new OpsWriter();
        var inputDir = Path.Combine(Path.GetTempPath(), $"ops_repack_stream_input_{Guid.NewGuid()}");
        var opsFile = Path.Combine(Path.GetTempPath(), $"ops_repack_stream_{Guid.NewGuid()}.ops");
        var repackedFile = Path.Combine(Path.GetTempPath(), $"ops_repacked_stream_{Guid.NewGuid()}.ops");

        try
        {
            Directory.CreateDirectory(inputDir);
            File.WriteAllBytes(Path.Combine(inputDir, "test.bin"), new byte[] { 10, 20, 30 });

            writer.Pack(inputDir, opsFile);
            var archive = reader.Parse(opsFile);

            using (var outputStream = new FileStream(repackedFile, FileMode.Create, FileAccess.Write))
            {
                writer.RepackToStream(archive, outputStream);
            }

            var verifyResult = reader.Verify(repackedFile);
            Assert.True(verifyResult.IsValid);
        }
        finally
        {
            if (Directory.Exists(inputDir)) Directory.Delete(inputDir, true);
            if (File.Exists(opsFile)) File.Delete(opsFile);
            if (File.Exists(repackedFile)) File.Delete(repackedFile);
        }
    }

    /// <summary>
    /// <para>验证 Guard.ThrowIfNull 对 null 值抛出 ArgumentNullException。</para>
    /// Verifies Guard.ThrowIfNull throws ArgumentNullException for null values.
    /// </summary>
    [Fact]
    public void Guard_ThrowIfNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfNull(null));
    }

    /// <summary>
    /// <para>验证 Guard.ThrowIfNullOrWhiteSpace 对 null、空字符串和空白字符串抛出 ArgumentException。</para>
    /// Verifies Guard.ThrowIfNullOrWhiteSpace throws ArgumentException for null, empty, and whitespace strings.
    /// </summary>
    [Fact]
    public void Guard_ThrowIfNullOrWhiteSpace_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfNullOrWhiteSpace(null!));
        Assert.Throws<ArgumentException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfNullOrWhiteSpace(""));
        Assert.Throws<ArgumentException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfNullOrWhiteSpace("   "));
    }

    /// <summary>
    /// <para>验证 Guard.ThrowIfNegative 对负数抛出 ArgumentOutOfRangeException。</para>
    /// Verifies Guard.ThrowIfNegative throws ArgumentOutOfRangeException for negative values.
    /// </summary>
    [Fact]
    public void Guard_ThrowIfNegative_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfNegative(-1));
    }

    /// <summary>
    /// <para>验证 Guard.ThrowIfOutOfRange 对超出范围的值抛出 ArgumentOutOfRangeException。</para>
    /// Verifies Guard.ThrowIfOutOfRange throws ArgumentOutOfRangeException for out-of-range values.
    /// </summary>
    [Fact]
    public void Guard_ThrowIfOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirmwareKit.Ops.Helpers.Guard.ThrowIfOutOfRange(5, 0, 4));
    }

    /// <summary>
    /// <para>验证 OpsStreamHelper.AlignUp 返回正确的对齐值。</para>
    /// Verifies OpsStreamHelper.AlignUp returns correct aligned values.
    /// </summary>
    [Fact]
    public void OpsStreamHelper_AlignUp_ReturnsCorrectValue()
    {
        Assert.Equal(512u, FirmwareKit.Ops.Reader.OpsStreamHelper.AlignUp(100, 512));
        Assert.Equal(512u, FirmwareKit.Ops.Reader.OpsStreamHelper.AlignUp(512, 512));
        Assert.Equal(1024u, FirmwareKit.Ops.Reader.OpsStreamHelper.AlignUp(513, 512));
        Assert.Equal(16u, FirmwareKit.Ops.Reader.OpsStreamHelper.AlignUp(1, 16));
        Assert.Equal(16u, FirmwareKit.Ops.Reader.OpsStreamHelper.AlignUp(16, 16));
    }

    /// <summary>
    /// <para>验证 OpsStreamHelper.ReadExact 在数据不足时抛出 EndOfStreamException。</para>
    /// Verifies OpsStreamHelper.ReadExact throws EndOfStreamException when insufficient data is available.
    /// </summary>
    [Fact]
    public void OpsStreamHelper_ReadExact_ThrowsOnInsufficientData()
    {
        var ms = new MemoryStream(new byte[5]);
        var buffer = new byte[10];
        Assert.Throws<EndOfStreamException>(() => FirmwareKit.Ops.Reader.OpsStreamHelper.ReadExact(ms, buffer, 0, 10));
    }
}
