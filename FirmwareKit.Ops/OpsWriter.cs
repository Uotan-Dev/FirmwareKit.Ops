using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Diagnostics;
using FirmwareKit.Ops.Helpers;
using FirmwareKit.Ops.Models;
using FirmwareKit.Ops.Reader;

namespace FirmwareKit.Ops;

/// <summary>
/// <para>OPS 固件包写入器，提供打包和重新打包功能。
/// 遵循形式A（固件包读写器）API设计规范。</para>
/// OPS firmware package writer that provides pack and repack functionality.
/// Follows Form A (Firmware Package Reader/Writer) API design specification.
/// </summary>
/// <remarks>
/// <para>此类是无状态的，不需要释放资源。通过构造函数注入加密提供者，实现依赖反转。</para>
/// This class is stateless and does not require disposal. It implements dependency inversion through constructor injection of the crypto provider.
/// </remarks>
public class OpsWriter
{
    private readonly IOpsCryptoProvider _cryptoProvider;
    private readonly IOpsLogger _logger;

    private const int DefaultBufferSize = 81920;

    /// <summary>
    /// <para>使用指定的加密提供者和可选的日志记录器初始化 <see cref="OpsWriter"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsWriter"/> class with the specified crypto provider and optional logger.
    /// </summary>
    /// <param name="cryptoProvider">
    /// <para>加密解密服务提供者；如果为null，则使用默认的 <see cref="OpsCryptoProvider"/>。</para>
    /// The crypto provider for encryption and decryption operations; defaults to <see cref="OpsCryptoProvider"/> if null.
    /// </param>
    /// <param name="logger">
    /// <para>可选的日志记录器；如果为null，则使用 NullOpsLogger。</para>
    /// Optional logger; defaults to NullOpsLogger if not provided.
    /// </param>
    public OpsWriter(IOpsCryptoProvider? cryptoProvider = null, IOpsLogger? logger = null)
    {
        _cryptoProvider = cryptoProvider ?? new OpsCryptoProvider();
        _logger = logger ?? NullOpsLogger.Instance;
    }

    /// <summary>
    /// <para>将指定目录的文件打包为 OPS 固件包，支持递归子目录。</para>
    /// Packs files from the specified directory into an OPS firmware package, with recursive subdirectory support.
    /// </summary>
    /// <param name="inputDir">
    /// <para>包含要打包文件的输入目录路径。</para>
    /// The input directory path containing files to pack.
    /// </param>
    /// <param name="outputPath">
    /// <para>输出的 OPS 固件包文件路径。</para>
    /// The output path for the OPS firmware package file.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="inputDir"/> 或 <paramref name="outputPath"/> 为 null。</para>
    /// <paramref name="inputDir"/> or <paramref name="outputPath"/> is null.
    /// </exception>
    /// <exception cref="DirectoryNotFoundException">
    /// <para>输入目录不存在。</para>
    /// The input directory does not exist.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <para>输入目录中未找到任何文件。</para>
    /// No files found in the input directory.
    /// </exception>
    public void Pack(string inputDir, string outputPath, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null)
    {
        Guard.ThrowIfNull(inputDir);
        Guard.ThrowIfNull(outputPath);

        if (!Directory.Exists(inputDir))
            throw new DirectoryNotFoundException($"Input directory not found: {inputDir}");

        options ??= new OpsPackOptions();

        _logger.Information($"Packing {inputDir} to {outputPath}");

        var entries = CollectEntries(inputDir);
        if (entries.Count == 0)
        {
            throw new ArgumentException($"No files found in input directory: {inputDir}", nameof(inputDir));
        }

        using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.SequentialScan);
        PackEntriesToStream(stream, entries, options, progress);

