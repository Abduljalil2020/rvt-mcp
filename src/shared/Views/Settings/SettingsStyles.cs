using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace RvtMcp.Plugin.Views.Settings
{
    /// <summary>Window-scoped styles. Never changes the Revit host or the History window.</summary>
    internal static class SettingsStyles
    {
        internal static readonly Brush Background = Color("#F6F4EF");
        internal static readonly Brush Text = Color("#1E293B");
        internal static readonly Brush Secondary = Color("#64748B");
        internal static readonly Brush Line = Color("#E5E0D5");
        internal static readonly Brush Blue = Color("#0E7C7B");
        internal static readonly Brush Error = Color("#B42318");
        internal static readonly Brush Surface = Color("#FFFFFF");
        internal static readonly Brush SuccessText = Color("#067647");
        internal static readonly Brush SuccessFill = Color("#ECFDF3");
        internal static readonly Brush SuccessDot = Color("#17B26A");
        internal static readonly Brush WarningText = Color("#B54708");
        internal static readonly Brush WarningFill = Color("#FFFAEB");
        internal static readonly Brush WarningDot = Color("#F79009");
        internal static readonly Brush NeutralFill = Color("#F2EFE8");
        internal static readonly Brush NeutralDot = Color("#94A3B8");
        internal const double SidebarWidth = 184;

        // One per thread, see BimwrightStyles.
        [System.ThreadStatic] private static Style _comboBox;
        /// <summary>The drop-down style alone, so the filters in other windows match.</summary>
        internal static Style ComboBox => _comboBox ?? (_comboBox = (Style)Create()[typeof(System.Windows.Controls.ComboBox)]);

        internal static Geometry TabIcon(SettingsTab tab)
        {
            string data;
            switch (tab)
            {
                case SettingsTab.General: data = "M1,4 H9 M13,4 H15 M1,12 H3 M7,12 H15 M11,2 A2,2 0 1 1 10.99,2 M5,10 A2,2 0 1 1 4.99,10"; break;
                case SettingsTab.Toast: data = "M3,12 H13 L11.8,10 V7 A3.8,3.8 0 0 0 4.2,7 V10 Z M6.6,14 A1.6,1.6 0 0 0 9.4,14"; break;
                case SettingsTab.Tools: data = "M2,2 H7 V7 H2 Z M9,2 H14 V7 H9 Z M2,9 H7 V14 H2 Z M9,9 H14 V14 H9 Z"; break;
                default: data = "M8,1.5 A6.5,6.5 0 1 1 7.99,1.5 M8,7.3 V11.5 M8,4.6 V4.9"; break;
            }
            var geometry = Geometry.Parse(data);
            geometry.Freeze();
            return geometry;
        }

        internal static Brush Color(string hex)
        {
            var brush = new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        internal static ResourceDictionary Create()
        {
            var dictionary = (ResourceDictionary)XamlReader.Parse(Xaml);
            // Same overlay scrollbar as History; the window pairs it with ScrollBarFadeBehavior.
            dictionary.Add(typeof(ScrollBar), BimwrightStyles.Dictionary["BimScrollBar"]);
            return dictionary;
        }

        private const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='FocusRing'>
    <Setter Property='Control.Template'>
      <Setter.Value><ControlTemplate><Border BorderBrush='#0E7C7B' BorderThickness='2' CornerRadius='5' Margin='-3'/></ControlTemplate></Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='Button'>
    <Setter Property='Background' Value='White'/><Setter Property='Foreground' Value='#1E293B'/>
    <Setter Property='BorderBrush' Value='#CFC8B9'/><Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='12,4'/><Setter Property='MinHeight' Value='28'/>
    <Setter Property='FontSize' Value='13'/><Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Border x:Name='Chrome' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6'>
          <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Chrome' Property='BorderBrush' Value='#0E7C7B'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='Chrome' Property='Opacity' Value='0.75'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/><Setter Property='Cursor' Value='Arrow'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style x:Key='Primary' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Background' Value='#0E7C7B'/><Setter Property='Foreground' Value='White'/><Setter Property='BorderBrush' Value='#0E7C7B'/>
    <Style.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='#0B6968'/><Setter Property='BorderBrush' Value='#0B6968'/></Trigger>
    </Style.Triggers>
  </Style>
  <Style x:Key='Link' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Foreground' Value='#0E7C7B'/><Setter Property='Padding' Value='0,6'/><Setter Property='MinHeight' Value='0'/>
    <Style.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='#0A5F5E'/></Trigger>
    </Style.Triggers>
  </Style>
  <Style x:Key='Icon' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='BorderBrush' Value='Transparent'/>
    <Setter Property='Foreground' Value='#64748B'/><Setter Property='Padding' Value='0'/>
    <Setter Property='Width' Value='28'/><Setter Property='Height' Value='28'/><Setter Property='MinHeight' Value='28'/>
    <Setter Property='FontFamily' Value='Segoe MDL2 Assets'/><Setter Property='FontSize' Value='14'/><Setter Property='FontWeight' Value='Normal'/>
    <Style.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='#F2EFE8'/><Setter Property='Foreground' Value='#0E7C7B'/></Trigger>
    </Style.Triggers>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Grid Width='40' Height='24' Background='Transparent'>
          <Border x:Name='Track' Height='22' CornerRadius='11' Background='#94A3B8'/>
          <Ellipse x:Name='Thumb' Width='16' Height='16' Fill='White' HorizontalAlignment='Left' Margin='3,0,0,0'>
            <Ellipse.RenderTransform><TranslateTransform x:Name='Shift'/></Ellipse.RenderTransform>
          </Ellipse>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='Track' Property='Background' Value='#0E7C7B'/><Setter TargetName='Thumb' Property='RenderTransform'><Setter.Value><TranslateTransform X='18'/></Setter.Value></Setter></Trigger>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Track' Property='Opacity' Value='0.85'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBox'>
    <Setter Property='MinHeight' Value='28'/><Setter Property='Padding' Value='10,3'/>
    <Setter Property='Background' Value='White'/><Setter Property='Foreground' Value='#1E293B'/>
    <Setter Property='BorderBrush' Value='#CFC8B9'/><Setter Property='BorderThickness' Value='1'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='HorizontalContentAlignment' Value='Left'/>
    <Setter Property='ScrollViewer.CanContentScroll' Value='True'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ComboBox'>
        <Grid>
          <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}' ClickMode='Press'>
            <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>
              <Border x:Name='Chrome' Background='White' BorderBrush='#CFC8B9' BorderThickness='1' CornerRadius='6'>
                <Path Data='M0,0 L4,4 L8,0' Stroke='#64748B' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/>
              </Border>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Chrome' Property='BorderBrush' Value='#0E7C7B'/></Trigger></ControlTemplate.Triggers>
            </ControlTemplate></ToggleButton.Template>
          </ToggleButton>
          <ContentPresenter x:Name='SelectionDisplay' IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                            ContentStringFormat='{TemplateBinding SelectionBoxItemStringFormat}'
                            Margin='10,3,30,3' VerticalAlignment='Center' HorizontalAlignment='Left'/>
          <TextBlock x:Name='ReadOnlyDisplay' Text='{TemplateBinding Text}' IsHitTestVisible='False' Visibility='Collapsed'
                     Margin='10,3,30,3' VerticalAlignment='Center' HorizontalAlignment='Left'/>
          <Popup x:Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False'>
            <Border Background='White' BorderBrush='#CFC8B9' BorderThickness='1' CornerRadius='6' Margin='0,3,0,3'
                    MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='{TemplateBinding MaxDropDownHeight}'>
              <ScrollViewer Margin='4' CanContentScroll='True'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer>
            </Border>
          </Popup>
        </Grid>
        <ControlTemplate.Triggers>
          <MultiTrigger><MultiTrigger.Conditions>
            <Condition Property='IsEditable' Value='True'/><Condition Property='IsReadOnly' Value='True'/>
          </MultiTrigger.Conditions>
            <Setter TargetName='SelectionDisplay' Property='Visibility' Value='Collapsed'/>
            <Setter TargetName='ReadOnlyDisplay' Property='Visibility' Value='Visible'/>
          </MultiTrigger>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBoxItem'>
    <Setter Property='Padding' Value='8,4'/><Setter Property='MinHeight' Value='26'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
      <Border x:Name='Chrome' Background='Transparent' CornerRadius='4'><ContentPresenter Margin='{TemplateBinding Padding}'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Chrome' Property='Background' Value='#EDF5F3'/></Trigger>
        <Trigger Property='IsSelected' Value='True'><Setter TargetName='Chrome' Property='Background' Value='#E1F1EF'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TabControl'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TabControl'>
      <Grid KeyboardNavigation.TabNavigation='Local'>
        <Grid.ColumnDefinitions><ColumnDefinition Width='184'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
        <DockPanel LastChildFill='False'>
          <ContentPresenter DockPanel.Dock='Top' Content='{TemplateBinding Tag}'/>
          <StackPanel DockPanel.Dock='Top' IsItemsHost='True' KeyboardNavigation.TabIndex='1'/>
        </DockPanel>
        <DockPanel Grid.Column='1' Margin='24,18,24,0'>
          <TextBlock DockPanel.Dock='Top' Text='{Binding SelectedItem.Header, RelativeSource={RelativeSource TemplatedParent}}'
                     FontSize='20' FontWeight='SemiBold' Foreground='#12343B' Margin='0,0,0,14'/>
          <ContentPresenter x:Name='PART_SelectedContentHost' ContentSource='SelectedContent'/>
        </DockPanel>
      </Grid>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <!-- Tab page content inherits from its TabItem, so caption colour/weight live on the header presenter only. -->
  <Style TargetType='TabItem'>
    <Setter Property='Padding' Value='10,10'/><Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TabItem'>
      <Border x:Name='Row' Background='Transparent' CornerRadius='8' Margin='10,2' Cursor='Hand'>
        <Grid>
          <Border x:Name='Mark' Width='3' CornerRadius='1.5' Background='#F2A93B' HorizontalAlignment='Left' Margin='0,9' Visibility='Collapsed'/>
          <StackPanel Orientation='Horizontal' Margin='{TemplateBinding Padding}'>
            <Path x:Name='Icon' Data='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}' Width='16' Height='16'
                  Stroke='#A9C2C5' StrokeThickness='1.4' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Margin='2,0,10,0' VerticalAlignment='Center'/>
            <ContentPresenter x:Name='Header' ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center'
                              TextElement.Foreground='#A9C2C5' TextElement.FontSize='13.5'/>
          </StackPanel>
        </Grid>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Header' Property='TextElement.Foreground' Value='White'/></Trigger>
        <Trigger Property='IsSelected' Value='True'>
          <Setter TargetName='Row' Property='Background' Value='#1D4850'/>
          <Setter TargetName='Mark' Property='Visibility' Value='Visible'/>
          <Setter TargetName='Icon' Property='Stroke' Value='#F2A93B'/>
          <Setter TargetName='Header' Property='TextElement.Foreground' Value='White'/>
          <Setter TargetName='Header' Property='TextElement.FontWeight' Value='SemiBold'/>
        </Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='DataGrid'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='BorderThickness' Value='0'/>
    <Setter Property='RowBackground' Value='Transparent'/><Setter Property='AlternatingRowBackground' Value='Transparent'/>
    <Setter Property='HorizontalGridLinesBrush' Value='#F2EFE8'/><Setter Property='ColumnHeaderHeight' Value='32'/>
    <Setter Property='RowHeight' Value='32'/><Setter Property='FontSize' Value='12'/><Setter Property='Foreground' Value='#1E293B'/>
    <Setter Property='EnableRowVirtualization' Value='True'/><Setter Property='EnableColumnVirtualization' Value='True'/>
    <Setter Property='ScrollViewer.CanContentScroll' Value='True'/>
  </Style>
  <Style TargetType='DataGridColumnHeader'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='#64748B'/>
    <Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Padding' Value='12,0'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='DataGridColumnHeader'>
      <Border Background='{TemplateBinding Background}' BorderBrush='#E5E0D5' BorderThickness='0,0,0,1' Padding='{TemplateBinding Padding}'>
        <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
          <ContentPresenter VerticalAlignment='Center' RecognizesAccessKey='True'/>
          <Path x:Name='SortArrow' Data='M0,0 L4,4 L8,0' Stroke='#64748B' StrokeThickness='1.5' Margin='6,1,0,0'
                VerticalAlignment='Center' Visibility='Collapsed' RenderTransformOrigin='0.5,0.5'/>
        </StackPanel>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property='SortDirection' Value='Ascending'>
          <Setter TargetName='SortArrow' Property='Visibility' Value='Visible'/>
          <Setter TargetName='SortArrow' Property='RenderTransform'><Setter.Value><RotateTransform Angle='180'/></Setter.Value></Setter>
        </Trigger>
        <Trigger Property='SortDirection' Value='Descending'><Setter TargetName='SortArrow' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='#1E293B'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='DataGridRow'>
    <Style.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='#FBFAF6'/></Trigger>
    </Style.Triggers>
  </Style>
  <Style TargetType='DataGridCell'>
    <Setter Property='BorderThickness' Value='0'/><Setter Property='Padding' Value='12,0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='DataGridCell'>
      <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center'/></Border>
    </ControlTemplate></Setter.Value></Setter>
    <Style.Triggers>
      <Trigger Property='IsSelected' Value='True'><Setter Property='Background' Value='#E1F1EF'/><Setter Property='Foreground' Value='#1E293B'/></Trigger>
      <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter Property='Background' Value='#CFE8E4'/></Trigger>
    </Style.Triggers>
  </Style>
  <Style TargetType='Slider'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Slider'>
        <Grid VerticalAlignment='Center' Height='22'>
          <Border Height='4' CornerRadius='2' Background='#CFC8B9' VerticalAlignment='Center'/>
          <Track x:Name='PART_Track' VerticalAlignment='Center'>
            <Track.DecreaseRepeatButton>
              <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>
                <RepeatButton.Template>
                  <ControlTemplate TargetType='RepeatButton'>
                    <Border Height='4' CornerRadius='2' Background='#0E7C7B' VerticalAlignment='Center'/>
                  </ControlTemplate>
                </RepeatButton.Template>
              </RepeatButton>
            </Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>
                <RepeatButton.Template>
                  <ControlTemplate TargetType='RepeatButton'>
                    <Border Height='16' Background='Transparent'/>
                  </ControlTemplate>
                </RepeatButton.Template>
              </RepeatButton>
            </Track.IncreaseRepeatButton>
            <Track.Thumb>
              <Thumb Width='16' Height='16' Focusable='False'>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'>
                    <Ellipse x:Name='Knob' Fill='White' Stroke='#0E7C7B' StrokeThickness='2'/>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Knob' Property='Fill' Value='#EAF6F4'/></Trigger>
                      <Trigger Property='IsDragging' Value='True'><Setter TargetName='Knob' Property='Fill' Value='#D3EDE9'/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }
}
