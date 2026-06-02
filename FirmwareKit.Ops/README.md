# FirmwareKit.Ops

A library for parsing, extracting, and creating OnePlus OPS firmware files.

## Features

- OPS firmware file parsing and creation
- SBox-based stream cipher encryption/decryption
- AES-ECB block cipher encryption/decryption
- Known key table with 4 variants (MainKey, MBox4, MBox5, MBox6)
- Key detection via known-key brute-force
- Sector-aligned data layout
- SHA-256 integrity verification support

## Usage

```csharp
var crypto = new OpsCryptoProvider();

// Read metadata
using var reader = new OpsReader(crypto);
var metadata = reader.ReadMetadata("firmware.ops");
Console.WriteLine($"Version: {metadata.Header.Version}, Entries: {metadata.EntryCount}");

// Extract
reader.Extract("firmware.ops", "./output");

// Parse to memory
var archive = reader.Parse("firmware.ops");

// Pack
using var writer = new OpsWriter(crypto);
writer.Pack("./input_dir", "output.ops", new OpsPackOptions { EncryptionMode = OpsEncryptionMode.None });

// Repack
writer.Repack("original.ops", "./modified_dir", "repacked.ops");

// Detect key
var result = reader.DetectKey("encrypted.ops");
if (result.Found)
    Console.WriteLine($"Key found: {result.KeyName} (index {result.KeyIndex})");
```

## Installation

```bash
Install-Package FirmwareKit.Ops
```
