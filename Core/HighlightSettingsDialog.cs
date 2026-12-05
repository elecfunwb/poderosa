// Copyright 2004-2017 The Poderosa Project.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

using Poderosa.Document;

namespace Poderosa.Forms {

    /// <summary>
    /// 关键字高亮方案的配置对话框。
    /// </summary>
    internal class HighlightSettingsDialog : Form {

        private readonly KeywordHighlightSettings _settings;

        private CheckBox _enabled;
        private ListBox _schemeList;
        private DataGridView _ruleGrid;

        private bool _updating;
        private HighlightScheme _currentScheme;

        public KeywordHighlightSettings Result {
            get {
                return _settings;
            }
        }

        public HighlightSettingsDialog(KeywordHighlightSettings settings) {
            _settings = (settings ?? KeywordHighlightSettings.CreateDefault()).Clone();
            _settings.Sanitize();

            InitializeDialog();
            ReloadSchemeList(_settings.CurrentScheme);
            AppearanceSettings.ApplyToForm(this);
        }

        private void InitializeDialog() {
            this.Text = "关键字高亮设置";
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(680, 460);
            this.ClientSize = new Size(740, 520);
            this.ShowInTaskbar = false;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            _enabled = new CheckBox();
            _enabled.Text = "启用关键字高亮";
            _enabled.Location = new Point(12, 12);
            _enabled.Size = new Size(200, 24);
            _enabled.Checked = _settings.Enabled;
            this.Controls.Add(_enabled);

            GroupBox schemeGroup = new GroupBox();
            schemeGroup.Text = "高亮方案";
            schemeGroup.Location = new Point(12, 42);
            schemeGroup.Size = new Size(200, 430);
            schemeGroup.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            this.Controls.Add(schemeGroup);

            _schemeList = new ListBox();
            _schemeList.Location = new Point(10, 22);
            _schemeList.Size = new Size(180, 340);
            _schemeList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _schemeList.SelectedIndexChanged += new EventHandler(OnSchemeSelected);
            schemeGroup.Controls.Add(_schemeList);

            Button newScheme = new Button();
            newScheme.Text = "新建";
            newScheme.Location = new Point(10, 375);
            newScheme.Size = new Size(54, 26);
            newScheme.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            newScheme.Click += new EventHandler(OnNewScheme);
            schemeGroup.Controls.Add(newScheme);

            Button renameScheme = new Button();
            renameScheme.Text = "重命名";
            renameScheme.Location = new Point(70, 375);
            renameScheme.Size = new Size(60, 26);
            renameScheme.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            renameScheme.Click += new EventHandler(OnRenameScheme);
            schemeGroup.Controls.Add(renameScheme);

            Button deleteScheme = new Button();
            deleteScheme.Text = "删除";
            deleteScheme.Location = new Point(136, 375);
            deleteScheme.Size = new Size(54, 26);
            deleteScheme.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            deleteScheme.Click += new EventHandler(OnDeleteScheme);
            schemeGroup.Controls.Add(deleteScheme);

            GroupBox ruleGroup = new GroupBox();
            ruleGroup.Text = "匹配规则（正则表达式）";
            ruleGroup.Location = new Point(222, 42);
            ruleGroup.Size = new Size(506, 430);
            ruleGroup.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.Controls.Add(ruleGroup);

            _ruleGrid = new DataGridView();
            _ruleGrid.Location = new Point(10, 22);
            _ruleGrid.Size = new Size(486, 340);
            _ruleGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _ruleGrid.AllowUserToAddRows = false;
            _ruleGrid.AllowUserToDeleteRows = false;
            _ruleGrid.AllowUserToResizeRows = false;
            _ruleGrid.RowHeadersVisible = false;
            _ruleGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _ruleGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _ruleGrid.MultiSelect = true;
            _ruleGrid.EditMode = DataGridViewEditMode.EditOnEnter;
            _ruleGrid.CellEndEdit += new DataGridViewCellEventHandler(OnRuleCellEndEdit);
            _ruleGrid.CellDoubleClick += new DataGridViewCellEventHandler(OnRuleCellDoubleClick);

            DataGridViewTextBoxColumn patternColumn = new DataGridViewTextBoxColumn();
            patternColumn.HeaderText = "正则表达式";
            patternColumn.Name = "pattern";
            patternColumn.FillWeight = 100f;
            _ruleGrid.Columns.Add(patternColumn);

            DataGridViewTextBoxColumn foreColumn = new DataGridViewTextBoxColumn();
            foreColumn.HeaderText = "文字颜色";
            foreColumn.Name = "fore";
            foreColumn.ReadOnly = true;
            foreColumn.FillWeight = 30f;
            _ruleGrid.Columns.Add(foreColumn);

            DataGridViewTextBoxColumn backColumn = new DataGridViewTextBoxColumn();
            backColumn.HeaderText = "背景色";
            backColumn.Name = "back";
            backColumn.ReadOnly = true;
            backColumn.FillWeight = 30f;
            _ruleGrid.Columns.Add(backColumn);

            ruleGroup.Controls.Add(_ruleGrid);

            Button addRule = new Button();
            addRule.Text = "添加规则";
            addRule.Location = new Point(10, 375);
            addRule.Size = new Size(84, 26);
            addRule.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            addRule.Click += new EventHandler(OnAddRule);
            ruleGroup.Controls.Add(addRule);

            Button deleteRule = new Button();
            deleteRule.Text = "删除规则";
            deleteRule.Location = new Point(102, 375);
            deleteRule.Size = new Size(84, 26);
            deleteRule.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            deleteRule.Click += new EventHandler(OnDeleteRule);
            ruleGroup.Controls.Add(deleteRule);

            Label hint = new Label();
            hint.Text = "双击颜色单元格可以修改颜色。";
            hint.Location = new Point(200, 381);
            hint.Size = new Size(290, 20);
            hint.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            ruleGroup.Controls.Add(hint);

            Button ok = new Button();
            ok.Text = "确定";
            ok.Location = new Point(546, 484);
            ok.Size = new Size(86, 26);
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            ok.DialogResult = DialogResult.None;
            ok.Click += new EventHandler(OnOk);
            this.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Location = new Point(640, 484);
            cancel.Size = new Size(86, 26);
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            cancel.DialogResult = DialogResult.Cancel;
            this.Controls.Add(cancel);

            this.AcceptButton = ok;
            this.CancelButton = cancel;
        }

