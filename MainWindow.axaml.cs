// MIT License - Copyright (c) 2026 Brad
// See LICENSE file for details

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using SecretVault.ViewModels;

namespace SecretVault;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext!;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnUnlockClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.UnlockOrCreate();
    }

    private void OnLockClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.Lock();
    }

    private void OnAddNodeClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.AddNode();
    }

    private void OnAddSecretClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.AddSecret();
    }

    private void OnDeleteSecretClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is SecretViewModel secret)
        {
            ViewModel.DeleteSecret(secret);
        }
    }

    private void OnDeleteNodeClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.DeleteNode();
    }

    private void OnToggleVisibility(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is SecretViewModel secret)
        {
            secret.IsValueVisible = !secret.IsValueVisible;
        }
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is SecretViewModel secret)
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard != null)
            {
                await clipboard.SetTextAsync(secret.Value);
                ViewModel.CopyToClipboard(secret.Value);
            }
        }
    }
}
