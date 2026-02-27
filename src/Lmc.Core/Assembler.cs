namespace Lmc.Core;

/// <summary>
/// Two-pass assembler. Pass 1 gives every line a mailbox and records labels.
/// Pass 2 turns each line into a three-digit code, now that every label is known.
/// </summary>
public static class Assembler
{
    // Mnemonic -> base code. Instructions with an address add it to the base.
    static readonly Dictionary<string, int> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ADD"] = 100, ["SUB"] = 200, ["STA"] = 300, ["LDA"] = 500,
        ["BRA"] = 600, ["BRZ"] = 700, ["BRP"] = 800,
        ["INP"] = 901, ["OUT"] = 902, ["HLT"] = 0, ["COB"] = 0, ["DAT"] = 0,
    };

    static bool TakesAddress(string m) => Codes[m] is >= 100 and < 900;

    record Line(int Number, string Mnemonic, string? Operand);

    public static int[] Assemble(string source)
    {
        var lines = new List<Line>();
        var labels = new Dictionary<string, int>();
        var rawLines = source.Split('\n');

        // Pass 1: parse, give each instruction the next mailbox, remember labels.
        for (int i = 0; i < rawLines.Length; i++)
        {
            int n = i + 1;
            string text = StripComment(rawLines[i]);
            var t = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length == 0) continue;

            // The first word is a label unless it is already a mnemonic.
            string? label = null;
            if (!Codes.ContainsKey(t[0]))
            {
                if (t.Length < 2 || !Codes.ContainsKey(t[1]))
                    // "loop OUTT": blame the misspelt word, not the label. "FOO 5": blame FOO.
                    throw Error(n, $"unknown mnemonic '{(t.Length >= 2 && !int.TryParse(t[1], out _) ? t[1] : t[0])}'");
                if (char.IsDigit(t[0][0])) throw Error(n, $"label '{t[0]}' must not start with a digit");
                label = t[0];
                t = t[1..];
            }
            if (t.Length > 2) throw Error(n, $"too many words after '{t[0]}'");

            string mnemonic = t[0].ToUpperInvariant();
            string? operand = t.Length == 2 ? t[1] : null;
            if (TakesAddress(mnemonic) && operand == null) throw Error(n, $"{mnemonic} needs an address");
            if (mnemonic is "INP" or "OUT" or "HLT" or "COB" && operand != null)
                throw Error(n, $"{mnemonic} takes no operand");

            if (lines.Count == 100) throw Error(n, "program is longer than 100 mailboxes");
            if (label != null)
            {
                if (labels.ContainsKey(label)) throw Error(n, $"duplicate label '{label}'");
                labels[label] = lines.Count;
            }
            lines.Add(new Line(n, mnemonic, operand));
        }

        // Pass 2: encode.
        var program = new int[lines.Count];
        for (int i = 0; i < lines.Count; i++)
        {
            var (n, m, op) = lines[i];
            if (m == "DAT")
                program[i] = op == null ? 0 : Resolve(op, labels, n, 999, "value");
            else if (TakesAddress(m))
                program[i] = Codes[m] + Resolve(op!, labels, n, 99, "address");
            else
                program[i] = Codes[m];
        }
        return program;
    }

    // shortcut: no negative DAT literals and labels are case-sensitive, add both if a program needs them.
    static int Resolve(string op, Dictionary<string, int> labels, int line, int max, string what)
    {
        if (int.TryParse(op, out int v))
        {
            if (v < 0 || v > max) throw Error(line, $"{what} {v} out of range 0-{max}");
            return v;
        }
        if (labels.TryGetValue(op, out int addr)) return addr;
        throw Error(line, $"undefined label '{op}'");
    }

    static string StripComment(string line)
    {
        int cut = line.Length;
        int a = line.IndexOf("//", StringComparison.Ordinal), b = line.IndexOf(';');
        if (a >= 0) cut = a;
        if (b >= 0 && b < cut) cut = b;
        return line[..cut];
    }

    static LmcException Error(int line, string message) => new($"line {line}: {message}");
}
