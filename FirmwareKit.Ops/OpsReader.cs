using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Diagnostics;
using FirmwareKit.Ops.Exceptions;
using FirmwareKit.Ops.Helpers;
using FirmwareKit.Ops.Models;
using FirmwareKit.Ops.Reader;

namespace FirmwareKit.Ops;

/// <summary>
/// <para>OPS固件包读取器，提供读取文件元数据、解析、提取、验证和密钥检测功能。
/// 遵循形式A（固件包读写器）API设计规范，支持三级操作深度：
/// ReadMetadata（仅元数据）→ Parse（含数据）→ Extract（写入磁盘）。</para>
/// OPS firmware package reader that provides functionality to read file metadata,
/// parse, extract, verify, and detect encryption keys.
/// Follows Form A (Firmware Package Reader/Writer) API design specification,
/// supporting three operation depth levels:
/// ReadMetadata (metadata only) → Parse (with data) → Extract (write to disk).
/// </summary>
/// <remarks>
/// <para>此类是无状态的，不需要释放资源。通过构造函数注入加密提供者，实现依赖反转。
/// 加密提供者参数可选，默认使用 <see cref="OpsCryptoProvider"/>。</para>
/// This class is stateless and does not require disposal. It implements dependency inversion
/// through constructor injection of the crypto provider.
/// The crypto provider parameter is optional and defaults to <see cref="OpsCryptoProvider"/>.
/// </remarks>
public class OpsReader
{
    private readonly IOpsCryptoProvider _cryptoProvider;
    private readonly IOpsLogger _logger;

    private const int DefaultBufferSize = 81920;

    /// <summary>
    /// <para>使用可选的加密提供者和日志记录器初始化 <see cref="OpsReader"/> 类的新实例。</para>
    /// Initializes a new instance of the <see cref="OpsReader"/> class with optional crypto provider and logger.
    /// </summary>
    /// <param name="cryptoProvider">
    /// <para>可选的加密解密服务提供者；如果为null，则使用默认的 <see cref="OpsCryptoProvider"/>。</para>
    /// Optional crypto provider; defaults to <see cref="OpsCryptoProvider"/> if null.
    /// </param>
    /// <param name="logger">
    /// <para>可选的日志记录器；如果为null，则使用 NullOpsLogger。</para>
    /// Optional logger; defaults to NullOpsLogger if not provided.
    /// </param>
    public OpsReader(IOpsCryptoProvider? cryptoProvider = null, IOpsLogger? logger = null)
    {
        _cryptoProvider = cryptoProvider ?? new OpsCryptoProvider();
        _logger = logger ?? NullOpsLogger.Instance;
    }

