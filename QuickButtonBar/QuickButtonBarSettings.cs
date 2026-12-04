using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace Poderosa.QuickButtonBar {
    /// <summary>
    /// 快捷按钮栏的整体配置。保存于用户配置文件目录下的 QuickButtonBar.xml。
    /// </summary>
    public class QuickButtonSettings {
        public string CurrentScheme = String.Empty;
        public List<QuickButtonScheme> Schemes = new List<QuickButtonScheme>();

        public static QuickButtonSettings CreateDefault() {
            QuickButtonSettings s = new QuickButtonSettings();

            QuickButtonScheme common = new QuickButtonScheme("常用命令");
            common.Buttons.Add(new QuickButtonItem("目录列表", "ls -l\\r"));
            common.Buttons.Add(new QuickButtonItem("磁盘使用", "df -h\\r"));
            common.Buttons.Add(new QuickButtonItem("查看时间", "date\\r"));
            common.Buttons.Add(new QuickButtonItem("清屏", "clear\\r"));
            s.Schemes.Add(common);

            QuickButtonScheme system = new QuickButtonScheme("系统操作");
            system.Buttons.Add(new QuickButtonItem("查看内存", "free -m\\r"));
            system.Buttons.Add(new QuickButtonItem("查看进程", "ps aux\\r"));
            system.Buttons.Add(new QuickButtonItem("延时示例", "echo start\\r\\pecho done\\r"));
            s.Schemes.Add(system);

            s.CurrentScheme = common.Name;
            return s;
        }

        /// <summary>
        /// 读取配置。文件不存在或损坏时返回默认配置。
        /// </summary>
        public static QuickButtonSettings Load(string path) {
            try {
                if (File.Exists(path)) {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(path);

                    XmlElement root = doc.DocumentElement;
                    if (root != null && root.Name == "QuickButtonBar") {
                        QuickButtonSettings loaded = new QuickButtonSettings();
                        loaded.CurrentScheme = root.GetAttribute("current");

                        foreach (XmlNode node in root.ChildNodes) {
                            XmlElement schemeElement = node as XmlElement;
                            if (schemeElement == null || schemeElement.Name != "Scheme")
                                continue;

                            QuickButtonScheme scheme = new QuickButtonScheme(schemeElement.GetAttribute("name"));
                            foreach (XmlNode buttonNode in schemeElement.ChildNodes) {
                                XmlElement buttonElement = buttonNode as XmlElement;
                                if (buttonElement == null || buttonElement.Name != "Button")
                                    continue;
                                scheme.Buttons.Add(new QuickButtonItem(
                                    buttonElement.GetAttribute("label"),
                                    buttonElement.GetAttribute("text")));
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
                XmlElement root = doc.CreateElement("QuickButtonBar");
                root.SetAttribute("current", CurrentScheme == null ? String.Empty : CurrentScheme);
                doc.AppendChild(root);

                foreach (QuickButtonScheme scheme in Schemes) {
                    XmlElement schemeElement = doc.CreateElement("Scheme");
                    schemeElement.SetAttribute("name", scheme.Name == null ? String.Empty : scheme.Name);
                    root.AppendChild(schemeElement);

                    foreach (QuickButtonItem button in scheme.Buttons) {
                        XmlElement buttonElement = doc.CreateElement("Button");
                        buttonElement.SetAttribute("label", button.Label == null ? String.Empty : button.Label);
                        buttonElement.SetAttribute("text", button.Text == null ? String.Empty : button.Text);
                        schemeElement.AppendChild(buttonElement);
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
                Schemes = new List<QuickButtonScheme>();

            for (int i = Schemes.Count - 1; i >= 0; i--) {
                QuickButtonScheme scheme = Schemes[i];
                if (scheme == null) {
                    Schemes.RemoveAt(i);
                    continue;
                }
                if (scheme.Buttons == null)
                    scheme.Buttons = new List<QuickButtonItem>();
                if (String.IsNullOrEmpty(scheme.Name))
                    scheme.Name = "方案" + (i + 1);
            }

            if (Schemes.Count == 0)
                Schemes.Add(new QuickButtonScheme("默认方案"));

            if (FindScheme(CurrentScheme) == null)
                CurrentScheme = Schemes[0].Name;
        }

        public QuickButtonScheme FindScheme(string name) {
            if (name == null)
                return null;
            foreach (QuickButtonScheme s in Schemes) {
                if (s.Name == name)
                    return s;
            }
            return null;
        }

        public QuickButtonSettings Clone() {
            QuickButtonSettings copy = new QuickButtonSettings();
            copy.CurrentScheme = CurrentScheme;
            foreach (QuickButtonScheme s in Schemes)
                copy.Schemes.Add(s.Clone());
            return copy;
        }
    }

    public class QuickButtonScheme {
        public string Name = String.Empty;
        public List<QuickButtonItem> Buttons = new List<QuickButtonItem>();

        public QuickButtonScheme() {
        }

        public QuickButtonScheme(string name) {
            Name = name;
        }

        public QuickButtonScheme Clone() {
            QuickButtonScheme copy = new QuickButtonScheme(Name);
            foreach (QuickButtonItem b in Buttons)
                copy.Buttons.Add(new QuickButtonItem(b.Label, b.Text));
            return copy;
        }
    }

    public class QuickButtonItem {
        public string Label = String.Empty;
        public string Text = String.Empty;

        public QuickButtonItem() {
        }

        public QuickButtonItem(string label, string text) {
            Label = label;
            Text = text;
        }

        public QuickButtonItem Clone() {
            return new QuickButtonItem(Label, Text);
        }
    }
}
