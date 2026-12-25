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
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;

using Poderosa.Forms;
using Poderosa.Plugins;
using Poderosa.Terminal;
using Poderosa.Commands;
using Poderosa.Protocols;
using Poderosa.Sessions;
using Poderosa.MacroEngine;

[assembly: PluginDeclaration(typeof(Poderosa.MacroInternal.MacroPlugin))]

namespace Poderosa.MacroInternal {
    [PluginInfo(ID = MacroPlugin.PLUGIN_ID, Version = VersionInfo.PODEROSA_VERSION, Author = VersionInfo.PROJECT_NAME, Dependencies = "org.poderosa.core.sessions;org.poderosa.terminalsessions")]
    internal class MacroPlugin : PluginBase, IMacroEngine {
        public const string PLUGIN_ID = "org.poderosa.macro";
        private static MacroPlugin _instance;

        private MacroListCommand _macroListCommand;
        private MacroManager _macroManager;
        private MacroRecorder _macroRecorder;
        private MacroRunCommand _macroRunCommand;
        private MacroCancelCommand _macroCancelCommand;
        private MacroRecordStartCommand _macroRecordStartCommand;
        private MacroRecordStopCommand _macroRecordStopCommand;
        private MacroRecordCancelCommand _macroRecordCancelCommand;
        private ICoreServices _coreServices;
        private StringResource _stringResource;

        private readonly SessionBinder _sessionBinder = new SessionBinder();

        public static MacroPlugin Instance {
            get {
                return _instance;
            }
        }

        public override void InitializePlugin(IPoderosaWorld poderosa) {
            base.InitializePlugin(poderosa);
            _instance = this;
            _stringResource = new StringResource("Poderosa.Macro.strings", typeof(MacroPlugin).Assembly);
            _instance.PoderosaWorld.Culture.AddChangeListener(_stringResource);

            IPluginManager pm = poderosa.PluginManager;
            _coreServices = (ICoreServices)poderosa.GetAdapter(typeof(ICoreServices));
            _macroManager = new MacroManager();
            _macroRecorder = new MacroRecorder();

            _macroListCommand = new MacroListCommand();
            _coreServices.CommandManager.Register(_macroListCommand);
            _macroRunCommand = new MacroRunCommand();
            _coreServices.CommandManager.Register(_macroRunCommand);
            _macroCancelCommand = new MacroCancelCommand();
            _coreServices.CommandManager.Register(_macroCancelCommand);
            _macroRecordStartCommand = new MacroRecordStartCommand();
            _coreServices.CommandManager.Register(_macroRecordStartCommand);
            _macroRecordStopCommand = new MacroRecordStopCommand();
            _coreServices.CommandManager.Register(_macroRecordStopCommand);
            _macroRecordCancelCommand = new MacroRecordCancelCommand();
            _coreServices.CommandManager.Register(_macroRecordCancelCommand);

            IExtensionPoint macroMenu = pm.FindExtensionPoint("org.poderosa.menu.macro");
            macroMenu.RegisterExtension(new MacroMenuGroup());
            macroMenu.RegisterExtension(new MacroRecordMenuGroup());
            macroMenu.RegisterExtension(new MacroRecentMenuGroup());
            macroMenu.RegisterExtension(new MacroItemsMenuGroup());
            macroMenu.RegisterExtension(new MacroSettingsMenuGroup());

            _coreServices.PreferenceExtensionPoint.RegisterExtension(_macroManager);

            ISessionManager sessionManager = poderosa.PluginManager.FindPlugin("org.poderosa.core.sessions", typeof(ISessionManager)) as ISessionManager;
            if (sessionManager != null) {
                sessionManager.AddSessionListener(_sessionBinder);
            }
        }
        public override void TerminatePlugin() {
            base.TerminatePlugin();
            _macroManager.SaveToPreference();
        }

        public MacroListCommand MacroListCommand {
            get {
                return _macroListCommand;
            }
        }

        public MacroManager MacroManager {
            get {
                return _macroManager;
            }
        }

        public MacroRecorder Recorder {
            get {
                return _macroRecorder;
            }
        }

