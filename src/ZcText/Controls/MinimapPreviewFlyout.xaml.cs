using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ZcText.Models;

namespace ZcText.Controls;

public sealed partial class MinimapPreviewFlyout : UserControl
{
    // 动画状态标记
    private bool _isShowing;

    public MinimapPreviewFlyout()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 显示预览（带动画效果）
    /// </summary>
    public void ShowPreview(TitleMarker marker)
    {
        // 更新内容
        TitleText.Text = marker.Title;
        PreviewText.Text = string.IsNullOrWhiteSpace(marker.Preview)
            ? "无预览内容"
            : marker.Preview;
        LevelText.Text = $"H{marker.Level}";
        LineInfoText.Text = $"行 {marker.LineIndex + 1}";

        // 根据标题级别调整指示器颜色
        UpdateLevelIndicator(marker.Level);

        // 如果之前是隐藏状态，执行淡入动画
        if (Visibility != Visibility.Visible || !_isShowing)
        {
            Visibility = Visibility.Visible;
            _isShowing = true;
            MinimapAnimationHelper.FadeIn(this);
        }
    }

    /// <summary>
    /// 隐藏预览（带动画效果）
    /// </summary>
    public void HidePreview(Action? onHidden = null)
    {
        if (Visibility == Visibility.Visible)
        {
            _isShowing = false;
            MinimapAnimationHelper.FadeOut(this, () =>
            {
                // 动画完成后重置状态
                if (!_isShowing)
                {
                    Visibility = Visibility.Collapsed;
                    onHidden?.Invoke();
                }
            });
        }
        else
        {
            onHidden?.Invoke();
        }
    }

    /// <summary>
    /// 根据标题级别更新指示器样式
    /// </summary>
    private void UpdateLevelIndicator(int level)
    {
        var color = level switch
        {
            1 => Microsoft.UI.Colors.OrangeRed,
            2 => Microsoft.UI.Colors.DodgerBlue,
            3 => Microsoft.UI.Colors.MediumSeaGreen,
            _ => Microsoft.UI.Colors.Gray
        };

        LevelIndicator.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(color);
    }
}
