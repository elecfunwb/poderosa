using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using Poderosa.Commands;
using Poderosa.Forms;
using Poderosa.Plugins;

[assembly: PluginDeclaration(typeof(Poderosa.QuickButtonBar.QuickButtonBarPlugin))]

namespace Poderosa.QuickButtonBar {
    /// <summary>
    /// 快捷按钮栏插件：在窗口底部提供可配置的快捷按钮栏和交互输入窗口。
    /// </summary>
    [PluginInfo(
        ID = QuickButtonBarPlugin.PLUGIN_ID,
        Version = VersionInfo.PODEROSA_VERSION,
        Author = VersionInfo.PROJECT_NAME,
        Dependencies = "org.poderosa.terminalsessions"
    )]
    internal class QuickButtonBarPlugin : PluginBase, IMainWindowEventHandler {
        public const string PLUGIN_ID = "org.poderosa.quickbuttonbar";

        private const string CONFIG_FILE_NAME = "QuickButtonBar.xml";

        private static QuickButtonBarPlugin _instance;

        private ICoreServices _coreServices;
        private QuickButtonSettings _settings;
        private string _configPath;
        private readonly Dictionary<IPoderosaMainWindow, QuickButtonBarControl> _controls =
            new Dictionary<IPoderosaMainWindow, QuickButtonBarControl>();

        private IGeneralCommand _toggleCommand;
        private IGeneralCommand _configureCommand;

        public static QuickButtonBarPlugin Instance {
            get {
                return _instance;
            }
        }

        public override void InitializePlugin(IPoderosaWorld poderosa) {
            base.InitializePlugin(poderosa);
            _instance = this;

            _coreServices = (ICoreServices)poderosa.GetAdapter(typeof(ICoreServices));

            IPoderosaApplication app = (IPoderosaApplication)poderosa.GetAdapter(typeof(IPoderosaApplication));
            _configPath = Path.Combine(app.ProfileHomeDirectory, CONFIG_FILE_NAME);
            _settings = QuickButtonSettings.Load(_configPath);

            CreateCommands();
            RegisterMenus();

            poderosa.PluginManager
                .FindExtensionPoint(WindowManagerConstants.MAINWINDOWEVENTHANDLER_ID)
                .RegisterExtension(this);
        }

        public QuickButtonSettings Settings {
            get {
                return _settings;
            }
        }

        public ICoreServices CoreServices {
            get {
                return _coreServices;
            }
        }

        private void CreateCommands() {
            ICommandCategory category = _coreServices.CommandManager.CommandCategories.Dialogs;

            _toggleCommand = new GeneralCommandImpl(
                "org.poderosa.quickbuttonbar.toggle",
                "显示/隐藏快捷按钮栏",
                category,
                delegate(ICommandTarget target) {
                    QuickButtonBarPlugin.Instance.ToggleButtonBar(AsWindow(target));
                    return CommandResult.Succeeded;
                },
                delegate(ICommandTarget target) {
                    return QuickButtonBarPlugin.Instance.GetControl(AsWindow(target)) != null;
                });

            _configureCommand = new GeneralCommandImpl(
                "org.poderosa.quickbuttonbar.configure",
                "配置快捷按钮栏...",
                category,
                delegate(ICommandTarget target) {
                    QuickButtonBarPlugin.Instance.ConfigureButtonBar(AsWindow(target));
                    return CommandResult.Succeeded;
                },
                delegate(ICommandTarget target) {
                    return QuickButtonBarPlugin.Instance.GetControl(AsWindow(target)) != null;
                });

            _coreServices.CommandManager.Register(_toggleCommand);
            _coreServices.CommandManager.Register(_configureCommand);
        }

