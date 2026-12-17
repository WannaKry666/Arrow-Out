using System.Globalization;
using System.Text;
using ArrowOut.Core;

namespace ArrowOut.Data
{
    /// <summary>
    /// Writes a level to JSON in the same style as the existing level files: settings on a few lines, one arrow per line.
    /// Keeping this style means saving from the level editor does not change files needlessly.
    /// </summary>
    public static class LevelWriter
    {
        public static string ToJson(LevelData d)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"name\": ").Append(Str(d.name)).Append(",\n");
            sb.Append("  \"width\": ").Append(d.width).Append(", \"height\": ").Append(d.height).Append(",\n");
            sb.Append("  \"timeLimit\": ").Append(Num(d.timeLimit))
              .Append(", \"hearts\": ").Append(d.hearts);
            if (d.gold != LevelData.NoGold) sb.Append(", \"gold\": ").Append(d.gold);
            sb.Append(",\n");
            if (!string.IsNullOrEmpty(d.tip)) sb.Append("  \"tip\": ").Append(Str(d.tip)).Append(",\n");
            if (d.guide) sb.Append("  \"guide\": true,\n");
            if (d.mask != null && d.mask.Length > 0)
            {
                // One row per line, aligned so the board shape is visible in the file.
                sb.Append("  \"mask\": [\n");
                for (int i = 0; i < d.mask.Length; i++)
                    sb.Append("    ").Append(Str(d.mask[i])).Append(i < d.mask.Length - 1 ? ",\n" : "\n");
                sb.Append("  ],\n");
            }

            ArrowData[] arrows = d.arrows ?? new ArrowData[0];
            if (arrows.Length == 0)
            {
                sb.Append("  \"arrows\": []\n");
            }
            else
            {
                sb.Append("  \"arrows\": [\n");
                for (int i = 0; i < arrows.Length; i++)
                {
                    ArrowData a = arrows[i];
                    sb.Append("    { \"id\": ").Append(Str(a.id))
                      .Append(", \"x\": ").Append(a.x)
                      .Append(", \"y\": ").Append(a.y)
                      .Append(", \"path\": ").Append(Str(a.path))
                      .Append(", \"color\": ").Append(Str(a.color))
                      .Append(i < arrows.Length - 1 ? " },\n" : " }\n");
                }
                sb.Append("  ]\n");
            }
            sb.Append("}\n");
            return sb.ToString();
        }

        static string Num(float f) => f.ToString("R", CultureInfo.InvariantCulture);

        static string Str(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