    /// <summary>
    /// <para>读取OPS固件包的元数据，包括头部、条目列表和加密模式，不提取文件数据。</para>
    /// Reads the metadata of an OPS firmware package, including header, entry list, and encryption mode, without extracting file data.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <returns>
    /// <para>包含文件元数据的 <see cref="OpsMetadata"/> 对象。</para>
    /// An <see cref="OpsMetadata"/> object containing file metadata.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="filePath"/> 为 null。</para>
    /// <paramref name="filePath"/> is null.
    /// </exception>
    /// <exception cref="FileNotFoundException">
    /// <para>指定路径的文件不存在。</para>
    /// The file at the specified path does not exist.
    /// </exception>
    /// <exception cref="InvalidOpsFormatException">
    /// <para>文件格式无效。</para>
    /// The file format is invalid.
    /// </exception>
    public OpsMetadata ReadMetadata(string filePath)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        return ReadMetadataCore(stream, filePath);
    }

    /// <summary>
    /// <para>从流中读取OPS固件包的元数据。</para>
    /// Reads the metadata of an OPS firmware package from a stream.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <returns>
    /// <para>包含文件元数据的 <see cref="OpsMetadata"/> 对象。</para>
    /// An <see cref="OpsMetadata"/> object containing file metadata.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="stream"/> 为 null。</para>
    /// <paramref name="stream"/> is null.
    /// </exception>
    /// <exception cref="InvalidOpsFormatException">
    /// <para>流中的数据格式无效。</para>
    /// The data format in the stream is invalid.
    /// </exception>
    public OpsMetadata ReadMetadataFromStream(Stream stream)
    {
        Guard.ThrowIfNull(stream);

        return ReadMetadataCore(stream, string.Empty);
    }

    /// <summary>
    /// <para>异步读取OPS固件包的元数据。</para>
    /// Asynchronously reads the metadata of an OPS firmware package.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含文件元数据的 <see cref="OpsMetadata"/> 对象。</para>
    /// An <see cref="OpsMetadata"/> object containing file metadata.
    /// </returns>
    public async ValueTask<OpsMetadata> ReadMetadataAsync(string filePath, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await ReadMetadataCoreAsync(stream, filePath, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>异步从流中读取OPS固件包的元数据。</para>
    /// Asynchronously reads the metadata of an OPS firmware package from a stream.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含文件元数据的 <see cref="OpsMetadata"/> 对象。</para>
    /// An <see cref="OpsMetadata"/> object containing file metadata.
    /// </returns>
    public async ValueTask<OpsMetadata> ReadMetadataFromStreamAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(stream);

        return await ReadMetadataCoreAsync(stream, string.Empty, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>将OPS固件包解析到内存中，返回包含所有条目和提取文件数据的对象。</para>
    /// Parses the OPS firmware package into memory, returning an object containing all entries and extracted file data.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <returns>
    /// <para>包含完整解析结果的 <see cref="OpsArchive"/> 对象。</para>
    /// A <see cref="OpsArchive"/> object containing the complete parsing result.
    /// </returns>
    public OpsArchive Parse(string filePath, bool throwOnDecryptionFailure = false)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        return ParseCore(stream, throwOnDecryptionFailure);
    }

    /// <summary>
    /// <para>从流中解析OPS固件包。</para>
    /// Parses the OPS firmware package from a stream.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <returns>
    /// <para>包含完整解析结果的 <see cref="OpsArchive"/> 对象。</para>
    /// A <see cref="OpsArchive"/> object containing the complete parsing result.
    /// </returns>
    public OpsArchive ParseFromStream(Stream stream, bool throwOnDecryptionFailure = false)
    {
        Guard.ThrowIfNull(stream);

        return ParseCore(stream, throwOnDecryptionFailure);
    }

    /// <summary>
    /// <para>异步将OPS固件包解析到内存中。</para>
    /// Asynchronously parses the OPS firmware package into memory.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含完整解析结果的 <see cref="OpsArchive"/> 对象。</para>
    /// A <see cref="OpsArchive"/> object containing the complete parsing result.
    /// </returns>
    public async Task<OpsArchive> ParseAsync(string filePath, bool throwOnDecryptionFailure = false, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await ParseCoreAsync(stream, cancellationToken, throwOnDecryptionFailure).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>异步从流中解析OPS固件包。</para>
    /// Asynchronously parses the OPS firmware package from a stream.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含完整解析结果的 <see cref="OpsArchive"/> 对象。</para>
    /// A <see cref="OpsArchive"/> object containing the complete parsing result.
    /// </returns>
    public async Task<OpsArchive> ParseFromStreamAsync(Stream stream, bool throwOnDecryptionFailure = false, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(stream);

        return await ParseCoreAsync(stream, cancellationToken, throwOnDecryptionFailure).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>将OPS固件包提取到指定目录，提取所有条目的数据到文件，
    /// 返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Extracts the OPS firmware package to the specified directory, extracting all entry data to files,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    public OpsExtractResult Extract(string filePath, string outputDir, bool throwOnDecryptionFailure = false, IProgress<OpsExtractProgress>? progress = null)
    {
        Guard.ThrowIfNull(filePath);
        Guard.ThrowIfNull(outputDir);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        return ExtractCore(stream, outputDir, progress, throwOnDecryptionFailure);
    }

    /// <summary>
    /// <para>使用提取选项将OPS固件包提取到指定目录。</para>
    /// Extracts the OPS firmware package to the specified directory using extract options.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="options">
    /// <para>提取配置选项；如果为null，则使用默认选项。</para>
    /// Extract options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    public OpsExtractResult Extract(string filePath, string outputDir, OpsExtractOptions? options, IProgress<OpsExtractProgress>? progress = null)
    {
        options ??= OpsExtractOptions.Default;
        return Extract(filePath, outputDir, options.ThrowOnDecryptionFailure, progress);
    }

    /// <summary>
    /// <para>从流中提取OPS固件包到指定目录，返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Extracts the OPS firmware package from a stream to the specified directory,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    public OpsExtractResult ExtractFromStream(Stream stream, string outputDir, bool throwOnDecryptionFailure = false, IProgress<OpsExtractProgress>? progress = null)
    {
        return ExtractFromStream(stream, outputDir, new OpsExtractOptions { ThrowOnDecryptionFailure = throwOnDecryptionFailure }, progress);
    }

    /// <summary>
    /// <para>使用提取选项从流中提取OPS固件包到指定目录，返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Extracts the OPS firmware package from a stream to the specified directory using extract options,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="options">
    /// <para>提取配置选项；如果为null，则使用默认选项。</para>
    /// Extract options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="stream"/> 或 <paramref name="outputDir"/> 为 null。</para>
    /// <paramref name="stream"/> or <paramref name="outputDir"/> is null.
    /// </exception>
    public OpsExtractResult ExtractFromStream(Stream stream, string outputDir, OpsExtractOptions? options, IProgress<OpsExtractProgress>? progress = null)
    {
        Guard.ThrowIfNull(stream);
        Guard.ThrowIfNull(outputDir);

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        options ??= OpsExtractOptions.Default;
        return ExtractCore(stream, outputDir, progress, options.ThrowOnDecryptionFailure);
    }

    /// <summary>
    /// <para>异步将OPS固件包提取到指定目录，返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Asynchronously extracts the OPS firmware package to the specified directory,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    public async Task<OpsExtractResult> ExtractAsync(string filePath, string outputDir, bool throwOnDecryptionFailure = false, IProgress<OpsExtractProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);
        Guard.ThrowIfNull(outputDir);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await ExtractCoreAsync(stream, outputDir, progress, cancellationToken, throwOnDecryptionFailure).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>异步从流中提取OPS固件包到指定目录，返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Asynchronously extracts the OPS firmware package from a stream to the specified directory,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="throwOnDecryptionFailure">
    /// <para>如果为true，解密失败时抛出 <see cref="OpsDecryptionException"/>；如果为false，保留加密数据并记录警告。默认为false。</para>
    /// If true, throws <see cref="OpsDecryptionException"/> on decryption failure; if false, keeps encrypted data and logs a warning. Defaults to false.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    public async Task<OpsExtractResult> ExtractFromStreamAsync(Stream stream, string outputDir, bool throwOnDecryptionFailure = false, IProgress<OpsExtractProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        return await ExtractFromStreamAsync(stream, outputDir, new OpsExtractOptions { ThrowOnDecryptionFailure = throwOnDecryptionFailure }, progress, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>使用提取选项异步从流中提取OPS固件包到指定目录，返回包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// Asynchronously extracts the OPS firmware package from a stream to the specified directory using extract options,
    /// and returns an <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="outputDir">
    /// <para>提取输出的目录路径。</para>
    /// The output directory path for extraction.
    /// </param>
    /// <param name="options">
    /// <para>提取配置选项；如果为null，则使用默认选项。</para>
    /// Extract options; defaults are used if null.
    /// </param>
    /// <param name="progress">
    /// <para>可选的进度报告器。</para>
    /// Optional progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含提取结果的 <see cref="OpsExtractResult"/> 对象。</para>
    /// An <see cref="OpsExtractResult"/> object containing the extraction result.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="stream"/> 或 <paramref name="outputDir"/> 为 null。</para>
    /// <paramref name="stream"/> or <paramref name="outputDir"/> is null.
    /// </exception>
    public async Task<OpsExtractResult> ExtractFromStreamAsync(Stream stream, string outputDir, OpsExtractOptions? options, IProgress<OpsExtractProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(stream);
        Guard.ThrowIfNull(outputDir);

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        options ??= OpsExtractOptions.Default;
        return await ExtractCoreAsync(stream, outputDir, progress, cancellationToken, options.ThrowOnDecryptionFailure).ConfigureAwait(false);
    }

    /// <summary>
    /// <para>尝试从已知密钥表中检测OPS固件包的加密密钥。</para>
    /// Attempts to detect the encryption key of an OPS firmware package from the known key table.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <returns>
    /// <para>包含检测结果的 <see cref="OpsKeyDetectionResult"/> 对象。</para>
    /// An <see cref="OpsKeyDetectionResult"/> object containing the detection result.
    /// </returns>
    public OpsKeyDetectionResult DetectKey(string filePath)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        return DetectKeyCore(stream);
    }

    /// <summary>
    /// <para>异步尝试从已知密钥表中检测OPS固件包的加密密钥。</para>
    /// Asynchronously attempts to detect the encryption key of an OPS firmware package from the known key table.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含检测结果的 <see cref="OpsKeyDetectionResult"/> 对象。</para>
    /// An <see cref="OpsKeyDetectionResult"/> object containing the detection result.
    /// </returns>
    /// <remarks>
    /// <para>此方法为CPU密集型操作的异步包装，内部使用 <see cref="Task.Run(Action)"/> 在线程池上执行密钥检测。
    /// 文件I/O部分使用异步流读取，但密钥检测本身是同步的CPU密集型计算。</para>
    /// This method is an async wrapper for a CPU-intensive operation. It uses
    /// <see cref="Task.Run(Action)"/> to execute the key detection on the thread pool.
    /// The file I/O portion uses async stream reading, but the key detection itself is a synchronous CPU-intensive computation.
    /// </remarks>
    public async Task<OpsKeyDetectionResult> DetectKeyAsync(string filePath, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await Task.Run(() => DetectKeyCore(stream), cancellationToken).ConfigureAwait(false);
    }

    private OpsMetadata ReadMetadataCore(Stream stream, string filePath)
    {
        _logger.Information("Reading OPS file metadata");

        var header = ReadHeader(stream);
        var entries = ReadEntryHeaders(stream, header);

        return new OpsMetadata
        {
            Header = header,
            Entries = entries,
            FilePath = filePath,
            EncryptionMode = header.Mode,
            FileSize = stream.Length
        };
    }

    private async ValueTask<OpsMetadata> ReadMetadataCoreAsync(Stream stream, string filePath, CancellationToken cancellationToken)
    {
        _logger.Information("Reading OPS file metadata");

        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
        var entries = await ReadEntryHeadersAsync(stream, header, cancellationToken).ConfigureAwait(false);

        return new OpsMetadata
        {
            Header = header,
            Entries = entries,
            FilePath = filePath,
            EncryptionMode = header.Mode,
            FileSize = stream.Length
        };
    }

    private OpsArchive ParseCore(Stream stream, bool throwOnDecryptionFailure)
    {
        _logger.Information("Parsing OPS file");

        var header = ReadHeader(stream);
        var entries = ReadEntryHeaders(stream, header);
        var result = new OpsArchive { Header = header, Entries = entries };

        byte[]? sampleData = null;
        if (header.Mode == OpsEncryptionMode.AesEcb && entries.Count > 0)
        {
            var firstEntry = entries[0];
            if (firstEntry.Size > 0)
            {
                stream.Position = firstEntry.Offset;
                int sampleSize = (int)OpsStreamHelper.AlignUp(Math.Min(firstEntry.Size, 4096), OpsConstants.AES_BLOCK_SIZE);
                sampleData = new byte[sampleSize];
                OpsStreamHelper.ReadExact(stream, sampleData, 0, sampleSize);
            }
        }

        var (key, variant) = AutoResolveKey(header.Mode, sampleData);

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            stream.Position = entry.Offset;

            var data = ReadAndDecryptEntry(stream, entry, header.Mode, key, variant, throwOnDecryptionFailure);
            entry.SetData(data);
            result.AddExtractedFile(entry.Name, data);
        }

        return result;
    }

    private async Task<OpsArchive> ParseCoreAsync(Stream stream, CancellationToken cancellationToken, bool throwOnDecryptionFailure)
    {
        _logger.Information("Parsing OPS file");

        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
        var entries = await ReadEntryHeadersAsync(stream, header, cancellationToken).ConfigureAwait(false);
        var result = new OpsArchive { Header = header, Entries = entries };

        byte[]? sampleData = null;
        if (header.Mode == OpsEncryptionMode.AesEcb && entries.Count > 0)
        {
            var firstEntry = entries[0];
            if (firstEntry.Size > 0)
            {
                stream.Position = firstEntry.Offset;
                int sampleSize = (int)OpsStreamHelper.AlignUp(Math.Min(firstEntry.Size, 4096), OpsConstants.AES_BLOCK_SIZE);
                sampleData = new byte[sampleSize];
                await OpsStreamHelper.ReadExactAsync(stream, sampleData, 0, sampleSize, cancellationToken).ConfigureAwait(false);
            }
        }

        var (key, variant) = AutoResolveKey(header.Mode, sampleData);

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            stream.Position = entry.Offset;

            var data = await ReadAndDecryptEntryAsync(stream, entry, header.Mode, key, variant, cancellationToken, throwOnDecryptionFailure).ConfigureAwait(false);
            entry.SetData(data);
            result.AddExtractedFile(entry.Name, data);
        }

        return result;
    }

    private OpsExtractResult ExtractCore(Stream stream, string outputDir, IProgress<OpsExtractProgress>? progress, bool throwOnDecryptionFailure)
    {
        _logger.Information("Extracting OPS file");

        var header = ReadHeader(stream);
        var entries = ReadEntryHeaders(stream, header);

        byte[]? sampleData = null;
        if (header.Mode != OpsEncryptionMode.None && entries.Count > 0)
        {
            var firstEntry = entries[0];
            if (firstEntry.Size > 0)
            {
                stream.Position = firstEntry.Offset;
                int rawSampleSize = (int)Math.Min(firstEntry.Size, 4096u);
                int sampleSize = header.Mode == OpsEncryptionMode.AesEcb
                    ? (int)OpsStreamHelper.AlignUp((uint)rawSampleSize, (uint)OpsConstants.AES_BLOCK_SIZE)
                    : rawSampleSize;
                sampleData = new byte[sampleSize];
                OpsStreamHelper.ReadExact(stream, sampleData, 0, sampleSize);
            }
        }

        var (key, variant) = AutoResolveKey(header.Mode, sampleData);
        int extractedCount = 0;
        int failedCount = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            stream.Position = entry.Offset;

            ValidateEntryPath(entry.Name, outputDir);

            bool decryptFailed = false;
            byte[] data;
            try
            {
                data = ReadAndDecryptEntry(stream, entry, header.Mode, key, variant, throwOnDecryptionFailure);
            }
            catch (OpsDecryptionException)
            {
                decryptFailed = true;
                data = ReadRawEntry(stream, entry, header.Mode);
            }

            var outputPath = Path.Combine(outputDir, entry.Name);
            var outputDirForEntry = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirForEntry) && !Directory.Exists(outputDirForEntry))
                Directory.CreateDirectory(outputDirForEntry);

            File.WriteAllBytes(outputPath, data);

            if (decryptFailed)
                failedCount++;
            else
                extractedCount++;

            progress?.Report(new OpsExtractProgress(entries.Count, i + 1, entry.Name));
        }

        _logger.Information("Extraction completed");

        return new OpsExtractResult
        {
            ExtractedCount = extractedCount,
            OutputDirectory = outputDir,
            FailedDecryptionCount = failedCount
        };
    }

    private async Task<OpsExtractResult> ExtractCoreAsync(Stream stream, string outputDir, IProgress<OpsExtractProgress>? progress, CancellationToken cancellationToken, bool throwOnDecryptionFailure)
    {
        _logger.Information("Extracting OPS file");

        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
        var entries = await ReadEntryHeadersAsync(stream, header, cancellationToken).ConfigureAwait(false);

        byte[]? sampleData = null;
        if (header.Mode != OpsEncryptionMode.None && entries.Count > 0)
        {
            var firstEntry = entries[0];
            if (firstEntry.Size > 0)
            {
                stream.Position = firstEntry.Offset;
                int rawSampleSize = (int)Math.Min(firstEntry.Size, 4096u);
                int sampleSize = header.Mode == OpsEncryptionMode.AesEcb
                    ? (int)OpsStreamHelper.AlignUp((uint)rawSampleSize, (uint)OpsConstants.AES_BLOCK_SIZE)
                    : rawSampleSize;
                sampleData = new byte[sampleSize];
                await OpsStreamHelper.ReadExactAsync(stream, sampleData, 0, sampleSize, cancellationToken).ConfigureAwait(false);
            }
        }

        var (key, variant) = AutoResolveKey(header.Mode, sampleData);
        int extractedCount = 0;
        int failedCount = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entry = entries[i];
            stream.Position = entry.Offset;

            ValidateEntryPath(entry.Name, outputDir);

            bool decryptFailed = false;
            byte[] data;
            try
            {
                data = await ReadAndDecryptEntryAsync(stream, entry, header.Mode, key, variant, cancellationToken, throwOnDecryptionFailure).ConfigureAwait(false);
            }
            catch (OpsDecryptionException)
            {
                decryptFailed = true;
                stream.Position = entry.Offset;
                data = ReadRawEntry(stream, entry, header.Mode);
            }

            var outputPath = Path.Combine(outputDir, entry.Name);
            var outputDirForEntry = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirForEntry) && !Directory.Exists(outputDirForEntry))
                Directory.CreateDirectory(outputDirForEntry);

            using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.Asynchronous);
            await outputStream.WriteAsync(data, 0, data.Length, cancellationToken).ConfigureAwait(false);

            if (decryptFailed)
                failedCount++;
            else
                extractedCount++;

            progress?.Report(new OpsExtractProgress(entries.Count, i + 1, entry.Name));
        }

        _logger.Information("Extraction completed");

        return new OpsExtractResult
        {
            ExtractedCount = extractedCount,
            OutputDirectory = outputDir,
            FailedDecryptionCount = failedCount
        };
    }

    private OpsKeyDetectionResult DetectKeyCore(Stream stream)
    {
        _logger.Information("Detecting OPS encryption key");

        var header = ReadHeader(stream);

        if (header.Mode == OpsEncryptionMode.None)
        {
            _logger.Information("File is not encrypted");
            return new OpsKeyDetectionResult { Found = true, KeyIndex = -1, KeyName = "None" };
        }

        var entries = ReadEntryHeaders(stream, header);
        if (entries.Count == 0)
        {
            _logger.Warning("No entries found in OPS file");
            return new OpsKeyDetectionResult { Found = false };
        }

        var firstEntry = entries[0];
        if (firstEntry.Size == 0)
        {
            _logger.Warning("First entry has zero size");
            return new OpsKeyDetectionResult { Found = false };
        }

        stream.Position = firstEntry.Offset;
        int sampleSize = (int)OpsStreamHelper.AlignUp(Math.Min(firstEntry.Size, 4096), OpsConstants.AES_BLOCK_SIZE);
        var sampleData = new byte[sampleSize];
        OpsStreamHelper.ReadExact(stream, sampleData, 0, sampleSize);

        return header.Mode switch
        {
            OpsEncryptionMode.SBox => OpsKeyDetector.DetectSBoxKey(sampleData),
            OpsEncryptionMode.AesEcb => OpsKeyDetector.DetectAesEcbKey(sampleData),
            _ => new OpsKeyDetectionResult { Found = false }
        };
    }

    private OpsHeader ReadHeader(Stream stream)
    {
        var headerData = new byte[OpsConstants.HEADER_SIZE];
        OpsStreamHelper.ReadExact(stream, headerData, 0, OpsConstants.HEADER_SIZE);

        var header = OpsHeader.FromBytes(headerData);
        if (!header.IsValid)
            throw new InvalidOpsFormatException($"Invalid OPS magic: expected '{OpsConstants.OPS_MAGIC.TrimEnd('\0')}', got '{header.Magic.TrimEnd('\0')}'");

        return header;
    }

    private async Task<OpsHeader> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken)
    {
        var headerData = new byte[OpsConstants.HEADER_SIZE];
        await OpsStreamHelper.ReadExactAsync(stream, headerData, 0, OpsConstants.HEADER_SIZE, cancellationToken).ConfigureAwait(false);

        var header = OpsHeader.FromBytes(headerData);
        if (!header.IsValid)
            throw new InvalidOpsFormatException($"Invalid OPS magic: expected '{OpsConstants.OPS_MAGIC.TrimEnd('\0')}', got '{header.Magic.TrimEnd('\0')}'");

        return header;
    }

    private List<OpsEntry> ReadEntryHeaders(Stream stream, OpsHeader header)
    {
        var entries = new List<OpsEntry>();
        for (int i = 0; i < header.EntryCount; i++)
        {
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            OpsStreamHelper.ReadExact(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE);
            entries.Add(OpsEntry.FromBytes(entryData));
        }
        return entries;
    }

    private async Task<List<OpsEntry>> ReadEntryHeadersAsync(Stream stream, OpsHeader header, CancellationToken cancellationToken)
    {
        var entries = new List<OpsEntry>();
        for (int i = 0; i < header.EntryCount; i++)
        {
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            await OpsStreamHelper.ReadExactAsync(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE, cancellationToken).ConfigureAwait(false);
            entries.Add(OpsEntry.FromBytes(entryData));
        }
        return entries;
    }

    private byte[] ReadAndDecryptEntry(Stream stream, OpsEntry entry, OpsEncryptionMode mode, byte[]? key, int variant, bool throwOnDecryptionFailure)
    {
        int readSize = (int)(mode == OpsEncryptionMode.AesEcb
            ? OpsStreamHelper.AlignUp(entry.Size, OpsConstants.AES_BLOCK_SIZE)
            : entry.Size);

        var data = new byte[readSize];
        OpsStreamHelper.ReadExact(stream, data, 0, readSize);

        if (mode == OpsEncryptionMode.None)
            return data.Length == entry.Size ? data : data.AsSpan(0, (int)entry.Size).ToArray();

        try
        {
            var decrypted = _cryptoProvider.Decrypt(data, mode, key, variant);
            return decrypted.Length == entry.Size ? decrypted : decrypted.AsSpan(0, (int)entry.Size).ToArray();
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            _logger.Warning($"Failed to decrypt entry '{entry.Name}': {ex.Message}", ex);

            if (throwOnDecryptionFailure)
                throw new OpsDecryptionException($"Failed to decrypt entry '{entry.Name}'", ex);

            return data.AsSpan(0, (int)entry.Size).ToArray();
        }
    }

    private async Task<byte[]> ReadAndDecryptEntryAsync(Stream stream, OpsEntry entry, OpsEncryptionMode mode, byte[]? key, int variant, CancellationToken cancellationToken, bool throwOnDecryptionFailure)
    {
        int readSize = (int)(mode == OpsEncryptionMode.AesEcb
            ? OpsStreamHelper.AlignUp(entry.Size, OpsConstants.AES_BLOCK_SIZE)
            : entry.Size);

        var data = new byte[readSize];
        await OpsStreamHelper.ReadExactAsync(stream, data, 0, readSize, cancellationToken).ConfigureAwait(false);

        if (mode == OpsEncryptionMode.None)
            return data.Length == entry.Size ? data : data.AsSpan(0, (int)entry.Size).ToArray();

        try
        {
            var decrypted = _cryptoProvider.Decrypt(data, mode, key, variant);
            return decrypted.Length == entry.Size ? decrypted : decrypted.AsSpan(0, (int)entry.Size).ToArray();
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            _logger.Warning($"Failed to decrypt entry '{entry.Name}': {ex.Message}", ex);

            if (throwOnDecryptionFailure)
                throw new OpsDecryptionException($"Failed to decrypt entry '{entry.Name}'", ex);

            return data.AsSpan(0, (int)entry.Size).ToArray();
        }
    }

    private byte[] ReadRawEntry(Stream stream, OpsEntry entry, OpsEncryptionMode mode)
    {
        int readSize = (int)(mode == OpsEncryptionMode.AesEcb
            ? OpsStreamHelper.AlignUp(entry.Size, OpsConstants.AES_BLOCK_SIZE)
            : entry.Size);

        var data = new byte[readSize];
        OpsStreamHelper.ReadExact(stream, data, 0, readSize);
        return data.AsSpan(0, (int)entry.Size).ToArray();
    }

    /// <summary>
    /// <para>枚举OPS固件包中的所有条目，仅读取条目元数据而不读取数据内容。
    /// 此方法使用延迟枚举（yield return），实现真正的流式读取，避免一次性加载所有条目到内存。</para>
    /// Enumerates all entries in the OPS firmware package, reading only entry metadata without data content.
    /// This method uses lazy enumeration (yield return) for true streaming, avoiding loading all entries into memory at once.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <returns>
    /// <para>延迟枚举的条目序列。</para>
    /// A lazily enumerable sequence of entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="filePath"/> 为 null。</para>
    /// <paramref name="filePath"/> is null.
    /// </exception>
    /// <exception cref="FileNotFoundException">
    /// <para>指定路径的文件不存在。</para>
    /// The file at the specified path does not exist.
    /// </exception>
    /// <exception cref="InvalidOpsFormatException">
    /// <para>文件格式无效。</para>
    /// The file format is invalid.
    /// </exception>
    public IEnumerable<OpsEntry> EnumerateEntries(string filePath)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        var header = ReadHeader(stream);

        for (int i = 0; i < header.EntryCount; i++)
        {
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            OpsStreamHelper.ReadExact(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE);
            yield return OpsEntry.FromBytes(entryData);
        }
    }

    /// <summary>
    /// <para>从流中枚举OPS固件包中的所有条目，使用延迟枚举实现流式读取。
    /// 此方法不拥有流的所有权，不会释放传入的流。</para>
    /// Enumerates all entries in the OPS firmware package from a stream using lazy enumeration.
    /// This method does not take ownership of the stream and will not dispose it.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <returns>
    /// <para>延迟枚举的条目序列。</para>
    /// A lazily enumerable sequence of entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="stream"/> 为 null。</para>
    /// <paramref name="stream"/> is null.
    /// </exception>
    public IEnumerable<OpsEntry> EnumerateEntriesFromStream(Stream stream)
    {
        Guard.ThrowIfNull(stream);

        var header = ReadHeader(stream);

        for (int i = 0; i < header.EntryCount; i++)
        {
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            OpsStreamHelper.ReadExact(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE);
            yield return OpsEntry.FromBytes(entryData);
        }
    }

    /// <summary>
    /// <para>异步枚举OPS固件包中的所有条目，使用异步迭代器实现真正的流式读取。</para>
    /// Asynchronously enumerates all entries in the OPS firmware package using an async iterator for true streaming.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>异步枚举的条目序列。</para>
    /// An asynchronously enumerable sequence of entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="filePath"/> 为 null。</para>
    /// <paramref name="filePath"/> is null.
    /// </exception>
    /// <exception cref="FileNotFoundException">
    /// <para>指定路径的文件不存在。</para>
    /// The file at the specified path does not exist.
    /// </exception>
    /// <exception cref="InvalidOpsFormatException">
    /// <para>文件格式无效。</para>
    /// The file format is invalid.
    /// </exception>
    public async IAsyncEnumerable<OpsEntry> EnumerateEntriesAsync(string filePath, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);

        for (int i = 0; i < header.EntryCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            await OpsStreamHelper.ReadExactAsync(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE, cancellationToken).ConfigureAwait(false);
            yield return OpsEntry.FromBytes(entryData);
        }
    }

    /// <summary>
    /// <para>异步从流中枚举OPS固件包中的所有条目。
    /// 此方法不拥有流的所有权，不会释放传入的流。</para>
    /// Asynchronously enumerates all entries in the OPS firmware package from a stream.
    /// This method does not take ownership of the stream and will not dispose it.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>异步枚举的条目序列。</para>
    /// An asynchronously enumerable sequence of entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="stream"/> 为 null。</para>
    /// <paramref name="stream"/> is null.
    /// </exception>
    public async IAsyncEnumerable<OpsEntry> EnumerateEntriesFromStreamAsync(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(stream);

        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);

        for (int i = 0; i < header.EntryCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entryData = new byte[OpsConstants.ENTRY_HEADER_SIZE];
            await OpsStreamHelper.ReadExactAsync(stream, entryData, 0, OpsConstants.ENTRY_HEADER_SIZE, cancellationToken).ConfigureAwait(false);
            yield return OpsEntry.FromBytes(entryData);
        }
    }

    /// <summary>
    /// <para>打开指定条目的数据流，无需提取到磁盘即可读取条目内容。
    /// 返回的流由调用方负责释放；关闭返回的流不会关闭底层文件流。
    /// 对加密条目会自动解密。</para>
    /// Opens a data stream for the specified entry, allowing reading entry content without extracting to disk.
    /// The returned stream is owned by the caller and must be disposed. Closing the returned stream
    /// does not close the underlying file stream. Encrypted entries are automatically decrypted.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="entry">
    /// <para>要读取的条目，通常通过 <see cref="EnumerateEntries"/> 或 <see cref="ReadMetadata"/> 获取。</para>
    /// The entry to read, typically obtained via <see cref="EnumerateEntries"/> or <see cref="ReadMetadata"/>.
    /// </param>
    /// <returns>
    /// <para>包含条目解密后数据的 <see cref="Stream"/>。调用方负责释放此流。</para>
    /// A <see cref="Stream"/> containing the decrypted entry data. The caller is responsible for disposing this stream.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="filePath"/> 或 <paramref name="entry"/> 为 null。</para>
    /// <paramref name="filePath"/> or <paramref name="entry"/> is null.
    /// </exception>
    /// <exception cref="FileNotFoundException">
    /// <para>指定路径的文件不存在。</para>
    /// The file at the specified path does not exist.
    /// </exception>
    /// <exception cref="InvalidOpsFormatException">
    /// <para>文件格式无效。</para>
    /// The file format is invalid.
    /// </exception>
    /// <exception cref="OpsDecryptionException">
    /// <para>解密条目数据失败。</para>
    /// Failed to decrypt the entry data.
    /// </exception>
    /// <remarks>
    /// <para><inheritdoc cref="OpenEntryStream(string, OpsEntry)" path="/summary"/></para>
    /// <para>注意：不支持同时打开多个 EntryStream；必须在上一个 Stream 关闭后再打开下一个。</para>
    /// Note: Opening multiple entry streams concurrently is not supported;
    /// the previous stream must be closed before opening the next one.
    /// </remarks>
    public Stream OpenEntryStream(string filePath, OpsEntry entry)
    {
        Guard.ThrowIfNull(filePath);
        Guard.ThrowIfNull(entry);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);

        try
        {
            var header = ReadHeader(stream);
            byte[]? sampleData = null;
            if (header.Mode == OpsEncryptionMode.AesEcb && entry.Size > 0)
            {
                var entries = ReadEntryHeaders(stream, header);
                var targetEntry = entries.FirstOrDefault(e => e.Name == entry.Name && e.Offset == entry.Offset);
                if (targetEntry != null && targetEntry.Size > 0)
                {
                    stream.Position = targetEntry.Offset;
                    int sampleSize = (int)OpsStreamHelper.AlignUp(Math.Min(targetEntry.Size, 4096), OpsConstants.AES_BLOCK_SIZE);
                    sampleData = new byte[sampleSize];
                    OpsStreamHelper.ReadExact(stream, sampleData, 0, sampleSize);
                }
            }
            else if (header.Mode == OpsEncryptionMode.SBox && entry.Size > 0)
            {
                var entries = ReadEntryHeaders(stream, header);
                var targetEntry = entries.FirstOrDefault(e => e.Name == entry.Name && e.Offset == entry.Offset);
                if (targetEntry != null && targetEntry.Size > 0)
                {
                    stream.Position = targetEntry.Offset;
                    int sampleSize = (int)Math.Min(targetEntry.Size, 4096);
                    sampleData = new byte[sampleSize];
                    OpsStreamHelper.ReadExact(stream, sampleData, 0, sampleSize);
                }
            }

            var (key, variant) = AutoResolveKey(header.Mode, sampleData);

            stream.Position = entry.Offset;
            var data = ReadAndDecryptEntry(stream, entry, header.Mode, key, variant, true);

            stream.Dispose();
            return new MemoryStream(data);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// <para>异步打开指定条目的数据流，无需提取到磁盘即可读取条目内容。
    /// 返回的流由调用方负责释放；关闭返回的流不会关闭底层文件流。
    /// 对加密条目会自动解密。</para>
    /// Asynchronously opens a data stream for the specified entry, allowing reading entry content
    /// without extracting to disk. The returned stream is owned by the caller and must be disposed.
    /// Closing the returned stream does not close the underlying file stream.
    /// Encrypted entries are automatically decrypted.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="entry">
    /// <para>要读取的条目，通常通过 <see cref="EnumerateEntriesAsync"/> 或 <see cref="ReadMetadataAsync"/> 获取。</para>
    /// The entry to read, typically obtained via <see cref="EnumerateEntriesAsync"/> or <see cref="ReadMetadataAsync"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含条目解密后数据的 <see cref="Stream"/>。调用方负责释放此流。</para>
    /// A <see cref="Stream"/> containing the decrypted entry data. The caller is responsible for disposing this stream.
    /// </returns>
    public async ValueTask<Stream> OpenEntryStreamAsync(string filePath, OpsEntry entry, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);
        Guard.ThrowIfNull(entry);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

        try
        {
            var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
            byte[]? sampleData = null;
            if (header.Mode != OpsEncryptionMode.None && entry.Size > 0)
            {
                var entries = await ReadEntryHeadersAsync(stream, header, cancellationToken).ConfigureAwait(false);
                var targetEntry = entries.FirstOrDefault(e => e.Name == entry.Name && e.Offset == entry.Offset);
                if (targetEntry != null && targetEntry.Size > 0)
                {
                    stream.Position = targetEntry.Offset;
                    int rawSampleSize = (int)Math.Min(targetEntry.Size, 4096u);
                    int sampleSize = header.Mode == OpsEncryptionMode.AesEcb
                        ? (int)OpsStreamHelper.AlignUp((uint)rawSampleSize, (uint)OpsConstants.AES_BLOCK_SIZE)
                        : rawSampleSize;
                    sampleData = new byte[sampleSize];
                    await OpsStreamHelper.ReadExactAsync(stream, sampleData, 0, sampleSize, cancellationToken).ConfigureAwait(false);
                }
            }

            var (key, variant) = AutoResolveKey(header.Mode, sampleData);

            stream.Position = entry.Offset;
            var data = await ReadAndDecryptEntryAsync(stream, entry, header.Mode, key, variant, cancellationToken, true).ConfigureAwait(false);

            stream.Dispose();
            return new MemoryStream(data);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// <para>验证OPS固件包的完整性，检查头部格式和条目数据的合法性。</para>
    /// Verifies the integrity of an OPS firmware package, checking header format and entry data validity.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="progress">
    /// <para>可选的验证进度报告器。</para>
    /// Optional verification progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含验证结果的 <see cref="OpsVerifyResult"/> 对象。</para>
    /// An <see cref="OpsVerifyResult"/> object containing the verification result.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="filePath"/> 为 null。</para>
    /// <paramref name="filePath"/> is null.
    /// </exception>
    /// <exception cref="FileNotFoundException">
    /// <para>指定路径的文件不存在。</para>
    /// The file at the specified path does not exist.
    /// </exception>
    public OpsVerifyResult Verify(string filePath, IProgress<OpsVerifyProgress>? progress = null)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
        return VerifyCore(stream, progress);
    }

    /// <summary>
    /// <para>从流中验证OPS固件包的完整性。</para>
    /// Verifies the integrity of an OPS firmware package from a stream.
    /// </summary>
    /// <param name="stream">
    /// <para>包含OPS固件数据的流。</para>
    /// The stream containing OPS firmware data.
    /// </param>
    /// <param name="progress">
    /// <para>可选的验证进度报告器。</para>
    /// Optional verification progress reporter.
    /// </param>
    /// <returns>
    /// <para>包含验证结果的 <see cref="OpsVerifyResult"/> 对象。</para>
    /// An <see cref="OpsVerifyResult"/> object containing the verification result.
    /// </returns>
    public OpsVerifyResult VerifyFromStream(Stream stream, IProgress<OpsVerifyProgress>? progress = null)
    {
        Guard.ThrowIfNull(stream);

        return VerifyCore(stream, progress);
    }

    /// <summary>
    /// <para>异步验证OPS固件包的完整性。</para>
    /// Asynchronously verifies the integrity of an OPS firmware package.
    /// </summary>
    /// <param name="filePath">
    /// <para>OPS固件包文件的路径。</para>
    /// The path to the OPS firmware package file.
    /// </param>
    /// <param name="progress">
    /// <para>可选的验证进度报告器。</para>
    /// Optional verification progress reporter.
    /// </param>
    /// <param name="cancellationToken">
    /// <para>取消令牌。</para>
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <para>包含验证结果的 <see cref="OpsVerifyResult"/> 对象。</para>
    /// An <see cref="OpsVerifyResult"/> object containing the verification result.
    /// </returns>
    public async Task<OpsVerifyResult> VerifyAsync(string filePath, IProgress<OpsVerifyProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("OPS file not found.", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await VerifyCoreAsync(stream, cancellationToken, progress).ConfigureAwait(false);
    }

    private OpsVerifyResult VerifyCore(Stream stream, IProgress<OpsVerifyProgress>? progress)
    {
        _logger.Information("Verifying OPS file");

        var header = ReadHeader(stream);
        var entries = ReadEntryHeaders(stream, header);
        var verifyEntries = new List<OpsVerifyEntry>();

        if (!header.VerifyChecksum())
        {
            _logger.Warning("Header checksum verification failed");
        }

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            progress?.Report(new OpsVerifyProgress(entries.Count, i, entry.Name));

            var verifyEntry = VerifyEntry(stream, entry, header);
            verifyEntries.Add(verifyEntry);
        }

        progress?.Report(new OpsVerifyProgress(entries.Count, entries.Count, ""));

        return new OpsVerifyResult
        {
            IsValid = header.VerifyChecksum() && verifyEntries.All(e => e.IsValid),
            Entries = verifyEntries
        };
    }

    private async Task<OpsVerifyResult> VerifyCoreAsync(Stream stream, CancellationToken cancellationToken, IProgress<OpsVerifyProgress>? progress)
    {
        _logger.Information("Verifying OPS file");

        var header = await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
        var entries = await ReadEntryHeadersAsync(stream, header, cancellationToken).ConfigureAwait(false);
        var verifyEntries = new List<OpsVerifyEntry>();

        if (!header.VerifyChecksum())
        {
            _logger.Warning("Header checksum verification failed");
        }

        for (int i = 0; i < entries.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entry = entries[i];
            progress?.Report(new OpsVerifyProgress(entries.Count, i, entry.Name));

            var verifyEntry = VerifyEntry(stream, entry, header);
            verifyEntries.Add(verifyEntry);
        }

        progress?.Report(new OpsVerifyProgress(entries.Count, entries.Count, ""));

        return new OpsVerifyResult
        {
            IsValid = header.VerifyChecksum() && verifyEntries.All(e => e.IsValid),
            Entries = verifyEntries
        };
    }

    private OpsVerifyEntry VerifyEntry(Stream stream, OpsEntry entry, OpsHeader header)
    {
        if (entry.Offset > header.FileSize)
        {
            return new OpsVerifyEntry
            {
                Name = entry.Name,
                IsValid = false,
                ErrorMessage = $"Entry offset ({entry.Offset}) exceeds file size ({header.FileSize})"
            };
        }

        if (entry.Offset + entry.Size > header.FileSize)
        {
            return new OpsVerifyEntry
            {
                Name = entry.Name,
                IsValid = false,
                ErrorMessage = $"Entry end ({entry.Offset + entry.Size}) exceeds file size ({header.FileSize})"
            };
        }

        if (string.IsNullOrEmpty(entry.Name))
        {
            return new OpsVerifyEntry
            {
                Name = entry.Name,
                IsValid = false,
                ErrorMessage = "Entry name is empty"
            };
        }

        return new OpsVerifyEntry
        {
            Name = entry.Name,
            IsValid = true
        };
    }

    private (byte[]? Key, int Variant) AutoResolveKey(OpsEncryptionMode mode, byte[]? sampleData)
    {
        if (mode == OpsEncryptionMode.None)
            return (null, 0);

        if (mode == OpsEncryptionMode.SBox && sampleData != null)
        {
            var sboxResult = OpsKeyDetector.DetectSBoxKey(sampleData);
            if (sboxResult.Found && sboxResult.Key != null)
            {
                _logger.Information($"Auto-resolved SBox key: index {sboxResult.KeyIndex}, name {sboxResult.KeyName}");
                return (sboxResult.Key, sboxResult.KeyIndex);
            }

            _logger.Warning("Could not auto-resolve SBox key from known keys");
            return (null, 0);
        }

        if (mode == OpsEncryptionMode.AesEcb && sampleData != null)
        {
            if (_cryptoProvider.TryDecryptWithKnownKeys(sampleData, out _, out var keyIndex))
            {
                _logger.Information($"Auto-resolved AES key: index {keyIndex}");
                return (OpsKeyProvider.GetKey(keyIndex), 0);
            }

            _logger.Warning("Could not auto-resolve AES key from known keys");
        }

        return (null, 0);
    }

    private static void ValidateEntryPath(string entryName, string outputDir)
    {
        if (string.IsNullOrEmpty(entryName))
            throw new InvalidOpsFormatException("Entry name is empty or null.");

        if (entryName.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) >= 0)
        {
            var parts = entryName.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                if (part == "." || part == "..")
                    throw new InvalidOpsFormatException($"Entry name '{entryName}' contains path traversal component.");
            }
        }

        var fullPath = Path.GetFullPath(Path.Combine(outputDir, entryName));
        var fullOutputDir = Path.GetFullPath(outputDir);
        if (!fullPath.StartsWith(fullOutputDir, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOpsFormatException($"Entry name '{entryName}' resolves to a path outside the output directory.");
    }
}
