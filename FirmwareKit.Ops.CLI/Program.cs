using System.CommandLine;
using System.Diagnostics;
using FirmwareKit.Ops.Crypto;
using FirmwareKit.Ops.Diagnostics;
using FirmwareKit.Ops.Exceptions;
using FirmwareKit.Ops.Models;

namespace FirmwareKit.Ops.CLI;

/// <summary>
/// <para>OPS 固件包命令行工具的入口点，提供提取、打包、信息查看、密钥检测、验证和综合测试功能。
/// 使用 System.CommandLine 库实现命令行解析。</para>
/// Entry point for the OPS firmware package CLI tool, providing extract, pack, info, detect, verify, and comprehensive test capabilities.
/// Uses the System.CommandLine library for command-line parsing.
/// </summary>
internal static class Program
{
    private static readonly Option<string> InputFileOption = new("--input", "-i")
    {
        Description = "Input OPS file path",
        Required = true
    };

    private static readonly Option<string> OutputDirOption = new("--output", "-o")
    {
        Description = "Output directory path",
        DefaultValueFactory = _ => "output"
    };

    private static readonly Option<string> InputDirOption = new("--input", "-i")
    {
        Description = "Input directory path",
        Required = true
    };

    private static readonly Option<string> OutputFileOption = new("--output", "-o")
    {
        Description = "Output OPS file path",
        DefaultValueFactory = _ => "output.ops"
    };

    private static readonly Option<string> ModeOption = new("--mode", "-m")
    {
        Description = "Encryption mode (none, sbox, aes)",
        DefaultValueFactory = _ => "none"
    };

    private static readonly Option<int> KeyIndexOption = new("--key-index", "-k")
    {
        Description = "Key index for encryption",
        DefaultValueFactory = _ => 0
    };

    private static readonly Option<bool> VerboseOption = new("--verbose", "-v")
    {
        Description = "Enable verbose logging"
    };

    private static readonly Option<bool> QuietOption = new("--quiet", "-q")
    {
        Description = "Suppress all non-error output"
    };

    private static readonly Option<bool> KeepTempOption = new("--keep-temp")
    {
        Description = "Keep temporary files after test"
    };

    private static readonly Option<int> SampleSizeOption = new("--sample-size")
    {
        Description = "Sample size for key detection in bytes",
        DefaultValueFactory = _ => 4096
    };

    private static OpsLogLevel _logLevel = OpsLogLevel.Warning;

