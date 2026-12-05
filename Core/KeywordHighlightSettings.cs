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
using System.Text;
using System.Xml;

namespace Poderosa.Document {

    /// <summary>
    /// 关键字高亮的一条匹配规则。
    /// </summary>
    public class HighlightRule {
        public string Pattern;
        public Color ForeColor;
        public Color BackColor;

        public HighlightRule() {
            Pattern = String.Empty;
            ForeColor = Color.White;
            BackColor = Color.DarkRed;
        }

        public HighlightRule(string pattern, Color foreColor, Color backColor) {
            Pattern = pattern;
            ForeColor = foreColor;
            BackColor = backColor;
        }

        public HighlightRule Clone() {
            return new HighlightRule(Pattern, ForeColor, BackColor);
        }
    }

    /// <summary>
    /// 一组关键字高亮规则。
    /// </summary>
    public class HighlightScheme {
        public string Name;
        public List<HighlightRule> Rules;

        public HighlightScheme() {
            Name = String.Empty;
            Rules = new List<HighlightRule>();
        }

        public HighlightScheme(string name) {
            Name = name;
            Rules = new List<HighlightRule>();
        }

        public HighlightScheme Clone() {
            HighlightScheme copy = new HighlightScheme(Name);
            foreach (HighlightRule rule in Rules)
                copy.Rules.Add(rule.Clone());
            return copy;
        }
    }

    /// <summary>
    /// 关键字高亮的整体配置。保存于用户配置文件目录下的 KeywordHighlight.xml。
    /// </summary>
    public class KeywordHighlightSettings {
        public bool Enabled;
        public string CurrentScheme;
        public List<HighlightScheme> Schemes;

        public KeywordHighlightSettings() {
            Enabled = false;
            CurrentScheme = String.Empty;
            Schemes = new List<HighlightScheme>();
        }

        public static KeywordHighlightSettings CreateDefault() {
            KeywordHighlightSettings settings = new KeywordHighlightSettings();

            HighlightScheme scheme = new HighlightScheme("默认方案");
            scheme.Rules.Add(new HighlightRule(
                @"(?i)\b(error|failed|failure|错误|失败)\b", Color.White, Color.FromArgb(139, 0, 0)));
            scheme.Rules.Add(new HighlightRule(
                @"(?i)\b(warning|warn|警告)\b", Color.Black, Color.Gold));
            scheme.Rules.Add(new HighlightRule(
                @"(?i)\b(success|succeeded|成功)\b", Color.White, Color.FromArgb(0, 100, 0)));
            settings.Schemes.Add(scheme);

            settings.CurrentScheme = scheme.Name;
            settings.Enabled = false;
            return settings;
        }

        /// <summary>
        /// 读取配置。文件不存在或损坏时返回默认配置。
        /// </summary>
        public static KeywordHighlightSettings Load(string path) {
            try {
                if (File.Exists(path)) {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(path);

                    XmlElement root = doc.DocumentElement;
                    if (root != null && root.Name == "KeywordHighlight") {
                        KeywordHighlightSettings loaded = new KeywordHighlightSettings();
                        loaded.Enabled = String.Equals(root.GetAttribute("enabled"), "true", StringComparison.OrdinalIgnoreCase);
                        loaded.CurrentScheme = root.GetAttribute("current");

                        foreach (XmlNode node in root.ChildNodes) {
                            XmlElement schemeElement = node as XmlElement;
                            if (schemeElement == null || schemeElement.Name != "Scheme")
                                continue;

                            HighlightScheme scheme = new HighlightScheme(schemeElement.GetAttribute("name"));
                            foreach (XmlNode ruleNode in schemeElement.ChildNodes) {
                                XmlElement ruleElement = ruleNode as XmlElement;
                                if (ruleElement == null || ruleElement.Name != "Rule")
                                    continue;

                                HighlightRule rule = new HighlightRule();
                                rule.Pattern = ruleElement.GetAttribute("pattern");
                                rule.ForeColor = ParseColor(ruleElement.GetAttribute("fore"), Color.White);
                                rule.BackColor = ParseColor(ruleElement.GetAttribute("back"), Color.DarkRed);
                                scheme.Rules.Add(rule);
                            }
                            loaded.Schemes.Add(scheme);
                        }

                        loaded.Sanitize();
                        return loaded;
                    }
                }
            }
            catch (Exception) {
                // 配置无法读取时使用默认值
            }
            return CreateDefault();
        }

