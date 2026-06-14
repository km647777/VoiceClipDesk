using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace VoiceClipDesk
{
    public class UiSmokeTests
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                Run(args);
                Console.WriteLine("UI smoke tests passed");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                return 1;
            }
        }

        private static void Run(string[] args)
        {
            string root = args != null && args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            string dataDir = Path.Combine(Path.GetTempPath(), "VoiceClipDeskUiData_" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("VOICECLIPDESK_DATA_DIR", dataDir);
            Application app = new Application();
            app.Resources.MergedDictionaries.Add(Theme.Create());

            StartWindow start = new StartWindow(root);
            AssertEqual("VoiceClipDesk", start.Title, "start window title");
            AssertWindowIcon(start, "start window icon");
            AssertContains(start.Content as DependencyObject, "VoiceClipDesk", "start brand title");
            AssertContains(start.Content as DependencyObject, "라이브러리 열기", "start primary action");
            AssertContains(start.Content as DependencyObject, "찾고, 자르고, 끌어놓기", "start short tagline");
            AssertNotContains(start.Content as DependencyObject, "FL Studio", "start long tagline");
            AssertStartWindowDoesNotPrefillPaths(start);

            MainWindow main = new MainWindow(root, FindTextFile(root));
            AssertEqual("VoiceClipDesk", main.Title, "main window title");
            AssertWindowIcon(main, "main window icon");
            AssertContains(main.Content as DependencyObject, "VoiceClipDesk", "main brand title");
            AssertContains(main.Content as DependencyObject, "찾고, 자르고, 끌어놓기", "main short tagline");
            AssertNotContains(main.Content as DependencyObject, "FL Studio", "main long tagline");
            AssertNotContains(main.Content as DependencyObject, "≋", "removed header logo mark");
            AssertNotContains(main.Content as DependencyObject, "□", "removed custom maximize button");
            AssertContains(main.Content as DependencyObject, "드래그 내보내기", "drag export action");
            AssertContains(main.Content as DependencyObject, "파일로 저장", "save action");

            AssertSearchBoxKeepsReadableWidthAfterTyping(main);
            AssertPlayGlyphHasBreathingRoom(main);
            AssertSortModesOrderEntries(root);
            AssertListContextMenuAndActions(main);
            AssertLibraryTabs(main, root);
            AssertAudioOnlyLibraryCanOpen(root);
            AssertSetupAllowsAudioOnlyOpen(root);
            AssertUnreadableWavsDoNotBlockLibrary(root);
            AssertRefreshReloadsTextDatabaseChanges(root);
            AssertDialogueChangesArePendingUntilApplied(root);
            AssertDragExportUsesProjectClipFolder(root);
            AssertDragExportCreatesUniqueRetainedFiles(root);
            AssertDragExportHasNoResultCleanupHook();
            AssertDragExportHandsOffRetainedClipDirectly(root);
            AssertSettingsMenuRespectsLibraryReadiness(root);
            AssertSettingsDialogUsesStyledControls(main);
            AssertSettingsOpenAsIntegratedOverlay(main);
            AssertNoSystemMessageBoxesRemain(root);
            AssertMainDialogsUseIntegratedOverlays(root);
            AssertSettingsGeneralSections(main);
            AssertResetSettingsCanTargetUserDataParts(main);
            AssertErrorReportServiceWritesReports();
            AssertExpectedUiBlockingCallsAreScoped(root);
            AssertCustomPatternTextBoxIsReadable(main);
            AssertSettingsApplyImmediately(main);
            AssertThemePalettesUseDistinctAccents();
            AssertCustomExportFileNamePattern();
            AssertCustomExportFilePathRoot();
            AssertMissingCustomExportPathResetsToDefault(main);
            AssertNewTabChoiceAndClipManagerMode(root);
            AssertClipDeleteStopsPlaybackState(root);
            AssertSidebarCategoryListCanScroll(main);
            AssertRuleAndDialogueDetailsUseSheetLikeControls(main);
            AssertVoiceGroupAndSettingsSurface(main);
            AssertRelativeFolderAutocompleteUsesLibrarySubfolders(root);
            AssertSidebarToggleAndSplitters(main);
            AssertTallWindowUsesAvailableWorkspaceHeight(main);
            AssertSelectionPlaybackKeepsSelectionStart(main);
            AssertPreviewRangeEndStopsAudio(main);
            AssertSecondSelectionPlaybackStartsWithoutWaitingForReopen(main);
            AssertSpaceShortcutPlaysSelection(main);
            AssertWaveformWheelZoomsAroundCursor();
            AssertWaveformClipsAndScrollsWhenZoomed();
            AssertMainWaveformShowsHorizontalScrollWhenZoomed(main);
            if (Directory.Exists(dataDir))
                Directory.Delete(dataDir, true);
        }

        private static string FindTextFile(string folder)
        {
            if (!Directory.Exists(folder))
                return Path.Combine(folder, "missing.txt");
            string candidate = Directory.GetFiles(folder, "*.txt").FirstOrDefault();
            return candidate ?? Path.Combine(folder, "missing.txt");
        }

        private static void AssertStartWindowDoesNotPrefillPaths(StartWindow start)
        {
            string audioFolder = (string)GetPrivateField(start, "_audioFolder").GetValue(start);
            string txtPath = (string)GetPrivateField(start, "_txtPath").GetValue(start);
            Button enterButton = (Button)GetPrivateField(start, "_enterButton").GetValue(start);

            if (!String.IsNullOrEmpty(audioFolder))
                throw new Exception("start window should not prefill an audio folder path");
            if (!String.IsNullOrEmpty(txtPath))
                throw new Exception("start window should not prefill a dialogue txt path");
            if (enterButton.IsEnabled)
                throw new Exception("library open button should stay disabled until both paths are chosen");
            if (!ExplorerFolderPicker.UsesNativeFolderPicker)
                throw new Exception("folder picker should use the native folder selection dialog, not an OpenFileDialog filename workaround");
        }

        private static void AssertLibraryTabs(MainWindow main, string root)
        {
            main = new MainWindow(root, FindTextFile(root));
            Panel tabsPanel = (Panel)GetPrivateField(main, "_libraryTabsPanel").GetValue(main);
            Button newTabButton = (Button)GetPrivateField(main, "_newLibraryTabButton").GetValue(main);
            ICollection sessions = (ICollection)GetPrivateField(main, "_librarySessions").GetValue(main);

            if (tabsPanel == null || newTabButton == null)
                throw new Exception("main window should expose a browser-like library tab strip with a new-tab button");
            if (sessions == null || sessions.Count != 1)
                throw new Exception("main window should start with exactly one library session");

            InvokePrivate(main, "CreateBlankLibraryTab");
            IList sessionList = (IList)GetPrivateField(main, "_librarySessions").GetValue(main);
            sessions = sessionList;
            if (sessions.Count != 2)
                throw new Exception("new library tab should add a blank session before asking for paths");
            if (tabsPanel.Children.Count < 3)
                throw new Exception("tab strip should render existing tabs plus the new-tab button");

            FrameworkElement setupPanel = (FrameworkElement)GetPrivateField(main, "_librarySetupPanel").GetValue(main);
            Grid bodyGrid = (Grid)GetPrivateField(main, "_bodyGrid").GetValue(main);
            if (setupPanel == null || setupPanel.Visibility != Visibility.Visible)
                throw new Exception("blank library tab should show the in-window library setup screen");
            if (bodyGrid.Visibility != Visibility.Collapsed)
                throw new Exception("blank library tab should hide the loaded library workspace");

            object blankSession = sessionList[1];
            InvokePrivate(main, "CloseLibrarySession", blankSession);
            sessionList = (IList)GetPrivateField(main, "_librarySessions").GetValue(main);
            if (sessionList.Count != 1)
                throw new Exception("tab close should remove the chosen library session");

            InvokePrivate(main, "CloseLibrarySession", sessionList[0]);
            sessionList = (IList)GetPrivateField(main, "_librarySessions").GetValue(main);
            if (sessionList.Count != 1)
                throw new Exception("closing the last tab should leave one blank setup tab");
            setupPanel = (FrameworkElement)GetPrivateField(main, "_librarySetupPanel").GetValue(main);
            if (setupPanel.Visibility != Visibility.Visible)
                throw new Exception("closing the last tab should leave the setup screen visible");
        }

        private static void AssertAudioOnlyLibraryCanOpen(string root)
        {
            MainWindow audioOnly = new MainWindow(root, "");
            bool ready = (bool)InvokePrivate(audioOnly, "IsCurrentSessionReady");
            if (!ready)
                throw new Exception("library should be ready with a valid audio folder even when no TXT file is selected");

            InvokePrivate(audioOnly, "LoadEntries");
            ICollectionView view = (ICollectionView)GetPrivateField(audioOnly, "_view").GetValue(audioOnly);
            if (view == null || view.Cast<object>().Count() == 0)
                throw new Exception("audio-only library should load wav clips without a dialogue TXT");
        }

        private static void AssertSetupAllowsAudioOnlyOpen(string root)
        {
            MainWindow blank = new MainWindow("", "");
            object session = GetPrivateField(blank, "_currentSession").GetValue(blank);
            session.GetType().GetField("AudioFolder").SetValue(session, root);
            session.GetType().GetField("TxtPath").SetValue(session, "");
            InvokePrivate(blank, "UpdateLibrarySetupState");

            Button open = (Button)GetPrivateField(blank, "_tabOpenButton").GetValue(blank);
            if (!open.IsEnabled)
                throw new Exception("setup screen should enable library open when only a valid audio folder is chosen");
        }

        private static void AssertDialogueChangesArePendingUntilApplied(string root)
        {
            string temp = CreateAudioOnlyLibrary(root);
            try
            {
                MainWindow window = new MainWindow(temp, "");
                InvokePrivate(window, "LoadEntries");
                ObservableCollection<VoiceEntry> entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                VoiceEntry entry = entries.First();
                string expectedTxt = Path.Combine(temp, Path.GetFileName(temp) + "_text_database.txt");

                InvokePrivate(window, "ApplyDialogueChange", entry, "새 대사", true);
                if (File.Exists(expectedTxt))
                    throw new Exception("dialogue edits should stay pending and should not create a TXT file until applied");

                IDictionary pending = (IDictionary)GetPrivateField(window, "_pendingDialogueChanges").GetValue(window);
                if (pending.Count != 1)
                    throw new Exception("dialogue edit should be tracked as one pending change");

                FrameworkElement pendingBar = (FrameworkElement)GetPrivateField(window, "_pendingDialogueBar").GetValue(window);
                if (pendingBar.Visibility != Visibility.Visible)
                    throw new Exception("pending dialogue bar should become visible after an edit");

                InvokePrivate(window, "ApplyPendingDialogueChanges");
                if (!File.Exists(expectedTxt))
                    throw new Exception("applying a pending edit without a TXT should create the default text database file");
                string saved = File.ReadAllText(expectedTxt);
                if (!saved.Contains(entry.FileName + " : 새 대사"))
                    throw new Exception("created text database should contain the edited dialogue line");
                if (pending.Count != 0)
                    throw new Exception("pending changes should clear after applying");
            }
            finally
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);
            }
        }

        private static void AssertRefreshReloadsTextDatabaseChanges(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            string txt = Path.Combine(tempLibrary, "dialogue.txt");
            try
            {
                string wavName = Path.GetFileName(Directory.GetFiles(tempLibrary, "*.wav").First());
                File.WriteAllText(txt, wavName + " : before", System.Text.Encoding.UTF8);

                MainWindow window = new MainWindow(tempLibrary, txt);
                InvokePrivate(window, "LoadEntries");
                ObservableCollection<VoiceEntry> entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                if (entries.First().Text != "before")
                    throw new Exception("refresh test should start from the initial TXT dialogue");

                File.WriteAllText(txt, wavName + " : after", System.Text.Encoding.UTF8);
                InvokePrivate(window, "ReloadEntries");
                entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                if (entries.First().Text != "after")
                    throw new Exception("library refresh should reload external TXT edits");

                File.Delete(txt);
                InvokePrivate(window, "ReloadEntries");
                entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                if (entries.First().HasText)
                    throw new Exception("library refresh should clear displayed dialogue when the TXT file was removed");

                string reloadText = (string)GetPrivateField(window, "_lastRefreshLabel").GetValue(window);
                if (String.IsNullOrEmpty(reloadText))
                    throw new Exception("library refresh should update a visible refresh status label so the button does not feel inert");
            }
            finally
            {
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static void AssertUnreadableWavsDoNotBlockLibrary(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            try
            {
                File.WriteAllText(Path.Combine(tempLibrary, "broken.wav"), "not a wav", System.Text.Encoding.UTF8);
                MainWindow window = new MainWindow(tempLibrary, "");
                InvokePrivate(window, "LoadEntries");
                ObservableCollection<VoiceEntry> entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                if (entries.Count != 1)
                    throw new Exception("library load should skip unreadable wav files and keep readable files");
            }
            finally
            {
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static void AssertDragExportUsesProjectClipFolder(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            string target = null;
            try
            {
                string source = Directory.GetFiles(tempLibrary, "*.wav").First();
                target = WavFile.CreateTempTrim(source, Path.GetFileName(source), tempLibrary, 0, 0.05);
                string expectedRoot = ExpectedProgramVoiceClipDeskFolder();
                string expectedFolder = Path.Combine(
                    expectedRoot,
                    "VoiceClips",
                    Path.GetFileName(tempLibrary) + "_Clip");

                if (!target.StartsWith(expectedFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("drag export should create clips under the program VoiceClipDesk\\VoiceClips library folder, got " + target);
                if (!File.Exists(target))
                    throw new Exception("drag export should create the trimmed wav file at the returned path");
            }
            finally
            {
                if (!String.IsNullOrEmpty(target) && Directory.Exists(Path.GetDirectoryName(target)))
                    Directory.Delete(Path.GetDirectoryName(target), true);
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static void AssertDragExportCreatesUniqueRetainedFiles(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            string first = null;
            string second = null;
            try
            {
                string source = Directory.GetFiles(tempLibrary, "*.wav").First();
                first = WavFile.CreateTempTrim(source, Path.GetFileName(source), tempLibrary, 0, 0.05);
                second = WavFile.CreateTempTrim(source, Path.GetFileName(source), tempLibrary, 0, 0.05);
                if (String.Equals(first, second, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("repeated drag exports should create a unique retained clip instead of overwriting the first file");
                if (!File.Exists(first) || !File.Exists(second))
                    throw new Exception("repeated drag exports should keep both retained clip files");
            }
            finally
            {
                string dir = !String.IsNullOrEmpty(first) ? Path.GetDirectoryName(first) :
                    (!String.IsNullOrEmpty(second) ? Path.GetDirectoryName(second) : null);
                if (!String.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    Directory.Delete(dir, true);
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static void AssertDragExportHasNoResultCleanupHook()
        {
            MethodInfo hook = typeof(WavFile).GetMethod(
                "HandleDragExportResult",
                BindingFlags.Public | BindingFlags.Static);
            if (hook != null)
                throw new Exception("drag export should not keep a result-based cleanup hook; exported clips are cleaned up only by Clip Manager or Reset");
        }

        private static void AssertDragExportHandsOffRetainedClipDirectly(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            string retainedTarget = null;
            try
            {
                string source = Directory.GetFiles(tempLibrary, "*.wav").First();
                retainedTarget = WavFile.CreateTempTrim(source, Path.GetFileName(source), tempLibrary, 0, 0.05);
                if (!File.Exists(retainedTarget))
                    throw new Exception("drag export should retain the created clip in the managed VoiceClips folder");

                string program = File.ReadAllText(Path.Combine(root, "VoiceClipDesk", "Program.cs"), System.Text.Encoding.UTF8);
                if (program.Contains("_DragTransfer") || program.Contains("CreateDragTransferCopy"))
                    throw new Exception("drag export should not create or hand off internal _DragTransfer copies");

                string mainDrag = ExtractMethodBody(program, "DragEditorSelection");
                string cutterDrag = ExtractMethodBody(program, "DragButtonMouseMove");
                if (mainDrag.Contains("BeginExpectedUiBlock") || cutterDrag.Contains("BeginExpectedUiBlock"))
                    throw new Exception("drag-drop should remain reportable instead of suppressing freeze diagnostics");
                if (!mainDrag.Contains("DragDrop.DoDragDrop(_editorDragButton") || !cutterDrag.Contains("DragDrop.DoDragDrop(_dragButton"))
                    throw new Exception("drag-drop should run from the real WPF drag source so FL Studio accepts the drop");
                if (!mainDrag.Contains("CreateFileDropData(retained)") || !cutterDrag.Contains("CreateFileDropData(retained)"))
                    throw new Exception("drag data should hand off the retained managed clip path directly");

                string helper = ExtractMethodBody(program, "CreateFileDropData");
                if (!helper.Contains("DataFormats.FileDrop") ||
                    !helper.Contains("Preferred DropEffect") ||
                    !helper.Contains("DragDropEffects.Copy"))
                    throw new Exception("drag data should advertise a copy file-drop effect for DAW targets");

                if (!program.Contains("DisableProcessWindowsGhosting"))
                    throw new Exception("app should disable Windows ghosting because OLE drag-drop can legitimately block the UI thread while FL processes the drop");
            }
            finally
            {
                if (!String.IsNullOrEmpty(retainedTarget) && Directory.Exists(Path.GetDirectoryName(retainedTarget)))
                    Directory.Delete(Path.GetDirectoryName(retainedTarget), true);
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static string ExpectedProgramVoiceClipDeskFolder()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (String.Equals(Path.GetFileName(baseDir), "VoiceClipDesk", StringComparison.OrdinalIgnoreCase))
                return baseDir;
            return Path.Combine(baseDir, "VoiceClipDesk");
        }

        private static void AssertSettingsMenuRespectsLibraryReadiness(string root)
        {
            MainWindow blank = new MainWindow("", "");
            ContextMenu blankMenu = (ContextMenu)InvokePrivate(blank, "BuildSettingsMenu");
            MenuItem blankLoad = blankMenu.Items.OfType<MenuItem>().FirstOrDefault(i => Convert.ToString(i.Header).Contains("TXT 불러오기"));
            if (blankLoad == null || blankLoad.IsEnabled)
                throw new Exception("TXT load menu should be disabled while the tab has not opened an audio library");

            MainWindow ready = new MainWindow(root, "");
            ContextMenu readyMenu = (ContextMenu)InvokePrivate(ready, "BuildSettingsMenu");
            MenuItem readyLoad = readyMenu.Items.OfType<MenuItem>().FirstOrDefault(i => Convert.ToString(i.Header).Contains("TXT 불러오기"));
            if (readyLoad == null || !readyLoad.IsEnabled)
                throw new Exception("TXT load menu should be enabled after an audio library is open");

            MenuItem settingsItem = readyMenu.Items.OfType<MenuItem>().FirstOrDefault(i => Convert.ToString(i.Header) == "설정");
            if (settingsItem == null)
                throw new Exception("settings menu should open a single Settings window rather than exposing category settings as a top-level item");
            if (readyMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("분류 세부 설정")))
                throw new Exception("category settings should live inside the Settings window");
            AssertAppStyledContextMenu(readyMenu, "settings menu");
        }

        private static void AssertRuleAndDialogueDetailsUseSheetLikeControls(MainWindow main)
        {
            ObservableCollection<CategoryRule> rules = new ObservableCollection<CategoryRule>();
            rules.Add(new CategoryRule { Keyword = "Blooming", DisplayName = "Blooming" });
            FrameworkElement ruleContent = (FrameworkElement)InvokePrivate(main, "BuildCategorySettingsContent", rules, new Window());
            DataGrid ruleGrid = FindVisualChild<DataGrid>(ruleContent);
            if (ruleGrid == null || ruleGrid.Columns.Count < 3)
                throw new Exception("category settings should use a sheet-like DataGrid with action columns");
            if (!ContainsText(ruleContent, "추가"))
                throw new Exception("category settings should expose separate input fields and an add button");

            VoiceEntry entry = new VoiceEntry { FileName = "sample.wav", Text = "after", OriginalText = "before" };
            InvokePrivate(main, "ApplyDialogueChange", entry, "after", true);
            FrameworkElement changesContent = (FrameworkElement)InvokePrivate(main, "BuildPendingDialogueChangesContent", new Window());
            DataGrid changesGrid = FindVisualChild<DataGrid>(changesContent);
            if (changesGrid == null || changesGrid.Columns.Count < 3)
                throw new Exception("pending dialogue details should use a sheet-like DataGrid with file/before/after columns");
        }

        private static void AssertSettingsDialogUsesStyledControls(MainWindow main)
        {
            FrameworkElement settings = (FrameworkElement)InvokePrivate(main, "BuildSettingsContent", new Window());
            if (FindVisualChild<TabControl>(settings) != null || FindVisualChild<ComboBox>(settings) != null)
                throw new Exception("Settings should use styled in-app tab and option controls instead of default WPF tab/combo widgets");
            if (!ContainsText(settings, "일반") || !ContainsText(settings, "분류"))
                throw new Exception("Settings should expose general and category sections");
            if (!ContainsText(settings, "시각") || !ContainsText(settings, "파일") || !ContainsText(settings, "편집"))
                throw new Exception("general settings should expose visual/file/edit subsections");
            FrameworkElement patternEditor = (FrameworkElement)InvokePrivate(main, "BuildExportFileNamePatternContent", new Window());
            if (!ContainsText(patternEditor, "[file_name]") || !ContainsText(patternEditor, "[duration]") ||
                !ContainsText(patternEditor, "[date]") || !ContainsText(patternEditor, ".wav"))
                throw new Exception("custom filename editor should expose token buttons and a fixed .wav extension");
            Button categoryTab = FindButtonByContent(settings, "분류");
            if (categoryTab != null)
                categoryTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!ContainsText(settings, "분류 세부 설정"))
                throw new Exception("Category rules should be available inside the Settings window");
        }

        private static void AssertSettingsOpenAsIntegratedOverlay(MainWindow main)
        {
            InvokePrivate(main, "ShowSettingsDialog");

            FrameworkElement overlay = (FrameworkElement)GetPrivateField(main, "_settingsOverlay").GetValue(main);
            Grid root = (Grid)GetPrivateField(main, "_rootLayout").GetValue(main);
            Grid body = (Grid)GetPrivateField(main, "_bodyGrid").GetValue(main);
            if (overlay == null || overlay.Visibility != Visibility.Visible || !root.Children.Contains(overlay))
                throw new Exception("settings should open as an integrated overlay inside the main window");
            if (!(body.Effect is BlurEffect))
                throw new Exception("main workspace should blur while the integrated settings overlay is open");
            if (!ContainsText(overlay, "일반") || !ContainsText(overlay, "초기화"))
                throw new Exception("integrated settings overlay should reuse the Settings content");
            Button close = FindButtonByContent(overlay, "×");
            if (close == null || close.Width < 30 || close.Height < 30)
                throw new Exception("integrated settings overlay should expose an outside round close button");

            FrameworkElement modalContent = (FrameworkElement)InvokePrivate(
                main,
                "BuildResetConfirmationContent",
                "초기화 대상\n- 사용자 데이터 전체: " + AppStorage.DirectoryPath,
                (Action)delegate { },
                (Action)delegate { });
            InvokePrivate(main, "ShowSettingsModalContent", modalContent);
            FrameworkElement resetModal = (FrameworkElement)GetPrivateField(main, "_settingsModalOverlay").GetValue(main);
            if (resetModal == null || !ContainsText(resetModal, "초기화 확인"))
                throw new Exception("reset confirmation should open as a higher integrated modal inside the settings overlay");
            FrameworkElement settingsHost = (FrameworkElement)GetPrivateField(main, "_settingsOverlayHost").GetValue(main);
            if (!(settingsHost.Effect is BlurEffect))
                throw new Exception("settings panel should blur behind reset confirmation instead of spawning a separate window");
            InvokePrivate(main, "CloseSettingsModalContent");

            MouseButtonEventArgs clickOutside = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left);
            clickOutside.RoutedEvent = UIElement.MouseLeftButtonDownEvent;
            overlay.RaiseEvent(clickOutside);

            object closedOverlay = GetPrivateField(main, "_settingsOverlay").GetValue(main);
            if (closedOverlay != null || body.Effect != null)
                throw new Exception("clicking outside the settings panel should close the overlay and clear the blur");
        }

        private static void AssertNoSystemMessageBoxesRemain(string root)
        {
            string source = Path.Combine(root, "VoiceClipDesk", "Program.cs");
            if (!File.Exists(source))
                throw new Exception("Program.cs source should be available for UI chrome checks");

            string text = File.ReadAllText(source, System.Text.Encoding.UTF8);
            if (text.Contains("MessageBox.Show") ||
                text.Contains("MessageBoxResult") ||
                text.Contains("MessageBoxButton") ||
                text.Contains("MessageBoxImage"))
                throw new Exception("app should not use default Windows MessageBox chrome; use the app-styled dialog helpers instead");
        }

        private static void AssertMainDialogsUseIntegratedOverlays(string root)
        {
            string source = Path.Combine(root, "VoiceClipDesk", "Program.cs");
            string text = File.ReadAllText(source, System.Text.Encoding.UTF8);
            string[] methods = new[]
            {
                "ShowNewTabChoiceDialog",
                "ShowExportFileNamePatternDialog",
                "ShowExportFilePathDialog",
                "ShowCategorySettingsDialog",
                "ShowClipRenameDialog",
                "ShowDialogueEditDialog",
                "ShowPendingDialogueChangesDialog"
            };

            foreach (string method in methods)
            {
                int start = text.IndexOf("private ", StringComparison.Ordinal);
                start = text.IndexOf(method, start < 0 ? 0 : start, StringComparison.Ordinal);
                if (start < 0)
                    throw new Exception(method + " should exist");
                int next = text.IndexOf("\n        private ", start + method.Length, StringComparison.Ordinal);
                string body = next < 0 ? text.Substring(start) : text.Substring(start, next - start);
                if (body.Contains("new Window()") || body.Contains(".ShowDialog()"))
                    throw new Exception(method + " should use the integrated modal overlay with background blur, not a standalone Window");
            }
        }

        private static void AssertExpectedUiBlockingCallsAreScoped(string root)
        {
            string source = Path.Combine(root, "VoiceClipDesk", "Program.cs");
            string text = File.ReadAllText(source, System.Text.Encoding.UTF8);
            string[] methods = new[]
            {
                "PickTextFile",
                "AddLibraryTabFromPicker",
                "PickSessionTextFile",
                "LoadTextFileForCurrentLibrary",
                "SaveEditorSelection",
                "SaveSelection"
            };

            foreach (string method in methods)
            {
                string body = ExtractMethodBody(text, method);
                if (!body.Contains("BeginExpectedUiBlock"))
                    throw new Exception(method + " should mark native dialogs or drag-drop as expected UI blocking work");
            }

            int folderDialog = text.IndexOf("dialog.Show(ownerHandle)", StringComparison.Ordinal);
            if (folderDialog < 0)
                throw new Exception("native folder picker should still use the native dialog API");
            int folderStart = Math.Max(0, folderDialog - 900);
            string folderBody = text.Substring(folderStart, Math.Min(text.Length - folderStart, 1800));
            if (!folderBody.Contains("BeginExpectedUiBlock"))
                throw new Exception("native folder picker should mark its modal dialog as expected UI blocking work");
        }

        private static string ExtractMethodBody(string text, string method)
        {
            int start = -1;
            string[] prefixes = new[] { "private void ", "private bool ", "private string ", "public static void ", "public static string ", "internal static DataObject " };
            foreach (string prefix in prefixes)
            {
                int candidate = text.IndexOf(prefix + method, StringComparison.Ordinal);
                if (candidate >= 0 && (start < 0 || candidate < start))
                    start = candidate;
            }
            if (start < 0)
                throw new Exception(method + " should exist");
            int next = text.IndexOf("\n        private ", start + method.Length, StringComparison.Ordinal);
            if (next < 0)
                next = text.IndexOf("\n        public ", start + method.Length, StringComparison.Ordinal);
            if (next < 0)
                next = text.Length;
            return text.Substring(start, next - start);
        }

        private static void AssertSettingsGeneralSections(MainWindow main)
        {
            FrameworkElement general = (FrameworkElement)InvokePrivate(main, "BuildGeneralSettingsPanel", new Window());
            if (!ContainsText(general, "시각") || !ContainsText(general, "파일") || !ContainsText(general, "편집"))
                throw new Exception("general settings should be split into visual/file/edit sections");
            Button visualTab = FindButtonByContent(general, "시각");
            if (visualTab == null || visualTab.Height >= 38 || visualTab.MinWidth >= 88)
                throw new Exception("general settings sub-tabs should look smaller and visually distinct from top-level settings tabs");
            if (!ContainsText(general, "인터페이스 크기") || !ContainsText(general, "테마 설정"))
                throw new Exception("visual settings section should contain interface scale and theme controls");

            Button fileTab = FindButtonByContent(general, "파일");
            if (fileTab != null)
                fileTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!ContainsText(general, "기본 정렬 방식") ||
                !ContainsText(general, "기본 정렬 방향") ||
                !ContainsText(general, "드래그 내보내기 파일명") ||
                !ContainsText(general, "드래그 내보내기 파일 경로"))
                throw new Exception("file settings section should contain sort and drag export filename/path controls");

            Button editTab = FindButtonByContent(general, "편집");
            if (editTab != null)
                editTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!ContainsText(general, "파형 확대 감도"))
                throw new Exception("edit settings section should contain waveform zoom sensitivity controls");
        }

        private static void AssertResetSettingsCanTargetUserDataParts(MainWindow main)
        {
            FrameworkElement settings = (FrameworkElement)InvokePrivate(main, "BuildSettingsContent", new Window());
            if (!ContainsText(settings, "초기화"))
                throw new Exception("settings should expose a reset tab");

            Button resetTab = FindButtonByContent(settings, "초기화");
            if (resetTab == null)
                throw new Exception("settings reset tab should be clickable");
            resetTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            if (!ContainsText(settings, "내보낸 클립") ||
                !ContainsText(settings, "사용자 데이터 전체") ||
                !ContainsText(settings, "최근 라이브러리") ||
                !ContainsText(settings, "설정값") ||
                !ContainsText(settings, "분류 규칙"))
                throw new Exception("reset settings should expose exported clips and user-data subtargets");
            if (FindVisualChildren<CheckBox>(settings).Count < 5)
                throw new Exception("reset settings should use recognizable checkbox controls for reset targets");
            if (FindVisualChildren<CheckBox>(settings).Any(c => c.Style == null))
                throw new Exception("reset settings checkboxes should use custom templates without duplicate native checkbox glyphs");
            if (FindVisualChildren<ToggleButton>(settings).Any(t => !(t is CheckBox)))
                throw new Exception("reset settings should not use full-card toggle buttons that look like selected panels");
            if (!ContainsText(settings, AppStorage.DirectoryPath))
                throw new Exception("reset settings should show the exact user-data folder for manual cleanup");

            string resetSummary = (string)InvokePrivate(main, "BuildResetSummary", false, true, false, false, false);
            FrameworkElement confirmContent = (FrameworkElement)InvokePrivate(
                main,
                "BuildResetConfirmationContent",
                resetSummary,
                (Action)delegate { },
                (Action)delegate { });
            if (!ContainsText(confirmContent, "초기화 확인") ||
                !ContainsText(confirmContent, "수동 삭제") ||
                !ContainsText(confirmContent, AppStorage.DirectoryPath))
                throw new Exception("reset confirmation should use app-styled content and repeat the manual user-data cleanup path");
            if (FindButtonByContent(confirmContent, "초기화") == null ||
                FindButtonByContent(confirmContent, "아니요") == null)
                throw new Exception("reset confirmation should expose app-styled confirm and cancel actions");

            ProgressBar restartProgress = new ProgressBar();
            FrameworkElement completeContent = (FrameworkElement)InvokePrivate(
                main,
                "BuildResetCompleteContent",
                restartProgress,
                (Action)delegate { });
            if (!ContainsText(completeContent, "초기화 완료") ||
                !ContainsText(completeContent, "5초") ||
                FindButtonByContent(completeContent, "바로 재시작") == null)
                throw new Exception("reset completion should show a 5-second app-styled restart countdown with an immediate restart action");
            if (!FindVisualChildren<ProgressBar>(completeContent).Any(p => Object.ReferenceEquals(p, restartProgress)))
                throw new Exception("reset completion should render the restart countdown as a progress bar");
            FrameworkElement failureContent = (FrameworkElement)InvokePrivate(
                main,
                "BuildResetNoticeContent",
                "초기화 실패",
                "초기화 중 문제가 생겼습니다.",
                "닫기",
                (Action)delegate { });
            if (!ContainsText(failureContent, "초기화 실패") ||
                !ContainsText(failureContent, "초기화 중 문제가 생겼습니다.") ||
                FindButtonByContent(failureContent, "닫기") == null)
                throw new Exception("reset failure notice should also use app-styled content instead of a system message box");

            string dataDir = AppStorage.DirectoryPath;
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(Path.Combine(dataDir, "recent_libraries.tsv"), "recent", System.Text.Encoding.UTF8);
            File.WriteAllText(Path.Combine(dataDir, "settings.txt"), "settings", System.Text.Encoding.UTF8);
            File.WriteAllText(Path.Combine(dataDir, "category_rules.txt"), "rules", System.Text.Encoding.UTF8);

            string clipParent = Path.Combine(Path.GetTempPath(), "VoiceClipDeskReset_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(clipParent, "VoiceClips", "sample_Clip"));
            File.WriteAllText(Path.Combine(clipParent, "VoiceClips", "sample_Clip", "clip.wav"), "clip", System.Text.Encoding.UTF8);

            bool oldCustom = WavFile.UseCustomExportRootDirectory;
            string oldRoot = WavFile.CustomExportRootDirectory;
            try
            {
                WavFile.UseCustomExportRootDirectory = true;
                WavFile.CustomExportRootDirectory = clipParent;

                InvokePrivate(main, "ApplyResetTargets", false, false, true, false, true, false);
                if (File.Exists(Path.Combine(dataDir, "recent_libraries.tsv")))
                    throw new Exception("partial reset should delete recent libraries when selected");
                if (!File.Exists(Path.Combine(dataDir, "settings.txt")))
                    throw new Exception("partial reset should keep settings when settings are not selected");
                if (File.Exists(Path.Combine(dataDir, "category_rules.txt")))
                    throw new Exception("partial reset should delete category rules when selected");
                if (!Directory.Exists(Path.Combine(clipParent, "VoiceClips")))
                    throw new Exception("partial user-data reset should not delete exported clips");

                InvokePrivate(main, "ApplyResetTargets", true, true, false, false, false, false);
                if (Directory.Exists(Path.Combine(clipParent, "VoiceClips")))
                    throw new Exception("exported clip reset should delete the active VoiceClips folder");
                if (File.Exists(Path.Combine(dataDir, "settings.txt")))
                    throw new Exception("full user-data reset should delete settings");
            }
            finally
            {
                WavFile.UseCustomExportRootDirectory = oldCustom;
                WavFile.CustomExportRootDirectory = oldRoot;
                if (Directory.Exists(clipParent))
                    Directory.Delete(clipParent, true);
            }
        }

        private static void AssertErrorReportServiceWritesReports()
        {
            string reportDir = Path.Combine(Path.GetTempPath(), "VoiceClipDeskReports_" + Guid.NewGuid().ToString("N"));
            string previous = Environment.GetEnvironmentVariable("VOICECLIPDESK_ERROR_REPORT_DIR");
            try
            {
                Environment.SetEnvironmentVariable("VOICECLIPDESK_ERROR_REPORT_DIR", reportDir);
                string reportPath = ErrorReportService.WriteReport(
                    "UI 응답 없음 감지",
                    new InvalidOperationException("freeze sample"),
                    "UI thread heartbeat did not return in time.");

                string latestPath = Path.Combine(reportDir, "에러 리포트.txt");
                if (!Directory.Exists(reportDir) || !File.Exists(reportPath) || !File.Exists(latestPath))
                    throw new Exception("error report service should create an ErrorReports folder and latest report text file");

                string text = File.ReadAllText(latestPath, System.Text.Encoding.UTF8);
                if (!text.Contains("UI 응답 없음 감지") ||
                    !text.Contains("freeze sample") ||
                    !text.Contains("VoiceClipDesk") ||
                    !text.Contains("UI thread heartbeat"))
                    throw new Exception("error report text should include the freeze/error title, exception, app name, and diagnostic details");

                MethodInfo beginOperation = typeof(ErrorReportService).GetMethod("BeginUiOperation", BindingFlags.Static | BindingFlags.Public);
                if (beginOperation == null)
                    throw new Exception("error report service should expose BeginUiOperation so freeze reports can name the active UI operation");

                using ((IDisposable)beginOperation.Invoke(null, new object[] { "대용량 WAV 로드", "sample.wav" }))
                {
                    ErrorReportService.WriteReport("UI 응답 없음 감지", null, "operation sample");
                }

                text = File.ReadAllText(latestPath, System.Text.Encoding.UTF8);
                if (!text.Contains("현재 UI 작업") ||
                    !text.Contains("대용량 WAV 로드") ||
                    !text.Contains("sample.wav"))
                    throw new Exception("freeze report should include the active UI operation name and detail");

                MethodInfo beginExpectedBlock = typeof(ErrorReportService).GetMethod("BeginExpectedUiBlock", BindingFlags.Static | BindingFlags.Public);
                MethodInfo shouldSuppress = typeof(ErrorReportService).GetMethod("ShouldSuppressFreezeReport", BindingFlags.Static | BindingFlags.NonPublic);
                if (beginExpectedBlock == null || shouldSuppress == null)
                    throw new Exception("error report service should support expected UI blocks so native dialogs and drag-drop do not create false freeze reports");

                using ((IDisposable)beginExpectedBlock.Invoke(null, new object[] { "파일 선택창", "OpenFileDialog" }))
                {
                    if ((bool)shouldSuppress.Invoke(null, null) != true)
                        throw new Exception("expected UI block scope should suppress freeze reports while it is active");
                }

                if ((bool)shouldSuppress.Invoke(null, null))
                    throw new Exception("expected UI block suppression should end after the scope is disposed");
            }
            finally
            {
                Environment.SetEnvironmentVariable("VOICECLIPDESK_ERROR_REPORT_DIR", previous);
                if (Directory.Exists(reportDir))
                    Directory.Delete(reportDir, true);
            }
        }

        private static void AssertCustomPatternTextBoxIsReadable(MainWindow main)
        {
            FrameworkElement content = (FrameworkElement)InvokePrivate(main, "BuildExportFileNamePatternContent", new Window());
            TextBox box = FindVisualChild<TextBox>(content);
            if (box == null)
                throw new Exception("custom filename pattern dialog should expose a text input");
            if (box.FontSize < 14 || box.MinHeight < 40 || box.Padding.Top > 3 || box.Padding.Bottom > 3)
                throw new Exception("custom filename pattern input should use normal readable text sizing without vertical clipping");
            if (!ContainsText(content, ".wav"))
                throw new Exception("custom filename pattern dialog should show the fixed .wav extension outside the input");
        }

        private static void AssertSettingsApplyImmediately(MainWindow main)
        {
            InvokePrivate(main, "ApplyInterfaceScaleSetting", 1.25);
            FrameworkElement root = main.Content as FrameworkElement;
            ScaleTransform scale = root == null ? null : root.LayoutTransform as ScaleTransform;
            if (scale == null || Math.Abs(scale.ScaleX - 1.25) > 0.001 || Math.Abs(scale.ScaleY - 1.25) > 0.001)
                throw new Exception("interface scale setting should apply immediately to the main layout");

            InvokePrivate(main, "ApplyDefaultSortSetting", "length", true);
            string sortMode = (string)GetPrivateField(main, "_sortMode").GetValue(main);
            bool sortDescending = (bool)GetPrivateField(main, "_sortDescending").GetValue(main);
            if (sortMode != "length" || !sortDescending)
                throw new Exception("default sort setting should immediately update the current sort state");

            InvokePrivate(main, "ApplyWaveformZoomSensitivitySetting", 1.35);
            if (Math.Abs(WaveformView.ZoomSensitivity - 1.35) > 0.001)
                throw new Exception("waveform zoom sensitivity setting should apply immediately");

            InvokePrivate(main, "ApplyExportFileNameModeSetting", "custom");
            InvokePrivate(main, "ApplyExportFileNamePatternSetting", "[file_name]_[duration]_clip");
            if (!WavFile.UseCustomExportFileName || WavFile.CustomExportFileNamePattern != "[file_name]_[duration]_clip")
                throw new Exception("custom drag export filename settings should apply immediately");
            string customName = WavFile.MakeExportFileName("sample.wav", 1.25, 2.5);
            if (customName != "sample_1_250s_clip.wav")
                throw new Exception("custom drag export filename expected `sample_1_250s_clip.wav` but got `" + customName + "`");

            string customParent = Path.Combine(Path.GetTempPath(), "VoiceClipDeskApplyPath_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(customParent);
            InvokePrivate(main, "ApplyExportFilePathModeSetting", "custom");
            InvokePrivate(main, "ApplyExportFilePathRootSetting", customParent);
            if (!WavFile.UseCustomExportRootDirectory ||
                !String.Equals(WavFile.GetVoiceClipsRootDirectory(), Path.Combine(customParent, "VoiceClips"), StringComparison.OrdinalIgnoreCase))
                throw new Exception("custom drag export file path settings should apply immediately");

            InvokePrivate(main, "ApplyInterfaceScaleSetting", 1.0);
            InvokePrivate(main, "ApplyWaveformZoomSensitivitySetting", 1.0);
            InvokePrivate(main, "ApplyExportFileNameModeSetting", "default");
            InvokePrivate(main, "ApplyExportFilePathModeSetting", "default");
            if (Directory.Exists(customParent))
                Directory.Delete(customParent, true);
        }

        private static void AssertThemePalettesUseDistinctAccents()
        {
            string[] names = new[] { "dark", "white", "midnight", "beige", "pink", "ocean", "forest", "lavender" };
            string[] accents = names.Select(delegate (string name)
            {
                Theme.Create(name);
                return Theme.Accent.ToString();
            }).ToArray();

            if (accents.Distinct().Count() != names.Length)
                throw new Exception("each theme should use a distinct point/accent color");

            Theme.Create("pink");
            if (Theme.Background.R < 235 || Theme.Background.G < 220 || Theme.Text.R > 90)
                throw new Exception("pink theme should be a light pink theme, not the old dark pink palette");

            Theme.Create("dark");
            Color darkAccent = Theme.Accent;
            Theme.Create("graphite");
            double distance = Math.Abs(darkAccent.R - Theme.Accent.R) + Math.Abs(darkAccent.G - Theme.Accent.G) + Math.Abs(darkAccent.B - Theme.Accent.B);
            if (distance < 90)
                throw new Exception("legacy graphite theme should map to a visually different replacement palette");
        }

        private static void AssertCustomExportFileNamePattern()
        {
            WavFile.UseCustomExportFileName = false;
            string defaultName = WavFile.MakeExportFileName("sample.wav", 1.25, 2.5);
            if (!defaultName.StartsWith("sample__cut_", StringComparison.Ordinal) || !defaultName.EndsWith(".wav", StringComparison.Ordinal))
                throw new Exception("default drag export filename should keep the original cut naming rule");

            WavFile.UseCustomExportFileName = true;
            WavFile.CustomExportFileNamePattern = "[file_name]_[duration]_clip";
            string customName = WavFile.MakeExportFileName("sample.wav", 1.25, 2.5);
            if (customName != "sample_1_250s_clip.wav")
                throw new Exception("custom export filename should replace file_name and duration tokens");

            WavFile.CustomExportFileNamePattern = "[file_name].wav";
            string extensionSafe = WavFile.MakeExportFileName("sample.wav", 0, 1);
            if (extensionSafe != "sample.wav")
                throw new Exception("custom export filename should keep .wav fixed and avoid duplicate extensions");

            WavFile.UseCustomExportFileName = false;
            WavFile.CustomExportFileNamePattern = "[file_name]_[duration]_clip";
        }

        private static void AssertCustomExportFilePathRoot()
        {
            string customParent = Path.Combine(Path.GetTempPath(), "VoiceClipDeskCustomClips_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(customParent);
                WavFile.UseCustomExportRootDirectory = true;
                WavFile.CustomExportRootDirectory = customParent;

                string root = WavFile.GetVoiceClipsRootDirectory();
                string expectedRoot = Path.Combine(customParent, "VoiceClips");
                if (!String.Equals(root, expectedRoot, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("custom drag export path should use the selected folder as the parent of VoiceClips");

                string libraryFolder = Path.Combine(Path.GetTempPath(), "VoiceClipDeskPathLibrary_" + Guid.NewGuid().ToString("N"));
                string clipDir = WavFile.GetClipExportDirectory(libraryFolder);
                string expectedClipDir = Path.Combine(expectedRoot, Path.GetFileName(libraryFolder) + "_Clip");
                if (!String.Equals(clipDir, expectedClipDir, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("custom drag export path should still create per-library _Clip folders");
            }
            finally
            {
                WavFile.UseCustomExportRootDirectory = false;
                WavFile.CustomExportRootDirectory = "";
                if (Directory.Exists(customParent))
                    Directory.Delete(customParent, true);
            }
        }

        private static void AssertMissingCustomExportPathResetsToDefault(MainWindow main)
        {
            string missingRoot = Path.Combine(Path.GetTempPath(), "VoiceClipDeskMissingExport_" + Guid.NewGuid().ToString("N"));
            if (Directory.Exists(missingRoot))
                Directory.Delete(missingRoot, true);

            InvokePrivate(main, "ApplyExportFilePathRootSetting", missingRoot);
            InvokePrivate(main, "ApplyExportFilePathModeSetting", "custom");
            bool reset = (bool)InvokePrivate(main, "EnsureExportPathAvailable", false);
            AppSettings settings = (AppSettings)GetPrivateField(main, "_settings").GetValue(main);
            if (!reset || settings.ExportFilePathMode != "default" || WavFile.UseCustomExportRootDirectory)
                throw new Exception("missing custom export path should warn/reset to the default export path");
        }

        private static void AssertNewTabChoiceAndClipManagerMode(string root)
        {
            MainWindow window = new MainWindow(root, FindTextFile(root));
            FrameworkElement choice = (FrameworkElement)InvokePrivate(window, "BuildNewTabChoiceContent", new Window());
            if (!ContainsText(choice, "라이브러리 준비") || !ContainsText(choice, "내보낸 클립 관리"))
                throw new Exception("new tab flow should ask whether to create a library tab or exported clip manager tab");
            InvokePrivate(window, "ShowNewTabChoiceDialog");
            FrameworkElement tabOverlay = (FrameworkElement)GetPrivateField(window, "_appModalOverlay").GetValue(window);
            Grid body = (Grid)GetPrivateField(window, "_bodyGrid").GetValue(window);
            if (tabOverlay == null || !ContainsText(tabOverlay, "새 탭"))
                throw new Exception("new tab chooser should open inside the main window as an integrated overlay");
            if (!(body.Effect is BlurEffect))
                throw new Exception("main screen should darken and blur behind the new-tab chooser");
            InvokePrivate(window, "CloseAppModalContent");

            string clipRoot = WavFile.GetVoiceClipsRootDirectory();
            string source = Directory.Exists(root) ? Directory.GetFiles(root, "*.wav").FirstOrDefault() : null;
            if (String.IsNullOrEmpty(source))
                throw new Exception("clip manager test needs at least one wav file in the test root");

            string libraryFolder = Path.Combine(Path.GetTempPath(), "VoiceClipDeskClipSource_" + Guid.NewGuid().ToString("N"));
            string clipDir = null;
            try
            {
                Directory.CreateDirectory(libraryFolder);
                File.Copy(source, Path.Combine(libraryFolder, Path.GetFileName(source)));
                string exported = WavFile.CreateTempTrim(source, Path.GetFileName(source), libraryFolder, 0, 0.05);
                WavFile.CreateTempTrim(source, Path.GetFileName(source), libraryFolder, 0.01, 0.06);
                clipDir = Path.GetDirectoryName(exported);

                InvokePrivate(window, "CreateClipManagerTab");
                object session = GetPrivateField(window, "_currentSession").GetValue(window);
                bool isClipManager = (bool)session.GetType().GetProperty("IsClipManager").GetValue(session, null);
                if (!isClipManager)
                    throw new Exception("clip manager tab should mark its session mode separately from library tabs");

                InvokePrivate(window, "LoadEntries");
                ObservableCollection<VoiceEntry> entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                if (entries.Count == 0)
                    throw new Exception("clip manager should load exported clips from VoiceClipDesk\\VoiceClips");

                Button selectionButton = (Button)GetPrivateField(window, "_editorSelectionPlayButton").GetValue(window);
                Button saveButton = (Button)GetPrivateField(window, "_editorSaveButton").GetValue(window);
                if (selectionButton.Visibility != Visibility.Collapsed || saveButton.Visibility != Visibility.Collapsed)
                    throw new Exception("clip manager editor should hide selection playback and save buttons");
                FrameworkElement content = (FrameworkElement)window.Content;
                if (!ContainsText(content, "재생") || !ContainsText(content, "드래그 내보내기"))
                    throw new Exception("clip manager editor should keep playback and drag export actions");
                DataGrid grid = (DataGrid)GetPrivateField(window, "_grid").GetValue(window);
                grid.SelectedItem = entries.First();
                InvokePrivate(window, "LoadEditorForSelection");
                WaveformView clipWaveform = (WaveformView)GetPrivateField(window, "_mainWaveform").GetValue(window);
                PropertyInfo selectionEnabled = clipWaveform.GetType().GetProperty("SelectionEnabled");
                if (selectionEnabled == null || (bool)selectionEnabled.GetValue(clipWaveform, null))
                    throw new Exception("clip manager waveform should disable selection handles and selection dragging");
                TextBlock editorRange = (TextBlock)GetPrivateField(window, "_editorRange").GetValue(window);
                if (editorRange.Text.Contains(" - "))
                    throw new Exception("clip manager waveform range text should not look like an editable selection range");

                ContextMenu settingsMenu = (ContextMenu)InvokePrivate(window, "BuildSettingsMenu");
                if (!settingsMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("내보낸 클립 폴더 열기") && i.IsEnabled))
                    throw new Exception("clip manager settings menu should open the exported clips folder in File Explorer");
                AssertAppStyledContextMenu(settingsMenu, "clip manager settings menu");

                ContextMenu rowMenu = grid.ContextMenu;
                if (rowMenu == null ||
                    !rowMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("파일 이름 변경")) ||
                    !rowMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("삭제하기")) ||
                    rowMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("대사 변경")))
                    throw new Exception("clip manager file context menu should expose rename/delete on the live grid instead of dialogue editing");
                AssertAppStyledContextMenu(rowMenu, "clip manager row menu");

                DataGridTemplateColumn selectorColumn = grid.Columns[0] as DataGridTemplateColumn;
                if (selectorColumn == null)
                    throw new Exception("clip manager should replace the triangle glyph column with a checkbox selector column");

                FrameworkElement windowContent = (FrameworkElement)window.Content;
                Size layoutSize = new Size(1440, 900);
                windowContent.Measure(layoutSize);
                windowContent.Arrange(new Rect(layoutSize));
                windowContent.UpdateLayout();
                CheckBox rowCheckBox = FindVisualChild<CheckBox>(grid);
                if (rowCheckBox == null)
                    throw new Exception("clip manager selector column should use checkbox controls for batch actions");
                if (rowCheckBox.Style == null || rowCheckBox.Width < 19 || rowCheckBox.Height < 19)
                    throw new Exception("clip manager checkbox should be custom-sized and styled to match the app UI");

                Border selectionBar = (Border)GetPrivateField(window, "_clipSelectionBar").GetValue(window);
                TextBlock selectionCount = (TextBlock)GetPrivateField(window, "_clipSelectionCountText").GetValue(window);
                if (selectionBar.Visibility != Visibility.Collapsed)
                    throw new Exception("clip manager batch action bar should stay hidden until at least one clip is checked");
                if (FindButtonByContent(selectionBar, "모두 선택") == null)
                    throw new Exception("clip manager batch action bar should include a select-all action");

                VoiceEntry clickedEntry = rowCheckBox.DataContext as VoiceEntry;
                if (clickedEntry == null)
                    throw new Exception("clip manager checkbox should be bound to the visible exported clip entry");
                bool sawMarkedChange = false;
                ((INotifyPropertyChanged)clickedEntry).PropertyChanged += delegate (object sender, PropertyChangedEventArgs e)
                {
                    if (e.PropertyName == "IsMarked")
                        sawMarkedChange = true;
                };
                MouseButtonEventArgs clickArgs = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left);
                clickArgs.RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent;
                rowCheckBox.RaiseEvent(clickArgs);
                if (!clickedEntry.IsMarked || rowCheckBox.IsChecked != true || !sawMarkedChange)
                    throw new Exception("clip manager checkbox should toggle immediately on the first click without selecting the row first");
                if (selectionBar.Visibility != Visibility.Visible || !selectionCount.Text.Contains("1"))
                    throw new Exception("first checkbox click should immediately reveal the batch action bar with the selected count");

                InvokePrivate(window, "SelectAllVisibleClipFiles");
                if (!entries.All(e => e.IsMarked))
                    throw new Exception("clip manager select-all should mark every visible exported clip");
                if (!selectionCount.Text.Contains(entries.Count.ToString(CultureInfo.InvariantCulture)))
                    throw new Exception("clip manager select-all should update the selected count");
                InvokePrivate(window, "ClearMarkedClipFiles");
                if (entries.Any(e => e.IsMarked) || selectionBar.Visibility != Visibility.Collapsed)
                    throw new Exception("clip manager clear selection should unmark all clips and hide the batch action bar");

                VoiceEntry renameEntry = entries.First(e => String.Equals(Path.GetDirectoryName(e.FilePath), clipDir, StringComparison.OrdinalIgnoreCase));
                VoiceEntry deleteEntry = entries.Last(e => String.Equals(Path.GetDirectoryName(e.FilePath), clipDir, StringComparison.OrdinalIgnoreCase) && e != renameEntry);
                PropertyInfo markProperty = deleteEntry.GetType().GetProperty("IsMarked");
                if (markProperty == null)
                    throw new Exception("exported clip entries should expose a checkbox-backed IsMarked selection state");
                markProperty.SetValue(deleteEntry, true, null);
                InvokePrivate(window, "UpdateClipSelectionBar");
                if (selectionBar.Visibility != Visibility.Visible || !selectionCount.Text.Contains("1"))
                    throw new Exception("checking a clip should reveal a batch action bar with the selected count");
                InvokePrivate(window, "DeleteMarkedClipFiles", false);
                if (File.Exists(deleteEntry.FilePath) || entries.Contains(deleteEntry))
                    throw new Exception("batch delete should remove checked exported clips from disk and the visible collection");
                if (selectionBar.Visibility != Visibility.Collapsed)
                    throw new Exception("batch action bar should hide again after deleting all checked clips");

                Panel filters = (Panel)GetPrivateField(window, "_filterPanel").GetValue(window);
                Button groupButton = FindButtonByContentPrefix(filters, Path.GetFileName(libraryFolder));
                if (groupButton == null || groupButton.ContextMenu == null ||
                    !groupButton.ContextMenu.Items.OfType<MenuItem>().Any(i => Convert.ToString(i.Header).Contains("클립 전체 제거")))
                    throw new Exception("clip manager side folders should expose a remove-all context menu");

                InvokePrivate(window, "RenameClipFile", renameEntry, "renamed_clip");
                if (!File.Exists(Path.Combine(clipDir, "renamed_clip.wav")))
                    throw new Exception("clip manager rename should rename the underlying wav file while keeping the extension fixed");
            }
            finally
            {
                if (!String.IsNullOrEmpty(clipDir) && Directory.Exists(clipDir))
                    Directory.Delete(clipDir, true);
                if (Directory.Exists(libraryFolder))
                    Directory.Delete(libraryFolder, true);
            }
        }

        private static void AssertClipDeleteStopsPlaybackState(string root)
        {
            MainWindow window = new MainWindow(root, FindTextFile(root));
            string source = Directory.Exists(root) ? Directory.GetFiles(root, "*.wav").FirstOrDefault() : null;
            if (String.IsNullOrEmpty(source))
                throw new Exception("clip delete test needs at least one wav file in the test root");

            string libraryFolder = Path.Combine(Path.GetTempPath(), "VoiceClipDeskDeleteSource_" + Guid.NewGuid().ToString("N"));
            string clipDir = null;
            try
            {
                Directory.CreateDirectory(libraryFolder);
                string exported = WavFile.CreateTempTrim(source, Path.GetFileName(source), libraryFolder, 0, 0.05);
                clipDir = Path.GetDirectoryName(exported);

                InvokePrivate(window, "CreateClipManagerTab");
                InvokePrivate(window, "LoadEntries");
                ObservableCollection<VoiceEntry> entries = (ObservableCollection<VoiceEntry>)GetPrivateField(window, "_entries").GetValue(window);
                VoiceEntry entry = entries.First();
                DataGrid grid = (DataGrid)GetPrivateField(window, "_grid").GetValue(window);
                grid.SelectedItem = entry;
                SetPrivateField(window, "_currentEntry", entry);
                SetPrivateField(window, "_isPlaying", true);
                SetPrivateField(window, "_playingSelectionOnly", true);
                SetPrivateField(window, "_loadedPlayerPath", entry.FilePath);

                InvokePrivate(window, "DeleteSelectedClipFile", false);
                if ((bool)GetPrivateField(window, "_isPlaying").GetValue(window))
                    throw new Exception("deleting an exported clip should stop playback state before deleting the file");
                if (GetPrivateField(window, "_loadedPlayerPath").GetValue(window) != null)
                    throw new Exception("deleting an exported clip should clear the loaded player path");
            }
            finally
            {
                if (!String.IsNullOrEmpty(clipDir) && Directory.Exists(clipDir))
                    Directory.Delete(clipDir, true);
                if (Directory.Exists(libraryFolder))
                    Directory.Delete(libraryFolder, true);
            }
        }

        private static void AssertSidebarCategoryListCanScroll(MainWindow main)
        {
            ScrollViewer scroll = (ScrollViewer)GetPrivateField(main, "_filterScroll").GetValue(main);
            if (scroll == null)
                throw new Exception("category/filter sidebar should be wrapped in a ScrollViewer");
            if (scroll.VerticalScrollBarVisibility != ScrollBarVisibility.Auto)
                throw new Exception("category/filter sidebar should allow vertical scrolling when many categories exist");

            StackPanel footer = (StackPanel)GetPrivateField(main, "_sideFooterPanel").GetValue(main);
            if (footer == null || !ContainsText(footer, "상태"))
                throw new Exception("status summary should live in the bottom sidebar footer");
            StackPanel filters = (StackPanel)GetPrivateField(main, "_filterPanel").GetValue(main);
            if (ContainsText(filters, "상태") || ContainsText(filters, "새로고침"))
                throw new Exception("filter list should not spend vertical space on status or refresh controls");
        }

        private static void AssertVoiceGroupAndSettingsSurface(MainWindow main)
        {
            VoiceEntry voice = new VoiceEntry();
            voice.FileName = "Voice_Blanchet_Test.wav";
            InvokePrivate(main, "ApplyGroup", voice);
            if (voice.Group != "voice")
                throw new Exception("Voice_Blanchet files should be grouped as `voice`");

            Button settings = (Button)GetPrivateField(main, "_settingsButton").GetValue(main);
            if (settings == null)
                throw new Exception("main header should expose a settings button for TXT and category options");

            Button refresh = (Button)GetPrivateField(main, "_refreshButton").GetValue(main);
            if (refresh == null)
                throw new Exception("main header should expose a compact refresh button beside settings");
            string refreshText = Convert.ToString(refresh.Content);
            if (refreshText.Contains("새로고침") || refresh.MinWidth > 54)
                throw new Exception("refresh should be a compact icon button, not a full sidebar text button");
            if (refresh.FontSize < 19)
                throw new Exception("refresh icon should be visually large enough inside the compact header button");
            if (refresh.ToolTip == null || !Convert.ToString(refresh.ToolTip).Contains("새로고침"))
                throw new Exception("compact refresh button should explain itself through a tooltip");

            Grid header = (Grid)GetPrivateField(main, "_headerGrid").GetValue(main);
            Grid body = (Grid)GetPrivateField(main, "_bodyGrid").GetValue(main);
            if (Math.Abs(header.Margin.Left - body.Margin.Left) > 0.001 ||
                Math.Abs(header.Margin.Right - body.Margin.Right) > 0.001)
                throw new Exception("header controls should align with the main workspace left/right margins");
        }

        private static void AssertRelativeFolderAutocompleteUsesLibrarySubfolders(string root)
        {
            string tempLibrary = CreateAudioOnlyLibrary(root);
            try
            {
                string source = Directory.GetFiles(tempLibrary, "*.wav").First();
                string nested = Path.Combine(tempLibrary, "Agreement", "AgreeDeep");
                Directory.CreateDirectory(nested);
                File.Copy(source, Path.Combine(nested, "NestedVoice.wav"));

                MainWindow window = new MainWindow(tempLibrary, "");
                InvokePrivate(window, "LoadEntries");
                InvokePrivate(window, "UpdateSubfolderNavigationBar");

                FrameworkElement navigationBar = (FrameworkElement)GetPrivateField(window, "_subfolderNavigationBar").GetValue(window);
                if (navigationBar == null || navigationBar.Visibility != Visibility.Visible)
                    throw new Exception("subfolder navigation should appear when the library has child folders");

                TextBox pathBox = (TextBox)GetPrivateField(window, "_relativeFolderBox").GetValue(window);
                if (pathBox == null)
                    throw new Exception("subfolder navigation should expose a relative folder input");

                InvokePrivate(window, "ClearRelativeFolderPlaceholder");
                pathBox.Text = "agree";
                InvokePrivate(window, "UpdateRelativeFolderSuggestions");

                Popup popup = (Popup)GetPrivateField(window, "_relativeFolderSuggestionPopup").GetValue(window);
                ListBox suggestions = (ListBox)GetPrivateField(window, "_relativeFolderSuggestionList").GetValue(window);
                if (popup == null || !popup.IsOpen)
                    throw new Exception("typing a partial folder path should open the relative folder suggestion popup");
                if (suggestions == null || suggestions.Items.Count == 0)
                    throw new Exception("relative folder suggestions should include matching library subfolders");
                if (!suggestions.Items.Cast<object>().Select(Convert.ToString).Any(value => value == "Agreement" || value == Path.Combine("Agreement", "AgreeDeep")))
                    throw new Exception("relative folder suggestions should be scoped to matching paths under the library root");

                pathBox.Text = "..";
                InvokePrivate(window, "UpdateRelativeFolderSuggestions");
                if (popup.IsOpen || suggestions.Items.Count != 0)
                    throw new Exception("relative folder suggestions should not offer parent-path traversal");
            }
            finally
            {
                if (Directory.Exists(tempLibrary))
                    Directory.Delete(tempLibrary, true);
            }
        }

        private static string CreateAudioOnlyLibrary(string root)
        {
            string wav = Directory.Exists(root) ? Directory.GetFiles(root, "*.wav").FirstOrDefault() : null;
            if (String.IsNullOrEmpty(wav))
                throw new Exception("audio-only test needs at least one wav file in the test root");

            string temp = Path.Combine(Path.GetTempPath(), "VoiceClipDeskUiSmoke_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            File.Copy(wav, Path.Combine(temp, "Voice_Blanchet_Test.wav"));
            return temp;
        }

        private static void AssertEqual(string expected, string actual, string label)
        {
            if (!String.Equals(expected, actual, StringComparison.Ordinal))
                throw new Exception(label + " expected `" + expected + "` but got `" + actual + "`");
        }

        private static void AssertWindowIcon(Window window, string label)
        {
            if (window == null || window.Icon == null)
                throw new Exception(label + " should use the VoiceClipDesk app icon");
        }

        private static void AssertContains(DependencyObject root, string expected, string label)
        {
            if (root == null || !ContainsText(root, expected))
                throw new Exception(label + " did not contain `" + expected + "`");
        }

        private static void AssertNotContains(DependencyObject root, string unexpected, string label)
        {
            if (root != null && ContainsText(root, unexpected))
                throw new Exception(label + " still contained `" + unexpected + "`");
        }

        private static void AssertSearchBoxKeepsReadableWidthAfterTyping(MainWindow main)
        {
            FrameworkElement content = (FrameworkElement)main.Content;
            Size size = new Size(1440, 900);
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();

            TextBox search = (TextBox)GetPrivateField(main, "_searchBox").GetValue(main);
            search.Text = "voice search";
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();

            if (search.ActualWidth < 360)
                throw new Exception("search box should remain readable after typing, but width was " + search.ActualWidth.ToString("0.0"));
            if (search.Padding.Right < 88)
                throw new Exception("search box needs right padding so typed text does not sit under the shortcut badge");
            if (search.Padding.Top > 4 || search.Padding.Bottom > 4)
                throw new Exception("search box vertical padding should leave enough height for Korean glyphs");
            if (search.Padding.Left > 10)
                throw new Exception("search box left padding should be visually balanced with vertical padding");

            search.Text = "";
        }

        private static void AssertPlayGlyphHasBreathingRoom(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            DataGridTemplateColumn playCol = (DataGridTemplateColumn)grid.Columns[0];
            if (playCol.Width.Value < 54)
                throw new Exception("play glyph column should be wide enough to keep the triangle away from the left edge");

            ContentPresenter presenter = new ContentPresenter();
            presenter.Content = new VoiceEntry { FileName = "sample.wav", Text = "sample" };
            presenter.ContentTemplate = playCol.CellTemplate;
            presenter.Measure(new Size(80, 40));
            presenter.Arrange(new Rect(0, 0, 80, 40));
            presenter.UpdateLayout();
            TextBlock glyph = FindVisualChild<TextBlock>(presenter);
            if (glyph == null || glyph.Margin.Left < 14)
                throw new Exception("play glyph should have at least 14px left margin");
        }

        private static void AssertSortModesOrderEntries(string root)
        {
            MainWindow window = new MainWindow(root, FindTextFile(root));
            InvokePrivate(window, "LoadEntries");
            ICollectionView view = (ICollectionView)GetPrivateField(window, "_view").GetValue(window);
            if (view == null || view.Cast<object>().Count() == 0)
                throw new Exception("sort test needs loaded entries");

            Button sortButton = (Button)GetPrivateField(window, "_sortButton").GetValue(window);
            Button sortDirectionButton = (Button)GetPrivateField(window, "_sortDirectionButton").GetValue(window);
            if (sortButton == null)
                throw new Exception("sort mode button should be stored for menu interactions");
            if (sortDirectionButton == null)
                throw new Exception("sort direction button should be stored separately from sort mode");
            if (Double.IsNaN(sortButton.Width) || Double.IsNaN(sortDirectionButton.Width) ||
                Math.Abs(sortButton.Width - sortDirectionButton.Width) > 0.001)
                throw new Exception("sort mode and direction buttons should use the same fixed width");
            if (Math.Abs(sortButton.FontSize - sortDirectionButton.FontSize) > 0.001)
                throw new Exception("sort mode and direction buttons should use the same font size");
            if (!sortButton.Padding.Equals(sortDirectionButton.Padding))
                throw new Exception("sort mode and direction buttons should use matching padding");

            ContextMenu menu = (ContextMenu)InvokePrivate(window, "BuildSortMenu");
            if (menu.Items.Count != 3)
                throw new Exception("sort mode menu should expose only file/dialogue/length choices");
            ContextMenu directionMenu = (ContextMenu)InvokePrivate(window, "BuildSortDirectionMenu");
            if (directionMenu.Items.Count != 2)
                throw new Exception("sort direction menu should expose ascending and descending choices separately");

            InvokePrivate(window, "ApplySort", "file", false);
            AssertViewSortedByString(view, e => e.FileName, "file name sort");
            InvokePrivate(window, "ApplySort", "file", true);
            AssertViewSortedByStringDescending(view, e => e.FileName, "file name descending sort");
            InvokePrivate(window, "ApplySort", "text", false);
            AssertViewSortedByString(view, e => e.DisplayText, "dialogue sort");
            InvokePrivate(window, "ApplySort", "text", true);
            AssertViewSortedByStringDescending(view, e => e.DisplayText, "dialogue descending sort");
            InvokePrivate(window, "ApplySort", "length", false);
            AssertViewSortedByDuration(view);
            InvokePrivate(window, "ApplySort", "length", true);
            AssertViewSortedByDurationDescending(view);
        }

        private static void AssertListContextMenuAndActions(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            if (grid.Columns.Count != 4)
                throw new Exception("clip list should not keep the trailing action dots column");

            ContextMenu menu = (ContextMenu)InvokePrivate(main, "BuildContextMenu");
            if (menu.Items.Count != 1)
                throw new Exception("clip context menu should only expose the dialogue edit action");
            AssertAppStyledContextMenu(menu, "library row menu");
            MenuItem editItem = menu.Items[0] as MenuItem;
            string header = editItem == null ? "" : Convert.ToString(editItem.Header);
            if (!header.Contains("대사") && !header.Contains("???"))
                throw new Exception("clip context menu should expose dialogue editing");
            if (header.Contains("원본") || header.Contains("하단"))
                throw new Exception("clip context menu should remove obsolete play/editor actions");

            VoiceEntry entry = new VoiceEntry();
            entry.FileName = "test.wav";
            entry.Text = "before";
            InvokePrivate(main, "ApplyDialogueChange", entry, "after", false);
            if (entry.Text != "after" || entry.DisplayText != "after")
                throw new Exception("dialogue edit action should update the selected entry text");
        }

        private static void AssertAppStyledContextMenu(ContextMenu menu, string label)
        {
            if (menu == null)
                throw new Exception(label + " should exist");
            if (menu.Background == null || menu.BorderBrush == null || menu.Foreground == null)
                throw new Exception(label + " should use app-colored menu chrome instead of the default system menu");
            if (menu.Resources[typeof(MenuItem)] == null)
                throw new Exception(label + " should style menu items with the app menu template");
            foreach (MenuItem item in menu.Items.OfType<MenuItem>())
            {
                if (item.Padding.Left < 12 || item.FontSize < 12)
                    throw new Exception(label + " menu items should use app-sized padding and text");
            }
        }

        private static void AssertSidebarToggleAndSplitters(MainWindow main)
        {
            ColumnDefinition sideColumn = (ColumnDefinition)GetPrivateField(main, "_sideColumn").GetValue(main);
            ColumnDefinition sideSplitterColumn = (ColumnDefinition)GetPrivateField(main, "_sideSplitterColumn").GetValue(main);
            GridSplitter sideSplitter = (GridSplitter)GetPrivateField(main, "_sideSplitter").GetValue(main);
            GridSplitter editorSplitter = (GridSplitter)GetPrivateField(main, "_editorSplitter").GetValue(main);
            RowDefinition listRow = (RowDefinition)GetPrivateField(main, "_workspaceListRow").GetValue(main);
            RowDefinition editorRow = (RowDefinition)GetPrivateField(main, "_workspaceEditorRow").GetValue(main);
            Grid workspace = (Grid)GetPrivateField(main, "_workspaceGrid").GetValue(main);
            Button toggle = (Button)GetPrivateField(main, "_sidebarToggleButton").GetValue(main);
            Border sidePanel = (Border)GetPrivateField(main, "_sidePanel").GetValue(main);
            Border workspaceShell = (Border)GetPrivateField(main, "_workspaceShell").GetValue(main);

            if (toggle == null)
                throw new Exception("sidebar hamburger toggle should exist");
            if (Grid.GetColumn(toggle) != 0)
                throw new Exception("sidebar hamburger should live in the top-left header area");
            if (sideSplitter == null || sideSplitter.ResizeDirection != GridResizeDirection.Columns)
                throw new Exception("side/list boundary should have a column GridSplitter");
            if (editorSplitter == null || editorSplitter.ResizeDirection != GridResizeDirection.Rows)
                throw new Exception("list/editor boundary should have a row GridSplitter");
            int listRowIndex = workspace.RowDefinitions.IndexOf(listRow);
            if (Grid.GetRow(editorSplitter) != listRowIndex + 1)
                throw new Exception("list/editor splitter should be directly after the list row so it resizes the list and editor, not an intermediate bar");
            if (!sideSplitter.ShowsPreview || !editorSplitter.ShowsPreview)
                throw new Exception("splitters should use preview resizing to avoid lag while dragging");
            if (sideSplitter.Background == null || editorSplitter.Background == null)
                throw new Exception("splitters should be visible handles, not invisible hit areas");
            if (sideSplitter.Template == null || editorSplitter.Template == null)
                throw new Exception("splitters should use the custom slim handle template");
            if (Double.IsInfinity(sideColumn.MaxWidth) || sideColumn.MaxWidth > 460)
                throw new Exception("sidebar resize should have a sane maximum width");
            if (listRow.MinHeight < 220 || editorRow.MinHeight < 260)
                throw new Exception("resizable list and editor rows need usable minimum heights");
            if (Double.IsInfinity(listRow.MaxHeight) || Double.IsInfinity(editorRow.MaxHeight))
                throw new Exception("list/editor resize should have maximum limits so neither section can swallow the other");

            sideColumn.Width = new GridLength(9999);
            listRow.Height = new GridLength(9999);
            editorRow.Height = new GridLength(1);
            InvokePrivate(main, "ApplyResizeLimits");
            if (sideColumn.Width.Value > sideColumn.MaxWidth + 0.1)
                throw new Exception("oversized sidebar drag should clamp back inside the maximum width");
            if (listRow.Height.Value > listRow.MaxHeight + 0.1)
                throw new Exception("oversized list drag should clamp back inside the maximum height");
            if (editorRow.Height.Value < editorRow.MinHeight - 0.1)
                throw new Exception("undersized editor drag should clamp back to the minimum height");
            if (workspaceShell.RenderTransform is ScaleTransform || workspaceShell.RenderTransform is TransformGroup)
                throw new Exception("workspace must not use scale-based animation because it visually stretches content");

            InvokePrivate(main, "SetSidebarCollapsed", true, false);
            if (sideColumn.Width.Value > 0.1)
                throw new Exception("sidebar collapse should shrink the side column to zero");
            if (sideSplitterColumn.Width.Value > 0.1)
                throw new Exception("sidebar collapse should remove the splitter gutter");
            if (workspaceShell.Margin.Left > 0.1)
                throw new Exception("collapsed workspace should not keep a dead left gutter");
            TranslateTransform collapsedTransform = workspaceShell.RenderTransform as TranslateTransform;
            if (collapsedTransform != null && Math.Abs(collapsedTransform.X) > 0.001)
                throw new Exception("workspace must stay anchored after sidebar collapse");

            InvokePrivate(main, "SetSidebarCollapsed", false, false);
            if (sideColumn.Width.Value < 240)
                throw new Exception("sidebar expand should restore a usable library width");
            if (sideSplitterColumn.Width.Value < 9.9)
                throw new Exception("sidebar expand should restore the splitter gutter");
            if (workspaceShell.Margin.Left < 5.9)
                throw new Exception("expanded workspace should restore spacing beside the splitter");
            TranslateTransform expandedTransform = workspaceShell.RenderTransform as TranslateTransform;
            if (expandedTransform != null && Math.Abs(expandedTransform.X) > 0.001)
                throw new Exception("workspace must stay anchored after sidebar expand");

            InvokePrivate(main, "SetSidebarCollapsed", false, false);
            double openWidth = sideColumn.Width.Value;
            InvokePrivate(main, "SetSidebarCollapsed", true, true);
            if (sideColumn.Width.Value > 0.1 || sideSplitterColumn.Width.Value > 0.1)
                throw new Exception("animated sidebar close requests should now collapse immediately without motion");
            if (sidePanel.HasAnimatedProperties)
                throw new Exception("sidebar toggle should not leave any animated properties active");
            InvokePrivate(main, "SetSidebarCollapsed", false, true);
            if (sideColumn.Width.Value < 240)
                throw new Exception("sidebar must reopen immediately without animation");
        }

        private static void AssertTallWindowUsesAvailableWorkspaceHeight(MainWindow main)
        {
            FrameworkElement content = (FrameworkElement)main.Content;
            Size tall = new Size(1440, 1350);
            content.Measure(tall);
            content.Arrange(new Rect(tall));
            content.UpdateLayout();
            InvokePrivate(main, "ApplyResizeLimits");

            Grid workspace = (Grid)GetPrivateField(main, "_workspaceGrid").GetValue(main);
            RowDefinition listRow = (RowDefinition)GetPrivateField(main, "_workspaceListRow").GetValue(main);
            RowDefinition editorRow = (RowDefinition)GetPrivateField(main, "_workspaceEditorRow").GetValue(main);

            double fixedRows = 0;
            foreach (RowDefinition row in workspace.RowDefinitions)
            {
                if (row != listRow && row != editorRow)
                    fixedRows += row.ActualHeight;
            }
            double available = Math.Max(0, workspace.ActualHeight - fixedRows);
            double maxResizableRows = listRow.MaxHeight + editorRow.MaxHeight;
            if (maxResizableRows < available - 1)
                throw new Exception("tall windows should not leave unused blank workspace below the editor");
        }

        private static void AssertViewSortedByString(ICollectionView view, Func<VoiceEntry, string> selector, string label)
        {
            VoiceEntry[] entries = view.Cast<VoiceEntry>().ToArray();
            for (int i = 1; i < entries.Length; i++)
            {
                string prev = selector(entries[i - 1]) ?? "";
                string current = selector(entries[i]) ?? "";
                if (StringComparer.CurrentCultureIgnoreCase.Compare(prev, current) > 0)
                    throw new Exception(label + " is not sorted ascending");
            }
        }

        private static void AssertViewSortedByStringDescending(ICollectionView view, Func<VoiceEntry, string> selector, string label)
        {
            VoiceEntry[] entries = view.Cast<VoiceEntry>().ToArray();
            for (int i = 1; i < entries.Length; i++)
            {
                string prev = selector(entries[i - 1]) ?? "";
                string current = selector(entries[i]) ?? "";
                if (StringComparer.CurrentCultureIgnoreCase.Compare(prev, current) < 0)
                    throw new Exception(label + " is not sorted descending");
            }
        }

        private static void AssertViewSortedByDuration(ICollectionView view)
        {
            VoiceEntry[] entries = view.Cast<VoiceEntry>().ToArray();
            for (int i = 1; i < entries.Length; i++)
            {
                if (entries[i - 1].DurationSeconds > entries[i].DurationSeconds + 0.0001)
                    throw new Exception("duration sort is not sorted ascending");
            }
        }

        private static void AssertViewSortedByDurationDescending(ICollectionView view)
        {
            VoiceEntry[] entries = view.Cast<VoiceEntry>().ToArray();
            for (int i = 1; i < entries.Length; i++)
            {
                if (entries[i - 1].DurationSeconds < entries[i].DurationSeconds - 0.0001)
                    throw new Exception("duration descending sort is not sorted descending");
            }
        }

        private static void AssertSelectionPlaybackKeepsSelectionStart(MainWindow main)
        {
            InvokePrivate(main, "LoadEntries");
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            if (grid.Items.Count == 0)
                throw new Exception("sample audio entries were not loaded");

            grid.SelectedIndex = 0;
            InvokePrivate(main, "LoadEditorForSelection");
            WaveformView waveform = (WaveformView)GetPrivateField(main, "_mainWaveform").GetValue(main);
            PropertyInfo selectionEnabled = waveform.GetType().GetProperty("SelectionEnabled");
            if (selectionEnabled == null || !(bool)selectionEnabled.GetValue(waveform, null))
                throw new Exception("library waveform should keep editable selection enabled");
            waveform.SelectionStart = 1.234;
            waveform.SelectionEnd = 2.345;

            InvokePrivate(main, "ToggleSelectionPlayback");

            FieldInfo pendingStart = GetPrivateField(main, "_pendingPlaybackStartSeconds");
            double actual = (double)pendingStart.GetValue(main);
            if (Math.Abs(actual - 1.234) > 0.0001)
                throw new Exception("selection playback start expected 1.234 but got " + actual.ToString("0.000"));

            InvokePrivate(main, "StopSelectionPlayback", true);
        }

        private static void AssertPreviewRangeEndStopsAudio(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            grid.SelectedIndex = 0;
            InvokePrivate(main, "LoadEditorForSelection");

            WaveformView waveform = (WaveformView)GetPrivateField(main, "_mainWaveform").GetValue(main);
            waveform.SelectionStart = 0.5;
            waveform.SelectionEnd = 0.75;
            InvokePrivate(main, "ToggleSelectionPlayback");

            SetPrivateField(main, "_isPlaying", true);
            SetPrivateField(main, "_previewEnd", 0.0);
            InvokePrivate(main, "PlayerTimerTick", null, EventArgs.Empty);

            FieldInfo stopAudioField = GetPrivateField(main, "_lastStopAudioRequest");
            bool stoppedAudio = (bool)stopAudioField.GetValue(main);
            if (!stoppedAudio)
                throw new Exception("preview range end must stop the underlying MediaPlayer");
        }

        private static void AssertSecondSelectionPlaybackStartsWithoutWaitingForReopen(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            grid.SelectedIndex = 0;
            InvokePrivate(main, "LoadEditorForSelection");

            WaveformView waveform = (WaveformView)GetPrivateField(main, "_mainWaveform").GetValue(main);
            SetPrivateField(main, "_playerMediaReady", true);
            SetPrivateField(main, "_loadedPlayerPath", ((VoiceEntry)grid.SelectedItem).FilePath);

            waveform.SelectionStart = 1.0;
            waveform.SelectionEnd = 1.5;
            InvokePrivate(main, "ToggleSelectionPlayback");
            InvokePrivate(main, "StopSelectionPlayback", true);

            waveform.SelectionStart = 2.0;
            waveform.SelectionEnd = 2.5;
            InvokePrivate(main, "ToggleSelectionPlayback");

            bool pending = (bool)GetPrivateField(main, "_hasPendingPlayback").GetValue(main);
            if (pending)
                throw new Exception("second selection playback should start immediately when the file is already loaded");

            double actual = (double)GetPrivateField(main, "_pendingPlaybackStartSeconds").GetValue(main);
            if (Math.Abs(actual - 2.0) > 0.0001)
                throw new Exception("second selection playback start expected 2.000 but got " + actual.ToString("0.000"));

            InvokePrivate(main, "StopSelectionPlayback", true);
        }

        private static void AssertSpaceShortcutPlaysSelection(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            grid.SelectedIndex = 0;
            InvokePrivate(main, "LoadEditorForSelection");

            WaveformView waveform = (WaveformView)GetPrivateField(main, "_mainWaveform").GetValue(main);
            waveform.SelectionStart = 1.111;
            waveform.SelectionEnd = 1.777;

            bool handled = (bool)InvokePrivate(main, "HandleSpaceShortcut", main.Content as DependencyObject);
            if (!handled)
                throw new Exception("space shortcut should be handled when editing a selected clip");

            double actual = (double)GetPrivateField(main, "_pendingPlaybackStartSeconds").GetValue(main);
            if (Math.Abs(actual - 1.111) > 0.0001)
                throw new Exception("space shortcut playback start expected 1.111 but got " + actual.ToString("0.000"));

            InvokePrivate(main, "StopSelectionPlayback", true);

            TextBox searchBox = (TextBox)GetPrivateField(main, "_searchBox").GetValue(main);
            bool handledInSearch = (bool)InvokePrivate(main, "HandleSpaceShortcut", searchBox);
            if (handledInSearch)
                throw new Exception("space shortcut must not be handled while the search box is focused");
        }

        private static void AssertWaveformWheelZoomsAroundCursor()
        {
            WaveformView waveform = new WaveformView();
            waveform.Duration = 10.0;
            waveform.Samples = new float[1000];
            Size size = new Size(1000, 200);
            waveform.Measure(size);
            waveform.Arrange(new Rect(size));
            waveform.UpdateLayout();

            AssertEqualDouble(0.0, waveform.ViewStartSeconds, "initial waveform view start");
            AssertEqualDouble(10.0, waveform.ViewEndSeconds, "initial waveform view end");

            waveform.ZoomAt(500, 120);

            if (waveform.ViewEndSeconds - waveform.ViewStartSeconds >= 10.0)
                throw new Exception("mouse wheel up should zoom into a smaller visible time range");
            AssertEqualDouble(5.0, (waveform.ViewStartSeconds + waveform.ViewEndSeconds) / 2.0, "zoom center time");

            double zoomedLength = waveform.ViewEndSeconds - waveform.ViewStartSeconds;
            waveform.ZoomAt(500, -120);
            if (waveform.ViewEndSeconds - waveform.ViewStartSeconds <= zoomedLength)
                throw new Exception("mouse wheel down should zoom out to a larger visible time range");
        }

        private static void AssertWaveformClipsAndScrollsWhenZoomed()
        {
            WaveformView waveform = new WaveformView();
            waveform.Duration = 12.0;
            waveform.Samples = new float[1200];
            Size size = new Size(1200, 220);
            waveform.Measure(size);
            waveform.Arrange(new Rect(size));
            waveform.UpdateLayout();

            if (!waveform.ClipToBounds)
                throw new Exception("waveform must clip drawing to its own bounds");

            waveform.ZoomAt(600, 120);
            waveform.ZoomAt(600, 120);
            if (!waveform.IsZoomed)
                throw new Exception("waveform should report zoomed state after wheel zoom");

            double viewLength = waveform.ViewEndSeconds - waveform.ViewStartSeconds;
            waveform.ScrollTo(3.0);
            AssertEqualDouble(3.0, waveform.ViewStartSeconds, "waveform horizontal scroll start");
            AssertEqualDouble(3.0 + viewLength, waveform.ViewEndSeconds, "waveform horizontal scroll end");

            waveform.PanByPixels(120);
            if (waveform.ViewStartSeconds >= 3.0)
                throw new Exception("drag panning right should move the visible time window left");
        }

        private static void AssertMainWaveformShowsHorizontalScrollWhenZoomed(MainWindow main)
        {
            DataGrid grid = (DataGrid)GetPrivateField(main, "_grid").GetValue(main);
            grid.SelectedIndex = 0;
            InvokePrivate(main, "LoadEditorForSelection");

            WaveformView waveform = (WaveformView)GetPrivateField(main, "_mainWaveform").GetValue(main);
            ScrollBar scroll = (ScrollBar)GetPrivateField(main, "_mainWaveScroll").GetValue(main);
            waveform.Measure(new Size(1000, 180));
            waveform.Arrange(new Rect(new Size(1000, 180)));
            waveform.UpdateLayout();
            waveform.ZoomAt(500, 120);
            InvokePrivate(main, "SyncMainWaveScroll");

            if (scroll.Visibility != Visibility.Visible)
                throw new Exception("main waveform horizontal scrollbar should be visible when zoomed");
            if (Math.Abs(scroll.ViewportSize - (waveform.ViewEndSeconds - waveform.ViewStartSeconds)) > 0.001)
                throw new Exception("main waveform scrollbar viewport size should match visible waveform seconds");
        }

        private static void AssertEqualDouble(double expected, double actual, string label)
        {
            if (Math.Abs(expected - actual) > 0.001)
                throw new Exception(label + " expected `" + expected.ToString("0.000") + "` but got `" + actual.ToString("0.000") + "`");
        }

        private static FieldInfo GetPrivateField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new Exception("missing private field `" + name + "`");
            return field;
        }

        private static object InvokePrivate(object target, string name, params object[] args)
        {
            MethodInfo method = target.GetType()
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == (args == null ? 0 : args.Length));
            if (method == null)
                throw new Exception("missing private method `" + name + "`");
            return method.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            GetPrivateField(target, name).SetValue(target, value);
        }

        private static bool ContainsText(DependencyObject node, string expected)
        {
            TextBlock text = node as TextBlock;
            if (text != null && text.Text != null && text.Text.Contains(expected))
                return true;

            ContentControl content = node as ContentControl;
            if (content != null && content.Content != null && content.Content.ToString().Contains(expected))
                return true;
            if (content != null && content.Content is DependencyObject)
            {
                if (ContainsText((DependencyObject)content.Content, expected))
                    return true;
            }

            ItemsControl items = node as ItemsControl;
            if (items != null)
            {
                foreach (object item in items.Items)
                {
                    if (item != null && item.ToString().Contains(expected))
                        return true;
                    DependencyObject dependency = item as DependencyObject;
                    if (dependency != null && ContainsText(dependency, expected))
                        return true;
                }
            }

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                if (ContainsText(VisualTreeHelper.GetChild(node, i), expected))
                    return true;
            }

            return false;
        }

        private static T FindVisualChild<T>(DependencyObject node) where T : DependencyObject
        {
            if (node == null)
                return null;
            T typed = node as T;
            if (typed != null)
                return typed;

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                T found = FindVisualChild<T>(VisualTreeHelper.GetChild(node, i));
                if (found != null)
                    return found;
            }

            ContentControl content = node as ContentControl;
            if (content != null)
            {
                DependencyObject child = content.Content as DependencyObject;
                if (child != null)
                    return FindVisualChild<T>(child);
            }

            return null;
        }

        private static List<T> FindVisualChildren<T>(DependencyObject node) where T : DependencyObject
        {
            List<T> result = new List<T>();
            CollectVisualChildren(node, result);
            return result;
        }

        private static void CollectVisualChildren<T>(DependencyObject node, List<T> result) where T : DependencyObject
        {
            if (node == null)
                return;

            T typed = node as T;
            if (typed != null)
                result.Add(typed);

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
                CollectVisualChildren(VisualTreeHelper.GetChild(node, i), result);

            ContentControl content = node as ContentControl;
            if (content != null)
            {
                DependencyObject child = content.Content as DependencyObject;
                if (child != null)
                    CollectVisualChildren(child, result);
            }

            ItemsControl items = node as ItemsControl;
            if (items != null)
            {
                foreach (object item in items.Items)
                {
                    DependencyObject child = item as DependencyObject;
                    if (child != null)
                        CollectVisualChildren(child, result);
                }
            }
        }

        private static Button FindButtonByContent(DependencyObject node, string content)
        {
            if (node == null)
                return null;
            Button button = node as Button;
            if (button != null && Convert.ToString(button.Content) == content)
                return button;

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                Button found = FindButtonByContent(VisualTreeHelper.GetChild(node, i), content);
                if (found != null)
                    return found;
            }

            ContentControl contentControl = node as ContentControl;
            if (contentControl != null)
            {
                DependencyObject child = contentControl.Content as DependencyObject;
                if (child != null)
                    return FindButtonByContent(child, content);
            }

            return null;
        }

        private static Button FindButtonByContentPrefix(DependencyObject node, string prefix)
        {
            if (node == null)
                return null;
            Button button = node as Button;
            if (button != null && Convert.ToString(button.Content).StartsWith(prefix, StringComparison.Ordinal))
                return button;

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                Button found = FindButtonByContentPrefix(VisualTreeHelper.GetChild(node, i), prefix);
                if (found != null)
                    return found;
            }

            ContentControl contentControl = node as ContentControl;
            if (contentControl != null)
            {
                DependencyObject child = contentControl.Content as DependencyObject;
                if (child != null)
                    return FindButtonByContentPrefix(child, prefix);
            }

            return null;
        }
    }
}
