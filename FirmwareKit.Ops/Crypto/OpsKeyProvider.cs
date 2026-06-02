using FirmwareKit.Ops.Helpers;
using FirmwareKit.Ops.Models;

namespace FirmwareKit.Ops.Crypto;

/// <summary>
/// <para>提供OnePlus固件文件使用的所有已知OPS解密密钥的静态表及其描述名称。
/// 密钥来源于OnePlus OPS解密参考实现。</para>
/// Provides a static table of all known OPS decryption keys used by OnePlus firmware files,
/// along with their descriptive names. Keys are sourced from the OnePlus OPS decryption
/// reference implementation.
/// </summary>
public static class OpsKeyProvider
{
    private static readonly byte[][] Keys = new byte[][]
    {
        new byte[]
        {
            0xD1, 0xB5, 0xE3, 0x9E, 0x5E, 0xEA, 0x04, 0x96,
            0x67, 0x1D, 0xD5, 0xAB, 0xD2, 0xAF, 0xCB, 0xAF
        },
        new byte[]
        {
            0x60, 0x8A, 0x3F, 0x2D, 0x68, 0x6B, 0xD4, 0x23,
            0x51, 0x0C, 0xD0, 0x95, 0xBB, 0x40, 0xE9, 0x76,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x0A, 0x00
        },
        new byte[]
        {
            0xAA, 0x69, 0x82, 0x9E, 0x5D, 0xDE, 0xB1, 0x3D,
            0x30, 0xBB, 0x81, 0xA3, 0x46, 0x65, 0xA3, 0xE1,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x0A, 0x00
        },
        new byte[]
        {
            0xC4, 0x5D, 0x05, 0x71, 0x99, 0xDD, 0xBB, 0xEE,
            0x29, 0xA1, 0x6D, 0xC7, 0xAD, 0xBF, 0xA4, 0x3F,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x0A, 0x00
        }
    };

    private static readonly string[] KeyNames = new string[]
    {
        "MainKey",
        "MBox5 (guacamoles_31_O.09_190820)",
        "MBox6 (instantnoodlev_15_O.07_201103)",
        "MBox4 (guacamolet_21_O.08_190502)"
    };

    /// <summary>
    /// <para>获取提供程序中可用解密密钥的数量。</para>
    /// Gets the number of available decryption keys in the provider.
    /// </summary>
    public static int KeyCount => Keys.Length;

    /// <summary>
    /// <para>以只读列表形式返回所有已知的OPS解密密钥。</para>
    /// Returns all known OPS decryption keys as a read-only list.
    /// </summary>
    /// <returns>
    /// <para>包含所有已知解密密钥字节数组的只读列表。</para>
    /// A read-only list containing all known decryption key byte arrays.
    /// </returns>
    public static IReadOnlyList<byte[]> GetAllKeys()
    {
        var copy = new byte[Keys.Length][];
        for (int i = 0; i < Keys.Length; i++)
        {
            copy[i] = new byte[Keys[i].Length];
            Array.Copy(Keys[i], copy[i], Keys[i].Length);
        }

        return Array.AsReadOnly(copy);
    }

    /// <summary>
    /// <para>返回指定索引处的解密密钥。</para>
    /// Returns the decryption key at the specified index.
    /// </summary>
    /// <param name="index">
    /// <para>要检索的密钥的从零开始的索引。</para>
    /// The zero-based index of the key to retrieve.
    /// </param>
    /// <returns>
    /// <para>包含解密密钥的字节数组。</para>
    /// A byte array containing the decryption key.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para>当<paramref name="index"/>小于0或大于等于<see cref="KeyCount"/>时抛出。</para>
    /// Thrown when <paramref name="index"/> is less than 0 or greater than or equal to <see cref="KeyCount"/>.
    /// </exception>
    public static byte[] GetKey(int index)
    {
        Guard.ThrowIfOutOfRange(index, 0, Keys.Length - 1, nameof(index));

        var copy = new byte[Keys[index].Length];
        Array.Copy(Keys[index], copy, Keys[index].Length);
        return copy;
    }

    /// <summary>
    /// <para>获取指定索引处密钥的描述名称。</para>
    /// Gets the descriptive name of the key at the specified index.
    /// </summary>
    /// <param name="index">
    /// <para>密钥的从零开始的索引。</para>
    /// The zero-based index of the key.
    /// </param>
    /// <returns>
    /// <para>密钥的描述名称。</para>
    /// A descriptive name for the key.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para>当<paramref name="index"/>小于0或大于等于<see cref="KeyCount"/>时抛出。</para>
    /// Thrown when <paramref name="index"/> is less than 0 or greater than or equal to <see cref="KeyCount"/>.
    /// </exception>
    public static string GetKeyName(int index)
    {
        Guard.ThrowIfOutOfRange(index, 0, KeyNames.Length - 1, nameof(index));

        return KeyNames[index];
    }

    /// <summary>
    /// <para>以<see cref="OpsKeyEntry"/>记录的只读列表形式返回所有已知的OPS解密密钥，
    /// 每条记录包含密钥索引、原始密钥字节和描述名称。</para>
    /// Returns all known OPS decryption keys as a read-only list of <see cref="OpsKeyEntry"/> records,
    /// each containing the key index, raw key bytes, and descriptive name.
    /// </summary>
    /// <returns>
    /// <para>表示所有已知密钥的<see cref="OpsKeyEntry"/>实例的只读列表。</para>
    /// A read-only list of <see cref="OpsKeyEntry"/> instances representing all known keys.
    /// </returns>
    public static IReadOnlyList<OpsKeyEntry> GetAllKeyEntries()
    {
        var entries = new OpsKeyEntry[Keys.Length];
        for (int i = 0; i < Keys.Length; i++)
        {
            var keyCopy = new byte[Keys[i].Length];
            Array.Copy(Keys[i], keyCopy, Keys[i].Length);
            entries[i] = new OpsKeyEntry(KeyNames[i], keyCopy, i);
        }

        return Array.AsReadOnly(entries);
    }
}
