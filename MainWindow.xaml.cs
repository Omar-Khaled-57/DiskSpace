using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DiskSpace;

// The app's single window. It owns the scanned tree, fills the list, and handles scan/delete.
public partial class MainWindow : Window
{
    // Rows shown in the list. Rebuilt from _current on RefreshEntries().
    private readonly ObservableCollection<DiskSpaceEntry> _entries = new();

    private FolderNode? _root;    // Root of the scanned tree.
    private FolderNode? _current; // Folder currently shown (can drill in).
    private string _rootPath = ""; // Scan root path. Used by Refresh + drive info.
    private CancellationTokenSource? _cts; // Cancels a previous scan when rescanning.
    private DateTime? _lastScanned; // When the current tree was built.

    // Blue header loading bar state (see dev/loading bar.txt).
    private DispatcherTimer? _loadingTimer;       // Trickles progress while busy.
    private DispatcherTimer? _loadingResetTimer;  // Clears the bar after the fade-out.
    private double _loadingProgress;              // Percent, 0-100.

    // Bound by XAML: ItemsSource="{Binding Entries}".
    public ObservableCollection<DiskSpaceEntry> Entries => _entries;

    public MainWindow()
    {
        InitializeComponent();

        // Start at the user profile; fall back to current directory.
        string initial = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(initial) || !Directory.Exists(initial))
            initial = Environment.CurrentDirectory;

        _rootPath = initial;
        PathText.Text = initial;
        UpdateSummary();
        UpdateStatus("Ready");

