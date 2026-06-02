namespace FirmwareKit.Ops.Models;

/// <summary>
/// <para>表示一个加密密钥条目，包含关联的名称、密钥数据和索引位置。</para>
/// Represents an encryption key entry with an associated name, key data, and index position.
/// </summary>
/// <param name="Name">
/// <para>密钥条目的描述名称。</para>
/// The descriptive name of the key entry.
/// </param>
/// <param name="Key">
/// <para>包含加密密钥数据的字节数组。</para>
/// The byte array containing the encryption key data.
/// </param>
/// <param name="Index">
/// <para>此密钥在密钥表中的从零开始的索引位置。</para>
/// The zero-based index position of this key in the key table.
/// </param>
public sealed record OpsKeyEntry(string Name, byte[] Key, int Index)
{
    /// <summary>
    /// <para>基于内容比较两个密钥条目是否相等，对字节数组进行逐字节比较而非引用比较。</para>
    /// Compares two key entries for equality based on content, performing a byte-by-byte
    /// comparison of the key data rather than reference equality.
    /// </summary>
    /// <param name="other">
    /// <para>要比较的另一个密钥条目。</para>
    /// The other key entry to compare with.
    /// </param>
    /// <returns>
    /// <para>如果名称、索引相同且密钥数据内容一致，则返回 true；否则返回 false。</para>
    /// true if the name, index are equal and the key data content matches; otherwise, false.
    /// </returns>
    public bool Equals(OpsKeyEntry? other) =>
        other is not null &&
        Name == other.Name &&
        Index == other.Index &&
        Key.AsSpan().SequenceEqual(other.Key.AsSpan());

    /// <summary>
    /// <para>基于名称和索引计算哈希码。</para>
    /// Computes a hash code based on the name and index.
    /// </summary>
    /// <returns>
    /// <para>基于名称和索引组合的哈希码。</para>
    /// A hash code combined from the name and index.
    /// </returns>
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + (Name?.GetHashCode() ?? 0);
            hash = hash * 31 + Index.GetHashCode();
            return hash;
        }
    }
}
