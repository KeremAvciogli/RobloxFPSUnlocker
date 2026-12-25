// FPS Unlocker: Roblox'un kendi ayar dosyasındaki FramerateCap değerini değiştirir.
// Belleğe, oyun dosyalarına ya da FFlag'lere dokunmaz.
// Changes FramerateCap in Roblox's own settings file; no memory access, no game files, no FFlags.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

[assembly: AssemblyTitle("FPS Unlocker")]
[assembly: AssemblyProduct("FPS Unlocker")]
[assembly: AssemblyDescription("FPS Unlocker for Roblox")]
[assembly: AssemblyCompany("KeremAvciogli")]
[assembly: AssemblyCopyright("Copyright (c) 2026 KeremAvciogli")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class Dil
{
    public static bool Tr = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";
    public static string S(string tr, string en) { return Tr ? tr : en; }
}

static class Ayar
{
    public const int Sinirsiz = 9999;
    static readonly Regex Desen = new Regex("(<int name=\"FramerateCap\">)(-?\\d+)(</int>)");
    public static string Dosya;
    public static string Surec = "RobloxPlayerBeta";

    static string Bul()
    {
        string klasor = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");
        if (!Directory.Exists(klasor)) return null;
        return Directory.GetFiles(klasor, "GlobalBasicSettings_*.xml")
            .Select(y => new { y, m = Regex.Match(System.IO.Path.GetFileName(y), @"^GlobalBasicSettings_(\d+)\.xml$") })
            .Where(a => a.m.Success)
            .OrderBy(a => int.Parse(a.m.Groups[1].Value))
            .Select(a => a.y).LastOrDefault();
    }

    // null: dosya ya da değer yok
    public static int? Oku()
    {
        if (Dosya == null) Dosya = Bul();
        if (Dosya == null || !File.Exists(Dosya)) return null;
        Match m = Desen.Match(File.ReadAllText(Dosya));
        if (!m.Success) return null;
        int d;
        if (!int.TryParse(m.Groups[2].Value, out d)) return null;
        return d <= 0 ? 60 : d; // -1: Roblox varsayılanı (60)
    }

    public static bool Kilitli
    {
        get
        {
            try { return Dosya != null && File.Exists(Dosya) && (File.GetAttributes(Dosya) & FileAttributes.ReadOnly) != 0; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    public static void Yaz(int fps, bool kilit)
    {
        string metin = File.ReadAllText(Dosya), gecici = Dosya + ".fpsyeni";
        if (!Desen.IsMatch(metin)) throw new IOException(Dil.S("FPS ayarı dosyada yok.", "The FPS setting is missing from the file."));
        bool eskiKilit = Kilitli;
        try
        {
            // Tek adımda değiştirir: yarıda kesilirse ayar dosyası bozulmaz, eski hâli .fpsyedek olur.
            File.WriteAllText(gecici, Desen.Replace(metin, "${1}" + fps + "${3}"));
            new FileInfo(Dosya).IsReadOnly = false;
            File.Replace(gecici, Dosya, Dosya + ".fpsyedek");
            new FileInfo(Dosya).IsReadOnly = kilit;
        }
        catch
        {
            if (File.Exists(Dosya)) new FileInfo(Dosya).IsReadOnly = eskiKilit;
            File.Delete(gecici);
            throw;
        }
    }

    public static bool RobloxAcik()
    {
        Process[] p = Process.GetProcessesByName(Surec);
        foreach (Process s in p) s.Dispose();
        return p.Length > 0;
    }

    // Roblox kapanırken ayarları dosyaya yazar ve tepside açık kalabilir; tamamen bitmeden yazmayız.
    public static void RobloxKapat()
    {
        // Süreç bu sırada kendiliğinden kapanabilir; sonucu en sondaki denetim belirler.
        foreach (Process s in Process.GetProcessesByName(Surec))
            try { if (s.CloseMainWindow()) s.WaitForExit(4000); } catch (InvalidOperationException) { }
        for (int i = 0; i < 3 && RobloxAcik(); i++)
        {
            foreach (Process s in Process.GetProcessesByName(Surec))
                try { s.Kill(); s.WaitForExit(3000); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            Thread.Sleep(700);
        }
        if (RobloxAcik()) throw new IOException("Roblox kapanmadı");
    }
}

// FPS cetveli: sınır varken çubuk değerde durur, sınırsızda pencerenin kenarından taşar.
class Cetvel : FrameworkElement
{
    const double Pay = 7; // kaydırıcı tutamağının yarısı
    public double SagBosluk;
    public int En = 30, Boy = 360, Ekran = 60;
    public Brush Dolu, Bos, Cizgi, Yazi;

    public static readonly DependencyProperty UcProperty = DependencyProperty.Register("Uc", typeof(double), typeof(Cetvel),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Uc { get { return (double)GetValue(UcProperty); } set { SetValue(UcProperty, value); } }

    public double X(double fps) { return Pay + (fps - En) / (Boy - En) * (ActualWidth - SagBosluk - 2 * Pay); }

    protected override void OnRender(DrawingContext dc)
    {
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)));
        dc.DrawRoundedRectangle(Bos, null, new Rect(0, 6, ActualWidth + 10, 20), 4, 4);
        if (Uc > 0) dc.DrawRoundedRectangle(Dolu, null, new Rect(0, 6, Uc, 20), 4, 4);
        for (int f = En; f <= Boy; f += 30) dc.DrawRectangle(Cizgi, null, new Rect(Math.Round(X(f)), 33, 1, 5));
        double x = Math.Round(X(Ekran));
        dc.DrawRectangle(Yazi, null, new Rect(x - 1, 33, 3, 11));
#pragma warning disable 618 // PixelsPerDip'siz kurucu .NET 4.6 öncesinde de var
        var t = new FormattedText(string.Format(Dil.S("Ekranın {0} Hz", "Your display: {0} Hz"), Ekran), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 13, Yazi);
#pragma warning restore 618
        dc.DrawText(t, new Point(Math.Max(0, Math.Min(x - t.Width / 2, ActualWidth - SagBosluk - t.Width)), 47));
        dc.Pop();
    }
}

class Pencere : Window
{
    const string Surum = "1.0.0";
    const string Adres = "https://github.com/KeremAvciogli/RobloxFPSUnlocker";
    const double Kenar = 32;

    const string Xaml = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Background='#262E42'
      TextElement.FontFamily='Bahnschrift, Segoe UI' TextElement.Foreground='#F0F2F7' TextElement.FontSize='15'>
  <Grid.Resources>
    <SolidColorBrush x:Key='Alt' Color='#1D2434'/>
    <SolidColorBrush x:Key='Yuzey' Color='#3A4560'/>
    <SolidColorBrush x:Key='Uzerinde' Color='#48557A'/>
    <SolidColorBrush x:Key='Metin' Color='#F0F2F7'/>
    <SolidColorBrush x:Key='Soluk' Color='#B3BCD0'/>
    <SolidColorBrush x:Key='Amber' Color='#FFBF47'/>
    <SolidColorBrush x:Key='Koyu' Color='#1D2434'/>
    <SolidColorBrush x:Key='Yesil' Color='#7BD69A'/>
    <Style x:Key='Odak'><Setter Property='Control.Template'><Setter.Value><ControlTemplate>
      <Rectangle Margin='-4' RadiusX='7' RadiusY='7' Stroke='#F0F2F7' StrokeThickness='2'/>
    </ControlTemplate></Setter.Value></Setter></Style>

    <Style x:Key='Anahtar' TargetType='CheckBox'>
      <Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
      <Setter Property='Foreground' Value='{StaticResource Metin}'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
        <DockPanel Background='Transparent'>
          <Border x:Name='Ray' DockPanel.Dock='Right' VerticalAlignment='Top' Margin='20,0,0,0' Width='50' Height='28' CornerRadius='14' Background='{StaticResource Yuzey}' BorderBrush='#8792AE' BorderThickness='1.5'>
            <Ellipse x:Name='Topuz' Width='18' Height='18' Margin='3.5,0' HorizontalAlignment='Left' Fill='{StaticResource Metin}'>
              <Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform>
            </Ellipse>
          </Border>
          <ContentPresenter VerticalAlignment='Center'/>
        </DockPanel>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Ray' Property='Background' Value='{StaticResource Uzerinde}'/></Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='Ray' Property='Background' Value='{StaticResource Amber}'/>
            <Setter TargetName='Ray' Property='BorderBrush' Value='{StaticResource Amber}'/>
            <Setter TargetName='Topuz' Property='Fill' Value='{StaticResource Koyu}'/>
            <Trigger.EnterActions><BeginStoryboard><Storyboard>
              <DoubleAnimation Storyboard.TargetName='Topuz' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.X)' To='22' Duration='0:0:0.14'/>
            </Storyboard></BeginStoryboard></Trigger.EnterActions>
            <Trigger.ExitActions><BeginStoryboard><Storyboard>
              <DoubleAnimation Storyboard.TargetName='Topuz' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.X)' To='0' Duration='0:0:0.14'/>
            </Storyboard></BeginStoryboard></Trigger.ExitActions>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>

    <Style x:Key='Hazir' TargetType='Button'>
      <Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
      <Setter Property='Foreground' Value='{StaticResource Metin}'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='K' CornerRadius='4' Background='{StaticResource Yuzey}' BorderThickness='2' BorderBrush='{StaticResource Yuzey}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='K' Property='Background' Value='{StaticResource Uzerinde}'/><Setter TargetName='K' Property='BorderBrush' Value='{StaticResource Uzerinde}'/></Trigger>
          <Trigger Property='Tag' Value='secili'>
            <Setter TargetName='K' Property='BorderBrush' Value='{StaticResource Amber}'/>
            <Setter Property='Foreground' Value='{StaticResource Amber}'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>

    <Style x:Key='Ana' TargetType='Button'>
      <Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
      <Setter Property='Foreground' Value='{StaticResource Koyu}'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='K' CornerRadius='6' Background='{StaticResource Amber}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='K' Property='Background' Value='#FFD078'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='K' Property='Background' Value='#EBA92E'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter TargetName='K' Property='Background' Value='#2F3850'/>
            <Setter Property='Foreground' Value='{StaticResource Soluk}'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>

    <Style x:Key='Baslik' TargetType='Button'>
      <Setter Property='Width' Value='46'/>
      <Setter Property='Focusable' Value='False'/>
      <Setter Property='Foreground' Value='{StaticResource Soluk}'/>
      <Setter Property='FontFamily' Value='Segoe MDL2 Assets'/>
      <Setter Property='FontSize' Value='10'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='K' Background='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='K' Property='Background' Value='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}'/>
            <Setter Property='Foreground' Value='White'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>

    <Style x:Key='Gorunmez' TargetType='RepeatButton'>
      <Setter Property='Focusable' Value='False'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='Kaydirici' TargetType='Slider'>
      <Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
        <Track x:Name='PART_Track'>
          <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Gorunmez}' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton>
          <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Gorunmez}' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton>
          <Track.Thumb><Thumb Width='14' Height='32' Cursor='SizeWE'><Thumb.Template><ControlTemplate TargetType='Thumb'>
            <Border CornerRadius='4' Background='{StaticResource Metin}' BorderBrush='#262E42' BorderThickness='2'/>
          </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
  </Grid.Resources>

  <Grid.RowDefinitions><RowDefinition Height='44'/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/></Grid.RowDefinitions>

  <DockPanel>
    <Button x:Name='Kapat' DockPanel.Dock='Right' Style='{StaticResource Baslik}' Tag='#C93C37' Content='&#xE8BB;'/>
    <Button x:Name='Kucult' DockPanel.Dock='Right' Style='{StaticResource Baslik}' Tag='#3A4560' Content='&#xE921;'/>
    <Viewbox Width='18' Height='18' Margin='14,0,10,0'>
      <Canvas Width='256' Height='256'>
        <Canvas.Clip><RectangleGeometry Rect='0,0,256,256' RadiusX='58' RadiusY='58'/></Canvas.Clip>
        <Rectangle Width='256' Height='256' Fill='#3A4560'/>
        <Rectangle Canvas.Left='48' Canvas.Top='48' Width='96' Height='32' Fill='#F0F2F7'/>
        <Rectangle Canvas.Left='48' Canvas.Top='96' Width='208' Height='64' Fill='#FFBF47'/>
        <Rectangle Canvas.Left='48' Canvas.Top='176' Width='96' Height='32' Fill='#F0F2F7'/>
      </Canvas>
    </Viewbox>
    <TextBlock Text='FPS Unlocker' VerticalAlignment='Center' FontSize='14' Foreground='{StaticResource Soluk}'/>
  </DockPanel>

  <StackPanel Grid.Row='1' Margin='0,14,0,28'>
    <CheckBox x:Name='Sinirsiz' Style='{StaticResource Anahtar}' Margin='32,0'>
      <TextBlock x:Name='SinirsizYazi' FontSize='18'/>
    </CheckBox>
    <TextBlock x:Name='Buyuk' Margin='29,14,0,0' Height='86' FontWeight='SemiBold' FontStretch='SemiCondensed' LineHeight='86' LineStackingStrategy='BlockLineHeight'><Run x:Name='Sayi' FontSize='84'/><Run x:Name='Birim' FontSize='30' Foreground='{StaticResource Soluk}'/></TextBlock>
    <TextBlock x:Name='Aciklama' Margin='32,2,32,22' Foreground='{StaticResource Soluk}'/>
    <Grid x:Name='CetvelYeri' Margin='32,0,0,0' Height='66'>
      <Slider x:Name='Kaydir' Style='{StaticResource Kaydirici}' Margin='0,0,32,0' Height='32' VerticalAlignment='Top' SmallChange='1' LargeChange='10' IsSnapToTickEnabled='True' TickFrequency='1' IsMoveToPointEnabled='True'/>
    </Grid>
    <UniformGrid x:Name='HazirYeri' Rows='1' Margin='28,14,28,0'/>
  </StackPanel>

  <Border Grid.Row='2' Background='{StaticResource Alt}'>
    <StackPanel Margin='32,26,32,18'>
      <CheckBox x:Name='Kilit' Style='{StaticResource Anahtar}'>
        <StackPanel>
          <TextBlock x:Name='KilitYazi' FontSize='18'/>
          <TextBlock x:Name='KilitAciklama' Foreground='{StaticResource Soluk}' TextWrapping='Wrap' Margin='0,5,0,0' FontSize='14' LineHeight='19'/>
        </StackPanel>
      </CheckBox>
      <DockPanel Margin='0,24,0,12' Height='38'>
        <Ellipse x:Name='Isik' Width='9' Height='9' Margin='1,5,11,0' VerticalAlignment='Top'/>
        <TextBlock x:Name='Durum' TextWrapping='Wrap' FontSize='14' LineHeight='19' AutomationProperties.LiveSetting='Polite'/>
      </DockPanel>
      <Button x:Name='Uygula' Style='{StaticResource Ana}' Height='48' FontSize='17'/>
      <DockPanel Margin='0,16,0,0' TextElement.FontSize='13' TextElement.Foreground='{StaticResource Soluk}'>
        <TextBlock DockPanel.Dock='Right'><Hyperlink x:Name='Kaynak' Foreground='{StaticResource Soluk}'><Run x:Name='KaynakYazi'/></Hyperlink></TextBlock>
        <TextBlock x:Name='SurumYazi'/>
      </DockPanel>
    </StackPanel>
  </Border>
