using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

using Poderosa.Forms;
using Poderosa.Sessions;

namespace Poderosa.QuickButtonBar {
    /// <summary>
    /// 窗口底部的快捷按钮栏与交互输入窗口。
    /// </summary>
    internal class QuickButtonBarControl : UserControl {
        private readonly QuickButtonBarPlugin _plugin;
        private readonly IPoderosaMainWindow _window;

        private TableLayoutPanel _root;
        private ComboBox _schemeCombo;
        private FlowLayoutPanel _buttonFlow;
        private TextBox _inputBox;
        private ToolTip _toolTip;

        private Timer _sendTimer;
        private Queue<SendSegment> _pendingSegments;
        private ITerminalSession _sequenceSession;

        private string _currentScheme;
        private bool _updatingSchemeCombo;

        // 交互输入窗口的历史命令
        private const int HISTORY_LIMIT = 200;
        private readonly List<string> _history = new List<string>();
        private int _historyIndex = -1;          // -1 表示当前不是历史命令
        private string _draft = String.Empty;    // 浏览历史前用户输入的内容

        public QuickButtonBarControl(QuickButtonBarPlugin plugin, IPoderosaMainWindow window) {
            _plugin = plugin;
            _window = window;

            this.Dock = DockStyle.Bottom;
            this.Height = 118;
            this.MinimumSize = new Size(0, 118);
            this.Padding = new Padding(4, 0, 4, 2);

            _sendTimer = new Timer();
            _sendTimer.Tick += new EventHandler(OnSendTimerTick);

            BuildUi();
            RefreshFromSettings();
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                if (_sendTimer != null) {
                    _sendTimer.Stop();
                    _sendTimer.Dispose();
                    _sendTimer = null;
                }
                if (_toolTip != null) {
                    _toolTip.Dispose();
                    _toolTip = null;
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using (Pen pen = new Pen(SystemColors.ControlDark)) {
                e.Graphics.DrawLine(pen, 0, 0, this.Width, 0);
            }
        }

        private void BuildUi() {
            _toolTip = new ToolTip();

            _root = new TableLayoutPanel();
            _root.Dock = DockStyle.Fill;
            _root.ColumnCount = 1;
            _root.RowCount = 2;
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // 第一行：方案选择、快捷按钮、配置按钮
            TableLayoutPanel bar = new TableLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.ColumnCount = 3;
            bar.RowCount = 1;
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel schemePanel = new TableLayoutPanel();
            schemePanel.AutoSize = true;
            schemePanel.ColumnCount = 2;
            schemePanel.RowCount = 1;
            schemePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            schemePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            schemePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _schemeCombo = new ComboBox();
            _schemeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _schemeCombo.Width = 80;
            _schemeCombo.Margin = new Padding(0, 2, 0, 0);
            _schemeCombo.SelectedIndexChanged += new EventHandler(OnSchemeChanged);

            schemePanel.Controls.Add(_schemeCombo, 1, 0);

            _buttonFlow = new FlowLayoutPanel();
            _buttonFlow.Dock = DockStyle.Fill;
            _buttonFlow.WrapContents = false;
            _buttonFlow.AutoScroll = true;
            _buttonFlow.FlowDirection = FlowDirection.LeftToRight;
            _buttonFlow.Padding = new Padding(0, 0, 0, 0);

            Button configureButton = new Button();
            configureButton.Text = "配置...";
            configureButton.AutoSize = true;
            configureButton.Height = 24;
            configureButton.Margin = new Padding(4, 2, 0, 0);
            configureButton.Click += delegate {
                QuickButtonBarPlugin.Instance.ConfigureButtonBar(_window);
            };

            bar.Controls.Add(schemePanel, 0, 0);
            bar.Controls.Add(_buttonFlow, 1, 0);
            bar.Controls.Add(configureButton, 2, 0);

            // 第二行：交互输入窗口
            TableLayoutPanel inputPanel = new TableLayoutPanel();
            inputPanel.Dock = DockStyle.Fill;
            inputPanel.ColumnCount = 2;
            inputPanel.RowCount = 1;
            inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            inputPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel inputLeft = new TableLayoutPanel();
            inputLeft.Dock = DockStyle.Fill;
            inputLeft.ColumnCount = 1;
            inputLeft.RowCount = 1;
            inputLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _inputBox = new TextBox();
            _inputBox.Dock = DockStyle.Fill;
            _inputBox.Margin = new Padding(0, 1, 0, 1);
            _inputBox.Multiline = true;
            _inputBox.AcceptsReturn = false;
            _inputBox.ScrollBars = ScrollBars.Vertical;
            _inputBox.Font = new Font(FontFamily.GenericMonospace, 9.5F);
            _inputBox.KeyDown += new KeyEventHandler(OnInputKeyDown);

            inputLeft.Controls.Add(_inputBox, 0, 0);

            Panel sendPanel = new Panel();
            sendPanel.Dock = DockStyle.Fill;
            sendPanel.Margin = new Padding(2, 2, 0, 2);

            Button sendButton = new Button();
            sendButton.Text = "发送";
            sendButton.Height = 26;
            sendButton.Dock = DockStyle.Bottom;
            sendButton.Click += delegate {
                SendInteractive();
            };

            sendPanel.Controls.Add(sendButton);

            inputPanel.Controls.Add(inputLeft, 0, 0);
            inputPanel.Controls.Add(sendPanel, 1, 0);

            _root.Controls.Add(bar, 0, 0);
            _root.Controls.Add(inputPanel, 0, 1);
            this.Controls.Add(_root);
        }

        /// <summary>
        /// 配置变更后刷新方案列表和按钮。
        /// </summary>
        public void RefreshFromSettings() {
            QuickButtonSettings settings = _plugin.Settings;

            if (_currentScheme == null || settings.FindScheme(_currentScheme) == null)
                _currentScheme = settings.CurrentScheme;
            if (settings.FindScheme(_currentScheme) == null && settings.Schemes.Count > 0)
                _currentScheme = settings.Schemes[0].Name;

            _updatingSchemeCombo = true;
            try {
                _schemeCombo.Items.Clear();
                foreach (QuickButtonScheme scheme in settings.Schemes)
                    _schemeCombo.Items.Add(scheme.Name);

                int index = FindSchemeIndex(settings, _currentScheme);
                _schemeCombo.SelectedIndex = index;
            }
            finally {
                _updatingSchemeCombo = false;
            }

            RebuildButtons();
        }

        private static int FindSchemeIndex(QuickButtonSettings settings, string name) {
            for (int i = 0; i < settings.Schemes.Count; i++) {
                if (settings.Schemes[i].Name == name)
                    return i;
            }
            return settings.Schemes.Count > 0 ? 0 : -1;
        }

        private void OnSchemeChanged(object sender, EventArgs e) {
            if (_updatingSchemeCombo)
                return;

            string name = _schemeCombo.SelectedItem as string;
            if (name == null)
                return;

            _currentScheme = name;
            _plugin.Settings.CurrentScheme = name;
            _plugin.SaveSettings();
            RebuildButtons();
        }

        private void RebuildButtons() {
            while (_buttonFlow.Controls.Count > 0) {
                Control c = _buttonFlow.Controls[0];
                _buttonFlow.Controls.RemoveAt(0);
                c.Dispose();
            }

            QuickButtonScheme scheme = _plugin.Settings.FindScheme(_currentScheme);
            if (scheme == null)
                return;

            _buttonFlow.SuspendLayout();
            try {
                foreach (QuickButtonItem item in scheme.Buttons) {
                    Button button = new Button();
                    button.Text = String.IsNullOrEmpty(item.Label) ? "(未命名)" : item.Label;
                    button.AutoSize = true;
                    button.Height = 20;
                    button.MinimumSize = new Size(60, 20);
                    button.Padding = new Padding(2, 0, 2, 0);
                    button.Margin = new Padding(2, 0, 2, 0);
                    button.UseVisualStyleBackColor = true;

                    QuickButtonItem captured = item;
                    button.Click += delegate {
                        SendButtonText(captured.Text);
                    };

                    if (!String.IsNullOrEmpty(item.Text))
                        _toolTip.SetToolTip(button, item.Text);

                    _buttonFlow.Controls.Add(button);
                }
            }
            finally {
                _buttonFlow.ResumeLayout();
            }
        }

        private void OnInputKeyDown(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                if (e.Control) {
                    // Ctrl+Enter：在光标处插入换行，继续输入
                    int position = _inputBox.SelectionStart;
                    string newLine = Environment.NewLine;
                    _inputBox.Text = _inputBox.Text.Insert(position, newLine);
                    _inputBox.SelectionStart = position + newLine.Length;
                    _inputBox.SelectionLength = 0;
                }
                else {
                    // Enter：发送当前内容
                    SendInteractive();
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.Shift || e.Control || e.Alt)
                return;

            // 上、下键浏览历史命令。
            // 多行内容时，只在光标位于首行/末行时才切换历史，否则保留光标移动。
            if (e.KeyCode == Keys.Up) {
                if (GetCaretLineIndex() == 0 && NavigateHistory(-1)) {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            }
            else if (e.KeyCode == Keys.Down) {
                if (GetCaretLineIndex() == GetLineCount() - 1 && NavigateHistory(1)) {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            }
        }

        private int GetLineCount() {
            string text = _inputBox.Text;
            int count = 1;
            for (int i = 0; i < text.Length; i++) {
                if (text[i] == '\n')
                    count++;
            }
            return count;
        }

        private int GetCaretLineIndex() {
            string text = _inputBox.Text;
            int position = Math.Min(_inputBox.SelectionStart, text.Length);
            int line = 0;
            for (int i = 0; i < position; i++) {
                if (text[i] == '\n')
                    line++;
            }
            return line;
        }

        /// <summary>
        /// 浏览历史命令。direction 为 -1 表示上一条，1 表示下一条。
        /// 返回 true 表示已处理按键。
        /// </summary>
        private bool NavigateHistory(int direction) {
            if (_history.Count == 0)
                return false;

            if (direction < 0) {
                if (_historyIndex == -1) {
                    // 首次上翻：保存当前输入，从最新一条历史开始
                    _draft = _inputBox.Text;
                    _historyIndex = _history.Count - 1;
                }
                else if (_historyIndex > 0) {
                    _historyIndex--;
                }
                else {
                    // 已经是最早的一条
                    return true;
                }
                SetInputText(_history[_historyIndex]);
                return true;
            }

            if (_historyIndex == -1)
                return false;

            if (_historyIndex < _history.Count - 1) {
                _historyIndex++;
                SetInputText(_history[_historyIndex]);
            }
            else {
                // 翻过最新一条后，恢复浏览历史前的输入内容
                _historyIndex = -1;
                string draft = _draft;
                _draft = String.Empty;
                SetInputText(draft);
            }
            return true;
        }

        private void SetInputText(string text) {
            _inputBox.Text = text == null ? String.Empty : text;
            _inputBox.SelectionStart = _inputBox.TextLength;
            _inputBox.SelectionLength = 0;
        }

        private void AddHistory(string text) {
            if (String.IsNullOrEmpty(text))
                return;
            if (_history.Count > 0 && _history[_history.Count - 1] == text)
                return;

            _history.Add(text);
            if (_history.Count > HISTORY_LIMIT)
                _history.RemoveAt(0);
        }

        private void SendInteractive() {
            string originalText = _inputBox.Text;
            string text = originalText;
            if (text.Length == 0)
                return;

            ITerminalSession session = GetActiveSession();
            if (session == null)
                return;

            text = text.TrimEnd('\r', '\n');
            if (text.Length > 0) {
                string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                foreach (string line in lines) {
                    if (line.Length > 0)
                        SendTo(session, line);
                    try {
                        session.TerminalTransmission.SendLineBreak();
                    }
                    catch (Exception) {
                        break;
                    }
                }
            }

            if (text.Length > 0)
                AddHistory(originalText);
            _historyIndex = -1;
            _draft = String.Empty;

            _inputBox.Clear();
            _inputBox.Focus();
        }

        private void SendButtonText(string text) {
            List<SendSegment> segments = QuickButtonStringParser.Parse(text);
            if (segments.Count == 0)
                return;

            ITerminalSession session = GetActiveSession();
            if (session == null)
                return;

            StopSending();
            _sequenceSession = session;
            _pendingSegments = new Queue<SendSegment>(segments);
            _sendTimer.Interval = 1;
            _sendTimer.Start();
        }

        private void OnSendTimerTick(object sender, EventArgs e) {
            _sendTimer.Stop();

            if (_pendingSegments == null)
                return;

            while (_pendingSegments.Count > 0) {
                SendSegment segment = _pendingSegments.Dequeue();
                if (segment.IsDelay) {
                    _sendTimer.Interval = Math.Max(1, segment.DelayMs);
                    _sendTimer.Start();
                    return;
                }
                SendTo(_sequenceSession, segment.Text);
            }

            _pendingSegments = null;
            _sequenceSession = null;
        }

        /// <summary>
        /// 停止正在进行的延时发送序列。
        /// </summary>
        public void StopSending() {
            if (_sendTimer != null)
                _sendTimer.Stop();
            _pendingSegments = null;
            _sequenceSession = null;
        }

        private ITerminalSession GetActiveSession() {
            IPoderosaDocument document = null;

            try {
                document = _window.DocumentTabFeature.ActiveDocument;
            }
            catch (Exception) {
                document = null;
            }

            if (document == null) {
                IContentReplaceableView view = _window.LastActivatedView;
                if (view != null)
                    document = view.Document;
            }

            if (document == null)
                return null;

            ISession session = document.OwnerSession;
            if (session == null)
                return null;

            ITerminalSession terminalSession = (ITerminalSession)session.GetAdapter(typeof(ITerminalSession));
            if (terminalSession == null)
                return null;

            if (terminalSession.TerminalConnection == null || terminalSession.TerminalConnection.IsClosed)
                return null;

            return terminalSession;
        }

        private static void SendTo(ITerminalSession session, string text) {
            if (session == null || String.IsNullOrEmpty(text))
                return;

            try {
                if (session.TerminalConnection != null && !session.TerminalConnection.IsClosed)
                    session.TerminalTransmission.SendString(text.ToCharArray());
            }
            catch (Exception) {
                // 会话已断开时忽略发送失败
            }
        }
    }
}
