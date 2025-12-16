using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace TactorMatching3.Services
{
    /// <summary>Ultra-light CSV logger with header-once behavior.</summary>
    public sealed class CsvLogger
    {
        private readonly string _path;
        private bool _headerWritten;

        public CsvLogger(string path)
        {
            _path = path;
            _headerWritten = File.Exists(_path) && new FileInfo(_path).Length > 0;
        }

        public void Append(string participantId, string direction, string distance,
                           string expectedResponseKey, string actualKey, long rtMs, bool correct)
        {
            if (!_headerWritten)
            {
                File.AppendAllText(_path, "timestamp,participant,direction,distance,expected_key,actual_key,rt_ms,correct\n");
                _headerWritten = true;
            }
            var line = string.Join(",",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
                Escape(participantId),
                Escape(direction),
                Escape(distance),
                Escape(expectedResponseKey),
                Escape(actualKey),
                rtMs.ToString(CultureInfo.InvariantCulture),
                correct ? "1" : "0");
            File.AppendAllText(_path, line + Environment.NewLine, Encoding.UTF8);
        }

        private static string Escape(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
    }
}