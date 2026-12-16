using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AntiCheat
{
    internal sealed class EventWindow
    {
        private readonly Dictionary<string, long> deadlines = new Dictionary<string, long>();
        public long Suppressed { get; private set; }

        private readonly Queue<(string Key, long Deadline)> order = new Queue<(string, long)>();

        public bool Allow(string key, long now, int milliseconds)
        {
            if (milliseconds <= 0) return true;
            if (deadlines.TryGetValue(key, out long end) && now < end)
            {
                Suppressed++;
                return false;
            }
            while (order.Count >= 512 || (order.Count > 0 && order.Peek().Deadline <= now))
            {
                var oldest = order.Dequeue();
                if (deadlines.TryGetValue(oldest.Key, out long current) && current == oldest.Deadline)
                    deadlines.Remove(oldest.Key);
            }
            deadlines[key] = now + milliseconds;
            order.Enqueue((key, now + milliseconds));
            return true;
        }

        public long Reset()
        {
            long count = Suppressed;
            deadlines.Clear();
            order.Clear();
            Suppressed = 0;
            return count;
        }
    }

    internal static class LogArchive
    {
        // Only the background writer owns the file. Keep the active path stable for log readers.
        public static void Append(string path, List<string> lines, long limit)
        {
            long length = File.Exists(path) ? new FileInfo(path).Length : 0;
            var pending = new StringBuilder();
            foreach (string line in lines)
            {
                int bytes = Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
                if (length > 0 && length + bytes > limit)
                {
                    if (pending.Length > 0) File.AppendAllText(path, pending.ToString());
                    pending.Clear();
                    if (File.Exists(path + ".3")) File.Delete(path + ".3");
                    for (int i = 2; i >= 1; --i)
                        if (File.Exists(path + "." + i)) File.Move(path + "." + i, path + "." + (i + 1));
                    File.Move(path, path + ".1");
                    length = 0;
                }
                pending.AppendLine(line);
                length += bytes;
            }
            if (pending.Length > 0) File.AppendAllText(path, pending.ToString());
        }
    }
}