        private void RegisterMenus() {
            CheckedDelegate checkedDelegate = delegate(ICommandTarget target) {
                QuickButtonBarControl control = QuickButtonBarPlugin.Instance.GetControl(AsWindow(target));
                return control != null && control.Visible;
            };

            IPoderosaMenu[] menus = new IPoderosaMenu[] {
                new QuickButtonBarMenuItem(_toggleCommand, "显示快捷按钮栏", checkedDelegate),
                new QuickButtonBarMenuItem(_configureCommand, "配置快捷按钮栏...", null)
            };

            IExtensionPoint toolMenu = _poderosaWorld.PluginManager.FindExtensionPoint("org.poderosa.menu.tool");
            toolMenu.RegisterExtension(new PoderosaMenuGroupImpl(menus, true));
        }

        internal static IPoderosaMainWindow AsWindow(ICommandTarget target) {
            IPoderosaMainWindow window = null;
            if (target != null)
                window = (IPoderosaMainWindow)target.GetAdapter(typeof(IPoderosaMainWindow));

            if (window == null && _instance != null && _instance._coreServices != null)
                window = _instance._coreServices.WindowManager.ActiveWindow;

            return window;
        }

        internal QuickButtonBarControl GetControl(IPoderosaMainWindow window) {
            if (window == null)
                return null;

            QuickButtonBarControl control;
            if (_controls.TryGetValue(window, out control))
                return control;
            return null;
        }

        private void AttachTo(IPoderosaMainWindow window) {
            if (window == null || _controls.ContainsKey(window))
                return;

            QuickButtonBarControl control = new QuickButtonBarControl(this, window);
            Form form = window.AsForm();
            form.Controls.Add(control);

            // 状态栏在 Controls 中的索引为 1，插入到它前面，
            // 这样本控件会停靠在状态栏上方。
            try {
                form.Controls.SetChildIndex(control, 1);
            }
            catch (Exception) {
                // 索引不可用时保持默认位置
            }

            _controls[window] = control;
        }

        private void DetachFrom(IPoderosaMainWindow window) {
            if (window == null)
                return;

            QuickButtonBarControl control = GetControl(window);
            if (control == null)
                return;

            _controls.Remove(window);
            try {
                Form form = window.AsForm();
                form.Controls.Remove(control);
            }
            catch (Exception) {
            }
            control.Dispose();
        }

        private void ToggleButtonBar(IPoderosaMainWindow window) {
            QuickButtonBarControl control = GetControl(window);
            if (control == null)
                return;

            control.Visible = !control.Visible;
            if (!control.Visible)
                control.StopSending();
        }

        internal void ConfigureButtonBar(IPoderosaMainWindow window) {
            if (window == null)
                return;

            using (ButtonBarConfigDialog dialog = new ButtonBarConfigDialog(_settings)) {
                if (dialog.ShowDialog(window.AsForm()) != DialogResult.OK)
                    return;

                _settings = dialog.Result;
                _settings.Sanitize();
                _settings.Save(_configPath);
                RefreshAllControls();
            }
        }

        internal void SaveSettings() {
            if (_settings != null)
                _settings.Save(_configPath);
        }

        private void RefreshAllControls() {
            List<IPoderosaMainWindow> windows = new List<IPoderosaMainWindow>(_controls.Keys);
            foreach (IPoderosaMainWindow window in windows) {
                QuickButtonBarControl control = GetControl(window);
                if (control != null)
                    control.RefreshFromSettings();
            }
        }

        #region IMainWindowEventHandler
        public void OnFirstMainWindowLoaded(IPoderosaMainWindow window) {
            AttachTo(window);
        }

        public void OnMainWindowLoaded(IPoderosaMainWindow window) {
            AttachTo(window);
        }

        public void OnMainWindowUnloaded(IPoderosaMainWindow window) {
            DetachFrom(window);
        }

        public void OnLastMainWindowUnloaded(IPoderosaMainWindow window) {
            DetachFrom(window);
        }
        #endregion

        private class QuickButtonBarMenuItem : PoderosaMenuItemImpl {
            public QuickButtonBarMenuItem(IPoderosaCommand command, string text, CheckedDelegate checkedDelegate)
                : base(command, text) {
                if (checkedDelegate != null)
                    _checked = checkedDelegate;
            }
        }
    }
}