        public void Save(string path) {
            try {
                string dir = Path.GetDirectoryName(path);
                if (!String.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                XmlDocument doc = new XmlDocument();
                XmlElement root = doc.CreateElement("KeywordHighlight");
                root.SetAttribute("enabled", Enabled ? "true" : "false");
                root.SetAttribute("current", CurrentScheme == null ? String.Empty : CurrentScheme);
                doc.AppendChild(root);

                foreach (HighlightScheme scheme in Schemes) {
                    XmlElement schemeElement = doc.CreateElement("Scheme");
                    schemeElement.SetAttribute("name", scheme.Name == null ? String.Empty : scheme.Name);
                    root.AppendChild(schemeElement);

                    foreach (HighlightRule rule in scheme.Rules) {
                        XmlElement ruleElement = doc.CreateElement("Rule");
                        ruleElement.SetAttribute("pattern", rule.Pattern == null ? String.Empty : rule.Pattern);
                        ruleElement.SetAttribute("fore", ToColorText(rule.ForeColor));
                        ruleElement.SetAttribute("back", ToColorText(rule.BackColor));
                        schemeElement.AppendChild(ruleElement);
                    }
                }

                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true;
                settings.Encoding = new UTF8Encoding(false);
                using (XmlWriter writer = XmlWriter.Create(path, settings)) {
                    doc.Save(writer);
                }
            }
            catch (Exception) {
                // 保存失败时忽略，避免影响用户操作
            }
        }

        public void Sanitize() {
            if (Schemes == null)
                Schemes = new List<HighlightScheme>();

            for (int i = Schemes.Count - 1; i >= 0; i--) {
                HighlightScheme scheme = Schemes[i];
                if (scheme == null) {
                    Schemes.RemoveAt(i);
                    continue;
                }
                if (scheme.Rules == null)
                    scheme.Rules = new List<HighlightRule>();
                if (String.IsNullOrEmpty(scheme.Name))
                    scheme.Name = "方案" + (i + 1);

                for (int j = scheme.Rules.Count - 1; j >= 0; j--) {
                    if (scheme.Rules[j] == null)
                        scheme.Rules.RemoveAt(j);
                }
            }

            if (Schemes.Count == 0)
                Schemes.Add(new HighlightScheme("默认方案"));

            if (FindScheme(CurrentScheme) == null)
                CurrentScheme = Schemes[0].Name;
        }

        public HighlightScheme FindScheme(string name) {
            if (name == null)
                return null;
            foreach (HighlightScheme scheme in Schemes) {
                if (scheme.Name == name)
                    return scheme;
            }
            return null;
        }

        public KeywordHighlightSettings Clone() {
            KeywordHighlightSettings copy = new KeywordHighlightSettings();
            copy.Enabled = Enabled;
            copy.CurrentScheme = CurrentScheme;
            foreach (HighlightScheme scheme in Schemes)
                copy.Schemes.Add(scheme.Clone());
            return copy;
        }

        private static string ToColorText(Color color) {
            return String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        private static Color ParseColor(string text, Color defaultColor) {
            if (String.IsNullOrEmpty(text))
                return defaultColor;

            try {
                if (text.StartsWith("#") && text.Length == 7) {
                    int r = Convert.ToInt32(text.Substring(1, 2), 16);
                    int g = Convert.ToInt32(text.Substring(3, 2), 16);
                    int b = Convert.ToInt32(text.Substring(5, 2), 16);
                    return Color.FromArgb(r, g, b);
                }
                return ColorTranslator.FromHtml(text);
            }
            catch (Exception) {
                return defaultColor;
            }
        }
    }
}
