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
using System.IO;
using System.Text.RegularExpressions;

using Poderosa.Forms;

namespace Poderosa.Document {

    /// <summary>
    /// 会话窗口关键字高亮的运行时管理。
    /// </summary>
    internal static class KeywordHighlightManager {

        private const string CONFIG_FILE_NAME = "KeywordHighlight.xml";

        private static bool _loaded;
        private static KeywordHighlightSettings _settings;
        private static List<CompiledRule> _compiled = new List<CompiledRule>();

        private class CompiledRule {
            public Regex Regex;
            public Color ForeColor;
            public Color BackColor;
        }

        private static string ConfigPath {
            get {
                return Path.Combine(AppearanceSettings.GetProfileHomeDirectory(), CONFIG_FILE_NAME);
            }
        }

        private static void EnsureLoaded() {
            if (_loaded)
                return;

            _loaded = true;
            _settings = KeywordHighlightSettings.Load(ConfigPath);
            CompileRules();
        }

        /// <summary>
        /// 当前配置的副本。
        /// </summary>
        public static KeywordHighlightSettings Settings {
            get {
                EnsureLoaded();
                return _settings;
            }
        }

        public static bool Enabled {
            get {
                EnsureLoaded();
                return _settings.Enabled;
            }
        }

        /// <summary>
        /// 保存并应用新的配置。
        /// </summary>
        public static void UpdateSettings(KeywordHighlightSettings settings) {
            if (settings == null)
                return;

            EnsureLoaded();
            _settings = settings.Clone();
            _settings.Sanitize();
            _settings.Save(ConfigPath);
            CompileRules();
            AppearanceSettings.InvalidateAllWindows();
        }

        public static void SetEnabled(bool enabled) {
            EnsureLoaded();
            if (_settings.Enabled == enabled)
                return;

            _settings.Enabled = enabled;
            _settings.Save(ConfigPath);
            AppearanceSettings.InvalidateAllWindows();
        }

        private static void CompileRules() {
            List<CompiledRule> compiled = new List<CompiledRule>();

            HighlightScheme scheme = _settings.FindScheme(_settings.CurrentScheme);
            if (scheme != null) {
                foreach (HighlightRule rule in scheme.Rules) {
                    if (rule == null || String.IsNullOrEmpty(rule.Pattern))
                        continue;

                    try {
                        CompiledRule c = new CompiledRule();
                        c.Regex = new Regex(rule.Pattern, RegexOptions.Compiled);
                        c.ForeColor = rule.ForeColor;
                        c.BackColor = rule.BackColor;
                        compiled.Add(c);
                    }
                    catch (Exception) {
                        // 无效的正则表达式将被忽略
                    }
                }
            }

            _compiled = compiled;
        }

        /// <summary>
        /// 对一行文本应用当前高亮规则。此方法只修改用于描画的临时行。
        /// </summary>
        public static void Apply(GLine line) {
            EnsureLoaded();

            if (!_settings.Enabled || line == null)
                return;

            List<CompiledRule> rules = _compiled;
            if (rules.Count == 0)
                return;

            string text = line.ToNormalString();
            if (String.IsNullOrEmpty(text))
                return;

            foreach (CompiledRule rule in rules) {
                try {
                    Match match = rule.Regex.Match(text);
                    int count = 0;
                    while (match.Success && count < 500) {
                        if (match.Length > 0)
                            line.ApplyHighlight(match.Index, match.Length, rule.ForeColor, rule.BackColor);
                        match = match.NextMatch();
                        count++;
                    }
                }
                catch (Exception) {
                    // 某个规则匹配失败时不影响其他规则
                }
            }
        }
    }
}
