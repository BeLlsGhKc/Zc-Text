using Xunit;
using ZcText.Services;

namespace ZcText.Tests;

public class MinimapModelBuilderTests
{
    private readonly MinimapModelBuilder _builder;

    public MinimapModelBuilderTests()
    {
        _builder = new MinimapModelBuilder(new TitleParser());
    }

    [Fact]
    public void BuildSnapshot_EmptyText_ReturnsEmptySnapshot()
    {
        var snapshot = _builder.BuildSnapshot("");

        Assert.Equal("", snapshot.Text);
        Assert.Equal(1, snapshot.TotalLines); // 空字符串 split 仍然产生一行
        Assert.Empty(snapshot.TitleMarkers);
    }

    [Fact]
    public void BuildSnapshot_WithTitle_CreatesTitleLine()
    {
        var text = "=-= 标题";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Single(snapshot.MinimapLines);
        Assert.Equal(Models.MinimapLineType.Title, snapshot.MinimapLines[0].Type);
    }

    [Fact]
    public void BuildSnapshot_NormalLine_CreatesNormalLine()
    {
        var text = "普通文本行";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Single(snapshot.MinimapLines);
        Assert.Equal(Models.MinimapLineType.Normal, snapshot.MinimapLines[0].Type);
    }

    [Fact]
    public void BuildSnapshot_EmptyLine_CreatesEmptyLine()
    {
        var text = "   ";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Single(snapshot.MinimapLines);
        Assert.Equal(Models.MinimapLineType.Empty, snapshot.MinimapLines[0].Type);
    }

    [Fact]
    public void BuildSnapshot_MixedContent_CreatesCorrectLineTypes()
    {
        var text = """
            =-= 标题
            普通文本

            =-= 另一个标题
            """;

        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(4, snapshot.MinimapLines.Count);
        Assert.Equal(Models.MinimapLineType.Title, snapshot.MinimapLines[0].Type);
        Assert.Equal(Models.MinimapLineType.Normal, snapshot.MinimapLines[1].Type);
        Assert.Equal(Models.MinimapLineType.Empty, snapshot.MinimapLines[2].Type);
        Assert.Equal(Models.MinimapLineType.Title, snapshot.MinimapLines[3].Type);
    }

    [Fact]
    public void BuildSnapshot_TitleHasFullWidth()
    {
        var text = "=-= 标题";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(1.0, snapshot.MinimapLines[0].WidthRatio);
    }

    [Fact]
    public void BuildSnapshot_NormalLineHasProportionalWidth()
    {
        var text = new string('a', 40); // 40 字符
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(0.5, snapshot.MinimapLines[0].WidthRatio); // 40/80 = 0.5
    }

    [Fact]
    public void CalculatePositions_DistributesEvenly()
    {
        var text = """
            第一行
            第二行
            第三行
            """;

        var snapshot = _builder.BuildSnapshot(text);
        _builder.CalculatePositions(snapshot.MinimapLines, 300);

        Assert.Equal(0, snapshot.MinimapLines[0].Y);
        Assert.Equal(100, snapshot.MinimapLines[1].Y);
        Assert.Equal(200, snapshot.MinimapLines[2].Y);
    }

    // ---- 更多场景测试 ----

    [Fact]
    public void BuildSnapshot_NullText_ThrowsNullReferenceException()
    {
        // null 文本传入时，text.Split('\n') 会抛出 NullReferenceException
        Assert.Throws<NullReferenceException>(() => _builder.BuildSnapshot(null!));
    }

    [Fact]
    public void BuildSnapshot_VeryLongLine_WidthRatioCappedAtOne()
    {
        // 超过 80 字符的行，宽度比例应被封顶在 1.0
        var text = new string('x', 200);
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(1.0, snapshot.MinimapLines[0].WidthRatio);
    }

    [Fact]
    public void BuildSnapshot_TitleLineHeight_FourTimesNormal()
    {
        var text = "=-= 标题\n普通文本";
        var snapshot = _builder.BuildSnapshot(text);

        // 标题行高度为 4，普通行高度为 2
        Assert.Equal(4, snapshot.MinimapLines[0].Height);
        Assert.Equal(2, snapshot.MinimapLines[1].Height);
    }

