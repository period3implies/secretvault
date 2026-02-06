# SecretVault

A simple, secure desktop application for storing secrets (API keys, passwords, tokens) organized by project. Built with C# and Avalonia UI.

## Features

- **AES-256-GCM encryption** - Your secrets are encrypted with a master password using industry-standard cryptography
- **iCloud sync** - Vault file stored in iCloud Drive, automatically syncs across your Macs
- **Hierarchical organization** - Organize secrets in nested folders/projects
- **Clipboard copy** - One-click copy to clipboard
- **Show/hide values** - Toggle visibility of secret values
- **Cross-platform** - Built on Avalonia, can be compiled for macOS, Windows, and Linux

## Installation

### macOS (Apple Silicon)

```bash
# Clone the repo
git clone https://github.com/yourusername/secretvault.git
cd secretvault

# Build and publish
dotnet publish -c Release -r osx-arm64 --self-contained true -o ./publish

# Create app bundle
mkdir -p ./SecretVault.app/Contents/MacOS
cp -r ./publish/* ./SecretVault.app/Contents/MacOS/
cp ./SecretVault.app/Contents/Info.plist ./SecretVault.app/Contents/  # Already included

# Install
cp -r ./SecretVault.app /Applications/
```

### macOS (Intel)

```bash
dotnet publish -c Release -r osx-x64 --self-contained true -o ./publish
```

### Windows

```bash
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish
```

### Linux

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -o ./publish
```

## Usage

1. **First launch**: Enter a master password to create a new vault
2. **Add folders**: Type a folder name and click "+ Add Folder" to organize by project
3. **Add secrets**: Select a folder, enter key/value, click "+ Add"
4. **Copy to clipboard**: Click the 📋 button
5. **Show/hide**: Click the 👁️ button to toggle visibility
6. **Lock**: Click "🔒 Lock" when done

## Vault Location

The encrypted vault is stored at:
```
~/Library/Mobile Documents/com~apple~CloudDocs/SecretVault/vault.enc
```

This location syncs automatically via iCloud Drive. If you lose your Mac, the vault is recoverable from iCloud with your master password.

## Security

- **Encryption**: AES-256-GCM (authenticated encryption)
- **Key derivation**: PBKDF2-SHA256 with 100,000 iterations
- **Salt**: Random 16-byte salt per vault
- **No plaintext**: Secrets are never written to disk unencrypted

## Project Structure

```
SecretVault/
├── Models/
│   └── VaultNode.cs        # Data model for vault tree structure
├── Services/
│   ├── CryptoService.cs    # AES-256-GCM encryption/decryption
│   └── VaultService.cs     # Vault file operations, CRUD for secrets
├── ViewModels/
│   └── MainViewModel.cs    # UI state and business logic
├── MainWindow.axaml        # UI layout (Avalonia XAML)
├── MainWindow.axaml.cs     # UI event handlers
├── App.axaml               # Application definition
├── Program.cs              # Entry point
└── SecretVault.csproj      # Project file
```

## Requirements

- .NET 9.0+ SDK (for building)
- macOS 11.0+ / Windows 10+ / Linux (for running)

## License

MIT License - see [LICENSE](LICENSE)
