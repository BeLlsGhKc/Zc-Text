using Xunit;
using ZcText.Services;
using ZcText.Utils;

namespace ZcText.Tests;

public class FileServiceTests
{
    [Fact]
    public void IsSupportedFile_TxtFile_ReturnsTrue()
    {
        Assert.True(FileService.IsSupportedFile("test.txt"));
    }

    [Fact]
    public void IsSupportedFile_MdFile_ReturnsTrue()
    {
        Assert.True(FileService.IsSupportedFile("document.md"));
    }

    [Fact]
    public void IsSupportedFile_CsFile_ReturnsTrue()
    {
        Assert.True(FileService.IsSupportedFile("Program.cs"));
    }

    [Fact]
    public void IsSupportedFile_ExeFile_ReturnsFalse()
    {
        Assert.False(FileService.IsSupportedFile("app.exe"));
    }

    [Fact]
    public void IsSupportedFile_PngFile_ReturnsFalse()
    {
        Assert.False(FileService.IsSupportedFile("image.png"));
    }

    [Fact]
    public void IsSupportedFile_CaseInsensitive_ReturnsTrue()
    {
        Assert.True(FileService.IsSupportedFile("TEST.TXT"));
        Assert.True(FileService.IsSupportedFile("readme.MD"));
    }
}
