// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

using EverythingPal.Core;
using Xunit;

namespace EverythingPal.Core.Tests;

public class ExplorerArgumentsTests
{
    [Theory]
    [InlineData(@"C:\Users\Me\report.txt", @"/select,""C:\Users\Me\report.txt""")]
    [InlineData(@"C:\Sample\Test Folder\Weekly\Example_Meeting.pptx", @"/select,""C:\Sample\Test Folder\Weekly\Example_Meeting.pptx""")]
    [InlineData(@"\\server\share\file name.txt", @"/select,""\\server\share\file name.txt""")]
    public void SelectFile_keeps_the_switch_outside_the_path_quotes(string path, string expected)
    {
        Assert.Equal(expected, ExplorerArguments.SelectFile(path));
    }

    [Fact]
    public void SelectFile_does_not_quote_the_whole_argument_when_the_path_has_spaces()
    {
        var args = ExplorerArguments.SelectFile(@"C:\Sample\Test Folder\Weekly\file.pptx");

        Assert.StartsWith("/select,\"", args);
        Assert.EndsWith(".pptx\"", args);
        Assert.DoesNotContain("\"/select,", args);
    }
}
