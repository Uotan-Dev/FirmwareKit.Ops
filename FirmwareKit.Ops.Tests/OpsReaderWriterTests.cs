using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Models;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>OpsReader 和 OpsWriter 的集成测试，验证打包和提取的往返一致性。</para>
/// Integration tests for OpsReader and OpsWriter, verifying round-trip consistency of pack and extract operations.
/// </summary>
public class OpsReaderWriterTests
{
    /// <summary>
    /// <para>验证无加密模式下打包后提取能还原所有文件。</para>
    /// Verifies that packing and then extracting with no encryption restores all files.
    /// </summary>
    [Fact]
    public void PackAndExtract_NoEncryption_RoundTrip()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_data"),
            ("system.img", "system_data_1234")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            Assert.True(File.Exists(opsPath));

            var reader = CreateReader();
            reader.Extract(opsPath, extractDir);

            Assert.True(Directory.Exists(extractDir));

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
    /// <para>验证无加密模式下打包后读取元数据返回正确的信息。</para>
    /// Verifies that reading metadata after packing with no encryption returns correct information.
    /// </summary>
    [Fact]
    public void PackAndReadMetadata_NoEncryption_ReturnsCorrectInfo()
    {
        var testDir = CreateTestDirectory(
            ("kernel.img", "kernel_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            var metadata = reader.ReadMetadata(opsPath);

            Assert.True(metadata.Header.IsValid);
            Assert.Equal(OpsEncryptionMode.None, metadata.EncryptionMode);
            Assert.True(metadata.Header.EntryCount > 0);
            Assert.True(metadata.FileSize > 0);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证无加密模式下打包后解析返回所有条目。</para>
    /// Verifies that parsing after packing with no encryption returns all entries.
    /// </summary>
    [Fact]
    public void PackAndParse_NoEncryption_ReturnsAllEntries()
    {
        var testDir = CreateTestDirectory(
            ("file1.bin", "aaa"),
            ("file2.bin", "bbb"),
            ("file3.bin", "ccc")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            var archive = reader.Parse(opsPath);

            Assert.True(archive.Header.IsValid);
            Assert.Equal(3, archive.Entries.Count);
            Assert.Equal(3, archive.ExtractedFiles.Count);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 SBox 加密模式下打包后提取能还原所有文件。</para>
    /// Verifies that packing and then extracting with SBox encryption restores all files.
    /// </summary>
    [Fact]
    public void PackAndExtract_SBoxEncryption_RoundTrip()
    {
        var testDir = CreateTestDirectory(
            ("radio.img", "radio_firmware_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.SBox };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            reader.Extract(opsPath, extractDir);

            var original = File.ReadAllText(Path.Combine(testDir, "radio.img"));
            var extracted = File.ReadAllText(Path.Combine(extractDir, "radio.img"));
            Assert.Equal(original, extracted);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 AES-ECB 加密模式下打包后提取能还原所有文件。</para>
    /// Verifies that packing and then extracting with AES-ECB encryption restores all files.
    /// </summary>
    [Fact]
    public void PackAndExtract_AesEcbEncryption_RoundTrip()
    {
        var testDir = CreateTestDirectory(
            ("recovery.img", "recovery_data_xyz")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");
        var extractDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.AesEcb, KeyIndex = 0 };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            reader.Extract(opsPath, extractDir);

            var original = File.ReadAllText(Path.Combine(testDir, "recovery.img"));
            var extracted = File.ReadAllText(Path.Combine(extractDir, "recovery.img"));
            Assert.Equal(original, extracted);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(extractDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 AES-ECB 加密模式下 DetectKey 能找到正确的密钥。</para>
    /// Verifies that DetectKey finds the correct key for AES-ECB encrypted data.
    /// </summary>
    [Fact]
    public void DetectKey_AesEcbEncryption_FindsCorrectKey()
    {
        var testDir = CreateTestDirectory(
            ("secure.img", "secure_payload_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.AesEcb, KeyIndex = 0 };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            var result = reader.DetectKey(opsPath);

            Assert.True(result.Found, $"DetectKey failed. Found={result.Found}, KeyIndex={result.KeyIndex}, KeyName={result.KeyName}");
            Assert.Equal(0, result.KeyIndex);
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 SBox 加密模式下 DetectKey 能通过扩展变体搜索找到密钥。</para>
    /// Verifies that DetectKey finds the key for SBox-encrypted data via extended variant search.
    /// </summary>
    [Fact]
    public void DetectKey_SBoxEncryption_FindsVariant()
    {
        var testDir = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);
        var testData = new byte[2048];
        for (int i = 0; i < testData.Length; i++)
        {
            if (i % 64 == 0)
                testData[i] = (byte)(i & 0xFF);
            else if (i % 8 == 0)
                testData[i] = (byte)'A';
            else
                testData[i] = 0x00;
        }
        File.WriteAllBytes(Path.Combine(testDir, "radio.img"), testData);

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.SBox };
            writer.Pack(testDir, opsPath, options);

            var reader = CreateReader();
            var result = reader.DetectKey(opsPath);

            Assert.True(result.Found, $"SBox DetectKey failed. Found={result.Found}, KeyName={result.KeyName}");
        }
        finally
        {
            CleanupPath(testDir);
            CleanupPath(opsPath);
        }
    }

    /// <summary>
    /// <para>验证 OpsKeyDetector 的扩展变体搜索能找到正确的 SBox 变体。</para>
    /// Verifies that OpsKeyDetector extended variant search can find the correct SBox variant.
    /// </summary>
    [Fact]
    public void KeyDetector_ExtendedVariantSearch_FindsCorrectSBoxVariant()
    {
        // 创建一些看起来像固件的数据（包含很多零字节和可打印字符）
        var testData = new byte[2048];

        for (int i = 0; i < testData.Length; i++)
        {
            if (i % 64 == 0)
                testData[i] = (byte)(i & 0xFF);
            else if (i % 8 == 0)
                testData[i] = (byte)'A';
            else
                testData[i] = 0x00;
        }

        // 使用任意变体进行加密（比如 variant 42）
        var encrypted = OpsSBoxCipher.Encrypt(testData, null, 42);

        // 密钥检测应该能通过变体搜索找到 variant 42
        var result = OpsKeyDetector.DetectSBoxKey(encrypted);

        Assert.True(result.Found, $"Extended variant search failed. Found={result.Found}");

        // 解密验证
        var decrypted = OpsSBoxCipher.Decrypt(encrypted, null, result.KeyIndex);

        Assert.Equal(testData, decrypted);
    }

    /// <summary>
    /// <para>验证 Shannon 熵验证能正确识别有效固件数据和随机加密数据。</para>
    /// Verifies that Shannon entropy validation correctly identifies valid firmware data vs random encrypted data.
    /// </summary>
    [Fact]
    public void EntropyValidation_ValidFirmware_ReturnsTrue()
    {
        var sparseData = new byte[256];
        sparseData[0] = 0xED;
        sparseData[1] = 0x26;
        sparseData[2] = 0xFF;
        sparseData[3] = 0x3A;
        Assert.True(OpsKeyDetector.ValidateByEntropy(sparseData));

        var zeroData = new byte[256];
        Assert.True(OpsKeyDetector.ValidateByEntropy(zeroData));

        var randomData = new byte[256];
        Random.Shared.NextBytes(randomData);
        Assert.False(OpsKeyDetector.ValidateByEntropy(randomData));
    }

    /// <summary>
    /// <para>验证 OpsKeyDetector 的截断密钥检测能正确处理 MBox 长密钥。</para>
    /// Verifies that OpsKeyDetector truncated key detection correctly handles MBox long keys.
    /// </summary>
    [Fact]
    public void KeyDetector_TruncatedKey_WorksForValidAesKeySizes()
    {
        var key16 = OpsKeyProvider.GetKey(0);
        Assert.Equal(16, key16.Length);

        var plainData = new byte[32];
        Array.Copy(Encoding.UTF8.GetBytes("test_header_data_16"), plainData, 16);

        using var aes = System.Security.Cryptography.Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        aes.Key = key16;
        using var encryptor = aes.CreateEncryptor();
        var encrypted = encryptor.TransformFinalBlock(plainData, 0, plainData.Length);

        var result = OpsKeyDetector.DetectAesEcbKey(encrypted);
        Assert.True(result.Found, $"AES key detection with truncated keys failed. Found={result.Found}");
    }

    /// <summary>
    /// <para>验证 PackToStream 方法能将 OPS 固件包写入流中。</para>
    /// Verifies that PackToStream can write an OPS firmware package to a stream.
    /// </summary>
    [Fact]
    public void PackToStream_NoEncryption_ProducesValidOps()
    {
        var testDir = CreateTestDirectory(
            ("boot.img", "boot_stream_data")
        );

        var opsPath = Path.Combine(Path.GetTempPath(), $"OpsTest_{Guid.NewGuid():N}.ops");

        try
        {
            var writer = CreateWriter();
            var options = new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None };

            using (var stream = new FileStream(opsPath, FileMode.Create, FileAccess.Write))
            {
                writer.PackToStream(stream, testDir, options);
            }

            Assert.True(File.Exists(opsPath));

            var reader = CreateReader();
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

    private static OpsReader CreateReader()
    {
        return new OpsReader(new OpsCryptoProvider());
    }

    private static OpsWriter CreateWriter()
    {
        return new OpsWriter(new OpsCryptoProvider());
    }
}
