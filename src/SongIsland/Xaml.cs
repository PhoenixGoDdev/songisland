namespace SongIsland
{
    static class Xaml
    {
        // The island is one black pill. It has two faces that cross-fade: a small "bar" (cover + title + equalizer)
        // and a bigger "card" (cover, title, controls and a progress bar). The code animates the pill between sizes.
        public const string Island = """
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="SongIsland" Width="440" Height="140"
        WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        ShowInTaskbar="False" ShowActivated="False" Topmost="True" ResizeMode="NoResize"
        UseLayoutRounding="True" SnapsToDevicePixels="True"
        FontFamily="Segoe UI Variable Text, Segoe UI"
        TextOptions.TextRenderingMode="Grayscale" TextOptions.TextFormattingMode="Display">
  <Window.Resources>
    <Style x:Key="Ico" TargetType="Button">
      <Setter Property="Width" Value="38"/>
      <Setter Property="Height" Value="38"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Focusable" Value="False"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Border x:Name="b" Background="Transparent" CornerRadius="19">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#2EFFFFFF"/></Trigger>
              <Trigger Property="IsPressed" Value="True"><Setter TargetName="b" Property="Background" Value="#47FFFFFF"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>

  <Grid>
    <!-- The island hangs from the top edge of the screen. The black shape is drawn in code: flat on top, rounded
         at the bottom, with a small concave curve on each side where it flows into the screen edge. -->
    <Grid x:Name="Pill" Width="170" Height="34" HorizontalAlignment="Center" VerticalAlignment="Top">
      <Grid.RenderTransform><TranslateTransform x:Name="PillShift" Y="-40"/></Grid.RenderTransform>
      <Path x:Name="ShapeFill">
        <Path.Fill>
          <!-- see-through black: whatever is behind shows faintly, darker at the top so it blends into the screen edge -->
          <LinearGradientBrush StartPoint="0,0" EndPoint="0,1">
            <GradientStop Color="#F2000000" Offset="0"/>
            <GradientStop Color="#D40A0A10" Offset="1"/>
          </LinearGradientBrush>
        </Path.Fill>
      </Path>
      <Path x:Name="ShapeLine" Stroke="#38FFFFFF" StrokeThickness="1" IsHitTestVisible="False"/>
      <Grid x:Name="Content" ClipToBounds="True">

        <!-- small face: cover on the left, equalizer on the right, title and artist when it "peeks" -->
        <Grid x:Name="Bar" Margin="8,0,15,0">
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width="Auto"/>
            <ColumnDefinition Width="*"/>
            <ColumnDefinition Width="Auto"/>
          </Grid.ColumnDefinitions>
          <Border x:Name="BarArt" Width="26" Height="26" CornerRadius="13" Background="#2A2A2E">
            <TextBlock x:Name="BarNote" Text="&#x266A;" Foreground="#99FFFFFF" FontSize="14" HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <StackPanel x:Name="BarText" Grid.Column="1" VerticalAlignment="Center" Margin="10,0,10,0" Opacity="0">
            <TextBlock x:Name="BarTitle" FontSize="12.5" FontWeight="SemiBold" Foreground="White" TextTrimming="CharacterEllipsis"/>
            <TextBlock x:Name="BarArtist" FontSize="11" Foreground="#99FFFFFF" TextTrimming="CharacterEllipsis"/>
          </StackPanel>
          <Border x:Name="BarEq" Grid.Column="2" Width="18" Height="16" VerticalAlignment="Center"/>
        </Grid>

        <!-- big face -->
        <Grid x:Name="Card" Width="400" Height="120" HorizontalAlignment="Center" VerticalAlignment="Center" Opacity="0" IsHitTestVisible="False">
          <Grid Margin="16,24,12,12">
            <Grid.RowDefinitions>
              <RowDefinition Height="Auto"/>
              <RowDefinition Height="*"/>
              <RowDefinition Height="Auto"/>
            </Grid.RowDefinitions>

            <Grid Grid.Row="0">
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="*"/>
                <ColumnDefinition Width="Auto"/>
              </Grid.ColumnDefinitions>
              <Border x:Name="CardArt" Width="56" Height="56" CornerRadius="12" Background="#2A2A2E">
                <TextBlock x:Name="CardNote" Text="&#x266A;" Foreground="#99FFFFFF" FontSize="24" HorizontalAlignment="Center" VerticalAlignment="Center"/>
              </Border>
              <StackPanel Grid.Column="1" VerticalAlignment="Center" Margin="12,0,6,0">
                <TextBlock x:Name="CardTitle" FontSize="15" FontWeight="SemiBold" Foreground="White" TextTrimming="CharacterEllipsis"/>
                <TextBlock x:Name="CardArtist" FontSize="13" Foreground="#A8FFFFFF" TextTrimming="CharacterEllipsis" Margin="0,1,0,0"/>
              </StackPanel>
              <StackPanel Grid.Column="2" Orientation="Horizontal" VerticalAlignment="Center">
                <Button x:Name="PrevBtn" Style="{StaticResource Ico}" ToolTip="Previous">
                  <Path Data="M18,6 L9.5,12 L18,18 Z M8,6 H5.5 V18 H8 Z" Fill="White" Stroke="White" StrokeThickness="1.4" StrokeLineJoin="Round" Stretch="Uniform" Width="15" Height="15"/>
                </Button>
                <Button x:Name="PlayBtn" Style="{StaticResource Ico}" ToolTip="Play / pause">
                  <Grid>
                    <Path x:Name="PlayIcon" Data="M8,5 L19,12 L8,19 Z" Fill="White" Stroke="White" StrokeThickness="1.4" StrokeLineJoin="Round" Stretch="Uniform" Width="17" Height="17" Margin="2,0,0,0"/>
                    <Path x:Name="PauseIcon" Data="M7,5 H10.5 V19 H7 Z M13.5,5 H17 V19 H13.5 Z" Fill="White" Stroke="White" StrokeThickness="1.4" StrokeLineJoin="Round" Stretch="Uniform" Width="17" Height="17" Visibility="Collapsed"/>
                  </Grid>
                </Button>
                <Button x:Name="NextBtn" Style="{StaticResource Ico}" ToolTip="Next">
                  <Path Data="M6,6 L14.5,12 L6,18 Z M16,6 H18.5 V18 H16 Z" Fill="White" Stroke="White" StrokeThickness="1.4" StrokeLineJoin="Round" Stretch="Uniform" Width="15" Height="15"/>
                </Button>
              </StackPanel>
            </Grid>

            <Grid Grid.Row="2" Height="18">
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="*"/>
                <ColumnDefinition Width="Auto"/>
              </Grid.ColumnDefinitions>
              <TextBlock x:Name="TimeL" Text="0:00" FontSize="10.5" Foreground="#99FFFFFF" VerticalAlignment="Center" MinWidth="30"/>
              <Grid x:Name="SeekHit" Grid.Column="1" Background="Transparent" Margin="6,0">
                <Border x:Name="SeekTrack" Height="4" CornerRadius="2" Background="#33FFFFFF" VerticalAlignment="Center">
                  <Border x:Name="SeekFill" HorizontalAlignment="Left" Width="0" CornerRadius="2" Background="White"/>
                </Border>
              </Grid>
              <TextBlock x:Name="TimeR" Grid.Column="2" Text="" FontSize="10.5" Foreground="#99FFFFFF" VerticalAlignment="Center" TextAlignment="Right" MinWidth="30"/>
            </Grid>
          </Grid>
          <Button x:Name="CloseBtn" Style="{StaticResource Ico}" Width="20" Height="20" HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,9,16,0" Opacity="0.6" ToolTip="Hide">
            <Path Data="M6,6 L18,18 M18,6 L6,18" Stroke="White" StrokeThickness="2.2" StrokeStartLineCap="Round" StrokeEndLineCap="Round" Stretch="Uniform" Width="8" Height="8"/>
          </Button>
        </Grid>

      </Grid>
    </Grid>
  </Grid>
</Window>
""";

        // The Settings window: only the styles and an empty page live here, the rows are built in SettingsWindow.cs.
        public const string SettingsPage = """
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="SongIsland settings" Width="560" Height="740" MinWidth="460" MinHeight="420"
        WindowStartupLocation="CenterScreen" Background="#FF121214" Foreground="White"
        FontFamily="Segoe UI Variable Text, Segoe UI" TextOptions.TextFormattingMode="Display">
  <Window.Resources>
    <Style x:Key="Switch" TargetType="CheckBox">
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Focusable" Value="False"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="CheckBox">
            <Grid Width="44" Height="26" Background="Transparent">
              <Border x:Name="Track" CornerRadius="13" Background="#4A4A4E"/>
              <Ellipse x:Name="Knob" Width="20" Height="20" Fill="White" HorizontalAlignment="Left" Margin="3,0,0,0"/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsChecked" Value="True">
                <Setter TargetName="Track" Property="Background" Value="#8B5CF6"/>
                <Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right"/>
                <Setter TargetName="Knob" Property="Margin" Value="0,0,3,0"/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key="Seg" TargetType="RadioButton">
      <Setter Property="Foreground" Value="#C8FFFFFF"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="FontSize" Value="12.5"/>
      <Setter Property="Focusable" Value="False"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="RadioButton">
            <Border x:Name="b" CornerRadius="7" Background="Transparent" Padding="10,6">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#33FFFFFF"/></Trigger>
              <Trigger Property="IsChecked" Value="True">
                <Setter TargetName="b" Property="Background" Value="#8B5CF6"/>
                <Setter Property="Foreground" Value="White"/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key="Btn" TargetType="Button">
      <Setter Property="Foreground" Value="White"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Focusable" Value="False"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Border x:Name="b" Background="#3A3A3E" CornerRadius="8" Padding="14,7">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#4C4C52"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>
  <ScrollViewer VerticalScrollBarVisibility="Auto">
    <StackPanel x:Name="Page" Margin="24,20,24,26"/>
  </ScrollViewer>
</Window>
""";

        public const string Shortcut = """
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="SongIsland shortcut" Width="380" Height="236" ResizeMode="NoResize" Topmost="True"
        WindowStartupLocation="CenterScreen" Background="#FF1C1C1E" FontFamily="Segoe UI Variable Text, Segoe UI">
  <Window.Resources>
    <Style x:Key="Btn" TargetType="Button">
      <Setter Property="Width" Value="78"/>
      <Setter Property="Height" Value="32"/>
      <Setter Property="Foreground" Value="White"/>
      <Setter Property="Margin" Value="8,0,0,0"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Border x:Name="b" Background="#3A3A3E" CornerRadius="8">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#4A4A50"/></Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>
  <StackPanel Margin="24,22,24,20">
    <TextBlock Text="Show / hide shortcut" Foreground="White" FontSize="17" FontWeight="SemiBold"/>
    <TextBlock Text="Press the keys you want to use, for example Ctrl + Alt + M." Foreground="#A8FFFFFF" FontSize="13" TextWrapping="Wrap" Margin="0,4,0,14"/>
    <Border Background="#2A2A2E" CornerRadius="9" Height="46" BorderBrush="#40FFFFFF" BorderThickness="1">
      <TextBlock x:Name="Keys" Foreground="White" FontSize="18" FontWeight="SemiBold" HorizontalAlignment="Center" VerticalAlignment="Center"/>
    </Border>
    <TextBlock x:Name="Msg" Foreground="#FFFCA5A5" FontSize="12" Margin="0,8,0,0" Height="16"/>
    <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Margin="0,10,0,0">
      <Button x:Name="Reset" Content="Reset" Style="{StaticResource Btn}"/>
      <Button x:Name="Cancel" Content="Cancel" Style="{StaticResource Btn}"/>
      <Button x:Name="Save" Content="Save" Style="{StaticResource Btn}"/>
    </StackPanel>
  </StackPanel>
</Window>
""";
    }
}
