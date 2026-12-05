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

namespace Poderosa.Forms {

    /// <summary>
    /// 应用程序配色方案的类型。
    /// </summary>
    public enum ThemeKind {
        Light,
        Dark,
        Gray,
    }

    /// <summary>
    /// 应用程序配色方案使用的颜色集合。
    /// </summary>
    public sealed class ThemePalette {

        public ThemeKind Kind;

        public Color WindowBackColor;
        public Color ControlBackColor;
        public Color ControlForeColor;
        public Color InputBackColor;
        public Color InputForeColor;
        public Color BorderColor;

        public Color MenuBackColor;
        public Color MenuForeColor;
        public Color MenuSelectionColor;

        public Color TabBarBackColor;
        public Color TabInactiveBackColor;
        public Color TabActiveBackColor;
        public Color TabInactiveGradientBegin;
        public Color TabInactiveGradientEnd;
        public Color TabTextColor;
        public Color TabActiveTextColor;
        public Color AccentColor;

        public Color TerminalForeColor;
        public Color TerminalBackColor;

        private static ThemePalette _current = CreateLight();

        /// <summary>
        /// 当前使用的配色方案。
        /// </summary>
        public static ThemePalette Current {
            get {
                return _current;
            }
            set {
                _current = value ?? CreateLight();
                EventHandler handler = CurrentChanged;
                if (handler != null)
                    handler(null, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 配色方案改变时通知订阅者。
        /// </summary>
        public static event EventHandler CurrentChanged;

        /// <summary>
        /// 取得指定类型的配色方案。
        /// </summary>
        public static ThemePalette Get(ThemeKind kind) {
            switch (kind) {
                case ThemeKind.Dark:
                    return CreateDark();
                case ThemeKind.Gray:
                    return CreateGray();
                default:
                    return CreateLight();
            }
        }

        private static ThemePalette CreateLight() {
            ThemePalette p = new ThemePalette();
            p.Kind = ThemeKind.Light;
            p.WindowBackColor = SystemColors.Control;
            p.ControlBackColor = SystemColors.Control;
            p.ControlForeColor = SystemColors.ControlText;
            p.InputBackColor = SystemColors.Window;
            p.InputForeColor = SystemColors.WindowText;
            p.BorderColor = SystemColors.ControlDark;

            p.MenuBackColor = SystemColors.Control;
            p.MenuForeColor = SystemColors.ControlText;
            p.MenuSelectionColor = SystemColors.Highlight;

            p.TabBarBackColor = SystemColors.Control;
            p.TabInactiveBackColor = SystemColors.Control;
            p.TabActiveBackColor = SystemColors.ControlLightLight;
            p.TabInactiveGradientBegin = SystemColors.ControlLightLight;
            p.TabInactiveGradientEnd = SystemColors.Control;
            p.TabTextColor = SystemColors.ControlText;
            p.TabActiveTextColor = SystemColors.ControlText;
            p.AccentColor = Color.Orange;

            p.TerminalForeColor = SystemColors.WindowText;
            p.TerminalBackColor = SystemColors.Window;
            return p;
        }

        private static ThemePalette CreateDark() {
            ThemePalette p = new ThemePalette();
            p.Kind = ThemeKind.Dark;
            p.WindowBackColor = Color.FromArgb(45, 45, 48);
            p.ControlBackColor = Color.FromArgb(63, 63, 70);
            p.ControlForeColor = Color.FromArgb(241, 241, 241);
            p.InputBackColor = Color.FromArgb(30, 30, 30);
            p.InputForeColor = Color.FromArgb(241, 241, 241);
            p.BorderColor = Color.FromArgb(85, 85, 85);

            p.MenuBackColor = Color.FromArgb(45, 45, 48);
            p.MenuForeColor = Color.FromArgb(241, 241, 241);
            p.MenuSelectionColor = Color.FromArgb(9, 71, 113);

            p.TabBarBackColor = Color.FromArgb(37, 37, 38);
            p.TabInactiveBackColor = Color.FromArgb(45, 45, 48);
            p.TabActiveBackColor = Color.FromArgb(30, 30, 30);
            p.TabInactiveGradientBegin = Color.FromArgb(62, 62, 66);
            p.TabInactiveGradientEnd = Color.FromArgb(45, 45, 48);
            p.TabTextColor = Color.FromArgb(176, 176, 176);
            p.TabActiveTextColor = Color.White;
            p.AccentColor = Color.FromArgb(0, 122, 204);

            p.TerminalForeColor = Color.FromArgb(220, 220, 220);
            p.TerminalBackColor = Color.FromArgb(30, 30, 30);
            return p;
        }

        private static ThemePalette CreateGray() {
            ThemePalette p = new ThemePalette();
            p.Kind = ThemeKind.Gray;
            p.WindowBackColor = Color.FromArgb(107, 107, 107);
            p.ControlBackColor = Color.FromArgb(127, 127, 127);
            p.ControlForeColor = Color.White;
            p.InputBackColor = Color.FromArgb(230, 230, 230);
            p.InputForeColor = Color.Black;
            p.BorderColor = Color.FromArgb(74, 74, 74);

            p.MenuBackColor = Color.FromArgb(90, 90, 90);
            p.MenuForeColor = Color.White;
            p.MenuSelectionColor = Color.FromArgb(62, 110, 158);

            p.TabBarBackColor = Color.FromArgb(107, 107, 107);
            p.TabInactiveBackColor = Color.FromArgb(127, 127, 127);
            p.TabActiveBackColor = Color.FromArgb(154, 154, 154);
            p.TabInactiveGradientBegin = Color.FromArgb(160, 160, 160);
            p.TabInactiveGradientEnd = Color.FromArgb(127, 127, 127);
            p.TabTextColor = Color.White;
            p.TabActiveTextColor = Color.Black;
            p.AccentColor = Color.FromArgb(255, 140, 0);

            p.TerminalForeColor = Color.Black;
            p.TerminalBackColor = Color.FromArgb(192, 192, 192);
            return p;
        }
    }
}