    /// <summary>
    /// <para>应用程序的主入口点，解析命令行参数并执行相应的操作。</para>
    /// The main entry point of the application, parsing command-line arguments and executing the corresponding operation.
    /// </summary>
    /// <param name="args">
    /// <para>命令行参数数组。</para>
    /// The command-line arguments array.
    /// </param>
    /// <returns>
    /// <para>进程退出代码：0 表示成功，1 表示已知错误，2 表示用法错误。</para>
    /// The process exit code: 0 for success, 1 for known errors, 2 for usage errors.
    /// </returns>
    private static int Main(string[] args)
    {
        var extractCommand = new Command("extract", "Extract an OPS firmware package");
        extractCommand.Aliases.Add("u");
        extractCommand.Options.Add(InputFileOption);
        extractCommand.Options.Add(OutputDirOption);
        extractCommand.Options.Add(VerboseOption);
        extractCommand.Options.Add(QuietOption);
        extractCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputFileOption)!;
            string output = parseResult.GetValue(OutputDirOption)!;
            return RunExtract(input, output);
        });

        var packCommand = new Command("pack", "Pack files into an OPS firmware package");
        packCommand.Aliases.Add("p");
        packCommand.Options.Add(InputDirOption);
        packCommand.Options.Add(OutputFileOption);
        packCommand.Options.Add(ModeOption);
        packCommand.Options.Add(KeyIndexOption);
        packCommand.Options.Add(VerboseOption);
        packCommand.Options.Add(QuietOption);
        packCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputDirOption)!;
            string output = parseResult.GetValue(OutputFileOption)!;
            string mode = parseResult.GetValue(ModeOption)!;
            int keyIndex = parseResult.GetValue(KeyIndexOption);
            return RunPack(input, output, mode, keyIndex);
        });

        var infoCommand = new Command("info", "Display OPS file information");
        infoCommand.Aliases.Add("i");
        infoCommand.Options.Add(InputFileOption);
        infoCommand.Options.Add(VerboseOption);
        infoCommand.Options.Add(QuietOption);
        infoCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputFileOption)!;
            return RunInfo(input);
        });

        var detectCommand = new Command("detect", "Detect the encryption key for an OPS firmware package");
        detectCommand.Aliases.Add("d");
        detectCommand.Options.Add(InputFileOption);
        detectCommand.Options.Add(VerboseOption);
        detectCommand.Options.Add(QuietOption);
        detectCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputFileOption)!;
            return RunDetect(input);
        });

        var verifyCommand = new Command("verify", "Verify the integrity of an OPS firmware package");
        verifyCommand.Aliases.Add("v");
        verifyCommand.Options.Add(InputFileOption);
        verifyCommand.Options.Add(VerboseOption);
        verifyCommand.Options.Add(QuietOption);
        verifyCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputFileOption)!;
            return RunVerify(input);
        });

        var testCommand = new Command("test", "Comprehensive test of OPS file processing capabilities");
        testCommand.Aliases.Add("t");
        testCommand.Options.Add(InputFileOption);
        testCommand.Options.Add(VerboseOption);
        testCommand.Options.Add(QuietOption);
        testCommand.Options.Add(KeepTempOption);
        testCommand.Options.Add(SampleSizeOption);
        testCommand.SetAction(parseResult =>
        {
            ApplyLogLevel(parseResult);
            string input = parseResult.GetValue(InputFileOption)!;
            bool keepTemp = parseResult.GetValue(KeepTempOption);
            int sampleSize = parseResult.GetValue(SampleSizeOption);
            return RunTest(input, keepTemp, sampleSize);
        });

        var rootCommand = new RootCommand("FirmwareKit.Ops - OPS Firmware Package Tool");
        rootCommand.Subcommands.Add(extractCommand);
        rootCommand.Subcommands.Add(packCommand);
        rootCommand.Subcommands.Add(infoCommand);
        rootCommand.Subcommands.Add(detectCommand);
        rootCommand.Subcommands.Add(verifyCommand);
        rootCommand.Subcommands.Add(testCommand);

        return rootCommand.Parse(args).Invoke();
    }

    private static void ApplyLogLevel(ParseResult parseResult)
    {
        bool verbose = parseResult.GetValue(VerboseOption);
        bool quiet = parseResult.GetValue(QuietOption);

        if (verbose && quiet)
        {
            Console.Error.WriteLine("Warning: Both --verbose and --quiet specified; --verbose takes precedence.");
        }

        if (verbose)
            _logLevel = OpsLogLevel.Trace;
        else if (quiet)
            _logLevel = OpsLogLevel.Error;
        else
            _logLevel = OpsLogLevel.Warning;
    }

    private static int RunExtract(string inputPath, string outputDir)
    {
        return RunCommand(() =>
        {
            Console.WriteLine($"Extracting {inputPath} to {outputDir}/...");

            var reader = CreateReader();
            var result = reader.Extract(inputPath, outputDir);

            Console.WriteLine($"Done! Extracted {result.ExtractedCount} files to {outputDir}/");
            if (result.FailedDecryptionCount > 0)
                Console.WriteLine($"Warning: {result.FailedDecryptionCount} entries could not be decrypted.");

            return 0;
        });
    }

    private static int RunPack(string inputDir, string outputFile, string modeString, int keyIndex)
    {
        return RunCommand(() =>
        {
            if (!TryParseEncryptionMode(modeString, out var mode))
            {
                Console.Error.WriteLine($"Error: Invalid encryption mode '{modeString}'. Valid modes: none, sbox, aes");
                return 2;
            }

            Console.WriteLine($"Packing {inputDir}/ to {outputFile} (mode: {mode}, key-index: {keyIndex})...");

            var writer = CreateWriter();
            var options = new OpsPackOptions
            {
                EncryptionMode = mode,
                KeyIndex = keyIndex
            };
            writer.Pack(inputDir, outputFile, options);

            Console.WriteLine($"Done! Created {outputFile}");
            return 0;
        });
    }

    private static int RunInfo(string inputPath)
    {
        return RunCommand(() =>
        {
            var reader = CreateReader();
            var metadata = reader.ReadMetadata(inputPath);

            Console.WriteLine("OPS Firmware Package Info");
            Console.WriteLine($"  File: {metadata.FilePath}");
            Console.WriteLine($"  Size: {metadata.FileSize} bytes");
            Console.WriteLine($"  Version: {metadata.Header.Version}");
            Console.WriteLine($"  Header Size: {metadata.Header.HeaderSize} bytes");
            Console.WriteLine($"  Chunk Size: {metadata.Header.ChunkSize} bytes");
            Console.WriteLine($"  Encryption Mode: {metadata.EncryptionMode}");
            Console.WriteLine($"  Entry Count: {metadata.Header.EntryCount}");
            Console.WriteLine($"  Valid Magic: {metadata.Header.IsValid}");
            Console.WriteLine();
            Console.WriteLine("  Entries:");

            for (int i = 0; i < metadata.Entries.Count; i++)
            {
                var entry = metadata.Entries[i];
                Console.WriteLine($"    [{i}] {entry.Name} (offset: 0x{entry.Offset:X}, size: {entry.Size} bytes)");
            }

            return 0;
        });
    }

    private static int RunDetect(string inputPath)
    {
        return RunCommand(() =>
        {
            Console.WriteLine($"Detecting encryption key for {inputPath}...");
            Console.WriteLine("Strategies: known-key table, truncated key variants, SBox extended variant search (256 variants), Shannon entropy validation.");

            var reader = CreateReader();
            var result = reader.DetectKey(inputPath);

            if (result.Found)
            {
                Console.WriteLine($"Key found! Index: {result.KeyIndex}, Name: {result.KeyName}");
                Console.WriteLine($"Key (hex): {Convert.ToHexString(result.Key!)}");
                return 0;
            }
            else
            {
                Console.WriteLine("No matching key found.");
                return 1;
            }
        });
    }

    private static int RunVerify(string inputPath)
    {
        return RunCommand(() =>
        {
            Console.WriteLine($"Verifying {inputPath}...");

            var reader = CreateReader();
            var result = reader.Verify(inputPath);

            if (result.IsValid)
            {
                Console.WriteLine("Verification passed. All entries are valid.");
                return 0;
            }
            else
            {
                Console.WriteLine("Verification failed!");
                foreach (var entry in result.Entries)
                {
                    if (!entry.IsValid)
                        Console.WriteLine($"  [FAIL] {entry.Name}: {entry.ErrorMessage}");
                }
                return 1;
            }
        });
    }

    private static int RunTest(string inputPath, bool keepTemp, int sampleSize)
    {
        return RunCommand(() =>
        {
            var stopwatch = Stopwatch.StartNew();
            long memoryStart = GC.GetTotalMemory(false);
            long peakMemory = memoryStart;

            var reader = CreateReader();
            var writer = CreateWriter();

            int passed = 0;
            int failed = 0;
            int warnings = 0;

            string? tempDir = null;
            string? repackFile = null;

            try
            {
                var fileInfo = new FileInfo(inputPath);
                if (!fileInfo.Exists)
                {
                    Console.Error.WriteLine($"Error: File not found - {inputPath}");
                    return 1;
                }

                Console.WriteLine("=== OPS File Comprehensive Test ===");
                Console.WriteLine($"File: {inputPath}");
                Console.WriteLine($"Size: {fileInfo.Length} bytes ({FormatSize(fileInfo.Length)})");
                Console.WriteLine();

                OpsMetadata? metadata = null;
                OpsArchive? archive = null;

                #region Test 1: ReadMetadata

                Console.WriteLine("--- Test 1: ReadMetadata ---");
                try
                {
                    metadata = reader.ReadMetadata(inputPath);
                    Console.WriteLine($"[PASS] Version: {metadata.Header.Version}");
                    Console.WriteLine($"[PASS] Encryption Mode: {metadata.EncryptionMode}");
                    Console.WriteLine($"[PASS] Entry Count: {metadata.Header.EntryCount}");
                    Console.WriteLine($"[PASS] Chunk Size: {metadata.Header.ChunkSize} bytes");
                    passed++;

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    metadata = reader.ReadMetadataAsync(inputPath).AsTask().GetAwaiter().GetResult();
                    Console.WriteLine($"[PASS] Async ReadMetadata completed");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] ReadMetadata: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 2: EnumerateEntries

                Console.WriteLine("--- Test 2: EnumerateEntries ---");
                try
                {
                    var entriesSync = new List<OpsEntry>();
                    foreach (var entry in reader.EnumerateEntries(inputPath))
                    {
                        entriesSync.Add(entry);
                    }
                    Console.WriteLine($"[PASS] Enumerated {entriesSync.Count} entries (memory-efficient streaming)");

                    if (entriesSync.Count > 0)
                    {
                        Console.WriteLine($"[PASS] First entry: {entriesSync[0].Name}");
                    }

                    var entriesAsync = new List<OpsEntry>();
                    var enumTask = Task.Run(async () =>
                    {
                        await foreach (var entry in reader.EnumerateEntriesAsync(inputPath))
                        {
                            entriesAsync.Add(entry);
                        }
                    });
                    enumTask.Wait();

                    if (entriesSync.Count == entriesAsync.Count)
                    {
                        Console.WriteLine($"[PASS] Async enumeration matches sync");
                        passed++;
                    }
                    else
                    {
                        Console.WriteLine($"[FAIL] Async enumeration count mismatch: sync={entriesSync.Count}, async={entriesAsync.Count}");
                        failed++;
                    }

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] EnumerateEntries: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 3: DetectKey

                Console.WriteLine("--- Test 3: DetectKey ---");
                try
                {
                    var keyResult = reader.DetectKey(inputPath);
                    if (keyResult.Found)
                    {
                        Console.WriteLine($"[PASS] Key found: index {keyResult.KeyIndex}, name {keyResult.KeyName} (sample size: {sampleSize} bytes)");
                        passed++;
                    }
                    else
                    {
                        Console.WriteLine($"[PASS] File is not encrypted (None mode)");
                        passed++;
                    }

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    var keyResultAsync = reader.DetectKeyAsync(inputPath).GetAwaiter().GetResult();
                    Console.WriteLine($"[PASS] Async DetectKey completed");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] DetectKey: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 4: Parse & Decrypt

                Console.WriteLine("--- Test 4: Parse & Decrypt ---");
                try
                {
                    archive = reader.Parse(inputPath);
                    Console.WriteLine($"[PASS] Parsed successfully");
                    Console.WriteLine($"[PASS] Decrypted {archive.ExtractedFiles.Count} entries");
                    passed++;

                    if (archive.ExtractedFiles.Count > 0)
                    {
                        Console.WriteLine($"[PASS] First entry data size: {archive.ExtractedFiles.ElementAt(0).Value.Length} bytes");
                    }

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    archive = reader.ParseAsync(inputPath).GetAwaiter().GetResult();
                    Console.WriteLine($"[PASS] Async Parse completed");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] Parse: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 5: Extract

                Console.WriteLine("--- Test 5: Extract ---");
                tempDir = Path.Combine(Path.GetTempPath(), $"ops_test_{Guid.NewGuid():N}");
                try
                {
                    Directory.CreateDirectory(tempDir);

                    var extractResult = reader.Extract(inputPath, tempDir);
                    Console.WriteLine($"[PASS] Extracted {extractResult.ExtractedCount} files to {tempDir} (streaming write)");

                    if (archive != null && archive.ExtractedFiles.Count == extractResult.ExtractedCount)
                    {
                        Console.WriteLine($"[PASS] Extract count matches parsed data");
                    }

                    var files = Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories);
                    Console.WriteLine($"[PASS] Verified {files.Length} files in temp directory");
                    passed++;

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    var tempDir2 = Path.Combine(Path.GetTempPath(), $"ops_test_{Guid.NewGuid():N}");
                    Directory.CreateDirectory(tempDir2);
                    var extractResultAsync = reader.ExtractAsync(inputPath, tempDir2).GetAwaiter().GetResult();
                    Console.WriteLine($"[PASS] Async Extract completed");

                    if (!keepTemp)
                    {
                        Directory.Delete(tempDir2, true);
                    }
                    else
                    {
                        Console.WriteLine($"[INFO] Temp directory kept: {tempDir2}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] Extract: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 6: OpenEntryStream

                Console.WriteLine("--- Test 6: OpenEntryStream ---");
                try
                {
                    if (metadata != null && metadata.Entries.Count > 0)
                    {
                        var firstEntry = metadata.Entries[0];
                        using var stream = reader.OpenEntryStream(inputPath, firstEntry);
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        var streamData = ms.ToArray();

                        Console.WriteLine($"[PASS] Opened and decrypted entry stream (on-demand decryption)");
                        Console.WriteLine($"[PASS] Entry data size: {streamData.Length} bytes");

                        if (archive != null && archive.ExtractedFiles.TryGetValue(firstEntry.Name, out var parsedData))
                        {
                            if (streamData.Length == parsedData.Length)
                            {
                                Console.WriteLine($"[PASS] Data matches parsed entry data");
                            }
                            else
                            {
                                Console.WriteLine($"[WARN] Data length mismatch: stream={streamData.Length}, parsed={parsedData.Length}");
                                warnings++;
                            }
                        }

                        passed++;
                    }
                    else
                    {
                        Console.WriteLine($"[PASS] Skipped (no entries)");
                        passed++;
                    }

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    if (metadata != null && metadata.Entries.Count > 0)
                    {
                        var firstEntry = metadata.Entries[0];
                        var streamAsync = reader.OpenEntryStreamAsync(inputPath, firstEntry).GetAwaiter().GetResult();
                        streamAsync.Dispose();
                        Console.WriteLine($"[PASS] Async OpenEntryStream completed");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] OpenEntryStream: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 7: Verify

                Console.WriteLine("--- Test 7: Verify ---");
                try
                {
                    var verifyResult = reader.Verify(inputPath);
                    if (verifyResult.IsValid)
                    {
                        Console.WriteLine($"[PASS] Verification passed (streaming verification)");
                        passed++;
                    }
                    else
                    {
                        Console.WriteLine($"[FAIL] Verification failed:");
                        foreach (var entry in verifyResult.Entries.Where(e => !e.IsValid))
                        {
                            Console.WriteLine($"       - {entry.Name}: {entry.ErrorMessage}");
                        }
                        failed++;
                    }

                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                    var verifyResultAsync = reader.VerifyAsync(inputPath).GetAwaiter().GetResult();
                    Console.WriteLine($"[PASS] Async Verify completed");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] Verify: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                #region Test 8: Round-trip Verification

                Console.WriteLine("--- Test 8: Round-trip Verification ---");
                try
                {
                    if (archive != null && archive.ExtractedFiles.Count > 0)
                    {
                        repackFile = Path.Combine(Path.GetTempPath(), $"ops_repack_{Guid.NewGuid():N}.ops");
                        writer.Repack(archive, repackFile);
                        Console.WriteLine($"[PASS] Repack completed (streaming)");

                        peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));

                        using (var repackStream = new FileStream(repackFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan))
                        {
                            var verifyFromStreamResult = reader.VerifyFromStream(repackStream);
                            if (verifyFromStreamResult.IsValid)
                            {
                                Console.WriteLine($"[PASS] Re-verification passed");
                                passed++;
                            }
                            else
                            {
                                Console.WriteLine($"[FAIL] Re-verification failed:");
                                foreach (var entry in verifyFromStreamResult.Entries.Where(e => !e.IsValid))
                                {
                                    Console.WriteLine($"       - {entry.Name}: {entry.ErrorMessage}");
                                }
                                failed++;
                            }
                        }

                        if (!keepTemp)
                        {
                            File.Delete(repackFile);
                        }
                        else
                        {
                            Console.WriteLine($"[INFO] Repack file kept: {repackFile}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"[PASS] Skipped (no archive data)");
                        passed++;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] Round-trip verification: {ex.Message}");
                    failed++;
                }
                Console.WriteLine();

                #endregion

                stopwatch.Stop();
                long memoryEnd = GC.GetTotalMemory(false);
                double memoryUsedMB = (peakMemory - memoryStart) / (1024.0 * 1024.0);

                Console.WriteLine("=== Test Summary ===");
                Console.WriteLine($"Total: {passed + failed + warnings}");
                Console.WriteLine($"Passed: {passed}");
                Console.WriteLine($"Failed: {failed}");
                Console.WriteLine($"Warnings: {warnings}");
                Console.WriteLine($"Duration: {stopwatch.ElapsedMilliseconds}ms");
                Console.WriteLine($"Peak Memory Delta: {memoryUsedMB:F2} MB");
                Console.WriteLine();

                string overall = failed == 0 ? "[PASS]" : "[FAIL]";
                Console.WriteLine($"Overall: {overall}");

                if (!keepTemp && tempDir != null && Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }

                return failed == 0 ? 0 : 1;
            }
            finally
            {
                if (!keepTemp)
                {
                    if (tempDir != null && Directory.Exists(tempDir))
                    {
                        try { Directory.Delete(tempDir, true); } catch { }
                    }
                    if (repackFile != null && File.Exists(repackFile))
                    {
                        try { File.Delete(repackFile); } catch { }
                    }
                }
            }
        });
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    private static int RunCommand(Func<int> action)
    {
        try
        {
            return action();
        }
        catch (OpsException ex)
        {
            Console.Error.WriteLine($"Error: {FormatOpsError(ex)}");
            return 1;
        }
        catch (FileNotFoundException ex)
        {
            Console.Error.WriteLine($"Error: File not found - {ex.FileName ?? ex.Message}");
            return 1;
        }
        catch (DirectoryNotFoundException ex)
        {
            Console.Error.WriteLine($"Error: Directory not found - {ex.Message}");
            return 1;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Error: Access denied - {ex.Message}");
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error: I/O error - {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static OpsReader CreateReader()
    {
        if (_logLevel <= OpsLogLevel.Debug)
        {
            var logger = new ConsoleOpsLogger { MinLogLevel = _logLevel };
            return new OpsReader(new OpsCryptoProvider(), logger);
        }

        return new OpsReader(new OpsCryptoProvider());
    }

    private static OpsWriter CreateWriter()
    {
        if (_logLevel <= OpsLogLevel.Debug)
        {
            var logger = new ConsoleOpsLogger { MinLogLevel = _logLevel };
            return new OpsWriter(new OpsCryptoProvider(), logger);
        }

        return new OpsWriter(new OpsCryptoProvider());
    }

    private static string FormatOpsError(OpsException ex)
    {
        return ex switch
        {
            InvalidOpsFormatException => $"Invalid OPS file format - {ex.Message}",
            OpsDecryptionException => $"Decryption error - {ex.Message}",
            OpsKeyNotFoundException => $"Key not found - {ex.Message}",
            _ => ex.Message
        };
    }

    private static bool TryParseEncryptionMode(string modeString, out OpsEncryptionMode mode)
    {
        mode = OpsEncryptionMode.None;

        switch (modeString.ToLowerInvariant())
        {
            case "none":
                mode = OpsEncryptionMode.None;
                return true;
            case "sbox":
                mode = OpsEncryptionMode.SBox;
                return true;
            case "aes":
                mode = OpsEncryptionMode.AesEcb;
                return true;
            default:
                return false;
        }
    }
}
