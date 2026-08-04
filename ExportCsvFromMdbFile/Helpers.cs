using System;
using System.Text;

class Helpers
{      
    public string CsvField(string field)
    {
        if (string.IsNullOrEmpty(field))
        {
            return "";
        }

        bool mustQuote = field.Contains(";") || field.Contains("\"") || field.Contains("\r") || field.Contains("\n");

        field = field.Replace("\"", "\"\"");
        return mustQuote ? $"\"{field}\"" : field;
    }

    public string EscapeField(string field)
    {
        if (string.IsNullOrEmpty(field))
        {
            return "";
        }

        return field.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
    }

    public string Quote(string field)
    {
        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }

    public string? FindOnPath(string exeName)
    {
        string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        var candidates = pathEnv.Split(Path.PathSeparator)
            .Concat(new[] { "/opt/homebrew/bin", "/usr/local/bin" });

        foreach (var dir in candidates)
        {
            if (string.IsNullOrEmpty(dir))
            {
                continue;
            }

            string full = Path.Combine(dir, exeName);
            if (File.Exists(full))
            {
                return full;
            }
        }

        return null;
    }

    public List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        int i = 0;
        int n = text.Length;

        void EndField()
        {
            fields.Add(field.ToString());
            field.Clear();
        }

        void EndRow()
        {
            EndField();
            rows.Add(fields.ToArray());
            fields.Clear();
        }

        while (i < n)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < n && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }
                    inQuotes = false;
                    i++;
                    continue;
                }
                field.Append(c);
                i++;
                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                i++;
                continue;
            }
            if (c == ',')
            {
                EndField();
                i++;
                continue;
            }
            if (c == '\r')
            {
                i++;
                continue;
            }
            if (c == '\n')
            {
                EndRow();
                i++;
                continue;
            }
            field.Append(c);
            i++;
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            EndRow();
        }

        return rows;
    }
}