    [Fact]
    public void BuildSnapshot_TitleLineHasTitleMarker()
    {
        var text = "=-= 标题";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.NotNull(snapshot.MinimapLines[0].TitleMarker);
        Assert.Equal("标题", snapshot.MinimapLines[0].TitleMarker!.Title);
    }

    [Fact]
    public void BuildSnapshot_NormalLineHasNoTitleMarker()
    {
        var text = "普通文本行";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Null(snapshot.MinimapLines[0].TitleMarker);
    }

    [Fact]
    public void BuildSnapshot_SingleCharLine_HasCorrectWidthRatio()
    {
        var text = "a";
        var snapshot = _builder.BuildSnapshot(text);

        // 1/80 = 0.0125
        Assert.True(snapshot.MinimapLines[0].WidthRatio > 0);
        Assert.True(snapshot.MinimapLines[0].WidthRatio < 0.1);
    }

    [Fact]
    public void BuildSnapshot_TotalLines_MatchesSplitCount()
    {
        var text = "a\nb\nc\nd\ne";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(5, snapshot.TotalLines);
        Assert.Equal(5, snapshot.MinimapLines.Count);
    }

    [Fact]
    public void BuildSnapshot_TitleMarkersCount_MatchesParsedCount()
    {
        var text = """
            =-= 标题1
            内容
            =-= 标题2
            更多内容
            =-= 标题3
            """;

        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(3, snapshot.TitleMarkers.Count);
        Assert.Equal(3, snapshot.MinimapLines.Count(l => l.Type == Models.MinimapLineType.Title));
    }

    [Fact]
    public void BuildSnapshot_LineIndices_AreSequential()
    {
        var text = "第一行\n第二行\n第三行";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Equal(0, snapshot.MinimapLines[0].LineIndex);
        Assert.Equal(1, snapshot.MinimapLines[1].LineIndex);
        Assert.Equal(2, snapshot.MinimapLines[2].LineIndex);
    }

    [Fact]
    public void CalculatePositions_EmptyList_DoesNotThrow()
    {
        var lines = new List<Models.MinimapLine>();
        _builder.CalculatePositions(lines, 300);

        Assert.Empty(lines); // 确保没有副作用
    }

    [Fact]
    public void CalculatePositions_SingleLine_YIsZero()
    {
        var text = "唯一行";
        var snapshot = _builder.BuildSnapshot(text);
        _builder.CalculatePositions(snapshot.MinimapLines, 200);

        Assert.Equal(0, snapshot.MinimapLines[0].Y);
    }

    [Fact]
    public void CalculatePositions_SetsLineHeightProportionally()
    {
        var text = "行1\n行2";
        var snapshot = _builder.BuildSnapshot(text);
        _builder.CalculatePositions(snapshot.MinimapLines, 200);

        // 每行高度 = 200 / 2 = 100
        Assert.Equal(100, snapshot.MinimapLines[0].Height);
        Assert.Equal(100, snapshot.MinimapLines[1].Height);
    }

    [Fact]
    public void BuildSnapshot_WhitespaceOnlyLine_IsEmpty()
    {
        var text = "   \t  ";
        var snapshot = _builder.BuildSnapshot(text);

        Assert.Single(snapshot.MinimapLines);
        Assert.Equal(Models.MinimapLineType.Empty, snapshot.MinimapLines[0].Type);
        Assert.Equal(0.1, snapshot.MinimapLines[0].WidthRatio);
    }

    [Fact]
    public void BuildSnapshot_MixedTitleAndNormal_CorrectTitleMarkerAssociation()
    {
        var text = """
            =-= 第一章
            正文内容
            =-= 第二章
            更多正文
            """;

        var snapshot = _builder.BuildSnapshot(text);

        // 第一行是标题，关联了 TitleMarker
        Assert.NotNull(snapshot.MinimapLines[0].TitleMarker);
        Assert.Equal("第一章", snapshot.MinimapLines[0].TitleMarker!.Title);

        // 第二行是普通行，没有 TitleMarker
        Assert.Null(snapshot.MinimapLines[1].TitleMarker);

        // 第三行是标题
        Assert.NotNull(snapshot.MinimapLines[2].TitleMarker);
        Assert.Equal("第二章", snapshot.MinimapLines[2].TitleMarker!.Title);

        // 第四行是普通行
        Assert.Null(snapshot.MinimapLines[3].TitleMarker);
    }
}