        public MacroRunCommand MacroRunCommand {
            get {
                return _macroRunCommand;
            }
        }
        public MacroCancelCommand MacroCancelCommand {
            get {
                return _macroCancelCommand;
            }
        }
        public MacroRecordStartCommand MacroRecordStartCommand {
            get {
                return _macroRecordStartCommand;
            }
        }
        public MacroRecordStopCommand MacroRecordStopCommand {
            get {
                return _macroRecordStopCommand;
            }
        }
        public MacroRecordCancelCommand MacroRecordCancelCommand {
            get {
                return _macroRecordCancelCommand;
            }
        }

        public StringResource Strings {
            get {
                return _stringResource;
            }
        }

        public IPoderosaApplication PoderosaApplication {
            get {
                return (IPoderosaApplication)_poderosaWorld.GetAdapter(typeof(IPoderosaApplication));
            }
        }

        public ISessionManager SessionManager {
            get {
                return _coreServices.SessionManager;
            }
        }
        public IWindowManager WindowManager {
            get {
                return _coreServices.WindowManager;
            }
        }
        public ICommandManager CommandManager {
            get {
                return _coreServices.CommandManager;
            }
        }
        public ITerminalEmulatorService TerminalEmulatorService {
            get {
                return (ITerminalEmulatorService)_poderosaWorld.PluginManager.FindPlugin("org.poderosa.terminalemulator", typeof(ITerminalEmulatorService));
            }
        }
        public IProtocolService ProtocolService {
            get {
                return (IProtocolService)_poderosaWorld.PluginManager.FindPlugin("org.poderosa.protocols", typeof(IProtocolService));
            }
        }
        public ITerminalSessionsService TerminalSessionsService {
            get {
                return (ITerminalSessionsService)_poderosaWorld.PluginManager.FindPlugin("org.poderosa.terminalsessions", typeof(ITerminalSessionsService));
            }
        }

        #region IMacroEngine

        public void RunMacro(string path, ISession session) {
            if (path != null && File.Exists(path)) {
                string name = Path.GetFileNameWithoutExtension(path);
                MacroModule module = new MacroModule(0, path, name);
                RunMacroModule(module, session, null);
            }
        }

        public string SelectMacro(Form owner) {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.CheckFileExists = true;
            dlg.Multiselect = false;
            dlg.Title = Strings.GetString("Caption.ModuleProperty.SelectMacroFile");
            dlg.Filter = "JScript.NET Files(*.js)|*.js|.NET Executables(*.exe;*.dll)|*.exe;*.dll";
            if (dlg.ShowDialog(owner) == DialogResult.OK)
                return dlg.FileName;
            else
                return null;
        }

        #endregion

        internal MacroExecutor RunMacroModule(MacroModule module, ISession sessionToBind, IMacroEventListener listener) {
            try {
                Assembly asm = MacroUtil.LoadMacroAssembly(module);
                MacroExecutor macroExec = new MacroExecutor(module, asm);

                if (sessionToBind != null) {
                    bool bound = _sessionBinder.Bind(macroExec, sessionToBind);
                    if (!bound) {
                        GUtil.Warning(null, Strings.GetString("Message.MacroPlugin.AnotherMacroIsRunningInThisSession"));
                        return null;
                    }
                }

                if (listener != null)
                    listener.IndicateMacroStarted();
                macroExec.AsyncExec(listener);
                return macroExec;
            }
            catch (Exception ex) {
                RuntimeUtil.ReportException(ex);
                return null;
            }
        }
    }

    internal class MacroListCommand : GeneralCommandImpl {
        public MacroListCommand()
            : base("org.poderosa.macro.showMacroList", MacroPlugin.Instance.Strings, "Command.MacroList", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            IPoderosaMainWindow window = CommandTargetUtil.AsWindow(target);
            MacroList dlg = new MacroList();
            dlg.ShowDialog(window.AsForm());
            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return !MacroPlugin.Instance.MacroManager.MacroIsRunning;
        }
    }

    internal class MacroRunCommand : GeneralCommandImpl {
        public MacroRunCommand()
            : base("org.poderosa.macro.run", MacroPlugin.Instance.Strings, "Command.MacroRun", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            IPoderosaMainWindow window = CommandTargetUtil.AsWindow(target);
            Form owner = window.AsForm();

            string path = MacroPlugin.Instance.SelectMacro(owner);
            if (path == null)
                return CommandResult.Ignored;

            MacroModule module = new MacroModule(0, path, Path.GetFileNameWithoutExtension(path));
            MacroPlugin.Instance.MacroManager.Execute(owner, module);
            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return !MacroPlugin.Instance.MacroManager.MacroIsRunning;
        }
    }

