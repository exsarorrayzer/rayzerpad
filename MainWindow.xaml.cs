using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using RayzerPad.Models;
using RayzerPad.Themes;
using RayzerPad.Properties;

namespace RayzerPad
{
    public partial class MainWindow : Window
    {
        private readonly List<TabInfo> _tabs = new();
        private TabInfo? _activeTab;
        private int _nextTabId;
        private readonly List<int> _findMatches = new();
        private int _currentMatchIndex = -1;
        private bool _isUpdatingEditor;
        private readonly string[] _startupFilePaths;

        private static readonly string[] FontFamilyNames = new[]
        {
            "Consolas", "Monaco", "Courier New",
            "Fira Code", "JetBrains Mono", "Cascadia Code", "Source Code Pro"
        };

        private static readonly string[] FontDisplayNames = new[]
        {
            "Consolas", "Monaco", "Courier New",
            "Fira Code", "JetBrains Mono", "Cascadia Code", "Source Code Pro"
        };

        private DispatcherTimer? _lineNumberDebounce;

        public string ActiveTabId { get; private set; } = string.Empty;

        public MainWindow(IEnumerable<string>? startupFilePaths = null)
        {
            _startupFilePaths = startupFilePaths?
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray() ?? Array.Empty<string>();

            InitializeComponent();
            Loaded += MainWindow_Loaded;
            BuildThemeOptions();
            BuildFontOptions();
            ApplyFontToEditor(Settings.Default.CurrentFont ?? "Consolas");

            _lineNumberDebounce = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };
            _lineNumberDebounce.Tick += (s, e) =>
            {
                _lineNumberDebounce.Stop();
                UpdateLineNumbers();
            };
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (_startupFilePaths.Length == 0)
            {
                CreateNewTab();
            }
            else
            {
                foreach (var filePath in _startupFilePaths)
                    OpenFile(filePath);

                if (_tabs.Count == 0)
                    CreateNewTab();
            }

            Editor.Focus();

            Editor.ApplyTemplate();
            var sv = GetScrollViewer(Editor);
            if (sv != null)
                sv.ScrollChanged += Editor_ScrollChanged;
        }

        #region Titlebar

