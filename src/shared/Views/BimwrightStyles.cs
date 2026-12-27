using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RvtMcp.Plugin.Views
{
    /// <summary>
    /// Standalone button/control styles for plugin windows — rounded chrome,
    /// animated border ring on hover, press-scale feedback. Self-contained:
    /// parsed from embedded XAML, no external resource files.
    /// </summary>
    internal static class BimwrightStyles
    {
        public const string ToolbarButtonKey = "BimToolbarButton";
        public const string PrimaryButtonKey = "BimPrimaryButton";
        public const string PlaceholderTextKey = "BimPlaceholderText";
        public const string IconButtonKey = "BimIconButton";
        public const string FieldKey = "BimField";

        // One per thread, see ReportsStyles.
        [System.ThreadStatic] private static ResourceDictionary _dictionary;

        public static ResourceDictionary Dictionary => _dictionary ??= Parse();

        // Dark brand surfaces shared by every window: petrol ink with an amber accent.
        internal static readonly Brush Ink = Frozen("#12343B");
        internal static readonly Brush InkRaised = Frozen("#1D4850");
        internal static readonly Brush OnInkSoft = Frozen("#A9C2C5");
        internal static readonly Brush Amber = Frozen("#F2A93B");
        private static readonly Brush SelectedRow = Frozen("#CFE8E4");

        /// <summary>
        /// Selected cells keep the focused highlight after the grid loses focus.
        /// The brushes stay on the cell style. A window-level SystemColors override
        /// paints the whole DataGrid, including the empty area.
        /// </summary>
        public static void KeepSelectionHighlight(DataGrid grid)
        {
            var selected = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
            selected.Setters.Add(new Setter(Control.BackgroundProperty, SelectedRow));
            selected.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
            selected.Setters.Add(new Setter(Control.BorderBrushProperty, SelectedRow));
            var style = new Style(typeof(DataGridCell));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            style.Triggers.Add(selected);
            grid.CellStyle = style;
        }

        private static Brush Frozen(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private static ResourceDictionary Parse()
        {
            const string xaml = @"<ResourceDictionary
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <!-- Palette -->
    <SolidColorBrush x:Key=""BimPrimary"" Color=""#FF0E7C7B""/>
    <SolidColorBrush x:Key=""BimPrimaryHover"" Color=""#FF0A5F5E""/>
    <SolidColorBrush x:Key=""BimPrimaryPressed"" Color=""#FF084746""/>
    <SolidColorBrush x:Key=""BimSurface"" Color=""#FFFFFF""/>
    <SolidColorBrush x:Key=""BimSurfaceHover"" Color=""#F3F0E9""/>
    <SolidColorBrush x:Key=""BimBackground"" Color=""#F6F4EF""/>
    <SolidColorBrush x:Key=""BimBorder"" Color=""#FFE5E0D5""/>
    <SolidColorBrush x:Key=""BimBorderStrong"" Color=""#FFC8C1B2""/>
    <SolidColorBrush x:Key=""BimText"" Color=""#FF1E293B""/>
    <SolidColorBrush x:Key=""BimTextSecondary"" Color=""#FF64748B""/>
    <SolidColorBrush x:Key=""BimTextOnPrimary"" Color=""#FFFFFFFF""/>
    <SolidColorBrush x:Key=""BimPressed"" Color=""#FFE5E0D5""/>

    <!-- Font family (Segoe UI) for common controls -->
    <Style TargetType=""{x:Type TextBlock}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    </Style>
    <Style x:Key=""BimPlaceholderText"" TargetType=""{x:Type TextBlock}"" BasedOn=""{StaticResource {x:Type TextBlock}}"">
        <Setter Property=""FontStyle"" Value=""Italic""/>
        <Setter Property=""Foreground"" Value=""#FF94A3B8""/>
        <Setter Property=""TextTrimming"" Value=""CharacterEllipsis""/>
        <Setter Property=""VerticalAlignment"" Value=""Center""/>
        <Setter Property=""IsHitTestVisible"" Value=""False""/>
    </Style>
    <Style TargetType=""{x:Type TextBox}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    </Style>
    <Style x:Key=""BimField"" TargetType=""{x:Type TextBox}"" BasedOn=""{StaticResource {x:Type TextBox}}"">
        <Setter Property=""Background"" Value=""White""/>
        <Setter Property=""BorderBrush"" Value=""#FFCFC8B9""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TextBox}"">
                    <Border x:Name=""Chrome"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""8"">
                        <ScrollViewer x:Name=""PART_ContentHost"" Margin=""{TemplateBinding Padding}"" VerticalAlignment=""{TemplateBinding VerticalContentAlignment}""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""Chrome"" Property=""BorderBrush"" Value=""#FF0E7C7B""/></Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False""><Setter Property=""Opacity"" Value=""0.5""/></Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type ComboBox}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    </Style>
    <Style TargetType=""{x:Type DataGrid}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
        <Setter Property=""Background"" Value=""White""/>
        <Setter Property=""RowBackground"" Value=""White""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""HorizontalGridLinesBrush"" Value=""#FFEFEBE3""/>
        <Setter Property=""VerticalGridLinesBrush"" Value=""#FFEFEBE3""/>
    </Style>

    <!-- Panel card: title over a thin rule instead of the classic group frame -->
    <Style TargetType=""{x:Type GroupBox}"">
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
        <Setter Property=""Background"" Value=""White""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type GroupBox}"">
                    <Border Background=""{TemplateBinding Background}"" BorderBrush=""#FFE5E0D5"" BorderThickness=""1"" CornerRadius=""12"" SnapsToDevicePixels=""True"">
                        <DockPanel>
                            <Border DockPanel.Dock=""Top"" Padding=""14,9,14,8"" BorderBrush=""#FFEFEBE3"" BorderThickness=""0,0,0,1"">
                                <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True""
                                                  TextElement.Foreground=""#FF12343B"" TextElement.FontSize=""13"" TextElement.FontWeight=""SemiBold""/>
                            </Border>
                            <ContentPresenter Margin=""{TemplateBinding Padding}""/>
                        </DockPanel>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Default button: rounded chrome, hover border ring, press scale -->
    <Style TargetType=""{x:Type Button}"">
        <Setter Property=""Background"" Value=""{StaticResource BimSurface}""/>
        <Setter Property=""Foreground"" Value=""{StaticResource BimText}""/>
        <Setter Property=""BorderThickness"" Value=""0.8""/>
        <Setter Property=""Padding"" Value=""12,4""/>
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
        <Setter Property=""FontSize"" Value=""12""/>
        <Setter Property=""FontWeight"" Value=""Medium""/>
        <Setter Property=""Height"" Value=""28""/>
        <Setter Property=""MinWidth"" Value=""80""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Grid RenderTransformOrigin=""0.5,0.5"" SnapsToDevicePixels=""True"" UseLayoutRounding=""True"">
                        <Grid.RenderTransform>
                            <ScaleTransform x:Name=""PressScale"" ScaleX=""1"" ScaleY=""1""/>
                        </Grid.RenderTransform>
                        <Border x:Name=""ButtonBorder""
                                Background=""{TemplateBinding Background}""
                                BorderThickness=""{TemplateBinding BorderThickness}""
                                CornerRadius=""6""
                                SnapsToDevicePixels=""True"">
                            <Border.BorderBrush>
                                <SolidColorBrush x:Name=""AnimatedBorderBrush"" Color=""#FFDDD7CA""/>
                            </Border.BorderBrush>
                            <Border.Effect>
                                <DropShadowEffect Color=""#18000000"" Direction=""270"" ShadowDepth=""1"" BlurRadius=""3"" Opacity=""0.25""/>
                            </Border.Effect>
                        </Border>
                        <ContentPresenter HorizontalAlignment=""Center""
                                          VerticalAlignment=""Center""
                                          Margin=""{TemplateBinding Padding}""/>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <ColorAnimation Storyboard.TargetName=""AnimatedBorderBrush""
                                                        Storyboard.TargetProperty=""Color""
                                                        To=""#FF0E7C7B"" Duration=""0:0:0.25""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <ColorAnimation Storyboard.TargetName=""AnimatedBorderBrush""
                                                        Storyboard.TargetProperty=""Color""
                                                        To=""#FFE5E0D5"" Duration=""0:0:0.25""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimSurfaceHover}""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimPressed}""/>
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleX"" To=""0.98"" Duration=""0:0:0.08""/>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleY"" To=""0.98"" Duration=""0:0:0.08""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleX"" To=""1"" Duration=""0:0:0.1""/>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleY"" To=""1"" Duration=""0:0:0.1""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimBackground}""/>
                            <Setter Property=""Foreground"" Value=""{StaticResource BimTextSecondary}""/>
                            <Setter Property=""Opacity"" Value=""0.6""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Toolbar button: compact variant -->
    <Style x:Key=""BimToolbarButton"" TargetType=""{x:Type Button}"" BasedOn=""{StaticResource {x:Type Button}}"">
        <Setter Property=""MinWidth"" Value=""0""/>
        <Setter Property=""Padding"" Value=""8,3""/>
        <Setter Property=""Margin"" Value=""3,2""/>
    </Style>

    <Style x:Key=""BimIconButton"" TargetType=""{x:Type Button}"" BasedOn=""{StaticResource {x:Type Button}}"">
        <Setter Property=""Width"" Value=""28""/>
        <Setter Property=""MinWidth"" Value=""28""/>
        <Setter Property=""Height"" Value=""28""/>
        <Setter Property=""Padding"" Value=""0""/>
        <Setter Property=""FontFamily"" Value=""Segoe MDL2 Assets""/>
        <Setter Property=""FontSize"" Value=""13""/>
    </Style>

    <!-- Primary action: filled blue, same ring/press choreography -->
    <Style x:Key=""BimPrimaryButton"" TargetType=""{x:Type Button}"">
        <Setter Property=""Background"" Value=""{StaticResource BimPrimary}""/>
        <Setter Property=""Foreground"" Value=""{StaticResource BimTextOnPrimary}""/>
        <Setter Property=""BorderThickness"" Value=""0.8""/>
        <Setter Property=""Padding"" Value=""12,4""/>
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
        <Setter Property=""FontSize"" Value=""12""/>
        <Setter Property=""FontWeight"" Value=""Medium""/>
        <Setter Property=""Height"" Value=""28""/>
        <Setter Property=""MinWidth"" Value=""80""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Grid RenderTransformOrigin=""0.5,0.5"" SnapsToDevicePixels=""True"" UseLayoutRounding=""True"">
                        <Grid.RenderTransform>
                            <ScaleTransform x:Name=""PressScale"" ScaleX=""1"" ScaleY=""1""/>
                        </Grid.RenderTransform>
                        <Border x:Name=""ButtonBorder""
                                Background=""{TemplateBinding Background}""
                                BorderThickness=""{TemplateBinding BorderThickness}""
                                CornerRadius=""6""
                                SnapsToDevicePixels=""True"">
                            <Border.BorderBrush>
                                <SolidColorBrush x:Name=""AnimatedBorderBrush"" Color=""#FF0A5F5E""/>
                            </Border.BorderBrush>
                            <Border.Effect>
                                <DropShadowEffect Color=""#18000000"" Direction=""270"" ShadowDepth=""1"" BlurRadius=""3"" Opacity=""0.25""/>
                            </Border.Effect>
                        </Border>
                        <ContentPresenter HorizontalAlignment=""Center""
                                          VerticalAlignment=""Center""
                                          Margin=""{TemplateBinding Padding}""/>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <ColorAnimation Storyboard.TargetName=""AnimatedBorderBrush""
                                                        Storyboard.TargetProperty=""Color""
                                                        To=""#FFFFFFFF"" Duration=""0:0:0.25""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <ColorAnimation Storyboard.TargetName=""AnimatedBorderBrush""
                                                        Storyboard.TargetProperty=""Color""
                                                        To=""#FF0A5F5E"" Duration=""0:0:0.25""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimPrimaryHover}""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimPrimaryPressed}""/>
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleX"" To=""0.98"" Duration=""0:0:0.08""/>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleY"" To=""0.98"" Duration=""0:0:0.08""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleX"" To=""1"" Duration=""0:0:0.1""/>
                                        <DoubleAnimation Storyboard.TargetName=""PressScale"" Storyboard.TargetProperty=""ScaleY"" To=""1"" Duration=""0:0:0.1""/>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter TargetName=""ButtonBorder"" Property=""Background"" Value=""{StaticResource BimBackground}""/>
                            <Setter Property=""Foreground"" Value=""{StaticResource BimTextSecondary}""/>
                            <Setter Property=""Opacity"" Value=""0.6""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <!-- ScrollBar: thin overlay track + rounded thumb (8px, resting opacity 0.22) -->
    <Style x:Key=""BimScrollBarTrackButtonStyle"" TargetType=""{x:Type RepeatButton}"">
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""IsTabStop"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type RepeatButton}"">
                    <Border Background=""Transparent""/>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""BimScrollBarThumbStyle"" TargetType=""{x:Type Thumb}"">
        <Setter Property=""Background"" Value=""#CFC8B9""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Thumb}"">
                    <Border x:Name=""ThumbBorder""
                            Margin=""1""
                            CornerRadius=""4""
                            Background=""{TemplateBinding Background}""/>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""ThumbBorder"" Property=""Background"" Value=""#AEB8C5""/>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True"">
                            <Setter TargetName=""ThumbBorder"" Property=""Background"" Value=""#94A3B8""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <ControlTemplate x:Key=""BimVerticalScrollBarTemplate"" TargetType=""{x:Type ScrollBar}"">
        <Grid Width=""{TemplateBinding Width}"" Background=""Transparent"" SnapsToDevicePixels=""True"">
            <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                <Track.DecreaseRepeatButton>
                    <RepeatButton Command=""ScrollBar.PageUpCommand"" Style=""{StaticResource BimScrollBarTrackButtonStyle}""/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                    <Thumb Style=""{StaticResource BimScrollBarThumbStyle}""/>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                    <RepeatButton Command=""ScrollBar.PageDownCommand"" Style=""{StaticResource BimScrollBarTrackButtonStyle}""/>
                </Track.IncreaseRepeatButton>
            </Track>
        </Grid>
    </ControlTemplate>

    <ControlTemplate x:Key=""BimHorizontalScrollBarTemplate"" TargetType=""{x:Type ScrollBar}"">
        <Grid Height=""{TemplateBinding Height}"" Background=""Transparent"" SnapsToDevicePixels=""True"">
            <Track x:Name=""PART_Track"">
                <Track.DecreaseRepeatButton>
                    <RepeatButton Command=""ScrollBar.PageLeftCommand"" Style=""{StaticResource BimScrollBarTrackButtonStyle}""/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                    <Thumb Style=""{StaticResource BimScrollBarThumbStyle}""/>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                    <RepeatButton Command=""ScrollBar.PageRightCommand"" Style=""{StaticResource BimScrollBarTrackButtonStyle}""/>
                </Track.IncreaseRepeatButton>
            </Track>
        </Grid>
    </ControlTemplate>

    <Style x:Key=""BimVerticalScrollBar"" TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""Orientation"" Value=""Vertical""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Opacity"" Value=""0.22""/>
        <Setter Property=""Width"" Value=""8""/>
        <Setter Property=""MinWidth"" Value=""8""/>
        <Setter Property=""Template"" Value=""{StaticResource BimVerticalScrollBarTemplate}""/>
    </Style>

    <Style x:Key=""BimHorizontalScrollBar"" TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""Orientation"" Value=""Horizontal""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Opacity"" Value=""0.22""/>
        <Setter Property=""Height"" Value=""8""/>
        <Setter Property=""MinHeight"" Value=""8""/>
        <Setter Property=""Template"" Value=""{StaticResource BimHorizontalScrollBarTemplate}""/>
    </Style>

    <Style x:Key=""BimScrollBar"" TargetType=""{x:Type ScrollBar}"" BasedOn=""{StaticResource BimVerticalScrollBar}"">
        <Style.Triggers>
            <Trigger Property=""Orientation"" Value=""Horizontal"">
                <Setter Property=""Height"" Value=""8""/>
                <Setter Property=""MinHeight"" Value=""8""/>
                <Setter Property=""Width"" Value=""Auto""/>
                <Setter Property=""MinWidth"" Value=""0""/>
                <Setter Property=""Template"" Value=""{StaticResource BimHorizontalScrollBarTemplate}""/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style TargetType=""{x:Type ScrollBar}"" BasedOn=""{StaticResource BimScrollBar}""/>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }
    }
}
