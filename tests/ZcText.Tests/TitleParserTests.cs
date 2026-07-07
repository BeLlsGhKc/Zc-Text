using Xunit;
using ZcText.Services;

namespace ZcText.Tests;

public class TitleParserTests
{
    private readonly TitleParser _parser = new();

    // ==================== 基础解析测试 ====================

    [Fact]
    public void Parse_EmptyText_ReturnsEmptyList()
    {
        var result = _parser.Parse("");
        Assert.Empty(result);
    }

    [Fact]
    public void Parse_NullText_ReturnsEmptyList()
    {
        var result = _parser.Parse(null!);
        Assert.Empty(result);
    }

    [Fact]
    public void Parse_WhitespaceOnly_ReturnsEmptyList()
    {
        var result = _parser.Parse("   \n  \n  ");
        Assert.Empty(result);
    }

    [Fact]
    public void Parse_OnlyNewlines_ReturnsEmptyList()
    {
        var result = _parser.Parse("\n\n\n");
        Assert.Empty(result);
    }

    // ==================== 一级标题（=-=）测试 ====================

    [Fact]
    public void Parse_Level1Title_ReturnsOneMarker()
    {
        var text = "=-= 测试标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("测试标题", result[0].Title);
        Assert.Equal(0, result[0].LineIndex);
        Assert.Equal(1, result[0].Level);
        Assert.Equal(3, result[0].MarkerLength);
    }

    [Fact]
    public void Parse_Level1TitleWithSpaces_TrimmedCorrectly()
    {
        var text = "  =-=   带空格的标题  ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("带空格的标题", result[0].Title);
    }

    [Fact]
    public void Parse_EmptyTitle_ShowsDefaultName()
    {
        var text = "=-=";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("未命名标题", result[0].Title);
        Assert.True(result[0].IsUntitled);
    }

    [Fact]
    public void Parse_EmptyTitleWithSpaces_ShowsDefaultName()
    {
        var text = "=-=   ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("未命名标题", result[0].Title);
        Assert.True(result[0].IsUntitled);
    }

    [Fact]
    public void Parse_LevelAlwaysOne()
    {
        var text = "=-= 标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(1, result[0].Level);
    }

    // ==================== 二级标题（=--=）测试 ====================

    [Fact]
    public void Parse_Level2Title_Recognized()
    {
        var text = "=--= 二级标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("二级标题", result[0].Title);
        Assert.Equal(2, result[0].Level);
        Assert.Equal(4, result[0].MarkerLength);
    }

    [Fact]
    public void Parse_Level2TitleWithSpaces_TrimmedCorrectly()
    {
        var text = "   =--=   二级标题内容   ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("二级标题内容", result[0].Title);
    }

    [Fact]
    public void Parse_Level2EmptyTitle_ShowsDefaultName()
    {
        var text = "=--=";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("未命名标题", result[0].Title);
        Assert.True(result[0].IsUntitled);
    }

    // ==================== 三级标题（=---=）测试 ====================

    [Fact]
    public void Parse_Level3Title_Recognized()
    {
        var text = "=---= 三级标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("三级标题", result[0].Title);
        Assert.Equal(3, result[0].Level);
        Assert.Equal(5, result[0].MarkerLength);
    }

    [Fact]
    public void Parse_Level3TitleWithSpaces_TrimmedCorrectly()
    {
        var text = "  =---=   三级标题  ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("三级标题", result[0].Title);
    }

    [Fact]
    public void Parse_Level3EmptyTitle_ShowsDefaultName()
    {
        var text = "=---=";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("未命名标题", result[0].Title);
        Assert.True(result[0].IsUntitled);
    }

    // ==================== 多标题混合测试 ====================

    [Fact]
    public void Parse_MultipleTitles_ReturnsAllMarkers()
    {
        var text = """
            =-= 第一个标题
            一些内容
            =-= 第二个标题
            更多内容
            =-= 第三个标题
            """;

        var result = _parser.Parse(text);

        Assert.Equal(3, result.Count);
        Assert.Equal("第一个标题", result[0].Title);
        Assert.Equal("第二个标题", result[1].Title);
        Assert.Equal("第三个标题", result[2].Title);
    }

