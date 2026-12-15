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
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml;

using Poderosa.Plugins;
using Poderosa.Document;
using Poderosa.View;

namespace Poderosa.Forms {

    /// <summary>
    /// 应用程序配色方案的管理与持久化。
    /// 配置保存于用户配置文件目录下的 Appearance.xml。
    /// </summary>
    internal static class AppearanceSettings {

        private const string CONFIG_FILE_NAME = "Appearance.xml";

        private static bool _loaded;
        private static ThemeKind _theme = ThemeKind.Light;

        public static ThemeKind CurrentTheme {
            get {
                EnsureLoaded();
                return _theme;
            }
        }

        /// <summary>
        /// 取得用户配置文件目录。无法取得时返回应用程序数据目录下的 Poderosa 目录。
        /// </summary>
        internal static string GetProfileHomeDirectory() {
            try {
                IPoderosaApplication app = (IPoderosaApplication)WindowManagerPlugin.Instance.PoderosaWorld.GetAdapter(typeof(IPoderosaApplication));
                if (app != null && !String.IsNullOrEmpty(app.ProfileHomeDirectory))
                    return app.ProfileHomeDirectory;
            }
            catch (Exception) {
            }

            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Profile");
            try {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                return dir;
            }
            catch (Exception) {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Poderosa");
            }
        }

        private static string ConfigPath {
            get {
                return Path.Combine(GetProfileHomeDirectory(), CONFIG_FILE_NAME);
            }
        }

        private static void EnsureLoaded() {
            if (_loaded)
                return;

            _loaded = true;
            _theme = ThemeKind.Light;

            try {
                string path = ConfigPath;
                if (File.Exists(path)) {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(path);
                    XmlElement root = doc.DocumentElement;
                    if (root != null && root.Name == "Appearance") {
                        string value = root.GetAttribute("theme");
                        try {
                            _theme = (ThemeKind)Enum.Parse(typeof(ThemeKind), value, true);
                        }
                        catch (Exception) {
                            _theme = ThemeKind.Light;
                        }
                    }
                }
            }
            catch (Exception) {
                _theme = ThemeKind.Light;
            }

            ThemePalette.Current = ThemePalette.Get(_theme);
        }