        // Scan once the window is loaded.
        Loaded += async (_, _) => await RescanAsync(_rootPath);
    }

    // ---- Toolbar ----------------------------------------------------------

    // Up arrow: go to parent folder, but never above the scan root.
    private void UpButton_Click(object sender, RoutedEventArgs e)
    {
        if (_current?.Parent is FolderNode parent && _current != _root)
        {
            _current = parent;
            RefreshEntries();
        }
    }

    // Browse: pick a folder, then scan it.
    private async void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Choose a folder to scan",
            InitialDirectory = _rootPath,
        };

        if (dialog.ShowDialog(this) == true)
            await RescanAsync(dialog.FolderName);
    }

    // Refresh: rescan the same root.
    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        => await RescanAsync(_rootPath);

    // Double-click a folder row to show its contents.
    private void EntriesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_current is null) return;
        if (EntriesList.SelectedItem is not DiskSpaceEntry entry || !entry.IsDirectory) return;

        // Find the matching child folder in the scanned tree.
        FolderNode? target = _current.Folders.FirstOrDefault(
            f => PathsEqual(f.FullPath, entry.FullPath));
        if (target is not null)
        {
            _current = target;
            RefreshEntries();
        }
    }

    // Delete: confirm + remove the row's file/folder.
    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DiskSpaceEntry entry })
            await DeleteEntryAsync(entry);
    }

    // ---- Scanning ---------------------------------------------------------

    // Scan `path` recursively off the UI thread and rebuild the list.
    private async Task RescanAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            MessageBox.Show(this, "Folder not found:\n" + path, "DiskSpace",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Cancel any in-flight scan; start a new one.
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        string fullPath = Path.GetFullPath(path);
        SetBusy(true, "Scanning…");

        try
        {
            // Build the tree on a background thread.
            FolderNode scanned = await Task.Run(() => DiskSpaceScanner.Scan(fullPath, token), token);
            _root = scanned;
            _current = scanned;
            _rootPath = fullPath;
            _lastScanned = DateTime.Now;
            PathText.Text = fullPath;
            RefreshEntries();
            UpdateStatus("Ready");
        }
        catch (OperationCanceledException)
        {
            UpdateStatus("Scan cancelled.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not scan folder.\n\n" + ex.Message, "DiskSpace",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("Scan failed.");
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    // ---- List -------------------------------------------------------------

    // Flatten _current's children into sorted rows. Bigger items first.
    private void RefreshEntries()
    {
        _entries.Clear();
        if (_current is null)
        {
            UpdateSummary();
            return;
        }

        long total = _current.TotalSizeOnDisk; // share denominator

        var children = new List<DiskSpaceEntry>();

        // Folders: size = recursive total.
        foreach (FolderNode folder in _current.Folders)
        {
            children.Add(new DiskSpaceEntry
            {
                Name = folder.Name,
                FullPath = folder.FullPath,
                IsDirectory = true,
                SizeOnDisk = folder.TotalSizeOnDisk,
                Type = "Folder",
                LastModified = TryGetLastWriteTime(folder.FullPath),
                PercentOfTotal = total > 0 ? folder.TotalSizeOnDisk * 100.0 / total : 0,
            });
        }

        // Files: size = size on disk.
        foreach (ScannedFile file in _current.Files)
        {
            children.Add(new DiskSpaceEntry
            {
                Name = file.Name,
                FullPath = file.FullPath,
                IsDirectory = false,
                SizeOnDisk = file.SizeOnDisk,
                Type = file.Type,
                LastModified = file.LastModified,
                PercentOfTotal = total > 0 ? file.SizeOnDisk * 100.0 / total : 0,
            });
        }

        // What is taking space: largest first, then name.
        foreach (DiskSpaceEntry child in children
            .OrderByDescending(c => c.SizeOnDisk)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
        {
            _entries.Add(child);
        }

        UpdateSummary();
        UpdateStatus("Ready");
    }

    // ---- Summary ----------------------------------------------------------

    // Update totals: size on disk, item count, and drive numbers.
    private void UpdateSummary()
    {
        long total = _current?.TotalSizeOnDisk ?? 0;
        SizeOnDiskText.Text = SizeFormatter.Format(total);
        TotalRun.Text = SizeFormatter.Format(total);

        int items = (_current?.FileCount ?? 0) + (_current?.FolderCount ?? 0);
        ItemsText.Text = items.ToString("N0", CultureInfo.CurrentCulture);

        UpdateDrive();
        UpdateUpButton();
    }

    // Enable Up only when there's a parent inside the scanned tree.
    private void UpdateUpButton()
        => UpButton.IsEnabled = _current?.Parent is not null && _current != _root;

    // Drive free/used for the scan root's volume.
    private void UpdateDrive()
    {
        try
        {
            string root = Path.GetPathRoot(_rootPath) ?? _rootPath;
            if (root.Length == 0) root = _rootPath;

            var drive = new DriveInfo(root);
            if (!drive.IsReady)
            {
                ClearDrive();
                return;
            }

            long totalSize = drive.TotalSize;
            long totalFree = drive.TotalFreeSpace; // whole volume, not just this folder
            long used = totalSize - totalFree;
            string volume = drive.Name.TrimEnd('\\', '/');

            DriveFreeText.Text = SizeFormatter.Format(totalFree);
            DriveFreeSubText.Text = $"of {SizeFormatter.Format(totalSize)} · {volume}";

            DriveUsedText.Text = SizeFormatter.Format(used);
            double pctUsed = totalSize > 0 ? used * 100.0 / totalSize : 0;
            DriveUsedSubText.Text = pctUsed.ToString("0.#", CultureInfo.CurrentCulture) + "% used";
        }
        catch
        {
            ClearDrive(); // unknown drive -> show em dash
        }
    }

    private void ClearDrive()
    {
        DriveFreeText.Text = "—";
        DriveFreeSubText.Text = "";
        DriveUsedText.Text = "—";
        DriveUsedSubText.Text = "";
    }

    // ---- Status -----------------------------------------------------------

    // Status bar: message, N items, last scanned.
    private void UpdateStatus(string message)
    {
        MessageText.Text = message;
        ItemCountText.Text = _entries.Count.ToString("N0", CultureInfo.CurrentCulture) + " items";
        StatusText.Text = _lastScanned is null
            ? ""
            : "last scanned " + _lastScanned.Value.ToString("yyyy-MM-dd HH:mm");
    }

    // Wait cursor + disable scan buttons + loading bar while busy.
    private void SetBusy(bool busy, string? message)
    {
        Cursor = busy ? Cursors.Wait : Cursors.Arrow;
        if (busy)
        {
            UpButton.IsEnabled = false;
            BrowseButton.IsEnabled = false;
            RefreshButton.IsEnabled = false;
            StartLoading();
        }
        else
        {
            BrowseButton.IsEnabled = true;
            RefreshButton.IsEnabled = true;
            UpdateUpButton();
            StopLoading();
        }
        if (message is not null)
            MessageText.Text = message;
    }

    // ---- Loading bar ------------------------------------------------------

    // Start the blue header bar: jump to 8%, fade in, then trickle toward the right.
    private void StartLoading()
    {
        _loadingResetTimer?.Stop();
        _loadingTimer?.Stop();
        _loadingProgress = 8;
        UpdateLoadingBarWidth();

        LoadingBar.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(1, TimeSpan.FromSeconds(0.2)));

        _loadingTimer ??= new DispatcherTimer(
            TimeSpan.FromMilliseconds(50), DispatcherPriority.Render, OnLoadingTick, Dispatcher);
        _loadingTimer.Start();
    }

    // Decelerating trickle toward ~92%, like dev/loading bar.txt.
    private void OnLoadingTick(object? sender, EventArgs e)
    {
        _loadingProgress += Math.Max((92 - _loadingProgress) * 0.025, 0.03);
        UpdateLoadingBarWidth();
    }

    private void UpdateLoadingBarWidth()
    {
        double width = LoadingBar.ActualWidth * _loadingProgress / 100.0;
        LoadingBarFill.Width = width;
        LoadingBarGlow.Width = width;
    }

    private void LoadingBar_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_loadingTimer?.IsEnabled == true) UpdateLoadingBarWidth();
    }

    // Work finished: snap to 100%, hold briefly, fade out, then reset to 0.
    private void StopLoading()
    {
        if (_loadingTimer is null || !_loadingTimer.IsEnabled) return;
        _loadingTimer.Stop();
        _loadingProgress = 100;
        UpdateLoadingBarWidth();

        LoadingBar.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(0.3))
        {
            BeginTime = TimeSpan.FromSeconds(0.26),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });

        _loadingResetTimer ??= new DispatcherTimer(
            TimeSpan.FromMilliseconds(600), DispatcherPriority.Render, OnLoadingReset, Dispatcher);
        _loadingResetTimer.Stop();
        _loadingResetTimer.Start();
    }

    private void OnLoadingReset(object? sender, EventArgs e)
    {
        _loadingResetTimer?.Stop();
        // A new loading cycle may have started while the previous one faded out.
        if (_loadingTimer?.IsEnabled == true) return;

        LoadingBar.BeginAnimation(UIElement.OpacityProperty, null);
        LoadingBar.Opacity = 0;
        _loadingProgress = 0;
        UpdateLoadingBarWidth();
    }

    // ---- Deletion ---------------------------------------------------------

    // Permanent delete, but only after explicit confirmation.
    private async Task DeleteEntryAsync(DiskSpaceEntry entry)
    {
        if (_current is null) return;

        // Safety: never delete the scan root or the folder currently shown.
        if (PathsEqual(entry.FullPath, _root?.FullPath) || PathsEqual(entry.FullPath, _current.FullPath))
        {
            MessageBox.Show(this, "Refusing to delete the scanned root / current folder.",
                "DiskSpace", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Confirm. Default is No.
        string kind = entry.IsDirectory ? "folder" : "file";
        MessageBoxResult confirm = MessageBox.Show(
            this,
            $"Delete this {kind}?\n\n" +
            $"{entry.Name}\n{entry.FullPath}\n\n" +
            $"Size on disk: {entry.SizeOnDiskDisplay}\n\n" +
            "This cannot be undone.",
            "Confirm delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes) return;

        bool isDirectory = entry.IsDirectory;
        string fullPath = entry.FullPath;
        long sizeOnDisk = entry.SizeOnDisk;

        SetBusy(true, "Deleting…");
        DeleteResult result = default;
        try
        {
            result = await Task.Run(() => Deleter.Delete(fullPath, isDirectory)); // background
        }
        finally
        {
            SetBusy(false, null);
        }

        // Failure: show reason, keep the row, change nothing.
        if (!result.Success)
        {
            MessageBox.Show(this, $"Could not delete:\n\n{entry.Name}\n\n{result.Message}",
                "Delete failed", MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("Delete failed.");
            return;
        }

        // Success: remove from tree + list, recompute totals, refresh drive.
        RemoveChild(entry);
        RecalcTotals(_current);
        RefreshEntries();
        UpdateDrive();
        UpdateStatus($"Deleted. Reclaimed {SizeFormatter.Format(sizeOnDisk)}.");
    }

    // Remove a child from _current.
    private void RemoveChild(DiskSpaceEntry entry)
    {
        if (_current is null) return;

        if (entry.IsDirectory)
            _current.Folders.RemoveAll(f => PathsEqual(f.FullPath, entry.FullPath));
        else
            _current.Files.RemoveAll(f => PathsEqual(f.FullPath, entry.FullPath));
    }

    // Recompute a node's totals, then do the same for its ancestors.
    private static void RecalcTotals(FolderNode node)
    {
        node.TotalSizeOnDisk = node.Files.Sum(f => f.SizeOnDisk) + node.Folders.Sum(f => f.TotalSizeOnDisk);
        node.FileCount = node.Files.Count + node.Folders.Sum(f => f.FileCount);
        node.FolderCount = node.Folders.Count + node.Folders.Sum(f => f.FolderCount);

        if (node.Parent is not null)
            RecalcTotals(node.Parent);
    }

    // ---- Helpers ----------------------------------------------------------

    // Compare two paths ignoring case + trailing slashes.
    private static bool PathsEqual(string a, string? b)
        => b is not null &&
           string.Equals(
               a.TrimEnd('\\', '/'),
               b.TrimEnd('\\', '/'),
               StringComparison.OrdinalIgnoreCase);

    // Last write time, or null if it can't be read.
    private static DateTime? TryGetLastWriteTime(string path)
    {
        try { return Directory.GetLastWriteTime(path); }
        catch { return null; }
    }
}