        private void ReloadSchemeList(string selectName) {
            _updating = true;
            try {
                _schemeList.Items.Clear();
                foreach (HighlightScheme scheme in _settings.Schemes)
                    _schemeList.Items.Add(scheme.Name);

                int index = 0;
                for (int i = 0; i < _settings.Schemes.Count; i++) {
                    if (_settings.Schemes[i].Name == selectName) {
                        index = i;
                        break;
                    }
                }
                if (_schemeList.Items.Count > 0)
                    _schemeList.SelectedIndex = index;
            }
            finally {
                _updating = false;
            }

            LoadRules();
        }

        private void OnSchemeSelected(object sender, EventArgs e) {
            if (_updating)
                return;
            LoadRules();
        }

        private void LoadRules() {
            _ruleGrid.Rows.Clear();

            int index = _schemeList.SelectedIndex;
            _currentScheme = (index >= 0 && index < _settings.Schemes.Count) ? _settings.Schemes[index] : null;

            if (_currentScheme == null)
                return;

            foreach (HighlightRule rule in _currentScheme.Rules) {
                int row = _ruleGrid.Rows.Add(rule.Pattern, ToColorText(rule.ForeColor), ToColorText(rule.BackColor));
                _ruleGrid.Rows[row].Tag = rule;
            }
        }

        private void OnRuleCellEndEdit(object sender, DataGridViewCellEventArgs e) {
            if (e.RowIndex < 0 || e.ColumnIndex != 0)
                return;
            HighlightRule rule = _ruleGrid.Rows[e.RowIndex].Tag as HighlightRule;
            if (rule == null)
                return;
            object value = _ruleGrid.Rows[e.RowIndex].Cells[0].Value;
            rule.Pattern = value == null ? String.Empty : value.ToString();
        }

        private void OnRuleCellDoubleClick(object sender, DataGridViewCellEventArgs e) {
            if (e.RowIndex < 0 || (e.ColumnIndex != 1 && e.ColumnIndex != 2))
                return;

            HighlightRule rule = _ruleGrid.Rows[e.RowIndex].Tag as HighlightRule;
            if (rule == null)
                return;

            bool fore = e.ColumnIndex == 1;
            using (ColorDialog dialog = new ColorDialog()) {
                dialog.FullOpen = true;
                dialog.Color = fore ? rule.ForeColor : rule.BackColor;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                if (fore)
                    rule.ForeColor = dialog.Color;
                else
                    rule.BackColor = dialog.Color;

                _ruleGrid.Rows[e.RowIndex].Cells[1].Value = ToColorText(rule.ForeColor);
                _ruleGrid.Rows[e.RowIndex].Cells[2].Value = ToColorText(rule.BackColor);
            }
        }

        private void OnAddRule(object sender, EventArgs e) {
            if (_currentScheme == null)
                return;

            HighlightRule rule = new HighlightRule(String.Empty, Color.White, Color.DarkRed);
            _currentScheme.Rules.Add(rule);
            int row = _ruleGrid.Rows.Add(rule.Pattern, ToColorText(rule.ForeColor), ToColorText(rule.BackColor));
            _ruleGrid.Rows[row].Tag = rule;
            _ruleGrid.CurrentCell = _ruleGrid.Rows[row].Cells[0];
            _ruleGrid.BeginEdit(true);
        }

