// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

namespace EverythingPal.Core;

/// <summary>
/// Builds explorer.exe arguments for opening folders and showing files in File Explorer.
///
/// Explorer's <c>/select,</c> switch must stay outside the quotes:
/// <c>/select,"C:\path with spaces\file.txt"</c>. Passing the whole value through
/// <see cref="System.Diagnostics.ProcessStartInfo.ArgumentList"/> makes .NET quote the entire
/// argument as soon as the path contains a space (<c>"/select,C:\path with spaces\file.txt"</c>),
/// which Explorer cannot parse and it opens Documents instead. Folder paths need the same explicit
/// quotes: an unquoted folder containing a comma (and no spaces) is parsed as separate arguments
/// and also opens Documents. File paths cannot contain a double quote or end with a backslash.
/// </summary>
public static class ExplorerArguments
{
    /// <summary>Returns the raw explorer.exe argument that selects a file in its parent folder.</summary>
    public static string SelectFile(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        var target = Path.TrimEndingDirectorySeparator(fullPath);
        return $"/select,\"{target}\"";
    }

    /// <summary>Returns the raw explorer.exe argument that opens a folder directly.</summary>
    public static string OpenFolder(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        var target = Path.TrimEndingDirectorySeparator(fullPath);

        // Explorer reads the quoted path literally. A drive root needs one trailing
        // backslash here. Doubling it sends Explorer to Documents instead.
        return $"\"{target}\"";
    }
}
