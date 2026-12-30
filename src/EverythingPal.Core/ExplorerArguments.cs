// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

namespace EverythingPal.Core;

/// <summary>
/// Builds explorer.exe arguments for "Show in File Explorer".
///
/// Explorer's <c>/select,</c> switch must stay outside the quotes:
/// <c>/select,"C:\path with spaces\file.txt"</c>. Passing the whole value through
/// <see cref="System.Diagnostics.ProcessStartInfo.ArgumentList"/> makes .NET quote the entire
/// argument as soon as the path contains a space (<c>"/select,C:\path with spaces\file.txt"</c>),
/// which Explorer cannot parse and it opens Documents instead. The file path cannot contain a
/// double quote or end with a backslash, so always wrapping only the path is safe.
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
}