</Grid>";

    readonly Grid kok;
    readonly CheckBox sinirsiz, kilit;
    readonly Slider kaydir;
    readonly TextBlock aciklama, durum;
    readonly Run sayi, birim;
    readonly Ellipse isik;
    readonly Button uygula;
    readonly UniformGrid hazirlar;
    readonly Cetvel cetvel;
    bool hazir, calisiyor, ustte;
    string hata;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int i);

    static int EkranHizi()
    {
        IntPtr dc = GetDC(IntPtr.Zero);
        int hz = GetDeviceCaps(dc, 116); // VREFRESH, birincil ekran
        ReleaseDC(IntPtr.Zero, dc);
        return hz < 30 ? 60 : hz;
    }

    T Bul<T>(string ad) { return (T)kok.FindName(ad); }
    Brush Renk(string ad) { return (Brush)kok.Resources[ad]; }

    public Pencere()
    {
        kok = (Grid)XamlReader.Parse(Xaml);
        Title = "FPS Unlocker";
        Content = kok;
        Background = kok.Background;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 44, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), UseAeroCaptionButtons = false });
        SourceInitialized += delegate
        {
            IntPtr h = new WindowInteropHelper(this).Handle;
            int koyu = 1, yuvarlak = 2;
            DwmSetWindowAttribute(h, 20, ref koyu, 4);      // koyu çerçeve
            DwmSetWindowAttribute(h, 33, ref yuvarlak, 4);  // Windows 11 köşeleri
        };

        sinirsiz = Bul<CheckBox>("Sinirsiz");
        kilit = Bul<CheckBox>("Kilit");
        kaydir = Bul<Slider>("Kaydir");
        sayi = Bul<Run>("Sayi");
        birim = Bul<Run>("Birim");
        aciklama = Bul<TextBlock>("Aciklama");
        durum = Bul<TextBlock>("Durum");
        isik = Bul<Ellipse>("Isik");
        uygula = Bul<Button>("Uygula");
        hazirlar = Bul<UniformGrid>("HazirYeri");

        Adlandir(sinirsiz, Bul<TextBlock>("SinirsizYazi"), Dil.S("Sınırsız FPS", "Unlimited FPS"));
        Adlandir(kilit, Bul<TextBlock>("KilitYazi"), Dil.S("Ayarı kilitle", "Lock the setting"));
        AutomationProperties.SetName(kaydir, Dil.S("FPS sınırı", "FPS limit"));
        Bul<TextBlock>("KilitAciklama").Text = Dil.S(
            "Roblox sınırı geri değiştiremez. Ses ve hassasiyet gibi oyun içi ayarlar da kaydedilmez.",
            "Roblox can't change the limit back. In-game settings like volume aren't saved either.");
        Bul<TextBlock>("SurumYazi").Text = Dil.S("Sürüm ", "Version ") + Surum;
        Bul<Run>("KaynakYazi").Text = Dil.S("Kaynak kodu", "Source code");
        Bul<Hyperlink>("Kaynak").Click += delegate { try { Process.Start(Adres); } catch (System.ComponentModel.Win32Exception) { } };

        var kapat = Bul<Button>("Kapat");
        var kucult = Bul<Button>("Kucult");
        AutomationProperties.SetName(kapat, Dil.S("Kapat", "Close"));
        AutomationProperties.SetName(kucult, Dil.S("Küçült", "Minimize"));
        WindowChrome.SetIsHitTestVisibleInChrome(kapat, true);
        WindowChrome.SetIsHitTestVisibleInChrome(kucult, true);
        kapat.Click += delegate { Close(); };
        kucult.Click += delegate { WindowState = WindowState.Minimized; };

        int hz = EkranHizi();
        cetvel = new Cetvel
        {
            Ekran = hz, Boy = Math.Max(360, hz), SagBosluk = Kenar,
            Dolu = Renk("Amber"), Bos = Renk("Yuzey"), Yazi = Renk("Soluk"),
            Cizgi = new SolidColorBrush(Color.FromRgb(0x87, 0x92, 0xAE))
        };
        Bul<Grid>("CetvelYeri").Children.Insert(0, cetvel);
        kaydir.Minimum = cetvel.En;
        kaydir.Maximum = cetvel.Boy;

        foreach (int f in new[] { 60, 120, 144, 240, hz }.Distinct().OrderBy(f => f))
        {
            int deger = f;
            var b = new Button { Content = f, Style = (Style)kok.Resources["Hazir"], Height = 38, FontSize = 16, Margin = new Thickness(4, 0, 4, 0) };
            AutomationProperties.SetName(b, f + " FPS");
            b.Click += delegate { kaydir.Value = deger; sinirsiz.IsChecked = false; };
            hazirlar.Children.Add(b);
        }

        int? bulunan = Kayitli();
        int kayitli = bulunan ?? Ayar.Sinirsiz;
        sinirsiz.IsChecked = kayitli > cetvel.Boy;
        kaydir.Value = kayitli > cetvel.Boy ? Math.Min(hz, 240) : kayitli;
        kilit.IsChecked = bulunan == null || Ayar.Kilitli;

        sinirsiz.Checked += delegate { Ciz(true); };
        sinirsiz.Unchecked += delegate { Ciz(true); };
        kilit.Click += delegate { hata = null; Yenile(); };
        kaydir.ValueChanged += delegate { if (hazir) { sinirsiz.IsChecked = false; Ciz(false); } };
        uygula.Click += Uygulandi;
        Loaded += delegate { hazir = true; ustte = Secilen > 240; Ciz(false); };

        Width = 440;
        kok.Measure(new Size(Width, double.PositiveInfinity));
        Height = Math.Ceiling(kok.DesiredSize.Height);

        var saat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        saat.Tick += delegate { Yenile(); };
        saat.Start();
    }

    static void Adlandir(CheckBox c, TextBlock t, string ad) { t.Text = ad; AutomationProperties.SetName(c, ad); }

    int Secilen { get { return sinirsiz.IsChecked == true ? Ayar.Sinirsiz : (int)kaydir.Value; } }

    static int? Kayitli()
    {
        try { return Ayar.Oku(); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    void Ciz(bool canli)
    {
        if (!hazir) return;
        hata = null;
        // Kilit yalnızca 240 üstünde gerekir (Roblox desteklemiyor); kullanıcı yine de elle değiştirebilir.
        if (ustte != Secilen > 240) { ustte = !ustte; kilit.IsChecked = ustte; }
        bool s = sinirsiz.IsChecked == true;
        sayi.Text = s ? Dil.S("Sınırsız", "Unlimited") : Secilen.ToString();
        birim.Text = s ? "" : " FPS";
        aciklama.Text = s ? Dil.S("Roblox çıkarabildiği kadar kare üretir.", "Roblox renders as many frames as it can.")
            : string.Format(Dil.S("Roblox saniyede en fazla {0} kare üretir.", "Roblox renders at most {0} frames per second."), Secilen);
        foreach (Button b in hazirlar.Children) b.Tag = (int)b.Content == Secilen ? "secili" : null;
        kaydir.Opacity = s ? 0 : 1;
        double hedef = s ? cetvel.ActualWidth + 10 : cetvel.X(kaydir.Value);
        if (canli && SystemParameters.ClientAreaAnimation)
            cetvel.BeginAnimation(Cetvel.UcProperty, new DoubleAnimation(hedef, TimeSpan.FromMilliseconds(280)) { EasingFunction = new CubicEase() });
        else { cetvel.BeginAnimation(Cetvel.UcProperty, null); cetvel.Uc = hedef; }
        Yenile();
    }

    void Goster(string yazi, string renk, string dugme, bool etkin)
    {
        if (durum.Text != yazi) durum.Text = yazi;
        isik.Fill = Renk(renk);
        uygula.Content = dugme;
        uygula.IsEnabled = etkin;
    }

    void Yenile()
    {
        if (!hazir || calisiyor) return;
        int? k = Kayitli();
        string uygulaYazi = Dil.S("Uygula", "Apply");
        if (k == null)
        {
            Goster(Dil.S("Roblox'un FPS ayarı bulunamadı. Roblox'ta \"Maximum Frame Rate\" ayarını bir kez değiştirip oyunu kapat.",
                "Roblox's FPS setting wasn't found. Change \"Maximum Frame Rate\" once in Roblox, then close it."), "Soluk", uygulaYazi, false);
            return;
        }
        bool acik = Ayar.RobloxAcik(), kilitli = Ayar.Kilitli;
        bool ayni = k.Value == Secilen && kilitli == (kilit.IsChecked == true);
        string kayit = Dil.S("Kayıtlı ayar: ", "Saved setting: ")
            + (k.Value == Ayar.Sinirsiz ? Dil.S("sınırsız", "unlimited") : k.Value + " FPS")
            + (kilitli ? Dil.S(", kilitli.", ", locked.") : ".");
        if (ayni) Goster(kayit, "Yesil", Dil.S("Uygulandı", "Applied"), false);
        else if (acik) Goster(hata ?? kayit + Dil.S(" Roblox açık; değişiklik için kapatılması gerekiyor.", " Roblox is open and has to close for the change."),
            "Amber", Dil.S("Roblox'u kapat ve uygula", "Close Roblox and apply"), true);
        else Goster(hata ?? kayit, "Amber", uygulaYazi, true);
    }

    async void Uygulandi(object o, RoutedEventArgs e)
    {
        int fps = Secilen;
        bool k = kilit.IsChecked == true;
        calisiyor = true;
        uygula.IsEnabled = false;
        uygula.Content = Dil.S("Uygulanıyor", "Applying");
        string sonuc = null;
        await Task.Run(() =>
        {
            try { Ayar.RobloxKapat(); }
            catch (Exception) { sonuc = Dil.S("Roblox kapatılamadı. Kendin kapatıp tekrar dene.", "Roblox couldn't be closed. Close it yourself and try again."); return; }
            try { Ayar.Yaz(fps, k); }
            catch (Exception h) { sonuc = Dil.S("Ayar kaydedilemedi: ", "The setting couldn't be saved: ") + h.Message; }
        });
        hata = sonuc;
        calisiyor = false;
        Yenile();
    }
}

static class Program
{
    // Test: FpsUnlocker.exe <ayar dosyası> <süreç adı> <tr|en>  (ikinci ekranda, odak almadan açılır)
    [STAThread]
    static void Main(string[] a)
    {
        bool test = a.Length == 3;
        if (test) { Ayar.Dosya = a[0]; Ayar.Surec = a[1]; Dil.Tr = a[2] == "tr"; }
        var p = new Pencere();
        if (test)
        {
            p.ShowActivated = false;
            p.WindowStartupLocation = WindowStartupLocation.Manual;
            p.Left = SystemParameters.PrimaryScreenWidth + 100;
            p.Top = 40;
        }
        new Application().Run(p);
    }
}
