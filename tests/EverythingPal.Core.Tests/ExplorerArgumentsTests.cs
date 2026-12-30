// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

using EverythingPal.Core;
using Xunit;

namespace EverythingPal.Core.Tests;

public class ExplorerArgumentsTests
{
    [Theory]
    [InlineData(@"C:\Users\Me\report.txt", @"/select,""C:\Users\Me\report.txt""")]
    [InlineData(@"C:\Test Folder\Example.pptx", @"/select,""C:\Test Folder\Example.pptx""")]
    [InlineData(@"\\server\share\file name.txt", @"/select,""\\server\share\file name.txt""")]
    public void SelectFile_keeps_the_switch_outside_the_path_quotes(string path, string expected)
    {
        Assert.Equal(expected, ExplorerArguments.SelectFile(path));
    }

    [Fact]
    public void SelectFile_does_not_quote_the_whole_argument_when_the_path_has_spaces()
    {
        var args = ExplorerArguments.SelectFile(@"C:\Test Folder\file.pptx");

        Assert.StartsWith("/select,\"", args);
        Assert.EndsWith(".pptx\"", args);
        Assert.DoesNotContain("\"/select,", args);
    }

    [Theory]
    [InlineData(@"E:\测试 文件夹", @"""E:\测试 文件夹""")]
    [InlineData(@"E:\测试, 文件夹", @"""E:\测试, 文件夹""")]
    [InlineData(@"E:\测试,文件夹", @"""E:\测试,文件夹""")]
    [InlineData(@"E:\测试,目录\子文件夹", @"""E:\测试,目录\子文件夹""")]
    [InlineData(@"C:\Test Folder\Sub, Folder", @"""C:\Test Folder\Sub, Folder""")]
    [InlineData(@"\\server\share\folder, name", @"""\\server\share\folder, name""")]
    public void OpenFolder_always_quotes_comma_and_space_paths(string path, string expected)
    {
        Assert.Equal(expected, ExplorerArguments.OpenFolder(path));
    }

    [Fact]
    public void OpenFolder_preserves_the_single_trailing_separator_of_a_drive_root()
    {
        Assert.Equal("\"C:\\\"", ExplorerArguments.OpenFolder(@"C:\"));
        Assert.Equal("\"E:\\\"", ExplorerArguments.OpenFolder(@"E:\"));
        Assert.Equal("\"\\\\server\\share\"", ExplorerArguments.OpenFolder(@"\\server\share\"));
    }
}