        _logger.Information($"Packed {entries.Count} entries to {outputPath}");
    }

    /// <summary>
    /// <para>异步将指定目录的文件打包为 OPS 固件包，支持递归子目录。</para>
    /// Asynchronously packs files from the specified directory into an OPS firmware package, with recursive subdirectory support.
    /// </summary>
    /// <param name="inputDir">
    /// <para>包含要打包文件的输入目录路径。</para>
    /// The input directory path containing files to pack.
    /// </param>
    /// <param name="outputPath">
    /// <para>输出的 OPS 固件包文件路径。</para>
    /// The output path for the OPS firmware package file.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="inputDir"/> 或 <paramref name="outputPath"/> 为 null。</para>
    /// <paramref name="inputDir"/> or <paramref name="outputPath"/> is null.
    /// </exception>
    /// <exception cref="DirectoryNotFoundException">
    /// <para>输入目录不存在。</para>
    /// The input directory does not exist.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <para>输入目录中未找到任何文件。</para>
    /// No files found in the input directory.
    /// </exception>
    public async Task PackAsync(string inputDir, string outputPath, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(inputDir);
        Guard.ThrowIfNull(outputPath);

        if (!Directory.Exists(inputDir))
            throw new DirectoryNotFoundException($"Input directory not found: {inputDir}");

        options ??= new OpsPackOptions();

        _logger.Information($"Packing {inputDir} to {outputPath}");

        var entries = await CollectEntriesAsync(inputDir, cancellationToken).ConfigureAwait(false);
        if (entries.Count == 0)
        {
            throw new ArgumentException($"No files found in input directory: {inputDir}", nameof(inputDir));
        }

        using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await PackEntriesToStreamAsync(stream, entries, options, progress, cancellationToken).ConfigureAwait(false);

        _logger.Information($"Packed {entries.Count} entries to {outputPath}");
    }

    /// <summary>
    /// <para>将指定目录的文件打包到输出流中，支持递归子目录。不接管输出流的所有权，调用方负责释放流。</para>
    /// Packs files from the specified directory into an output stream, with recursive subdirectory support.
    /// Does not take ownership of the output stream; the caller is responsible for disposing it.
    /// </summary>
    /// <param name="outputStream">
    /// <para>要写入 OPS 固件包数据的目标流。</para>
    /// The target stream to write the OPS firmware package data to.
    /// </param>
    /// <param name="inputDir">
    /// <para>包含要打包文件的输入目录路径。</para>
    /// The input directory path containing files to pack.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="outputStream"/> 或 <paramref name="inputDir"/> 为 null。</para>
    /// <paramref name="outputStream"/> or <paramref name="inputDir"/> is null.
    /// </exception>
    /// <exception cref="DirectoryNotFoundException">
    /// <para>输入目录不存在。</para>
    /// The input directory does not exist.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <para>输入目录中未找到任何文件。</para>
    /// No files found in the input directory.
    /// </exception>
    public void PackToStream(Stream outputStream, string inputDir, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null)
    {
        Guard.ThrowIfNull(outputStream);
        Guard.ThrowIfNull(inputDir);

        if (!Directory.Exists(inputDir))
            throw new DirectoryNotFoundException($"Input directory not found: {inputDir}");

        options ??= new OpsPackOptions();

        _logger.Information($"Packing {inputDir} to stream");

        var entries = CollectEntries(inputDir);
        if (entries.Count == 0)
        {
            throw new ArgumentException($"No files found in input directory: {inputDir}", nameof(inputDir));
        }

        PackEntriesToStream(outputStream, entries, options, progress);

        _logger.Information($"Packed {entries.Count} entries to stream");
    }

    /// <summary>
    /// <para>异步将指定目录的文件打包到输出流中，支持递归子目录。不接管输出流的所有权，调用方负责释放流。</para>
    /// Asynchronously packs files from the specified directory into an output stream, with recursive subdirectory support.
    /// Does not take ownership of the output stream; the caller is responsible for disposing it.
    /// </summary>
    /// <param name="outputStream">
    /// <para>要写入 OPS 固件包数据的目标流。</para>
    /// The target stream to write the OPS firmware package data to.
    /// </param>
    /// <param name="inputDir">
    /// <para>包含要打包文件的输入目录路径。</para>
    /// The input directory path containing files to pack.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="outputStream"/> 或 <paramref name="inputDir"/> 为 null。</para>
    /// <paramref name="outputStream"/> or <paramref name="inputDir"/> is null.
    /// </exception>
    /// <exception cref="DirectoryNotFoundException">
    /// <para>输入目录不存在。</para>
    /// The input directory does not exist.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <para>输入目录中未找到任何文件。</para>
    /// No files found in the input directory.
    /// </exception>
    public async Task PackToStreamAsync(Stream outputStream, string inputDir, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(outputStream);
        Guard.ThrowIfNull(inputDir);

        if (!Directory.Exists(inputDir))
            throw new DirectoryNotFoundException($"Input directory not found: {inputDir}");

        options ??= new OpsPackOptions();

        _logger.Information($"Packing {inputDir} to stream");

        var entries = await CollectEntriesAsync(inputDir, cancellationToken).ConfigureAwait(false);
        if (entries.Count == 0)
        {
            throw new ArgumentException($"No files found in input directory: {inputDir}", nameof(inputDir));
        }

        await PackEntriesToStreamAsync(outputStream, entries, options, progress, cancellationToken).ConfigureAwait(false);

        _logger.Information($"Packed {entries.Count} entries to stream");
    }

    /// <summary>
    /// <para>将已解析的OPS固件包重新打包为新的OPS文件。
    /// 支持修改打包选项（如加密模式、块大小等）后重新打包。</para>
    /// Repacks a parsed OPS firmware package into a new OPS file.
    /// Supports modifying pack options (such as encryption mode, chunk size, etc.) before repacking.
    /// </summary>
    /// <param name="archive">
    /// <para>已解析的OPS固件包对象。</para>
    /// The parsed OPS firmware package object.
    /// </param>
    /// <param name="outputPath">
    /// <para>输出的 OPS 固件包文件路径。</para>
    /// The output path for the OPS firmware package file.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="archive"/> 或 <paramref name="outputPath"/> 为 null。</para>
    /// <paramref name="archive"/> or <paramref name="outputPath"/> is null.
    /// </exception>
    public void Repack(OpsArchive archive, string outputPath, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null)
    {
        Guard.ThrowIfNull(archive);
        Guard.ThrowIfNull(outputPath);

        options ??= new OpsPackOptions();

        _logger.Information($"Repacking to {outputPath}");

        var entries = new List<(string Name, byte[] Data)>();
        foreach (var kvp in archive.ExtractedFiles)
        {
            entries.Add((kvp.Key, kvp.Value));
        }

        if (entries.Count == 0)
        {
            throw new ArgumentException("Archive contains no entries to repack.", nameof(archive));
        }

        using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.SequentialScan);
        PackEntriesToStream(stream, entries, options, progress);

        _logger.Information($"Repacked {entries.Count} entries to {outputPath}");
    }

    /// <summary>
    /// <para>异步将已解析的OPS固件包重新打包为新的OPS文件。</para>
    /// Asynchronously repacks a parsed OPS firmware package into a new OPS file.
    /// </summary>
    /// <param name="archive">
    /// <para>已解析的OPS固件包对象。</para>
    /// The parsed OPS firmware package object.
    /// </param>
    /// <param name="outputPath">
    /// <para>输出的 OPS 固件包文件路径。</para>
    /// The output path for the OPS firmware package file.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="archive"/> 或 <paramref name="outputPath"/> 为 null。</para>
    /// <paramref name="archive"/> or <paramref name="outputPath"/> is null.
    /// </exception>
    public async Task RepackAsync(OpsArchive archive, string outputPath, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(archive);
        Guard.ThrowIfNull(outputPath);

        options ??= new OpsPackOptions();

        _logger.Information($"Repacking to {outputPath}");

        var entries = new List<(string Name, byte[] Data)>();
        foreach (var kvp in archive.ExtractedFiles)
        {
            entries.Add((kvp.Key, kvp.Value));
        }

        if (entries.Count == 0)
        {
            throw new ArgumentException("Archive contains no entries to repack.", nameof(archive));
        }

        using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await PackEntriesToStreamAsync(stream, entries, options, progress, cancellationToken).ConfigureAwait(false);

        _logger.Information($"Repacked {entries.Count} entries to {outputPath}");
    }

    /// <summary>
    /// <para>将已解析的OPS固件包重新打包到输出流中。不接管输出流的所有权，调用方负责释放流。</para>
    /// Repacks a parsed OPS firmware package into an output stream.
    /// Does not take ownership of the output stream; the caller is responsible for disposing it.
    /// </summary>
    /// <param name="archive">
    /// <para>已解析的OPS固件包对象。</para>
    /// The parsed OPS firmware package object.
    /// </param>
    /// <param name="outputStream">
    /// <para>要写入 OPS 固件包数据的目标流。</para>
    /// The target stream to write the OPS firmware package data to.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="archive"/> 或 <paramref name="outputStream"/> 为 null。</para>
    /// <paramref name="archive"/> or <paramref name="outputStream"/> is null.
    /// </exception>
    public void RepackToStream(OpsArchive archive, Stream outputStream, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null)
    {
        Guard.ThrowIfNull(archive);
        Guard.ThrowIfNull(outputStream);

        options ??= new OpsPackOptions();

        _logger.Information("Repacking to stream");

        var entries = new List<(string Name, byte[] Data)>();
        foreach (var kvp in archive.ExtractedFiles)
        {
            entries.Add((kvp.Key, kvp.Value));
        }

        if (entries.Count == 0)
        {
            throw new ArgumentException("Archive contains no entries to repack.", nameof(archive));
        }

        PackEntriesToStream(outputStream, entries, options, progress);

        _logger.Information($"Repacked {entries.Count} entries to stream");
    }

    /// <summary>
    /// <para>异步将已解析的OPS固件包重新打包到输出流中。不接管输出流的所有权，调用方负责释放流。</para>
    /// Asynchronously repacks a parsed OPS firmware package into an output stream.
    /// Does not take ownership of the output stream; the caller is responsible for disposing it.
    /// </summary>
    /// <param name="archive">
    /// <para>已解析的OPS固件包对象。</para>
    /// The parsed OPS firmware package object.
    /// </param>
    /// <param name="outputStream">
    /// <para>要写入 OPS 固件包数据的目标流。</para>
    /// The target stream to write the OPS firmware package data to.
    /// </param>
    /// <param name="options">
    /// <para>可选的打包配置选项；如果为 null，则使用默认选项。</para>
    /// Optional pack options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="archive"/> 或 <paramref name="outputStream"/> 为 null。</para>
    /// <paramref name="archive"/> or <paramref name="outputStream"/> is null.
    /// </exception>
    public async Task RepackToStreamAsync(OpsArchive archive, Stream outputStream, OpsPackOptions? options = null, IProgress<OpsPackProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(archive);
        Guard.ThrowIfNull(outputStream);

        options ??= new OpsPackOptions();

        _logger.Information("Repacking to stream");

        var entries = new List<(string Name, byte[] Data)>();
        foreach (var kvp in archive.ExtractedFiles)
        {
            entries.Add((kvp.Key, kvp.Value));
        }

        if (entries.Count == 0)
        {
            throw new ArgumentException("Archive contains no entries to repack.", nameof(archive));
        }

        await PackEntriesToStreamAsync(outputStream, entries, options, progress, cancellationToken).ConfigureAwait(false);

        _logger.Information($"Repacked {entries.Count} entries to stream");
    }

    private static List<(string Name, byte[] Data)> CollectEntries(string inputDir)
    {
        var entries = new List<(string Name, byte[] Data)>();
        var files = Directory.GetFiles(inputDir, "*", SearchOption.AllDirectories);

        foreach (var file in files)
        {
            string relativePath = file.Substring(inputDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var data = File.ReadAllBytes(file);
            entries.Add((relativePath, data));
        }

        return entries;
    }

    private static async Task<List<(string Name, byte[] Data)>> CollectEntriesAsync(string inputDir, CancellationToken cancellationToken)
    {
        var entries = new List<(string Name, byte[] Data)>();
        var files = Directory.GetFiles(inputDir, "*", SearchOption.AllDirectories);

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath = file.Substring(inputDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var data = await ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
            entries.Add((relativePath, data));
        }

        return entries;
    }

    private static async Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken)
    {
        var fileInfo = new FileInfo(path);
        var buffer = new byte[fileInfo.Length];
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        int bytesRead = 0;

        while (bytesRead < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer, bytesRead, buffer.Length - bytesRead, cancellationToken).ConfigureAwait(false);
            if (read == 0)
                throw new EndOfStreamException();
            bytesRead += read;
        }

        return buffer;
    }

    private void PackEntriesToStream(Stream outputStream, List<(string Name, byte[] Data)> entries, OpsPackOptions options, IProgress<OpsPackProgress>? progress)
    {
        var entryMetas = BuildEntryMetas(entries, options, out uint dataStartOffset, out uint totalFileSize, out var header);

        progress?.Report(new OpsPackProgress(entries.Count, 0, string.Empty, OpsPackPhase.WritingHeader));

        WriteOpsFile(outputStream, header, entryMetas, options.ChunkSize);

        progress?.Report(new OpsPackProgress(entries.Count, entries.Count, string.Empty, OpsPackPhase.Completed));

        _logger.Information($"Packed {entries.Count} entries, total size: {totalFileSize} bytes");
    }

    private async Task PackEntriesToStreamAsync(Stream outputStream, List<(string Name, byte[] Data)> entries, OpsPackOptions options, IProgress<OpsPackProgress>? progress, CancellationToken cancellationToken)
    {
        var entryMetas = BuildEntryMetas(entries, options, out uint dataStartOffset, out uint totalFileSize, out var header);

        progress?.Report(new OpsPackProgress(entries.Count, 0, string.Empty, OpsPackPhase.WritingHeader));

        await WriteOpsFileAsync(outputStream, header, entryMetas, options.ChunkSize, cancellationToken).ConfigureAwait(false);

        progress?.Report(new OpsPackProgress(entries.Count, entries.Count, string.Empty, OpsPackPhase.Completed));

        _logger.Information($"Packed {entries.Count} entries, total size: {totalFileSize} bytes");
    }

    private List<(OpsEntry Entry, byte[] Data)> BuildEntryMetas(
        List<(string Name, byte[] Data)> entries, OpsPackOptions options,
        out uint dataStartOffset, out uint totalFileSize, out OpsHeader header)
    {
        uint headerSize = OpsConstants.HEADER_SIZE;
        uint entryTableSize = (uint)entries.Count * (uint)OpsConstants.ENTRY_HEADER_SIZE;
        dataStartOffset = OpsStreamHelper.AlignUp(headerSize + entryTableSize, options.ChunkSize);

        var entryMetas = new List<(OpsEntry Entry, byte[] Data)>();
        uint currentOffset = dataStartOffset;
        totalFileSize = 0;

        byte[]? key = null;
        if (options.EncryptionMode == OpsEncryptionMode.AesEcb)
        {
            key = options.CustomKey ?? OpsKeyProvider.GetKey(options.KeyIndex);
        }

        for (int i = 0; i < entries.Count; i++)
        {
            var (name, data) = entries[i];
            byte[] writeData = data;

            if (options.EncryptionMode == OpsEncryptionMode.SBox)
            {
                writeData = _cryptoProvider.Encrypt(data, OpsEncryptionMode.SBox, key, options.KeyIndex);
            }
            else if (options.EncryptionMode == OpsEncryptionMode.AesEcb)
            {
                int paddedLength = (int)OpsStreamHelper.AlignUp((uint)data.Length, OpsConstants.AES_BLOCK_SIZE);
                var paddedData = new byte[paddedLength];
                Array.Copy(data, paddedData, data.Length);
                writeData = _cryptoProvider.Encrypt(paddedData, OpsEncryptionMode.AesEcb, key, 0);
            }

            var entry = new OpsEntry
            {
                Id = (uint)i,
                Offset = currentOffset,
                Size = (uint)data.Length,
                Name = name
            };

            entryMetas.Add((entry, writeData));
            uint alignedSize = OpsStreamHelper.AlignUp((uint)writeData.Length, options.ChunkSize);
            currentOffset += alignedSize;
            totalFileSize += alignedSize;
        }

        header = new OpsHeader
        {
            Magic = OpsConstants.OPS_MAGIC,
            Version = options.Version,
            HeaderSize = headerSize,
            FileSize = dataStartOffset + totalFileSize,
            EntryCount = (uint)entries.Count,
            Flags = 0,
            ChunkSize = options.ChunkSize,
            Mode = options.EncryptionMode,
            Checksum = new byte[OpsConstants.HEADER_CHECKSUM_SIZE],
            Reserved = new byte[OpsConstants.HEADER_RESERVED_SIZE]
        };

        header = new OpsHeader
        {
            Magic = header.Magic,
            Version = header.Version,
            HeaderSize = header.HeaderSize,
            FileSize = header.FileSize,
            EntryCount = header.EntryCount,
            Flags = header.Flags,
            ChunkSize = header.ChunkSize,
            Mode = header.Mode,
            Checksum = OpsHeader.ComputeChecksum(header),
            Reserved = header.Reserved
        };

        return entryMetas;
    }

    private void WriteOpsFile(Stream stream, OpsHeader header, List<(OpsEntry Entry, byte[] Data)> entryMetas, uint chunkSize)
    {
        var headerBuffer = new byte[OpsConstants.HEADER_SIZE];
        header.WriteTo(headerBuffer);
        stream.Write(headerBuffer, 0, headerBuffer.Length);

        var entryBuffer = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        foreach (var (entry, _) in entryMetas)
        {
            entry.WriteTo(entryBuffer);
            stream.Write(entryBuffer, 0, entryBuffer.Length);
        }

        OpsStreamHelper.AlignToSector(stream, chunkSize);

        foreach (var (entry, data) in entryMetas)
        {
            stream.Write(data, 0, data.Length);
            OpsStreamHelper.AlignToSector(stream, chunkSize);
        }
    }

    private async Task WriteOpsFileAsync(Stream stream, OpsHeader header, List<(OpsEntry Entry, byte[] Data)> entryMetas, uint chunkSize, CancellationToken cancellationToken)
    {
        var headerBuffer = new byte[OpsConstants.HEADER_SIZE];
        header.WriteTo(headerBuffer);
        await stream.WriteAsync(headerBuffer, 0, headerBuffer.Length, cancellationToken).ConfigureAwait(false);

        var entryBuffer = new byte[OpsConstants.ENTRY_HEADER_SIZE];
        foreach (var (entry, _) in entryMetas)
        {
            entry.WriteTo(entryBuffer);
            await stream.WriteAsync(entryBuffer, 0, entryBuffer.Length, cancellationToken).ConfigureAwait(false);
        }

        OpsStreamHelper.AlignToSector(stream, chunkSize);

        foreach (var (entry, data) in entryMetas)
        {
            await stream.WriteAsync(data, 0, data.Length, cancellationToken).ConfigureAwait(false);
            OpsStreamHelper.AlignToSector(stream, chunkSize);
        }
    }
}