        private static void Save() {
            try {
                string path = ConfigPath;
                string dir = Path.GetDirectoryName(path);
                if (!String.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                XmlDocument doc = new XmlDocument();
                XmlElement root = doc.CreateElement("Appearance");
                root.SetAttribute("theme", _theme.ToString());
                doc.AppendChild(root);

                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true;
                settings.Encoding = new System.Text.UTF8Encoding(false);
                using (XmlWriter writer = XmlWriter.Create(path, settings)) {
                    doc.Save(writer);
                }
            }
            catch (Exception) {
                // 保存失败时忽略，避免影响用户操作
            }
        }

        /// <summary>
        /// 切换应用程序配色方案，并应用到所有已打开的窗口。
        /// </summary>
        public static void SetTheme(ThemeKind kind) {
            EnsureLoaded();
            _theme = kind;
            Save();

            // 触发配色更新通知（终端等组件据此更新默认绘制参数）
            ThemePalette.Current = ThemePalette.Get(kind);

            foreach (IPoderosaMainWindow window in WindowManagerPlugin.Instance.MainWindows) {
                ApplyToWindow(window);
            }

            // 同时更新当前已打开的对话框
            foreach (Form form in Application.OpenForms) {
                try {
                    ApplyToForm(form);
                }
                catch (Exception) {
                }
            }
        }

        /// <summary>
        /// 将当前配色方案应用到指定窗口。
        /// </summary>
        public static void ApplyToWindow(IPoderosaMainWindow window) {
            if (window == null)
                return;

            try {
                EnsureLoaded();
                ApplyToForm(window.AsForm());
            }
            catch (Exception) {
            }
        }

        /// <summary>
        /// 将当前配色方案应用到指定窗体。
        /// </summary>
        public static void ApplyToForm(Form form) {
            if (form == null)
                return;

            ThemePalette palette = ThemePalette.Current;
            form.BackColor = palette.WindowBackColor;
            form.ForeColor = palette.ControlForeColor;

            try {
                ToolStripManager.Renderer = CreateRenderer(palette);
            }
            catch (Exception) {
            }

            ApplyToControl(form, palette);
            form.Invalidate(true);
        }

        private static void ApplyToControl(Control control, ThemePalette palette) {
            // 终端视图自行根据 RenderProfile 绘制背景，不要覆盖
            if (control is CharacterDocumentViewer)
                return;
            if (control is TabBarTable || control is TabBar)
                return;

            try {
                ToolStrip toolStrip = control as ToolStrip;
                if (toolStrip != null) {
                    toolStrip.BackColor = palette.MenuBackColor;
                    toolStrip.ForeColor = palette.MenuForeColor;
                    toolStrip.Renderer = CreateRenderer(palette);
                    ApplyToToolStripItems(toolStrip.Items, palette);
                }
                else if (control is DataGridView) {
                    DataGridView grid = (DataGridView)control;
                    grid.BackgroundColor = palette.ControlBackColor;
                    grid.ForeColor = palette.ControlForeColor;
                    grid.GridColor = palette.BorderColor;
                    grid.EnableHeadersVisualStyles = false;
                    grid.DefaultCellStyle.BackColor = palette.InputBackColor;
                    grid.DefaultCellStyle.ForeColor = palette.InputForeColor;
                    grid.DefaultCellStyle.SelectionBackColor = palette.MenuSelectionColor;
                    grid.DefaultCellStyle.SelectionForeColor = Color.White;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = palette.ControlBackColor;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = palette.ControlForeColor;
                }
                else if (control is TextBoxBase || control is ListBox || control is ComboBox) {
                    control.BackColor = palette.InputBackColor;
                    control.ForeColor = palette.InputForeColor;
                }
                else if (control is ButtonBase) {
                    ButtonBase button = (ButtonBase)control;
                    button.ForeColor = palette.ControlForeColor;
                    button.BackColor = palette.ControlBackColor;

                    Button standardButton = button as Button;
                    if (standardButton != null) {
                        // 浅色方案恢复正常视觉样式，避免深色/灰色方案的背景色残留
                        standardButton.UseVisualStyleBackColor = (palette.Kind == ThemeKind.Light);
                    }
                }
                else if (control is Form) {
                    control.BackColor = palette.WindowBackColor;
                    control.ForeColor = palette.ControlForeColor;
                }
                else {
                    control.BackColor = palette.ControlBackColor;
                    control.ForeColor = palette.ControlForeColor;
                }
            }
            catch (Exception) {
                // 个别控件的属性设置失败时继续处理其他控件
            }

            foreach (Control child in control.Controls) {
                ApplyToControl(child, palette);
            }
        }

        private static void ApplyToToolStripItems(ToolStripItemCollection items, ThemePalette palette) {
            foreach (ToolStripItem item in items) {
                item.ForeColor = palette.MenuForeColor;
                item.BackColor = palette.MenuBackColor;
                ToolStripDropDownItem dropDownItem = item as ToolStripDropDownItem;
                if (dropDownItem != null) {
                    dropDownItem.DropDown.BackColor = palette.MenuBackColor;
                    dropDownItem.DropDown.ForeColor = palette.MenuForeColor;
                    ApplyToToolStripItems(dropDownItem.DropDownItems, palette);
                }
            }
        }

        private static ToolStripRenderer CreateRenderer(ThemePalette palette) {
            if (palette.WindowBackColor == SystemColors.Control)
                return new ToolStripProfessionalRenderer();
            return new ToolStripProfessionalRenderer(new ThemeColorTable(palette));
        }

        /// <summary>
        /// 让当前所有主窗口重绘。
        /// </summary>
        public static void InvalidateAllWindows() {
            try {
                foreach (IPoderosaMainWindow window in WindowManagerPlugin.Instance.MainWindows) {
                    Form form = window.AsForm();
                    if (form != null)
                        form.Invalidate(true);
                }
            }
            catch (Exception) {
            }
        }

        private class ThemeColorTable : ProfessionalColorTable {
            private readonly ThemePalette _palette;

            public ThemeColorTable(ThemePalette palette) {
                _palette = palette;
            }

            public override Color ToolStripGradientBegin {
                get { return _palette.MenuBackColor; }
            }
            public override Color ToolStripGradientMiddle {
                get { return _palette.MenuBackColor; }
            }
            public override Color ToolStripGradientEnd {
                get { return _palette.MenuBackColor; }
            }
            public override Color MenuStripGradientBegin {
                get { return _palette.MenuBackColor; }
            }
            public override Color MenuStripGradientEnd {
                get { return _palette.MenuBackColor; }
            }
            public override Color MenuItemSelected {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemSelectedGradientBegin {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemSelectedGradientEnd {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemPressedGradientBegin {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemPressedGradientMiddle {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemPressedGradientEnd {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color MenuItemBorder {
                get { return _palette.BorderColor; }
            }
            public override Color MenuBorder {
                get { return _palette.BorderColor; }
            }
            public override Color ToolStripDropDownBackground {
                get { return _palette.MenuBackColor; }
            }
            public override Color ImageMarginGradientBegin {
                get { return _palette.ControlBackColor; }
            }
            public override Color ImageMarginGradientMiddle {
                get { return _palette.ControlBackColor; }
            }
            public override Color ImageMarginGradientEnd {
                get { return _palette.ControlBackColor; }
            }
            public override Color SeparatorDark {
                get { return _palette.BorderColor; }
            }
            public override Color SeparatorLight {
                get { return _palette.BorderColor; }
            }
            public override Color ToolStripBorder {
                get { return _palette.BorderColor; }
            }
            public override Color StatusStripGradientBegin {
                get { return _palette.MenuBackColor; }
            }
            public override Color StatusStripGradientEnd {
                get { return _palette.MenuBackColor; }
            }
            public override Color ButtonSelectedHighlight {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color ButtonSelectedHighlightBorder {
                get { return _palette.BorderColor; }
            }
            public override Color ButtonSelectedGradientBegin {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color ButtonSelectedGradientMiddle {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color ButtonSelectedGradientEnd {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color GripDark {
                get { return _palette.BorderColor; }
            }
            public override Color GripLight {
                get { return _palette.ControlForeColor; }
            }
            public override Color CheckBackground {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color CheckSelectedBackground {
                get { return _palette.MenuSelectionColor; }
            }
            public override Color CheckPressedBackground {
                get { return _palette.MenuSelectionColor; }
            }
        }
    }
}