    internal class MacroCancelCommand : GeneralCommandImpl {
        public MacroCancelCommand()
            : base("org.poderosa.macro.cancel", MacroPlugin.Instance.Strings, "Command.MacroCancel", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            MacroPlugin.Instance.MacroManager.StopMacro();
            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return MacroPlugin.Instance.MacroManager.MacroIsRunning;
        }
    }

    internal class MacroRecordStartCommand : GeneralCommandImpl {
        public MacroRecordStartCommand()
            : base("org.poderosa.macro.recordStart", MacroPlugin.Instance.Strings, "Command.MacroRecordStart", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            IPoderosaMainWindow window = CommandTargetUtil.AsWindow(target);
            Form owner = window.AsForm();

            TerminalControl terminal = TerminalCommandTarget.AsTerminalControl(target);
            if (terminal == null || !MacroPlugin.Instance.Recorder.Start(terminal)) {
                GUtil.Warning(owner, MacroPlugin.Instance.Strings.GetString("Message.MacroRecorder.NoTerminal"));
                return CommandResult.Ignored;
            }

            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return !MacroPlugin.Instance.MacroManager.MacroIsRunning && !MacroPlugin.Instance.Recorder.IsRecording;
        }
    }

    internal class MacroRecordStopCommand : GeneralCommandImpl {
        public MacroRecordStopCommand()
            : base("org.poderosa.macro.recordStop", MacroPlugin.Instance.Strings, "Command.MacroRecordStop", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            string script = MacroPlugin.Instance.Recorder.StopAndGetScript();
            if (script == null)
                return CommandResult.Ignored;

            IPoderosaMainWindow window = CommandTargetUtil.AsWindow(target);
            Form owner = window.AsForm();

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = MacroPlugin.Instance.Strings.GetString("Caption.MacroRecorder.SelectSaveFile");
            dlg.Filter = "JScript.NET Files(*.js)|*.js";
            dlg.DefaultExt = "js";
            dlg.FileName = "recorded_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".js";
            dlg.InitialDirectory = GetRecordedScriptDirectory();
            if (dlg.ShowDialog(owner) != DialogResult.OK)
                return CommandResult.Ignored;

            try {
                File.WriteAllText(dlg.FileName, script, Encoding.UTF8);
            }
            catch (Exception ex) {
                GUtil.Warning(owner, ex.Message);
                return CommandResult.Ignored;
            }

            MacroPlugin.Instance.MacroManager.AddRecentScript(dlg.FileName);
            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return !MacroPlugin.Instance.MacroManager.MacroIsRunning && MacroPlugin.Instance.Recorder.IsRecording;
        }

        private static string GetRecordedScriptDirectory() {
            string dir = MacroPlugin.Instance.PoderosaApplication.ProfileHomeDirectory + "Macro";
            try {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                return dir;
            }
            catch (Exception) {
                return MacroPlugin.Instance.PoderosaApplication.ProfileHomeDirectory;
            }
        }
    }

    internal class MacroRecordCancelCommand : GeneralCommandImpl {
        public MacroRecordCancelCommand()
            : base("org.poderosa.macro.recordCancel", MacroPlugin.Instance.Strings, "Command.MacroRecordCancel", MacroPlugin.Instance.CommandManager.CommandCategories.Dialogs) {
        }

        public override CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
            MacroPlugin.Instance.Recorder.Cancel();
            return CommandResult.Succeeded;
        }

