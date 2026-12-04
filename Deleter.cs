using System;
using System.IO;

namespace DiskSpace;

public readonly record struct DeleteResult(bool Success, string Message);

// Permanently delete a file or folder, best-effort. Never throws; returns DeleteResult.
public static class Deleter
{
    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        AttributesToSkip = FileAttributes.ReparsePoint, // don't follow links
    };

    // Delete `path`. Files: clear read-only + File.Delete. Folders: clear read-only + Directory.Delete(recursive).
    public static DeleteResult Delete(string path, bool isDirectory)
    {
        try
        {
            if (isDirectory)
            {
                if (!Directory.Exists(path))
                    return new DeleteResult(true, "Already removed.");

                ClearReadOnlyRecursive(new DirectoryInfo(path));
                Directory.Delete(path, recursive: true);
            }
            else
            {
                if (!File.Exists(path))
                    return new DeleteResult(true, "Already removed.");

                ClearReadOnly(path);
                File.Delete(path);
            }
            return new DeleteResult(true, "Deleted.");
        }
        catch (UnauthorizedAccessException ex) { return new DeleteResult(false, "Access denied. " + ex.Message); }
        catch (IOException ex) { return new DeleteResult(false, ex.Message); } // in use, non-empty, I/O
        catch (InvalidOperationException ex) { return new DeleteResult(false, ex.Message); }
        catch (NotSupportedException ex) { return new DeleteResult(false, ex.Message); }
        catch (System.Security.SecurityException ex) { return new DeleteResult(false, ex.Message); }
        catch (Exception ex) { return new DeleteResult(false, ex.Message); } // never crash
    }

    // Clear ReadOnly on a file. Best-effort.
    private static void ClearReadOnly(string file)
    {
        try
        {
            FileAttributes attrs = File.GetAttributes(file);
            if ((attrs & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(file, attrs & ~FileAttributes.ReadOnly);
        }
        catch { /* best effort */ }
    }

    // Clear ReadOnly on a folder + descendants. Best-effort; skip reparse points.
    private static void ClearReadOnlyRecursive(DirectoryInfo dir)
    {
        try
        {
            foreach (FileInfo file in dir.EnumerateFiles("*", Options))
                ClearReadOnly(file.FullName);

            foreach (DirectoryInfo sub in dir.EnumerateDirectories("*", Options))
            {
                ClearReadOnlyRecursive(sub);
                try
                {
                    FileAttributes attrs = sub.Attributes;
                    if ((attrs & FileAttributes.ReadOnly) != 0)
                        sub.Attributes = attrs & ~FileAttributes.ReadOnly;
                }
                catch { /* best effort */ }
            }

            try
            {
                FileAttributes attrs = dir.Attributes;
                if ((attrs & FileAttributes.ReadOnly) != 0)
                    dir.Attributes = attrs & ~FileAttributes.ReadOnly;
            }
            catch { /* best effort */ }
        }
        catch { /* best effort */ }
    }
}
