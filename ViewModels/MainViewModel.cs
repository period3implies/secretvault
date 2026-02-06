// MIT License - Copyright (c) 2026 Brad
// See LICENSE file for details

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using SecretVault.Models;
using SecretVault.Services;

namespace SecretVault.ViewModels;

public class TreeNodeViewModel : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string FullPath { get; set; } = "";
    public ObservableCollection<TreeNodeViewModel> Children { get; } = new();
    public ObservableCollection<SecretViewModel> Secrets { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;
}

public class SecretViewModel : INotifyPropertyChanged
{
    private string _key = "";
    private string _value = "";
    private bool _isValueVisible;

    public string Key
    {
        get => _key;
        set { _key = value; OnPropertyChanged(); }
    }

    public string Value
    {
        get => _value;
        set { _value = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayValue)); }
    }

    public bool IsValueVisible
    {
        get => _isValueVisible;
        set { _isValueVisible = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayValue)); }
    }

    public string DisplayValue => IsValueVisible ? Value : new string('•', Math.Min(Value.Length, 20));

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class MainViewModel : INotifyPropertyChanged
{
    private readonly VaultService _vaultService = new();
    private string _password = "";
    private string _statusMessage = "";
    private bool _isLocked = true;
    private TreeNodeViewModel? _selectedNode;
    private string _newNodeName = "";
    private string _newSecretKey = "";
    private string _newSecretValue = "";

    public ObservableCollection<TreeNodeViewModel> RootNodes { get; } = new();

    public string Password
    {
        get => _password;
        set { _password = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public bool IsLocked
    {
        get => _isLocked;
        set { _isLocked = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsUnlocked)); }
    }

    public bool IsUnlocked => !_isLocked;

    public TreeNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        set { _selectedNode = value; OnPropertyChanged(); }
    }

    public string NewNodeName
    {
        get => _newNodeName;
        set { _newNodeName = value; OnPropertyChanged(); }
    }

    public string NewSecretKey
    {
        get => _newSecretKey;
        set { _newSecretKey = value; OnPropertyChanged(); }
    }

    public string NewSecretValue
    {
        get => _newSecretValue;
        set { _newSecretValue = value; OnPropertyChanged(); }
    }

    public string VaultPath => _vaultService.VaultPath;
    public bool VaultExists => _vaultService.VaultExists;

    public MainViewModel()
    {
        StatusMessage = VaultExists ? "Enter password to unlock" : "Create a new vault";
    }

    public void UnlockOrCreate()
    {
        if (string.IsNullOrEmpty(Password))
        {
            StatusMessage = "Password required";
            return;
        }

        try
        {
            if (VaultExists)
            {
                if (_vaultService.Unlock(Password))
                {
                    IsLocked = false;
                    StatusMessage = "Vault unlocked";
                    RefreshTree();
                }
                else
                {
                    StatusMessage = "Invalid password";
                }
            }
            else
            {
                _vaultService.Create(Password);
                IsLocked = false;
                StatusMessage = "Vault created";
                RefreshTree();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }

        Password = ""; // Clear from UI
    }

    public void Lock()
    {
        _vaultService.Lock();
        IsLocked = true;
        RootNodes.Clear();
        SelectedNode = null;
        StatusMessage = "Vault locked";
    }

    public void AddNode()
    {
        if (string.IsNullOrWhiteSpace(NewNodeName)) return;

        var parentPath = SelectedNode?.FullPath ?? "";
        var newPath = string.IsNullOrEmpty(parentPath) ? NewNodeName : $"{parentPath}/{NewNodeName}";

        _vaultService.CreateNode(newPath);
        _vaultService.Save();
        RefreshTree();
        NewNodeName = "";
        StatusMessage = $"Created: {newPath}";
    }

    public void AddSecret()
    {
        if (SelectedNode == null || string.IsNullOrWhiteSpace(NewSecretKey)) return;

        var keyName = NewSecretKey;
        var value = NewSecretValue ?? "";

        try
        {
            _vaultService.SetValue(SelectedNode.FullPath, keyName, value);

            // Re-select the node to refresh secrets display
            var path = SelectedNode.FullPath;
            RefreshTree();
            SelectedNode = FindNode(RootNodes, path);

            NewSecretKey = "";
            NewSecretValue = "";
            StatusMessage = $"Added secret: {keyName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    public void DeleteSecret(SecretViewModel secret)
    {
        if (SelectedNode == null) return;

        _vaultService.DeleteValue(SelectedNode.FullPath, secret.Key);
        SelectedNode.Secrets.Remove(secret);
        StatusMessage = $"Deleted: {secret.Key}";
    }

    public void DeleteNode()
    {
        if (SelectedNode == null || string.IsNullOrEmpty(SelectedNode.FullPath)) return;

        var path = SelectedNode.FullPath;
        _vaultService.DeleteNode(path);
        RefreshTree();
        SelectedNode = null;
        StatusMessage = $"Deleted: {path}";
    }

    public void CopyToClipboard(string value)
    {
        // Will be wired up in the view
        StatusMessage = "Copied to clipboard";
    }

    private void RefreshTree()
    {
        RootNodes.Clear();
        var vault = _vaultService.CurrentVault;
        if (vault == null) return;

        foreach (var (name, node) in vault.Root.Children.OrderBy(x => x.Key))
        {
            RootNodes.Add(BuildTreeNode(name, name, node));
        }

        // Also show root-level secrets
        if (vault.Root.Values.Any())
        {
            var rootNode = new TreeNodeViewModel { Name = "(root)", FullPath = "" };
            foreach (var (key, value) in vault.Root.Values)
            {
                rootNode.Secrets.Add(new SecretViewModel { Key = key, Value = value });
            }
            RootNodes.Insert(0, rootNode);
        }
    }

    private TreeNodeViewModel BuildTreeNode(string name, string fullPath, VaultNode node)
    {
        var vm = new TreeNodeViewModel { Name = name, FullPath = fullPath };

        foreach (var (childName, childNode) in node.Children.OrderBy(x => x.Key))
        {
            vm.Children.Add(BuildTreeNode(childName, $"{fullPath}/{childName}", childNode));
        }

        foreach (var (key, value) in node.Values.OrderBy(x => x.Key))
        {
            vm.Secrets.Add(new SecretViewModel { Key = key, Value = value });
        }

        return vm;
    }

    private TreeNodeViewModel? FindNode(ObservableCollection<TreeNodeViewModel> nodes, string path)
    {
        foreach (var node in nodes)
        {
            if (node.FullPath == path) return node;
            var found = FindNode(node.Children, path);
            if (found != null) return found;
        }
        return null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
