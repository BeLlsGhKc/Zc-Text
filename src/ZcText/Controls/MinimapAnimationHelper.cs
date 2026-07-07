using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace ZcText.Controls;

/// <summary>
/// 缩略滚动条动画辅助类
/// 提供标题悬停、预览浮窗淡入、平滑滚动等动画效果
/// </summary>
public static class MinimapAnimationHelper
{
    // 动画时长常量（毫秒）
    private const int HoverExpandDurationMs = 200;
    private const int FadeInDurationMs = 150;
    private const int FadeOutDurationMs = 100;
    private const int SmoothScrollDurationMs = 300;

    // 标题悬停时的扩展参数
    private const double HoverWidthExpandPx = 8;
    private const double HoverHeightExpandPx = 2;

    /// <summary>
    /// 为标题行创建悬停动画
    /// 鼠标悬停时标题条变长、颜色加深
    /// </summary>
    public static void AnimateTitleHover(Border border, bool isHover, double canvasWidth)
    {
        var visual = ElementCompositionPreview.GetElementVisual(border);
        var compositor = visual.Compositor;

        // 宽度动画：悬停时扩展
        var widthAnim = compositor.CreateVector2KeyFrameAnimation();
        widthAnim.Duration = TimeSpan.FromMilliseconds(HoverExpandDurationMs);
        widthAnim.InsertKeyFrame(1.0f,
            isHover ? new System.Numerics.Vector2((float)(canvasWidth + HoverWidthExpandPx), 0) : new System.Numerics.Vector2((float)canvasWidth, 0));
        widthAnim.Target = "Size";
        visual.StartAnimation("Size", widthAnim);

        // 位移动画：悬停时向左扩展
        var offsetAnim = compositor.CreateVector3KeyFrameAnimation();
        offsetAnim.Duration = TimeSpan.FromMilliseconds(HoverExpandDurationMs);
        offsetAnim.InsertKeyFrame(1.0f,
            isHover ? new System.Numerics.Vector3((float)(-HoverWidthExpandPx / 2), 0, 0) : new System.Numerics.Vector3(0, 0, 0));
        visual.StartAnimation("Offset", offsetAnim);

        // 颜色动画：悬停时加深
        var brush = border.Background as SolidColorBrush;
        if (brush != null)
        {
            var targetColor = isHover
                ? Color.FromArgb(255, 50, 100, 170)  // 加深的蓝色
                : Color.FromArgb(255, 74, 144, 217);  // 原始蓝色

            var colorAnim = compositor.CreateColorKeyFrameAnimation();
            colorAnim.Duration = TimeSpan.FromMilliseconds(HoverExpandDurationMs);
            colorAnim.InsertKeyFrame(1.0f, targetColor);
            // 注意：SolidColorBrush 的颜色动画需要通过属性动画实现
            // 这里使用 DispatcherTimer 作为备选方案
            AnimateBrushColor(brush, targetColor, HoverExpandDurationMs);
        }
    }

    /// <summary>
    /// 为预览浮窗执行淡入动画
    /// </summary>
    public static void FadeIn(UIElement element)
    {
        if (element == null) return;

        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;

        // 重置透明度
        visual.Opacity = 0f;

        // 创建淡入动画
        var fadeIn = compositor.CreateScalarKeyFrameAnimation();
        fadeIn.Duration = TimeSpan.FromMilliseconds(FadeInDurationMs);
        fadeIn.InsertKeyFrame(0.0f, 0f);
        fadeIn.InsertKeyFrame(1.0f, 1f);

        visual.StartAnimation("Opacity", fadeIn);
        visual.Opacity = 1f;  // 确保动画结束后保持可见
    }

    /// <summary>
    /// 为预览浮窗执行淡出动画
    /// </summary>
    public static void FadeOut(UIElement element, Action? onComplete = null)
    {
        if (element == null) return;

        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;

        // 创建淡出动画
        var fadeOut = compositor.CreateScalarKeyFrameAnimation();
        fadeOut.Duration = TimeSpan.FromMilliseconds(FadeOutDurationMs);
        fadeOut.InsertKeyFrame(0.0f, 1f);
        fadeOut.InsertKeyFrame(1.0f, 0f);

        // 使用 DispatcherTimer 在动画完成后隐藏元素
        // 因为 Composition 动画的 Completed 事件可能在非 UI 线程触发
        var timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromMilliseconds(FadeOutDurationMs + 16);
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            element.Visibility = Visibility.Collapsed;
            onComplete?.Invoke();
        };

        visual.StartAnimation("Opacity", fadeOut);
        timer.Start();
    }

    /// <summary>
    /// 执行平滑滚动动画
    /// 从当前位置滚动到目标位置
    /// </summary>
    public static void SmoothScrollTo(ScrollViewer scrollViewer, double targetOffset)
    {
        if (scrollViewer == null) return;

        var startOffset = scrollViewer.VerticalOffset;
        var distance = targetOffset - startOffset;

        // 如果距离很小，直接跳转
        if (Math.Abs(distance) < 1)
        {
            scrollViewer.ChangeView(null, targetOffset, null, true);
            return;
        }

        // 使用 DispatcherTimer 实现平滑滚动
        var timer = new DispatcherTimer();
        var startTime = DateTime.UtcNow;
        var duration = TimeSpan.FromMilliseconds(SmoothScrollDurationMs);

        timer.Interval = TimeSpan.FromMilliseconds(16);  // 约 60fps
        timer.Tick += (s, e) =>
        {
            var elapsed = DateTime.UtcNow - startTime;
            var progress = Math.Min(1.0, elapsed.TotalMilliseconds / duration.TotalMilliseconds);

            // 使用缓动函数（ease-out cubic）
            var easedProgress = 1.0 - Math.Pow(1.0 - progress, 3);

            var currentOffset = startOffset + distance * easedProgress;
            scrollViewer.ChangeView(null, currentOffset, null, true);

            if (progress >= 1.0)
            {
                timer.Stop();
                scrollViewer.ChangeView(null, targetOffset, null, true);
            }
        };

        timer.Start();
    }

    /// <summary>
    /// 颜色过渡动画（通过 DispatcherTimer 实现）
    /// </summary>
    private static void AnimateBrushColor(SolidColorBrush brush, Color targetColor, int durationMs)
    {
        var startColor = brush.Color;
        var startTime = DateTime.UtcNow;
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);

        timer.Tick += (s, e) =>
        {
            var elapsed = DateTime.UtcNow - startTime;
            var progress = Math.Min(1.0, elapsed.TotalMilliseconds / duration.TotalMilliseconds);

            // 线性插值计算中间颜色
            var r = (byte)(startColor.R + (targetColor.R - startColor.R) * progress);
            var g = (byte)(startColor.G + (targetColor.G - startColor.G) * progress);
            var b = (byte)(startColor.B + (targetColor.B - startColor.B) * progress);
            var a = (byte)(startColor.A + (targetColor.A - startColor.A) * progress);

            brush.Color = Color.FromArgb(a, r, g, b);

            if (progress >= 1.0)
            {
                brush.Color = targetColor;
                timer.Stop();
            }
        };

        timer.Start();
    }
}