        public override bool CanExecute(ICommandTarget target) {
            return !MacroPlugin.Instance.MacroManager.MacroIsRunning && MacroPlugin.Instance.Recorder.IsRecording;
        }
    }

    internal class MacroMenuGroup : PoderosaMenuGroupImpl {
        public MacroMenuGroup()
            : base(new IPoderosaMenu[] {
                new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroRunCommand, MacroPlugin.Instance.Strings, "Menu.MacroRun"),
                new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroCancelCommand, MacroPlugin.Instance.Strings, "Menu.MacroCancel"),
            }, false) {
        }
    }

    internal class MacroRecordMenuGroup : PoderosaMenuGroupImpl {
        public MacroRecordMenuGroup()
            : base(new IPoderosaMenu[] {
                new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroRecordStartCommand, MacroPlugin.Instance.Strings, "Menu.MacroRecordStart"),
                new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroRecordStopCommand, MacroPlugin.Instance.Strings, "Menu.MacroRecordStop"),
                new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroRecordCancelCommand, MacroPlugin.Instance.Strings, "Menu.MacroRecordCancel"),
            }) {
        }
    }

    internal class MacroSettingsMenuGroup : PoderosaMenuGroupImpl {
        public MacroSettingsMenuGroup()
            : base(new PoderosaMenuItemImpl(MacroPlugin.Instance.MacroListCommand, MacroPlugin.Instance.Strings, "Menu.MacroList")) {
        }
    }

        //個々のマクロのアイテムを記述
    internal class MacroItemsMenuGroup : IPoderosaMenuGroup {
            public IPoderosaMenu[] ChildMenus {
                get {
                    List<MacroExecMenu> t = new List<MacroExecMenu>();
                    foreach (MacroModule m in MacroPlugin.Instance.MacroManager.Modules)
                        t.Add(new MacroExecMenu(new MacroExecCommand(m)));
                    return t.ToArray();
                }
            }

            public bool IsVolatileContent {
                get {
                    return true;
                }
            }

            public bool ShowSeparator {
                get {
                    return true;
                }
            }

            public IAdaptable GetAdapter(Type adapter) {
                return MacroPlugin.Instance.PoderosaWorld.AdapterManager.GetAdapter(this, adapter);
            }
        }

        //最近実行したスクリプト
    internal class MacroRecentMenuGroup : IPoderosaMenuGroup {
            public IPoderosaMenu[] ChildMenus {
                get {
                    List<IPoderosaMenu> t = new List<IPoderosaMenu>();
                    int index = 0;
                    foreach (string path in MacroPlugin.Instance.MacroManager.RecentScripts) {
                        index++;
                        MacroModule m = new MacroModule(0, path, Path.GetFileNameWithoutExtension(path));
                        t.Add(new MacroExecMenu(new MacroExecCommand(m), index.ToString() + "  " + m.Title));
                    }
                    return t.ToArray();
                }
            }

            public bool IsVolatileContent {
                get {
                    return true;
                }
            }

            public bool ShowSeparator {
                get {
                    return MacroPlugin.Instance.MacroManager.RecentScripts.Count > 0;
                }
            }

            public IAdaptable GetAdapter(Type adapter) {
                return MacroPlugin.Instance.PoderosaWorld.AdapterManager.GetAdapter(this, adapter);
            }
        }

    internal class MacroExecCommand : IPoderosaCommand {
        private MacroModule _module;
        public MacroExecCommand(MacroModule module) {
            _module = module;
        }

            public MacroModule Module {
                get {
                    return _module;
                }
            }

            public CommandResult InternalExecute(ICommandTarget target, params IAdaptable[] args) {
                Debug.Assert(args.Length == 1);
                Debug.Assert(_module == args[0]);

                MacroPlugin.Instance.MacroManager.Execute(CommandTargetUtil.AsWindow(target).AsForm(), _module);
                return CommandResult.Succeeded;
            }

            public bool CanExecute(ICommandTarget target) {
                return !MacroPlugin.Instance.MacroManager.MacroIsRunning;
            }

            public IAdaptable GetAdapter(Type adapter) {
                return MacroPlugin.Instance.PoderosaWorld.AdapterManager.GetAdapter(this, adapter);
            }
        }

    internal class MacroExecMenu : PoderosaMenuItemImpl, IPoderosaMenuItemWithArgs {
            private MacroExecCommand _exec;
            public MacroExecMenu(MacroExecCommand command)
                : base(command, command.Module.Title) {
                _exec = command;
            }
            public MacroExecMenu(MacroExecCommand command, string text)
                : base(command, text) {
                _exec = command;
            }

            public IAdaptable[] AdditionalArgs {
                get {
                    return new IAdaptable[] { _exec.Module };
                }
            }

            public bool CanExecute(ICommandTarget target) {
                return _exec.CanExecute(target);
            }
        }

}
