namespace FirmwareKit.Ops.Reader;

/// <summary>
/// <para>提供OPS文件流操作的辅助方法，包括精确读取、对齐计算和扇区对齐。</para>
/// Provides helper methods for OPS file stream operations, including exact reading,
/// alignment calculation, and sector alignment.
/// </summary>
internal static class OpsStreamHelper
{
    /// <summary>
    /// <para>从流中精确读取指定数量的字节。如果流在读取完成前结束，则抛出 <see cref="EndOfStreamException"/>。</para>
    /// Reads exactly the specified number of bytes from the stream.
    /// Throws <see cref="EndOfStreamException"/> if the stream ends before all bytes are read.
    /// </summary>
    /// <param name="stream">
    /// <para>要读取的流。</para>
    /// The stream to read from.
    /// </param>
    /// <param name="buffer">
    /// <para>存储读取数据的缓冲区。</para>
    /// The buffer to store the read data.
    /// </param>
    /// <param name="offset">
    /// <para>缓冲区中开始写入的偏移量。</para>
    /// The offset in the buffer at which to begin writing.
    /// </param>
    /// <param name="count">
    /// <para>要读取的字节数。</para>
    /// The number of bytes to read.
    /// </param>
    /// <exception cref="EndOfStreamException">
    /// <para>流在读取指定字节数之前结束。</para>
    /// The stream ended before the specified number of bytes could be read.
    /// </exception>
    internal static void ReadExact(Stream stream, byte[] buffer, int offset, int count)
    {
        int totalRead = 0;
        while (totalRead < count)
        {
            int bytesRead = stream.Read(buffer, offset + totalRead, count - totalRead);
            if (bytesRead == 0)
                throw new EndOfStreamException($"Unexpected end of stream: expected {count} bytes, read {totalRead} bytes.");
            totalRead += bytesRead;
        }
    }

    /// <summary>
    /// <para>异步从流中精确读取指定数量的字节。如果流在读取完成前结束，则抛出 <see cref="EndOfStreamException"/>。</para>
    /// Asynchronously reads exactly the specified number of bytes from the stream.
    /// Throws <see cref="EndOfStreamException"/> if the stream ends before all bytes are read.
    /// </summary>
    /// <param name="stream">
    /// <para>要读取的流。</para>
    /// The stream to read from.
    /// </param>
    /// <param name="buffer">
    /// <para>存储读取数据的缓冲区。</para>
    /// The buffer to store the read data.
    /// </param>
    /// <param name="offset">
    /// <para>缓冲区中开始写入的偏移量。</para>
    /// The offset in the buffer at which to begin writing.
    /// </param>
    /// <param name="count">
    /// <para>要读取的字节数。</para>
    /// The number of bytes to read.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="EndOfStreamException">
    /// <para>流在读取指定字节数之前结束。</para>
    /// The stream ended before the specified number of bytes could be read.
    /// </exception>
    internal static async Task ReadExactAsync(Stream stream, byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
    {
        int totalRead = 0;
        while (totalRead < count)
        {
            int bytesRead = await stream.ReadAsync(buffer, offset + totalRead, count - totalRead, cancellationToken).ConfigureAwait(false);
            if (bytesRead == 0)
                throw new EndOfStreamException($"Unexpected end of stream: expected {count} bytes, read {totalRead} bytes.");
            totalRead += bytesRead;
        }
    }

    /// <summary>
    /// <para>将流位置对齐到指定扇区大小的下一个边界。</para>
    /// Aligns the stream position to the next boundary of the specified sector size.
    /// </summary>
    /// <param name="stream">
    /// <para>要对齐位置的流。</para>
    /// The stream whose position to align.
    /// </param>
    /// <param name="sectorSize">
    /// <para>扇区大小（字节）；为0时不执行任何操作。</para>
    /// The sector size in bytes; no operation is performed if zero.
    /// </param>
    internal static void AlignToSector(Stream stream, uint sectorSize)
    {
        if (sectorSize == 0)
            return;

        long remainder = stream.Position % sectorSize;
        if (remainder != 0)
        {
            long padding = sectorSize - remainder;
            stream.Position += padding;
        }
    }

    /// <summary>
    /// <para>将值向上对齐到指定对齐边界的下一个倍数。</para>
    /// Aligns a value up to the next multiple of the specified alignment.
    /// </summary>
    /// <param name="value">
    /// <para>要对齐的值。</para>
    /// The value to align.
    /// </param>
    /// <param name="alignment">
    /// <para>对齐边界大小；为0时返回原值。</para>
    /// The alignment boundary size; returns the original value if zero.
    /// </param>
    /// <returns>
    /// <para>对齐后的值。</para>
    /// The aligned value.
    /// </returns>
    internal static uint AlignUp(uint value, uint alignment)
    {
        if (alignment == 0)
            return value;
        return (value + alignment - 1) / alignment * alignment;
    }
}
