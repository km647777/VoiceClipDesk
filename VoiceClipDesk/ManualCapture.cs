using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class ManualCapture
{
    private const int DefaultWaitSeconds = 15;
    private const int DefaultDelayMilliseconds = 250;
    private const int SwRestore = 9;
    private const int DwmwaExtendedFrameBounds = 9;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hWnd, ref NativePoint point);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out NativeRect rect, int size);

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            SetProcessDpiAwareIfAvailable();
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("캡처 실패: " + ex.Message);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        CaptureOptions options = CaptureOptions.Parse(args);

        if (options.Help)
        {
            PrintUsage();
            return 0;
        }

        if (options.ListWindows)
        {
            ListVisibleWindows();
            return 0;
        }

        IntPtr target = options.UseActiveWindow
            ? GetForegroundWindow()
            : WaitForWindow(options, options.WaitSeconds);

        if (target == IntPtr.Zero)
            throw new InvalidOperationException("대상 창을 찾지 못했습니다. VoiceClipDesk를 실행한 뒤 다시 시도하세요.");

        string title = GetWindowTitle(target);
        string outputPath = options.OutputPath ?? BuildDefaultOutputPath(title);
        CaptureWindow(target, outputPath, options);

        Console.WriteLine("저장됨: " + outputPath);
        return 0;
    }

    private static void CaptureWindow(IntPtr hWnd, string outputPath, CaptureOptions options)
    {
        if (IsIconic(hWnd))
            ShowWindow(hWnd, SwRestore);

        if (options.UseScreenCopy && !options.NoFocus)
            SetForegroundWindow(hWnd);

        Thread.Sleep(Math.Max(0, options.DelayMilliseconds));

        if (options.UseScreenCopy)
        {
            CaptureWindowFromScreen(hWnd, outputPath, options);
            return;
        }

        CaptureWindowRender(hWnd, outputPath, options);
    }

    private static void CaptureWindowRender(IntPtr hWnd, string outputPath, CaptureOptions options)
    {
        NativeRect windowRect = GetWindowBounds(hWnd);
        int width = windowRect.Right - windowRect.Left;
        int height = windowRect.Bottom - windowRect.Top;

        if (width <= 0 || height <= 0)
            throw new InvalidOperationException("대상 창의 캡처 영역이 비어 있습니다.");

        EnsureOutputDirectory(outputPath);

        using (Bitmap fullBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        using (Graphics graphics = Graphics.FromImage(fullBitmap))
        {
            IntPtr hdc = graphics.GetHdc();
            try
            {
                if (!PrintWindow(hWnd, hdc, 2))
                    throw new InvalidOperationException("창 렌더링 캡처에 실패했습니다. --screen-copy 옵션으로 다시 시도할 수 있습니다.");
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }

            if (options.ClientOnly)
                SaveClientCrop(fullBitmap, windowRect, hWnd, outputPath);
            else
                fullBitmap.Save(outputPath, ImageFormat.Png);
        }
    }

    private static void SaveClientCrop(Bitmap fullBitmap, NativeRect windowRect, IntPtr hWnd, string outputPath)
    {
        NativeRect clientRect = GetClientBounds(hWnd);
        Rectangle crop = new Rectangle(
            Math.Max(0, clientRect.Left - windowRect.Left),
            Math.Max(0, clientRect.Top - windowRect.Top),
            Math.Min(fullBitmap.Width, clientRect.Right - windowRect.Left) - Math.Max(0, clientRect.Left - windowRect.Left),
            Math.Min(fullBitmap.Height, clientRect.Bottom - windowRect.Top) - Math.Max(0, clientRect.Top - windowRect.Top));

        if (crop.Width <= 0 || crop.Height <= 0)
            throw new InvalidOperationException("클라이언트 캡처 영역이 비어 있습니다.");

        using (Bitmap cropped = fullBitmap.Clone(crop, fullBitmap.PixelFormat))
            cropped.Save(outputPath, ImageFormat.Png);
    }

    private static void CaptureWindowFromScreen(IntPtr hWnd, string outputPath, CaptureOptions options)
    {
        NativeRect rect = options.ClientOnly ? GetClientBounds(hWnd) : GetWindowBounds(hWnd);
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;

        if (width <= 0 || height <= 0)
            throw new InvalidOperationException("대상 창의 캡처 영역이 비어 있습니다.");

        EnsureOutputDirectory(outputPath);

        using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
            bitmap.Save(outputPath, ImageFormat.Png);
        }
    }

    private static void EnsureOutputDirectory(string outputPath)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }

    private static NativeRect GetWindowBounds(IntPtr hWnd)
    {
        NativeRect rect;
        int result = DwmGetWindowAttribute(
            hWnd,
            DwmwaExtendedFrameBounds,
            out rect,
            Marshal.SizeOf(typeof(NativeRect)));

        if (result == 0 && rect.Right > rect.Left && rect.Bottom > rect.Top)
            return rect;

        if (!GetWindowRect(hWnd, out rect))
            throw new InvalidOperationException("창 위치를 읽지 못했습니다.");

        return rect;
    }

    private static NativeRect GetClientBounds(IntPtr hWnd)
    {
        NativeRect client;
        if (!GetClientRect(hWnd, out client))
            throw new InvalidOperationException("클라이언트 영역을 읽지 못했습니다.");

        NativePoint topLeft = new NativePoint { X = client.Left, Y = client.Top };
        NativePoint bottomRight = new NativePoint { X = client.Right, Y = client.Bottom };

        if (!ClientToScreen(hWnd, ref topLeft) || !ClientToScreen(hWnd, ref bottomRight))
            throw new InvalidOperationException("클라이언트 영역 좌표를 변환하지 못했습니다.");

        return new NativeRect
        {
            Left = topLeft.X,
            Top = topLeft.Y,
            Right = bottomRight.X,
            Bottom = bottomRight.Y
        };
    }

    private static IntPtr WaitForWindow(CaptureOptions options, int waitSeconds)
    {
        DateTime deadline = DateTime.Now.AddSeconds(Math.Max(0, waitSeconds));

        do
        {
            IntPtr found = FindWindow(options);
            if (found != IntPtr.Zero)
                return found;

            Thread.Sleep(250);
        }
        while (DateTime.Now <= deadline);

        return IntPtr.Zero;
    }

    private static IntPtr FindWindow(CaptureOptions options)
    {
        IntPtr found = IntPtr.Zero;

        EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
        {
            if (!IsWindowVisible(hWnd))
                return true;

            string title = GetWindowTitle(hWnd);
            if (title.Length == 0)
                return true;

            if (WindowMatches(hWnd, title, options))
            {
                found = hWnd;
                return false;
            }

            return true;
        }, IntPtr.Zero);

        return found;
    }

    private static bool WindowMatches(IntPtr hWnd, string title, CaptureOptions options)
    {
        if (!string.IsNullOrEmpty(options.WindowTitlePart) &&
            title.IndexOf(options.WindowTitlePart, StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        if (options.AnyProcess || string.IsNullOrEmpty(options.ProcessNamePart))
            return true;

        string processName = GetProcessName(hWnd);
        return processName.IndexOf(options.ProcessNamePart, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ListVisibleWindows()
    {
        List<string> titles = new List<string>();

        EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
        {
            if (!IsWindowVisible(hWnd))
                return true;

            string title = GetWindowTitle(hWnd);
            if (title.Length > 0)
                titles.Add(GetProcessName(hWnd) + " - " + title);

            return true;
        }, IntPtr.Zero);

        titles.Sort(StringComparer.OrdinalIgnoreCase);

        foreach (string title in titles)
            Console.WriteLine(title);
    }

    private static string GetWindowTitle(IntPtr hWnd)
    {
        int length = GetWindowTextLength(hWnd);
        if (length <= 0)
            return string.Empty;

        StringBuilder builder = new StringBuilder(length + 1);
        GetWindowText(hWnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static string GetProcessName(IntPtr hWnd)
    {
        try
        {
            uint processId;
            GetWindowThreadProcessId(hWnd, out processId);
            if (processId == 0)
                return "";

            using (Process process = Process.GetProcessById((int)processId))
                return process.ProcessName;
        }
        catch
        {
            return "";
        }
    }

    private static string BuildDefaultOutputPath(string windowTitle)
    {
        string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        string shotsDirectory = Path.Combine(baseDirectory, "ManualShots");
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string safeTitle = MakeSafeFileName(string.IsNullOrWhiteSpace(windowTitle) ? "VoiceClipDesk" : windowTitle);
        return Path.Combine(shotsDirectory, timestamp + "_" + safeTitle + ".png");
    }

    private static string MakeSafeFileName(string text)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        StringBuilder builder = new StringBuilder(text.Length);

        foreach (char c in text)
        {
            bool isInvalid = false;
            for (int i = 0; i < invalid.Length; i++)
            {
                if (c == invalid[i])
                {
                    isInvalid = true;
                    break;
                }
            }

            builder.Append(isInvalid ? '_' : c);
        }

        return builder.ToString().Trim();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("VoiceClipDesk ManualCapture");
        Console.WriteLine();
        Console.WriteLine("사용:");
        Console.WriteLine("  ManualCapture.exe");
        Console.WriteLine("  ManualCapture.exe --out ManualShots\\01_start.png");
        Console.WriteLine("  ManualCapture.exe --window VoiceClipDesk --out ManualShots\\02_library.png");
        Console.WriteLine();
        Console.WriteLine("옵션:");
        Console.WriteLine("  --process <텍스트>  이 텍스트가 들어간 프로세스를 우선 캡처합니다. 기본값: VoiceClipDesk_AllInOne");
        Console.WriteLine("  --window <텍스트>   제목에 이 텍스트가 들어간 창을 캡처합니다. 기본값: VoiceClipDesk");
        Console.WriteLine("  --any-process       프로세스명 필터를 끄고 창 제목만으로 찾습니다.");
        Console.WriteLine("  --active            현재 활성 창을 캡처합니다.");
        Console.WriteLine("  --out <경로>        PNG 저장 경로를 지정합니다. 기본값: ManualShots\\타임스탬프_창제목.png");
        Console.WriteLine("  --client            창 테두리를 제외한 클라이언트 영역만 캡처합니다.");
        Console.WriteLine("  --screen-copy       창 렌더링 대신 실제 화면을 복사합니다. 다른 창이 가리면 함께 찍힙니다.");
        Console.WriteLine("  --wait <초>         대상 창을 기다릴 시간입니다. 기본값: 15");
        Console.WriteLine("  --delay <ms>        창을 앞으로 가져온 뒤 캡처 전 기다릴 시간입니다. 기본값: 250");
        Console.WriteLine("  --no-focus          캡처 전에 대상 창을 앞으로 가져오지 않습니다.");
        Console.WriteLine("  --list              현재 보이는 창 제목을 출력합니다.");
        Console.WriteLine("  --help              도움말을 출력합니다.");
    }

    private static void SetProcessDpiAwareIfAvailable()
    {
        try
        {
            SetProcessDPIAware();
        }
        catch
        {
        }
    }

    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    private sealed class CaptureOptions
    {
        public string WindowTitlePart = "VoiceClipDesk";
        public string ProcessNamePart = "VoiceClipDesk_AllInOne";
        public string OutputPath;
        public int WaitSeconds = DefaultWaitSeconds;
        public int DelayMilliseconds = DefaultDelayMilliseconds;
        public bool ClientOnly;
        public bool UseActiveWindow;
        public bool UseScreenCopy;
        public bool AnyProcess;
        public bool NoFocus;
        public bool ListWindows;
        public bool Help;

        public static CaptureOptions Parse(string[] args)
        {
            CaptureOptions options = new CaptureOptions();

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];

                if (arg == "--help" || arg == "-h" || arg == "/?")
                {
                    options.Help = true;
                }
                else if (arg == "--list")
                {
                    options.ListWindows = true;
                }
                else if (arg == "--active")
                {
                    options.UseActiveWindow = true;
                }
                else if (arg == "--any-process")
                {
                    options.AnyProcess = true;
                }
                else if (arg == "--client")
                {
                    options.ClientOnly = true;
                }
                else if (arg == "--screen-copy")
                {
                    options.UseScreenCopy = true;
                }
                else if (arg == "--no-focus")
                {
                    options.NoFocus = true;
                }
                else if (arg == "--window")
                {
                    options.WindowTitlePart = ReadValue(args, ref i, arg);
                }
                else if (arg == "--process")
                {
                    options.ProcessNamePart = ReadValue(args, ref i, arg);
                }
                else if (arg == "--out")
                {
                    options.OutputPath = ReadValue(args, ref i, arg);
                }
                else if (arg == "--wait")
                {
                    options.WaitSeconds = ParseInt(ReadValue(args, ref i, arg), "wait");
                }
                else if (arg == "--delay")
                {
                    options.DelayMilliseconds = ParseInt(ReadValue(args, ref i, arg), "delay");
                }
                else
                {
                    throw new ArgumentException("알 수 없는 옵션입니다: " + arg);
                }
            }

            return options;
        }

        private static string ReadValue(string[] args, ref int index, string optionName)
        {
            if (index + 1 >= args.Length)
                throw new ArgumentException(optionName + " 옵션에는 값이 필요합니다.");

            index++;
            return args[index];
        }

        private static int ParseInt(string value, string name)
        {
            int parsed;
            if (!int.TryParse(value, out parsed) || parsed < 0)
                throw new ArgumentException(name + " 값은 0 이상의 숫자여야 합니다.");

            return parsed;
        }
    }
}
