using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RvtMcp.Plugin.Views
{
    /// <summary>Shared History window chrome: flat tabs, wrapped tips, and eased scrolling.</summary>
    internal static class HistoryChrome
    {
        internal static Grid WithWatermark(TextBox input, TextBlock watermark)
        {
            watermark.IsHitTestVisible = false;
            void Refresh() => watermark.Visibility = string.IsNullOrEmpty(input.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            input.TextChanged += (s, e) => Refresh();
            Refresh();
            var host = new Grid();
            host.Children.Add(input);
            host.Children.Add(watermark);
            return host;
        }

        private static readonly DependencyProperty SmoothOffsetProperty = DependencyProperty.RegisterAttached(
            "SmoothOffset", typeof(double), typeof(HistoryChrome),
            new PropertyMetadata(0d, (d, e) => (d as ScrollViewer)?.ScrollToVerticalOffset((double)e.NewValue)));

        private static readonly DependencyProperty SmoothStateProperty = DependencyProperty.RegisterAttached(
            "SmoothState", typeof(WheelState), typeof(HistoryChrome), new PropertyMetadata(null));

        internal static ResourceDictionary TabDictionary()
        {
            const string xaml = @"<ResourceDictionary
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
    <Style TargetType=""{x:Type TabControl}"">
        <Setter Property=""Background"" Value=""#FFF6F4EF""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Padding"" Value=""0""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TabControl}"">
                    <DockPanel SnapsToDevicePixels=""True"" UseLayoutRounding=""True"">
                        <Border DockPanel.Dock=""Top"" Background=""#FF12343B"" SnapsToDevicePixels=""True"">
                            <DockPanel LastChildFill=""False"" Margin=""16,9,16,9"">
                                <ContentPresenter DockPanel.Dock=""Left"" Content=""{TemplateBinding Tag}"" VerticalAlignment=""Center""/>
                                <Border DockPanel.Dock=""Right"" Background=""#FF1D4850"" CornerRadius=""9"" Padding=""3"">
                                    <StackPanel IsItemsHost=""True"" Orientation=""Horizontal""/>
                                </Border>
                            </DockPanel>
                        </Border>
                        <ContentPresenter ContentSource=""SelectedContent""/>
                    </DockPanel>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type TabItem}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
        <Setter Property=""FontSize"" Value=""13""/>
        <Setter Property=""Foreground"" Value=""#FFA9C2C5""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Padding"" Value=""18,6""/>
        <Setter Property=""Margin"" Value=""0""/>
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TabItem}"">
                    <Border x:Name=""Head"" Background=""Transparent"" CornerRadius=""7"" Padding=""{TemplateBinding Padding}"" Cursor=""Hand"">
                        <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter Property=""Foreground"" Value=""#FFFFFFFF""/>
                        </Trigger>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter Property=""Foreground"" Value=""#FF12343B""/>
                            <Setter Property=""FontWeight"" Value=""SemiBold""/>
                            <Setter TargetName=""Head"" Property=""Background"" Value=""#FFF2A93B""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        /// <summary>Product mark and wordmark for the dark header band.</summary>
        internal static UIElement Brand()
        {
            var name = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 15, FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(10, 0, 10, 0) };
            name.Inlines.Add(new Run(BrandAssets.WordmarkLeft) { Foreground = Brushes.White });
            name.Inlines.Add(new Run(BrandAssets.WordmarkRight) { Foreground = BimwrightStyles.Amber });
            var brand = new StackPanel { Orientation = Orientation.Horizontal };
            brand.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(9), Background = BimwrightStyles.InkRaised,
                Child = new Image { Source = ReportAssets.Mark, Width = 26, Height = 26, FlowDirection = FlowDirection.LeftToRight } });
            brand.Children.Add(name);
            return brand;
        }

        internal static ToolTip Tip(string text)
        {
            var block = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 280 };
            var source = text ?? "";
            var index = 0;
            while (index < source.Length)
            {
                var open = source.IndexOf("**", index, StringComparison.Ordinal);
                if (open < 0)
                {
                    block.Inlines.Add(new Run(source.Substring(index)));
                    break;
                }
                if (open > index) block.Inlines.Add(new Run(source.Substring(index, open - index)));
                var close = source.IndexOf("**", open + 2, StringComparison.Ordinal);
                if (close < 0)
                {
                    block.Inlines.Add(new Run(source.Substring(open)));
                    break;
                }
                block.Inlines.Add(new Run(source.Substring(open + 2, close - open - 2)) { FontWeight = FontWeights.Bold });
                index = close + 2;
            }
            return new ToolTip { Content = block, FlowDirection = UiDirection.Current };
        }

        internal static void Guide(FrameworkElement element, string text)
        {
            if (element == null) return;
            element.ToolTip = Tip(text);
            ToolTipService.SetShowOnDisabled(element, true);
        }

        internal static void Wheel(ScrollViewer viewer, MouseWheelEventArgs e, double step)
        {
            if (viewer != null && !e.Handled && !SystemParameters.ClientAreaAnimation)
            {
                StopWheel(viewer);
                viewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(viewer.ScrollableHeight, viewer.VerticalOffset - e.Delta * step)));
                e.Handled = true;
                return;
            }
            if (viewer == null || e == null || viewer.ScrollableHeight <= 0) return;
            e.Handled = true;
            var state = viewer.GetValue(SmoothStateProperty) as WheelState;
            if (state == null)
            {
                state = new WheelState();
                viewer.SetValue(SmoothStateProperty, state);
            }
            var current = viewer.VerticalOffset;
            if (!state.Wheeling) state.Target = current;
            state.Target = Math.Max(0, Math.Min(viewer.ScrollableHeight, state.Target - e.Delta * step));
            var distance = Math.Abs(state.Target - current);
            if (distance < 0.5) return;
            var token = ++state.Token;
            state.Wheeling = true;
            viewer.BeginAnimation(SmoothOffsetProperty, null);
            viewer.SetCurrentValue(SmoothOffsetProperty, current);
            var duration = step < 0.4
                ? Math.Min(460, 220 + distance * 0.55)
                : Math.Min(320, 140 + distance * 0.35);
            var animation = new DoubleAnimation(current, state.Target, TimeSpan.FromMilliseconds(duration))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            animation.Completed += (s, args) =>
            {
                if (token == state.Token) state.Wheeling = false;
            };
            viewer.BeginAnimation(SmoothOffsetProperty, animation);
        }

        /// <summary>Stop an eased wheel movement before focus navigation chooses a new reading position.</summary>
        internal static void StopWheel(ScrollViewer viewer)
        {
            if (!(viewer?.GetValue(SmoothStateProperty) is WheelState state)) return;
            var offset = viewer.VerticalOffset;
            state.Token++;
            state.Wheeling = false;
            state.Target = offset;
            viewer.BeginAnimation(SmoothOffsetProperty, null);
            viewer.SetCurrentValue(SmoothOffsetProperty, offset);
        }

        internal static ScrollViewer FindScrollViewer(DependencyObject root)
        {
            if (root == null) return null;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var viewer = child as ScrollViewer ?? FindScrollViewer(child);
                if (viewer != null) return viewer;
            }
            return null;
        }

        internal static Border FadeEdge(bool top)
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(top ? (byte)96 : (byte)0, 255, 255, 255), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(top ? (byte)0 : (byte)96, 255, 255, 255), 1));
            brush.Freeze();
            return new Border
            {
                Height = 14,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom,
                IsHitTestVisible = false,
                Opacity = 0,
                Background = brush
            };
        }

        internal static void FadeTo(UIElement fade, bool show)
        {
            if (fade == null) return;
            fade.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(show ? 1 : 0, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        }

        private sealed class WheelState
        {
            public double Target;
            public bool Wheeling;
            public int Token;
        }
    }
}
