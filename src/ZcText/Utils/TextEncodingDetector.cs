using System.Text;

namespace ZcText.Utils;

/// <summary>
/// 文本编码检测工具
/// 支持 BOM 检测、UTF-8 验证和启发式编码分析
/// </summary>
public static class TextEncodingDetector
{
    // UTF-8 BOM 标记
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];
    // UTF-16 LE BOM 标记
    private static readonly byte[] Utf16LeBom = [0xFF, 0xFE];
    // UTF-16 BE BOM 标记
    private static readonly byte[] Utf16BeBom = [0xFE, 0xFF];
    // UTF-32 LE BOM 标记
    private static readonly byte[] Utf32LeBom = [0xFF, 0xFE, 0x00, 0x00];
    // UTF-32 BE BOM 标记
    private static readonly byte[] Utf32BeBom = [0x00, 0x00, 0xFE, 0xFF];

    /// <summary>
    /// 从字节序列检测编码
    /// </summary>
    public static Encoding Detect(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
            return Encoding.UTF8;

        // 1. 检查 BOM（优先级最高）
        var bomEncoding = DetectByBom(bytes);
        if (bomEncoding != null)
            return bomEncoding;

        // 2. 尝试 UTF-8 内容验证
        if (IsValidUtf8(bytes))
            return Encoding.UTF8;

        // 3. 启发式检测：分析字节分布
        return DetectByHeuristics(bytes);
    }

    /// <summary>
    /// 从字节序列检测编码并返回编码名称
    /// </summary>
    public static string DetectAsString(byte[] bytes)
    {
        var encoding = Detect(bytes);
        return GetEncodingName(encoding);
    }

    /// <summary>
    /// 获取编码的友好名称
    /// </summary>
    public static string GetEncodingName(Encoding encoding)
    {
        if (encoding == null)
            return "未知";

        return encoding.WebName.ToUpperInvariant() switch
        {
            "UTF-8" => "UTF-8",
            "UTF-8-BOM" => "UTF-8 BOM",
            "UTF-16" => "UTF-16 LE",
            "UTF-16BE" => "UTF-16 BE",
            "UTF-32" => "UTF-32 LE",
            "UTF-32BE" => "UTF-32 BE",
            "GB2312" => "GB2312",
            "GBK" => "GBK",
            "GB18030" => "GB18030",
            "BIG5" => "Big5",
            "SHIFT_JIS" => "Shift-JIS",
            "EUC-JP" => "EUC-JP",
            "ISO-2022-JP" => "ISO-2022-JP",
            "EUC-KR" => "EUC-KR",
            "WINDOWS-1252" => "Windows-1252",
            "ISO-8859-1" => "ISO-8859-1",
            _ => encoding.WebName
        };
    }

    /// <summary>
    /// 通过 BOM 检测编码
    /// </summary>
    private static Encoding? DetectByBom(byte[] bytes)
    {
        // UTF-32 LE（必须在 UTF-16 LE 之前检测，因为 UTF-32 LE 的前两字节与 UTF-16 LE BOM 相同）
        if (bytes.Length >= 4 &&
            StartsWith(bytes, Utf32LeBom))
            return Encoding.UTF32;

        // UTF-32 BE
        if (bytes.Length >= 4 &&
            StartsWith(bytes, Utf32BeBom))
            return Encoding.GetEncoding("utf-32BE");

        // UTF-8 BOM
        if (bytes.Length >= 3 &&
            StartsWith(bytes, Utf8Bom))
            return Encoding.UTF8;

        // UTF-16 LE
        if (bytes.Length >= 2 &&
            StartsWith(bytes, Utf16LeBom))
            return Encoding.Unicode;

        // UTF-16 BE
        if (bytes.Length >= 2 &&
            StartsWith(bytes, Utf16BeBom))
            return Encoding.BigEndianUnicode;

        return null;
    }

    /// <summary>
    /// 检查字节数组是否以指定前缀开头
    /// </summary>
    private static bool StartsWith(byte[] bytes, byte[] prefix)
    {
        if (bytes.Length < prefix.Length)
            return false;

        for (int i = 0; i < prefix.Length; i++)
        {
            if (bytes[i] != prefix[i])
                return false;
        }
        return true;
    }

    /// <summary>
    /// 检查字节序列是否为有效的 UTF-8
    /// </summary>
    public static bool IsValidUtf8(byte[] bytes)
    {
        int i = 0;
        int expectedContinuation = 0;

        while (i < bytes.Length)
        {
            if (expectedContinuation > 0)
            {
                // 期望延续字节
                if ((bytes[i] & 0xC0) != 0x80)
                    return false;
                expectedContinuation--;
                i++;
                continue;
            }

            if (bytes[i] <= 0x7F)
            {
                // 单字节 ASCII 字符
                i++;
            }
            else if ((bytes[i] & 0xE0) == 0xC0)
            {
                // 双字节字符：110xxxxx 10xxxxxx
                if (bytes[i] < 0xC2)
                    return false; // 过长编码检查
                expectedContinuation = 1;
                i++;
            }
            else if ((bytes[i] & 0xF0) == 0xE0)
            {
                // 三字节字符：1110xxxx 10xxxxxx 10xxxxxx
                expectedContinuation = 2;
                i++;
            }
            else if ((bytes[i] & 0xF8) == 0xF0)
            {
                // 四字节字符：11110xxx 10xxxxxx 10xxxxxx 10xxxxxx
                if (bytes[i] > 0xF4)
                    return false; // 超出 Unicode 范围
                expectedContinuation = 3;
                i++;
            }
            else
            {
                return false;
            }
        }

        // 所有延续字节都已消耗完毕
        return expectedContinuation == 0;
    }

    /// <summary>
    /// 通过启发式分析检测编码
    /// 基于字节分布特征推断可能的编码
    /// </summary>
    private static Encoding DetectByHeuristics(byte[] bytes)
    {
        // 统计零字节位置，用于区分 UTF-16 和单字节编码
        int evenZeros = 0;
        int oddZeros = 0;

        for (int i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == 0)
            {
                if (i % 2 == 0)
                    evenZeros++;
                else
                    oddZeros++;
            }
        }

        // 如果偶数位置有大量零字节，可能是 UTF-16 BE
        if (evenZeros > bytes.Length * 0.1 && evenZeros > oddZeros * 3)
            return Encoding.BigEndianUnicode;

        // 如果奇数位置有大量零字节，可能是 UTF-16 LE
        if (oddZeros > bytes.Length * 0.1 && oddZeros > evenZeros * 3)
            return Encoding.Unicode;

        // 检查是否包含高位字节（可能是双字节编码）
        bool hasHighBytes = false;
        for (int i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] > 0x7F)
            {
                hasHighBytes = true;
                break;
            }
        }

        // 如果全是 ASCII 字符，返回 UTF-8
        if (!hasHighBytes)
            return Encoding.UTF8;

        // 尝试中文编码检测（GBK/GB2312）
        if (IsLikelyChineseEncoding(bytes))
            try { return Encoding.GetEncoding("gb18030"); }
            catch { return Encoding.Default; }

        // 尝试日文编码检测
        if (IsLikelyJapaneseEncoding(bytes))
            try { return Encoding.GetEncoding("shift_jis"); }
            catch { return Encoding.Default; }

        // 默认返回系统默认编码
        return Encoding.Default;
    }

    /// <summary>
    /// 判断是否可能是中文编码（GBK/GB2312/GB18030）
    /// </summary>
    private static bool IsLikelyChineseEncoding(byte[] bytes)
    {
        int chinesePairCount = 0;

        for (int i = 0; i < bytes.Length - 1; i++)
        {
            // GBK 第一字节范围：0x81-0xFE，第二字节范围：0x40-0xFE（不含 0x7F）
            if (bytes[i] >= 0x81 && bytes[i] <= 0xFE &&
                bytes[i + 1] >= 0x40 && bytes[i + 1] <= 0xFE &&
                bytes[i + 1] != 0x7F)
            {
                chinesePairCount++;
                i++; // 跳过第二字节
            }
        }

        // 如果有足够多的中文编码字节对，认为是中文编码
        return chinesePairCount > bytes.Length * 0.05;
    }

    /// <summary>
    /// 判断是否可能是日文编码（Shift-JIS）
    /// </summary>
    private static bool IsLikelyJapaneseEncoding(byte[] bytes)
    {
        int sjisPairCount = 0;

        for (int i = 0; i < bytes.Length - 1; i++)
        {
            // Shift-JIS 第一字节范围：0x81-0x9F, 0xE0-0xEF
            // 第二字节范围：0x40-0x7E, 0x80-0xFC
            if ((bytes[i] >= 0x81 && bytes[i] <= 0x9F) ||
                (bytes[i] >= 0xE0 && bytes[i] <= 0xEF))
            {
                if ((bytes[i + 1] >= 0x40 && bytes[i + 1] <= 0x7E) ||
                    (bytes[i + 1] >= 0x80 && bytes[i + 1] <= 0xFC))
                {
                    sjisPairCount++;
                    i++;
                }
            }
        }

        return sjisPairCount > bytes.Length * 0.05;
    }

    /// <summary>
    /// 获取文件内容的行数统计
    /// </summary>
    public static int CountLines(string content)
    {
        if (string.IsNullOrEmpty(content))
            return 0;

        int count = 1;
        int index = 0;

        while (index < content.Length)
        {
            if (content[index] == '\r')
            {
                count++;
                if (index + 1 < content.Length && content[index + 1] == '\n')
                    index++; // 跳过 \n（\r\n 换行）
            }
            else if (content[index] == '\n')
            {
                count++;
            }
            index++;
        }

        return count;
    }

    /// <summary>
    /// 检测文本使用的换行符类型
    /// </summary>
    public static string DetectLineEnding(string content)
    {
        if (string.IsNullOrEmpty(content))
            return "CRLF";

        int crlfCount = 0;
        int lfCount = 0;
        int crCount = 0;

        for (int i = 0; i < content.Length; i++)
        {
            if (content[i] == '\r')
            {
                if (i + 1 < content.Length && content[i + 1] == '\n')
                {
                    crlfCount++;
                    i++; // 跳过 \n
                }
                else
                {
                    crCount++;
                }
            }
            else if (content[i] == '\n')
            {
                lfCount++;
            }
        }

        // 返回占比最高的换行符类型
        if (crlfCount >= lfCount && crlfCount >= crCount)
            return "CRLF";
        if (lfCount >= crCount)
            return "LF";
        return "CR";
    }
}
