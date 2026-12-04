using System;
using System.Collections.Generic;
using System.Text;

namespace Poderosa.QuickButtonBar {
    internal enum SendSegmentType {
        Text,
        Delay
    }

    /// <summary>
    /// 发送序列中的一段：文本或延时。
    /// </summary>
    internal class SendSegment {
        public SendSegmentType Type;
        public string Text;
        public int DelayMs;

        public bool IsDelay {
            get {
                return Type == SendSegmentType.Delay;
            }
        }

        public static SendSegment CreateText(string text) {
            SendSegment s = new SendSegment();
            s.Type = SendSegmentType.Text;
            s.Text = text;
            return s;
        }

        public static SendSegment CreateDelay(int delayMs) {
            SendSegment s = new SendSegment();
            s.Type = SendSegmentType.Delay;
            s.DelayMs = delayMs;
            return s;
        }
    }

    /// <summary>
    /// 解析按钮内容中的转义字符。
    /// 支持：\p 延时1秒、\r 回车、\n 换行、\t Tab、\\ 反斜杠。
    /// </summary>
    internal static class QuickButtonStringParser {
        public const int PAUSE_MILLISECONDS = 1000;

        public static List<SendSegment> Parse(string text) {
            List<SendSegment> segments = new List<SendSegment>();
            if (String.IsNullOrEmpty(text))
                return segments;

            StringBuilder buffer = new StringBuilder();
            for (int i = 0; i < text.Length; i++) {
                char c = text[i];
                if (c != '\\' || i == text.Length - 1) {
                    buffer.Append(c);
                    continue;
                }

                char next = text[i + 1];
                switch (next) {
                    case 'p':
                    case 'P':
                        FlushText(segments, buffer);
                        segments.Add(SendSegment.CreateDelay(PAUSE_MILLISECONDS));
                        i++;
                        break;
                    case 'r':
                    case 'R':
                        buffer.Append('\r');
                        i++;
                        break;
                    case 'n':
                    case 'N':
                        buffer.Append('\n');
                        i++;
                        break;
                    case 't':
                    case 'T':
                        buffer.Append('\t');
                        i++;
                        break;
                    case '\\':
                        buffer.Append('\\');
                        i++;
                        break;
                    default:
                        // 未知转义原样保留
                        buffer.Append('\\');
                        break;
                }
            }
            FlushText(segments, buffer);
            return segments;
        }

        private static void FlushText(List<SendSegment> segments, StringBuilder buffer) {
            if (buffer.Length > 0) {
                segments.Add(SendSegment.CreateText(buffer.ToString()));
                buffer.Length = 0;
            }
        }
    }
}
