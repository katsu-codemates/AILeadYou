using System.Collections.Generic;
using System.Text;

namespace AILeadYou.Csv
{
    /// <summary>
    /// 標準的なCSV(RFC 4180)を書くクラス.
    /// , " 改行 を含むセルだけを " で囲む. 改行は \n で統一する(Gitの差分を安定させるため).
    /// </summary>
    public static class CsvWriter
    {
        public static string Write(IEnumerable<IList<string>> rows)
        {
            var sb = new StringBuilder();
            foreach (var row in rows)
            {
                for (int i = 0; i < row.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    AppendCell(sb, row[i]);
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        static void AppendCell(StringBuilder sb, string value)
        {
            if (string.IsNullOrEmpty(value)) return;

            // セル内の改行も \n に揃える.
            value = value.Replace("\r\n", "\n").Replace('\r', '\n');

            bool needQuote = value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0;
            if (!needQuote)
            {
                sb.Append(value);
                return;
            }

            sb.Append('"');
            sb.Append(value.Replace("\"", "\"\""));
            sb.Append('"');
        }
    }
}
