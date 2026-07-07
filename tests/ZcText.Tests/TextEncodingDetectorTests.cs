using System.Text;
using Xunit;
using ZcText.Utils;

namespace ZcText.Tests;

public class TextEncodingDetectorTests
{
    [Fact]
    public void Detect_NullBytes_ReturnsUtf8()
    {
        var result = TextEncodingDetector.Detect(null!);
        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_EmptyBytes_ReturnsUtf8()
    {
        var result = TextEncodingDetector.Detect([]);
        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_Utf8Bom_ReturnsUtf8()
    {
        // UTF-8 BOM: EF BB BF + "Hello"
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 0x48, 0x65, 0x6C, 0x6C, 0x6F };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_Utf16LeBom_ReturnsUnicode()
    {
        // UTF-16 LE BOM: FF FE
        var bytes = new byte[] { 0xFF, 0xFE, 0x48, 0x00, 0x65, 0x00 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Unicode, result);
    }

    [Fact]
    public void Detect_Utf16BeBom_ReturnsBigEndianUnicode()
    {
        // UTF-16 BE BOM: FE FF
        var bytes = new byte[] { 0xFE, 0xFF, 0x00, 0x48, 0x00, 0x65 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.BigEndianUnicode, result);
    }

    [Fact]
    public void Detect_ValidUtf8Ascii_ReturnsUtf8()
    {
        // 纯 ASCII 内容，也是有效的 UTF-8
        var bytes = Encoding.UTF8.GetBytes("Hello, World!");
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_ValidUtf8Chinese_ReturnsUtf8()
    {
        // 中文内容的 UTF-8 编码
        var bytes = Encoding.UTF8.GetBytes("你好世界");
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_ValidUtf8WithEmoji_ReturnsUtf8()
    {
        // 包含 4 字节 UTF-8 字符（emoji）
        var bytes = Encoding.UTF8.GetBytes("Hello 🌍");
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_InvalidUtf8Sequence_ReturnsDefault()
    {
        // 非法的 UTF-8 序列：0xFF 和 0xFE 不是有效的 UTF-8 单字节起始
        // 但 0xFF 0xFE 是 UTF-16 LE BOM，所以需要其他非法序列
        // 使用孤立的续字节 0x80-0xBF
        var bytes = new byte[] { 0x80, 0x81, 0x82 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Default, result);
    }

    [Fact]
    public void Detect_TruncatedUtf8TwoByte_ReturnsDefault()
    {
        // 双字节 UTF-8 序列缺少续字节
        // 0xC0 开始但后面没有 10xxxxxx 续字节
        var bytes = new byte[] { 0xC0 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Default, result);
    }

    [Fact]
    public void Detect_TruncatedUtf8ThreeByte_ReturnsDefault()
    {
        // 三字节 UTF-8 序列缺少后续续字节
        var bytes = new byte[] { 0xE0, 0x80 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Default, result);
    }

    [Fact]
    public void Detect_TruncatedUtf8FourByte_ReturnsDefault()
    {
        // 四字节 UTF-8 序列缺少后续续字节
        var bytes = new byte[] { 0xF0, 0x80, 0x80 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Default, result);
    }

    [Fact]
    public void Detect_SingleAsciiByte_ReturnsUtf8()
    {
        var bytes = new byte[] { 0x41 }; // 'A'
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_BomTakesPriorityOverContent()
    {
        // 即使内容可以被解释为 UTF-8，BOM 仍然优先
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 0xC3, 0xA9 }; // BOM + "é" 的 UTF-8
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_Utf16LeBomOnly_TwoBytes_ReturnsUnicode()
    {
        var bytes = new byte[] { 0xFF, 0xFE };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.Unicode, result);
    }

    [Fact]
    public void Detect_Utf16BeBomOnly_TwoBytes_ReturnsBigEndianUnicode()
    {
        var bytes = new byte[] { 0xFE, 0xFF };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.BigEndianUnicode, result);
    }

    [Fact]
    public void Detect_Utf8BomOnly_ThreeBytes_ReturnsUtf8()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_MixedAsciiAndTwoByteUtf8_ReturnsUtf8()
    {
        // "Hello你好" 的 UTF-8 字节
        var bytes = Encoding.UTF8.GetBytes("Hello你好");
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }

    [Fact]
    public void Detect_AllZeros_ReturnsUtf8()
    {
        // 全零字节：0x00 是有效的 ASCII/UTF-8 单字节
        var bytes = new byte[] { 0x00, 0x00, 0x00 };
        var result = TextEncodingDetector.Detect(bytes);

        Assert.Equal(Encoding.UTF8, result);
    }
}
