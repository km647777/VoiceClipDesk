using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace VoiceClipDesk
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            NativeMethods.DisableWindowsGhosting();
            string audioFolder = "";
            string txtPath = "";
            if (args != null && args.Length > 0 && Directory.Exists(args[0]))
            {
                audioFolder = args[0];
                if (args.Length > 1 && File.Exists(args[1]))
                    txtPath = args[1];
            }

            Application app = new Application();
            ErrorReportService.Install(app);
            ErrorReportService.StartUiFreezeWatchdog(app.Dispatcher);
            app.ShutdownMode = ShutdownMode.OnLastWindowClose;
            AppSettings settings = AppSettingsStore.Load();
            app.Resources.MergedDictionaries.Add(Theme.Create(settings.ThemeName));
            WaveformView.ZoomSensitivity = settings.WaveformZoomSensitivity;
            WavFile.UseCustomExportFileName = settings.ExportFileNameMode == "custom";
            WavFile.CustomExportFileNamePattern = settings.ExportFileNamePattern;
            WavFile.UseCustomExportRootDirectory = settings.ExportFilePathMode == "custom";
            WavFile.CustomExportRootDirectory = settings.ExportFilePathRoot;
            app.Run(new MainWindow(audioFolder, txtPath));
        }
    }

    public static class NativeMethods
    {
        [DllImport("user32.dll")]
        private static extern void DisableProcessWindowsGhosting();

        public static void DisableWindowsGhosting()
        {
            try
            {
                DisableProcessWindowsGhosting();
            }
            catch
            {
            }
        }
    }

    public static class Theme
    {
        public static Color Background = Color.FromRgb(9, 14, 24);
        public static Color Surface = Color.FromRgb(17, 26, 43);
        public static Color Surface2 = Color.FromRgb(23, 34, 55);
        public static Color Surface3 = Color.FromRgb(31, 45, 69);
        public static Color Text = Color.FromRgb(238, 244, 251);
        public static Color Muted = Color.FromRgb(169, 183, 201);
        public static Color Line = Color.FromRgb(38, 52, 73);
        public static Color Accent = Color.FromRgb(93, 219, 189);
        public static Color Accent2 = Color.FromRgb(139, 167, 255);

        public static ResourceDictionary Create()
        {
            return Create("midnight");
        }

        public static ResourceDictionary Create(string themeName)
        {
            ResourceDictionary d = new ResourceDictionary();
            ApplyPalette(themeName);
            d["Bg"] = new SolidColorBrush(Background);
            d["Surface"] = new SolidColorBrush(Surface);
            d["Surface2"] = new SolidColorBrush(Surface2);
            d["Surface3"] = new SolidColorBrush(Surface3);
            d["Text"] = new SolidColorBrush(Text);
            d["Muted"] = new SolidColorBrush(Muted);
            d["Line"] = new SolidColorBrush(Line);
            d["Accent"] = new SolidColorBrush(Accent);
            d["Accent2"] = new SolidColorBrush(Accent2);
            d["AccentSurface"] = new SolidColorBrush(Mix(Surface, Accent, IsLightTheme() ? 0.22 : 0.42));

            Style button = new Style(typeof(Button));
            button.Setters.Add(new Setter(Control.ForegroundProperty, d["Text"]));
            button.Setters.Add(new Setter(Control.BackgroundProperty, d["Surface3"]));
            button.Setters.Add(new Setter(Control.BorderBrushProperty, d["Line"]));
            button.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            button.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(14, 8, 14, 8)));
            button.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
            button.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            button.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));
            button.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
            button.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            button.Setters.Add(new Setter(Control.TemplateProperty, CreateButtonTemplate()));
            d.Add(typeof(Button), button);

            Style textBox = new Style(typeof(TextBox));
            textBox.Setters.Add(new Setter(Control.ForegroundProperty, d["Text"]));
            textBox.Setters.Add(new Setter(Control.BackgroundProperty, d["Surface2"]));
            textBox.Setters.Add(new Setter(Control.BorderBrushProperty, d["Line"]));
            textBox.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            textBox.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 8, 12, 8)));
            textBox.Setters.Add(new Setter(Control.FontSizeProperty, 14.0));
            textBox.Setters.Add(new Setter(Control.TemplateProperty, CreateTextBoxTemplate()));
            d.Add(typeof(TextBox), textBox);

            Style header = new Style(typeof(DataGridColumnHeader));
            header.Setters.Add(new Setter(Control.BackgroundProperty, d["Surface"]));
            header.Setters.Add(new Setter(Control.ForegroundProperty, d["Muted"]));
            header.Setters.Add(new Setter(Control.BorderBrushProperty, d["Line"]));
            header.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
            header.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 0, 12, 0)));
            header.Setters.Add(new Setter(Control.FontSizeProperty, 12.0));
            header.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            d.Add(typeof(DataGridColumnHeader), header);

            Style row = new Style(typeof(DataGridRow));
            row.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Surface)));
            row.Setters.Add(new Setter(Control.ForegroundProperty, d["Text"]));
            row.Setters.Add(new Setter(Control.BorderBrushProperty, d["Line"]));
            row.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
            row.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
            row.Triggers.Add(new Trigger { Property = DataGridRow.IsMouseOverProperty, Value = true, Setters = { new Setter(Control.BackgroundProperty, d["Surface3"]) } });
            row.Triggers.Add(new Trigger { Property = DataGridRow.IsSelectedProperty, Value = true, Setters = { new Setter(Control.BackgroundProperty, d["AccentSurface"]), new Setter(Control.ForegroundProperty, d["Text"]) } });
            d.Add(typeof(DataGridRow), row);

            Style cell = new Style(typeof(DataGridCell));
            cell.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
            cell.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 8, 12, 8)));
            cell.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            cell.Setters.Add(new Setter(Control.ForegroundProperty, d["Text"]));
            cell.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));
            d.Add(typeof(DataGridCell), cell);

            return d;
        }

        private static void ApplyPalette(string themeName)
        {
            string name = (themeName ?? "").Trim().ToLowerInvariant();
            if (name == "dark")
                SetPalette(7, 10, 16, 15, 21, 32, 24, 31, 44, 34, 43, 58, 238, 244, 251, 166, 178, 194, 45, 57, 72, 104, 169, 255, 191, 139, 255);
            else if (name == "white")
                SetPalette(244, 247, 251, 255, 255, 255, 235, 241, 248, 222, 231, 241, 24, 34, 49, 89, 104, 124, 202, 213, 228, 47, 128, 237, 14, 165, 164);
            else if (name == "beige")
                SetPalette(247, 242, 232, 255, 251, 242, 239, 231, 215, 229, 217, 195, 43, 38, 32, 105, 91, 75, 214, 198, 173, 194, 113, 63, 58, 156, 132);
            else if (name == "pink")
                SetPalette(255, 246, 250, 255, 255, 255, 255, 235, 245, 255, 214, 232, 45, 24, 36, 127, 89, 111, 232, 190, 211, 255, 105, 174, 146, 116, 240);
            else if (name == "ocean")
                SetPalette(7, 20, 31, 13, 34, 50, 18, 45, 65, 26, 58, 80, 237, 247, 250, 160, 190, 204, 36, 68, 89, 74, 207, 221, 119, 166, 255);
            else if (name == "forest")
                SetPalette(9, 20, 16, 16, 34, 26, 23, 48, 37, 32, 65, 50, 236, 246, 238, 164, 189, 171, 38, 69, 54, 111, 220, 151, 250, 204, 104);
            else if (name == "lavender" || name == "graphite")
                SetPalette(24, 20, 38, 34, 28, 54, 48, 39, 76, 67, 54, 102, 246, 241, 255, 194, 181, 218, 77, 64, 111, 167, 139, 250, 248, 151, 197);
            else
                SetPalette(9, 14, 24, 17, 26, 43, 23, 34, 55, 31, 45, 69, 238, 244, 251, 169, 183, 201, 38, 52, 73, 93, 219, 189, 139, 167, 255);
        }

        private static bool IsLightTheme()
        {
            return (Background.R * 0.299 + Background.G * 0.587 + Background.B * 0.114) > 170;
        }

        private static Color Mix(Color baseColor, Color overlay, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromRgb(
                (byte)Math.Round(baseColor.R + (overlay.R - baseColor.R) * amount),
                (byte)Math.Round(baseColor.G + (overlay.G - baseColor.G) * amount),
                (byte)Math.Round(baseColor.B + (overlay.B - baseColor.B) * amount));
        }

        private static void SetPalette(
            byte bgR, byte bgG, byte bgB,
            byte surfaceR, byte surfaceG, byte surfaceB,
            byte surface2R, byte surface2G, byte surface2B,
            byte surface3R, byte surface3G, byte surface3B,
            byte textR, byte textG, byte textB,
            byte mutedR, byte mutedG, byte mutedB,
            byte lineR, byte lineG, byte lineB,
            byte accentR, byte accentG, byte accentB,
            byte accent2R, byte accent2G, byte accent2B)
        {
            Background = Color.FromRgb(bgR, bgG, bgB);
            Surface = Color.FromRgb(surfaceR, surfaceG, surfaceB);
            Surface2 = Color.FromRgb(surface2R, surface2G, surface2B);
            Surface3 = Color.FromRgb(surface3R, surface3G, surface3B);
            Text = Color.FromRgb(textR, textG, textB);
            Muted = Color.FromRgb(mutedR, mutedG, mutedB);
            Line = Color.FromRgb(lineR, lineG, lineB);
            Accent = Color.FromRgb(accentR, accentG, accentB);
            Accent2 = Color.FromRgb(accent2R, accent2G, accent2B);
        }

        private static ControlTemplate CreateButtonTemplate()
        {
            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.SnapsToDevicePixelsProperty, true);
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetBinding(ContentPresenter.MarginProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            border.AppendChild(presenter);
            template.VisualTree = border;

            Trigger disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "border"));
            template.Triggers.Add(disabled);
            return template;
        }

        private static ControlTemplate CreateTextBoxTemplate()
        {
            ControlTemplate template = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.SnapsToDevicePixelsProperty, true);
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });

            FrameworkElementFactory host = new FrameworkElementFactory(typeof(ScrollViewer));
            host.Name = "PART_ContentHost";
            host.SetBinding(FrameworkElement.MarginProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            host.SetBinding(FrameworkElement.VerticalAlignmentProperty, new Binding("VerticalContentAlignment") { RelativeSource = RelativeSource.TemplatedParent });
            host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
            host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
            border.AppendChild(host);
            template.VisualTree = border;
            return template;
        }
    }

    public static class ErrorReportService
    {
        private const double FreezeReportThresholdSeconds = 8.0;
        private static readonly object ReportLock = new object();
        private static readonly object OperationLock = new object();
        private static readonly List<UiOperation> ActiveOperations = new List<UiOperation>();
        private static int _installed;
        private static int _watchdogStarted;
        private static int _freezeReported;
        private static long _lastUiHeartbeatTicks;
        private static long _nextOperationId;
        private static Dispatcher _dispatcher;

        public static void Install(Application app)
        {
            if (Interlocked.Exchange(ref _installed, 1) == 1)
                return;

            AppDomain.CurrentDomain.UnhandledException += delegate (object sender, UnhandledExceptionEventArgs e)
            {
                WriteReport("치명적 오류", e.ExceptionObject as Exception, "UnhandledException. IsTerminating=" + e.IsTerminating.ToString(CultureInfo.InvariantCulture));
            };
            TaskScheduler.UnobservedTaskException += delegate (object sender, UnobservedTaskExceptionEventArgs e)
            {
                WriteReport("백그라운드 작업 오류", e.Exception, "TaskScheduler.UnobservedTaskException");
            };
            if (app != null)
            {
                app.DispatcherUnhandledException += delegate (object sender, DispatcherUnhandledExceptionEventArgs e)
                {
                    WriteReport("화면 처리 오류", e.Exception, "DispatcherUnhandledException");
                };
            }
        }

        public static void StartUiFreezeWatchdog(Dispatcher dispatcher)
        {
            if (dispatcher == null)
                return;
            if (Interlocked.Exchange(ref _watchdogStarted, 1) == 1)
                return;

            _dispatcher = dispatcher;
            TouchUiHeartbeat();
            Thread thread = new Thread(WatchUiHeartbeat);
            thread.IsBackground = true;
            thread.Name = "VoiceClipDesk UI Watchdog";
            thread.Start();
        }

        public static string WriteReport(string title, Exception exception, string detail)
        {
            lock (ReportLock)
            {
                string dir = GetReportsDirectory();
                Directory.CreateDirectory(dir);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
                string timestamped = Path.Combine(dir, "에러 리포트_" + stamp + ".txt");
                string latest = Path.Combine(dir, "에러 리포트.txt");
                string text = BuildReportText(title, exception, detail);
                File.WriteAllText(timestamped, text, Encoding.UTF8);
                File.WriteAllText(latest, text, Encoding.UTF8);
                return timestamped;
            }
        }

        public static string GetReportsDirectory()
        {
            string overrideDir = Environment.GetEnvironmentVariable("VOICECLIPDESK_ERROR_REPORT_DIR");
            if (!String.IsNullOrWhiteSpace(overrideDir))
                return overrideDir;
            return Path.Combine(WavFile.GetProgramVoiceClipDeskFolder(), "ErrorReports");
        }

        public static string BuildReportText(string title, Exception exception, string detail)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("VoiceClipDesk 에러 리포트");
            builder.AppendLine("작성 시각: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
            builder.AppendLine("종류: " + (String.IsNullOrWhiteSpace(title) ? "알 수 없는 오류" : title));
            builder.AppendLine();
            builder.AppendLine("[진단 정보]");
            builder.AppendLine("프로그램 경로: " + SafeCurrentProcessPath());
            builder.AppendLine("작업 폴더: " + AppDomain.CurrentDomain.BaseDirectory);
            builder.AppendLine("운영체제: " + Environment.OSVersion);
            builder.AppendLine("64비트 프로세스: " + Environment.Is64BitProcess.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("마지막 UI 응답: " + FormatLastHeartbeat());
            string activeOperation = FormatActiveOperations();
            if (!String.IsNullOrWhiteSpace(activeOperation))
                builder.AppendLine("현재 UI 작업: " + activeOperation);
            if (!String.IsNullOrWhiteSpace(detail))
                builder.AppendLine("세부 내용: " + detail);
            builder.AppendLine();
            builder.AppendLine("[예외]");
            builder.AppendLine(exception == null ? "예외 정보 없음" : exception.ToString());
            return builder.ToString();
        }

        public static IDisposable BeginUiOperation(string name, string detail)
        {
            return BeginOperation(name, detail, false);
        }

        public static IDisposable BeginExpectedUiBlock(string name, string detail)
        {
            return BeginOperation(name, detail, true);
        }

        private static IDisposable BeginOperation(string name, string detail, bool suppressFreezeReport)
        {
            UiOperation operation = new UiOperation();
            operation.Id = Interlocked.Increment(ref _nextOperationId);
            operation.Name = String.IsNullOrWhiteSpace(name) ? "작업" : name;
            operation.Detail = detail ?? "";
            operation.StartedUtc = DateTime.UtcNow;
            operation.SuppressFreezeReport = suppressFreezeReport;

            lock (OperationLock)
                ActiveOperations.Add(operation);

            return new OperationScope(operation.Id);
        }

        private static void EndOperation(long id)
        {
            UiOperation removed = null;
            lock (OperationLock)
            {
                for (int i = ActiveOperations.Count - 1; i >= 0; i--)
                {
                    if (ActiveOperations[i].Id == id)
                    {
                        removed = ActiveOperations[i];
                        ActiveOperations.RemoveAt(i);
                        break;
                    }
                }
            }
            if (removed != null && removed.SuppressFreezeReport)
                TouchUiHeartbeat();
        }

        private static bool ShouldSuppressFreezeReport()
        {
            lock (OperationLock)
                return ActiveOperations.Any(operation => operation.SuppressFreezeReport);
        }

        private static string FormatActiveOperations()
        {
            List<UiOperation> snapshot;
            lock (OperationLock)
                snapshot = ActiveOperations.ToList();

            if (snapshot.Count == 0)
                return "";

            DateTime now = DateTime.UtcNow;
            return String.Join(" / ", snapshot.Select(delegate (UiOperation operation)
            {
                double seconds = Math.Max(0, (now - operation.StartedUtc).TotalSeconds);
                string text = operation.Name + " (" + seconds.ToString("0.0", CultureInfo.InvariantCulture) + "초";
                if (!String.IsNullOrWhiteSpace(operation.Detail))
                    text += ", " + operation.Detail;
                if (operation.SuppressFreezeReport)
                    text += ", 예상된 대기";
                return text + ")";
            }).ToArray());
        }

        private static void WatchUiHeartbeat()
        {
            while (true)
            {
                Thread.Sleep(2000);
                Dispatcher dispatcher = _dispatcher;
                if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                    return;

                try
                {
                    dispatcher.BeginInvoke(new Action(TouchUiHeartbeat), DispatcherPriority.Send);
                }
                catch
                {
                    return;
                }

                double lagSeconds = SecondsSinceLastHeartbeat();
                if (lagSeconds >= FreezeReportThresholdSeconds &&
                    Interlocked.CompareExchange(ref _freezeReported, 1, 0) == 0)
                {
                    if (ShouldSuppressFreezeReport())
                    {
                        Interlocked.Exchange(ref _freezeReported, 0);
                    }
                    else
                    {
                        WriteReport(
                            "UI 응답 없음 감지",
                            null,
                            "UI thread heartbeat did not return in time. DelaySeconds=" + lagSeconds.ToString("0.0", CultureInfo.InvariantCulture));
                    }
                }
            }
        }

        private static void TouchUiHeartbeat()
        {
            Interlocked.Exchange(ref _lastUiHeartbeatTicks, DateTime.UtcNow.Ticks);
            Interlocked.Exchange(ref _freezeReported, 0);
        }

        private static double SecondsSinceLastHeartbeat()
        {
            long ticks = Interlocked.Read(ref _lastUiHeartbeatTicks);
            if (ticks <= 0)
                return 0;
            return Math.Max(0, (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds);
        }

        private static string FormatLastHeartbeat()
        {
            long ticks = Interlocked.Read(ref _lastUiHeartbeatTicks);
            if (ticks <= 0)
                return "기록 없음";
            DateTime local = new DateTime(ticks, DateTimeKind.Utc).ToLocalTime();
            return local.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        }

        private class UiOperation
        {
            public long Id;
            public string Name;
            public string Detail;
            public DateTime StartedUtc;
            public bool SuppressFreezeReport;
        }

        private class OperationScope : IDisposable
        {
            private long _id;

            public OperationScope(long id)
            {
                _id = id;
            }

            public void Dispose()
            {
                long id = Interlocked.Exchange(ref _id, 0);
                if (id != 0)
                    EndOperation(id);
            }
        }

        private static string SafeCurrentProcessPath()
        {
            try
            {
                using (Process process = Process.GetCurrentProcess())
                {
                    return process.MainModule == null ? "" : process.MainModule.FileName;
                }
            }
            catch
            {
                return "";
            }
        }
    }

    public static class AppDialog
    {
        public static void ShowNotice(Window owner, string title, string message)
        {
            MainWindow main = owner as MainWindow;
            if (main != null)
            {
                main.ShowAppNotice(title, message);
                return;
            }

            Window dialog = CreateDialogWindow(owner, title, 420);
            dialog.Content = BuildContent(title, message, null, delegate { dialog.Close(); }, "확인", null);
            dialog.ShowDialog();
        }

        public static bool Confirm(Window owner, string title, string message, string yesText, string noText)
        {
            MainWindow main = owner as MainWindow;
            if (main != null)
                return main.ShowAppConfirm(title, message, yesText, noText);

            bool accepted = false;
            Window dialog = CreateDialogWindow(owner, title, 420);
            dialog.Content = BuildContent(
                title,
                message,
                delegate
                {
                    accepted = true;
                    dialog.Close();
                },
                delegate { dialog.Close(); },
                String.IsNullOrWhiteSpace(yesText) ? "예" : yesText,
                String.IsNullOrWhiteSpace(noText) ? "아니요" : noText);
            dialog.ShowDialog();
            return accepted;
        }

        private static Window CreateDialogWindow(Window owner, string title, double minWidth)
        {
            Window dialog = new Window();
            dialog.Title = title ?? "";
            if (owner != null && owner.IsVisible)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dialog.ResizeMode = ResizeMode.NoResize;
            dialog.SizeToContent = SizeToContent.WidthAndHeight;
            dialog.WindowStyle = WindowStyle.None;
            dialog.ShowInTaskbar = false;
            dialog.MinWidth = minWidth;
            dialog.Background = Brush("Bg");
            dialog.Foreground = Brush("Text");
            dialog.FontFamily = new FontFamily("Malgun Gothic");
            dialog.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                    dialog.Close();
            };
            return dialog;
        }

        public static FrameworkElement BuildContent(string title, string message, Action yes, Action close, string primaryText, string secondaryText)
        {
            Border shell = new Border();
            shell.Background = Brush("Surface");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(1);
            shell.CornerRadius = new CornerRadius(10);
            shell.Padding = new Thickness(18);
            shell.MinWidth = 420;
            shell.MaxWidth = 640;

            StackPanel panel = new StackPanel();
            TextBlock heading = Text(title ?? "", 17, FontWeights.Bold, "Text");
            panel.Children.Add(heading);

            TextBlock body = Text(message ?? "", 12.5, FontWeights.Normal, "Muted");
            body.Margin = new Thickness(0, 8, 0, 18);
            body.TextWrapping = TextWrapping.Wrap;
            body.TextTrimming = TextTrimming.None;
            panel.Children.Add(body);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;

            if (!String.IsNullOrWhiteSpace(secondaryText))
            {
                Button secondary = DialogButton(secondaryText, false);
                secondary.Margin = new Thickness(0, 0, 8, 0);
                secondary.Click += delegate
                {
                    if (close != null)
                        close();
                };
                DockPanel.SetDock(secondary, Dock.Right);
                buttons.Children.Add(secondary);
            }

            Button primary = DialogButton(primaryText, true);
            primary.Click += delegate
            {
                if (yes != null)
                    yes();
                else if (close != null)
                    close();
            };
            DockPanel.SetDock(primary, Dock.Right);
            buttons.Children.Add(primary);

            panel.Children.Add(buttons);
            shell.Child = panel;
            return shell;
        }

        private static Button DialogButton(string text, bool accent)
        {
            Button button = new Button();
            button.Content = text;
            button.MinWidth = 92;
            button.MinHeight = 40;
            button.Padding = new Thickness(14, 8, 14, 8);
            button.FontSize = 13;
            button.FontWeight = FontWeights.SemiBold;
            button.Background = accent ? Brush("Accent") : Brush("Surface3");
            button.BorderBrush = accent ? Brush("Accent") : Brush("Line");
            button.Foreground = accent ? new SolidColorBrush(Color.FromRgb(8, 16, 14)) : Brush("Text");
            button.Cursor = Cursors.Hand;
            button.Template = ButtonTemplate();
            return button;
        }

        private static ControlTemplate ButtonTemplate()
        {
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetBinding(ContentPresenter.MarginProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            border.AppendChild(presenter);

            ControlTemplate template = new ControlTemplate(typeof(Button));
            template.VisualTree = border;
            return template;
        }

        private static TextBlock Text(string value, double size, FontWeight weight, string brushKey)
        {
            TextBlock text = new TextBlock();
            text.Text = value;
            text.FontSize = size;
            text.FontWeight = weight;
            text.Foreground = Brush(brushKey);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            return text;
        }

        private static Brush Brush(string key)
        {
            if (Application.Current != null && Application.Current.Resources.Contains(key))
                return (Brush)Application.Current.Resources[key];
            if (key == "Text")
                return new SolidColorBrush(Theme.Text);
            if (key == "Muted")
                return new SolidColorBrush(Theme.Muted);
            if (key == "Line")
                return new SolidColorBrush(Theme.Line);
            if (key == "Accent")
                return new SolidColorBrush(Theme.Accent);
            if (key == "Surface3")
                return new SolidColorBrush(Theme.Surface3);
            if (key == "Surface2")
                return new SolidColorBrush(Theme.Surface2);
            if (key == "Bg")
                return new SolidColorBrush(Theme.Background);
            return new SolidColorBrush(Theme.Surface);
        }
    }

    public class VoiceEntry : INotifyPropertyChanged
    {
        private bool _isMarked;

        public event PropertyChangedEventHandler PropertyChanged;

        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string SourceFilePath { get; set; }
        public string RelativePath { get; set; }
        public string Text { get; set; }
        public string OriginalText { get; set; }
        public string Group { get; set; }
        public string Episode { get; set; }
        public double DurationSeconds { get; set; }
        public bool IsMarked
        {
            get { return _isMarked; }
            set
            {
                if (_isMarked == value)
                    return;
                _isMarked = value;
                OnPropertyChanged("IsMarked");
            }
        }
        public bool HasText { get { return !String.IsNullOrWhiteSpace(Text); } }

        public string DisplayText
        {
            get { return HasText ? Text : "[대사 없음]"; }
        }

        public string DurationLabel
        {
            get { return DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture) + "s"; }
        }

        public string PlayGlyph
        {
            get { return "▶"; }
        }

        public string ActionGlyph
        {
            get { return "⋮"; }
        }

        public string MetaLabel
        {
            get
            {
                if (!String.IsNullOrEmpty(Episode))
                    return Group + " / " + Episode;
                return Group;
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class StartWindow : Window
    {
        private string _audioFolder;
        private string _txtPath;
        private TextBlock _audioFolderText;
        private TextBlock _txtPathText;
        private Button _enterButton;

        public StartWindow(string defaultFolder)
        {
            _audioFolder = "";
            _txtPath = "";

            Title = "VoiceClipDesk";
            AppIcon.Apply(this);
            Width = 860;
            Height = 560;
            MinWidth = 760;
            MinHeight = 500;
            Background = Brush("Bg");
            Foreground = Brush("Text");
            FontFamily = new FontFamily("Malgun Gothic");
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Content = BuildLayout();
            RefreshState();
        }

        private UIElement BuildLayout()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(22);
            root.Background = Brush("Bg");
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            DockPanel header = new DockPanel();
            header.LastChildFill = true;
            header.Margin = new Thickness(4, 2, 4, 18);

            StackPanel titleStack = new StackPanel();
            TextBlock title = Text("VoiceClipDesk", 27, FontWeights.Bold, "Text");
            TextBlock sub = Text("찾고, 자르고, 끌어놓기", 13, FontWeights.Normal, "Muted");
            sub.Margin = new Thickness(1, 5, 0, 0);
            titleStack.Children.Add(title);
            titleStack.Children.Add(sub);
            header.Children.Add(titleStack);
            root.Children.Add(header);

            Border panel = new Border();
            panel.Background = Brush("Surface");
            panel.BorderBrush = Brush("Line");
            panel.BorderThickness = new Thickness(1);
            panel.CornerRadius = new CornerRadius(10);
            panel.Padding = new Thickness(24);
            panel.Margin = new Thickness(0, 8, 0, 18);
            Grid.SetRow(panel, 1);

            StackPanel stack = new StackPanel();
            stack.Children.Add(Text("라이브러리 준비", 18, FontWeights.Bold, "Text"));
            TextBlock setupCopy = Text("작업할 오디오 폴더를 연결합니다. 대사 TXT는 선택 사항입니다.", 13, FontWeights.Normal, "Muted");
            setupCopy.Margin = new Thickness(0, 6, 0, 18);
            stack.Children.Add(setupCopy);
            stack.Children.Add(BuildPickerRow("오디오 폴더", "폴더 선택", PickAudioFolder, out _audioFolderText));
            stack.Children.Add(Spacer(14));
            stack.Children.Add(BuildPickerRow("대사 TXT", "TXT 선택", PickTextFile, out _txtPathText));
            stack.Children.Add(Spacer(18));
            TextBlock note = Text("TXT를 선택하면 '파일명 : 대사' 항목을 매칭하고, 없으면 나중에 대사를 추가할 수 있습니다.", 12, FontWeights.Normal, "Muted");
            note.TextWrapping = TextWrapping.Wrap;
            stack.Children.Add(note);
            panel.Child = stack;
            root.Children.Add(panel);

            _enterButton = Button("라이브러리 열기");
            _enterButton.Height = 50;
            _enterButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            _enterButton.Background = Brush("Accent");
            _enterButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _enterButton.Click += delegate { EnterLibrary(); };
            Grid.SetRow(_enterButton, 2);
            root.Children.Add(_enterButton);

            return root;
        }

        private UIElement BuildPickerRow(string label, string buttonText, RoutedEventHandler handler, out TextBlock pathText)
        {
            Grid row = new Grid();
            row.Margin = new Thickness(0);
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(124) });

            TextBlock rowLabel = Text(label, 13, FontWeights.SemiBold, "Text");
            rowLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(rowLabel);

            Border pathBox = new Border();
            pathBox.Background = Brush("Surface2");
            pathBox.BorderBrush = Brush("Line");
            pathBox.BorderThickness = new Thickness(1);
            pathBox.CornerRadius = new CornerRadius(8);
            pathBox.Padding = new Thickness(12, 10, 12, 10);
            pathBox.Margin = new Thickness(0, 0, 10, 0);
            pathText = Text("", 13, FontWeights.Normal, "Muted");
            pathText.TextTrimming = TextTrimming.CharacterEllipsis;
            pathBox.Child = pathText;
            Grid.SetColumn(pathBox, 1);
            row.Children.Add(pathBox);

            Button button = Button(buttonText);
            button.MinWidth = 112;
            button.Click += handler;
            Grid.SetColumn(button, 2);
            row.Children.Add(button);
            return row;
        }

        private void PickAudioFolder(object sender, RoutedEventArgs e)
        {
            string selected = ExplorerFolderPicker.Show(this, Directory.Exists(_audioFolder) ? _audioFolder : "");
            if (!String.IsNullOrEmpty(selected))
            {
                _audioFolder = selected;
                RefreshState();
            }
        }

        private void PickTextFile(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "TXT 파일|*.txt|모든 파일|*.*";
            dialog.InitialDirectory = Directory.Exists(_audioFolder) ? _audioFolder : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("TXT 파일 선택", "OpenFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted == true)
            {
                _txtPath = dialog.FileName;
                RefreshState();
            }
        }

        private void EnterLibrary()
        {
            if (!Directory.Exists(_audioFolder))
            {
                AppDialog.ShowNotice(this, "확인", "오디오 파일 폴더를 선택해주세요.");
                return;
            }
            if (!AudioFile.HasSupportedAudioFiles(_audioFolder))
            {
                AppDialog.ShowNotice(this, "확인", "선택한 폴더에 지원되는 오디오 파일이 없습니다.");
                return;
            }

            MainWindow window = new MainWindow(_audioFolder, _txtPath);
            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }

        private void RefreshState()
        {
            if (_audioFolderText != null)
                _audioFolderText.Text = String.IsNullOrEmpty(_audioFolder) ? "선택되지 않음" : _audioFolder;
            if (_txtPathText != null)
                _txtPathText.Text = String.IsNullOrEmpty(_txtPath) ? "선택되지 않음" : _txtPath;
            if (_enterButton != null)
                _enterButton.IsEnabled = Directory.Exists(_audioFolder);
        }

        private static string FindDefaultTextFile(string folder)
        {
            if (!Directory.Exists(folder))
                return "";

            return Directory.GetFiles(folder, "*.txt").OrderByDescending(delegate (string p)
            {
                return Path.GetFileName(p).IndexOf("대사", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
            }).FirstOrDefault() ?? "";
        }

        private TextBlock Text(string value, double size, FontWeight weight, string brushKey)
        {
            TextBlock t = new TextBlock();
            t.Text = value;
            t.FontSize = size;
            t.FontWeight = weight;
            t.Foreground = Brush(brushKey);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }

        private Button Button(string text)
        {
            Button b = new Button();
            b.Content = text;
            b.MinHeight = 38;
            b.Padding = new Thickness(14, 8, 14, 8);
            return b;
        }

        private FrameworkElement Spacer(double height)
        {
            Border b = new Border();
            b.Height = height;
            return b;
        }

        private Brush Brush(string key)
        {
            return (Brush)Application.Current.Resources[key];
        }
    }

    public static class ExplorerFolderPicker
    {
        public static bool UsesNativeFolderPicker
        {
            get { return true; }
        }

        public static string Show(Window owner, string initialDirectory)
        {
            return Show(owner, initialDirectory, "오디오 폴더 선택", "폴더 선택");
        }

        public static string Show(Window owner, string initialDirectory, string title, string okButtonLabel)
        {
            IFileDialog dialog = (IFileDialog)new FileOpenDialog();
            uint options;
            dialog.GetOptions(out options);
            dialog.SetOptions(options | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST | FOS_NOCHANGEDIR);
            dialog.SetTitle(String.IsNullOrWhiteSpace(title) ? "폴더 선택" : title);
            dialog.SetOkButtonLabel(String.IsNullOrWhiteSpace(okButtonLabel) ? "폴더 선택" : okButtonLabel);

            if (Directory.Exists(initialDirectory))
            {
                IShellItem folderItem;
                Guid shellItemId = typeof(IShellItem).GUID;
                SHCreateItemFromParsingName(initialDirectory, IntPtr.Zero, ref shellItemId, out folderItem);
                dialog.SetFolder(folderItem);
            }

            IntPtr ownerHandle = owner == null ? IntPtr.Zero : new System.Windows.Interop.WindowInteropHelper(owner).Handle;
            int hr;
            using (ErrorReportService.BeginExpectedUiBlock(String.IsNullOrWhiteSpace(title) ? "폴더 선택" : title, "IFileDialog"))
                hr = dialog.Show(ownerHandle);
            if (hr == HRESULT_CANCELLED)
                return "";
            if (hr != 0)
                Marshal.ThrowExceptionForHR(hr);

            IShellItem result;
            dialog.GetResult(out result);
            IntPtr pathPointer;
            result.GetDisplayName(SIGDN_FILESYSPATH, out pathPointer);
            try
            {
                string selected = Marshal.PtrToStringUni(pathPointer);
                return Directory.Exists(selected) ? selected : "";
            }
            finally
            {
                if (pathPointer != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(pathPointer);
            }
        }

        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint FOS_PATHMUSTEXIST = 0x00000800;
        private const uint FOS_NOCHANGEDIR = 0x00000008;
        private const uint SIGDN_FILESYSPATH = 0x80058000;
        private const int HRESULT_CANCELLED = unchecked((int)0x800704C7);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            ref Guid riid,
            out IShellItem ppv);

        [ComImport]
        [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        private class FileOpenDialog
        {
        }

        [ComImport]
        [Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialog
        {
            [PreserveSig]
            int Show(IntPtr parent);
            void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, uint fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
        }

        [ComImport]
        [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }
    }

    public static class AppIcon
    {
        private static ImageSource _cachedIcon;

        public static void Apply(Window window)
        {
            if (window == null)
                return;

            ImageSource icon = Load();
            if (icon != null)
                window.Icon = icon;
        }

        private static ImageSource Load()
        {
            if (_cachedIcon != null)
                return _cachedIcon;

            string[] candidates = new[]
            {
                Path.Combine(WavFile.GetProgramVoiceClipDeskFolder(), "AppIcon.ico"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppIcon.ico")
            };

            foreach (string path in candidates)
            {
                if (!File.Exists(path))
                    continue;

                try
                {
                    _cachedIcon = System.Windows.Media.Imaging.BitmapFrame.Create(
                        new Uri(path, UriKind.Absolute),
                        System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                        System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                    return _cachedIcon;
                }
                catch
                {
                }
            }

            return null;
        }
    }

    public class LibrarySession
    {
        public const string LibraryMode = "library";
        public const string ClipManagerMode = "clips";

        public string AudioFolder;
        public string TxtPath;
        public bool IsLoaded;
        public string Mode = LibraryMode;
        public string ActiveGroup = "전체";
        public string SearchText = "";
        public string SortMode = "file";
        public bool SortDescending;
        public string DisplayColumnMode = "dialogue";
        public string CurrentRelativePath = "";

        public bool IsClipManager
        {
            get { return Mode == ClipManagerMode; }
        }

        public string Title
        {
            get
            {
                if (IsClipManager)
                    return "클립 관리";
                if (!String.IsNullOrEmpty(AudioFolder))
                    return Path.GetFileName(AudioFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (!String.IsNullOrEmpty(TxtPath))
                    return Path.GetFileNameWithoutExtension(TxtPath);
                return "새 탭";
            }
        }
    }

    public class DialogueChange
    {
        public VoiceEntry Entry { get; set; }
        public string OriginalText { get; set; }
        public string NewText { get; set; }

        public string FileName
        {
            get { return Entry == null ? "" : Entry.FileName; }
        }

        public string OriginalTextDisplay
        {
            get { return String.IsNullOrEmpty(OriginalText) ? "[대사 없음]" : OriginalText; }
        }

        public string NewTextDisplay
        {
            get { return String.IsNullOrEmpty(NewText) ? "[대사 없음]" : NewText; }
        }
    }

    public class RecentLibrary
    {
        public string AudioFolder;
        public string TxtPath;
    }

    public static class AppStorage
    {
        public static string DirectoryPath
        {
            get
            {
                string overridePath = Environment.GetEnvironmentVariable("VOICECLIPDESK_DATA_DIR");
                if (!String.IsNullOrWhiteSpace(overridePath))
                    return overridePath;

                string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (!String.IsNullOrEmpty(baseDir))
                {
                    string preferred = Path.Combine(baseDir, "VoiceClipDesk");
                    if (CanUseDirectory(preferred))
                        return preferred;
                }

                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".voiceclipdesk");
            }
        }

        public static void Ensure()
        {
            Directory.CreateDirectory(DirectoryPath);
        }

        private static bool CanUseDirectory(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                string probe = Path.Combine(path, ".write_test");
                File.WriteAllText(probe, "ok", Encoding.UTF8);
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public static class RecentLibraryStore
    {
        private static string FilePath
        {
            get { return Path.Combine(AppStorage.DirectoryPath, "recent_libraries.tsv"); }
        }

        public static List<RecentLibrary> Load()
        {
            List<RecentLibrary> items = new List<RecentLibrary>();
            if (!File.Exists(FilePath))
                return items;

            foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                if (String.IsNullOrWhiteSpace(line))
                    continue;
                string[] parts = line.Split(new[] { '\t' }, 2);
                RecentLibrary item = new RecentLibrary();
                item.AudioFolder = parts.Length > 0 ? parts[0] : "";
                item.TxtPath = parts.Length > 1 ? parts[1] : "";
                if (!String.IsNullOrWhiteSpace(item.AudioFolder))
                    items.Add(item);
            }
            return items;
        }

        public static void Save(string audioFolder, string txtPath)
        {
            if (String.IsNullOrWhiteSpace(audioFolder))
                return;

            AppStorage.Ensure();
            List<RecentLibrary> items = Load();
            items.RemoveAll(delegate (RecentLibrary item)
            {
                return String.Equals(item.AudioFolder, audioFolder, StringComparison.OrdinalIgnoreCase);
            });
            items.Insert(0, new RecentLibrary { AudioFolder = audioFolder, TxtPath = txtPath ?? "" });
            items = items.Take(8).ToList();
            File.WriteAllLines(FilePath, items.Select(delegate (RecentLibrary item)
            {
                return CleanField(item.AudioFolder) + "\t" + CleanField(item.TxtPath);
            }).ToArray(), Encoding.UTF8);
        }

        private static string CleanField(string value)
        {
            return (value ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }
    }

    public class AppSettings
    {
        public double InterfaceScale = 1.0;
        public string ThemeName = "midnight";
        public string DefaultSortMode = "file";
        public bool DefaultSortDescending;
        public double WaveformZoomSensitivity = 1.0;
        public string ExportFileNameMode = "default";
        public string ExportFileNamePattern = "[file_name]_[duration]_clip";
        public string ExportFilePathMode = "default";
        public string ExportFilePathRoot = "";

        public void Normalize()
        {
            InterfaceScale = Clamp(InterfaceScale, 0.75, 1.25);
            ThemeName = NormalizeThemeName(ThemeName);
            DefaultSortMode = NormalizeSortMode(DefaultSortMode);
            WaveformZoomSensitivity = Clamp(WaveformZoomSensitivity, 0.65, 1.5);
            ExportFileNameMode = NormalizeExportFileNameMode(ExportFileNameMode);
            ExportFileNamePattern = WavFile.NormalizeExportFileNamePattern(ExportFileNamePattern);
            ExportFilePathMode = NormalizeExportFilePathMode(ExportFilePathMode);
            ExportFilePathRoot = WavFile.NormalizeExportRootDirectory(ExportFilePathRoot);
        }

        public static string NormalizeThemeName(string value)
        {
            string name = (value ?? "").Trim().ToLowerInvariant();
            if (name == "dark" || name == "white" || name == "midnight" || name == "beige" ||
                name == "pink" || name == "ocean" || name == "forest" || name == "lavender")
                return name;
            if (name == "graphite")
                return "lavender";
            return "midnight";
        }

        public static string NormalizeSortMode(string value)
        {
            string mode = (value ?? "").Trim().ToLowerInvariant();
            if (mode == "text" || mode == "length")
                return mode;
            return "file";
        }

        public static string NormalizeExportFileNameMode(string value)
        {
            string mode = (value ?? "").Trim().ToLowerInvariant();
            return mode == "custom" ? "custom" : "default";
        }

        public static string NormalizeExportFilePathMode(string value)
        {
            string mode = (value ?? "").Trim().ToLowerInvariant();
            return mode == "custom" ? "custom" : "default";
        }

        private static double Clamp(double value, double min, double max)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value))
                return 1.0;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public static class AppSettingsStore
    {
        private static string FilePath
        {
            get { return Path.Combine(AppStorage.DirectoryPath, "settings.txt"); }
        }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();
            if (!File.Exists(FilePath))
                return settings;

            foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                if (String.IsNullOrWhiteSpace(line))
                    continue;

                int index = line.IndexOf('=');
                if (index <= 0)
                    continue;

                string key = line.Substring(0, index).Trim();
                string value = line.Substring(index + 1).Trim();
                Apply(settings, key, value);
            }

            settings.Normalize();
            return settings;
        }

        public static void Save(AppSettings settings)
        {
            if (settings == null)
                settings = new AppSettings();

            settings.Normalize();
            AppStorage.Ensure();
            File.WriteAllLines(FilePath, new[]
            {
                "interface_scale=" + settings.InterfaceScale.ToString("0.##", CultureInfo.InvariantCulture),
                "theme=" + settings.ThemeName,
                "default_sort_mode=" + settings.DefaultSortMode,
                "default_sort_descending=" + (settings.DefaultSortDescending ? "true" : "false"),
                "waveform_zoom_sensitivity=" + settings.WaveformZoomSensitivity.ToString("0.##", CultureInfo.InvariantCulture),
                "export_filename_mode=" + settings.ExportFileNameMode,
                "export_filename_pattern=" + CleanValue(settings.ExportFileNamePattern),
                "export_filepath_mode=" + settings.ExportFilePathMode,
                "export_filepath_root=" + CleanValue(settings.ExportFilePathRoot)
            }, Encoding.UTF8);
        }

        private static string CleanValue(string value)
        {
            return (value ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
        }

        private static void Apply(AppSettings settings, string key, string value)
        {
            double number;
            bool flag;
            if (key == "interface_scale" && Double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                settings.InterfaceScale = number;
            else if (key == "theme")
                settings.ThemeName = value;
            else if (key == "default_sort_mode")
                settings.DefaultSortMode = value;
            else if (key == "default_sort_descending" && Boolean.TryParse(value, out flag))
                settings.DefaultSortDescending = flag;
            else if (key == "waveform_zoom_sensitivity" && Double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                settings.WaveformZoomSensitivity = number;
            else if (key == "export_filename_mode")
                settings.ExportFileNameMode = value;
            else if (key == "export_filename_pattern")
                settings.ExportFileNamePattern = value;
            else if (key == "export_filepath_mode")
                settings.ExportFilePathMode = value;
            else if (key == "export_filepath_root")
                settings.ExportFilePathRoot = value;
            else if (key == "export_filename_includes_range" && Boolean.TryParse(value, out flag) && !flag)
            {
                settings.ExportFileNameMode = "custom";
                settings.ExportFileNamePattern = "[file_name]_clip";
            }
        }
    }

    public class CategoryRule
    {
        public string Keyword { get; set; }
        public string DisplayName { get; set; }
    }

    public static class CategoryRuleStore
    {
        private static string FilePath
        {
            get { return Path.Combine(AppStorage.DirectoryPath, "category_rules.txt"); }
        }

        public static List<CategoryRule> Load()
        {
            List<CategoryRule> rules = new List<CategoryRule>();
            if (!File.Exists(FilePath))
                return rules;

            foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                CategoryRule rule = ParseLine(line);
                if (rule != null)
                    rules.Add(rule);
            }
            return rules;
        }

        public static void Save(List<CategoryRule> rules)
        {
            AppStorage.Ensure();
            File.WriteAllLines(FilePath, rules.Select(delegate (CategoryRule rule)
            {
                return rule.Keyword + " = " + rule.DisplayName;
            }).ToArray(), Encoding.UTF8);
        }

        public static List<CategoryRule> ParseMany(string text)
        {
            List<CategoryRule> rules = new List<CategoryRule>();
            foreach (string line in (text ?? "").Replace("\r", "").Split('\n'))
            {
                CategoryRule rule = ParseLine(line);
                if (rule != null)
                    rules.Add(rule);
            }
            return rules;
        }

        public static string ToText(List<CategoryRule> rules)
        {
            return String.Join(Environment.NewLine, rules.Select(delegate (CategoryRule rule)
            {
                return rule.Keyword + " = " + rule.DisplayName;
            }).ToArray());
        }

        private static CategoryRule ParseLine(string line)
        {
            if (String.IsNullOrWhiteSpace(line))
                return null;
            string trimmed = line.Trim();
            if (trimmed.StartsWith("#", StringComparison.Ordinal))
                return null;

            int index = trimmed.IndexOf('=');
            if (index < 0)
                index = trimmed.IndexOf('\t');
            if (index < 0)
                return null;

            string keyword = trimmed.Substring(0, index).Trim();
            string display = trimmed.Substring(index + 1).Trim();
            if (String.IsNullOrWhiteSpace(keyword) || String.IsNullOrWhiteSpace(display))
                return null;

            return new CategoryRule { Keyword = keyword, DisplayName = display };
        }
    }

    public class MainWindow : Window
    {
        private string _audioFolder;
        private string _txtPath;
        private const double SidebarDefaultWidth = 280;
        private const double SidebarMinWidth = 240;
        private const double SidebarMaxWidth = 420;
        private const double WorkspaceMinWidth = 640;
        private const double SplitterSize = 10;
        private const double WorkspaceListMinHeight = 220;
        private const double WorkspaceEditorMinHeight = 260;
        private ObservableCollection<VoiceEntry> _entries;
        private ICollectionView _view;
        private TextBox _searchBox;
        private TextBlock _searchPlaceholder;
        private DataGrid _grid;
        private StackPanel _libraryTabsPanel;
        private Button _newLibraryTabButton;
        private Button _settingsButton;
        private Button _refreshButton;
        private Button _sortButton;
        private Button _sortDirectionButton;
        private Button _displayModeButton;
        private Button _sidebarToggleButton;
        private TextBlock _listHintText;
        private FrameworkElement _subfolderNavigationBar;
        private TextBlock _relativeFolderText;
        private TextBox _relativeFolderBox;
        private Button _relativeFolderGoButton;
        private Button _childFolderButton;
        private Popup _relativeFolderSuggestionPopup;
        private ListBox _relativeFolderSuggestionList;
        private bool _suppressRelativeFolderSuggestions;
        private Grid _rootLayout;
        private FrameworkElement _appModalOverlay;
        private FrameworkElement _appModalHost;
        private readonly Dictionary<UIElement, Effect> _appModalPreviousEffects = new Dictionary<UIElement, Effect>();
        private FrameworkElement _settingsOverlay;
        private FrameworkElement _settingsOverlayHost;
        private FrameworkElement _settingsModalOverlay;
        private readonly Dictionary<UIElement, Effect> _settingsOverlayPreviousEffects = new Dictionary<UIElement, Effect>();
        private readonly Dictionary<UIElement, Effect> _settingsModalPreviousEffects = new Dictionary<UIElement, Effect>();
        private Grid _headerGrid;
        private Grid _bodyGrid;
        private Grid _workspaceGrid;
        private Border _librarySetupPanel;
        private TextBlock _tabAudioFolderText;
        private TextBlock _tabTxtPathText;
        private Button _tabOpenButton;
        private StackPanel _recentLibrariesPanel;
        private Border _sidePanel;
        private Border _workspaceShell;
        private ColumnDefinition _sideColumn;
        private ColumnDefinition _sideSplitterColumn;
        private ColumnDefinition _workspaceColumn;
        private RowDefinition _workspaceListRow;
        private RowDefinition _workspaceEditorRow;
        private GridSplitter _sideSplitter;
        private GridSplitter _editorSplitter;
        private ScrollViewer _filterScroll;
        private StackPanel _filterPanel;
        private StackPanel _sideFooterPanel;
        private List<Button> _filterButtons = new List<Button>();
        private TextBlock _countText;
        private string _lastRefreshLabel = "방금 전";
        private WaveformView _mainWaveform;
        private TextBlock _editorTitle;
        private TextBlock _editorMeta;
        private TextBlock _editorRange;
        private TextBlock _editorHelpText;
        private Button _editorPlayButton;
        private Button _editorSelectionPlayButton;
        private Button _editorSaveButton;
        private Button _editorDragButton;
        private DataGridTemplateColumn _rowActionColumn;
        private Border _pendingDialogueBar;
        private TextBlock _pendingDialogueCountText;
        private Button _pendingDialogueDetailsButton;
        private Button _pendingDialogueApplyButton;
        private Button _pendingDialogueCancelButton;
        private Border _clipSelectionBar;
        private TextBlock _clipSelectionCountText;
        private Button _clipSelectionDeleteButton;
        private DataGridTextColumn _primaryTextColumn;
        private ScrollBar _mainWaveScroll;
        private bool _syncingMainWaveScroll;
        private string _activeGroup = "전체";
        private MediaPlayer _player;
        private DispatcherTimer _playerTimer;
        private VoiceEntry _currentEntry;
        private WavData _currentData;
        private double _previewEnd;
        private bool _isPlaying;
        private bool _playingSelectionOnly;
        private bool _hasPendingPlayback;
        private double _pendingPlaybackStartSeconds;
        private double _pendingPlaybackEndSeconds;
        private bool _pendingPlaybackSelectionOnly;
        private bool _playerMediaReady;
        private string _loadedPlayerPath;
        private bool _lastStopAudioRequest;
        private Point _dragStart;
        private string _sortMode = "file";
        private bool _sortDescending;
        private string _displayColumnMode = "dialogue";
        private bool _sidebarCollapsed;
        private double _lastSidebarWidth = SidebarDefaultWidth;
        private List<LibrarySession> _librarySessions = new List<LibrarySession>();
        private LibrarySession _currentSession;
        private Dictionary<string, DialogueChange> _pendingDialogueChanges = new Dictionary<string, DialogueChange>(StringComparer.OrdinalIgnoreCase);
        private List<CategoryRule> _categoryRules = new List<CategoryRule>();
        private AppSettings _settings;

        public MainWindow(string audioFolder, string txtPath)
        {
            _entries = new ObservableCollection<VoiceEntry>();
            _settings = AppSettingsStore.Load();
            ApplyGlobalSettings();
            _sortMode = _settings.DefaultSortMode;
            _sortDescending = _settings.DefaultSortDescending;
            _player = new MediaPlayer();
            _player.MediaOpened += PlayerMediaOpened;
            _player.MediaEnded += delegate { StopSelectionPlayback(false); };
            _playerTimer = new DispatcherTimer();
            _playerTimer.Interval = TimeSpan.FromMilliseconds(35);
            _playerTimer.Tick += PlayerTimerTick;
            _categoryRules = CategoryRuleStore.Load();

            Title = "VoiceClipDesk";
            AppIcon.Apply(this);
            Width = 1440;
            Height = 900;
            MinWidth = 1180;
            MinHeight = 720;
            Background = Brush("Bg");
            Foreground = Brush("Text");
            FontFamily = new FontFamily("Malgun Gothic");
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            AddLibrarySession(audioFolder, txtPath, true);
            Content = BuildLayout();
            ApplyInterfaceScale();
            PreviewKeyDown += MainWindowPreviewKeyDown;
            Loaded += delegate
            {
                EnsureExportPathAvailable(true);
                UpdateActiveSessionView();
            };
            Closed += delegate
            {
                _playerTimer.Stop();
                _player.Close();
            };
        }

        private void MainWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && HandleSpaceShortcut(e.OriginalSource as DependencyObject))
                e.Handled = true;
        }

        private bool HandleSpaceShortcut(DependencyObject originalSource)
        {
            if (IsTextInputSource(originalSource))
                return false;
            if (_currentEntry == null || _mainWaveform == null)
                return false;

            if (IsClipManagerMode())
                ToggleWholePlayback();
            else
                ToggleSelectionPlayback();
            return true;
        }

        private bool IsTextInputSource(DependencyObject source)
        {
            if (source == null)
                return false;
            if (source is TextBox)
                return true;
            return FindParent<TextBox>(source) != null;
        }

        private UIElement BuildLayout()
        {
            Grid root = new Grid();
            _rootLayout = root;
            root.Background = Brush("Bg");
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(78) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            UIElement tabs = BuildLibraryTabs();
            Grid.SetRow(tabs, 0);
            root.Children.Add(tabs);

            Grid header = new Grid();
            _headerGrid = header;
            header.Margin = new Thickness(14, 14, 14, 10);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });

            DockPanel brand = new DockPanel();
            brand.LastChildFill = true;
            _sidebarToggleButton = Button("☰");
            _sidebarToggleButton.Width = 42;
            _sidebarToggleButton.Height = 42;
            _sidebarToggleButton.MinHeight = 42;
            _sidebarToggleButton.Padding = new Thickness(0);
            _sidebarToggleButton.Margin = new Thickness(0, 0, 12, 0);
            _sidebarToggleButton.ToolTip = "라이브러리 접기/펼치기";
            _sidebarToggleButton.Click += delegate { ToggleSidebar(); };
            DockPanel.SetDock(_sidebarToggleButton, Dock.Left);
            brand.Children.Add(_sidebarToggleButton);

            StackPanel titleStack = new StackPanel();
            TextBlock title = Text("VoiceClipDesk", 22, FontWeights.Bold, "Text");
            TextBlock sub = Text("찾고, 자르고, 끌어놓기", 12.5, FontWeights.Normal, "Muted");
            sub.Margin = new Thickness(1, 4, 0, 0);
            titleStack.Children.Add(title);
            titleStack.Children.Add(sub);
            brand.Children.Add(titleStack);
            header.Children.Add(brand);

            Grid searchHost = new Grid();
            searchHost.Height = 42;
            searchHost.MinWidth = 360;
            searchHost.MaxWidth = 560;
            searchHost.HorizontalAlignment = HorizontalAlignment.Stretch;
            _searchBox = new TextBox();
            _searchBox.Height = 42;
            _searchBox.MinWidth = 360;
            _searchBox.Padding = new Thickness(10, 2, 96, 2);
            _searchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _searchBox.TextChanged += delegate
            {
                if (_searchPlaceholder != null)
                    _searchPlaceholder.Visibility = String.IsNullOrEmpty(_searchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
                RefreshView();
            };
            _searchBox.ToolTip = "대사, 파일명, 분류로 검색";
            searchHost.Children.Add(_searchBox);
            _searchPlaceholder = Text("대사 검색 또는 태그 입력...", 13, FontWeights.Normal, "Muted");
            _searchPlaceholder.Margin = new Thickness(10, 11, 92, 0);
            _searchPlaceholder.IsHitTestVisible = false;
            searchHost.Children.Add(_searchPlaceholder);

            Border shortcut = new Border();
            shortcut.Background = Brush("Surface3");
            shortcut.BorderBrush = Brush("Line");
            shortcut.BorderThickness = new Thickness(1);
            shortcut.CornerRadius = new CornerRadius(8);
            shortcut.Padding = new Thickness(8, 3, 8, 3);
            shortcut.HorizontalAlignment = HorizontalAlignment.Right;
            shortcut.VerticalAlignment = VerticalAlignment.Center;
            shortcut.Margin = new Thickness(0, 0, 8, 0);
            shortcut.Child = Text("Ctrl + F", 11, FontWeights.SemiBold, "Muted");
            searchHost.Children.Add(shortcut);
            Grid.SetColumn(searchHost, 1);
            header.Children.Add(searchHost);

            StackPanel headerActions = new StackPanel();
            headerActions.Orientation = Orientation.Horizontal;
            headerActions.HorizontalAlignment = HorizontalAlignment.Right;

            _refreshButton = Button("↻");
            _refreshButton.Width = 42;
            _refreshButton.Height = 42;
            _refreshButton.MinHeight = 42;
            _refreshButton.FontSize = 20.0;
            _refreshButton.FontWeight = FontWeights.Bold;
            _refreshButton.Padding = new Thickness(0);
            _refreshButton.Margin = new Thickness(0, 0, 10, 0);
            _refreshButton.HorizontalContentAlignment = HorizontalAlignment.Center;
            _refreshButton.VerticalContentAlignment = VerticalAlignment.Center;
            _refreshButton.ToolTip = "목록 새로고침";
            _refreshButton.Click += delegate { RefreshCurrentList(); };
            headerActions.Children.Add(_refreshButton);

            _settingsButton = Button("⚙");
            _settingsButton.Width = 42;
            _settingsButton.Height = 42;
            _settingsButton.MinHeight = 42;
            _settingsButton.Padding = new Thickness(0);
            _settingsButton.ToolTip = "TXT와 분류 설정";
            _settingsButton.Click += ShowSettingsMenu;
            headerActions.Children.Add(_settingsButton);
            Grid.SetColumn(headerActions, 2);
            header.Children.Add(headerActions);

            Grid.SetRow(header, 1);
            root.Children.Add(header);

            _bodyGrid = new Grid();
            _bodyGrid.Margin = new Thickness(14, 0, 14, 16);
            _bodyGrid.ClipToBounds = true;
            _bodyGrid.SizeChanged += delegate { ApplyResizeLimits(); };
            _sideColumn = new ColumnDefinition { Width = new GridLength(SidebarDefaultWidth), MinWidth = SidebarMinWidth, MaxWidth = SidebarMaxWidth };
            _bodyGrid.ColumnDefinitions.Add(_sideColumn);
            _sideSplitterColumn = new ColumnDefinition { Width = new GridLength(SplitterSize) };
            _bodyGrid.ColumnDefinitions.Add(_sideSplitterColumn);
            _workspaceColumn = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = WorkspaceMinWidth };
            _bodyGrid.ColumnDefinitions.Add(_workspaceColumn);
            Grid.SetRow(_bodyGrid, 2);
            root.Children.Add(_bodyGrid);

            Border side = PanelBorder();
            _sidePanel = side;
            side.Padding = new Thickness(16);
            side.CacheMode = new BitmapCache();
            side.RenderTransform = new TranslateTransform();
            _filterPanel = new StackPanel();
            _sideFooterPanel = new StackPanel();
            _filterScroll = new ScrollViewer();
            _filterScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _filterScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _filterScroll.Content = _filterPanel;
            Grid sideContent = new Grid();
            sideContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sideContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sideContent.Children.Add(_filterScroll);
            _sideFooterPanel.Margin = new Thickness(0, 12, 0, 0);
            Grid.SetRow(_sideFooterPanel, 1);
            sideContent.Children.Add(_sideFooterPanel);
            side.Child = sideContent;
            _bodyGrid.Children.Add(side);

            _sideSplitter = CreateColumnSplitter();
            Grid.SetColumn(_sideSplitter, 1);
            _bodyGrid.Children.Add(_sideSplitter);

            Border listPanel = PanelBorder();
            _workspaceShell = listPanel;
            listPanel.Margin = new Thickness(6, 0, 0, 0);
            listPanel.Padding = new Thickness(0);
            listPanel.CacheMode = new BitmapCache();
            Grid.SetColumn(listPanel, 2);
            listPanel.Child = BuildWorkspacePanel();
            _bodyGrid.Children.Add(listPanel);

            _librarySetupPanel = BuildLibrarySetupPanel();
            Grid.SetRow(_librarySetupPanel, 2);
            root.Children.Add(_librarySetupPanel);
            UpdateActiveSessionView();
            ApplyInterfaceScale();

            return root;
        }

        private UIElement BuildLibraryTabs()
        {
            DockPanel strip = new DockPanel();
            strip.Margin = new Thickness(18, 8, 18, 0);
            strip.LastChildFill = true;

            _libraryTabsPanel = new StackPanel();
            _libraryTabsPanel.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(_libraryTabsPanel, Dock.Left);
            strip.Children.Add(_libraryTabsPanel);

            RenderLibraryTabs();
            return strip;
        }

        private void RenderLibraryTabs()
        {
            if (_libraryTabsPanel == null)
                return;

            _libraryTabsPanel.Children.Clear();
            foreach (LibrarySession session in _librarySessions)
            {
                bool active = session == _currentSession;
                Border tab = new Border();
                tab.MinWidth = 120;
                tab.MaxWidth = 220;
                tab.Height = 34;
                tab.Margin = new Thickness(0, 0, 8, 0);
                tab.Padding = new Thickness(12, 0, 8, 0);
                tab.CornerRadius = new CornerRadius(8);
                tab.Background = active ? Brush("AccentSurface") : Brush("Surface2");
                tab.BorderBrush = active ? Brush("Accent") : Brush("Line");
                tab.BorderThickness = new Thickness(1);
                tab.Tag = session;
                tab.Cursor = Cursors.Hand;
                tab.MouseLeftButtonUp += delegate { ActivateLibrarySession((LibrarySession)tab.Tag); };

                Grid content = new Grid();
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                TextBlock title = Text(session.Title, 12.5, FontWeights.SemiBold, "Text");
                title.VerticalAlignment = VerticalAlignment.Center;
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                content.Children.Add(title);

                Button close = Button("×");
                close.Width = 24;
                close.Height = 24;
                close.MinHeight = 24;
                close.Padding = new Thickness(0);
                close.Margin = new Thickness(8, 0, 0, 0);
                close.Background = Brushes.Transparent;
                close.BorderThickness = new Thickness(0);
                close.ToolTip = "탭 닫기";
                close.Tag = session;
                close.Click += delegate (object sender, RoutedEventArgs e)
                {
                    e.Handled = true;
                    CloseLibrarySession((LibrarySession)((Button)sender).Tag);
                };
                Grid.SetColumn(close, 1);
                content.Children.Add(close);
                tab.Child = content;
                _libraryTabsPanel.Children.Add(tab);
            }

            _newLibraryTabButton = Button("+");
            _newLibraryTabButton.Width = 38;
            _newLibraryTabButton.Height = 34;
            _newLibraryTabButton.MinHeight = 34;
            _newLibraryTabButton.Padding = new Thickness(0);
            _newLibraryTabButton.ToolTip = "새 탭 추가";
            _newLibraryTabButton.Click += delegate { ShowNewTabChoiceDialog(); };
            _libraryTabsPanel.Children.Add(_newLibraryTabButton);
        }

        private void CreateBlankLibraryTab()
        {
            AddLibrarySession("", "", true);
        }

        private void CreateClipManagerTab()
        {
            EnsureExportPathAvailable(true);
            LibrarySession session = new LibrarySession();
            session.Mode = LibrarySession.ClipManagerMode;
            session.AudioFolder = WavFile.GetVoiceClipsRootDirectory();
            session.TxtPath = "";
            session.IsLoaded = true;
            session.SortMode = _settings == null ? "file" : _settings.DefaultSortMode;
            session.SortDescending = _settings != null && _settings.DefaultSortDescending;
            _librarySessions.Add(session);
            ActivateLibrarySession(session);
        }

        private void ShowNewTabChoiceDialog()
        {
            ShowAppModalContent((FrameworkElement)BuildNewTabChoiceContent(null), true);
        }

        private UIElement BuildNewTabChoiceContent(Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 420;

            StackPanel stack = new StackPanel();
            stack.Children.Add(Text("새 탭", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("새 탭에서 어떤 작업을 열지 선택하세요.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 16);
            stack.Children.Add(help);

            Grid choices = new Grid();
            choices.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            choices.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            choices.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button library = Button("라이브러리 준비");
            library.Height = 72;
            library.Click += delegate
            {
                CreateBlankLibraryTab();
                if (dialog != null)
                    dialog.Close();
                else
                    CloseAppModalContent();
            };
            choices.Children.Add(library);

            Button clips = Button("내보낸 클립 관리");
            clips.Height = 72;
            clips.Click += delegate
            {
                CreateClipManagerTab();
                if (dialog != null)
                    dialog.Close();
                else
                    CloseAppModalContent();
            };
            Grid.SetColumn(clips, 2);
            choices.Children.Add(clips);
            stack.Children.Add(choices);
            shell.Child = stack;
            return shell;
        }

        private void AddLibrarySession(string audioFolder, string txtPath, bool activate)
        {
            LibrarySession session = new LibrarySession();
            session.AudioFolder = audioFolder;
            session.TxtPath = txtPath;
            session.IsLoaded = Directory.Exists(audioFolder);
            session.SortMode = _settings == null ? "file" : _settings.DefaultSortMode;
            session.SortDescending = _settings != null && _settings.DefaultSortDescending;
            session.DisplayColumnMode = "dialogue";
            session.CurrentRelativePath = "";
            _librarySessions.Add(session);
            if (activate)
                ActivateLibrarySession(session);
            else
                RenderLibraryTabs();
        }

        private void CloseLibrarySession(LibrarySession session)
        {
            if (session == null)
                return;
            if (session == _currentSession && HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 탭을 닫아주세요.");
                return;
            }

            int index = _librarySessions.IndexOf(session);
            if (index < 0)
                return;

            bool wasCurrent = session == _currentSession;
            _librarySessions.RemoveAt(index);
            if (_librarySessions.Count == 0)
                _librarySessions.Add(new LibrarySession());

            if (wasCurrent)
            {
                int nextIndex = Math.Min(index, _librarySessions.Count - 1);
                ActivateLibrarySession(_librarySessions[nextIndex]);
            }
            else
            {
                RenderLibraryTabs();
            }
        }

        private void AddLibraryTabFromPicker()
        {
            string folder = ExplorerFolderPicker.Show(this, "");
            if (String.IsNullOrEmpty(folder))
                return;

            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "TXT 파일|*.txt|모든 파일|*.*";
            dialog.InitialDirectory = folder;
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("TXT 파일 선택", "OpenFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted != true)
                return;

            if (!AudioFile.HasSupportedAudioFiles(folder))
            {
                AppDialog.ShowNotice(this, "확인", "선택한 폴더에 지원되는 오디오 파일이 없습니다.");
                return;
            }

            AddLibrarySession(folder, dialog.FileName, true);
        }

        private void ActivateLibrarySession(LibrarySession session)
        {
            if (session == null)
                return;
            if (_currentSession == session && _grid != null)
                return;
            if (_currentSession != null && _currentSession != session && HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 다른 탭으로 이동해주세요.");
                RenderLibraryTabs();
                return;
            }

            SaveCurrentLibrarySessionState();
            StopSelectionPlayback(true);
            _currentSession = session;
            _audioFolder = CurrentAudioFolder(session);
            _txtPath = session.TxtPath;
            _activeGroup = String.IsNullOrEmpty(session.ActiveGroup) ? "전체" : session.ActiveGroup;
            _sortMode = String.IsNullOrEmpty(session.SortMode) ? "file" : session.SortMode;
            _sortDescending = session.SortDescending;
            _displayColumnMode = NormalizeDisplayColumnMode(session.DisplayColumnMode);

            if (_searchBox != null)
            {
                _searchBox.Text = session.SearchText ?? "";
                if (_searchPlaceholder != null)
                    _searchPlaceholder.Visibility = String.IsNullOrEmpty(_searchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            }

            _currentEntry = null;
            _currentData = null;
            _loadedPlayerPath = null;
            if (_mainWaveform != null)
            {
                _mainWaveform.Samples = null;
                _mainWaveform.Duration = 0;
                _mainWaveform.SelectionStart = 0;
                _mainWaveform.SelectionEnd = 0;
                _mainWaveform.PlaybackPosition = -1;
                _mainWaveform.InvalidateVisual();
            }
            if (_editorTitle != null) _editorTitle.Text = "클립을 선택하세요";
            if (_editorMeta != null) _editorMeta.Text = "";
            if (_editorRange != null) _editorRange.Text = "0.000s - 0.000s / 0.000s";
            SetEditorEnabled(false);

            UpdateActiveSessionView();
            ApplySessionModeChrome();
            UpdateSortButton();
            RenderLibraryTabs();
        }

        private void SaveCurrentLibrarySessionState()
        {
            if (_currentSession == null)
                return;

            _currentSession.ActiveGroup = _activeGroup;
            _currentSession.SearchText = _searchBox == null ? "" : _searchBox.Text;
            _currentSession.SortMode = _sortMode;
            _currentSession.SortDescending = _sortDescending;
            _currentSession.DisplayColumnMode = NormalizeDisplayColumnMode(_displayColumnMode);
            _currentSession.CurrentRelativePath = NormalizeStoredRelativePath(_currentSession.CurrentRelativePath);
        }

        private bool IsCurrentSessionReady()
        {
            if (_currentSession == null)
                return false;
            if (_currentSession.IsClipManager)
                return _currentSession.IsLoaded;
            return _currentSession != null &&
                _currentSession.IsLoaded &&
                Directory.Exists(_currentSession.AudioFolder);
        }

        private void UpdateActiveSessionView()
        {
            bool ready = IsCurrentSessionReady();
            if (_bodyGrid != null)
                _bodyGrid.Visibility = ready ? Visibility.Visible : Visibility.Collapsed;
            if (_librarySetupPanel != null)
                _librarySetupPanel.Visibility = ready ? Visibility.Collapsed : Visibility.Visible;

            UpdateLibrarySetupState();

            if (_grid == null)
                return;

            ApplySessionModeChrome();
            if (ready)
            {
                LoadEntries();
            }
            else
            {
                _entries.Clear();
                _grid.ItemsSource = null;
                if (_countText != null)
                    _countText.Text = "0 clips";
            }
        }

        private bool IsClipManagerMode()
        {
            return _currentSession != null && _currentSession.IsClipManager;
        }

        private void RefreshCurrentList()
        {
            if (!IsCurrentSessionReady())
                return;
            ReloadEntries();
        }

        private void ApplySessionModeChrome()
        {
            bool clipMode = IsClipManagerMode();
            if (_listHintText != null)
                _listHintText.Text = clipMode ? "더블클릭으로 듣기 / 내보낸 파일 관리" : "더블클릭으로 듣기 / 아래 에디터에서 자르기";
            if (_grid != null && _grid.Columns.Count > 1)
            {
                UpdatePrimaryTextColumn();
                _grid.ContextMenu = BuildContextMenu();
            }
            UpdateDisplayModeButton();
            UpdateSubfolderNavigationBar();
            if (_rowActionColumn != null)
                _rowActionColumn.CellTemplate = clipMode ? CreateClipSelectionCellTemplate() : CreatePlayGlyphCellTemplate();
            if (_pendingDialogueBar != null)
                _pendingDialogueBar.Visibility = clipMode ? Visibility.Collapsed : _pendingDialogueBar.Visibility;
            UpdateClipSelectionBar();
            if (_refreshButton != null)
            {
                _refreshButton.ToolTip = clipMode ? "클립 목록 새로고침" : "라이브러리 새로고침";
                _refreshButton.IsEnabled = IsCurrentSessionReady();
            }
            if (_editorSelectionPlayButton != null)
                _editorSelectionPlayButton.Visibility = clipMode ? Visibility.Collapsed : Visibility.Visible;
            if (_editorSaveButton != null)
                _editorSaveButton.Visibility = clipMode ? Visibility.Collapsed : Visibility.Visible;
            if (_editorHelpText != null)
                _editorHelpText.Text = clipMode ? "내보낸 클립을 바로 듣거나 다시 드래그해 다른 곳으로 보낼 수 있습니다." : "파형 위를 드래그해 범위를 만들고, 양쪽 핸들을 잡아 미세 조정하세요.";
            if (_mainWaveform != null)
            {
                _mainWaveform.SelectionEnabled = !clipMode;
                _mainWaveform.Cursor = clipMode ? Cursors.Arrow : Cursors.Cross;
            }
        }

        private Border BuildLibrarySetupPanel()
        {
            Border shell = PanelBorder();
            shell.Margin = new Thickness(14, 0, 14, 16);
            shell.Padding = new Thickness(30);

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel stack = new StackPanel();
            stack.Children.Add(Text("라이브러리 준비", 18, FontWeights.Bold, "Text"));
            TextBlock setupCopy = Text("작업할 오디오 폴더를 연결합니다. 대사 TXT는 선택 사항입니다.", 13, FontWeights.Normal, "Muted");
            setupCopy.Margin = new Thickness(0, 6, 0, 22);
            stack.Children.Add(setupCopy);
            stack.Children.Add(BuildSessionPickerRow("오디오 폴더", "폴더 선택", PickSessionAudioFolder, out _tabAudioFolderText));
            stack.Children.Add(Spacer(14));
            stack.Children.Add(BuildSessionPickerRow("대사 TXT", "TXT 선택", PickSessionTextFile, out _tabTxtPathText));
            stack.Children.Add(Spacer(18));
            TextBlock note = Text("TXT를 선택하면 '파일명 : 대사' 항목을 매칭하고, 없으면 나중에 대사를 추가할 수 있습니다.", 12, FontWeights.Normal, "Muted");
            note.TextWrapping = TextWrapping.Wrap;
            stack.Children.Add(note);
            stack.Children.Add(Spacer(18));
            _recentLibrariesPanel = new StackPanel();
            stack.Children.Add(_recentLibrariesPanel);
            root.Children.Add(stack);

            _tabOpenButton = Button("라이브러리 열기");
            _tabOpenButton.Height = 48;
            _tabOpenButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            _tabOpenButton.Background = Brush("Accent");
            _tabOpenButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _tabOpenButton.Click += delegate { OpenCurrentSessionLibrary(); };
            Grid.SetRow(_tabOpenButton, 2);
            root.Children.Add(_tabOpenButton);

            shell.Child = root;
            return shell;
        }

        private UIElement BuildSessionPickerRow(string label, string buttonText, RoutedEventHandler handler, out TextBlock pathText)
        {
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(144) });

            TextBlock rowLabel = Text(label, 13, FontWeights.SemiBold, "Text");
            rowLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(rowLabel);

            Border pathBox = new Border();
            pathBox.Background = Brush("Surface2");
            pathBox.BorderBrush = Brush("Line");
            pathBox.BorderThickness = new Thickness(1);
            pathBox.CornerRadius = new CornerRadius(8);
            pathBox.Padding = new Thickness(12, 10, 12, 10);
            pathBox.Margin = new Thickness(0, 0, 10, 0);
            pathText = Text("", 13, FontWeights.Normal, "Muted");
            pathText.TextTrimming = TextTrimming.CharacterEllipsis;
            pathBox.Child = pathText;
            Grid.SetColumn(pathBox, 1);
            row.Children.Add(pathBox);

            Button button = Button(buttonText);
            button.MinWidth = 124;
            button.Click += handler;
            Grid.SetColumn(button, 2);
            row.Children.Add(button);
            return row;
        }

        private void PickSessionAudioFolder(object sender, RoutedEventArgs e)
        {
            if (_currentSession == null)
                CreateBlankLibraryTab();
            string selected = ExplorerFolderPicker.Show(this, _currentSession == null ? "" : _currentSession.AudioFolder);
            if (String.IsNullOrEmpty(selected))
                return;

            _currentSession.AudioFolder = selected;
            _currentSession.CurrentRelativePath = "";
            _currentSession.IsLoaded = false;
            _audioFolder = selected;
            UpdateLibrarySetupState();
            RenderLibraryTabs();
        }

        private void PickSessionTextFile(object sender, RoutedEventArgs e)
        {
            if (_currentSession == null)
                CreateBlankLibraryTab();

            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "TXT 파일|*.txt|모든 파일|*.*";
            dialog.InitialDirectory = Directory.Exists(_currentSession.AudioFolder)
                ? _currentSession.AudioFolder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("TXT 파일 선택", "OpenFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted != true)
                return;

            _currentSession.TxtPath = dialog.FileName;
            _txtPath = dialog.FileName;
            UpdateLibrarySetupState();
            RenderLibraryTabs();
        }

        private void OpenCurrentSessionLibrary()
        {
            if (_currentSession == null)
                return;
            if (!Directory.Exists(_currentSession.AudioFolder))
            {
                AppDialog.ShowNotice(this, "확인", "오디오 파일 폴더를 선택해주세요.");
                return;
            }
            if (!AudioFile.HasSupportedAudioFiles(_currentSession.AudioFolder))
            {
                AppDialog.ShowNotice(this, "확인", "선택한 폴더에 지원되는 오디오 파일이 없습니다.");
                return;
            }

            _currentSession.CurrentRelativePath = NormalizeStoredRelativePath(_currentSession.CurrentRelativePath);
            _audioFolder = CurrentAudioFolder(_currentSession);
            _txtPath = _currentSession.TxtPath;
            _currentSession.IsLoaded = true;
            RecentLibraryStore.Save(_currentSession.AudioFolder, _txtPath);
            UpdateActiveSessionView();
            RenderLibraryTabs();
        }

        private void UpdateLibrarySetupState()
        {
            if (_tabAudioFolderText != null)
            {
                string audioFolder = _currentSession == null ? "" : _currentSession.AudioFolder;
                _tabAudioFolderText.Text = String.IsNullOrEmpty(audioFolder) ? "선택되지 않음" : audioFolder;
                _tabAudioFolderText.ToolTip = audioFolder;
            }
            if (_tabTxtPathText != null)
            {
                string txtPath = _currentSession == null ? "" : _currentSession.TxtPath;
                _tabTxtPathText.Text = String.IsNullOrEmpty(txtPath) ? "선택되지 않음" : txtPath;
                _tabTxtPathText.ToolTip = txtPath;
            }
            if (_tabOpenButton != null)
            {
                bool enabled = _currentSession != null &&
                    Directory.Exists(_currentSession.AudioFolder);
                _tabOpenButton.IsEnabled = enabled;
            }
            RenderRecentLibraries();
        }

        private void RenderRecentLibraries()
        {
            if (_recentLibrariesPanel == null)
                return;

            _recentLibrariesPanel.Children.Clear();
            List<RecentLibrary> recent = RecentLibraryStore.Load()
                .Where(delegate (RecentLibrary item) { return Directory.Exists(item.AudioFolder); })
                .Take(5)
                .ToList();
            if (recent.Count == 0)
                return;

            TextBlock title = Text("최근 라이브러리", 13, FontWeights.SemiBold, "Text");
            title.Margin = new Thickness(0, 0, 0, 8);
            _recentLibrariesPanel.Children.Add(title);

            foreach (RecentLibrary item in recent)
                _recentLibrariesPanel.Children.Add(BuildRecentLibraryItem(item));
        }

        private UIElement BuildRecentLibraryItem(RecentLibrary item)
        {
            Border card = new Border();
            card.Background = Brush("Surface2");
            card.BorderBrush = Brush("Line");
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.Padding = new Thickness(12, 9, 12, 9);
            card.Margin = new Thickness(0, 0, 0, 8);
            card.Cursor = Cursors.Hand;
            card.Tag = item;
            card.MouseLeftButtonUp += delegate
            {
                RecentLibrary recent = (RecentLibrary)card.Tag;
                OpenRecentLibrary(recent);
            };

            StackPanel stack = new StackPanel();
            TextBlock folder = Text(Path.GetFileName(item.AudioFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)), 13, FontWeights.SemiBold, "Text");
            stack.Children.Add(folder);
            string txtStatus = File.Exists(item.TxtPath) ? "TXT 연결됨 · " + Path.GetFileName(item.TxtPath) : "TXT 없음";
            TextBlock txt = Text(txtStatus, 11, FontWeights.Normal, "Muted");
            txt.Margin = new Thickness(0, 3, 0, 0);
            stack.Children.Add(txt);
            card.Child = stack;
            return card;
        }

        private void OpenRecentLibrary(RecentLibrary recent)
        {
            if (recent == null || !Directory.Exists(recent.AudioFolder))
                return;
            if (_currentSession == null)
                CreateBlankLibraryTab();

            _currentSession.AudioFolder = recent.AudioFolder;
            _currentSession.TxtPath = File.Exists(recent.TxtPath) ? recent.TxtPath : "";
            _currentSession.CurrentRelativePath = "";
            _currentSession.IsLoaded = true;
            _audioFolder = CurrentAudioFolder(_currentSession);
            _txtPath = _currentSession.TxtPath;
            RecentLibraryStore.Save(_currentSession.AudioFolder, _txtPath);
            UpdateActiveSessionView();
            RenderLibraryTabs();
        }

        private UIElement BuildWorkspacePanel()
        {
            Grid panel = new Grid();
            _workspaceGrid = panel;
            panel.SizeChanged += delegate { ApplyResizeLimits(); };
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _workspaceListRow = new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = WorkspaceListMinHeight, MaxHeight = 520 };
            panel.RowDefinitions.Add(_workspaceListRow);
            panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(SplitterSize) });
            _workspaceEditorRow = new RowDefinition { Height = new GridLength(318), MinHeight = WorkspaceEditorMinHeight, MaxHeight = 560 };
            panel.RowDefinitions.Add(_workspaceEditorRow);

            Grid top = new Grid();
            top.Margin = new Thickness(18, 14, 18, 8);
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel leftRoot = new StackPanel();
            StackPanel leftHead = new StackPanel();
            leftHead.Orientation = Orientation.Horizontal;
            _countText = Text("0 clips", 13, FontWeights.SemiBold, "Muted");
            leftHead.Children.Add(_countText);
            _listHintText = Text("더블클릭으로 듣기 / 아래 에디터에서 자르기", 12, FontWeights.Normal, "Muted");
            _listHintText.Margin = new Thickness(12, 1, 0, 0);
            leftHead.Children.Add(_listHintText);
            leftRoot.Children.Add(leftHead);
            leftRoot.Children.Add(BuildSubfolderNavigationBar());
            top.Children.Add(leftRoot);

            StackPanel listTools = new StackPanel();
            listTools.Orientation = Orientation.Horizontal;
            _displayModeButton = Button("");
            _displayModeButton.Margin = new Thickness(0, 0, 8, 0);
            _displayModeButton.ToolTip = "첫 열 표시를 대사 또는 파일 이름으로 전환";
            ApplyListToolButtonStyle(_displayModeButton);
            _displayModeButton.Click += delegate { ToggleDisplayColumnMode(); };
            _sortButton = Button("");
            _sortButton.Margin = new Thickness(0, 0, 8, 0);
            ApplyListToolButtonStyle(_sortButton);
            _sortButton.Click += ShowSortMenu;
            _sortDirectionButton = Button("");
            ApplyListToolButtonStyle(_sortDirectionButton);
            _sortDirectionButton.Click += ShowSortDirectionMenu;
            UpdateSortButton();
            UpdateDisplayModeButton();
            listTools.Children.Add(_displayModeButton);
            listTools.Children.Add(_sortButton);
            listTools.Children.Add(_sortDirectionButton);
            Grid.SetColumn(listTools, 1);
            top.Children.Add(listTools);
            panel.Children.Add(top);

            _grid = new DataGrid();
            _grid.AutoGenerateColumns = false;
            _grid.HeadersVisibility = DataGridHeadersVisibility.Column;
            _grid.CanUserAddRows = false;
            _grid.CanUserDeleteRows = false;
            _grid.IsReadOnly = true;
            _grid.GridLinesVisibility = DataGridGridLinesVisibility.None;
            _grid.SelectionMode = DataGridSelectionMode.Single;
            _grid.SelectionUnit = DataGridSelectionUnit.FullRow;
            _grid.Background = Brush("Surface");
            _grid.Foreground = Brush("Text");
            _grid.BorderThickness = new Thickness(0);
            _grid.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            _grid.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _grid.RowHeight = 44;
            _grid.FontSize = 13.5;
            _grid.ColumnHeaderHeight = 36;
            _grid.SelectionChanged += delegate { LoadEditorForSelection(); };
            _grid.MouseDoubleClick += delegate { PlaySelected(); };
            _grid.PreviewMouseLeftButtonUp += GridPreviewMouseLeftButtonUp;
            _grid.PreviewMouseRightButtonDown += GridPreviewMouseRightButtonDown;
            _grid.ContextMenu = BuildContextMenu();
            Grid.SetRow(_grid, 0);

            _rowActionColumn = new DataGridTemplateColumn();
            _rowActionColumn.Header = "";
            _rowActionColumn.Width = new DataGridLength(58);
            _rowActionColumn.CellTemplate = CreatePlayGlyphCellTemplate();
            _grid.Columns.Add(_rowActionColumn);

            _primaryTextColumn = new DataGridTextColumn();
            _primaryTextColumn.Header = "대사";
            _primaryTextColumn.Binding = new Binding("DisplayText");
            _primaryTextColumn.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
            _primaryTextColumn.MinWidth = 360;
            _primaryTextColumn.ElementStyle = TextCellStyle(14.0, "Text", false);
            _grid.Columns.Add(_primaryTextColumn);
            UpdatePrimaryTextColumn();

            DataGridTextColumn metaCol = new DataGridTextColumn();
            metaCol.Header = "분류";
            metaCol.Binding = new Binding("MetaLabel");
            metaCol.Width = new DataGridLength(170);
            metaCol.ElementStyle = TextCellStyle(12.5, "Muted", false);
            _grid.Columns.Add(metaCol);

            DataGridTextColumn durCol = new DataGridTextColumn();
            durCol.Header = "길이";
            durCol.Binding = new Binding("DurationLabel");
            durCol.Width = new DataGridLength(92);
            durCol.ElementStyle = TextCellStyle(12.5, "Muted", false);
            _grid.Columns.Add(durCol);

            Grid listArea = new Grid();
            listArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            listArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            listArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            listArea.Children.Add(_grid);

            _pendingDialogueBar = BuildPendingDialogueBar();
            Grid.SetRow(_pendingDialogueBar, 1);
            listArea.Children.Add(_pendingDialogueBar);
            _clipSelectionBar = BuildClipSelectionBar();
            Grid.SetRow(_clipSelectionBar, 2);
            listArea.Children.Add(_clipSelectionBar);
            Grid.SetRow(listArea, 1);
            panel.Children.Add(listArea);

            _editorSplitter = CreateRowSplitter();
            Grid.SetRow(_editorSplitter, 2);
            panel.Children.Add(_editorSplitter);

            UIElement editor = BuildEmbeddedEditor();
            Grid.SetRow(editor, 3);
            panel.Children.Add(editor);
            return panel;
        }

        private Border BuildPendingDialogueBar()
        {
            Border bar = new Border();
            bar.Background = Brush("Surface2");
            bar.BorderBrush = Brush("Line");
            bar.BorderThickness = new Thickness(0, 1, 0, 1);
            bar.Padding = new Thickness(16, 8, 16, 8);
            bar.Visibility = Visibility.Collapsed;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Horizontal;
            _pendingDialogueCountText = Text("대사 변경 0개", 12.5, FontWeights.SemiBold, "Text");
            left.Children.Add(_pendingDialogueCountText);
            TextBlock hint = Text("적용 전까지 TXT에는 저장되지 않습니다.", 12, FontWeights.Normal, "Muted");
            hint.Margin = new Thickness(12, 1, 0, 0);
            left.Children.Add(hint);
            grid.Children.Add(left);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            _pendingDialogueDetailsButton = Button("목록");
            _pendingDialogueDetailsButton.MinWidth = 74;
            _pendingDialogueDetailsButton.Margin = new Thickness(0, 0, 8, 0);
            _pendingDialogueDetailsButton.Click += delegate { ShowPendingDialogueChangesDialog(); };
            _pendingDialogueCancelButton = Button("취소");
            _pendingDialogueCancelButton.MinWidth = 74;
            _pendingDialogueCancelButton.Margin = new Thickness(0, 0, 8, 0);
            _pendingDialogueCancelButton.Click += delegate { CancelPendingDialogueChanges(); };
            _pendingDialogueApplyButton = Button("적용");
            _pendingDialogueApplyButton.MinWidth = 82;
            _pendingDialogueApplyButton.Background = Brush("Accent");
            _pendingDialogueApplyButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _pendingDialogueApplyButton.Click += delegate { ApplyPendingDialogueChanges(); };
            buttons.Children.Add(_pendingDialogueDetailsButton);
            buttons.Children.Add(_pendingDialogueCancelButton);
            buttons.Children.Add(_pendingDialogueApplyButton);
            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);

            bar.Child = grid;
            return bar;
        }

        private void ApplyListToolButtonStyle(Button button)
        {
            button.Width = 118;
            button.Height = 42;
            button.MinHeight = 42;
            button.Padding = new Thickness(16, 0, 16, 0);
            button.FontSize = 13.5;
            button.FontWeight = FontWeights.SemiBold;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.VerticalContentAlignment = VerticalAlignment.Center;
        }

        private UIElement BuildSubfolderNavigationBar()
        {
            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.Margin = new Thickness(0, 8, 0, 0);
            row.VerticalAlignment = VerticalAlignment.Center;
            _subfolderNavigationBar = row;

            TextBlock locationLabel = Text("위치", 11.5, FontWeights.SemiBold, "Muted");
            locationLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(locationLabel);

            _relativeFolderText = Text("", 11.5, FontWeights.SemiBold, "Text");
            _relativeFolderText.VerticalAlignment = VerticalAlignment.Center;

            Border currentFolderChip = new Border();
            currentFolderChip.Background = Brush("Surface2");
            currentFolderChip.BorderBrush = Brush("Line");
            currentFolderChip.BorderThickness = new Thickness(1);
            currentFolderChip.CornerRadius = new CornerRadius(8);
            currentFolderChip.Padding = new Thickness(10, 5, 10, 5);
            currentFolderChip.Margin = new Thickness(8, 0, 8, 0);
            currentFolderChip.MinWidth = 84;
            currentFolderChip.Child = _relativeFolderText;
            row.Children.Add(currentFolderChip);

            _relativeFolderBox = new TextBox();
            _relativeFolderBox.Width = 180;
            _relativeFolderBox.Height = 34;
            _relativeFolderBox.MinHeight = 34;
            _relativeFolderBox.Padding = new Thickness(10, 0, 10, 0);
            _relativeFolderBox.Margin = new Thickness(0, 0, 6, 0);
            _relativeFolderBox.Background = Brush("Surface2");
            _relativeFolderBox.Foreground = Brush("Text");
            _relativeFolderBox.BorderBrush = Brush("Line");
            _relativeFolderBox.FontSize = 12.5;
            _relativeFolderBox.VerticalContentAlignment = VerticalAlignment.Center;
            _relativeFolderBox.ToolTip = "라이브러리 루트 기준 하위 경로 입력";
            _relativeFolderBox.GotKeyboardFocus += delegate
            {
                ClearRelativeFolderPlaceholder();
                UpdateRelativeFolderSuggestions();
            };
            _relativeFolderBox.LostKeyboardFocus += delegate
            {
                if (_relativeFolderSuggestionPopup == null || !_relativeFolderSuggestionPopup.IsMouseOver)
                    CloseRelativeFolderSuggestions();
                SetRelativeFolderPlaceholder();
            };
            _relativeFolderBox.TextChanged += delegate
            {
                if (!_suppressRelativeFolderSuggestions)
                    UpdateRelativeFolderSuggestions();
            };
            _relativeFolderBox.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Down && IsRelativeFolderSuggestionPopupOpen())
                {
                    e.Handled = true;
                    MoveRelativeFolderSuggestionSelection(1);
                }
                else if (e.Key == Key.Up && IsRelativeFolderSuggestionPopupOpen())
                {
                    e.Handled = true;
                    MoveRelativeFolderSuggestionSelection(-1);
                }
                else if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    if (!NavigateToSelectedRelativeSuggestion())
                        NavigateToTypedRelativePath();
                }
                else if (e.Key == Key.Escape && IsRelativeFolderSuggestionPopupOpen())
                {
                    e.Handled = true;
                    CloseRelativeFolderSuggestions();
                }
            };
            row.Children.Add(_relativeFolderBox);
            CreateRelativeFolderSuggestionPopup();

            _relativeFolderGoButton = Button("이동");
            _relativeFolderGoButton.Width = 52;
            _relativeFolderGoButton.Height = 34;
            _relativeFolderGoButton.MinHeight = 34;
            _relativeFolderGoButton.Padding = new Thickness(0);
            _relativeFolderGoButton.Margin = new Thickness(0, 0, 6, 0);
            _relativeFolderGoButton.Click += delegate { NavigateToTypedRelativePath(); };
            row.Children.Add(_relativeFolderGoButton);

            _childFolderButton = Button(">");
            _childFolderButton.Width = 34;
            _childFolderButton.Height = 34;
            _childFolderButton.MinHeight = 34;
            _childFolderButton.Padding = new Thickness(0);
            _childFolderButton.FontWeight = FontWeights.Bold;
            _childFolderButton.ToolTip = "현재 위치의 하위 폴더 선택";
            _childFolderButton.Click += ShowChildFolderMenu;
            row.Children.Add(_childFolderButton);

            UpdateSubfolderNavigationBar();
            return row;
        }

        private void ToggleDisplayColumnMode()
        {
            if (IsClipManagerMode())
                return;
            _displayColumnMode = NormalizeDisplayColumnMode(_displayColumnMode) == "file" ? "dialogue" : "file";
            if (_currentSession != null)
                _currentSession.DisplayColumnMode = _displayColumnMode;
            UpdatePrimaryTextColumn();
            UpdateDisplayModeButton();
        }

        private static string NormalizeDisplayColumnMode(string mode)
        {
            return String.Equals(mode, "file", StringComparison.OrdinalIgnoreCase) ? "file" : "dialogue";
        }

        private void UpdatePrimaryTextColumn()
        {
            if (_primaryTextColumn == null)
                return;
            bool fileMode = IsClipManagerMode() || NormalizeDisplayColumnMode(_displayColumnMode) == "file";
            _primaryTextColumn.Header = fileMode ? "파일" : "대사";
            _primaryTextColumn.Binding = new Binding(fileMode ? "FileName" : "DisplayText");
        }

        private void UpdateDisplayModeButton()
        {
            if (_displayModeButton == null)
                return;
            bool clipMode = IsClipManagerMode();
            bool fileMode = NormalizeDisplayColumnMode(_displayColumnMode) == "file";
            _displayModeButton.Content = clipMode ? "파일 표시" : (fileMode ? "대사 표시" : "파일 표시");
            _displayModeButton.IsEnabled = !clipMode;
            _displayModeButton.Opacity = clipMode ? 0.55 : 1.0;
        }

        private void SetRelativeFolderPlaceholder()
        {
            if (_relativeFolderBox == null)
                return;
            if (!String.IsNullOrWhiteSpace(_relativeFolderBox.Text) && !IsRelativeFolderPlaceholder())
                return;
            _relativeFolderBox.Text = "하위 경로 입력";
            _relativeFolderBox.Tag = "placeholder";
            _relativeFolderBox.Foreground = Brush("Muted");
        }

        private void ClearRelativeFolderPlaceholder()
        {
            if (_relativeFolderBox == null || !IsRelativeFolderPlaceholder())
                return;
            _relativeFolderBox.Text = "";
            _relativeFolderBox.Tag = null;
            _relativeFolderBox.Foreground = Brush("Text");
        }

        private bool IsRelativeFolderPlaceholder()
        {
            return _relativeFolderBox != null && String.Equals(Convert.ToString(_relativeFolderBox.Tag), "placeholder", StringComparison.Ordinal);
        }

        private void CreateRelativeFolderSuggestionPopup()
        {
            _relativeFolderSuggestionList = new ListBox();
            _relativeFolderSuggestionList.Width = _relativeFolderBox.Width;
            _relativeFolderSuggestionList.MaxHeight = 168;
            _relativeFolderSuggestionList.Background = Brush("Surface");
            _relativeFolderSuggestionList.Foreground = Brush("Text");
            _relativeFolderSuggestionList.BorderThickness = new Thickness(0);
            _relativeFolderSuggestionList.FontSize = 12.5;
            _relativeFolderSuggestionList.Padding = new Thickness(0);
            _relativeFolderSuggestionList.PreviewMouseLeftButtonDown += NavigateToRelativeSuggestionFromMouse;
            _relativeFolderSuggestionList.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    NavigateToSelectedRelativeSuggestion();
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    CloseRelativeFolderSuggestions();
                    if (_relativeFolderBox != null)
                        _relativeFolderBox.Focus();
                }
            };

            Border shell = new Border();
            shell.Background = Brush("Surface");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(1);
            shell.CornerRadius = new CornerRadius(8);
            shell.Padding = new Thickness(4);
            shell.Margin = new Thickness(0, 4, 0, 0);
            shell.Child = _relativeFolderSuggestionList;

            _relativeFolderSuggestionPopup = new Popup();
            _relativeFolderSuggestionPopup.PlacementTarget = _relativeFolderBox;
            _relativeFolderSuggestionPopup.Placement = PlacementMode.Bottom;
            _relativeFolderSuggestionPopup.AllowsTransparency = true;
            _relativeFolderSuggestionPopup.StaysOpen = true;
            _relativeFolderSuggestionPopup.Child = shell;
        }

        private bool IsRelativeFolderSuggestionPopupOpen()
        {
            return _relativeFolderSuggestionPopup != null &&
                _relativeFolderSuggestionPopup.IsOpen &&
                _relativeFolderSuggestionList != null &&
                _relativeFolderSuggestionList.Items.Count > 0;
        }

        private void UpdateRelativeFolderSuggestions()
        {
            if (_relativeFolderSuggestionPopup == null || _relativeFolderSuggestionList == null || _relativeFolderBox == null)
                return;

            List<string> suggestions = BuildRelativeFolderSuggestions(_relativeFolderBox.Text);
            _relativeFolderSuggestionList.Items.Clear();
            foreach (string suggestion in suggestions)
                _relativeFolderSuggestionList.Items.Add(suggestion);

            if (suggestions.Count == 0)
            {
                CloseRelativeFolderSuggestions();
                return;
            }

            _relativeFolderSuggestionList.Width = Math.Max(_relativeFolderBox.ActualWidth, _relativeFolderBox.Width);
            _relativeFolderSuggestionList.SelectedIndex = 0;
            _relativeFolderSuggestionPopup.IsOpen = true;
        }

        private List<string> BuildRelativeFolderSuggestions(string query)
        {
            List<string> suggestions = new List<string>();
            if (_currentSession == null ||
                _currentSession.IsClipManager ||
                _relativeFolderBox == null ||
                IsRelativeFolderPlaceholder())
                return suggestions;

            if (String.IsNullOrWhiteSpace(query))
                return suggestions;

            string rawQuery = query.Trim();
            if (!IsRelativeFolderSuggestionQuerySafe(rawQuery))
                return suggestions;

            string normalizedQuery = NormalizeStoredRelativePath(query);
            if (String.IsNullOrWhiteSpace(normalizedQuery))
                return suggestions;

            string root = _currentSession.AudioFolder;
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return suggestions;

            string full;
            string normalized;
            try
            {
                foreach (string dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
                {
                    string relative = RelativePathFromRoot(dir);
                    if (String.IsNullOrWhiteSpace(relative))
                        continue;
                    if (!TryResolveLibraryRelativePath(root, relative, true, out full, out normalized))
                        continue;
                    if (RelativeFolderSuggestionMatches(relative, normalizedQuery))
                        suggestions.Add(relative);
                }
            }
            catch
            {
                return new List<string>();
            }

            suggestions.Sort(delegate (string left, string right)
            {
                int leftScore = RelativeFolderSuggestionScore(left, normalizedQuery);
                int rightScore = RelativeFolderSuggestionScore(right, normalizedQuery);
                if (leftScore != rightScore)
                    return leftScore.CompareTo(rightScore);
                int leftDepth = left.Count(c => c == Path.DirectorySeparatorChar);
                int rightDepth = right.Count(c => c == Path.DirectorySeparatorChar);
                if (leftDepth != rightDepth)
                    return leftDepth.CompareTo(rightDepth);
                return StringComparer.OrdinalIgnoreCase.Compare(left, right);
            });

            return suggestions.Take(8).ToList();
        }

        private static bool IsRelativeFolderSuggestionQuerySafe(string query)
        {
            if (String.IsNullOrWhiteSpace(query) || Path.IsPathRooted(query))
                return false;
            string[] parts = query.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 && !parts.Any(part => part == "..");
        }

        private static bool RelativeFolderSuggestionMatches(string relative, string query)
        {
            string folderName = Path.GetFileName(relative.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return relative.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (!String.IsNullOrEmpty(folderName) && folderName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static int RelativeFolderSuggestionScore(string relative, string query)
        {
            string folderName = Path.GetFileName(relative.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (relative.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                return 0;
            if (!String.IsNullOrEmpty(folderName) && folderName.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                return 1;
            return 2;
        }

        private void MoveRelativeFolderSuggestionSelection(int direction)
        {
            if (_relativeFolderSuggestionList == null || _relativeFolderSuggestionList.Items.Count == 0)
                return;
            int index = _relativeFolderSuggestionList.SelectedIndex;
            if (index < 0)
                index = direction > 0 ? 0 : _relativeFolderSuggestionList.Items.Count - 1;
            else
                index = Math.Max(0, Math.Min(_relativeFolderSuggestionList.Items.Count - 1, index + direction));
            _relativeFolderSuggestionList.SelectedIndex = index;
            _relativeFolderSuggestionList.ScrollIntoView(_relativeFolderSuggestionList.SelectedItem);
        }

        private void NavigateToRelativeSuggestionFromMouse(object sender, MouseButtonEventArgs e)
        {
            ListBoxItem item = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
            if (item == null)
                return;
            if (_relativeFolderSuggestionList != null)
                _relativeFolderSuggestionList.SelectedItem = item.Content;
            e.Handled = true;
            NavigateToSelectedRelativeSuggestion();
        }

        private bool NavigateToSelectedRelativeSuggestion()
        {
            if (!IsRelativeFolderSuggestionPopupOpen())
                return false;
            object selected = _relativeFolderSuggestionList.SelectedItem;
            if (selected == null && _relativeFolderSuggestionList.Items.Count > 0)
                selected = _relativeFolderSuggestionList.Items[0];
            string relative = Convert.ToString(selected);
            if (String.IsNullOrWhiteSpace(relative))
                return false;

            if (_relativeFolderBox != null)
            {
                _suppressRelativeFolderSuggestions = true;
                try
                {
                    _relativeFolderBox.Tag = null;
                    _relativeFolderBox.Foreground = Brush("Text");
                    _relativeFolderBox.Text = relative;
                    _relativeFolderBox.CaretIndex = _relativeFolderBox.Text.Length;
                }
                finally
                {
                    _suppressRelativeFolderSuggestions = false;
                }
            }

            CloseRelativeFolderSuggestions();
            NavigateToRelativePath(relative);
            return true;
        }

        private void CloseRelativeFolderSuggestions()
        {
            if (_relativeFolderSuggestionPopup != null)
                _relativeFolderSuggestionPopup.IsOpen = false;
            if (_relativeFolderSuggestionList != null)
                _relativeFolderSuggestionList.Items.Clear();
        }

        private static T FindAncestor<T>(DependencyObject source) where T : DependencyObject
        {
            while (source != null)
            {
                T typed = source as T;
                if (typed != null)
                    return typed;
                source = VisualTreeHelper.GetParent(source);
            }
            return null;
        }

        private static bool HasLibrarySubfolders(string root)
        {
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return false;

            try
            {
                return Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).Any();
            }
            catch
            {
                try
                {
                    return Directory.GetDirectories(root).Length > 0;
                }
                catch
                {
                    return false;
                }
            }
        }

        private void UpdateSubfolderNavigationBar()
        {
            bool visible = _currentSession != null &&
                !_currentSession.IsClipManager &&
                Directory.Exists(_currentSession.AudioFolder) &&
                HasLibrarySubfolders(_currentSession.AudioFolder);
            Visibility visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (_subfolderNavigationBar != null)
                _subfolderNavigationBar.Visibility = visibility;
            if (_relativeFolderText != null)
                _relativeFolderText.Visibility = visibility;
            if (_relativeFolderBox != null)
                _relativeFolderBox.Visibility = visibility;
            if (_relativeFolderGoButton != null)
                _relativeFolderGoButton.Visibility = visibility;
            if (_childFolderButton != null)
                _childFolderButton.Visibility = visibility;
            if (!visible)
            {
                CloseRelativeFolderSuggestions();
                return;
            }

            string current = CurrentAudioFolder(_currentSession);
            string label = Path.GetFileName(current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (String.IsNullOrWhiteSpace(label))
                label = "라이브러리";
            string relative = NormalizeStoredRelativePath(_currentSession.CurrentRelativePath);
            if (_relativeFolderText != null)
            {
                _relativeFolderText.Text = label;
                _relativeFolderText.ToolTip = current;
            }
            if (_relativeFolderBox != null && !_relativeFolderBox.IsKeyboardFocusWithin)
                SetRelativeFolderPlaceholder();
            if (_childFolderButton != null)
                _childFolderButton.IsEnabled = Directory.GetDirectories(current).Length > 0 || !String.IsNullOrEmpty(relative);
        }

        private void ShowChildFolderMenu(object sender, RoutedEventArgs e)
        {
            if (_currentSession == null || _childFolderButton == null)
                return;
            string current = CurrentAudioFolder(_currentSession);
            ContextMenu menu = new ContextMenu();
            string currentRelative = NormalizeStoredRelativePath(_currentSession.CurrentRelativePath);
            if (!String.IsNullOrEmpty(currentRelative))
            {
                MenuItem root = new MenuItem();
                root.Header = "라이브러리 루트";
                root.Tag = "";
                root.Click += delegate { NavigateToRelativePath(Convert.ToString(root.Tag)); };
                menu.Items.Add(root);
                menu.Items.Add(new Separator());
            }

            foreach (string dir in Directory.GetDirectories(current).OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
            {
                string relative = RelativePathFromRoot(dir);
                MenuItem item = new MenuItem();
                item.Header = Path.GetFileName(dir);
                item.Tag = relative;
                item.Click += delegate (object itemSender, RoutedEventArgs itemArgs)
                {
                    MenuItem clicked = itemSender as MenuItem;
                    NavigateToRelativePath(clicked == null ? "" : Convert.ToString(clicked.Tag));
                };
                menu.Items.Add(item);
            }

            if (menu.Items.Count == 0)
            {
                MenuItem empty = new MenuItem();
                empty.Header = "하위 폴더 없음";
                empty.IsEnabled = false;
                menu.Items.Add(empty);
            }

            StyleAppContextMenuItems(menu);
            menu.PlacementTarget = _childFolderButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void NavigateToTypedRelativePath()
        {
            if (_relativeFolderBox == null || IsRelativeFolderPlaceholder())
                return;
            NavigateToRelativePath(_relativeFolderBox.Text);
        }

        private void NavigateToRelativePath(string relativePath)
        {
            if (_currentSession == null)
                return;
            CloseRelativeFolderSuggestions();
            if (HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 다른 폴더로 이동해주세요.");
                return;
            }

            string full;
            string normalized;
            if (!TryResolveLibraryRelativePath(_currentSession.AudioFolder, relativePath, true, out full, out normalized))
            {
                AppDialog.ShowNotice(this, "경로 확인", "라이브러리 루트 안에 있는 하위 경로만 이동할 수 있습니다.");
                UpdateSubfolderNavigationBar();
                return;
            }

            _currentSession.CurrentRelativePath = normalized;
            _currentSession.ActiveGroup = "전체";
            _activeGroup = "전체";
            _audioFolder = full;
            StopSelectionPlayback(true);
            _currentEntry = null;
            _currentData = null;
            SetEditorEnabled(false);
            if (_editorTitle != null)
                _editorTitle.Text = "클립을 선택하세요";
            if (_editorMeta != null)
                _editorMeta.Text = "";
            UpdateActiveSessionView();
        }

        private string CurrentAudioFolder(LibrarySession session)
        {
            if (session == null || session.IsClipManager)
                return session == null ? "" : session.AudioFolder;
            string full;
            string normalized;
            if (TryResolveLibraryRelativePath(session.AudioFolder, session.CurrentRelativePath, true, out full, out normalized))
            {
                session.CurrentRelativePath = normalized;
                return full;
            }
            session.CurrentRelativePath = "";
            return session.AudioFolder;
        }

        private string CurrentLibraryRootFolder()
        {
            if (_currentSession != null && !String.IsNullOrEmpty(_currentSession.AudioFolder))
                return _currentSession.AudioFolder;
            return _audioFolder;
        }

        private string RelativePathFromRoot(string fullPath)
        {
            if (_currentSession == null)
                return "";
            string root = Path.GetFullPath(_currentSession.AudioFolder);
            string full = Path.GetFullPath(fullPath);
            string relative = MakeRelativePath(root, full);
            return NormalizeStoredRelativePath(relative);
        }

        private static string NormalizeStoredRelativePath(string relativePath)
        {
            if (String.IsNullOrWhiteSpace(relativePath) || relativePath == ".")
                return "";
            return relativePath.Trim().Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar).Trim(Path.DirectorySeparatorChar);
        }

        private static bool TryResolveLibraryRelativePath(string root, string relativePath, bool requireExists, out string fullPath, out string normalizedRelative)
        {
            fullPath = "";
            normalizedRelative = "";
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return false;

            string rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string typed = relativePath == null ? "" : relativePath.Trim();
            if (String.IsNullOrEmpty(typed) || typed == ".")
            {
                fullPath = rootFull;
                return true;
            }
            if (Path.IsPathRooted(typed))
                return false;

            string[] parts = typed.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Any(part => part == ".."))
                return false;

            string combined = Path.GetFullPath(Path.Combine(rootFull, Path.Combine(parts)));
            if (!IsPathInsideOrEqual(rootFull, combined))
                return false;
            if (requireExists && !Directory.Exists(combined))
                return false;

            string relative = MakeRelativePath(rootFull, combined);
            normalizedRelative = NormalizeStoredRelativePath(relative);
            fullPath = combined;
            return true;
        }

        private static string MakeRelativePath(string rootFull, string candidateFull)
        {
            string root = EnsureTrailingDirectorySeparator(Path.GetFullPath(rootFull));
            string candidate = Path.GetFullPath(candidateFull);
            Uri rootUri = new Uri(root);
            Uri candidateUri = new Uri(candidate);
            string relative = Uri.UnescapeDataString(rootUri.MakeRelativeUri(candidateUri).ToString());
            return relative.Replace('/', Path.DirectorySeparatorChar);
        }

        private static string EnsureTrailingDirectorySeparator(string path)
        {
            if (String.IsNullOrEmpty(path))
                return path;
            if (path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal) ||
                path.EndsWith(Path.AltDirectorySeparatorChar.ToString(), StringComparison.Ordinal))
                return path;
            return path + Path.DirectorySeparatorChar;
        }

        private static bool IsPathInsideOrEqual(string rootFull, string candidateFull)
        {
            string root = Path.GetFullPath(rootFull).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string candidate = Path.GetFullPath(candidateFull).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (String.Equals(root, candidate, StringComparison.OrdinalIgnoreCase))
                return true;
            string rootWithSlash = root + Path.DirectorySeparatorChar;
            return candidate.StartsWith(rootWithSlash, StringComparison.OrdinalIgnoreCase);
        }

        private DataTemplate CreatePlayGlyphCellTemplate()
        {
            FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding("PlayGlyph"));
            text.SetValue(TextBlock.ForegroundProperty, Brush("Accent"));
            text.SetValue(TextBlock.FontSizeProperty, 13.0);
            text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(TextBlock.MarginProperty, new Thickness(16, 0, 0, 0));

            DataTemplate template = new DataTemplate();
            template.VisualTree = text;
            return template;
        }

        private DataTemplate CreateClipSelectionCellTemplate()
        {
            FrameworkElementFactory host = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory check = new FrameworkElementFactory(typeof(CheckBox));
            check.SetValue(FrameworkElement.WidthProperty, 20.0);
            check.SetValue(FrameworkElement.HeightProperty, 20.0);
            check.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            check.SetValue(Control.ToolTipProperty, "일괄 삭제 선택");
            check.SetValue(Control.CursorProperty, Cursors.Hand);
            check.SetValue(FrameworkElement.StyleProperty, ClipSelectionCheckBoxStyle());
            check.SetValue(UIElement.FocusableProperty, false);
            check.SetBinding(ToggleButton.IsCheckedProperty, new Binding("IsMarked") { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            check.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(ClipSelectionCheckPreviewMouseLeftButtonDown));
            check.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(ClipSelectionCheckChanged));
            check.AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(ClipSelectionCheckChanged));
            host.AppendChild(check);

            DataTemplate template = new DataTemplate();
            template.VisualTree = host;
            return template;
        }

        private Style ClipSelectionCheckBoxStyle()
        {
            Style style = new Style(typeof(CheckBox));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brush("Muted")));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Brush("Accent")));
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
            style.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));

            FrameworkElementFactory box = new FrameworkElementFactory(typeof(Border));
            box.Name = "box";
            box.SetValue(FrameworkElement.WidthProperty, 18.0);
            box.SetValue(FrameworkElement.HeightProperty, 18.0);
            box.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            box.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
            box.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            box.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });

            FrameworkElementFactory mark = new FrameworkElementFactory(typeof(TextBlock));
            mark.Name = "mark";
            mark.SetValue(TextBlock.TextProperty, "✓");
            mark.SetValue(TextBlock.FontSizeProperty, 12.0);
            mark.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
            mark.SetValue(TextBlock.ForegroundProperty, Brush("Accent"));
            mark.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            mark.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            mark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            box.AppendChild(mark);

            ControlTemplate template = new ControlTemplate(typeof(CheckBox));
            template.VisualTree = box;

            Trigger active = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            active.Setters.Add(new Setter(Border.BackgroundProperty, Brush("AccentSurface"), "box"));
            active.Setters.Add(new Setter(Border.BorderBrushProperty, Brush("Accent"), "box"));
            active.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "mark"));
            template.Triggers.Add(active);

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BorderBrushProperty, Brush("Accent"), "box"));
            template.Triggers.Add(hover);

            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private Border BuildClipSelectionBar()
        {
            Border bar = new Border();
            bar.Background = Brush("Surface2");
            bar.BorderBrush = Brush("Accent");
            bar.BorderThickness = new Thickness(1);
            bar.CornerRadius = new CornerRadius(8);
            bar.Padding = new Thickness(14, 8, 14, 8);
            bar.Margin = new Thickness(12, 6, 12, 10);
            bar.Visibility = Visibility.Collapsed;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Horizontal;
            left.VerticalAlignment = VerticalAlignment.Center;
            _clipSelectionCountText = Text("선택 0개", 12.5, FontWeights.SemiBold, "Text");
            left.Children.Add(_clipSelectionCountText);
            TextBlock hint = Text("선택한 내보낸 클립을 한 번에 관리합니다.", 12, FontWeights.Normal, "Muted");
            hint.Margin = new Thickness(12, 1, 0, 0);
            left.Children.Add(hint);
            grid.Children.Add(left);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            Button selectAll = Button("모두 선택");
            selectAll.MinWidth = 86;
            selectAll.Margin = new Thickness(0, 0, 8, 0);
            selectAll.Click += delegate { SelectAllVisibleClipFiles(); };
            Button clear = Button("선택 해제");
            clear.MinWidth = 86;
            clear.Margin = new Thickness(0, 0, 8, 0);
            clear.Click += delegate { ClearMarkedClipFiles(); };
            _clipSelectionDeleteButton = Button("삭제하기");
            _clipSelectionDeleteButton.MinWidth = 82;
            _clipSelectionDeleteButton.Background = Brush("Accent");
            _clipSelectionDeleteButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _clipSelectionDeleteButton.Click += delegate { DeleteMarkedClipFiles(true); };
            buttons.Children.Add(selectAll);
            buttons.Children.Add(clear);
            buttons.Children.Add(_clipSelectionDeleteButton);
            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);

            bar.Child = grid;
            return bar;
        }

        private GridSplitter CreateColumnSplitter()
        {
            GridSplitter splitter = new GridSplitter();
            splitter.Width = 10;
            splitter.HorizontalAlignment = HorizontalAlignment.Stretch;
            splitter.VerticalAlignment = VerticalAlignment.Stretch;
            splitter.Background = Brushes.Transparent;
            splitter.Template = CreateSplitterTemplate(true);
            splitter.ResizeDirection = GridResizeDirection.Columns;
            splitter.ResizeBehavior = GridResizeBehavior.PreviousAndNext;
            splitter.ShowsPreview = true;
            splitter.Cursor = Cursors.SizeWE;
            splitter.LostMouseCapture += delegate { ApplyResizeLimits(); };
            splitter.MouseLeftButtonUp += delegate { ApplyResizeLimits(); };
            splitter.ToolTip = "좌우 영역 크기 조절";
            return splitter;
        }

        private GridSplitter CreateRowSplitter()
        {
            GridSplitter splitter = new GridSplitter();
            splitter.Height = 10;
            splitter.HorizontalAlignment = HorizontalAlignment.Stretch;
            splitter.VerticalAlignment = VerticalAlignment.Stretch;
            splitter.Background = Brushes.Transparent;
            splitter.Template = CreateSplitterTemplate(false);
            splitter.ResizeDirection = GridResizeDirection.Rows;
            splitter.ResizeBehavior = GridResizeBehavior.PreviousAndNext;
            splitter.ShowsPreview = true;
            splitter.Cursor = Cursors.SizeNS;
            splitter.LostMouseCapture += delegate { ApplyResizeLimits(); };
            splitter.MouseLeftButtonUp += delegate { ApplyResizeLimits(); };
            splitter.ToolTip = "목록/파형 영역 크기 조절";
            return splitter;
        }

        private ControlTemplate CreateSplitterTemplate(bool vertical)
        {
            ControlTemplate template = new ControlTemplate(typeof(GridSplitter));

            FrameworkElementFactory root = new FrameworkElementFactory(typeof(Grid));
            root.SetValue(Panel.BackgroundProperty, new SolidColorBrush(Color.FromArgb(1, 255, 255, 255)));
            root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory line = new FrameworkElementFactory(typeof(Border));
            line.Name = "Line";
            line.SetValue(Border.BackgroundProperty, SplitterBrush(118, Theme.Line));
            line.SetValue(Border.CornerRadiusProperty, new CornerRadius(1));
            line.SetValue(FrameworkElement.HorizontalAlignmentProperty, vertical ? HorizontalAlignment.Center : HorizontalAlignment.Stretch);
            line.SetValue(FrameworkElement.VerticalAlignmentProperty, vertical ? VerticalAlignment.Stretch : VerticalAlignment.Center);
            line.SetValue(FrameworkElement.MarginProperty, vertical ? new Thickness(0, 6, 0, 6) : new Thickness(6, 0, 6, 0));
            if (vertical)
                line.SetValue(FrameworkElement.WidthProperty, 1.0);
            else
                line.SetValue(FrameworkElement.HeightProperty, 1.0);
            root.AppendChild(line);

            FrameworkElementFactory handle = new FrameworkElementFactory(typeof(Border));
            handle.Name = "Handle";
            handle.SetValue(Border.BackgroundProperty, SplitterBrush(210, Theme.Surface3));
            handle.SetValue(Border.BorderBrushProperty, SplitterBrush(190, Theme.Line));
            handle.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            handle.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            handle.SetValue(UIElement.OpacityProperty, 0.9);
            handle.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            handle.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            if (vertical)
            {
                handle.SetValue(FrameworkElement.WidthProperty, 5.0);
                handle.SetValue(FrameworkElement.HeightProperty, 58.0);
            }
            else
            {
                handle.SetValue(FrameworkElement.WidthProperty, 58.0);
                handle.SetValue(FrameworkElement.HeightProperty, 5.0);
            }
            root.AppendChild(handle);

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            Setter hoverLine = new Setter(Border.BackgroundProperty, SplitterBrush(150, Theme.Accent));
            hoverLine.TargetName = "Line";
            hover.Setters.Add(hoverLine);
            Setter hoverHandle = new Setter(Border.BackgroundProperty, SplitterBrush(235, Theme.Surface3));
            hoverHandle.TargetName = "Handle";
            hover.Setters.Add(hoverHandle);
            Setter hoverBorder = new Setter(Border.BorderBrushProperty, SplitterBrush(220, Theme.Accent));
            hoverBorder.TargetName = "Handle";
            hover.Setters.Add(hoverBorder);
            template.Triggers.Add(hover);

            Trigger active = new Trigger { Property = UIElement.IsMouseCaptureWithinProperty, Value = true };
            Setter activeLine = new Setter(Border.BackgroundProperty, SplitterBrush(220, Theme.Accent));
            activeLine.TargetName = "Line";
            active.Setters.Add(activeLine);
            Setter activeHandle = new Setter(Border.BackgroundProperty, SplitterBrush(230, Theme.Accent));
            activeHandle.TargetName = "Handle";
            active.Setters.Add(activeHandle);
            Setter activeBorder = new Setter(Border.BorderBrushProperty, SplitterBrush(255, Theme.Accent));
            activeBorder.TargetName = "Handle";
            active.Setters.Add(activeBorder);
            template.Triggers.Add(active);

            template.VisualTree = root;
            return template;
        }

        private static Brush SplitterBrush(byte alpha, Color color)
        {
            return new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
        }

        private void ShowSortMenu(object sender, RoutedEventArgs e)
        {
            if (_sortButton == null)
                return;

            ContextMenu menu = BuildSortMenu();
            menu.PlacementTarget = _sortButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void ShowSortDirectionMenu(object sender, RoutedEventArgs e)
        {
            if (_sortDirectionButton == null)
                return;

            ContextMenu menu = BuildSortDirectionMenu();
            menu.PlacementTarget = _sortDirectionButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void ShowSettingsMenu(object sender, RoutedEventArgs e)
        {
            if (_settingsButton == null)
                return;

            ContextMenu menu = BuildSettingsMenu();
            menu.PlacementTarget = _settingsButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private ContextMenu BuildSettingsMenu()
        {
            ContextMenu menu = CreateAppContextMenu();
            MenuItem loadTxt = new MenuItem { Header = "대사 TXT 불러오기" };
            loadTxt.IsEnabled = CanUseTextFileMenu();
            loadTxt.Click += delegate { LoadTextFileForCurrentLibrary(); };
            menu.Items.Add(loadTxt);

            MenuItem clearTxt = new MenuItem { Header = "대사 TXT 연결 해제" };
            clearTxt.IsEnabled = CanUseTextFileMenu() && !String.IsNullOrEmpty(_txtPath);
            clearTxt.Click += delegate { ClearTextFileForCurrentLibrary(); };
            menu.Items.Add(clearTxt);

            if (IsClipManagerMode())
            {
                menu.Items.Add(new Separator());

                MenuItem openExportedClipFolder = new MenuItem { Header = "내보낸 클립 폴더 열기" };
                openExportedClipFolder.Click += delegate { OpenExportedClipFolderInExplorer(); };
                menu.Items.Add(openExportedClipFolder);
            }

            menu.Items.Add(new Separator());

            MenuItem settings = new MenuItem { Header = "설정" };
            settings.Click += delegate { ShowSettingsDialog(); };
            menu.Items.Add(settings);
            StyleAppContextMenuItems(menu);
            return menu;
        }

        private ContextMenu CreateAppContextMenu()
        {
            ContextMenu menu = new ContextMenu();
            menu.Background = Brush("Surface2");
            menu.Foreground = Brush("Text");
            menu.BorderBrush = Brush("Line");
            menu.BorderThickness = new Thickness(1);
            menu.Padding = new Thickness(6);
            menu.Resources[typeof(MenuItem)] = AppMenuItemStyle();
            menu.Resources[typeof(Separator)] = AppMenuSeparatorStyle();

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.PaddingProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory items = new FrameworkElementFactory(typeof(StackPanel));
            items.SetValue(Panel.IsItemsHostProperty, true);
            border.AppendChild(items);

            menu.Template = new ControlTemplate(typeof(ContextMenu)) { VisualTree = border };
            return menu;
        }

        private Style AppMenuItemStyle()
        {
            Style style = new Style(typeof(MenuItem));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Brush("Text")));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(14, 8, 18, 8)));
            style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
            style.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            style.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "itemBorder";
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.MinWidthProperty, 170.0);

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetBinding(ContentPresenter.ContentProperty, new Binding("Header") { RelativeSource = RelativeSource.TemplatedParent });
            presenter.SetBinding(ContentPresenter.MarginProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            ControlTemplate template = new ControlTemplate(typeof(MenuItem));
            template.VisualTree = border;

            Trigger highlighted = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
            highlighted.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface3"), "itemBorder"));
            template.Triggers.Add(highlighted);

            Trigger disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "itemBorder"));
            template.Triggers.Add(disabled);

            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private Style AppMenuSeparatorStyle()
        {
            Style style = new Style(typeof(Separator));
            FrameworkElementFactory line = new FrameworkElementFactory(typeof(Border));
            line.SetValue(Border.HeightProperty, 1.0);
            line.SetValue(Border.MarginProperty, new Thickness(8, 5, 8, 5));
            line.SetValue(Border.BackgroundProperty, Brush("Line"));
            style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = line }));
            return style;
        }

        private void StyleAppContextMenuItems(ContextMenu menu)
        {
            if (menu == null)
                return;

            foreach (MenuItem item in menu.Items.OfType<MenuItem>())
            {
                item.Padding = new Thickness(14, 8, 18, 8);
                item.FontSize = 13.0;
                item.FontWeight = FontWeights.SemiBold;
                item.Foreground = Brush("Text");
                item.Background = Brushes.Transparent;
            }
        }

        private bool CanUseTextFileMenu()
        {
            return !IsClipManagerMode() &&
                IsCurrentSessionReady() &&
                !String.IsNullOrEmpty(_audioFolder) &&
                Directory.Exists(_audioFolder);
        }

        private void OpenExportedClipFolderInExplorer()
        {
            try
            {
                EnsureExportPathAvailable(true);
                string root = WavFile.GetVoiceClipsRootDirectory();
                Directory.CreateDirectory(root);

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = root;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                AppDialog.ShowNotice(this, "폴더 열기 실패", "내보낸 클립 폴더를 파일 탐색기로 열 수 없습니다.\n\n" + ex.Message);
            }
        }

        private void LoadTextFileForCurrentLibrary()
        {
            if (HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 TXT를 바꿔주세요.");
                return;
            }

            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "TXT 파일|*.txt|모든 파일|*.*";
            dialog.InitialDirectory = Directory.Exists(_audioFolder)
                ? _audioFolder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("TXT 파일 선택", "OpenFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted != true)
                return;

            _txtPath = dialog.FileName;
            if (_currentSession != null)
                _currentSession.TxtPath = _txtPath;
            if (IsCurrentSessionReady())
                LoadEntries();
            UpdateLibrarySetupState();
            RenderLibraryTabs();
            if (Directory.Exists(_audioFolder))
                RecentLibraryStore.Save(CurrentLibraryRootFolder(), _txtPath);
        }

        private void ClearTextFileForCurrentLibrary()
        {
            if (HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 TXT 연결을 해제해주세요.");
                return;
            }

            _txtPath = "";
            if (_currentSession != null)
                _currentSession.TxtPath = "";
            if (IsCurrentSessionReady())
                LoadEntries();
            UpdateLibrarySetupState();
            RenderLibraryTabs();
            if (Directory.Exists(_audioFolder))
                RecentLibraryStore.Save(CurrentLibraryRootFolder(), "");
        }

        private void ShowSettingsDialog()
        {
            if (_rootLayout == null)
                return;
            if (_settingsOverlay != null)
                return;

            ApplySettingsOverlayBlur(true);

            Grid overlay = new Grid();
            overlay.Background = new SolidColorBrush(Color.FromArgb(174, 0, 0, 0));
            overlay.Cursor = Cursors.Arrow;
            overlay.MouseLeftButtonDown += delegate { CloseSettingsOverlay(); };
            Grid.SetRowSpan(overlay, Math.Max(1, _rootLayout.RowDefinitions.Count));
            Panel.SetZIndex(overlay, 1000);

            Grid host = new Grid();
            host.HorizontalAlignment = HorizontalAlignment.Center;
            host.VerticalAlignment = VerticalAlignment.Center;
            host.Margin = new Thickness(36);
            host.MaxWidth = 820;
            host.MaxHeight = 620;
            host.MouseLeftButtonDown += delegate (object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            _settingsOverlayHost = host;

            FrameworkElement content = BuildSettingsContent(null) as FrameworkElement;
            if (content != null)
            {
                content.Width = 760;
                content.Height = 560;
                content.MaxWidth = 760;
                content.MaxHeight = 560;
                content.HorizontalAlignment = HorizontalAlignment.Center;
                content.VerticalAlignment = VerticalAlignment.Center;
                host.Children.Add(content);
            }

            Button close = Button("×");
            close.Width = 36;
            close.Height = 36;
            close.MinHeight = 36;
            close.Padding = new Thickness(0);
            close.FontSize = 17;
            close.FontWeight = FontWeights.Bold;
            close.ToolTip = "설정 닫기";
            close.Style = RoundCloseButtonStyle();
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.VerticalAlignment = VerticalAlignment.Top;
            close.Margin = new Thickness(0, -16, -16, 0);
            close.Click += delegate
            {
                CloseSettingsOverlay();
            };
            host.Children.Add(close);

            overlay.Children.Add(host);
            _settingsOverlay = overlay;
            _rootLayout.Children.Add(overlay);
        }

        public void ShowAppNotice(string title, string message)
        {
            DispatcherFrame frame = new DispatcherFrame();
            FrameworkElement content = AppDialog.BuildContent(
                title,
                message,
                null,
                delegate
                {
                    CloseActiveIntegratedModal();
                    frame.Continue = false;
                },
                "확인",
                null);
            content.Unloaded += delegate { frame.Continue = false; };
            ShowBestIntegratedModalContent(content, false);
            Dispatcher.PushFrame(frame);
        }

        public bool ShowAppConfirm(string title, string message, string yesText, string noText)
        {
            bool accepted = false;
            DispatcherFrame frame = new DispatcherFrame();
            FrameworkElement content = AppDialog.BuildContent(
                title,
                message,
                delegate
                {
                    accepted = true;
                    CloseActiveIntegratedModal();
                    frame.Continue = false;
                },
                delegate
                {
                    CloseActiveIntegratedModal();
                    frame.Continue = false;
                },
                String.IsNullOrWhiteSpace(yesText) ? "예" : yesText,
                String.IsNullOrWhiteSpace(noText) ? "아니요" : noText);
            content.Unloaded += delegate { frame.Continue = false; };
            ShowBestIntegratedModalContent(content, false);
            Dispatcher.PushFrame(frame);
            return accepted;
        }

        private void ShowBestIntegratedModalContent(FrameworkElement content, bool closeOnOutside)
        {
            if (_settingsOverlay != null)
                ShowSettingsModalContent(content);
            else
                ShowAppModalContent(content, closeOnOutside);
        }

        private void CloseActiveIntegratedModal()
        {
            if (_settingsModalOverlay != null)
                CloseSettingsModalContent();
            else
                CloseAppModalContent();
        }

        private void ShowAppModalContent(FrameworkElement content)
        {
            ShowAppModalContent(content, false);
        }

        private void ShowAppModalContent(FrameworkElement content, bool closeOnOutside)
        {
            if (_rootLayout == null || content == null)
                return;

            CloseAppModalContent();
            ApplyAppModalBlur(true);

            Grid overlay = new Grid();
            overlay.Background = new SolidColorBrush(Color.FromArgb(174, 0, 0, 0));
            overlay.MouseLeftButtonDown += delegate (object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (closeOnOutside)
                    CloseAppModalContent();
            };
            Grid.SetRowSpan(overlay, Math.Max(1, _rootLayout.RowDefinitions.Count));
            Panel.SetZIndex(overlay, 1200);

            Grid host = new Grid();
            host.HorizontalAlignment = HorizontalAlignment.Center;
            host.VerticalAlignment = VerticalAlignment.Center;
            host.Margin = new Thickness(36);
            host.MaxWidth = 840;
            host.MaxHeight = 680;
            host.MouseLeftButtonDown += delegate (object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };

            content.HorizontalAlignment = HorizontalAlignment.Center;
            content.VerticalAlignment = VerticalAlignment.Center;
            content.MaxWidth = 820;
            content.MaxHeight = 660;
            host.Children.Add(content);

            overlay.Children.Add(host);
            _appModalHost = host;
            _appModalOverlay = overlay;
            _rootLayout.Children.Add(overlay);
        }

        private void CloseAppModalContent()
        {
            if (_appModalOverlay == null)
                return;

            FrameworkElement overlay = _appModalOverlay;
            _appModalOverlay = null;
            _appModalHost = null;
            if (_rootLayout != null)
                _rootLayout.Children.Remove(overlay);
            ApplyAppModalBlur(false);
        }

        private void ApplyAppModalBlur(bool active)
        {
            if (_rootLayout == null)
                return;

            if (active)
            {
                _appModalPreviousEffects.Clear();
                foreach (UIElement child in _rootLayout.Children.OfType<UIElement>().ToList())
                {
                    if (Object.ReferenceEquals(child, _appModalOverlay))
                        continue;
                    _appModalPreviousEffects[child] = child.Effect;
                    child.Effect = new BlurEffect { Radius = 7 };
                }
                return;
            }

            foreach (KeyValuePair<UIElement, Effect> item in _appModalPreviousEffects.ToList())
                item.Key.Effect = item.Value;
            _appModalPreviousEffects.Clear();
        }

        private Style RoundCloseButtonStyle()
        {
            Style style = new Style(typeof(Button), (Style)Application.Current.Resources[typeof(Button)]);
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface2")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brush("Line")));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Brush("Text")));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(18));
            border.SetValue(Border.SnapsToDevicePixelsProperty, true);
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            ControlTemplate template = new ControlTemplate(typeof(Button));
            template.VisualTree = border;
            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BorderBrushProperty, Brush("Accent"), "border"));
            hover.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface3"), "border"));
            template.Triggers.Add(hover);
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private void CloseSettingsOverlay()
        {
            if (_settingsOverlay == null)
                return;

            CloseSettingsModalContent();
            FrameworkElement overlay = _settingsOverlay;
            _settingsOverlay = null;
            _settingsOverlayHost = null;
            if (_rootLayout != null)
                _rootLayout.Children.Remove(overlay);
            ApplySettingsOverlayBlur(false);
        }

        private void ApplySettingsOverlayBlur(bool active)
        {
            if (_rootLayout == null)
                return;

            if (active)
            {
                _settingsOverlayPreviousEffects.Clear();
                foreach (UIElement child in _rootLayout.Children.OfType<UIElement>().ToList())
                {
                    if (Object.ReferenceEquals(child, _settingsOverlay))
                        continue;
                    _settingsOverlayPreviousEffects[child] = child.Effect;
                    child.Effect = new BlurEffect { Radius = 7 };
                }
                return;
            }

            foreach (KeyValuePair<UIElement, Effect> item in _settingsOverlayPreviousEffects.ToList())
                item.Key.Effect = item.Value;
            _settingsOverlayPreviousEffects.Clear();
        }

        private void ShowSettingsModalContent(FrameworkElement content)
        {
            if (_settingsOverlay == null || content == null)
                return;
            CloseSettingsModalContent();

            Grid overlay = _settingsOverlay as Grid;
            if (overlay == null)
                return;

            ApplySettingsModalBlur(true);

            Grid modal = new Grid();
            modal.Background = new SolidColorBrush(Color.FromArgb(132, 0, 0, 0));
            modal.MouseLeftButtonDown += delegate (object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            Panel.SetZIndex(modal, 1100);

            content.HorizontalAlignment = HorizontalAlignment.Center;
            content.VerticalAlignment = VerticalAlignment.Center;
            content.Margin = new Thickness(36);
            content.MaxWidth = 760;
            content.MouseLeftButtonDown += delegate (object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            modal.Children.Add(content);

            _settingsModalOverlay = modal;
            overlay.Children.Add(modal);
        }

        private void CloseSettingsModalContent()
        {
            if (_settingsModalOverlay == null)
                return;

            FrameworkElement modal = _settingsModalOverlay;
            _settingsModalOverlay = null;
            Panel parent = modal.Parent as Panel;
            if (parent != null)
                parent.Children.Remove(modal);
            ApplySettingsModalBlur(false);
        }

        private bool CanUseIntegratedSettingsModal(Window owner)
        {
            return owner == null && _settingsOverlay != null;
        }

        private void ApplySettingsModalBlur(bool active)
        {
            if (_settingsOverlayHost == null)
                return;

            if (active)
            {
                _settingsModalPreviousEffects.Clear();
                _settingsModalPreviousEffects[_settingsOverlayHost] = _settingsOverlayHost.Effect;
                _settingsOverlayHost.Effect = new BlurEffect { Radius = 5 };
                return;
            }

            foreach (KeyValuePair<UIElement, Effect> item in _settingsModalPreviousEffects.ToList())
                item.Key.Effect = item.Value;
            _settingsModalPreviousEffects.Clear();
        }

        private class SettingOption
        {
            public string Label;
            public string Value;

            public SettingOption(string label, string value)
            {
                Label = label;
                Value = value;
            }
        }

        private UIElement BuildSettingsContent(Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel tabs = new StackPanel();
            tabs.Orientation = Orientation.Horizontal;
            Button generalTab = SettingsTabButton("일반");
            Button categoryTab = SettingsTabButton("분류");
            Button resetTab = SettingsTabButton("초기화");
            tabs.Children.Add(generalTab);
            tabs.Children.Add(categoryTab);
            tabs.Children.Add(resetTab);
            root.Children.Add(tabs);

            Border contentFrame = new Border();
            contentFrame.Margin = new Thickness(0, 14, 0, 0);
            Grid.SetRow(contentFrame, 1);
            root.Children.Add(contentFrame);

            Action<string> switchTab = null;
            switchTab = delegate (string key)
            {
                bool showGeneral = key == "general";
                bool showCategory = key == "category";
                bool showReset = key == "reset";
                SetSettingsTabState(generalTab, showGeneral);
                SetSettingsTabState(categoryTab, showCategory);
                SetSettingsTabState(resetTab, showReset);
                if (showReset)
                    contentFrame.Child = BuildResetSettingsPanel(dialog);
                else if (showCategory)
                    contentFrame.Child = BuildCategorySettingsContent(CloneCategoryRules(), dialog);
                else
                    contentFrame.Child = BuildGeneralSettingsPanel(dialog);
            };

            generalTab.Click += delegate { switchTab("general"); };
            categoryTab.Click += delegate { switchTab("category"); };
            resetTab.Click += delegate { switchTab("reset"); };
            switchTab("general");

            Button close = Button("닫기");
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.MinWidth = 82;
            close.Margin = new Thickness(0, 14, 0, 0);
            close.Click += delegate
            {
                if (dialog != null)
                    dialog.Close();
                else
                    CloseSettingsOverlay();
            };
            Grid.SetRow(close, 2);
            root.Children.Add(close);

            shell.Child = root;
            return shell;
        }

        private Button SettingsTabButton(string text)
        {
            Button button = Button(text);
            button.MinWidth = 104;
            button.Height = 42;
            button.FontSize = 13.5;
            button.Margin = new Thickness(0, 0, 10, 0);
            return button;
        }

        private void SetSettingsTabState(Button button, bool active)
        {
            if (button == null)
                return;
            button.Background = active ? Brush("Accent") : Brush("Surface2");
            button.BorderBrush = active ? Brush("Accent") : Brush("Line");
            button.Foreground = active ? new SolidColorBrush(Color.FromRgb(8, 16, 14)) : Brush("Text");
        }

        private Button SettingsSubTabButton(string text)
        {
            Button button = Button(text);
            button.MinWidth = 72;
            button.Height = 32;
            button.MinHeight = 32;
            button.FontSize = 12.0;
            button.Padding = new Thickness(11, 5, 11, 5);
            button.Margin = new Thickness(0, 0, 6, 0);
            return button;
        }

        private void SetSettingsSubTabState(Button button, bool active)
        {
            if (button == null)
                return;
            button.Background = active ? Brush("Surface3") : Brush("Surface");
            button.BorderBrush = active ? Brush("Accent") : Brush("Line");
            button.Foreground = active ? Brush("Accent") : Brush("Muted");
        }

        private UIElement BuildGeneralSettingsPanel(Window dialog)
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border subNav = new Border();
            subNav.Background = Brush("Surface2");
            subNav.BorderBrush = Brush("Line");
            subNav.BorderThickness = new Thickness(1);
            subNav.CornerRadius = new CornerRadius(8);
            subNav.Padding = new Thickness(6);

            StackPanel tabs = new StackPanel();
            tabs.Orientation = Orientation.Horizontal;
            Button visualTab = SettingsSubTabButton("시각");
            Button fileTab = SettingsSubTabButton("파일");
            Button editTab = SettingsSubTabButton("편집");
            tabs.Children.Add(visualTab);
            tabs.Children.Add(fileTab);
            tabs.Children.Add(editTab);
            subNav.Child = tabs;
            root.Children.Add(subNav);

            Border contentFrame = new Border();
            contentFrame.Margin = new Thickness(0, 14, 0, 0);
            Grid.SetRow(contentFrame, 1);
            root.Children.Add(contentFrame);

            Action<string> switchSection = null;
            switchSection = delegate (string key)
            {
                SetSettingsSubTabState(visualTab, key == "visual");
                SetSettingsSubTabState(fileTab, key == "file");
                SetSettingsSubTabState(editTab, key == "edit");
                if (key == "file")
                    contentFrame.Child = BuildFileSettingsPanel(dialog);
                else if (key == "edit")
                    contentFrame.Child = BuildEditSettingsPanel();
                else
                    contentFrame.Child = BuildVisualSettingsPanel(dialog);
            };

            visualTab.Click += delegate { switchSection("visual"); };
            fileTab.Click += delegate { switchSection("file"); };
            editTab.Click += delegate { switchSection("edit"); };
            switchSection("visual");
            return root;
        }

        private UIElement BuildSettingsSectionPanel(string title, string helpText, params UIElement[] children)
        {
            ScrollViewer scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            Border panelShell = PanelBorder();
            panelShell.Padding = new Thickness(18);

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text(title, 16, FontWeights.Bold, "Text"));
            TextBlock help = Text(helpText, 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 14);
            help.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(help);
            foreach (UIElement child in children)
                panel.Children.Add(child);

            panelShell.Child = panel;
            scroll.Content = panelShell;
            return scroll;
        }

        private UIElement BuildVisualSettingsPanel(Window dialog)
        {
            return BuildSettingsSectionPanel("시각 설정", "프로그램의 크기와 색상 톤을 조정합니다.",
                BuildOptionSettingRow("인터페이스 크기", "전체 UI 배율을 조정합니다.",
                new[]
                {
                    new SettingOption("75%", "0.75"),
                    new SettingOption("100% (기본)", "1.0"),
                    new SettingOption("125%", "1.25")
                },
                ScaleOptionValue(_settings.InterfaceScale),
                delegate (string value) { ApplyInterfaceScaleSetting(ParseSettingDouble(value, 1.0)); }),
                BuildOptionSettingRow("테마 설정", "프로그램 전체 색상 톤을 바꿉니다.",
                new[]
                {
                    new SettingOption("다크", "dark"),
                    new SettingOption("화이트", "white"),
                    new SettingOption("미드나잇 (기본)", "midnight"),
                    new SettingOption("베이지", "beige"),
                    new SettingOption("핑크", "pink"),
                    new SettingOption("오션", "ocean"),
                    new SettingOption("포레스트", "forest"),
                    new SettingOption("라벤더", "lavender")
                },
                _settings.ThemeName,
                delegate (string value) { ApplyThemeSetting(value, dialog); }));
        }

        private UIElement BuildFileSettingsPanel(Window dialog)
        {
            return BuildSettingsSectionPanel("파일 설정", "목록 정렬과 드래그 내보내기 파일명 규칙을 조정합니다.",
                BuildOptionSettingRow("기본 정렬 방식", "라이브러리를 열었을 때 처음 적용할 목록 정렬입니다.",
                new[]
                {
                    new SettingOption("파일 이름", "file"),
                    new SettingOption("대사", "text"),
                    new SettingOption("길이", "length")
                },
                _settings.DefaultSortMode,
                delegate (string value) { ApplyDefaultSortSetting(value, _settings.DefaultSortDescending); }),
                BuildOptionSettingRow("기본 정렬 방향", "기본 정렬 방식의 오름차순과 내림차순을 정합니다.",
                new[]
                {
                    new SettingOption("오름차순", "asc"),
                    new SettingOption("내림차순", "desc")
                },
                _settings.DefaultSortDescending ? "desc" : "asc",
                delegate (string value) { ApplyDefaultSortSetting(_settings.DefaultSortMode, value == "desc"); }),
                BuildExportFileNameSettingRow(dialog),
                BuildExportFilePathSettingRow(dialog));
        }

        private UIElement BuildEditSettingsPanel()
        {
            return BuildSettingsSectionPanel("편집 설정", "파형 편집기의 조작 감도를 조정합니다.",
                BuildOptionSettingRow("파형 확대 감도", "마우스 휠 확대/축소 속도를 조정합니다.",
                new[]
                {
                    new SettingOption("느리게", "0.75"),
                    new SettingOption("보통 (기본)", "1.0"),
                    new SettingOption("빠르게", "1.35")
                },
                ZoomSensitivityOptionValue(_settings.WaveformZoomSensitivity),
                delegate (string value) { ApplyWaveformZoomSensitivitySetting(ParseSettingDouble(value, 1.0)); }));
        }

        private UIElement BuildResetSettingsPanel(Window dialog)
        {
            ScrollViewer scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            Border panelShell = PanelBorder();
            panelShell.Padding = new Thickness(18);

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text("초기화", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("공유 전 테스트 기록을 지우거나, 프로그램을 새 상태로 되돌릴 때 사용합니다. 삭제는 되돌릴 수 없습니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 14);
            help.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(help);

            CheckBox clipsToggle = ResetCheckBoxRow("내보낸 클립 삭제", "현재 내보내기 경로의 VoiceClips 폴더를 삭제합니다.");
            CheckBox allUserDataToggle = ResetCheckBoxRow("사용자 데이터 전체 삭제", "최근 라이브러리, 설정값, 분류 규칙을 한 번에 삭제합니다. 수동 삭제가 필요하면 이 경로를 직접 삭제하세요: " + AppStorage.DirectoryPath);
            panel.Children.Add(clipsToggle);
            panel.Children.Add(allUserDataToggle);

            Border detailShell = new Border();
            detailShell.Background = Brush("Surface");
            detailShell.BorderBrush = Brush("Line");
            detailShell.BorderThickness = new Thickness(1);
            detailShell.CornerRadius = new CornerRadius(8);
            detailShell.Padding = new Thickness(12);
            detailShell.Margin = new Thickness(20, 0, 0, 12);

            StackPanel detail = new StackPanel();
            TextBlock detailTitle = Text("사용자 데이터 세부 선택", 12.5, FontWeights.SemiBold, "Text");
            detail.Children.Add(detailTitle);
            TextBlock detailHelp = Text("전체 삭제를 끄면 필요한 항목만 골라 지울 수 있습니다.", 11.5, FontWeights.Normal, "Muted");
            detailHelp.Margin = new Thickness(0, 4, 0, 10);
            detailHelp.TextWrapping = TextWrapping.Wrap;
            detail.Children.Add(detailHelp);

            CheckBox recentToggle = ResetCheckBoxRow("최근 라이브러리", "시작 화면에 표시되는 최근 라이브러리 목록입니다.");
            CheckBox settingsToggle = ResetCheckBoxRow("설정값", "테마, UI 크기, 정렬, 내보내기 파일명/경로 설정입니다.");
            CheckBox categoryToggle = ResetCheckBoxRow("분류 규칙", "설정의 분류 세부 규칙입니다.");
            detail.Children.Add(recentToggle);
            detail.Children.Add(settingsToggle);
            detail.Children.Add(categoryToggle);
            detailShell.Child = detail;
            panel.Children.Add(detailShell);

            TextBlock warning = Text("초기화 전 확인 창이 한 번 더 뜨고, 마지막으로 voiceclipdesk 입력을 요구합니다.", 11.5, FontWeights.Normal, "Muted");
            warning.TextWrapping = TextWrapping.Wrap;
            warning.Margin = new Thickness(0, 0, 0, 12);
            panel.Children.Add(warning);

            Button reset = Button("초기화");
            reset.HorizontalAlignment = HorizontalAlignment.Right;
            reset.MinWidth = 110;
            reset.Height = 40;
            reset.Background = Brush("Accent");
            reset.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            panel.Children.Add(reset);

            Action refresh = delegate
            {
                UpdateResetCheckBoxState(clipsToggle);
                UpdateResetCheckBoxState(allUserDataToggle);
                UpdateResetCheckBoxState(recentToggle);
                UpdateResetCheckBoxState(settingsToggle);
                UpdateResetCheckBoxState(categoryToggle);

                bool allUserData = allUserDataToggle.IsChecked == true;
                detailShell.Visibility = allUserData ? Visibility.Collapsed : Visibility.Visible;
                bool canReset = clipsToggle.IsChecked == true ||
                    allUserData ||
                    recentToggle.IsChecked == true ||
                    settingsToggle.IsChecked == true ||
                    categoryToggle.IsChecked == true;
                reset.IsEnabled = canReset;
                reset.Opacity = canReset ? 1.0 : 0.55;
            };

            RoutedEventHandler changed = delegate { refresh(); };
            clipsToggle.Checked += changed;
            clipsToggle.Unchecked += changed;
            allUserDataToggle.Checked += changed;
            allUserDataToggle.Unchecked += changed;
            recentToggle.Checked += changed;
            recentToggle.Unchecked += changed;
            settingsToggle.Checked += changed;
            settingsToggle.Unchecked += changed;
            categoryToggle.Checked += changed;
            categoryToggle.Unchecked += changed;

            reset.Click += delegate
            {
                RunResetFromSettings(dialog,
                    clipsToggle.IsChecked == true,
                    allUserDataToggle.IsChecked == true,
                    recentToggle.IsChecked == true,
                    settingsToggle.IsChecked == true,
                    categoryToggle.IsChecked == true);
            };

            refresh();
            panelShell.Child = panel;
            scroll.Content = panelShell;
            return scroll;
        }

        private CheckBox ResetCheckBoxRow(string title, string helpText)
        {
            CheckBox check = new CheckBox();
            check.Style = ResetCheckBoxStyle();
            check.MinHeight = 48;
            check.Padding = new Thickness(10, 8, 10, 8);
            check.Margin = new Thickness(0, 0, 0, 10);
            check.Background = Brush("Surface2");
            check.BorderBrush = Brush("Line");
            check.BorderThickness = new Thickness(1);
            check.Cursor = Cursors.Hand;
            check.VerticalContentAlignment = VerticalAlignment.Center;

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border indicator = new Border();
            indicator.Width = 22;
            indicator.Height = 22;
            indicator.CornerRadius = new CornerRadius(5);
            indicator.BorderThickness = new Thickness(1.5);
            indicator.BorderBrush = Brush("Line");
            indicator.Background = Brush("Surface");
            indicator.Margin = new Thickness(0, 1, 12, 0);
            indicator.VerticalAlignment = VerticalAlignment.Top;

            TextBlock checkGlyph = Text("✓", 14, FontWeights.Bold, "Accent");
            checkGlyph.HorizontalAlignment = HorizontalAlignment.Center;
            checkGlyph.VerticalAlignment = VerticalAlignment.Center;
            checkGlyph.Visibility = Visibility.Collapsed;
            indicator.Child = checkGlyph;
            row.Children.Add(indicator);

            StackPanel copy = new StackPanel();
            copy.Children.Add(Text(title, 12.5, FontWeights.SemiBold, "Text"));
            TextBlock help = Text(helpText, 11.5, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 4, 0, 0);
            help.TextWrapping = TextWrapping.Wrap;
            copy.Children.Add(help);
            Grid.SetColumn(copy, 1);
            row.Children.Add(copy);

            check.Content = row;
            check.Tag = indicator;
            return check;
        }

        private Style ResetCheckBoxStyle()
        {
            Style style = new Style(typeof(CheckBox));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface2")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brush("Line")));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Brush("Text")));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetBinding(Border.PaddingProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            presenter.SetBinding(ContentPresenter.ContentProperty, new Binding("Content") { RelativeSource = RelativeSource.TemplatedParent });
            border.AppendChild(presenter);

            style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(CheckBox)) { VisualTree = border }));
            return style;
        }

        private void UpdateResetCheckBoxState(CheckBox check)
        {
            if (check == null)
                return;

            bool active = check.IsChecked == true;
            check.Background = Brush("Surface2");
            check.BorderBrush = active ? Brush("Accent") : Brush("Line");

            Border indicator = check.Tag as Border;
            if (indicator != null)
            {
                indicator.BorderBrush = active ? Brush("Accent") : Brush("Line");
                indicator.Background = active ? Brush("AccentSurface") : Brush("Surface");
                UIElement child = indicator.Child as UIElement;
                if (child != null)
                    child.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void RunResetFromSettings(Window owner, bool deleteClips, bool deleteAllUserData, bool deleteRecentLibraries, bool deleteSettings, bool deleteCategoryRules)
        {
            if (!HasResetTargets(deleteClips, deleteAllUserData, deleteRecentLibraries, deleteSettings, deleteCategoryRules))
                return;

            string summary = BuildResetSummary(deleteClips, deleteAllUserData, deleteRecentLibraries, deleteSettings, deleteCategoryRules);
            if (!ShowResetConfirmationDialog(owner, summary))
                return;

            if (!ShowResetKeywordDialog(owner))
                return;

            try
            {
                ApplyResetTargets(deleteClips, deleteAllUserData, deleteRecentLibraries, deleteSettings, deleteCategoryRules, false);
            }
            catch (Exception ex)
            {
                ShowResetNoticeDialog(owner, "초기화 실패", "초기화 중 문제가 생겼습니다.\n" + ex.Message, "닫기");
                return;
            }

            ShowResetCompleteRestartDialog(owner);
        }

        private bool ShowResetConfirmationDialog(Window owner, string summary)
        {
            bool accepted = false;
            if (CanUseIntegratedSettingsModal(owner))
            {
                DispatcherFrame frame = new DispatcherFrame();
                FrameworkElement content = BuildResetConfirmationContent(
                    summary,
                    delegate
                    {
                        accepted = true;
                        CloseSettingsModalContent();
                        frame.Continue = false;
                    },
                    delegate
                    {
                        CloseSettingsModalContent();
                        frame.Continue = false;
                    });
                content.Unloaded += delegate { frame.Continue = false; };
                ShowSettingsModalContent(content);
                Dispatcher.PushFrame(frame);
                return accepted;
            }

            Window dialog = CreateResetDialogWindow(owner, "초기화 확인", 520);
            dialog.Content = BuildResetConfirmationContent(
                summary,
                delegate
                {
                    accepted = true;
                    dialog.Close();
                },
                delegate { dialog.Close(); });
            dialog.ShowDialog();
            return accepted;
        }

        private FrameworkElement BuildResetConfirmationContent(string summary, Action confirm, Action cancel)
        {
            Border shell = PanelBorder();
            shell.MinWidth = 520;
            shell.Padding = new Thickness(18);

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text("초기화 확인", 17, FontWeights.Bold, "Text"));

            TextBlock help = Text("선택한 항목은 되돌릴 수 없습니다. 아래 대상을 확인한 뒤 진행해주세요.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 14);
            help.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(help);

            Border summaryBox = new Border();
            summaryBox.Background = Brush("Surface2");
            summaryBox.BorderBrush = Brush("Line");
            summaryBox.BorderThickness = new Thickness(1);
            summaryBox.CornerRadius = new CornerRadius(8);
            summaryBox.Padding = new Thickness(12);

            TextBlock summaryText = Text(summary ?? "", 12, FontWeights.Normal, "Text");
            summaryText.TextWrapping = TextWrapping.Wrap;
            summaryText.TextTrimming = TextTrimming.None;
            summaryBox.Child = summaryText;
            panel.Children.Add(summaryBox);

            if (!String.IsNullOrWhiteSpace(summary) &&
                !String.IsNullOrWhiteSpace(AppStorage.DirectoryPath) &&
                summary.IndexOf(AppStorage.DirectoryPath, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                TextBlock manual = Text("수동 삭제가 필요하면 사용자 데이터 폴더를 직접 삭제하세요: " + AppStorage.DirectoryPath, 11.5, FontWeights.Normal, "Muted");
                manual.TextWrapping = TextWrapping.Wrap;
                manual.TextTrimming = TextTrimming.None;
                manual.Margin = new Thickness(0, 10, 0, 0);
                panel.Children.Add(manual);
            }

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;
            buttons.Margin = new Thickness(0, 18, 0, 0);

            Button no = Button("아니요");
            no.MinWidth = 88;
            no.Margin = new Thickness(0, 0, 8, 0);
            no.Click += delegate
            {
                if (cancel != null)
                    cancel();
            };
            DockPanel.SetDock(no, Dock.Right);

            Button yes = Button("초기화");
            yes.MinWidth = 96;
            yes.Background = Brush("Accent");
            yes.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            yes.Click += delegate
            {
                if (confirm != null)
                    confirm();
            };
            DockPanel.SetDock(yes, Dock.Right);

            buttons.Children.Add(yes);
            buttons.Children.Add(no);
            panel.Children.Add(buttons);
            shell.Child = panel;
            return shell;
        }

        private void ShowResetCompleteRestartDialog(Window owner)
        {
            ProgressBar progress = new ProgressBar();
            DispatcherTimer timer = new DispatcherTimer();
            DateTime started = DateTime.UtcNow;
            bool restarting = false;
            Window dialog = CanUseIntegratedSettingsModal(owner) ? null : CreateResetDialogWindow(owner, "초기화 완료", 520);

            Action restartNow = delegate
            {
                if (restarting)
                    return;
                restarting = true;
                timer.Stop();
                if (dialog != null)
                    dialog.Close();
                else
                    CloseSettingsModalContent();
                RestartAfterResetNow();
            };

            FrameworkElement content = BuildResetCompleteContent(progress, restartNow);
            timer.Interval = TimeSpan.FromMilliseconds(50);
            timer.Tick += delegate
            {
                double elapsed = (DateTime.UtcNow - started).TotalMilliseconds;
                progress.Value = Math.Min(100.0, elapsed / 5000.0 * 100.0);
                if (elapsed >= 5000.0)
                    restartNow();
            };

            Action startTimer = delegate
            {
                started = DateTime.UtcNow;
                progress.Value = 0;
                timer.Start();
            };

            if (dialog != null)
            {
                dialog.Content = content;
                dialog.Loaded += delegate { startTimer(); };
                dialog.Closed += delegate { timer.Stop(); };
                dialog.ShowDialog();
            }
            else
            {
                content.Unloaded += delegate { timer.Stop(); };
                ShowSettingsModalContent(content);
                startTimer();
            }
        }

        private FrameworkElement BuildResetCompleteContent(ProgressBar progress, Action restartNow)
        {
            Border shell = PanelBorder();
            shell.MinWidth = 520;
            shell.Padding = new Thickness(18);

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text("초기화 완료", 17, FontWeights.Bold, "Text"));

            TextBlock help = Text("초기화가 완료되었습니다. 5초 후 VoiceClipDesk를 자동으로 다시 시작합니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 14);
            help.TextWrapping = TextWrapping.Wrap;
            help.TextTrimming = TextTrimming.None;
            panel.Children.Add(help);

            if (progress == null)
                progress = new ProgressBar();
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Value = 0;
            progress.Height = 10;
            progress.Margin = new Thickness(0, 0, 0, 16);
            progress.Background = Brush("Surface2");
            progress.Foreground = Brush("Accent");
            progress.BorderBrush = Brush("Line");
            progress.Style = ResetProgressBarStyle();
            panel.Children.Add(progress);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;

            Button restart = Button("바로 재시작");
            restart.MinWidth = 118;
            restart.Background = Brush("Accent");
            restart.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            restart.Click += delegate
            {
                if (restartNow != null)
                    restartNow();
            };
            DockPanel.SetDock(restart, Dock.Right);
            buttons.Children.Add(restart);

            panel.Children.Add(buttons);
            shell.Child = panel;
            return shell;
        }

        private void ShowResetNoticeDialog(Window owner, string title, string message, string buttonText)
        {
            if (CanUseIntegratedSettingsModal(owner))
            {
                ShowSettingsModalContent(BuildResetNoticeContent(title, message, buttonText, delegate { CloseSettingsModalContent(); }));
                return;
            }

            Window dialog = CreateResetDialogWindow(owner, title, 460);
            dialog.Content = BuildResetNoticeContent(title, message, buttonText, delegate { dialog.Close(); });
            dialog.ShowDialog();
        }

        private FrameworkElement BuildResetNoticeContent(string title, string message, string buttonText, Action close)
        {
            Border shell = PanelBorder();
            shell.MinWidth = 460;
            shell.Padding = new Thickness(18);

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text(title ?? "", 17, FontWeights.Bold, "Text"));

            TextBlock body = Text(message ?? "", 12, FontWeights.Normal, "Muted");
            body.Margin = new Thickness(0, 6, 0, 18);
            body.TextWrapping = TextWrapping.Wrap;
            body.TextTrimming = TextTrimming.None;
            panel.Children.Add(body);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;

            Button closeButton = Button(String.IsNullOrWhiteSpace(buttonText) ? "닫기" : buttonText);
            closeButton.MinWidth = 88;
            closeButton.Click += delegate
            {
                if (close != null)
                    close();
            };
            DockPanel.SetDock(closeButton, Dock.Right);
            buttons.Children.Add(closeButton);

            panel.Children.Add(buttons);
            shell.Child = panel;
            return shell;
        }

        private Style ResetProgressBarStyle()
        {
            Style style = new Style(typeof(ProgressBar));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brush("Surface2")));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Brush("Accent")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Brush("Line")));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));

            FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));

            FrameworkElementFactory track = new FrameworkElementFactory(typeof(Border));
            track.Name = "PART_Track";
            track.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            track.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            track.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });
            track.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            grid.AppendChild(track);

            FrameworkElementFactory indicator = new FrameworkElementFactory(typeof(Border));
            indicator.Name = "PART_Indicator";
            indicator.SetBinding(Border.BackgroundProperty, new Binding("Foreground") { RelativeSource = RelativeSource.TemplatedParent });
            indicator.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            indicator.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            grid.AppendChild(indicator);

            style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ProgressBar)) { VisualTree = grid }));
            return style;
        }

        private Window CreateResetDialogWindow(Window owner, string title, double minWidth)
        {
            Window dialog = new Window();
            dialog.Title = title;
            dialog.Owner = owner == null ? this : owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.ResizeMode = ResizeMode.NoResize;
            dialog.SizeToContent = SizeToContent.WidthAndHeight;
            dialog.WindowStyle = WindowStyle.None;
            dialog.ShowInTaskbar = false;
            dialog.MinWidth = minWidth;
            dialog.Background = Brush("Bg");
            dialog.Foreground = Brush("Text");
            dialog.FontFamily = FontFamily;
            return dialog;
        }

        private bool ShowResetKeywordDialog(Window owner)
        {
            bool accepted = false;
            if (CanUseIntegratedSettingsModal(owner))
            {
                DispatcherFrame frame = new DispatcherFrame();
                FrameworkElement content = BuildResetKeywordContent(
                    delegate
                    {
                        accepted = true;
                        CloseSettingsModalContent();
                        frame.Continue = false;
                    },
                    delegate
                    {
                        CloseSettingsModalContent();
                        frame.Continue = false;
                    });
                content.Unloaded += delegate { frame.Continue = false; };
                ShowSettingsModalContent(content);
                Dispatcher.PushFrame(frame);
                return accepted;
            }

            Window dialog = CreateResetDialogWindow(owner, "초기화 최종 확인", 430);
            dialog.Content = BuildResetKeywordContent(
                delegate
                {
                    accepted = true;
                    dialog.Close();
                },
                delegate { dialog.Close(); });
            dialog.ShowDialog();
            return accepted;
        }

        private FrameworkElement BuildResetKeywordContent(Action confirmAction, Action cancelAction)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 430;

            StackPanel panel = new StackPanel();
            panel.Children.Add(Text("voiceclipdesk 입력", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("삭제를 계속하려면 아래 칸에 voiceclipdesk를 정확히 입력하세요.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 12);
            help.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(help);

            TextBox input = new TextBox();
            input.MinHeight = 40;
            input.Height = 40;
            input.FontSize = 14;
            input.Padding = new Thickness(12, 0, 12, 0);
            input.VerticalContentAlignment = VerticalAlignment.Center;
            panel.Children.Add(input);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;
            buttons.Margin = new Thickness(0, 16, 0, 0);

            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate
            {
                if (cancelAction != null)
                    cancelAction();
            };
            DockPanel.SetDock(cancel, Dock.Right);

            Button confirm = Button("초기화");
            confirm.MinWidth = 92;
            confirm.Background = Brush("Accent");
            confirm.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            confirm.IsEnabled = false;
            confirm.Opacity = 0.55;
            confirm.Click += delegate
            {
                if (confirmAction != null)
                    confirmAction();
            };
            DockPanel.SetDock(confirm, Dock.Right);

            input.TextChanged += delegate
            {
                bool ok = String.Equals(input.Text.Trim(), "voiceclipdesk", StringComparison.OrdinalIgnoreCase);
                confirm.IsEnabled = ok;
                confirm.Opacity = ok ? 1.0 : 0.55;
            };

            buttons.Children.Add(confirm);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            shell.Child = panel;
            shell.Loaded += delegate { input.Focus(); };
            return shell;
        }

        private string BuildResetSummary(bool deleteClips, bool deleteAllUserData, bool deleteRecentLibraries, bool deleteSettings, bool deleteCategoryRules)
        {
            List<string> lines = new List<string>();
            if (deleteClips)
                lines.Add("- 내보낸 클립: " + WavFile.GetVoiceClipsRootDirectory());
            if (deleteAllUserData)
            {
                lines.Add("- 사용자 데이터 전체: " + AppStorage.DirectoryPath);
                lines.Add("  수동 삭제가 필요할 때도 같은 경로를 직접 삭제하면 됩니다.");
            }
            else
            {
                if (deleteRecentLibraries)
                    lines.Add("- 최근 라이브러리");
                if (deleteSettings)
                    lines.Add("- 설정값");
                if (deleteCategoryRules)
                    lines.Add("- 분류 규칙");
            }

            return "초기화 대상\n" + String.Join(Environment.NewLine, lines.ToArray());
        }

        private bool HasResetTargets(bool deleteClips, bool deleteAllUserData, bool deleteRecentLibraries, bool deleteSettings, bool deleteCategoryRules)
        {
            return deleteClips || deleteAllUserData || deleteRecentLibraries || deleteSettings || deleteCategoryRules;
        }

        private bool ApplyResetTargets(bool deleteClips, bool deleteAllUserData, bool deleteRecentLibraries, bool deleteSettings, bool deleteCategoryRules, bool restartAfterReset)
        {
            if (!HasResetTargets(deleteClips, deleteAllUserData, deleteRecentLibraries, deleteSettings, deleteCategoryRules))
                return false;

            using (ErrorReportService.BeginUiOperation("초기화 처리", BuildResetSummary(deleteClips, deleteAllUserData, deleteRecentLibraries, deleteSettings, deleteCategoryRules)))
            {
                string voiceClipsRoot = WavFile.GetVoiceClipsRootDirectory();
                string dataDir = AppStorage.DirectoryPath;

                if (deleteClips)
                    DeleteVoiceClipsRoot(voiceClipsRoot);

                if (deleteAllUserData)
                    DeleteKnownUserData(true, true, true, dataDir);
                else
                    DeleteKnownUserData(deleteRecentLibraries, deleteSettings, deleteCategoryRules, dataDir);

                if (deleteAllUserData || deleteSettings)
                {
                    _settings = AppSettingsStore.Load();
                    ApplyGlobalSettings();
                }
                if (deleteAllUserData || deleteCategoryRules)
                    _categoryRules = CategoryRuleStore.Load();
                if (IsClipManagerMode())
                    ReloadClipManagerAfterExportPathChange();

                if (restartAfterReset)
                    ScheduleRestartAfterReset();
                return true;
            }
        }

        private void DeleteKnownUserData(bool deleteRecentLibraries, bool deleteSettings, bool deleteCategoryRules, string dataDir)
        {
            if (String.IsNullOrWhiteSpace(dataDir))
                return;

            if (deleteRecentLibraries)
                DeleteFileIfExists(Path.Combine(dataDir, "recent_libraries.tsv"));
            if (deleteSettings)
                DeleteFileIfExists(Path.Combine(dataDir, "settings.txt"));
            if (deleteCategoryRules)
                DeleteFileIfExists(Path.Combine(dataDir, "category_rules.txt"));

            TryDeleteDirectoryIfEmpty(dataDir);
        }

        private void DeleteFileIfExists(string path)
        {
            if (!String.IsNullOrWhiteSpace(path) && File.Exists(path))
                File.Delete(path);
        }

        private void DeleteVoiceClipsRoot(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return;

            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!String.Equals(Path.GetFileName(full), "VoiceClips", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("VoiceClips 폴더만 삭제할 수 있습니다: " + full);

            Directory.Delete(full, true);
        }

        private void TryDeleteDirectoryIfEmpty(string path)
        {
            try
            {
                if (Directory.Exists(path) &&
                    !Directory.EnumerateFileSystemEntries(path).Any())
                    Directory.Delete(path, false);
            }
            catch
            {
            }
        }

        private void ScheduleRestartAfterReset()
        {
            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(5);
            timer.Tick += delegate
            {
                timer.Stop();
                RestartAfterResetNow();
            };
            timer.Start();
        }

        private void RestartAfterResetNow()
        {
            try
            {
                string exe = GetCurrentExecutablePath();
                if (!String.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                {
                    ProcessStartInfo info = new ProcessStartInfo(exe);
                    info.WorkingDirectory = Path.GetDirectoryName(exe);
                    Process.Start(info);
                }
            }
            catch
            {
            }

            if (Application.Current != null)
                Application.Current.Shutdown();
            else
                Close();
        }

        private string GetCurrentExecutablePath()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args != null && args.Length > 0 && File.Exists(args[0]))
                return args[0];

            try
            {
                using (Process process = Process.GetCurrentProcess())
                {
                    return process.MainModule == null ? "" : process.MainModule.FileName;
                }
            }
            catch
            {
                return "";
            }
        }

        private UIElement BuildExportFileNameSettingRow(Window owner)
        {
            Border shell = new Border();
            shell.Background = Brush("Surface2");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(1);
            shell.CornerRadius = new CornerRadius(8);
            shell.Padding = new Thickness(14);
            shell.Margin = new Thickness(0, 0, 0, 12);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel copy = new StackPanel();
            copy.Children.Add(Text("드래그 내보내기 파일명", 13, FontWeights.SemiBold, "Text"));
            TextBlock help = Text("DAW로 끌어놓을 때 생성되는 클립 파일 이름 규칙입니다.", 11.5, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 5, 12, 0);
            help.TextWrapping = TextWrapping.Wrap;
            help.TextTrimming = TextTrimming.None;
            copy.Children.Add(help);
            row.Children.Add(copy);

            StackPanel controls = new StackPanel();
            controls.Orientation = Orientation.Horizontal;
            controls.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(controls, 1);
            row.Children.Add(controls);

            Button defaultButton = Button("기본");
            defaultButton.Tag = "default";
            defaultButton.MinWidth = 92;
            defaultButton.Height = 34;
            defaultButton.Margin = new Thickness(0, 0, 8, 0);
            Button customButton = Button("커스텀");
            customButton.Tag = "custom";
            customButton.MinWidth = 92;
            customButton.Height = 34;
            customButton.Margin = new Thickness(0, 0, 8, 0);
            Button settingsButton = Button("⚙");
            settingsButton.Width = 38;
            settingsButton.Height = 34;
            settingsButton.MinHeight = 34;
            settingsButton.Padding = new Thickness(0);
            settingsButton.ToolTip = "커스텀 파일명 규칙 설정";

            List<Button> buttons = new List<Button> { defaultButton, customButton };
            Action refresh = delegate
            {
                UpdateSettingOptionButtons(buttons, _settings.ExportFileNameMode);
                settingsButton.IsEnabled = _settings.ExportFileNameMode == "custom";
            };
            defaultButton.Click += delegate { ApplyExportFileNameModeSetting("default"); refresh(); };
            customButton.Click += delegate { ApplyExportFileNameModeSetting("custom"); refresh(); };
            settingsButton.Click += delegate { ShowExportFileNamePatternDialog(owner); };

            controls.Children.Add(defaultButton);
            controls.Children.Add(customButton);
            controls.Children.Add(settingsButton);
            refresh();

            shell.Child = row;
            return shell;
        }

        private UIElement BuildExportFilePathSettingRow(Window owner)
        {
            Border shell = new Border();
            shell.Background = Brush("Surface2");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(1);
            shell.CornerRadius = new CornerRadius(8);
            shell.Padding = new Thickness(14);
            shell.Margin = new Thickness(0, 0, 0, 12);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel copy = new StackPanel();
            copy.Children.Add(Text("드래그 내보내기 파일 경로", 13, FontWeights.SemiBold, "Text"));
            TextBlock help = Text("내보낸 클립을 보관할 VoiceClips 폴더의 기준 위치입니다.", 11.5, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 5, 12, 0);
            help.TextWrapping = TextWrapping.Wrap;
            help.TextTrimming = TextTrimming.None;
            copy.Children.Add(help);
            row.Children.Add(copy);

            StackPanel controls = new StackPanel();
            controls.Orientation = Orientation.Horizontal;
            controls.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(controls, 1);
            row.Children.Add(controls);

            Button defaultButton = Button("기본");
            defaultButton.Tag = "default";
            defaultButton.MinWidth = 92;
            defaultButton.Height = 34;
            defaultButton.Margin = new Thickness(0, 0, 8, 0);
            defaultButton.ToolTip = "VoiceClipDesk 폴더 내부에서 클립 관리 폴더를 생성합니다.";

            Button customButton = Button("커스텀");
            customButton.Tag = "custom";
            customButton.MinWidth = 92;
            customButton.Height = 34;
            customButton.Margin = new Thickness(0, 0, 8, 0);
            customButton.ToolTip = "선택한 폴더 내부에서 클립 관리 폴더를 생성합니다.";

            Button settingsButton = Button("⚙");
            settingsButton.Width = 38;
            settingsButton.Height = 34;
            settingsButton.MinHeight = 34;
            settingsButton.Padding = new Thickness(0);
            settingsButton.ToolTip = "커스텀 내보내기 경로 설정";

            List<Button> buttons = new List<Button> { defaultButton, customButton };
            Action refresh = delegate
            {
                UpdateSettingOptionButtons(buttons, _settings.ExportFilePathMode);
                settingsButton.IsEnabled = _settings.ExportFilePathMode == "custom";
            };

            defaultButton.Click += delegate { ApplyExportFilePathModeSetting("default"); refresh(); };
            customButton.Click += delegate { ApplyExportFilePathModeSetting("custom"); refresh(); };
            settingsButton.Click += delegate { ShowExportFilePathDialog(owner); };

            controls.Children.Add(defaultButton);
            controls.Children.Add(customButton);
            controls.Children.Add(settingsButton);
            refresh();

            shell.Child = row;
            return shell;
        }

        private void ShowExportFileNamePatternDialog(Window owner)
        {
            ShowBestIntegratedModalContent((FrameworkElement)BuildExportFileNamePatternContent(null), false);
        }

        private void ShowExportFilePathDialog(Window owner)
        {
            ShowBestIntegratedModalContent((FrameworkElement)BuildExportFilePathContent(null), false);
        }

        private UIElement BuildExportFileNamePatternContent(Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 560;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel header = new StackPanel();
            header.Children.Add(Text("커스텀 파일명 규칙", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("키워드 버튼을 눌러 규칙을 만들고, .wav 확장자는 항상 자동으로 붙습니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 12);
            help.TextWrapping = TextWrapping.Wrap;
            help.TextTrimming = TextTrimming.None;
            header.Children.Add(help);
            root.Children.Add(header);

            WrapPanel tokens = new WrapPanel();
            tokens.Margin = new Thickness(0, 0, 0, 10);
            Grid.SetRow(tokens, 1);
            root.Children.Add(tokens);

            Grid input = new Grid();
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetRow(input, 2);
            root.Children.Add(input);

            TextBox patternBox = new TextBox();
            patternBox.MinHeight = 42;
            patternBox.Height = 42;
            patternBox.FontSize = 14;
            patternBox.Padding = new Thickness(12, 0, 12, 0);
            patternBox.VerticalContentAlignment = VerticalAlignment.Center;
            patternBox.Text = _settings == null ? "[file_name]_[duration]_clip" : _settings.ExportFileNamePattern;
            input.Children.Add(patternBox);

            TextBlock extension = Text(".wav", 14, FontWeights.SemiBold, "Muted");
            extension.VerticalAlignment = VerticalAlignment.Center;
            extension.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(extension, 1);
            input.Children.Add(extension);

            TextBlock preview = Text("", 12, FontWeights.Normal, "Muted");
            preview.Margin = new Thickness(0, 8, 0, 0);
            preview.TextTrimming = TextTrimming.CharacterEllipsis;

            Action updatePreview = delegate
            {
                preview.Text = "예시: " + WavFile.MakeExportFileNameFromPattern("sample.wav", 0, 1.25, patternBox.Text);
            };

            string[] tokenValues = new[] { "[file_name]", "[duration]", "[date]" };
            foreach (string token in tokenValues)
            {
                Button tokenButton = Button(token);
                tokenButton.MinWidth = 96;
                tokenButton.Height = 32;
                tokenButton.Margin = new Thickness(0, 0, 8, 8);
                tokenButton.Padding = new Thickness(10, 5, 10, 5);
                tokenButton.Tag = token;
                tokenButton.Click += delegate (object sender, RoutedEventArgs e)
                {
                    Button clicked = sender as Button;
                    if (clicked == null)
                        return;

                    string value = Convert.ToString(clicked.Tag);
                    int start = patternBox.SelectionStart;
                    patternBox.SelectedText = value;
                    patternBox.SelectionStart = start + value.Length;
                    patternBox.Focus();
                    updatePreview();
                };
                tokens.Children.Add(tokenButton);
            }

            StackPanel footer = new StackPanel();
            footer.Margin = new Thickness(0, 10, 0, 0);
            footer.Children.Add(preview);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;
            buttons.Margin = new Thickness(0, 16, 0, 0);

            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate
            {
                if (dialog != null)
                    dialog.Close();
                else
                    CloseActiveIntegratedModal();
            };
            DockPanel.SetDock(cancel, Dock.Right);

            Button save = Button("저장");
            save.MinWidth = 92;
            save.Background = Brush("Accent");
            save.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            save.Click += delegate
            {
                ApplyExportFileNamePatternSetting(patternBox.Text);
                ApplyExportFileNameModeSetting("custom");
                if (dialog != null)
                    dialog.Close();
                else
                    CloseActiveIntegratedModal();
            };
            DockPanel.SetDock(save, Dock.Right);
            buttons.Children.Add(save);
            buttons.Children.Add(cancel);
            footer.Children.Add(buttons);

            Grid.SetRow(footer, 3);
            root.Children.Add(footer);
            patternBox.TextChanged += delegate { updatePreview(); };
            updatePreview();

            shell.Child = root;
            return shell;
        }

        private UIElement BuildExportFilePathContent(Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 620;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel header = new StackPanel();
            header.Children.Add(Text("커스텀 내보내기 경로", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("선택한 폴더 안에 VoiceClips 폴더를 만들고, 그 안에 라이브러리별 _Clip 폴더를 생성합니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 12);
            help.TextWrapping = TextWrapping.Wrap;
            help.TextTrimming = TextTrimming.None;
            header.Children.Add(help);
            root.Children.Add(header);

            Grid input = new Grid();
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetRow(input, 1);
            root.Children.Add(input);

            TextBox pathBox = new TextBox();
            pathBox.MinHeight = 42;
            pathBox.Height = 42;
            pathBox.FontSize = 14;
            pathBox.Padding = new Thickness(12, 0, 12, 0);
            pathBox.VerticalContentAlignment = VerticalAlignment.Center;
            pathBox.Text = _settings == null ? "" : _settings.ExportFilePathRoot;
            input.Children.Add(pathBox);

            Button browse = Button("폴더 선택");
            browse.MinWidth = 104;
            browse.Height = 42;
            browse.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(browse, 1);
            input.Children.Add(browse);

            TextBlock preview = Text("", 12, FontWeights.Normal, "Muted");
            preview.Margin = new Thickness(0, 8, 0, 0);
            preview.TextWrapping = TextWrapping.Wrap;
            preview.TextTrimming = TextTrimming.None;

            Action updatePreview = delegate
            {
                string parent = WavFile.NormalizeExportRootDirectory(pathBox.Text);
                if (String.IsNullOrWhiteSpace(parent))
                    preview.Text = "사용 위치: 기본 VoiceClipDesk/VoiceClips";
                else
                    preview.Text = "사용 위치: " + Path.Combine(parent, "VoiceClips");
            };

            browse.Click += delegate
            {
                string initial = Directory.Exists(pathBox.Text) ? pathBox.Text : "";
                string selected = ExplorerFolderPicker.Show(dialog == null ? this : dialog, initial, "내보내기 경로 선택", "폴더 선택");
                if (!String.IsNullOrEmpty(selected))
                {
                    pathBox.Text = selected;
                    updatePreview();
                }
            };

            StackPanel footer = new StackPanel();
            footer.Margin = new Thickness(0, 10, 0, 0);
            footer.Children.Add(preview);

            DockPanel buttons = new DockPanel();
            buttons.LastChildFill = false;
            buttons.Margin = new Thickness(0, 16, 0, 0);

            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate
            {
                if (dialog != null)
                    dialog.Close();
                else
                    CloseActiveIntegratedModal();
            };
            DockPanel.SetDock(cancel, Dock.Right);

            Button save = Button("저장");
            save.MinWidth = 92;
            save.Background = Brush("Accent");
            save.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            save.Click += delegate
            {
                ApplyExportFilePathRootSetting(pathBox.Text);
                ApplyExportFilePathModeSetting("custom");
                if (dialog != null)
                    dialog.Close();
                else
                    CloseActiveIntegratedModal();
            };
            DockPanel.SetDock(save, Dock.Right);
            buttons.Children.Add(save);
            buttons.Children.Add(cancel);
            footer.Children.Add(buttons);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);
            pathBox.TextChanged += delegate { updatePreview(); };
            updatePreview();

            shell.Child = root;
            return shell;
        }

        private UIElement BuildOptionSettingRow(string label, string helpText, SettingOption[] options, string selectedValue, Action<string> onSelected)
        {
            Border shell = new Border();
            shell.Background = Brush("Surface2");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(1);
            shell.CornerRadius = new CornerRadius(8);
            shell.Padding = new Thickness(14);
            shell.Margin = new Thickness(0, 0, 0, 12);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel copy = new StackPanel();
            TextBlock title = Text(label, 13, FontWeights.SemiBold, "Text");
            copy.Children.Add(title);
            if (!String.IsNullOrWhiteSpace(helpText))
            {
                TextBlock help = Text(helpText, 11.5, FontWeights.Normal, "Muted");
                help.Margin = new Thickness(0, 5, 12, 0);
                help.TextWrapping = TextWrapping.Wrap;
                help.TextTrimming = TextTrimming.None;
                copy.Children.Add(help);
            }
            row.Children.Add(copy);

            WrapPanel optionPanel = new WrapPanel();
            optionPanel.HorizontalAlignment = HorizontalAlignment.Left;
            optionPanel.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(optionPanel, 1);
            row.Children.Add(optionPanel);

            List<Button> buttons = new List<Button>();
            foreach (SettingOption option in options)
            {
                Button button = Button(option.Label);
                button.Tag = option.Value;
                button.MinWidth = 96;
                button.Height = 34;
                button.Margin = new Thickness(0, 0, 8, 8);
                button.Padding = new Thickness(12, 6, 12, 6);
                button.Click += delegate (object sender, RoutedEventArgs e)
                {
                    Button clicked = sender as Button;
                    if (clicked == null)
                        return;
                    selectedValue = Convert.ToString(clicked.Tag);
                    if (onSelected != null)
                        onSelected(selectedValue);
                    UpdateSettingOptionButtons(buttons, selectedValue);
                };
                buttons.Add(button);
                optionPanel.Children.Add(button);
            }

            UpdateSettingOptionButtons(buttons, selectedValue);
            shell.Child = row;
            return shell;
        }

        private void UpdateSettingOptionButtons(List<Button> buttons, string selectedValue)
        {
            foreach (Button button in buttons)
            {
                bool active = String.Equals(Convert.ToString(button.Tag), selectedValue, StringComparison.OrdinalIgnoreCase);
                button.Background = active ? Brush("Accent") : Brush("Surface3");
                button.BorderBrush = active ? Brush("Accent") : Brush("Line");
                button.Foreground = active ? new SolidColorBrush(Color.FromRgb(8, 16, 14)) : Brush("Text");
            }
        }

        private string ScaleOptionValue(double value)
        {
            if (value <= 0.8)
                return "0.75";
            if (value >= 1.2)
                return "1.25";
            return "1.0";
        }

        private string ZoomSensitivityOptionValue(double value)
        {
            if (value <= 0.85)
                return "0.75";
            if (value >= 1.2)
                return "1.35";
            return "1.0";
        }

        private double ParseSettingDouble(string value, double fallback)
        {
            double parsed;
            if (Double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return fallback;
        }

        private void ApplyGlobalSettings()
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.Normalize();
            WaveformView.ZoomSensitivity = _settings.WaveformZoomSensitivity;
            WavFile.UseCustomExportFileName = _settings.ExportFileNameMode == "custom";
            WavFile.CustomExportFileNamePattern = _settings.ExportFileNamePattern;
            ApplyExportFilePathRuntimeSettings();
        }

        private void ApplyInterfaceScaleSetting(double scale)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.InterfaceScale = scale;
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            ApplyInterfaceScale();
        }

        private void ApplyThemeSetting(string themeName, Window dialog)
        {
            if (_settings == null)
                _settings = new AppSettings();

            bool reopenIntegratedSettings = dialog == null && _settingsOverlay != null;
            if (reopenIntegratedSettings)
                CloseSettingsOverlay();

            _settings.ThemeName = AppSettings.NormalizeThemeName(themeName);
            AppSettingsStore.Save(_settings);
            ApplyThemeResources();
            RebuildLayoutAfterThemeChange();

            if (dialog != null)
            {
                dialog.Background = Brush("Bg");
                dialog.Foreground = Brush("Text");
                dialog.Content = BuildSettingsContent(dialog);
            }
            else if (reopenIntegratedSettings)
                ShowSettingsDialog();
        }

        private void ApplyDefaultSortSetting(string mode, bool descending)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.DefaultSortMode = AppSettings.NormalizeSortMode(mode);
            _settings.DefaultSortDescending = descending;
            AppSettingsStore.Save(_settings);

            if (_currentSession != null)
            {
                _currentSession.SortMode = _settings.DefaultSortMode;
                _currentSession.SortDescending = descending;
            }
            ApplySort(_settings.DefaultSortMode, descending);
        }

        private void ApplyWaveformZoomSensitivitySetting(double sensitivity)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.WaveformZoomSensitivity = sensitivity;
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            WaveformView.ZoomSensitivity = _settings.WaveformZoomSensitivity;
            if (_mainWaveform != null)
                _mainWaveform.InvalidateVisual();
        }

        private void ApplyExportFileNameModeSetting(string mode)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.ExportFileNameMode = AppSettings.NormalizeExportFileNameMode(mode);
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            WavFile.UseCustomExportFileName = _settings.ExportFileNameMode == "custom";
            WavFile.CustomExportFileNamePattern = _settings.ExportFileNamePattern;
        }

        private void ApplyExportFileNamePatternSetting(string pattern)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.ExportFileNamePattern = WavFile.NormalizeExportFileNamePattern(pattern);
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            WavFile.CustomExportFileNamePattern = _settings.ExportFileNamePattern;
        }

        private void ApplyExportFilePathModeSetting(string mode)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.ExportFilePathMode = AppSettings.NormalizeExportFilePathMode(mode);
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            ApplyExportFilePathRuntimeSettings();
            ReloadClipManagerAfterExportPathChange();
        }

        private void ApplyExportFilePathRootSetting(string path)
        {
            if (_settings == null)
                _settings = new AppSettings();

            _settings.ExportFilePathRoot = WavFile.NormalizeExportRootDirectory(path);
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            ApplyExportFilePathRuntimeSettings();
            ReloadClipManagerAfterExportPathChange();
        }

        private void ApplyExportFilePathRuntimeSettings()
        {
            if (_settings == null)
                _settings = new AppSettings();

            WavFile.UseCustomExportRootDirectory = _settings.ExportFilePathMode == "custom";
            WavFile.CustomExportRootDirectory = _settings.ExportFilePathRoot;
        }

        internal bool EnsureExportPathAvailable(bool notify)
        {
            if (_settings == null)
                _settings = new AppSettings();

            if (_settings.ExportFilePathMode != "custom")
                return false;

            string root = WavFile.NormalizeExportRootDirectory(_settings.ExportFilePathRoot);
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root) || !CanUseExportRootDirectory(root))
            {
                ResetExportPathToDefault(root, notify);
                return true;
            }

            return false;
        }

        private bool CanUseExportRootDirectory(string root)
        {
            try
            {
                string voiceClips = Path.Combine(root, "VoiceClips");
                Directory.CreateDirectory(voiceClips);
                string probe = Path.Combine(voiceClips, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "ok", Encoding.UTF8);
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void ResetExportPathToDefault(string root, bool notify)
        {
            _settings.ExportFilePathMode = "default";
            _settings.ExportFilePathRoot = "";
            _settings.Normalize();
            AppSettingsStore.Save(_settings);
            ApplyExportFilePathRuntimeSettings();
            ReloadClipManagerAfterExportPathChange();

            if (notify)
            {
                string message = "설정된 커스텀 내보내기 경로를 찾을 수 없거나 쓸 수 없습니다.\n" +
                    "기본 경로(VoiceClipDesk\\VoiceClips)로 되돌립니다.";
                if (!String.IsNullOrWhiteSpace(root))
                    message += "\n\n경로: " + root;
                AppDialog.ShowNotice(this, "내보내기 경로 재설정", message);
            }
        }

        private void ReloadClipManagerAfterExportPathChange()
        {
            if (!IsClipManagerMode() || _currentSession == null)
                return;

            _currentSession.AudioFolder = WavFile.GetVoiceClipsRootDirectory();
            ReloadEntries();
        }

        private void ApplyInterfaceScale()
        {
            if (_rootLayout == null)
                return;

            double scale = _settings == null ? 1.0 : _settings.InterfaceScale;
            _rootLayout.LayoutTransform = new ScaleTransform(scale, scale);
        }

        private void ApplyThemeResources()
        {
            if (Application.Current != null)
            {
                Application.Current.Resources.MergedDictionaries.Clear();
                Application.Current.Resources.MergedDictionaries.Add(Theme.Create(_settings == null ? "midnight" : _settings.ThemeName));
            }
            Background = Brush("Bg");
            Foreground = Brush("Text");
        }

        private void RebuildLayoutAfterThemeChange()
        {
            SaveCurrentLibrarySessionState();
            Content = BuildLayout();
            ApplyInterfaceScale();
            UpdateActiveSessionView();
        }

        private ObservableCollection<CategoryRule> CloneCategoryRules()
        {
            return new ObservableCollection<CategoryRule>(
                _categoryRules.Select(delegate (CategoryRule rule)
                {
                    return new CategoryRule { Keyword = rule.Keyword, DisplayName = rule.DisplayName };
                }));
        }

        private void ShowCategorySettingsDialog()
        {
            FrameworkElement content = (FrameworkElement)BuildCategorySettingsContent(CloneCategoryRules(), null);
            content.Width = 720;
            content.Height = 520;
            ShowAppModalContent(content, false);
        }

        private UIElement BuildCategorySettingsContent(ObservableCollection<CategoryRule> rules, Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel header = new StackPanel();
            header.Children.Add(Text("분류 세부 설정", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text("파일명에 들어간 키워드와 목록에 표시할 분류명을 행 단위로 관리합니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 12);
            help.TextWrapping = TextWrapping.Wrap;
            header.Children.Add(help);
            root.Children.Add(header);

            Grid input = new Grid();
            input.Margin = new Thickness(0, 0, 0, 12);
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox keywordBox = new TextBox();
            keywordBox.Height = 38;
            keywordBox.Margin = new Thickness(0, 0, 8, 0);
            keywordBox.ToolTip = "파일명에 포함될 키워드";
            keywordBox.Text = "";
            keywordBox.VerticalContentAlignment = VerticalAlignment.Center;
            input.Children.Add(keywordBox);

            TextBox displayBox = new TextBox();
            displayBox.Height = 38;
            displayBox.Margin = new Thickness(0, 0, 8, 0);
            displayBox.ToolTip = "목록에 표시할 분류명";
            displayBox.VerticalContentAlignment = VerticalAlignment.Center;
            Grid.SetColumn(displayBox, 1);
            input.Children.Add(displayBox);

            Button add = Button("추가");
            add.MinWidth = 82;
            add.Click += delegate
            {
                string keyword = keywordBox.Text == null ? "" : keywordBox.Text.Trim();
                string display = displayBox.Text == null ? "" : displayBox.Text.Trim();
                if (String.IsNullOrEmpty(keyword) || String.IsNullOrEmpty(display))
                    return;

                rules.Add(new CategoryRule { Keyword = keyword, DisplayName = display });
                keywordBox.Text = "";
                displayBox.Text = "";
                keywordBox.Focus();
            };
            Grid.SetColumn(add, 2);
            input.Children.Add(add);
            Grid.SetRow(input, 1);
            root.Children.Add(input);

            DataGrid grid = CreateSheetGrid();
            grid.ItemsSource = rules;
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "파일명 키워드",
                Binding = new Binding("Keyword"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 180
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "표시 이름",
                Binding = new Binding("DisplayName"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 160
            });
            grid.Columns.Add(CreateDeleteRuleColumn(rules));
            Grid.SetRow(grid, 2);
            root.Children.Add(grid);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 14, 0, 0);
            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate
            {
                if (dialog != null)
                    dialog.DialogResult = false;
                else
                    CloseActiveIntegratedModal();
            };
            Button save = Button("저장");
            save.MinWidth = 92;
            save.Background = Brush("Accent");
            save.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            save.Click += delegate
            {
                _categoryRules = rules
                    .Where(delegate (CategoryRule rule)
                    {
                        return rule != null &&
                            !String.IsNullOrWhiteSpace(rule.Keyword) &&
                            !String.IsNullOrWhiteSpace(rule.DisplayName);
                    })
                    .Select(delegate (CategoryRule rule)
                    {
                        return new CategoryRule
                        {
                            Keyword = rule.Keyword.Trim(),
                            DisplayName = rule.DisplayName.Trim()
                        };
                    })
                    .ToList();
                CategoryRuleStore.Save(_categoryRules);
                ReapplyGroups();
                if (dialog != null)
                    dialog.DialogResult = true;
                else
                    CloseActiveIntegratedModal();
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(save);
            Grid.SetRow(buttons, 3);
            root.Children.Add(buttons);

            shell.Child = root;
            return shell;
        }

        private DataGrid CreateSheetGrid()
        {
            DataGrid grid = new DataGrid();
            grid.AutoGenerateColumns = false;
            grid.CanUserAddRows = false;
            grid.CanUserDeleteRows = false;
            grid.HeadersVisibility = DataGridHeadersVisibility.Column;
            grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            grid.Background = Brush("Surface2");
            grid.Foreground = Brush("Text");
            grid.BorderBrush = Brush("Line");
            grid.BorderThickness = new Thickness(1);
            grid.RowHeight = 40;
            grid.ColumnHeaderHeight = 34;
            grid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            grid.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            return grid;
        }

        private DataGridTemplateColumn CreateDeleteRuleColumn(ObservableCollection<CategoryRule> rules)
        {
            DataGridTemplateColumn column = new DataGridTemplateColumn();
            column.Header = "";
            column.Width = new DataGridLength(86);

            FrameworkElementFactory factory = new FrameworkElementFactory(typeof(Button));
            factory.SetValue(ContentControl.ContentProperty, "삭제");
            factory.SetValue(FrameworkElement.MinWidthProperty, 62.0);
            factory.SetValue(Control.PaddingProperty, new Thickness(8, 4, 8, 4));
            factory.AddHandler(System.Windows.Controls.Button.ClickEvent, new RoutedEventHandler(delegate (object sender, RoutedEventArgs e)
            {
                FrameworkElement element = sender as FrameworkElement;
                CategoryRule rule = element == null ? null : element.DataContext as CategoryRule;
                if (rule != null)
                    rules.Remove(rule);
            }));

            DataTemplate template = new DataTemplate();
            template.VisualTree = factory;
            column.CellTemplate = template;
            return column;
        }

        private void ReapplyGroups()
        {
            foreach (VoiceEntry entry in _entries)
                ApplyGroup(entry);
            BuildFilters();
            RefreshView();
        }

        private ContextMenu BuildSortMenu()
        {
            ContextMenu menu = CreateAppContextMenu();
            menu.Items.Add(SortMenuItem("파일 이름", "file"));
            menu.Items.Add(SortMenuItem("대사", "text"));
            menu.Items.Add(SortMenuItem("길이", "length"));
            StyleAppContextMenuItems(menu);
            return menu;
        }

        private ContextMenu BuildSortDirectionMenu()
        {
            ContextMenu menu = CreateAppContextMenu();
            menu.Items.Add(SortDirectionMenuItem("오름차순", false));
            menu.Items.Add(SortDirectionMenuItem("내림차순", true));
            StyleAppContextMenuItems(menu);
            return menu;
        }

        private MenuItem SortMenuItem(string label, string mode)
        {
            MenuItem item = new MenuItem();
            item.Header = (_sortMode == mode ? "✓ " : "") + label;
            item.Tag = mode;
            item.Click += delegate { ApplySort((string)item.Tag, _sortDescending); };
            return item;
        }

        private MenuItem SortDirectionMenuItem(string label, bool descending)
        {
            MenuItem item = new MenuItem();
            item.Header = (_sortDescending == descending ? "✓ " : "") + label;
            item.Tag = descending;
            item.Click += delegate { ApplySortDirection((bool)item.Tag); };
            return item;
        }

        private void ApplySortDirection(bool descending)
        {
            ApplySort(_sortMode, descending);
        }

        private void ApplySort(string mode)
        {
            ApplySort(mode, false);
        }

        private void ApplySort(string mode, bool descending)
        {
            _sortMode = mode;
            _sortDescending = descending;
            if (_view != null)
            {
                using (_view.DeferRefresh())
                {
                    ListSortDirection direction = descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
                    _view.SortDescriptions.Clear();
                    if (mode == "text")
                        _view.SortDescriptions.Add(new SortDescription("DisplayText", direction));
                    else if (mode == "length")
                        _view.SortDescriptions.Add(new SortDescription("DurationSeconds", direction));
                    else
                        _view.SortDescriptions.Add(new SortDescription("FileName", direction));
                }
            }

            UpdateSortButton();
            RefreshView();
        }

        private void UpdateSortButton()
        {
            if (_sortButton == null)
                return;

            if (_sortMode == "text")
                _sortButton.Content = "대사";
            else if (_sortMode == "length")
                _sortButton.Content = "길이";
            else
                _sortButton.Content = "파일 이름";

            if (_sortDirectionButton != null)
                _sortDirectionButton.Content = _sortDescending ? "내림차순" : "오름차순";
        }

        private void ToggleSidebar()
        {
            SetSidebarCollapsed(!_sidebarCollapsed, false);
        }

        private void SetSidebarCollapsed(bool collapsed, bool animate)
        {
            if (_sideColumn == null || _sidePanel == null)
                return;

            double current = CurrentSidebarWidth();
            double sidebarMax = CalculateSidebarMaxWidth();
            if (!collapsed && _lastSidebarWidth < SidebarMinWidth)
                _lastSidebarWidth = SidebarDefaultWidth;
            if (collapsed && current > 24)
                _lastSidebarWidth = ClampDouble(current, SidebarMinWidth, sidebarMax);

            double target = collapsed ? 0 : ClampDouble(_lastSidebarWidth, SidebarMinWidth, sidebarMax);
            _sidebarCollapsed = collapsed;
            TranslateTransform sideTransform = EnsureSidebarTransform();
            sideTransform.BeginAnimation(TranslateTransform.XProperty, null);
            _sidePanel.BeginAnimation(UIElement.OpacityProperty, null);
            if (_sideSplitter != null)
                _sideSplitter.BeginAnimation(UIElement.OpacityProperty, null);
            if (_sidebarToggleButton != null)
                _sidebarToggleButton.Content = "☰";

            _sideColumn.BeginAnimation(ColumnDefinition.WidthProperty, null);
            SetCollapsedWorkspaceLayout(collapsed);
            _sideColumn.Width = new GridLength(target);
            _sidePanel.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            if (_sideSplitter != null)
                _sideSplitter.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            RestoreSidebarLayout();
            _sidePanel.Opacity = 1;
            sideTransform.X = 0;
        }

        private void SetCollapsedWorkspaceLayout(bool collapsed)
        {
            if (_sideColumn != null)
            {
                if (collapsed)
                {
                    _sideColumn.MinWidth = 0;
                    _sideColumn.MaxWidth = 0;
                }
                else
                {
                    _sideColumn.MinWidth = SidebarMinWidth;
                    _sideColumn.MaxWidth = CalculateSidebarMaxWidth();
                }
            }
            if (_sideSplitterColumn != null)
                _sideSplitterColumn.Width = new GridLength(collapsed ? 0 : SplitterSize);
            if (_workspaceShell != null)
                _workspaceShell.Margin = collapsed ? new Thickness(0) : new Thickness(6, 0, 0, 0);
            ApplyResizeLimits();
        }

        private void ApplyResizeLimits()
        {
            ApplySidebarResizeLimits();
            ApplyWorkspaceRowResizeLimits();
        }

        private void ApplySidebarResizeLimits()
        {
            if (_sideColumn == null)
                return;

            if (_sidebarCollapsed)
            {
                _sideColumn.MinWidth = 0;
                _sideColumn.MaxWidth = 0;
                return;
            }

            double maxWidth = CalculateSidebarMaxWidth();
            _sideColumn.MinWidth = Math.Min(SidebarMinWidth, maxWidth);
            _sideColumn.MaxWidth = maxWidth;

            double current = _sideColumn.Width.IsAbsolute ? _sideColumn.Width.Value : CurrentSidebarWidth();
            double clamped = ClampDouble(current, _sideColumn.MinWidth, _sideColumn.MaxWidth);
            if (Math.Abs(current - clamped) > 0.5 || !_sideColumn.Width.IsAbsolute)
                _sideColumn.Width = new GridLength(clamped);
            _lastSidebarWidth = clamped;
        }

        private void ApplyWorkspaceRowResizeLimits()
        {
            if (_workspaceListRow == null || _workspaceEditorRow == null)
                return;

            double available = _workspaceListRow.ActualHeight + _workspaceEditorRow.ActualHeight;
            if (_workspaceGrid != null && _workspaceGrid.ActualHeight > 0)
            {
                double fixedRows = 0;
                foreach (RowDefinition row in _workspaceGrid.RowDefinitions)
                {
                    if (row != _workspaceListRow && row != _workspaceEditorRow)
                        fixedRows += row.ActualHeight;
                }
                available = Math.Max(available, Math.Max(0, _workspaceGrid.ActualHeight - fixedRows));
            }
            if (available <= 0)
                available = 620;

            double listMin = Math.Min(WorkspaceListMinHeight, Math.Max(140, available - 180));
            double editorMin = Math.Min(WorkspaceEditorMinHeight, Math.Max(200, available - listMin));
            double listMax = Math.Max(listMin, available - editorMin);
            double editorMax = Math.Max(editorMin, available - listMin);

            _workspaceListRow.MinHeight = listMin;
            _workspaceEditorRow.MinHeight = editorMin;
            _workspaceListRow.MaxHeight = listMax;
            _workspaceEditorRow.MaxHeight = editorMax;

            ClampRowHeight(_workspaceListRow);
            ClampRowHeight(_workspaceEditorRow);
        }

        private void ClampRowHeight(RowDefinition row)
        {
            if (row == null || !row.Height.IsAbsolute)
                return;

            double clamped = ClampDouble(row.Height.Value, row.MinHeight, row.MaxHeight);
            if (Math.Abs(row.Height.Value - clamped) > 0.5)
                row.Height = new GridLength(clamped);
        }

        private double CurrentSidebarWidth()
        {
            if (_sideColumn == null)
                return SidebarDefaultWidth;
            if (_sideColumn.ActualWidth > 0)
                return _sideColumn.ActualWidth;
            if (_sideColumn.Width.IsAbsolute)
                return _sideColumn.Width.Value;
            return SidebarDefaultWidth;
        }

        private double CalculateSidebarMaxWidth()
        {
            double max = SidebarMaxWidth;
            if (_bodyGrid != null && _bodyGrid.ActualWidth > 0)
                max = Math.Min(max, Math.Max(SidebarMinWidth, _bodyGrid.ActualWidth - SplitterSize - WorkspaceMinWidth));
            return Math.Max(SidebarMinWidth, max);
        }

        private static double ClampDouble(double value, double min, double max)
        {
            if (max < min)
                max = min;
            if (value < min)
                return min;
            if (value > max)
                return max;
            return value;
        }

        private TranslateTransform EnsureSidebarTransform()
        {
            TranslateTransform transform = _sidePanel.RenderTransform as TranslateTransform;
            if (transform == null)
            {
                transform = new TranslateTransform();
                _sidePanel.RenderTransform = transform;
            }
            return transform;
        }

        private void RestoreSidebarLayout()
        {
            Grid.SetColumn(_sidePanel, 0);
            Grid.SetColumnSpan(_sidePanel, 1);
            Panel.SetZIndex(_sidePanel, 0);
            _sidePanel.Width = Double.NaN;
            _sidePanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        private UIElement BuildEmbeddedEditor()
        {
            Border shell = new Border();
            shell.Margin = new Thickness(0);
            shell.Padding = new Thickness(16, 14, 16, 14);
            shell.Background = Brush("Surface2");
            shell.BorderBrush = Brush("Line");
            shell.BorderThickness = new Thickness(0, 1, 0, 0);

            Grid editor = new Grid();
            editor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            editor.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            editor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _editorTitle = Text("클립을 선택하세요", 15, FontWeights.Bold, "Text");
            _editorTitle.TextTrimming = TextTrimming.CharacterEllipsis;
            header.Children.Add(_editorTitle);
            _editorMeta = Text("", 12, FontWeights.Normal, "Muted");
            _editorMeta.Margin = new Thickness(18, 2, 0, 0);
            _editorMeta.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_editorMeta, 1);
            header.Children.Add(_editorMeta);
            Grid.SetRow(header, 0);
            editor.Children.Add(header);

            Border waveShell = new Border();
            waveShell.Background = Brush("Surface");
            waveShell.BorderBrush = Brush("Line");
            waveShell.BorderThickness = new Thickness(1);
            waveShell.CornerRadius = new CornerRadius(8);
            waveShell.Margin = new Thickness(0, 12, 0, 12);
            waveShell.Padding = new Thickness(8);

            Grid waveGrid = new Grid();
            waveGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            waveGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _mainWaveform = new WaveformView();
            _mainWaveform.MinHeight = 160;
            _mainWaveform.SelectionChanged += delegate { UpdateEditorRange(); };
            _mainWaveform.ViewChanged += delegate { SyncMainWaveScroll(); };
            waveGrid.Children.Add(_mainWaveform);

            _mainWaveScroll = new ScrollBar();
            _mainWaveScroll.Orientation = Orientation.Horizontal;
            _mainWaveScroll.Height = 14;
            _mainWaveScroll.Margin = new Thickness(2, 6, 2, 0);
            _mainWaveScroll.Minimum = 0;
            _mainWaveScroll.Visibility = Visibility.Collapsed;
            _mainWaveScroll.Background = Brush("Surface2");
            _mainWaveScroll.Foreground = Brush("Accent");
            _mainWaveScroll.ValueChanged += delegate (object sender, RoutedPropertyChangedEventArgs<double> e)
            {
                if (!_syncingMainWaveScroll && _mainWaveform != null)
                    _mainWaveform.ScrollTo(e.NewValue);
            };
            Grid.SetRow(_mainWaveScroll, 1);
            waveGrid.Children.Add(_mainWaveScroll);

            waveShell.Child = waveGrid;
            Grid.SetRow(waveShell, 1);
            editor.Children.Add(waveShell);

            Grid controls = new Grid();
            controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel();
            _editorRange = Text("0.000s - 0.000s / 0.000s", 15, FontWeights.Bold, "Text");
            _editorRange.Foreground = Brush("Accent");
            _editorHelpText = Text("파형 위를 드래그해 범위를 만들고, 양쪽 핸들을 잡아 미세 조정하세요.", 12, FontWeights.Normal, "Muted");
            _editorHelpText.Margin = new Thickness(0, 4, 0, 0);
            _editorHelpText.TextWrapping = TextWrapping.Wrap;
            left.Children.Add(_editorRange);
            left.Children.Add(_editorHelpText);
            controls.Children.Add(left);

            WrapPanel buttons = new WrapPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            _editorPlayButton = Button("▶ 재생");
            _editorPlayButton.MinWidth = 112;
            _editorPlayButton.Margin = new Thickness(8, 0, 0, 0);
            _editorPlayButton.Click += delegate { ToggleWholePlayback(); };
            _editorSelectionPlayButton = Button("선택 영역만 재생");
            _editorSelectionPlayButton.MinWidth = 148;
            _editorSelectionPlayButton.Margin = new Thickness(8, 0, 0, 0);
            _editorSelectionPlayButton.Click += delegate { ToggleSelectionPlayback(); };
            _editorSaveButton = Button("파일로 저장");
            _editorSaveButton.MinWidth = 128;
            _editorSaveButton.Margin = new Thickness(8, 0, 0, 0);
            _editorSaveButton.Click += delegate { SaveEditorSelection(); };
            _editorDragButton = Button("드래그 내보내기");
            _editorDragButton.MinWidth = 154;
            _editorDragButton.Margin = new Thickness(8, 0, 0, 0);
            _editorDragButton.Background = Brush("Accent");
            _editorDragButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _editorDragButton.PreviewMouseLeftButtonDown += delegate { _dragStart = Mouse.GetPosition(_editorDragButton); };
            _editorDragButton.PreviewMouseMove += DragEditorSelection;
            buttons.Children.Add(_editorPlayButton);
            buttons.Children.Add(_editorSelectionPlayButton);
            buttons.Children.Add(_editorSaveButton);
            buttons.Children.Add(_editorDragButton);
            Grid.SetColumn(buttons, 1);
            controls.Children.Add(buttons);

            Grid.SetRow(controls, 2);
            editor.Children.Add(controls);
            shell.Child = editor;
            SetEditorEnabled(false);
            return shell;
        }

        private ContextMenu BuildContextMenu()
        {
            ContextMenu menu = CreateAppContextMenu();
            if (IsClipManagerMode())
            {
                MenuItem rename = new MenuItem { Header = "파일 이름 변경" };
                rename.Click += delegate { RenameSelectedClipFile(); };
                menu.Items.Add(rename);

                MenuItem delete = new MenuItem { Header = "삭제하기" };
                delete.Click += delegate { DeleteSelectedClipFile(true); };
                menu.Items.Add(delete);
                StyleAppContextMenuItems(menu);
                return menu;
            }

            MenuItem edit = new MenuItem { Header = "대사 변경" };
            edit.Click += delegate { EditSelectedDialogue(); };
            menu.Items.Add(edit);
            StyleAppContextMenuItems(menu);
            return menu;
        }

        private void RenameSelectedClipFile()
        {
            VoiceEntry entry = SelectedEntry();
            if (entry == null)
                return;

            string renamed = ShowClipRenameDialog(entry);
            if (renamed == null)
                return;
            RenameClipFile(entry, renamed);
        }

        private string ShowClipRenameDialog(VoiceEntry entry)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 460;

            StackPanel stack = new StackPanel();
            stack.Children.Add(Text("파일 이름 변경", 16, FontWeights.Bold, "Text"));
            TextBlock help = Text(".wav 확장자는 자동으로 유지됩니다.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 12);
            stack.Children.Add(help);

            Grid input = new Grid();
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox box = new TextBox();
            box.Text = Path.GetFileNameWithoutExtension(entry.FileName);
            box.MinHeight = 42;
            box.Height = 42;
            box.FontSize = 14;
            box.Padding = new Thickness(12, 0, 12, 0);
            box.VerticalContentAlignment = VerticalAlignment.Center;
            input.Children.Add(box);
            TextBlock ext = Text(".wav", 14, FontWeights.SemiBold, "Muted");
            ext.Margin = new Thickness(8, 0, 0, 0);
            ext.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(ext, 1);
            input.Children.Add(ext);
            stack.Children.Add(input);

            string result = null;
            DispatcherFrame frame = new DispatcherFrame();
            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 16, 0, 0);
            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate
            {
                CloseAppModalContent();
                frame.Continue = false;
            };
            Button ok = Button("저장");
            ok.MinWidth = 92;
            ok.Background = Brush("Accent");
            ok.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            ok.Click += delegate
            {
                result = box.Text;
                CloseAppModalContent();
                frame.Continue = false;
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);
            stack.Children.Add(buttons);

            shell.Child = stack;
            shell.Loaded += delegate
            {
                box.Focus();
                box.SelectAll();
            };
            shell.Unloaded += delegate { frame.Continue = false; };
            ShowAppModalContent(shell, false);
            Dispatcher.PushFrame(frame);
            return result;
        }

        private void RenameClipFile(VoiceEntry entry, string newBaseName)
        {
            if (entry == null || String.IsNullOrWhiteSpace(newBaseName))
                return;
            string safe = WavFile.MakeSafeFileNamePart(newBaseName);
            if (String.IsNullOrWhiteSpace(safe))
                return;

            string folder = Path.GetDirectoryName(entry.FilePath);
            string target = Path.Combine(folder, safe + ".wav");
            if (!WavFile.IsPathInsideVoiceClips(target) || File.Exists(target))
                return;

            ReleasePlayerBeforeFileMutation();
            File.Move(entry.FilePath, target);
            entry.FilePath = target;
            entry.FileName = Path.GetFileName(target);
            entry.Text = Path.GetFileNameWithoutExtension(target);
            entry.OriginalText = entry.Text;
            if (_editorTitle != null && entry == _currentEntry)
                _editorTitle.Text = entry.DisplayText;
            if (_editorMeta != null && entry == _currentEntry)
                _editorMeta.Text = entry.FileName + " · " + entry.DurationLabel;
            if (_view != null)
                _view.Refresh();
            BuildFilters();
        }

        private void DeleteSelectedClipFile(bool confirm)
        {
            VoiceEntry entry = SelectedEntry();
            if (entry == null)
                return;
            if (confirm)
            {
                if (!AppDialog.Confirm(this, "삭제 확인", "'" + entry.FileName + "' 파일을 삭제할까요?", "삭제", "취소"))
                    return;
            }
            if (!WavFile.IsPathInsideVoiceClips(entry.FilePath) || !File.Exists(entry.FilePath))
                return;

            DeleteClipEntries(new List<VoiceEntry> { entry });
        }

        private void DeleteMarkedClipFiles(bool confirm)
        {
            if (!IsClipManagerMode())
                return;

            List<VoiceEntry> marked = _entries.Where(e => e.IsMarked).ToList();
            if (marked.Count == 0)
                return;

            if (confirm)
            {
                if (!AppDialog.Confirm(this,
                    "삭제 확인",
                    "선택한 " + marked.Count.ToString(CultureInfo.InvariantCulture) + "개 클립을 삭제할까요?",
                    "삭제",
                    "취소"))
                    return;
            }

            DeleteClipEntries(marked);
        }

        private void ClearMarkedClipFiles()
        {
            foreach (VoiceEntry entry in _entries)
                entry.IsMarked = false;
            if (_grid != null)
                _grid.Items.Refresh();
            UpdateClipSelectionBar();
        }

        private void SelectAllVisibleClipFiles()
        {
            if (!IsClipManagerMode())
                return;

            IEnumerable<VoiceEntry> visible = _view == null ? _entries : _view.Cast<VoiceEntry>();
            foreach (VoiceEntry entry in visible.ToList())
                entry.IsMarked = true;
            if (_grid != null)
                _grid.Items.Refresh();
            UpdateClipSelectionBar();
        }

        private void ClipSelectionCheckPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsClipManagerMode())
                return;

            CheckBox check = sender as CheckBox;
            VoiceEntry entry = check == null ? null : check.DataContext as VoiceEntry;
            if (entry == null)
                return;

            bool marked = !entry.IsMarked;
            entry.IsMarked = marked;
            check.IsChecked = marked;
            e.Handled = true;
            UpdateClipSelectionBar();
        }

        private void ClipSelectionCheckChanged(object sender, RoutedEventArgs e)
        {
            CheckBox check = sender as CheckBox;
            VoiceEntry entry = check == null ? null : check.DataContext as VoiceEntry;
            if (entry != null)
                entry.IsMarked = check.IsChecked == true;
            UpdateClipSelectionBar();
        }

        private void UpdateClipSelectionBar()
        {
            if (_clipSelectionBar == null || _clipSelectionCountText == null)
                return;

            int count = IsClipManagerMode() ? _entries.Count(e => e.IsMarked) : 0;
            _clipSelectionCountText.Text = "선택 " + count.ToString(CultureInfo.InvariantCulture) + "개";
            _clipSelectionBar.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_clipSelectionDeleteButton != null)
                _clipSelectionDeleteButton.IsEnabled = count > 0;
        }

        private void DeleteClipEntries(List<VoiceEntry> entries)
        {
            if (entries == null || entries.Count == 0)
                return;

            using (ErrorReportService.BeginUiOperation("클립 삭제", entries.Count.ToString(CultureInfo.InvariantCulture) + "개"))
            {
                ReleasePlayerBeforeFileMutation();
                foreach (VoiceEntry entry in entries.ToList())
                {
                    if (entry == null || String.IsNullOrEmpty(entry.FilePath) || !WavFile.IsPathInsideVoiceClips(entry.FilePath))
                        continue;

                    string folder = Path.GetDirectoryName(entry.FilePath);
                    if (File.Exists(entry.FilePath))
                        File.Delete(entry.FilePath);
                    entry.IsMarked = false;
                    _entries.Remove(entry);
                    TryDeleteDirectoryIfEmpty(folder);
                }

                _currentEntry = null;
                _currentData = null;
                if (_mainWaveform != null)
                {
                    _mainWaveform.Samples = null;
                    _mainWaveform.Duration = 0;
                    _mainWaveform.SelectionStart = 0;
                    _mainWaveform.SelectionEnd = 0;
                    _mainWaveform.PlaybackPosition = -1;
                    _mainWaveform.InvalidateVisual();
                }
                SetEditorEnabled(false);
                BuildFilters();
                RefreshView();
                UpdateClipSelectionBar();
            }
        }

        private void EditSelectedDialogue()
        {
            VoiceEntry entry = SelectedEntry();
            if (entry == null)
                return;

            string edited = ShowDialogueEditDialog(entry);
            if (edited == null)
                return;

            ApplyDialogueChange(entry, edited, true);
        }

        private string ShowDialogueEditDialog(VoiceEntry entry)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            shell.MinWidth = 460;

            StackPanel stack = new StackPanel();
            TextBlock title = Text("대사 변경", 16, FontWeights.Bold, "Text");
            stack.Children.Add(title);

            TextBlock file = Text(entry.FileName, 12, FontWeights.Normal, "Muted");
            file.Margin = new Thickness(0, 4, 0, 12);
            stack.Children.Add(file);

            TextBox box = new TextBox();
            box.Text = entry.Text ?? "";
            box.MinHeight = 94;
            box.MinWidth = 420;
            box.AcceptsReturn = true;
            box.TextWrapping = TextWrapping.Wrap;
            box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            box.Padding = new Thickness(10);
            box.Background = Brush("Surface2");
            box.Foreground = Brush("Text");
            box.BorderBrush = Brush("Line");
            box.BorderThickness = new Thickness(1);
            stack.Children.Add(box);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 14, 0, 0);

            Button cancel = Button("취소");
            cancel.MinWidth = 82;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            Button ok = Button("변경");
            ok.MinWidth = 92;
            ok.Background = Brush("Accent");
            ok.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));

            string result = null;
            bool accepted = false;
            DispatcherFrame frame = new DispatcherFrame();
            cancel.Click += delegate
            {
                CloseAppModalContent();
                frame.Continue = false;
            };
            ok.Click += delegate
            {
                result = box.Text == null ? "" : box.Text.Trim();
                accepted = true;
                CloseAppModalContent();
                frame.Continue = false;
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);
            stack.Children.Add(buttons);

            shell.Child = stack;
            shell.Loaded += delegate { box.Focus(); box.SelectAll(); };
            shell.Unloaded += delegate { frame.Continue = false; };
            ShowAppModalContent(shell, false);
            Dispatcher.PushFrame(frame);
            return accepted ? result : null;
        }

        private void ApplyDialogueChange(VoiceEntry entry, string newText, bool persist)
        {
            if (entry == null)
                return;

            string normalized = newText == null ? "" : newText.Trim();
            if (entry.OriginalText == null)
                entry.OriginalText = entry.Text ?? "";
            entry.Text = normalized;
            if (persist)
            {
                string original = entry.OriginalText ?? "";
                string dialogueKey = DialogueMapKey(entry);
                if (String.Equals(original, normalized, StringComparison.Ordinal))
                {
                    _pendingDialogueChanges.Remove(dialogueKey);
                }
                else
                {
                    _pendingDialogueChanges[dialogueKey] = new DialogueChange
                    {
                        Entry = entry,
                        OriginalText = original,
                        NewText = normalized
                    };
                }
            }

            if (_currentEntry == entry && _editorTitle != null)
                _editorTitle.Text = entry.DisplayText;
            UpdatePendingDialogueBar();
            RefreshView();
            BuildFilters();
        }

        private bool HasPendingDialogueChanges()
        {
            return _pendingDialogueChanges != null && _pendingDialogueChanges.Count > 0;
        }

        private void UpdatePendingDialogueBar()
        {
            int count = _pendingDialogueChanges == null ? 0 : _pendingDialogueChanges.Count;
            if (_pendingDialogueBar != null)
                _pendingDialogueBar.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_pendingDialogueCountText != null)
                _pendingDialogueCountText.Text = "대사 변경 " + count.ToString(CultureInfo.InvariantCulture) + "개";
        }

        private void ApplyPendingDialogueChanges()
        {
            if (!HasPendingDialogueChanges())
                return;

            try
            {
                EnsureDialogueTextPath();
                foreach (DialogueChange change in _pendingDialogueChanges.Values.ToList())
                {
                    SaveDialogueChange(change.Entry, change.NewText);
                    if (change.Entry != null)
                        change.Entry.OriginalText = change.NewText ?? "";
                }
                _pendingDialogueChanges.Clear();
                UpdatePendingDialogueBar();
                if (_currentSession != null)
                    _currentSession.TxtPath = _txtPath;
                RecentLibraryStore.Save(CurrentLibraryRootFolder(), _txtPath);
                UpdateLibrarySetupState();
                RenderLibraryTabs();
                RefreshView();
                BuildFilters();
            }
            catch (Exception ex)
            {
                AppDialog.ShowNotice(this, "저장 실패", "대사 TXT 저장 중 문제가 생겼습니다.\n" + ex.Message);
            }
        }

        private void CancelPendingDialogueChanges()
        {
            if (!HasPendingDialogueChanges())
                return;

            foreach (DialogueChange change in _pendingDialogueChanges.Values.ToList())
            {
                if (change.Entry != null)
                    change.Entry.Text = change.OriginalText ?? "";
            }
            _pendingDialogueChanges.Clear();
            UpdatePendingDialogueBar();
            if (_currentEntry != null && _editorTitle != null)
                _editorTitle.Text = _currentEntry.DisplayText;
            RefreshView();
            BuildFilters();
        }

        private void ShowPendingDialogueChangesDialog()
        {
            FrameworkElement content = (FrameworkElement)BuildPendingDialogueChangesContent(null);
            content.Width = 760;
            content.Height = 460;
            ShowAppModalContent(content, false);
        }

        private UIElement BuildPendingDialogueChangesContent(Window dialog)
        {
            Border shell = PanelBorder();
            shell.Padding = new Thickness(18);
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock title = Text("대사 변경 목록", 16, FontWeights.Bold, "Text");
            root.Children.Add(title);

            DataGrid grid = CreateSheetGrid();
            grid.IsReadOnly = true;
            grid.Margin = new Thickness(0, 14, 0, 14);
            grid.ItemsSource = _pendingDialogueChanges.Values
                .OrderBy(delegate (DialogueChange change) { return change.FileName; })
                .ToList();
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "파일",
                Binding = new Binding("FileName"),
                Width = new DataGridLength(220),
                MinWidth = 180
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "이전 대사",
                Binding = new Binding("OriginalTextDisplay"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 180
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "변경 대사",
                Binding = new Binding("NewTextDisplay"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 180
            });
            Grid.SetRow(grid, 1);
            root.Children.Add(grid);

            Button close = Button("닫기");
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.MinWidth = 82;
            close.Click += delegate
            {
                if (dialog != null)
                    dialog.Close();
                else
                    CloseAppModalContent();
            };
            Grid.SetRow(close, 2);
            root.Children.Add(close);

            shell.Child = root;
            return shell;
        }

        private void EnsureDialogueTextPath()
        {
            if (!String.IsNullOrEmpty(_txtPath))
                return;
            string rootFolder = CurrentLibraryRootFolder();
            if (String.IsNullOrEmpty(rootFolder) || !Directory.Exists(rootFolder))
                throw new InvalidOperationException("오디오 폴더가 없어 대사 TXT를 만들 수 없습니다.");

            _txtPath = Path.Combine(rootFolder, MakeSafeFileStem(Path.GetFileName(rootFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))) + "_text_database.txt");
            if (_currentSession != null)
                _currentSession.TxtPath = _txtPath;
        }

        private static string MakeSafeFileStem(string name)
        {
            string value = String.IsNullOrWhiteSpace(name) ? "library" : name;
            foreach (char c in Path.GetInvalidFileNameChars())
                value = value.Replace(c, '_');
            return value;
        }

        private static string DialogueMapKey(VoiceEntry entry)
        {
            if (entry == null)
                return "";
            return String.IsNullOrWhiteSpace(entry.RelativePath) ? entry.FileName : entry.RelativePath;
        }

        private static bool IsDialogueMapKeyForEntry(string key, VoiceEntry entry)
        {
            if (entry == null)
                return false;
            return String.Equals(key, DialogueMapKey(entry), StringComparison.OrdinalIgnoreCase) ||
                String.Equals(key, entry.FileName, StringComparison.OrdinalIgnoreCase);
        }

        private void SaveDialogueChange(VoiceEntry entry, string newText)
        {
            if (String.IsNullOrEmpty(_txtPath))
                EnsureDialogueTextPath();

            List<string> lines = File.Exists(_txtPath)
                ? File.ReadAllLines(_txtPath, Encoding.UTF8).ToList()
                : new List<string>();
            Regex linePattern = new Regex(@"^\s*(.+?)\s*:\s*(.*)$", RegexOptions.Compiled);
            bool replaced = false;
            string key = DialogueMapKey(entry);
            string replacement = key + " : " + (newText ?? "");

            for (int i = 0; i < lines.Count; i++)
            {
                Match match = linePattern.Match(lines[i]);
                if (match.Success && IsDialogueMapKeyForEntry(match.Groups[1].Value.Trim(), entry))
                {
                    lines[i] = replacement;
                    replaced = true;
                    break;
                }
            }

            if (!replaced)
                lines.Add(replacement);

            File.WriteAllLines(_txtPath, lines.ToArray(), Encoding.UTF8);
        }

        private void LoadEntries()
        {
            using (ErrorReportService.BeginUiOperation(IsClipManagerMode() ? "내보낸 클립 목록 로드" : "라이브러리 클립 목록 로드", _audioFolder))
            {
                if (IsClipManagerMode())
                {
                    LoadExportedClipEntries();
                    return;
                }

                _entries.Clear();
                _pendingDialogueChanges.Clear();
                UpdatePendingDialogueBar();
                _audioFolder = CurrentAudioFolder(_currentSession);
                Dictionary<string, string> lines = LoadDialogueMap(_txtPath);
                string[] audioFiles = AudioFile.EnumerateSupportedAudioFiles(_audioFolder).OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase).ToArray();
                int skipped = 0;
                foreach (string path in audioFiles)
                {
                    string name = Path.GetFileName(path);
                    string relativeKey = RelativePathFromRoot(path);
                    string dialogue = lines.ContainsKey(relativeKey) ? lines[relativeKey] : (lines.ContainsKey(name) ? lines[name] : "");
                    string workingPath;
                    if (!AudioFile.TryGetWorkingWav(path, out workingPath))
                    {
                        skipped++;
                        continue;
                    }
                    WavInfo info;
                    if (!TryReadUsableWavInfo(workingPath, out info))
                    {
                        skipped++;
                        continue;
                    }
                    VoiceEntry entry = new VoiceEntry();
                    entry.FileName = name;
                    entry.FilePath = workingPath;
                    entry.SourceFilePath = path;
                    entry.RelativePath = relativeKey;
                    entry.Text = dialogue;
                    entry.OriginalText = dialogue;
                    entry.DurationSeconds = info.DurationSeconds;
                    ApplyGroup(entry);
                    _entries.Add(entry);
                }

                _view = CollectionViewSource.GetDefaultView(_entries);
                _view.Filter = FilterEntry;
                _grid.ItemsSource = _view;
                ApplySort(_sortMode, _sortDescending);
                UpdateSkippedAudioStatus(skipped);
                BuildFilters();
                RefreshView();

                if (_entries.Count > 0)
                    _grid.SelectedIndex = 0;
            }
        }

        private void LoadExportedClipEntries()
        {
            _entries.Clear();
            _pendingDialogueChanges.Clear();
            UpdatePendingDialogueBar();
            string root = WavFile.GetVoiceClipsRootDirectory();
            Directory.CreateDirectory(root);
            int skipped = 0;

            foreach (string dir in Directory.GetDirectories(root, "*_Clip").OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
            {
                string group = ClipGroupNameFromDirectory(dir);
                foreach (string path in Directory.GetFiles(dir, "*.wav").OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
                {
                    WavInfo info;
                    if (!TryReadUsableWavInfo(path, out info))
                    {
                        skipped++;
                        continue;
                    }
                    VoiceEntry entry = new VoiceEntry();
                    entry.FileName = Path.GetFileName(path);
                    entry.FilePath = path;
                    entry.SourceFilePath = path;
                    entry.RelativePath = Path.GetFileName(path);
                    entry.Text = Path.GetFileNameWithoutExtension(path);
                    entry.OriginalText = entry.Text;
                    entry.DurationSeconds = info.DurationSeconds;
                    entry.Group = group;
                    entry.Episode = "";
                    _entries.Add(entry);
                }
            }

            _view = CollectionViewSource.GetDefaultView(_entries);
            _view.Filter = FilterEntry;
            _grid.ItemsSource = _view;
            ApplySort(_sortMode, _sortDescending);
            UpdateSkippedAudioStatus(skipped);
            BuildFilters();
            RefreshView();

            if (_entries.Count > 0)
                _grid.SelectedIndex = 0;
            else
                SetEditorEnabled(false);
        }

        private bool TryReadUsableWavInfo(string path, out WavInfo info)
        {
            info = null;
            try
            {
                info = WavFile.ReadInfo(path);
                return info.AudioFormat == 1 && info.BitsPerSample == 16;
            }
            catch
            {
                return false;
            }
        }

        private void UpdateSkippedAudioStatus(int skipped)
        {
            _lastRefreshLabel = skipped > 0
                ? "방금 전 · 읽기 실패 " + skipped.ToString(CultureInfo.InvariantCulture) + "개 제외"
                : "방금 전";
        }

        private string ClipGroupNameFromDirectory(string dir)
        {
            string name = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (name.EndsWith("_Clip", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - 5);
            return String.IsNullOrWhiteSpace(name) ? "클립" : name;
        }

        private Dictionary<string, string> LoadDialogueMap(string txt)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (String.IsNullOrEmpty(txt) || !File.Exists(txt))
                return map;

            Regex linePattern = new Regex(@"^\s*(.+?)\s*:\s*(.*)$", RegexOptions.Compiled);
            foreach (string line in File.ReadAllLines(txt, Encoding.UTF8))
            {
                Match m = linePattern.Match(line);
                if (m.Success)
                {
                    string key = m.Groups[1].Value.Trim();
                    string text = m.Groups[2].Value.Trim();
                    map[key] = text;
                    string normalized = NormalizeStoredRelativePath(key);
                    if (!String.IsNullOrEmpty(normalized))
                        map[normalized] = text;
                }
            }
            return map;
        }

        private void ApplyGroup(VoiceEntry entry)
        {
            foreach (CategoryRule rule in _categoryRules)
            {
                if (!String.IsNullOrWhiteSpace(rule.Keyword) &&
                    entry.FileName.IndexOf(rule.Keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    entry.Group = rule.DisplayName;
                    entry.Episode = "";
                    return;
                }
            }

            if (entry.FileName.StartsWith("Voice_Blanchet_", StringComparison.OrdinalIgnoreCase))
            {
                entry.Group = "voice";
                entry.Episode = "";
                return;
            }

            Match m = Regex.Match(entry.FileName, @"^_selective_([^_]+)_EP(\d+)_(\d+)_Blanchet\.(wav|mp3|m4a|flac|ogg|aac|wma)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                entry.Group = m.Groups[1].Value;
                entry.Episode = "EP" + m.Groups[2].Value;
                return;
            }

            entry.Group = "기타";
            entry.Episode = "";
        }

        private void BuildFilters()
        {
            _filterPanel.Children.Clear();
            if (_sideFooterPanel != null)
                _sideFooterPanel.Children.Clear();
            _filterButtons.Clear();
            bool clipMode = IsClipManagerMode();
            _filterPanel.Children.Add(Text(clipMode ? "내보낸 클립" : "라이브러리", 16, FontWeights.Bold, "Text"));
            TextBlock folder = Text(_audioFolder, 11, FontWeights.Normal, "Muted");
            folder.Margin = new Thickness(0, 4, 0, 8);
            folder.ToolTip = _audioFolder;
            _filterPanel.Children.Add(folder);
            AddFilter("전체", _entries.Count);

            foreach (var g in _entries.GroupBy(e => e.Group).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
                AddFilter(g.Key, g.Count());

            if (_sideFooterPanel != null)
                _sideFooterPanel.Children.Add(BuildStatusCard());
        }

        private UIElement BuildStatusCard()
        {
            Border card = new Border();
            card.Background = Brush("Surface2");
            card.BorderBrush = Brush("Line");
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.Padding = new Thickness(14);

            StackPanel stack = new StackPanel();
            DockPanel top = new DockPanel();
            top.LastChildFill = false;
            TextBlock statusTitle = Text("상태", 14, FontWeights.Bold, "Text");
            DockPanel.SetDock(statusTitle, Dock.Left);
            top.Children.Add(statusTitle);
            TextBlock ok = Text("정상", 12, FontWeights.SemiBold, "Accent");
            DockPanel.SetDock(ok, Dock.Right);
            top.Children.Add(ok);
            stack.Children.Add(top);

            int blank = _entries.Count(e => !e.HasText);
            double total = _entries.Sum(e => e.DurationSeconds);
            bool clipMode = IsClipManagerMode();
            if (!clipMode)
                stack.Children.Add(StatusLine("대사 없음", blank.ToString(CultureInfo.InvariantCulture) + "개"));
            stack.Children.Add(StatusLine("총 클립 수", _entries.Count.ToString(CultureInfo.InvariantCulture) + "개"));
            stack.Children.Add(StatusLine("총 길이", FormatDuration(total)));
            if (!clipMode)
                stack.Children.Add(StatusLine("대사 TXT", File.Exists(_txtPath) ? "연결됨" : "없음"));
            stack.Children.Add(StatusLine("마지막 업데이트", _lastRefreshLabel));
            card.Child = stack;
            return card;
        }

        private void AddFilter(string label, int count)
        {
            Button b = Button(label + "  " + count.ToString(CultureInfo.InvariantCulture));
            b.Tag = label;
            b.Margin = new Thickness(0, 10, 0, 0);
            b.MinHeight = 44;
            b.ToolTip = label;
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            if (IsClipManagerMode() && label != "전체")
                b.ContextMenu = BuildClipGroupContextMenu(label);
            b.Click += delegate
            {
                _activeGroup = (string)b.Tag;
                UpdateFilterButtonStyles();
                RefreshView();
            };
            _filterButtons.Add(b);
            _filterPanel.Children.Add(b);
            UpdateFilterButtonStyle(b);
        }

        private UIElement StatusLine(string label, string value)
        {
            DockPanel row = new DockPanel();
            row.LastChildFill = false;
            row.Margin = new Thickness(0, 12, 0, 0);
            TextBlock l = Text(label, 12, FontWeights.Normal, "Muted");
            DockPanel.SetDock(l, Dock.Left);
            row.Children.Add(l);
            TextBlock v = Text(value, 12, FontWeights.SemiBold, "Text");
            DockPanel.SetDock(v, Dock.Right);
            row.Children.Add(v);
            return row;
        }

        private ContextMenu BuildClipGroupContextMenu(string group)
        {
            ContextMenu menu = CreateAppContextMenu();
            MenuItem remove = new MenuItem { Header = "클립 전체 제거" };
            remove.Tag = group;
            remove.Click += delegate { DeleteClipGroup((string)remove.Tag, true); };
            menu.Items.Add(remove);
            StyleAppContextMenuItems(menu);
            return menu;
        }

        private void DeleteClipGroup(string group, bool confirm)
        {
            if (String.IsNullOrWhiteSpace(group))
                return;

            string dir = Path.Combine(WavFile.GetVoiceClipsRootDirectory(), group + "_Clip");
            if (!Directory.Exists(dir))
                return;
            if (confirm)
            {
                if (!AppDialog.Confirm(this, "삭제 확인", "'" + group + "' 클립을 모두 삭제할까요?", "삭제", "취소"))
                    return;
            }

            if (!WavFile.IsPathInsideVoiceClips(dir))
                return;
            using (ErrorReportService.BeginUiOperation("클립 그룹 삭제", group))
            {
                ReleasePlayerBeforeFileMutation();
                Directory.Delete(dir, true);
                ReloadEntries();
            }
        }

        private void ReleasePlayerBeforeFileMutation()
        {
            if (_playerTimer != null)
                _playerTimer.Stop();
            _hasPendingPlayback = false;
            _playerMediaReady = false;
            _loadedPlayerPath = null;
            _isPlaying = false;
            _playingSelectionOnly = false;
            if (_player != null)
                _player.Close();
            UpdatePlaybackButtons();
            if (_mainWaveform != null)
            {
                _mainWaveform.PlaybackPosition = -1;
                _mainWaveform.InvalidateVisual();
            }
        }

        private void UpdateFilterButtonStyles()
        {
            foreach (Button b in _filterButtons)
                UpdateFilterButtonStyle(b);
        }

        private void UpdateFilterButtonStyle(Button b)
        {
            string tag = b.Tag as string;
            bool active = tag == _activeGroup;
            b.Background = active ? Brush("AccentSurface") : Brush("Surface2");
            b.BorderBrush = active ? Brush("Accent") : Brush("Line");
            b.Foreground = active ? Brush("Text") : Brush("Text");
        }

        private void ReloadEntries()
        {
            if (!IsClipManagerMode() && HasPendingDialogueChanges())
            {
                AppDialog.ShowNotice(this, "변경 대기 중", "대사 변경을 적용하거나 취소한 뒤 새로고침해주세요.");
                return;
            }
            StopSelectionPlayback(true);
            _entries.Clear();
            _currentEntry = null;
            _currentData = null;
            _activeGroup = "전체";
            if (_mainWaveform != null)
            {
                _mainWaveform.Samples = null;
                _mainWaveform.Duration = 0;
                _mainWaveform.SelectionStart = 0;
                _mainWaveform.SelectionEnd = 0;
                _mainWaveform.PlaybackPosition = -1;
                _mainWaveform.InvalidateVisual();
            }
            if (_editorTitle != null) _editorTitle.Text = "클립을 선택하세요";
            if (_editorMeta != null) _editorMeta.Text = "";
            if (_editorRange != null) _editorRange.Text = "0.000s - 0.000s / 0.000s";
            SetEditorEnabled(false);
            _lastRefreshLabel = DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture);
            LoadEntries();
            UpdateLibrarySetupState();
            RenderLibraryTabs();
        }

        private bool FilterEntry(object obj)
        {
            VoiceEntry e = obj as VoiceEntry;
            if (e == null)
                return false;

            if (_activeGroup != "전체" && e.Group != _activeGroup)
                return false;

            string q = _searchBox == null ? "" : _searchBox.Text.Trim();
            if (String.IsNullOrEmpty(q))
                return true;

            return Contains(e.Text, q) || Contains(e.FileName, q) || Contains(e.Group, q) || Contains(e.Episode, q);
        }

        private static bool Contains(string value, string q)
        {
            if (value == null)
                return false;
            return value.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static string FormatDuration(double seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return ((int)t.TotalMinutes).ToString(CultureInfo.InvariantCulture) + ":" + t.Seconds.ToString("00", CultureInfo.InvariantCulture) + "." + t.Milliseconds.ToString("000", CultureInfo.InvariantCulture);
        }

        private void RefreshView()
        {
            if (_view != null)
                _view.Refresh();

            int count = _view == null ? 0 : _view.Cast<object>().Count();
            _countText.Text = count.ToString(CultureInfo.InvariantCulture) + " clips";
            UpdateClipSelectionBar();
        }

        private VoiceEntry SelectedEntry()
        {
            return _grid == null ? null : _grid.SelectedItem as VoiceEntry;
        }

        private void LoadEditorForSelection()
        {
            VoiceEntry e = SelectedEntry();
            if (e == null || _mainWaveform == null)
                return;

            StopSelectionPlayback(true);
            _currentEntry = e;
            _currentData = WavFile.Load(e.FilePath);
            _mainWaveform.Samples = _currentData.Samples;
            _mainWaveform.Duration = _currentData.Info.DurationSeconds;
            _mainWaveform.SelectionStart = 0;
            _mainWaveform.SelectionEnd = _currentData.Info.DurationSeconds;
            _mainWaveform.PlaybackPosition = -1;
            _mainWaveform.ResetZoom();
            _mainWaveform.InvalidateVisual();
            _editorTitle.Text = e.DisplayText;
            _editorMeta.Text = e.FileName + " · " + e.DurationLabel;
            SetEditorEnabled(true);
            ApplySessionModeChrome();
            UpdateEditorRange();
        }

        private void PlaySelected()
        {
            VoiceEntry e = SelectedEntry();
            if (e == null)
                return;
            if (_currentEntry != e)
                LoadEditorForSelection();
            PlayWholeCurrentEntry();
        }

        private void PlayWholeCurrentEntry()
        {
            if (_currentEntry == null || _mainWaveform == null)
                return;

            StartPlayback(0, _currentEntry.DurationSeconds, false);
        }

        private void ToggleWholePlayback()
        {
            if (_currentEntry == null)
                return;

            if (_isPlaying && !_playingSelectionOnly)
                StopSelectionPlayback(true);
            else
                StartPlayback(0, _currentEntry.DurationSeconds, false);
        }

        private void ToggleSelectionPlayback()
        {
            if (_currentEntry == null || _mainWaveform == null)
                return;
            if (IsClipManagerMode() || !_mainWaveform.SelectionEnabled)
                return;

            if (_isPlaying && _playingSelectionOnly)
                StopSelectionPlayback(true);
            else
                StartPlayback(_mainWaveform.SelectionStart, _mainWaveform.SelectionEnd, true);
        }

        private void StartPlayback(double start, double end, bool selectionOnly)
        {
            if (_currentEntry == null || _mainWaveform == null)
                return;

            start = Math.Max(0, Math.Min(start, _currentEntry.DurationSeconds));
            end = Math.Max(start + 0.001, Math.Min(end, _currentEntry.DurationSeconds));
            _playerTimer.Stop();
            _player.Stop();
            _lastStopAudioRequest = true;
            _hasPendingPlayback = true;
            _pendingPlaybackStartSeconds = start;
            _pendingPlaybackEndSeconds = end;
            _pendingPlaybackSelectionOnly = selectionOnly;
            _previewEnd = end;
            _mainWaveform.PlaybackPosition = start;
            _mainWaveform.InvalidateVisual();
            _isPlaying = true;
            _playingSelectionOnly = selectionOnly;
            UpdatePlaybackButtons();
            if (_playerMediaReady && String.Equals(_loadedPlayerPath, _currentEntry.FilePath, StringComparison.OrdinalIgnoreCase))
                BeginPendingPlayback();
            else
            {
                _playerMediaReady = false;
                _loadedPlayerPath = _currentEntry.FilePath;
                _player.Open(new Uri(_currentEntry.FilePath));
            }
        }

        private void PlayerMediaOpened(object sender, EventArgs e)
        {
            _playerMediaReady = true;
            if (!_hasPendingPlayback)
                return;

            BeginPendingPlayback();
        }

        private void BeginPendingPlayback()
        {
            if (!_hasPendingPlayback)
                return;

            _hasPendingPlayback = false;
            _previewEnd = _pendingPlaybackEndSeconds;
            _playingSelectionOnly = _pendingPlaybackSelectionOnly;
            _player.Position = TimeSpan.FromSeconds(_pendingPlaybackStartSeconds);
            if (_mainWaveform != null)
            {
                _mainWaveform.PlaybackPosition = _pendingPlaybackStartSeconds;
                _mainWaveform.InvalidateVisual();
            }
            _player.Play();
            _playerTimer.Start();
        }

        private void PlayerTimerTick(object sender, EventArgs e)
        {
            if (!_isPlaying || _mainWaveform == null)
                return;

            _mainWaveform.PlaybackPosition = _player.Position.TotalSeconds;
            _mainWaveform.InvalidateVisual();

            if (_player.Position.TotalSeconds >= _previewEnd)
                StopSelectionPlayback(true);
        }

        private void StopSelectionPlayback(bool stopAudio)
        {
            _playerTimer.Stop();
            _hasPendingPlayback = false;
            _lastStopAudioRequest = stopAudio;
            if (stopAudio)
                _player.Stop();
            _isPlaying = false;
            _playingSelectionOnly = false;
            UpdatePlaybackButtons();
            if (_mainWaveform != null)
            {
                _mainWaveform.PlaybackPosition = -1;
                _mainWaveform.InvalidateVisual();
            }
        }

        private void SaveEditorSelection()
        {
            if (_currentEntry == null || _mainWaveform == null)
                return;

            StopSelectionPlayback(true);
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "WAV 파일|*.wav";
            dialog.FileName = WavFile.MakeExportFileName(_currentEntry.FileName, _mainWaveform.SelectionStart, _mainWaveform.SelectionEnd);
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("WAV 저장 위치 선택", "SaveFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted == true)
                WavFile.ExportTrim(_currentEntry.FilePath, dialog.FileName, _mainWaveform.SelectionStart, _mainWaveform.SelectionEnd);
        }

        internal static DataObject CreateFileDropData(string path)
        {
            DataObject data = new DataObject(DataFormats.FileDrop, new string[] { path });
            byte[] preferredEffect = BitConverter.GetBytes((int)DragDropEffects.Copy);
            data.SetData("Preferred DropEffect", new MemoryStream(preferredEffect));
            return data;
        }

        private void DragEditorSelection(object sender, MouseEventArgs e)
        {
            if (_currentEntry == null || _mainWaveform == null || e.LeftButton != MouseButtonState.Pressed)
                return;

            Point p = Mouse.GetPosition(_editorDragButton);
            if (Math.Abs(p.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(p.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            ReleasePlayerBeforeFileMutation();
            EnsureExportPathAvailable(true);
            string retained = IsClipManagerMode()
                ? _currentEntry.FilePath
                : WavFile.CreateTempTrim(_currentEntry.FilePath, _currentEntry.FileName, _audioFolder, _mainWaveform.SelectionStart, _mainWaveform.SelectionEnd);
            DataObject data = CreateFileDropData(retained);
            using (ErrorReportService.BeginUiOperation("드래그 앤 드롭", Path.GetFileName(retained)))
                DragDrop.DoDragDrop(_editorDragButton, data, DragDropEffects.Copy);
        }

        private void UpdateEditorRange()
        {
            if (_mainWaveform == null || _editorRange == null)
                return;

            if (IsClipManagerMode())
            {
                _editorRange.Text = "전체 길이  " +
                    _mainWaveform.Duration.ToString("0.000", CultureInfo.InvariantCulture) + "s";
                return;
            }

            double len = Math.Max(0, _mainWaveform.SelectionEnd - _mainWaveform.SelectionStart);
            _editorRange.Text =
                _mainWaveform.SelectionStart.ToString("0.000", CultureInfo.InvariantCulture) +
                "s  -  " +
                _mainWaveform.SelectionEnd.ToString("0.000", CultureInfo.InvariantCulture) +
                "s  /  " +
                len.ToString("0.000", CultureInfo.InvariantCulture) + "s";
        }

        private void SyncMainWaveScroll()
        {
            if (_mainWaveform == null || _mainWaveScroll == null)
                return;

            double viewLength = Math.Max(0.001, _mainWaveform.ViewEndSeconds - _mainWaveform.ViewStartSeconds);
            double max = Math.Max(0, _mainWaveform.Duration - viewLength);
            _syncingMainWaveScroll = true;
            _mainWaveScroll.Visibility = _mainWaveform.IsZoomed ? Visibility.Visible : Visibility.Collapsed;
            _mainWaveScroll.Minimum = 0;
            _mainWaveScroll.Maximum = max;
            _mainWaveScroll.ViewportSize = viewLength;
            _mainWaveScroll.SmallChange = Math.Max(0.01, viewLength / 20.0);
            _mainWaveScroll.LargeChange = Math.Max(0.05, viewLength / 2.0);
            _mainWaveScroll.Value = Math.Max(0, Math.Min(_mainWaveform.ViewStartSeconds, max));
            _syncingMainWaveScroll = false;
        }

        private void UpdatePlaybackButtons()
        {
            if (_editorPlayButton != null)
                _editorPlayButton.Content = _isPlaying && !_playingSelectionOnly ? "■ 정지" : "▶ 재생";
            if (_editorSelectionPlayButton != null)
                _editorSelectionPlayButton.Content = _isPlaying && _playingSelectionOnly ? "■ 정지" : "선택 영역만 재생";
        }

        private void SetEditorEnabled(bool enabled)
        {
            if (_editorPlayButton != null) _editorPlayButton.IsEnabled = enabled;
            if (_editorSelectionPlayButton != null) _editorSelectionPlayButton.IsEnabled = enabled;
            if (_editorSaveButton != null) _editorSaveButton.IsEnabled = enabled;
            if (_editorDragButton != null) _editorDragButton.IsEnabled = enabled;
            if (_mainWaveform != null) _mainWaveform.IsEnabled = enabled;
            ApplySessionModeChrome();
            UpdatePlaybackButtons();
        }

        private void GridPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            DataGridRow row = FindParent<DataGridRow>(e.OriginalSource as DependencyObject);
            if (row != null)
            {
                row.IsSelected = true;
                _grid.SelectedItem = row.Item;
            }
        }

        private void GridPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!IsClipManagerMode())
                return;
            if (FindParent<CheckBox>(e.OriginalSource as DependencyObject) == null)
                return;

            Dispatcher.BeginInvoke(new Action(UpdateClipSelectionBar), DispatcherPriority.Background);
        }

        private static T FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            while (child != null)
            {
                T t = child as T;
                if (t != null)
                    return t;
                child = VisualTreeHelper.GetParent(child);
            }
            return null;
        }

        private Border PanelBorder()
        {
            Border b = new Border();
            b.Background = Brush("Surface");
            b.BorderBrush = Brush("Line");
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(10);
            return b;
        }

        private Style TextCellStyle(double size, string brushKey, bool wrap)
        {
            return TextCellStyle(size, brushKey, wrap, new Thickness(0));
        }

        private Style TextCellStyle(double size, string brushKey, bool wrap, Thickness margin)
        {
            Style s = new Style(typeof(TextBlock));
            s.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brush(brushKey)));
            s.Setters.Add(new Setter(TextBlock.FontSizeProperty, size));
            s.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            s.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
            if (margin.Left > 0 || margin.Top > 0 || margin.Right > 0 || margin.Bottom > 0)
                s.Setters.Add(new Setter(TextBlock.MarginProperty, margin));
            if (wrap)
            {
                s.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
                s.Setters.Add(new Setter(TextBlock.LineHeightProperty, 22.0));
            }
            return s;
        }

        private TextBlock Text(string value, double size, FontWeight weight, string brushKey)
        {
            TextBlock t = new TextBlock();
            t.Text = value;
            t.FontSize = size;
            t.FontWeight = weight;
            t.Foreground = Brush(brushKey);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }

        private Button Button(string text)
        {
            Button b = new Button();
            b.Content = text;
            b.MinHeight = 38;
            return b;
        }

        private FrameworkElement Spacer(double height)
        {
            Border b = new Border();
            b.Height = height;
            return b;
        }

        private Brush Brush(string key)
        {
            return (Brush)Application.Current.Resources[key];
        }
    }

    public class CutterWindow : Window
    {
        private readonly VoiceEntry _entry;
        private readonly WavData _data;
        private WaveformView _waveform;
        private TextBlock _rangeLabel;
        private Button _playToggleButton;
        private Button _dragButton;
        private MediaPlayer _player;
        private DispatcherTimer _timer;
        private Point _dragStart;
        private double _previewEnd;
        private bool _isPreviewPlaying;

        public CutterWindow(VoiceEntry entry)
        {
            _entry = entry;
            _data = WavFile.Load(entry.FilePath);
            _player = new MediaPlayer();
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(35);
            _timer.Tick += PreviewTick;

            Title = "컷팅 - " + entry.FileName;
            AppIcon.Apply(this);
            Width = 920;
            Height = 560;
            MinWidth = 780;
            MinHeight = 460;
            Background = (Brush)Application.Current.Resources["Bg"];
            Foreground = (Brush)Application.Current.Resources["Text"];
            FontFamily = new FontFamily("Malgun Gothic");
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Content = BuildLayout();
            Closed += delegate
            {
                StopPreview();
                _player.Close();
            };
        }

        private UIElement BuildLayout()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(22);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel header = new StackPanel();
            TextBlock title = Text(_entry.DisplayText, 24, FontWeights.Bold, "Text");
            title.TextWrapping = TextWrapping.Wrap;
            TextBlock sub = Text(_entry.FileName + " / " + _entry.DurationLabel, 12, FontWeights.SemiBold, "Muted");
            sub.Margin = new Thickness(0, 8, 0, 0);
            header.Children.Add(title);
            header.Children.Add(sub);
            root.Children.Add(header);

            Border wavePanel = new Border();
            wavePanel.Background = Brush("Surface");
            wavePanel.BorderBrush = Brush("Line");
            wavePanel.BorderThickness = new Thickness(1);
            wavePanel.CornerRadius = new CornerRadius(8);
            wavePanel.Padding = new Thickness(16);
            wavePanel.Margin = new Thickness(0, 22, 0, 18);
            _waveform = new WaveformView();
            _waveform.Samples = _data.Samples;
            _waveform.Duration = _data.Info.DurationSeconds;
            _waveform.SelectionStart = 0;
            _waveform.SelectionEnd = _data.Info.DurationSeconds;
            _waveform.ResetZoom();
            _waveform.SelectionChanged += delegate { UpdateRangeLabel(); };
            wavePanel.Child = _waveform;
            Grid.SetRow(wavePanel, 1);
            root.Children.Add(wavePanel);

            Grid controls = new Grid();
            controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Vertical;
            _rangeLabel = Text("", 14, FontWeights.SemiBold, "Text");
            TextBlock help = Text("파형 위를 드래그해 범위를 만들고, 양쪽 핸들을 잡아 미세 조정하세요.", 12, FontWeights.Normal, "Muted");
            help.Margin = new Thickness(0, 6, 0, 0);
            left.Children.Add(_rangeLabel);
            left.Children.Add(help);
            controls.Children.Add(left);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            Button reset = Button("전체 선택");
            reset.Margin = new Thickness(0, 0, 8, 0);
            reset.Click += delegate
            {
                StopPreview();
                _waveform.SelectionStart = 0;
                _waveform.SelectionEnd = _data.Info.DurationSeconds;
                _waveform.PlaybackPosition = -1;
                _waveform.InvalidateVisual();
                UpdateRangeLabel();
            };
            _playToggleButton = Button("▶");
            _playToggleButton.Width = 48;
            _playToggleButton.Margin = new Thickness(0, 0, 8, 0);
            _playToggleButton.ToolTip = "선택 구간 재생/정지";
            _playToggleButton.Click += delegate { TogglePreview(); };
            Button save = Button("파일로 저장");
            save.Margin = new Thickness(0, 0, 8, 0);
            save.Click += delegate { SaveSelection(); };
            _dragButton = Button("드래그 내보내기");
            _dragButton.Background = Brush("Accent");
            _dragButton.Foreground = new SolidColorBrush(Color.FromRgb(8, 16, 14));
            _dragButton.PreviewMouseLeftButtonDown += delegate { _dragStart = Mouse.GetPosition(_dragButton); };
            _dragButton.PreviewMouseMove += DragButtonMouseMove;
            buttons.Children.Add(reset);
            buttons.Children.Add(_playToggleButton);
            buttons.Children.Add(save);
            buttons.Children.Add(_dragButton);
            Grid.SetColumn(buttons, 1);
            controls.Children.Add(buttons);

            Grid.SetRow(controls, 2);
            root.Children.Add(controls);
            UpdateRangeLabel();
            return root;
        }

        private void TogglePreview()
        {
            if (_isPreviewPlaying)
                StopPreview();
            else
                PlaySelection();
        }

        private void PlaySelection()
        {
            _player.Stop();
            _player.Open(new Uri(_entry.FilePath));
            _player.Position = TimeSpan.FromSeconds(_waveform.SelectionStart);
            _previewEnd = _waveform.SelectionEnd;
            _waveform.PlaybackPosition = _waveform.SelectionStart;
            _waveform.InvalidateVisual();
            _player.Play();
            _isPreviewPlaying = true;
            _playToggleButton.Content = "■";
            _timer.Start();
        }

        private void PreviewTick(object sender, EventArgs e)
        {
            _waveform.PlaybackPosition = _player.Position.TotalSeconds;
            _waveform.InvalidateVisual();

            if (_player.Position.TotalSeconds >= _previewEnd)
                StopPreview();
        }

        private void StopPreview()
        {
            _timer.Stop();
            _player.Stop();
            _isPreviewPlaying = false;
            if (_playToggleButton != null)
                _playToggleButton.Content = "▶";
            if (_waveform != null)
            {
                _waveform.PlaybackPosition = -1;
                _waveform.InvalidateVisual();
            }
        }

        private void SaveSelection()
        {
            StopPreview();
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "WAV 파일|*.wav";
            dialog.FileName = WavFile.MakeExportFileName(_entry.FileName, _waveform.SelectionStart, _waveform.SelectionEnd);
            bool? accepted;
            using (ErrorReportService.BeginExpectedUiBlock("WAV 저장 위치 선택", "SaveFileDialog"))
                accepted = dialog.ShowDialog(this);
            if (accepted == true)
                WavFile.ExportTrim(_entry.FilePath, dialog.FileName, _waveform.SelectionStart, _waveform.SelectionEnd);
        }

        private void DragButtonMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            Point p = Mouse.GetPosition(_dragButton);
            if (Math.Abs(p.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(p.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            StopPreview();
            _player.Close();
            MainWindow owner = Owner as MainWindow;
            if (owner != null)
                owner.EnsureExportPathAvailable(true);
            string retained = WavFile.CreateTempTrim(_entry.FilePath, _entry.FileName, Path.GetDirectoryName(_entry.FilePath), _waveform.SelectionStart, _waveform.SelectionEnd);
            DataObject data = MainWindow.CreateFileDropData(retained);
            using (ErrorReportService.BeginUiOperation("드래그 앤 드롭", Path.GetFileName(retained)))
                DragDrop.DoDragDrop(_dragButton, data, DragDropEffects.Copy);
        }

        private void UpdateRangeLabel()
        {
            double len = Math.Max(0, _waveform.SelectionEnd - _waveform.SelectionStart);
            _rangeLabel.Text = FormatTime(_waveform.SelectionStart) + " - " + FormatTime(_waveform.SelectionEnd) + "  /  " + len.ToString("0.000", CultureInfo.InvariantCulture) + "s";
        }

        private static string FormatTime(double seconds)
        {
            return seconds.ToString("0.000", CultureInfo.InvariantCulture) + "s";
        }

        private TextBlock Text(string value, double size, FontWeight weight, string brushKey)
        {
            TextBlock t = new TextBlock();
            t.Text = value;
            t.FontSize = size;
            t.FontWeight = weight;
            t.Foreground = Brush(brushKey);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }

        private Button Button(string text)
        {
            Button b = new Button();
            b.Content = text;
            b.MinHeight = 38;
            b.Padding = new Thickness(14, 8, 14, 8);
            return b;
        }

        private Brush Brush(string key)
        {
            return (Brush)Application.Current.Resources[key];
        }
    }

    public class WaveformView : FrameworkElement
    {
        public static double ZoomSensitivity = 1.0;
        public event EventHandler SelectionChanged;
        public event EventHandler ViewChanged;

        public float[] Samples { get; set; }
        public double Duration { get; set; }
        public double SelectionStart { get; set; }
        public double SelectionEnd { get; set; }
        public double PlaybackPosition { get; set; }
        private bool _selectionEnabled = true;
        public bool SelectionEnabled
        {
            get { return _selectionEnabled; }
            set
            {
                if (_selectionEnabled == value)
                    return;
                _selectionEnabled = value;
                if (!value && _dragMode != "pan" && IsMouseCaptured)
                    ReleaseMouseCapture();
                _dragMode = "";
                Cursor = value ? Cursors.Cross : Cursors.Arrow;
                InvalidateVisual();
            }
        }
        public double ViewStartSeconds
        {
            get { return CurrentViewStart(); }
        }
        public double ViewEndSeconds
        {
            get { return CurrentViewEnd(); }
        }
        public bool IsZoomed
        {
            get { return Duration > 0 && (ViewEndSeconds - ViewStartSeconds) < Duration - 0.001; }
        }

        private string _dragMode = "";
        private double _anchor;
        private double _panLastX;
        private double _viewStartSeconds;
        private double _viewEndSeconds;

        public WaveformView()
        {
            MinHeight = 260;
            Focusable = true;
            ClipToBounds = true;
            Cursor = Cursors.Cross;
            PlaybackPosition = -1;
            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            MouseWheel += OnMouseWheel;
            SizeChanged += delegate { InvalidateVisual(); };
        }

        public void ResetZoom()
        {
            _viewStartSeconds = 0;
            _viewEndSeconds = Math.Max(0, Duration);
            RaiseViewChanged();
        }

        public void ZoomAt(double x, int wheelDelta)
        {
            if (Duration <= 0 || ActualWidth <= 1 || wheelDelta == 0)
                return;

            EnsureViewRange();
            double viewStart = CurrentViewStart();
            double viewEnd = CurrentViewEnd();
            double viewLength = Math.Max(0.001, viewEnd - viewStart);
            double anchorRatio = Clamp(x / ActualWidth, 0, 1);
            double anchorTime = viewStart + viewLength * anchorRatio;
            int notches = Math.Max(1, Math.Abs(wheelDelta) / 120);
            double sensitivity = Clamp(ZoomSensitivity, 0.65, 1.5);
            double step = Math.Pow(0.78, sensitivity);
            double factor = wheelDelta > 0 ? Math.Pow(step, notches) : Math.Pow(1.0 / step, notches);
            double minLength = Math.Max(0.035, Duration / 500.0);
            double newLength = Clamp(viewLength * factor, minLength, Duration);
            double newStart = anchorTime - newLength * anchorRatio;
            newStart = Clamp(newStart, 0, Math.Max(0, Duration - newLength));
            _viewStartSeconds = newStart;
            _viewEndSeconds = newStart + newLength;
            RaiseViewChanged();
        }

        public void ScrollTo(double viewStartSeconds)
        {
            if (Duration <= 0)
                return;

            EnsureViewRange();
            double viewLength = CurrentViewEnd() - CurrentViewStart();
            if (viewLength <= 0 || viewLength > Duration)
                viewLength = Duration;

            double maxStart = Math.Max(0, Duration - viewLength);
            _viewStartSeconds = Clamp(viewStartSeconds, 0, maxStart);
            _viewEndSeconds = _viewStartSeconds + viewLength;
            RaiseViewChanged();
        }

        public void PanByPixels(double deltaPixels)
        {
            if (!IsZoomed || ActualWidth <= 1)
                return;

            double viewLength = Math.Max(0.001, ViewEndSeconds - ViewStartSeconds);
            double secondsDelta = deltaPixels / ActualWidth * viewLength;
            ScrollTo(ViewStartSeconds - secondsDelta);
        }

        protected override void OnRender(DrawingContext dc)
        {
            Rect bounds = new Rect(0, 0, ActualWidth, ActualHeight);
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(12, 24, 38)), null, bounds);
            dc.PushClip(new RectangleGeometry(bounds));
            DrawGrid(dc, bounds);
            DrawSelection(dc, bounds);
            DrawWave(dc, bounds);
            DrawPlaybackIndicator(dc, bounds);
            dc.Pop();
        }

        private void DrawGrid(DrawingContext dc, Rect bounds)
        {
            Pen gridPen = new Pen(new SolidColorBrush(Color.FromArgb(96, 55, 73, 98)), 1);
            double viewStart = CurrentViewStart();
            double viewEnd = CurrentViewEnd();
            double viewLength = Math.Max(0.001, viewEnd - viewStart);
            double secondsStep = viewLength <= 1 ? 0.1 : (viewLength <= 4 ? 0.5 : (viewLength <= 14 ? 1.0 : 5.0));
            double firstTick = Math.Floor(viewStart / secondsStep) * secondsStep;
            for (double s = firstTick; s <= viewEnd + 0.0001; s += secondsStep)
            {
                double x = TimeToX(s);
                dc.DrawLine(gridPen, new Point(x, 0), new Point(x, bounds.Height));
            }

            Pen midPen = new Pen(new SolidColorBrush(Color.FromArgb(130, 94, 111, 141)), 1);
            dc.DrawLine(midPen, new Point(0, bounds.Height / 2), new Point(bounds.Width, bounds.Height / 2));
        }

        private void DrawWave(DrawingContext dc, Rect bounds)
        {
            if (Samples == null || Samples.Length == 0 || bounds.Width <= 1)
                return;

            Pen wavePen = new Pen(new SolidColorBrush(Theme.Accent), 1.35);
            double center = bounds.Height / 2;
            double amp = Math.Max(8, bounds.Height * 0.42);
            int pixelCount = Math.Max(1, (int)bounds.Width);

            for (int x = 0; x < pixelCount; x++)
            {
                double t1 = XToTime(x);
                double t2 = XToTime(x + 1);
                int start = TimeToSampleIndex(t1);
                int end = Math.Max(start + 1, TimeToSampleIndex(t2));
                end = Math.Min(Samples.Length, end);
                float min = 0;
                float max = 0;
                for (int i = start; i < end; i++)
                {
                    float v = Samples[i];
                    if (v < min) min = v;
                    if (v > max) max = v;
                }
                double y1 = center - max * amp;
                double y2 = center - min * amp;
                dc.DrawLine(wavePen, new Point(x + 0.5, y1), new Point(x + 0.5, y2));
            }
        }

        private void DrawSelection(DrawingContext dc, Rect bounds)
        {
            if (!SelectionEnabled || Duration <= 0 || bounds.Width <= 1)
                return;

            double x1 = TimeToX(SelectionStart);
            double x2 = TimeToX(SelectionEnd);
            if (x2 < x1)
            {
                double temp = x1;
                x1 = x2;
                x2 = temp;
            }

            Brush fill = new SolidColorBrush(Color.FromArgb(54, Theme.Accent.R, Theme.Accent.G, Theme.Accent.B));
            Pen edge = new Pen(new SolidColorBrush(Theme.Accent), 2);
            dc.DrawRectangle(fill, null, new Rect(x1, 0, Math.Max(1, x2 - x1), bounds.Height));
            dc.DrawLine(edge, new Point(x1, 0), new Point(x1, bounds.Height));
            dc.DrawLine(edge, new Point(x2, 0), new Point(x2, bounds.Height));

            Brush handle = new SolidColorBrush(Theme.Accent);
            dc.DrawRoundedRectangle(handle, null, new Rect(x1 - 5, 8, 10, 28), 5, 5);
            dc.DrawRoundedRectangle(handle, null, new Rect(x2 - 5, 8, 10, 28), 5, 5);
        }

        private void DrawPlaybackIndicator(DrawingContext dc, Rect bounds)
        {
            if (PlaybackPosition < 0 || PlaybackPosition > Duration)
                return;

            double x = TimeToX(PlaybackPosition);
            Pen line = new Pen(new SolidColorBrush(Color.FromRgb(238, 244, 251)), 2);
            dc.DrawLine(line, new Point(x, 0), new Point(x, bounds.Height));

            Brush head = new SolidColorBrush(Theme.Accent2);
            dc.DrawRoundedRectangle(head, null, new Rect(x - 5, 0, 10, 18), 3, 3);
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            Focus();
            double x = e.GetPosition(this).X;

            if (e.ChangedButton == MouseButton.Middle)
            {
                _dragMode = "pan";
                _panLastX = x;
                Cursor = Cursors.SizeWE;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (e.ChangedButton != MouseButton.Left)
                return;
            if (!SelectionEnabled)
                return;

            CaptureMouse();
            double t = XToTime(x);
            double sx = TimeToX(SelectionStart);
            double ex = TimeToX(SelectionEnd);

            if (Math.Abs(x - sx) <= 10)
                _dragMode = "start";
            else if (Math.Abs(x - ex) <= 10)
                _dragMode = "end";
            else
            {
                _dragMode = "range";
                _anchor = t;
                SelectionStart = t;
                SelectionEnd = t;
                RaiseSelectionChanged();
            }

            e.Handled = true;
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            ZoomAt(e.GetPosition(this).X, e.Delta);
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!IsMouseCaptured)
                return;

            double x = e.GetPosition(this).X;
            if (_dragMode == "pan")
            {
                PanByPixels(x - _panLastX);
                _panLastX = x;
                e.Handled = true;
                return;
            }
            if (!SelectionEnabled)
                return;

            double t = XToTime(x);
            if (_dragMode == "start")
                SelectionStart = Math.Min(t, SelectionEnd - 0.001);
            else if (_dragMode == "end")
                SelectionEnd = Math.Max(t, SelectionStart + 0.001);
            else if (_dragMode == "range")
            {
                SelectionStart = Math.Min(_anchor, t);
                SelectionEnd = Math.Max(_anchor, t);
            }

            SelectionStart = Clamp(SelectionStart, 0, Duration);
            SelectionEnd = Clamp(SelectionEnd, 0, Duration);
            if (SelectionEnd < SelectionStart)
            {
                double temp = SelectionStart;
                SelectionStart = SelectionEnd;
                SelectionEnd = temp;
            }

            RaiseSelectionChanged();
            e.Handled = true;
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (IsMouseCaptured)
                ReleaseMouseCapture();
            Cursor = SelectionEnabled ? Cursors.Cross : Cursors.Arrow;
            _dragMode = "";
            if (e.ChangedButton == MouseButton.Middle)
            {
                e.Handled = true;
                return;
            }

            if (SelectionEnabled && SelectionEnd - SelectionStart < 0.001)
            {
                SelectionStart = 0;
                SelectionEnd = Duration;
                RaiseSelectionChanged();
            }
        }

        private double TimeToX(double seconds)
        {
            if (Duration <= 0 || ActualWidth <= 0)
                return 0;
            double viewStart = CurrentViewStart();
            double viewEnd = CurrentViewEnd();
            double viewLength = Math.Max(0.001, viewEnd - viewStart);
            return ((seconds - viewStart) / viewLength) * ActualWidth;
        }

        private double XToTime(double x)
        {
            if (ActualWidth <= 0)
                return 0;
            double viewStart = CurrentViewStart();
            double viewEnd = CurrentViewEnd();
            return viewStart + Clamp(x / ActualWidth, 0, 1) * Math.Max(0.001, viewEnd - viewStart);
        }

        private int TimeToSampleIndex(double seconds)
        {
            if (Duration <= 0 || Samples == null || Samples.Length == 0)
                return 0;
            return (int)Clamp(Math.Floor(seconds / Duration * Samples.Length), 0, Samples.Length - 1);
        }

        private void EnsureViewRange()
        {
            if (Duration <= 0)
            {
                _viewStartSeconds = 0;
                _viewEndSeconds = 0;
                return;
            }

            if (_viewEndSeconds <= _viewStartSeconds || _viewEndSeconds > Duration || _viewStartSeconds < 0)
                ResetZoom();
        }

        private double CurrentViewStart()
        {
            if (Duration <= 0)
                return 0;
            if (_viewEndSeconds <= _viewStartSeconds || _viewEndSeconds > Duration || _viewStartSeconds < 0)
                return 0;
            return Clamp(_viewStartSeconds, 0, Duration);
        }

        private double CurrentViewEnd()
        {
            if (Duration <= 0)
                return 0;
            if (_viewEndSeconds <= _viewStartSeconds || _viewEndSeconds > Duration || _viewStartSeconds < 0)
                return Duration;
            return Clamp(_viewEndSeconds, CurrentViewStart() + 0.001, Duration);
        }

        private void RaiseSelectionChanged()
        {
            InvalidateVisual();
            if (SelectionChanged != null)
                SelectionChanged(this, EventArgs.Empty);
        }

        private void RaiseViewChanged()
        {
            InvalidateVisual();
            if (ViewChanged != null)
                ViewChanged(this, EventArgs.Empty);
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public class GridLengthAnimation : AnimationTimeline
    {
        public GridLength From { get; set; }
        public GridLength To { get; set; }
        public IEasingFunction EasingFunction { get; set; }

        public override Type TargetPropertyType
        {
            get { return typeof(GridLength); }
        }

        protected override Freezable CreateInstanceCore()
        {
            return new GridLengthAnimation();
        }

        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            double progress = animationClock.CurrentProgress.HasValue ? animationClock.CurrentProgress.Value : 1.0;
            if (EasingFunction != null)
                progress = EasingFunction.Ease(progress);

            double from = From.Value;
            double to = To.Value;
            return new GridLength(from + (to - from) * progress, GridUnitType.Pixel);
        }
    }

    public class WavInfo
    {
        public int SampleRate;
        public short Channels;
        public short BitsPerSample;
        public short AudioFormat;
        public short BlockAlign;
        public long DataOffset;
        public int DataSize;
        public double DurationSeconds;
    }

    public class WavData
    {
        public WavInfo Info;
        public float[] Samples;
    }

    public static class AudioFile
    {
        private static readonly string[] SupportedExtensions = new[] { ".wav", ".mp3", ".m4a", ".flac", ".ogg", ".aac", ".wma" };

        public static IEnumerable<string> EnumerateSupportedAudioFiles(string folder)
        {
            if (String.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return Enumerable.Empty<string>();
            return Directory.EnumerateFiles(folder).Where(IsSupportedAudioFile);
        }

        public static bool HasSupportedAudioFiles(string folder)
        {
            if (String.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return false;

            try
            {
                return Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories).Any(IsSupportedAudioFile);
            }
            catch
            {
                return EnumerateSupportedAudioFiles(folder).Any();
            }
        }

        public static bool IsSupportedAudioFile(string path)
        {
            string extension = Path.GetExtension(path);
            return SupportedExtensions.Any(item => String.Equals(item, extension, StringComparison.OrdinalIgnoreCase));
        }

        public static bool TryGetWorkingWav(string sourcePath, out string workingPath)
        {
            workingPath = sourcePath;
            if (String.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                return false;

            if (String.Equals(Path.GetExtension(sourcePath), ".wav", StringComparison.OrdinalIgnoreCase) && IsUsablePcmWav(sourcePath))
                return true;

            string ffmpeg = FindFfmpegExe();
            if (String.IsNullOrEmpty(ffmpeg))
                return false;

            string target = CachedWavPath(sourcePath);
            if (File.Exists(target))
            {
                workingPath = target;
                return true;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string args = "-y -hide_banner -loglevel error -i " + Quote(sourcePath) + " -vn -ac 1 -ar 44100 -c:a pcm_s16le " + Quote(target);
            ProcessStartInfo start = new ProcessStartInfo(ffmpeg, args);
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardError = true;
            start.RedirectStandardOutput = true;
            using (Process process = Process.Start(start))
            {
                if (process == null)
                    return false;
                if (!process.WaitForExit(600000))
                {
                    try { process.Kill(); }
                    catch { }
                    return false;
                }
                if (process.ExitCode != 0 || !File.Exists(target))
                    return false;
            }

            workingPath = target;
            return true;
        }

        private static bool IsUsablePcmWav(string path)
        {
            try
            {
                WavInfo info = WavFile.ReadInfo(path);
                return info.AudioFormat == 1 && info.BitsPerSample == 16;
            }
            catch
            {
                return false;
            }
        }

        private static string CachedWavPath(string sourcePath)
        {
            FileInfo info = new FileInfo(sourcePath);
            string key = sourcePath + "|" + info.Length.ToString(CultureInfo.InvariantCulture) + "|" + info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
            string hash = Sha1Text(key);
            string stem = Path.GetFileNameWithoutExtension(sourcePath);
            foreach (char c in Path.GetInvalidFileNameChars())
                stem = stem.Replace(c, '_');
            if (String.IsNullOrWhiteSpace(stem))
                stem = "audio";
            string cache = Path.Combine(AppStorage.DirectoryPath, "AudioCache");
            return Path.Combine(cache, stem + "_" + hash + ".wav");
        }

        private static string Sha1Text(string value)
        {
            using (SHA1 sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""));
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    builder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return builder.ToString();
            }
        }

        private static string FindFfmpegExe()
        {
            string explicitPath = Environment.GetEnvironmentVariable("FFMPEG_PATH");
            if (!String.IsNullOrWhiteSpace(explicitPath) && File.Exists(explicitPath))
                return explicitPath;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new[]
            {
                Path.Combine(baseDir, "ffmpeg.exe"),
                Path.Combine(baseDir, "tools", "ffmpeg.exe"),
                Path.Combine(AppStorage.DirectoryPath, "tools", "ffmpeg.exe")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            string pathValue = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathValue.Split(Path.PathSeparator))
            {
                if (String.IsNullOrWhiteSpace(dir))
                    continue;
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch
                {
                }
            }

            return "";
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\\\"") + "\"";
        }
    }

    public static class WavFile
    {
        public static bool UseCustomExportFileName;
        public static string CustomExportFileNamePattern = "[file_name]_[duration]_clip";
        public static bool UseCustomExportRootDirectory;
        public static string CustomExportRootDirectory = "";

        public static WavInfo ReadInfo(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (BinaryReader br = new BinaryReader(fs))
            {
                string riff = Encoding.ASCII.GetString(br.ReadBytes(4));
                br.ReadInt32();
                string wave = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (riff != "RIFF" || wave != "WAVE")
                    throw new InvalidDataException("WAV 파일이 아닙니다: " + path);

                WavInfo info = new WavInfo();
                while (fs.Position + 8 <= fs.Length)
                {
                    string chunk = Encoding.ASCII.GetString(br.ReadBytes(4));
                    int size = br.ReadInt32();
                    long dataPos = fs.Position;

                    if (chunk == "fmt ")
                    {
                        info.AudioFormat = br.ReadInt16();
                        info.Channels = br.ReadInt16();
                        info.SampleRate = br.ReadInt32();
                        br.ReadInt32();
                        info.BlockAlign = br.ReadInt16();
                        info.BitsPerSample = br.ReadInt16();
                    }
                    else if (chunk == "data")
                    {
                        info.DataOffset = dataPos;
                        info.DataSize = size;
                    }

                    fs.Position = dataPos + size + (size % 2);
                    if (info.DataOffset > 0 && info.SampleRate > 0)
                        break;
                }

                if (info.DataOffset <= 0 || info.SampleRate <= 0 || info.BlockAlign <= 0)
                    throw new InvalidDataException("WAV 헤더를 읽을 수 없습니다: " + path);

                int frames = info.DataSize / info.BlockAlign;
                info.DurationSeconds = frames / (double)info.SampleRate;
                return info;
            }
        }

        public static WavData Load(string path)
        {
            using (ErrorReportService.BeginUiOperation("WAV 파형 읽기", Path.GetFileName(path)))
            {
                WavInfo info = ReadInfo(path);
                if (info.AudioFormat != 1 || info.BitsPerSample != 16)
                    throw new InvalidDataException("현재 앱은 PCM 16-bit WAV를 지원합니다.");

                int frames = info.DataSize / info.BlockAlign;
                float[] samples = new float[frames];
                using (FileStream fs = File.OpenRead(path))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    fs.Position = info.DataOffset;
                    for (int i = 0; i < frames; i++)
                    {
                        int sum = 0;
                        for (int c = 0; c < info.Channels; c++)
                            sum += br.ReadInt16();
                        samples[i] = (sum / (float)info.Channels) / 32768f;
                    }
                }

                WavData data = new WavData();
                data.Info = info;
                data.Samples = samples;
                return data;
            }
        }

        public static string CreateTempTrim(string source, string sourceName, string libraryFolder, double start, double end)
        {
            string dir = GetClipExportDirectory(libraryFolder);
            Directory.CreateDirectory(dir);
            string target = GetAvailableExportPath(Path.Combine(dir, MakeExportFileName(sourceName, start, end)));
            ExportTrim(source, target, start, end);
            return target;
        }

        private static string GetAvailableExportPath(string preferredPath)
        {
            if (!File.Exists(preferredPath))
                return preferredPath;

            string dir = Path.GetDirectoryName(preferredPath);
            string stem = Path.GetFileNameWithoutExtension(preferredPath);
            string ext = Path.GetExtension(preferredPath);
            for (int i = 2; i < 10000; i++)
            {
                string candidate = Path.Combine(dir, stem + "_" + i.ToString(CultureInfo.InvariantCulture) + ext);
                if (!File.Exists(candidate))
                    return candidate;
            }

            return Path.Combine(dir, stem + "_" + Guid.NewGuid().ToString("N") + ext);
        }

        public static string GetClipExportDirectory(string libraryFolder)
        {
            string libraryName = "";
            if (!String.IsNullOrWhiteSpace(libraryFolder))
                libraryName = Path.GetFileName(libraryFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (String.IsNullOrWhiteSpace(libraryName))
                libraryName = "Library";

            return Path.Combine(GetVoiceClipsRootDirectory(), MakeSafePathPart(libraryName) + "_Clip");
        }

        public static string GetVoiceClipsRootDirectory()
        {
            string custom = NormalizeExportRootDirectory(CustomExportRootDirectory);
            if (UseCustomExportRootDirectory && !String.IsNullOrWhiteSpace(custom))
                return Path.Combine(custom, "VoiceClips");
            return Path.Combine(GetProgramVoiceClipDeskFolder(), "VoiceClips");
        }

        public static string GetProgramVoiceClipDeskFolder()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (String.Equals(Path.GetFileName(baseDir), "VoiceClipDesk", StringComparison.OrdinalIgnoreCase))
                return baseDir;
            return Path.Combine(baseDir, "VoiceClipDesk");
        }

        private static bool IsPathInside(string path, string parent)
        {
            try
            {
                string fullPath = Path.GetFullPath(path);
                string fullParent = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return fullPath.StartsWith(fullParent, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsPathInsideVoiceClips(string path)
        {
            return IsPathInside(path, GetVoiceClipsRootDirectory());
        }

        private static string MakeSafePathPart(string value)
        {
            string safe = String.IsNullOrWhiteSpace(value) ? "Library" : value;
            foreach (char c in Path.GetInvalidFileNameChars())
                safe = safe.Replace(c, '_');
            return safe;
        }

        public static string MakeSafeFileNamePart(string value)
        {
            return MakeSafeFileName(value);
        }

        public static string NormalizeExportFileNamePattern(string pattern)
        {
            string value = (pattern ?? "").Trim();
            while (value.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(0, value.Length - 4).TrimEnd();
            if (String.IsNullOrWhiteSpace(value))
                value = "[file_name]_[duration]_clip";
            return value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        }

        public static string NormalizeExportRootDirectory(string path)
        {
            string value = (path ?? "").Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                value = value.Substring(1, value.Length - 2).Trim();
            return value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        }

        public static string MakeExportFileName(string sourceName, double start, double end)
        {
            if (UseCustomExportFileName)
                return MakeExportFileNameFromPattern(sourceName, start, end, CustomExportFileNamePattern);

            string id = Path.GetFileNameWithoutExtension(sourceName);
            if (String.IsNullOrWhiteSpace(id))
                id = "clip";
            foreach (char c in Path.GetInvalidFileNameChars())
                id = id.Replace(c, '_');

            string s = start.ToString("0.000", CultureInfo.InvariantCulture).Replace(".", "_");
            string e = end.ToString("0.000", CultureInfo.InvariantCulture).Replace(".", "_");
            return id + "__cut_" + s + "-" + e + ".wav";
        }

        public static string MakeExportFileNameFromPattern(string sourceName, double start, double end, string pattern)
        {
            string id = Path.GetFileNameWithoutExtension(sourceName);
            if (String.IsNullOrWhiteSpace(id))
                id = "clip";
            id = MakeSafeFileName(id);

            double duration = Math.Max(0, end - start);
            string value = NormalizeExportFileNamePattern(pattern);
            value = ReplaceToken(value, "[file_name]", id);
            value = ReplaceToken(value, "[duration]", FormatFileDuration(duration));
            value = ReplaceToken(value, "[date]", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            value = NormalizeExportFileNamePattern(value);
            value = MakeSafeFileName(value);
            if (String.IsNullOrWhiteSpace(value))
                value = "clip";
            return value + ".wav";
        }

        private static string ReplaceToken(string text, string token, string value)
        {
            return Regex.Replace(text ?? "", Regex.Escape(token), value ?? "", RegexOptions.IgnoreCase);
        }

        private static string FormatFileDuration(double seconds)
        {
            return seconds.ToString("0.000", CultureInfo.InvariantCulture).Replace(".", "_") + "s";
        }

        private static string MakeSafeFileName(string value)
        {
            string safe = value ?? "";
            foreach (char c in Path.GetInvalidFileNameChars())
                safe = safe.Replace(c, '_');
            safe = safe.Trim();
            while (safe.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                safe = safe.Substring(0, safe.Length - 4).TrimEnd();
            return safe;
        }

        public static void ExportTrim(string source, string target, double start, double end)
        {
            using (ErrorReportService.BeginUiOperation("WAV 내보내기", Path.GetFileName(source) + " -> " + target))
            {
                WavInfo info = ReadInfo(source);
                if (info.AudioFormat != 1)
                    throw new InvalidDataException("PCM WAV만 내보낼 수 있습니다.");

                start = Math.Max(0, Math.Min(start, info.DurationSeconds));
                end = Math.Max(0, Math.Min(end, info.DurationSeconds));
                if (end < start)
                {
                    double temp = start;
                    start = end;
                    end = temp;
                }
                if (end - start < 0.001)
                    end = Math.Min(info.DurationSeconds, start + 0.001);

                int startFrame = (int)Math.Floor(start * info.SampleRate);
                int endFrame = (int)Math.Ceiling(end * info.SampleRate);
                int maxFrames = info.DataSize / info.BlockAlign;
                startFrame = Math.Max(0, Math.Min(startFrame, maxFrames));
                endFrame = Math.Max(startFrame + 1, Math.Min(endFrame, maxFrames));
                int frames = endFrame - startFrame;
                int bytesToCopy = frames * info.BlockAlign;
                long sourceOffset = info.DataOffset + (long)startFrame * info.BlockAlign;

                using (FileStream input = File.OpenRead(source))
                using (FileStream output = File.Create(target))
                using (BinaryWriter bw = new BinaryWriter(output))
                {
                    WriteHeader(bw, info, bytesToCopy);
                    input.Position = sourceOffset;
                    byte[] buffer = new byte[81920];
                    int left = bytesToCopy;
                    while (left > 0)
                    {
                        int read = input.Read(buffer, 0, Math.Min(buffer.Length, left));
                        if (read <= 0)
                            break;
                        output.Write(buffer, 0, read);
                        left -= read;
                    }
                }
            }
        }

        private static void WriteHeader(BinaryWriter bw, WavInfo info, int dataSize)
        {
            int byteRate = info.SampleRate * info.BlockAlign;
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write(info.Channels);
            bw.Write(info.SampleRate);
            bw.Write(byteRate);
            bw.Write(info.BlockAlign);
            bw.Write(info.BitsPerSample);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);
        }
    }
}
