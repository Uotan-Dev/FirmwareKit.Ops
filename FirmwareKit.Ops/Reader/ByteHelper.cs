namespace FirmwareKit.Ops.Reader;

/// <summary>
/// <para>提供字节序列的通用辅助方法。</para>
/// Provides common helper methods for byte sequences.
/// </summary>
internal static class ByteHelper
{
    /// <summary>
    /// <para>检查字节数组是否以指定的字节序列开头。</para>
    /// Checks whether a byte array starts with the specified byte sequence.
    /// </summary>
    internal static bool StartsWith(byte[] data, params byte[] prefix)
    {
        if (data.Length < prefix.Length)
            return false;

        for (int i = 0; i < prefix.Length; i++)
        {
            if (data[i] != prefix[i])
                return false;
        }

        return true;
    }

    /// <summary>
    /// <para>检查字节数组的前N个字节是否全部为零。</para>
    /// Checks whether the first N bytes of a byte array are all zeros.
    /// </summary>
    internal static bool IsZeroBlock(byte[] data, int length)
    {
        for (int i = 0; i < length; i++)
        {
            if (data[i] != 0)
                return false;
        }

        return true;
    }

    /// <summary>
    /// <para>检查字节数组的前N个字节是否主要为可打印ASCII字符。</para>
    /// Checks whether the first N bytes of a byte array are primarily printable ASCII characters.
    /// </summary>
    internal static bool IsPrintableAscii(byte[] data, int length)
    {
        if (length < 4)
            return false;

        int printable = 0;
        int zeroCount = 0;
        for (int i = 0; i < length; i++)
        {
            byte b = data[i];
            if ((b >= 0x20 && b <= 0x7E) || b == 0x0A || b == 0x0D || b == 0x09)
                printable++;
            else if (b == 0)
                zeroCount++;
        }

        return (printable + zeroCount >= length * 3 / 4) && printable > 0;
    }

    /// <summary>
    /// <para>已知的固件文件签名列表，用于验证解密结果的有效性。</para>
    /// Known firmware file signatures used to validate decryption results.
    /// </summary>
    internal static readonly byte[][] KnownFileSignatures = new byte[][]
    {
        new byte[] { 0xED, 0x26, 0xFF, 0x3A },  // Android sparse image
        new byte[] { 0x1F, 0x8B },                // gzip
        new byte[] { 0x07, 0x07, 0x01 },          // cpio
        new byte[] { 0x53, 0xEF },                // ext2/3/4
        new byte[] { 0x7F, 0x45, 0x4C, 0x46 },   // ELF
        new byte[] { 0x89, 0x50, 0x4E, 0x47 },   // PNG
        new byte[] { 0xFF, 0xD8, 0xFF },          // JPEG
        new byte[] { 0x42, 0x4D },                // BMP
        new byte[] { 0x50, 0x4B, 0x03, 0x04 },   // ZIP/PK
        new byte[] { 0x52, 0x61, 0x72, 0x21 }    // RAR
    };

    /// <summary>
    /// <para>检查数据是否以已知的固件文件签名开头。</para>
    /// Checks whether the data starts with a known firmware file signature.
    /// </summary>
    internal static bool HasKnownSignature(byte[] data)
    {
        if (data.Length < 4)
            return false;

        foreach (var sig in KnownFileSignatures)
        {
            if (StartsWith(data, sig))
                return true;
        }

        return false;
    }

    /// <summary>
    /// <para>检查数据的前4个字节是否为可打印ASCII字符（可能是文本文件头部）。</para>
    /// Checks whether the first 4 bytes of data are printable ASCII characters (possible text file header).
    /// </summary>
    internal static bool HasPrintableHeader(byte[] data)
    {
        if (data.Length < 4)
            return false;

        return (data[0] >= 0x20 && data[0] <= 0x7E) &&
               (data[1] >= 0x20 && data[1] <= 0x7E) &&
               (data[2] >= 0x20 && data[2] <= 0x7E) &&
               (data[3] >= 0x20 && data[3] <= 0x7E);
    }
}
