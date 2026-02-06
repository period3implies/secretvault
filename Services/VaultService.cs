// MIT License - Copyright (c) 2026 Brad
// See LICENSE file for details

using System;
using System.IO;
using System.Text.Json;
using SecretVault.Models;

namespace SecretVault.Services;

public class VaultService
{
    private readonly CryptoService _crypto = new();
    private readonly string _vaultPath;
    private string? _password;
    private Vault? _vault;

    public bool IsUnlocked => _vault != null && _password != null;
    public Vault? CurrentVault => _vault;

    public VaultService()
    {
        // Store in iCloud Drive for sync
        var iCloudPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library/Mobile Documents/com~apple~CloudDocs/SecretVault");

        Directory.CreateDirectory(iCloudPath);
        _vaultPath = Path.Combine(iCloudPath, "vault.enc");
    }

    public string VaultPath => _vaultPath;
    public bool VaultExists => File.Exists(_vaultPath);

    /// <summary>
    /// Create a new vault with the given password
    /// </summary>
    public void Create(string password)
    {
        if (File.Exists(_vaultPath))
            throw new InvalidOperationException("Vault already exists");

        _password = password;
        _vault = new Vault();
        Save();
    }

    /// <summary>
    /// Unlock existing vault with password
    /// </summary>
    public bool Unlock(string password)
    {
        if (!File.Exists(_vaultPath))
            return false;

        try
        {
            var encrypted = File.ReadAllBytes(_vaultPath);
            var json = _crypto.Decrypt(encrypted, password);
            _vault = JsonSerializer.Deserialize<Vault>(json);
            _password = password;
            return true;
        }
        catch
        {
            _vault = null;
            _password = null;
            return false;
        }
    }

    /// <summary>
    /// Lock the vault (clear from memory)
    /// </summary>
    public void Lock()
    {
        _vault = null;
        _password = null;
    }

    /// <summary>
    /// Save current vault state to disk
    /// </summary>
    public void Save()
    {
        if (_vault == null || _password == null)
            throw new InvalidOperationException("Vault not unlocked");

        var json = JsonSerializer.Serialize(_vault, new JsonSerializerOptions { WriteIndented = false });
        var encrypted = _crypto.Encrypt(json, _password);

        // Write atomically
        var tempPath = _vaultPath + ".tmp";
        File.WriteAllBytes(tempPath, encrypted);
        File.Move(tempPath, _vaultPath, overwrite: true);
    }

    /// <summary>
    /// Change the master password
    /// </summary>
    public void ChangePassword(string newPassword)
    {
        if (!IsUnlocked)
            throw new InvalidOperationException("Vault not unlocked");

        _password = newPassword;
        Save();
    }

    /// <summary>
    /// Navigate to a node by path (e.g., "project/subproject")
    /// </summary>
    public VaultNode? GetNode(string path)
    {
        if (_vault == null) return null;
        if (string.IsNullOrEmpty(path)) return _vault.Root;

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var current = _vault.Root;

        foreach (var part in parts)
        {
            if (!current.Children.TryGetValue(part, out var child))
                return null;
            current = child;
        }

        return current;
    }

    /// <summary>
    /// Create a node at path, creating parents as needed
    /// </summary>
    public VaultNode CreateNode(string path)
    {
        if (_vault == null)
            throw new InvalidOperationException("Vault not unlocked");

        if (string.IsNullOrEmpty(path))
            return _vault.Root;

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var current = _vault.Root;

        foreach (var part in parts)
        {
            if (!current.Children.TryGetValue(part, out var child))
            {
                child = new VaultNode();
                current.Children[part] = child;
            }
            current = child;
        }

        return current;
    }

    /// <summary>
    /// Set a value at a path
    /// </summary>
    public void SetValue(string nodePath, string key, string value)
    {
        var node = CreateNode(nodePath);
        node.Values[key] = value;
        Save();
    }

    /// <summary>
    /// Get a value at a path
    /// </summary>
    public string? GetValue(string nodePath, string key)
    {
        var node = GetNode(nodePath);
        if (node == null) return null;
        return node.Values.TryGetValue(key, out var value) ? value : null;
    }

    /// <summary>
    /// Delete a value
    /// </summary>
    public bool DeleteValue(string nodePath, string key)
    {
        var node = GetNode(nodePath);
        if (node == null) return false;
        var result = node.Values.Remove(key);
        if (result) Save();
        return result;
    }

    /// <summary>
    /// Delete a node and all its children
    /// </summary>
    public bool DeleteNode(string path)
    {
        if (_vault == null) return false;
        if (string.IsNullOrEmpty(path)) return false; // Can't delete root

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return false;

        var parentPath = string.Join('/', parts[..^1]);
        var nodeName = parts[^1];

        var parent = GetNode(parentPath) ?? _vault.Root;
        var result = parent.Children.Remove(nodeName);
        if (result) Save();
        return result;
    }
}