        private void OnDeleteRule(object sender, EventArgs e) {
            if (_currentScheme == null)
                return;

            List<DataGridViewRow> rows = new List<DataGridViewRow>();
            foreach (DataGridViewRow row in _ruleGrid.SelectedRows)
                rows.Add(row);

            foreach (DataGridViewRow row in rows) {
                HighlightRule rule = row.Tag as HighlightRule;
                if (rule != null)
                    _currentScheme.Rules.Remove(rule);
                if (!row.IsNewRow)
                    _ruleGrid.Rows.Remove(row);
            }
        }

        private void OnNewScheme(object sender, EventArgs e) {
            string name = TextInputDialog.Show(this, "新建方案", "方案名称：", "方案" + (_settings.Schemes.Count + 1));
            if (name == null)
                return;

            name = name.Trim();
            if (name.Length == 0)
                return;
            if (NameExists(name, null)) {
                MessageBox.Show(this, "已存在同名方案。", "关键字高亮", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            HighlightScheme scheme = new HighlightScheme(name);
            _settings.Schemes.Add(scheme);
            ReloadSchemeList(name);
        }

        private void OnRenameScheme(object sender, EventArgs e) {
            if (_currentScheme == null)
                return;

            string name = TextInputDialog.Show(this, "重命名方案", "方案名称：", _currentScheme.Name);
            if (name == null)
                return;

            name = name.Trim();
            if (name.Length == 0)
                return;
            if (NameExists(name, _currentScheme)) {
                MessageBox.Show(this, "已存在同名方案。", "关键字高亮", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _currentScheme.Name = name;
            ReloadSchemeList(name);
        }

        private void OnDeleteScheme(object sender, EventArgs e) {
            if (_currentScheme == null)
                return;
            if (_settings.Schemes.Count <= 1) {
                MessageBox.Show(this, "至少需要保留一个方案。", "关键字高亮", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "确定要删除方案“" + _currentScheme.Name + "”吗？", "关键字高亮",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _settings.Schemes.Remove(_currentScheme);
            ReloadSchemeList(_settings.Schemes[0].Name);
        }

        private bool NameExists(string name, HighlightScheme except) {
            foreach (HighlightScheme scheme in _settings.Schemes) {
                if (scheme != except && scheme.Name == name)
                    return true;
            }
            return false;
        }

        private void OnOk(object sender, EventArgs e) {
            _ruleGrid.EndEdit();

            // 校验正则表达式
            foreach (HighlightScheme scheme in _settings.Schemes) {
                foreach (HighlightRule rule in scheme.Rules) {
                    if (String.IsNullOrEmpty(rule.Pattern))
                        continue;
                    try {
                        new Regex(rule.Pattern);
                    }
                    catch (Exception ex) {
                        MessageBox.Show(this,
                            "方案“" + scheme.Name + "”中的正则表达式无效：\r\n" + rule.Pattern + "\r\n\r\n" + ex.Message,
                            "关键字高亮", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }

            _settings.Enabled = _enabled.Checked;
            int index = _schemeList.SelectedIndex;
            if (index >= 0 && index < _settings.Schemes.Count)
                _settings.CurrentScheme = _settings.Schemes[index].Name;
            _settings.Sanitize();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private static string ToColorText(Color color) {
            return String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }
    }

    /// <summary>
    /// 简单的文本输入对话框。
    /// </summary>
    internal class TextInputDialog : Form {

        private TextBox _textBox;

        private TextInputDialog(string title, string prompt, string initialValue) {
            this.Text = title;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(340, 130);

            Label label = new Label();
            label.Text = prompt;
            label.Location = new Point(12, 15);
            label.Size = new Size(316, 20);
            this.Controls.Add(label);

            _textBox = new TextBox();
            _textBox.Location = new Point(12, 42);
            _textBox.Size = new Size(316, 23);
            _textBox.Text = initialValue ?? String.Empty;
            this.Controls.Add(_textBox);

            Button ok = new Button();
            ok.Text = "确定";
            ok.Location = new Point(148, 84);
            ok.Size = new Size(84, 26);
            ok.DialogResult = DialogResult.OK;
            this.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Location = new Point(244, 84);
            cancel.Size = new Size(84, 26);
            cancel.DialogResult = DialogResult.Cancel;
            this.Controls.Add(cancel);

            this.AcceptButton = ok;
            this.CancelButton = cancel;

            AppearanceSettings.ApplyToForm(this);
        }

        public static string Show(IWin32Window owner, string title, string prompt, string initialValue) {
            using (TextInputDialog dialog = new TextInputDialog(title, prompt, initialValue)) {
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                    return null;
                return dialog._textBox.Text;
            }
        }
    }
}
