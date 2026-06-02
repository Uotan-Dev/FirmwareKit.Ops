using FirmwareKit.Ops.Crypto;
using Xunit;

namespace FirmwareKit.Ops.Tests;

/// <summary>
/// <para>OpsKeyProvider 类的单元测试。</para>
/// Unit tests for the OpsKeyProvider class.
/// </summary>
public class OpsKeyProviderTests
{
    /// <summary>
    /// <para>验证 KeyCount 属性返回预期值 4。</para>
    /// Verifies that the KeyCount property returns the expected value of 4.
    /// </summary>
    [Fact]
    public void KeyCount_ReturnsExpectedValue()
    {
        Assert.Equal(4, OpsKeyProvider.KeyCount);
    }

    /// <summary>
    /// <para>验证使用有效索引获取密钥返回非空字节数组。</para>
    /// Verifies that getting a key with a valid index returns a non-null byte array.
    /// </summary>
    [Fact]
    public void GetKey_ValidIndex_ReturnsKey()
    {
        var key = OpsKeyProvider.GetKey(0);

        Assert.NotNull(key);
        Assert.True(key.Length > 0);
    }

    /// <summary>
    /// <para>验证使用无效索引获取密钥抛出 ArgumentOutOfRangeException。</para>
    /// Verifies that getting a key with an invalid index throws ArgumentOutOfRangeException.
    /// </summary>
    [Fact]
    public void GetKey_InvalidIndex_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OpsKeyProvider.GetKey(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => OpsKeyProvider.GetKey(OpsKeyProvider.KeyCount));
    }

    /// <summary>
    /// <para>验证使用有效索引获取密钥名称返回非空字符串。</para>
    /// Verifies that getting a key name with a valid index returns a non-empty string.
    /// </summary>
    [Fact]
    public void GetKeyName_ValidIndex_ReturnsName()
    {
        var name = OpsKeyProvider.GetKeyName(0);

        Assert.False(string.IsNullOrEmpty(name));
        Assert.Equal("MainKey", name);
    }

    /// <summary>
    /// <para>验证 GetAllKeys 返回正确数量的密钥。</para>
    /// Verifies that GetAllKeys returns the correct number of keys.
    /// </summary>
    [Fact]
    public void GetAllKeys_ReturnsCorrectCount()
    {
        var keys = OpsKeyProvider.GetAllKeys();

        Assert.Equal(OpsKeyProvider.KeyCount, keys.Count);
    }

    /// <summary>
    /// <para>验证 GetAllKeyEntries 返回正确数量的密钥条目。</para>
    /// Verifies that GetAllKeyEntries returns the correct number of key entries.
    /// </summary>
    [Fact]
    public void GetAllKeyEntries_ReturnsCorrectCount()
    {
        var entries = OpsKeyProvider.GetAllKeyEntries();

        Assert.Equal(OpsKeyProvider.KeyCount, entries.Count);

        for (int i = 0; i < entries.Count; i++)
        {
            Assert.Equal(i, entries[i].Index);
            Assert.False(string.IsNullOrEmpty(entries[i].Name));
            Assert.NotNull(entries[i].Key);
        }
    }
}
