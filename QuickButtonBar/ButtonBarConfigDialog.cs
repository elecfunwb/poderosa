using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Poderosa.QuickButtonBar {
    /// <summary>
    /// 快捷按钮的方案与按钮配置对话框。
    /// </summary>
    internal class ButtonBarConfigDialog : Form {
        private QuickButtonSettings _working;
        private string _displayedScheme;

        private ComboBox _schemeCombo;
        private DataGridView _grid;
        private bool _updating;

        public ButtonBarConfigDialog(QuickButtonSettings source) {
            _working = source.Clone();
            _working.Sanitize();

            BuildUi();
            LoadSchemeList(_working.CurrentScheme);
        }

        public QuickButtonSettings Result {
            get {
                return _working;
            }
        }

        private void BuildUi() {
            this.Text = "配置快捷按钮栏";
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(700, 460);
            this.MinimumSize = new Size(560, 360);

            // 表格
            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.MultiSelect = false;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;

            DataGridViewTextBoxColumn labelColumn = new DataGridViewTextBoxColumn();
            labelColumn.HeaderText = "按钮名称";
            labelColumn.Name = "label";
            labelColumn.FillWeight = 30;
            _grid.Columns.Add(labelColumn);

            DataGridViewTextBoxColumn textColumn = new DataGridViewTextBoxColumn();
            textColumn.HeaderText = "发送内容";
            textColumn.Name = "text";
            textColumn.FillWeight = 70;
            _grid.Columns.Add(textColumn);

            // 顶部方案栏
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 40;

            FlowLayoutPanel topFlow = new FlowLayoutPanel();
            topFlow.Dock = DockStyle.Fill;
            topFlow.FlowDirection = FlowDirection.LeftToRight;
            topFlow.WrapContents = false;
            topFlow.Padding = new Padding(8, 0, 0, 0);

            Label schemeLabel = new Label();
            schemeLabel.Text = "方案:";
            schemeLabel.AutoSize = true;
            schemeLabel.Margin = new Padding(0, 13, 4, 0);

            _schemeCombo = new ComboBox();
            _schemeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _schemeCombo.Width = 180;
            _schemeCombo.Margin = new Padding(0, 9, 8, 0);
            _schemeCombo.SelectedIndexChanged += new EventHandler(OnSchemeSelectionChanged);

            Button addSchemeButton = CreateSmallButton("新建", new EventHandler(OnAddScheme));
            Button renameSchemeButton = CreateSmallButton("重命名", new EventHandler(OnRenameScheme));
            Button deleteSchemeButton = CreateSmallButton("删除", new EventHandler(OnDeleteScheme));

            topFlow.Controls.Add(schemeLabel);
            topFlow.Controls.Add(_schemeCombo);
            topFlow.Controls.Add(addSchemeButton);
            topFlow.Controls.Add(renameSchemeButton);
            topFlow.Controls.Add(deleteSchemeButton);
            topPanel.Controls.Add(topFlow);

            // 底部按钮与提示
            Panel bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 72;

            Label hintLabel = new Label();
            hintLabel.Dock = DockStyle.Top;
            hintLabel.Height = 40;
            hintLabel.Text = "转义字符：\\p 延时1秒　\\r 回车　\\n 换行　\\t Tab　\\\\ 反斜杠\r\n按钮内容会直接发送到当前会话。";
            hintLabel.ForeColor = SystemColors.GrayText;
            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
            hintLabel.Padding = new Padding(8, 0, 0, 0);

            FlowLayoutPanel buttonFlow = new FlowLayoutPanel();
            buttonFlow.Dock = DockStyle.Bottom;
            buttonFlow.Height = 32;
            buttonFlow.FlowDirection = FlowDirection.RightToLeft;
            buttonFlow.Padding = new Padding(0, 2, 8, 0);

            Button okButton = new Button();
            okButton.Text = "确定";
            okButton.Width = 78;
            okButton.Height = 26;
            okButton.Click += new EventHandler(OnOk);

            Button cancelButton = new Button();
            cancelButton.Text = "取消";
            cancelButton.Width = 78;
            cancelButton.Height = 26;
            cancelButton.DialogResult = DialogResult.Cancel;

            buttonFlow.Controls.Add(cancelButton);
            buttonFlow.Controls.Add(okButton);

            bottomPanel.Controls.Add(buttonFlow);
            bottomPanel.Controls.Add(hintLabel);

            this.AcceptButton = okButton;
            this.CancelButton = cancelButton;

            this.Controls.Add(_grid);
            this.Controls.Add(topPanel);
            this.Controls.Add(bottomPanel);

            // 按钮操作区放在表格右侧
            Panel sidePanel = new Panel();
            sidePanel.Dock = DockStyle.Right;
            sidePanel.Width = 92;

            FlowLayoutPanel sideFlow = new FlowLayoutPanel();
            sideFlow.Dock = DockStyle.Fill;
            sideFlow.FlowDirection = FlowDirection.TopDown;
            sideFlow.WrapContents = false;
            sideFlow.Padding = new Padding(6, 6, 0, 0);

            sideFlow.Controls.Add(CreateSideButton("添加按钮", new EventHandler(OnAddButton)));
            sideFlow.Controls.Add(CreateSideButton("删除按钮", new EventHandler(OnDeleteButton)));
            sideFlow.Controls.Add(CreateSideButton("上移", new EventHandler(OnMoveUp)));
            sideFlow.Controls.Add(CreateSideButton("下移", new EventHandler(OnMoveDown)));

            sidePanel.Controls.Add(sideFlow);
            this.Controls.Add(sidePanel);
            sidePanel.BringToFront();
        }

        private static Button CreateSmallButton(string text, EventHandler handler) {
            Button button = new Button();
            button.Text = text;
            button.Width = 64;
            button.Height = 24;
            button.Margin = new Padding(0, 9, 4, 0);
            button.Click += handler;
            return button;
        }

        private static Button CreateSideButton(string text, EventHandler handler) {
            Button button = new Button();
            button.Text = text;
            button.Width = 80;
            button.Height = 26;
            button.Margin = new Padding(0, 0, 0, 6);
            button.Click += handler;
            return button;
        }

        private void LoadSchemeList(string selectName) {
            _updating = true;
            try {
                _schemeCombo.Items.Clear();
                foreach (QuickButtonScheme scheme in _working.Schemes)
                    _schemeCombo.Items.Add(scheme.Name);

                if (selectName != null && _schemeCombo.Items.Contains(selectName))
                    _schemeCombo.SelectedItem = selectName;
                else if (_schemeCombo.Items.Count > 0)
                    _schemeCombo.SelectedIndex = 0;
            }
            finally {
                _updating = false;
            }

            _displayedScheme = _schemeCombo.SelectedItem as string;
            _working.CurrentScheme = _displayedScheme;
            FillGrid();
        }

        private void OnSchemeSelectionChanged(object sender, EventArgs e) {
            if (_updating)
                return;

            CommitGrid();

            _displayedScheme = _schemeCombo.SelectedItem as string;
            _working.CurrentScheme = _displayedScheme;
            FillGrid();
        }

        private void FillGrid() {
            _updating = true;
            try {
                _grid.Rows.Clear();
                QuickButtonScheme scheme = _working.FindScheme(_displayedScheme);
                if (scheme != null) {
                    foreach (QuickButtonItem item in scheme.Buttons)
                        _grid.Rows.Add(item.Label, item.Text);
                }
            }
            finally {
                _updating = false;
            }
        }

        private void CommitGrid() {
            if (_updating)
                return;

            _grid.EndEdit();

            QuickButtonScheme scheme = _working.FindScheme(_displayedScheme);
            if (scheme == null)
                return;

            List<QuickButtonItem> items = new List<QuickButtonItem>();
            foreach (DataGridViewRow row in _grid.Rows) {
                if (row.IsNewRow)
                    continue;

                string label = Convert.ToString(row.Cells[0].Value);
                string text = Convert.ToString(row.Cells[1].Value);
                if (String.IsNullOrEmpty(label) && String.IsNullOrEmpty(text))
                    continue;

                items.Add(new QuickButtonItem(label == null ? String.Empty : label, text == null ? String.Empty : text));
            }
            scheme.Buttons = items;
        }

        private void OnAddButton(object sender, EventArgs e) {
            _grid.Rows.Add("新按钮", "");
            int index = _grid.Rows.Count - 1;
            _grid.CurrentCell = _grid.Rows[index].Cells[0];
            _grid.BeginEdit(true);
        }

        private void OnDeleteButton(object sender, EventArgs e) {
            if (_grid.CurrentRow == null)
                return;
            _grid.Rows.Remove(_grid.CurrentRow);
        }

        private void OnMoveUp(object sender, EventArgs e) {
            MoveCurrentRow(-1);
        }

        private void OnMoveDown(object sender, EventArgs e) {
            MoveCurrentRow(1);
        }

        private void MoveCurrentRow(int offset) {
            if (_grid.CurrentRow == null)
                return;

            int index = _grid.CurrentRow.Index;
            int target = index + offset;
            if (target < 0 || target >= _grid.Rows.Count)
                return;

            _grid.EndEdit();
            object[] values = new object[] {
                _grid.Rows[index].Cells[0].Value,
                _grid.Rows[index].Cells[1].Value
            };

            _grid.Rows.RemoveAt(index);
            _grid.Rows.Insert(target, values);
            _grid.CurrentCell = _grid.Rows[target].Cells[0];
        }

        private void OnAddScheme(object sender, EventArgs e) {
            string name = TextPromptDialog.Show(this, "新建方案", "请输入方案名称：", "方案" + (_working.Schemes.Count + 1));
            if (name == null)
                return;

            name = name.Trim();
            if (name.Length == 0)
                return;
            if (_working.FindScheme(name) != null) {
                MessageBox.Show(this, "已存在同名方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CommitGrid();
            _working.Schemes.Add(new QuickButtonScheme(name));
            LoadSchemeList(name);
        }

        private void OnRenameScheme(object sender, EventArgs e) {
            if (_displayedScheme == null)
                return;

            string name = TextPromptDialog.Show(this, "重命名方案", "请输入新的方案名称：", _displayedScheme);
            if (name == null)
                return;

            name = name.Trim();
            if (name.Length == 0)
                return;
            if (name == _displayedScheme)
                return;
            if (_working.FindScheme(name) != null) {
                MessageBox.Show(this, "已存在同名方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CommitGrid();
            QuickButtonScheme scheme = _working.FindScheme(_displayedScheme);
            if (scheme == null)
                return;

            scheme.Name = name;
            _working.CurrentScheme = name;
            LoadSchemeList(name);
        }

        private void OnDeleteScheme(object sender, EventArgs e) {
            if (_displayedScheme == null)
                return;
            if (_working.Schemes.Count <= 1) {
                MessageBox.Show(this, "至少需要保留一个方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(this, "确定要删除方案“" + _displayedScheme + "”吗？", "确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            QuickButtonScheme scheme = _working.FindScheme(_displayedScheme);
            if (scheme == null)
                return;

            _working.Schemes.Remove(scheme);
            LoadSchemeList(_working.Schemes[0].Name);
        }

        private void OnOk(object sender, EventArgs e) {
            CommitGrid();

            if (_working.Schemes.Count == 0) {
                MessageBox.Show(this, "至少需要保留一个方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            for (int i = 0; i < _working.Schemes.Count; i++) {
                string name = _working.Schemes[i].Name;
                if (String.IsNullOrEmpty(name) || name.Trim().Length == 0) {
                    MessageBox.Show(this, "方案名称不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                for (int j = i + 1; j < _working.Schemes.Count; j++) {
                    if (_working.Schemes[j].Name == name) {
                        MessageBox.Show(this, "存在重复的方案名称：" + name, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }

            _working.CurrentScheme = _displayedScheme;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    /// <summary>
    /// 简单的单行文本输入对话框。
    /// </summary>
    internal class TextPromptDialog : Form {
        private TextBox _textBox;

        private TextPromptDialog(string title, string label, string initialValue) {
            this.Text = title;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(360, 120);

            Label caption = new Label();
            caption.Text = label;
            caption.AutoSize = false;
            caption.Left = 12;
            caption.Top = 14;
            caption.Width = 336;
            caption.Height = 20;

            _textBox = new TextBox();
            _textBox.Left = 12;
            _textBox.Top = 38;
            _textBox.Width = 336;
            _textBox.Text = initialValue == null ? String.Empty : initialValue;

            Button okButton = new Button();
            okButton.Text = "确定";
            okButton.Left = 190;
            okButton.Top = 74;
            okButton.Width = 78;
            okButton.Height = 26;
            okButton.DialogResult = DialogResult.OK;

            Button cancelButton = new Button();
            cancelButton.Text = "取消";
            cancelButton.Left = 274;
            cancelButton.Top = 74;
            cancelButton.Width = 78;
            cancelButton.Height = 26;
            cancelButton.DialogResult = DialogResult.Cancel;

            this.AcceptButton = okButton;
            this.CancelButton = cancelButton;

            this.Controls.Add(caption);
            this.Controls.Add(_textBox);
            this.Controls.Add(okButton);
            this.Controls.Add(cancelButton);
        }

        public static string Show(Form owner, string title, string label, string initialValue) {
            using (TextPromptDialog dialog = new TextPromptDialog(title, label, initialValue)) {
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                    return null;
                return dialog._textBox.Text;
            }
        }
    }
}