    [Fact]
    public void Parse_ConsecutiveTitles_AllRecognized()
    {
        var text = """
            =-= 标题1
            =-= 标题2
            =-= 标题3
            """;

        var result = _parser.Parse(text);

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Parse_MixedLevelTitles_AllRecognized()
    {
        var text = """
            =-= 一级标题
            内容1
            =--= 二级标题
            内容2
            =---= 三级标题
            内容3
            """;

        var result = _parser.Parse(text);

        Assert.Equal(3, result.Count);
        Assert.Equal(1, result[0].Level);
        Assert.Equal(2, result[1].Level);
        Assert.Equal(3, result[2].Level);
    }

    [Fact]
    public void Parse_MixedLevelTitles_CorrectOrder()
    {
        var text = """
            =---= 先三级
            =--= 后二级
            =-= 最后一级
            """;

        var result = _parser.Parse(text);

        Assert.Equal(3, result.Count);
        Assert.Equal("先三级", result[0].Title);
        Assert.Equal("后二级", result[1].Title);
        Assert.Equal("最后一级", result[2].Title);
    }

    // ==================== 预览文本测试 ====================

    [Fact]
    public void Parse_TitleWithPreview_IncludesPreviewText()
    {
        var text = """
            =-= 标题
            第一行预览
            第二行预览
            第三行预览
            第四行预览（不应包含）
            """;

        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Contains("第一行预览", result[0].Preview);
        Assert.Contains("第二行预览", result[0].Preview);
        Assert.Contains("第三行预览", result[0].Preview);
        Assert.DoesNotContain("第四行预览", result[0].Preview);
    }

    [Fact]
    public void Parse_TitleStopsPreview_AtNextTitle()
    {
        var text = """
            =-= 标题1
            预览1
            =-= 标题2
            """;

        var result = _parser.Parse(text);

        Assert.Equal(2, result.Count);
        Assert.Contains("预览1", result[0].Preview);
    }

    [Fact]
    public void Parse_PreviewStopsAtLevel2Title()
    {
        var text = """
            =-= 一级标题
            预览内容
            =--= 二级标题
            """;

        var result = _parser.Parse(text);

        Assert.Equal(2, result.Count);
        Assert.Contains("预览内容", result[0].Preview);
    }

    [Fact]
    public void Parse_PreviewStopsAtLevel3Title()
    {
        var text = """
            =--= 二级标题
            预览文本
            =---= 三级标题
            """;

        var result = _parser.Parse(text);

        Assert.Equal(2, result.Count);
        Assert.Contains("预览文本", result[0].Preview);
    }

    [Fact]
    public void Parse_TitleAtEndOfFile_EmptyPreview()
    {
        var text = "=-= 末尾标题";

        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("", result[0].Preview);
    }

    [Fact]
    public void Parse_PreviewSkipsEmptyLines()
    {
        var text = """
            =-= 标题

            实际内容行1

            实际内容行2
            """;

        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Contains("实际内容行1", result[0].Preview);
        Assert.Contains("实际内容行2", result[0].Preview);
    }

    [Fact]
    public void Parse_PreviewStopsAtSecondTitle()
    {
        var text = """
            =-= 标题1
            预览A
            预览B
            =-= 标题2
            预览C
            """;

        var result = _parser.Parse(text);

        Assert.Equal(2, result.Count);
        Assert.Contains("预览A", result[0].Preview);
        Assert.Contains("预览B", result[0].Preview);
        Assert.DoesNotContain("预览C", result[0].Preview);
    }

    // ==================== 位置计算测试 ====================

    [Fact]
    public void Parse_CalculatesCharIndex_Correctly()
    {
        var text = "第一行\n=-= 标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(4, result[0].CharIndex); // "第一行\n" = 3 + 1 = 4
    }

    [Fact]
    public void Parse_CalculatesRelativePosition_Correctly()
    {
        var text = """
            第一行
            第二行
            =-= 标题
            第四行
            第五行
            """;

        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(0.4, result[0].RelativePosition); // 行索引 2 / 总行数 5 = 0.4
    }

    [Fact]
    public void Parse_MultipleTitles_RelativePositionsIncreasing()
    {
        var text = """
            =-= 标题1
            内容
            内容
            =-= 标题2
            内容
            内容
            =-= 标题3
            """;

        var result = _parser.Parse(text);

        Assert.Equal(3, result.Count);
        Assert.True(result[0].RelativePosition < result[1].RelativePosition);
        Assert.True(result[1].RelativePosition < result[2].RelativePosition);
    }

    [Fact]
    public void Parse_CharIndexAccumulatesAcrossLines()
    {
        // "abc\n" = 4 字符, "=-= 标题" 从索引 4 开始
        var text = "abc\n=-= 标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(4, result[0].CharIndex);
    }

    [Fact]
    public void Parse_RelativePositionLastLine_NearOne()
    {
        var text = "行1\n行2\n行3\n行4\n=-= 最后一行";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(0.8, result[0].RelativePosition); // 4 / 5 = 0.8
    }

    // ==================== 新属性测试 ====================

    [Fact]
    public void Parse_RawLine_ContainsFullLine()
    {
        var text = "  =-= 测试标题  ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("  =-= 测试标题  ", result[0].RawLine);
    }

    [Fact]
    public void Parse_IsUntitled_FalseForNonEmptyTitle()
    {
        var text = "=-= 有标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.False(result[0].IsUntitled);
    }

    [Fact]
    public void Parse_TitleLength_MatchesTitleText()
    {
        var text = "=-= 你好世界";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(4, result[0].TitleLength); // "你好世界" 长度为 4
    }

    // ==================== 边界情况测试 ====================

    [Fact]
    public void Parse_SimilarButNotTitle_Ignored()
    {
        var text = """
            == 不是标题
            =-- 不是标题
            === 不是标题
            =- 不是标题
            """;

        var result = _parser.Parse(text);

        Assert.Empty(result);
    }

    [Fact]
    public void Parse_TitleWithSpecialCharacters_Preserved()
    {
        var text = "=-= 标题：包含【特殊】字符！@#";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("标题：包含【特殊】字符！@#", result[0].Title);
    }

    [Fact]
    public void Parse_TitleWithOnlySpaces_ShowsDefaultName()
    {
        var text = "=-=      ";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("未命名标题", result[0].Title);
        Assert.True(result[0].IsUntitled);
    }

    [Fact]
    public void Parse_TitleAtLastLine_RecognizedCorrectly()
    {
        var text = "第一行\n第二行\n=-= 最后的标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(2, result[0].LineIndex);
        Assert.Equal("最后的标题", result[0].Title);
    }

    [Fact]
    public void Parse_TitleAtFirstLine_LineIndexIsZero()
    {
        var text = "=-= 首行标题\n内容";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(0, result[0].LineIndex);
        Assert.Equal(0, result[0].CharIndex);
    }

    [Fact]
    public void Parse_VeryLongTitle_PreservedCompletely()
    {
        var longTitle = new string('测', 500);
        var text = $"=-= {longTitle}";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(longTitle, result[0].Title);
    }

    [Fact]
    public void Parse_TitleWithTabsAndMixedWhitespace_TrimmedCorrectly()
    {
        var text = "\t=-=  \t  标题内容  \t";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal("标题内容", result[0].Title);
    }

    [Fact]
    public void Parse_NonTitleLinesIgnored_ReturnsEmptyList()
    {
        var text = "普通文本\n--= 不匹配\n== 不匹配\n没有标题";
        var result = _parser.Parse(text);

        Assert.Empty(result);
    }

    [Fact]
    public void Parse_SingleLineDocument_TitleOnly()
    {
        var text = "=-= 唯一的标题";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Equal(0, result[0].LineIndex);
        Assert.Equal(0.0, result[0].RelativePosition); // 0 / 1 = 0
    }

    [Fact]
    public void Parse_TitleWithWindowsLineEndings_ParsedCorrectly()
    {
        var text = "=-= Windows标题\r\n内容行";
        var result = _parser.Parse(text);

        Assert.Single(result);
        Assert.Contains("Windows标题", result[0].Title);
    }
}