        private void Titlebar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
                ToggleMaximize();
            else
                DragMove();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void ToggleMaximize()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                WindowBorder.CornerRadius = new CornerRadius(8);
                MaximizeBtn.Content = "\uE922";
            }
            else
            {
                WindowState = WindowState.Maximized;
                WindowBorder.CornerRadius = new CornerRadius(0);
                MaximizeBtn.Content = "\uE923";
            }
        }

        #endregion

        #region Tabs

        private void CreateNewTab(string content = "", string? filePath = null)
        {
            var tab = new TabInfo
            {
                Id = _nextTabId++,
                Content = content,
                FilePath = filePath ?? string.Empty,
                IsModified = false
            };
            _tabs.Add(tab);
            SwitchToTab(tab);
        }

        private void SwitchToTab(TabInfo tab)
        {
            if (_activeTab != null)
            {
                SaveTabState(_activeTab);
                _activeTab.IsSelected = false;
            }

            _activeTab = tab;
            tab.IsSelected = true;
            ActiveTabId = tab.Id.ToString();

            _isUpdatingEditor = true;
            Editor.Text = tab.Content;
            Editor.SelectionStart = tab.CaretIndex;
            Editor.SelectionLength = 0;
            _isUpdatingEditor = false;

            Editor.FontFamily = new FontFamily(Settings.Default.CurrentFont ?? "Consolas");

            UpdateTabsVisuals();
            UpdateLineNumbers();
            UpdateStatus();

            Dispatcher.BeginInvoke(() =>
            {
                Editor.Focus();
                if (tab.ScrollTop > 0 || tab.ScrollLeft > 0)
                {
                    var sv = GetScrollViewer(Editor);
                    if (sv != null)
                    {
                        sv.ScrollToVerticalOffset(tab.ScrollTop);
                        sv.ScrollToHorizontalOffset(tab.ScrollLeft);
                    }
                }
            }, DispatcherPriority.Loaded);
        }

        private void SaveTabState(TabInfo tab)
        {
            tab.Content = Editor.Text;
            tab.CaretIndex = Editor.SelectionStart;
            tab.SelectionStart = Editor.SelectionStart;
            tab.SelectionLength = Editor.SelectionLength;
            var sv = GetScrollViewer(Editor);
            if (sv != null)
            {
                tab.ScrollTop = sv.VerticalOffset;
                tab.ScrollLeft = sv.HorizontalOffset;
            }
        }

        private void CloseTab(int tabId)
        {
            var tab = _tabs.FirstOrDefault(t => t.Id == tabId);
            if (tab == null) return;

            if (tab.IsModified)
            {
                var result = MessageBox.Show(
                    $"Unsaved changes in '{tab.RawTitle}' will be lost. Continue?",
                    "Unsaved Changes",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes) return;
            }

            _tabs.Remove(tab);

            if (_tabs.Count == 0)
            {
                CreateNewTab();
                return;
            }

            if (_activeTab?.Id == tabId)
            {
                SwitchToTab(_tabs.Last());
            }
            else
            {
                UpdateTabsVisuals();
            }
        }

        private void UpdateTabsVisuals()
        {
            TabsContainer.ItemsSource = null;
            TabsContainer.ItemsSource = _tabs;
        }

        private void Tab_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is TabInfo tab)
            {
                if (tab.Id != _activeTab?.Id)
                    SwitchToTab(tab);
            }
        }

        private void TabClose_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int tabId)
                CloseTab(tabId);
        }

        private void NewTab_Click(object sender, RoutedEventArgs e) => CreateNewTab();

        #endregion

        #region File Operations

        private void NewFile_Click(object sender, RoutedEventArgs e) => CreateNewTab();

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Text Files|*.txt;*.md;*.js;*.json;*.html;*.css;*.cs;*.py;*.xml;*.yml;*.yaml|All Files|*.*"
            };

            if (dialog.ShowDialog() == true)
                OpenFile(dialog.FileName);
        }

        private void OpenFile(string filePath)
        {
            try
            {
                var fullPath = Path.GetFullPath(filePath);
                var existing = _tabs.FirstOrDefault(t =>
                    string.Equals(t.FilePath, fullPath, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    SwitchToTab(existing);
                    return;
                }

                if (Directory.Exists(fullPath))
                    throw new IOException("The selected path is a directory.");

                var content = File.Exists(fullPath)
                    ? File.ReadAllText(fullPath)
                    : string.Empty;

                CreateNewTab(content, fullPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening file:\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveFile_Click(object sender, RoutedEventArgs e) => SaveCurrentFile();

        private bool SaveCurrentFile()
        {
            if (_activeTab == null) return false;

            if (!string.IsNullOrEmpty(_activeTab.FilePath))
            {
                try
                {
                    File.WriteAllText(_activeTab.FilePath, Editor.Text);
                    _activeTab.Content = Editor.Text;
                    _activeTab.IsModified = false;
                    UpdateTabsVisuals();
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving file:\n{ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            return SaveAsCurrentFile();
        }

        private void SaveAs_Click(object sender, RoutedEventArgs e) => SaveAsCurrentFile();

        private bool SaveAsCurrentFile()
        {
            if (_activeTab == null) return false;

            var dialog = new SaveFileDialog
            {
                Filter = "Text Files|*.txt|All Files|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, Editor.Text);
                    _activeTab.FilePath = dialog.FileName;
                    _activeTab.Content = Editor.Text;
                    _activeTab.IsModified = false;
                    UpdateTabsVisuals();
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving file:\n{ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return false;
        }

        #endregion

        #region Editor Events

        private void Editor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingEditor || _activeTab == null) return;

            _activeTab.Content = Editor.Text;
            _activeTab.IsModified = true;
            UpdateTabsVisuals();
            UpdateStatus();

            _lineNumberDebounce?.Stop();
            _lineNumberDebounce?.Start();

            if (FindPanel.Visibility == Visibility.Visible && !string.IsNullOrEmpty(FindInput.Text))
                PerformFind();
        }

        private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (!_isUpdatingEditor)
                UpdateStatus();
        }

        private void Editor_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SyncLineNumberScroll();
        }

        private void SyncLineNumberScroll()
        {
            var sv = GetScrollViewer(Editor);
            if (sv != null)
            {
                var lineSv = GetScrollViewer(LineNumbers);
                if (lineSv != null)
                {
                    lineSv.ScrollToVerticalOffset(sv.VerticalOffset);
                }
            }
        }

        private void UpdateStatus()
        {
            var text = Editor.Text;
            var caretPos = Editor.SelectionStart;
            var textBefore = text[..caretPos];
            var lines = textBefore.Split('\n');
            var line = lines.Length;
            var col = lines[^1].Length + 1;

            StatusLineCol.Text = $"Ln {line}, Col {col}";
            StatusCharCount.Text = $"{text.Length} characters";
        }

        private void UpdateLineNumbers()
        {
            var lineCount = Editor.Text.Split('\n').Length;
            var numbers = string.Join("\n", Enumerable.Range(1, lineCount));
            LineNumbers.Text = numbers;
        }

        private static ScrollViewer? GetScrollViewer(DependencyObject obj)
        {
            if (obj is ScrollViewer sv) return sv;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var child = VisualTreeHelper.GetChild(obj, i);
                var result = GetScrollViewer(child);
                if (result != null) return result;
            }
            return null;
        }

        #endregion

        #region Keyboard Shortcuts

        private void Editor_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.X && Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (Editor.SelectionLength == 0)
                {
                    CutWholeLine();
                    e.Handled = true;
                    return;
                }
            }

            if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                if (Keyboard.Modifiers == ModifierKeys.Shift)
                    SaveAsCurrentFile();
                else
                    SaveCurrentFile();
                return;
            }

            if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                CreateNewTab();
                return;
            }

            if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                OpenFile_Click(sender, e);
                return;
            }

            if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                if (_activeTab != null)
                    CloseTab(_activeTab.Id);
                return;
            }

            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                ShowFindPanel();
                return;
            }

            if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                ShowFindPanel(true);
                return;
            }

            if (e.Key == Key.G && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                GoToLine();
                return;
            }
        }

        private void CutWholeLine()
        {
            var text = Editor.Text;
            var caretPos = Editor.SelectionStart;

            var lineStart = text.LastIndexOf('\n', caretPos - 1) + 1;
            var lineEnd = text.IndexOf('\n', caretPos);
            if (lineEnd == -1) lineEnd = text.Length;

            var lineContent = text.Substring(lineStart, lineEnd - lineStart);

            Clipboard.SetText(lineContent);

            var newText = text.Remove(lineStart, lineEnd - lineStart);
            if (lineStart < newText.Length)
                newText = newText.Remove(lineStart, 1);
            else if (newText.Length > 0 && lineStart >= newText.Length)
                newText = newText.TrimEnd('\n');

            _isUpdatingEditor = true;
            Editor.Text = newText;
            _isUpdatingEditor = false;

            var newCaretPos = Math.Min(lineStart, Editor.Text.Length);
            Editor.SelectionStart = newCaretPos;
            Editor.SelectionLength = 0;

            if (_activeTab != null)
            {
                _activeTab.Content = Editor.Text;
                _activeTab.IsModified = true;
                UpdateTabsVisuals();
            }
            UpdateLineNumbers();
            UpdateStatus();
        }

        private void GoToLine()
        {
            var dialog = new InputDialog("Go to Line:", "Line number:");
            if (dialog.ShowDialog() == true && int.TryParse(dialog.Answer, out int lineNum))
            {
                var lines = Editor.Text.Split('\n');
                if (lineNum >= 1 && lineNum <= lines.Length)
                {
                    var pos = lines.Take(lineNum - 1).Sum(l => l.Length + 1);
                    Editor.SelectionStart = pos;
                    Editor.SelectionLength = 0;

                    var sv = GetScrollViewer(Editor);
                    sv?.ScrollToVerticalOffset((lineNum - 1) * Editor.FontSize * 1.6);
                }
            }
        }

        #endregion

        #region Find & Replace

        private void ShowFindPanel(bool showReplace = false)
        {
            FindPanel.Visibility = Visibility.Visible;
            if (showReplace)
                ReplaceRow.Visibility = Visibility.Visible;
            FindInput.Focus();
            FindInput.SelectAll();
        }

        private void ToggleFind_Click(object sender, RoutedEventArgs e)
        {
            if (FindPanel.Visibility == Visibility.Visible)
                CloseFindPanel();
            else
                ShowFindPanel();
        }

        private void CloseFindPanel()
        {
            FindPanel.Visibility = Visibility.Collapsed;
            ReplaceRow.Visibility = Visibility.Collapsed;
            ClearHighlights();
            FindInput.Text = string.Empty;
            Editor.Focus();
        }

        private void CloseFind_Click(object sender, RoutedEventArgs e) => CloseFindPanel();

        private void ToggleReplace_Click(object sender, RoutedEventArgs e)
        {
            ReplaceRow.Visibility =
                ReplaceRow.Visibility == Visibility.Visible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
        }

        private void FindInput_TextChanged(object sender, TextChangedEventArgs e) => PerformFind();

        private void FindInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (Keyboard.Modifiers == ModifierKeys.Shift)
                    FindPrev();
                else
                    FindNext();
                e.Handled = true;
            }
            if (e.Key == Key.Escape)
            {
                CloseFindPanel();
                e.Handled = true;
            }
        }

        private void FindNext_Click(object sender, RoutedEventArgs e) => FindNext();
        private void FindPrev_Click(object sender, RoutedEventArgs e) => FindPrev();

        private void PerformFind()
        {
            ClearHighlights();
            var searchText = FindInput.Text;
            if (string.IsNullOrEmpty(searchText))
            {
                FindCountText.Text = string.Empty;
                return;
            }

            var text = Editor.Text;
            var idx = 0;
            while ((idx = text.IndexOf(searchText, idx, StringComparison.OrdinalIgnoreCase)) != -1)
            {
                _findMatches.Add(idx);
                idx += searchText.Length;
            }

            if (_findMatches.Count > 0)
            {
                _currentMatchIndex = 0;
                FindCountText.Text = $"{_currentMatchIndex + 1} of {_findMatches.Count}";
                ScrollToMatch(_currentMatchIndex);
            }
            else
            {
                FindCountText.Text = "No results";
                _currentMatchIndex = -1;
            }
        }

        private void FindNext()
        {
            if (_findMatches.Count == 0) return;
            _currentMatchIndex = (_currentMatchIndex + 1) % _findMatches.Count;
            FindCountText.Text = $"{_currentMatchIndex + 1} of {_findMatches.Count}";
            ScrollToMatch(_currentMatchIndex);
        }

        private void FindPrev()
        {
            if (_findMatches.Count == 0) return;
            _currentMatchIndex--;
            if (_currentMatchIndex < 0) _currentMatchIndex = _findMatches.Count - 1;
            FindCountText.Text = $"{_currentMatchIndex + 1} of {_findMatches.Count}";
            ScrollToMatch(_currentMatchIndex);
        }

        private void ScrollToMatch(int index)
        {
            if (index < 0 || index >= _findMatches.Count) return;
            var pos = _findMatches[index];
            Editor.SelectionStart = pos;
            Editor.SelectionLength = FindInput.Text.Length;
            Editor.Focus();

            var textBefore = Editor.Text[..pos];
            var lineNum = textBefore.Split('\n').Length;
            var sv = GetScrollViewer(Editor);
            sv?.ScrollToVerticalOffset(Math.Max(0, (lineNum - 5) * Editor.FontSize * 1.6));
        }

        private void ClearHighlights()
        {
            _findMatches.Clear();
            _currentMatchIndex = -1;
        }

        private void ReplaceOne_Click(object sender, RoutedEventArgs e)
        {
            if (_currentMatchIndex < 0 || _findMatches.Count == 0) return;

            var searchText = FindInput.Text;
            var replaceText = ReplaceInput.Text;
            var pos = _findMatches[_currentMatchIndex];

            _isUpdatingEditor = true;
            Editor.Text = Editor.Text.Remove(pos, searchText.Length).Insert(pos, replaceText);
            _isUpdatingEditor = false;

            if (_activeTab != null)
            {
                _activeTab.Content = Editor.Text;
                _activeTab.IsModified = true;
                UpdateTabsVisuals();
            }

            PerformFind();
            UpdateLineNumbers();
            UpdateStatus();
        }

        private void ReplaceAll_Click(object sender, RoutedEventArgs e)
        {
            if (_findMatches.Count == 0) return;

            var searchText = FindInput.Text;
            var replaceText = ReplaceInput.Text;

            _isUpdatingEditor = true;
            Editor.Text = Editor.Text.Replace(searchText, replaceText);
            _isUpdatingEditor = false;

            if (_activeTab != null)
            {
                _activeTab.Content = Editor.Text;
                _activeTab.IsModified = true;
                UpdateTabsVisuals();
            }

            PerformFind();
            UpdateLineNumbers();
            UpdateStatus();
        }

        #endregion

        #region Themes

        private void BuildThemeOptions()
        {
            ThemeOptionsPanel.Children.Clear();
            foreach (var theme in ThemeManager.AllThemes)
            {
                var btn = new Button
                {
                    Content = theme.Name,
                    Tag = theme.Id,
                    Height = 36,
                    Cursor = Cursors.Hand,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 0, 12, 0)
                };

                btn.Click += ThemeOption_Click;

                var style = new Style(typeof(Button));
                style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Colors.Transparent)));
                style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(Colors.White)));
                style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
                style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
                btn.Style = style;

                ThemeOptionsPanel.Children.Add(btn);
            }

            UpdateThemeHighlight();
        }

        private void ThemeOption_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string themeId)
            {
                ThemeManager.ApplyTheme(themeId);
                ThemeNameText.Text = ThemeManager.GetTheme(themeId).Name;
                ThemePopup.IsOpen = false;
                UpdateThemeHighlight();
            }
        }

        private void UpdateThemeHighlight()
        {
            var current = Settings.Default.CurrentTheme ?? "dark";
            foreach (var child in ThemeOptionsPanel.Children.OfType<Button>())
            {
                var isActive = (string)child.Tag! == current;

                Brush fgBrush;
                if (isActive)
                {
                    fgBrush = new SolidColorBrush(Colors.White);
                }
                else
                {
                    var res = TryFindResource("TextPrimary");
                    fgBrush = res as Brush ?? new SolidColorBrush(Colors.White);
                }

                Brush bgBrush;
                if (isActive)
                {
                    var res = TryFindResource("Accent");
                    bgBrush = res as Brush ?? new SolidColorBrush(Color.FromRgb(0x4a, 0x9e, 0xff));
                }
                else
                {
                    bgBrush = new SolidColorBrush(Colors.Transparent);
                }

                child.Foreground = fgBrush;
                child.Background = bgBrush;
            }
        }

        private void ThemeBtn_Click(object sender, RoutedEventArgs e)
        {
            FontPopup.IsOpen = false;
            ThemePopup.IsOpen = !ThemePopup.IsOpen;
            if (ThemePopup.IsOpen)
                UpdateThemeHighlight();
        }

        private void ThemePopup_Closed(object sender, EventArgs e)
        {
        }

        #endregion

        #region Fonts

        private void BuildFontOptions()
        {
            FontOptionsPanel.Children.Clear();
            for (int i = 0; i < FontFamilyNames.Length; i++)
            {
                var fontName = FontFamilyNames[i];
                var displayName = FontDisplayNames[i];

                var btn = new Button
                {
                    Content = displayName,
                    Tag = fontName,
                    Height = 36,
                    Cursor = Cursors.Hand,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 0, 12, 0)
                };

                btn.Click += FontOption_Click;

                var style = new Style(typeof(Button));
                style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Colors.Transparent)));
                style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(Colors.White)));
                style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
                style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
                btn.Style = style;

                FontOptionsPanel.Children.Add(btn);
            }
            UpdateFontHighlight();
        }

        private void FontOption_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string fontName)
            {
                ApplyFontToEditor(fontName);
                FontPopup.IsOpen = false;
                UpdateFontHighlight();
            }
        }

        private void ApplyFontToEditor(string fontName)
        {
            try
            {
                Editor.FontFamily = new FontFamily(fontName);
                FontNameText.Text = FontDisplayNames[Array.IndexOf(FontFamilyNames, fontName)];
                Settings.Default.CurrentFont = fontName;
                Settings.Default.Save();
                UpdateLineNumbers();
            }
            catch
            {
                Editor.FontFamily = new FontFamily("Consolas");
            }
        }

        private void UpdateFontHighlight()
        {
            var current = Settings.Default.CurrentFont ?? "Consolas";
            foreach (var child in FontOptionsPanel.Children.OfType<Button>())
            {
                var isActive = (string)child.Tag! == current;

                Brush fgBrush;
                if (isActive)
                {
                    fgBrush = new SolidColorBrush(Colors.White);
                }
                else
                {
                    var res = TryFindResource("TextPrimary");
                    fgBrush = res as Brush ?? new SolidColorBrush(Colors.White);
                }

                Brush bgBrush;
                if (isActive)
                {
                    var res = TryFindResource("Accent");
                    bgBrush = res as Brush ?? new SolidColorBrush(Color.FromRgb(0x4a, 0x9e, 0xff));
                }
                else
                {
                    bgBrush = new SolidColorBrush(Colors.Transparent);
                }

                child.Foreground = fgBrush;
                child.Background = bgBrush;
            }
        }

        private void FontBtn_Click(object sender, RoutedEventArgs e)
        {
            ThemePopup.IsOpen = false;
            FontPopup.IsOpen = !FontPopup.IsOpen;
            if (FontPopup.IsOpen)
                UpdateFontHighlight();
        }

        private void FontPopup_Closed(object sender, EventArgs e)
        {
        }

        #endregion

        #region Info Modal

        private void Info_Click(object sender, RoutedEventArgs e) => InfoOverlay.Visibility = Visibility.Visible;
        private void InfoClose_Click(object sender, RoutedEventArgs e) => InfoOverlay.Visibility = Visibility.Collapsed;
        private void InfoOverlay_Click(object sender, MouseButtonEventArgs e) => InfoOverlay.Visibility = Visibility.Collapsed;

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (ThemePopup.IsOpen)
                {
                    ThemePopup.IsOpen = false;
                    e.Handled = true;
                }
                else if (FontPopup.IsOpen)
                {
                    FontPopup.IsOpen = false;
                    e.Handled = true;
                }
                else if (InfoOverlay.Visibility == Visibility.Visible)
                {
                    InfoOverlay.Visibility = Visibility.Collapsed;
                    e.Handled = true;
                }
                else if (FindPanel.Visibility == Visibility.Visible)
                {
                    CloseFindPanel();
                    e.Handled = true;
                }
            }
            base.OnKeyDown(e);
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            var modifiedTabs = _tabs.Where(t => t.IsModified).ToList();
            if (modifiedTabs.Count > 0)
            {
                var result = MessageBox.Show(
                    $"You have {modifiedTabs.Count} unsaved file(s). Close anyway?",
                    "Unsaved Changes",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
            base.OnClosing(e);
        }

        #endregion
    }

    public class InputDialog : Window
    {
        public string? Answer { get; private set; }

        public InputDialog(string prompt, string title)
        {
            Title = title;
            Width = 300;
            Height = 150;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.ToolWindow;
            Background = (SolidColorBrush)Application.Current.FindResource("BgSecondary");
            Foreground = (SolidColorBrush)Application.Current.FindResource("TextPrimary");

            var stack = new StackPanel { Margin = new Thickness(16) };

            var label = new TextBlock
            {
                Text = prompt,
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.FindResource("TextPrimary"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            stack.Children.Add(label);

            var textBox = new TextBox
            {
                FontSize = 14,
                Padding = new Thickness(4),
                Background = (SolidColorBrush)Application.Current.FindResource("BgTertiary"),
                Foreground = (SolidColorBrush)Application.Current.FindResource("TextPrimary"),
                CaretBrush = (SolidColorBrush)Application.Current.FindResource("TextPrimary"),
                BorderBrush = (SolidColorBrush)Application.Current.FindResource("Border"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 12)
            };
            stack.Children.Add(textBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            var okBtn = new Button
            {
                Content = "OK",
                Width = 70,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Background = (SolidColorBrush)Application.Current.FindResource("Accent"),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                IsDefault = true
            };
            okBtn.Click += (s, e) => { Answer = textBox.Text; DialogResult = true; };
            btnPanel.Children.Add(okBtn);

            var cancelBtn = new Button
            {
                Content = "Cancel",
                Width = 70,
                Height = 28,
                Background = (SolidColorBrush)Application.Current.FindResource("BgTertiary"),
                Foreground = (SolidColorBrush)Application.Current.FindResource("TextPrimary"),
                BorderThickness = new Thickness(1),
                BorderBrush = (SolidColorBrush)Application.Current.FindResource("Border"),
                IsCancel = true
            };
            btnPanel.Children.Add(cancelBtn);
            stack.Children.Add(btnPanel);

            Content = stack;
            textBox.Focus();
        }
    }
}
