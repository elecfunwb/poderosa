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
using System.Text;

using Poderosa.Terminal;

namespace Poderosa.MacroInternal {

    /// <summary>
    /// Records the user input sent to a terminal and generates a macro script.
    /// </summary>
    internal class MacroRecorder {

        private TerminalTransmission _transmission;
        private StringBuilder _body;
        private StringBuilder _pending;
        private DateTime _startTime;

        public bool IsRecording {
            get {
                return _transmission != null;
            }
        }

        public bool Start(Poderosa.Terminal.TerminalControl target) {
            if (IsRecording)
                return true;

            TerminalTransmission transmission = target.Transmission;
            if (transmission == null)
                return false;

            _transmission = transmission;
            _body = new StringBuilder();
            _pending = new StringBuilder();
            _startTime = DateTime.Now;
            transmission.DataTransmitted += OnDataTransmitted;
            return true;
        }

        /// <summary>
        /// Stops recording and returns the generated script.
        /// </summary>
        public string StopAndGetScript() {
            if (!IsRecording)
                return null;

            Flush();
            _transmission.DataTransmitted -= OnDataTransmitted;

            string script = BuildScript();

            _transmission = null;
            _body = null;
            _pending = null;
            return script;
        }

        public void Cancel() {
            if (!IsRecording)
                return;

            _transmission.DataTransmitted -= OnDataTransmitted;
            _transmission = null;
            _body = null;
            _pending = null;
        }

        private void OnDataTransmitted(object sender, TerminalDataSentEventArgs args) {
            if (_transmission == null || args.Transmission != _transmission)
                return;

            string text = args.Transmission.DecodeData(args.Data, args.Offset, args.Length);
            if (text.Length == 0)
                return;

            _pending.Append(text);
            if (text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
                Flush();
        }

        private void Flush() {
            if (_pending.Length == 0)
                return;

            _body.Append("c.Transmit(\"").Append(Escape(_pending.ToString())).Append("\");\r\n");
            _pending.Length = 0;
        }

        private string BuildScript() {
            StringBuilder b = new StringBuilder();
            b.Append("// Recorded by Poderosa macro recorder at ");
            b.Append(_startTime.ToString("yyyy-MM-dd HH:mm:ss"));
            b.Append("\r\n");
            b.Append("import Poderosa.Macro;\r\n");
            b.Append("\r\n");
            b.Append("var env = new Environment();\r\n");
            b.Append("var c = env.Connections.ActiveConnection;\r\n");
            b.Append("\r\n");
            b.Append(_body);
            return b.ToString();
        }

        private static string Escape(string text) {
            StringBuilder b = new StringBuilder();
            foreach (char ch in text) {
                switch (ch) {
                    case '\\':
                        b.Append("\\\\");
                        break;
                    case '"':
                        b.Append("\\\"");
                        break;
                    case '\r':
                        b.Append("\\r");
                        break;
                    case '\n':
                        b.Append("\\n");
                        break;
                    case '\t':
                        b.Append("\\t");
                        break;
                    default:
                        if (ch < 0x20)
                            b.Append("\\u").Append(((int)ch).ToString("x4"));
                        else
                            b.Append(ch);
                        break;
                }
            }
            return b.ToString();
        }
    }
}
