namespace Lmc.Core;

/// <summary>What one fetch-decode-execute cycle did. Registers are the values after execution.</summary>
public record Cycle(int Number, int Pc, int Ir, string Op, int Acc, bool Negative, string Action);

/// <summary>The Little Man Computer: 100 mailboxes, an accumulator with a negative flag, and a program counter.</summary>
public class Machine
{
    public int[] Mailboxes { get; } = new int[100];
    public int Pc { get; private set; }
    public int Ir { get; private set; }
    public int Acc { get; private set; }
    public bool Negative { get; private set; }
    public bool Halted { get; private set; }
    public int Cycles { get; private set; }
    public Queue<int> Input { get; } = new();
    public List<int> Output { get; } = new();
    public int StepLimit { get; set; } = 10000;

    public Machine(int[] program, IEnumerable<int>? input = null)
    {
        if (program.Length > 100) throw new LmcException("program is longer than 100 mailboxes");
        foreach (int v in program)
            if (v < 0 || v > 999) throw new LmcException($"mailbox value {v} out of range 0-999");
        program.CopyTo(Mailboxes, 0);
        foreach (int v in input ?? [])
        {
            if (v < 0 || v > 999) throw new LmcException($"input {v} out of range 0-999");
            Input.Enqueue(v);
        }
    }

    public static string OpName(int code) => code switch
    {
        0 => "HLT",
        >= 100 and < 200 => "ADD",
        >= 200 and < 300 => "SUB",
        >= 300 and < 400 => "STA",
        >= 500 and < 600 => "LDA",
        >= 600 and < 700 => "BRA",
        >= 700 and < 800 => "BRZ",
        >= 800 and < 900 => "BRP",
        901 => "INP",
        902 => "OUT",
        _ => "???",
    };

    /// <summary>Runs one fetch-decode-execute cycle and describes it.</summary>
    public Cycle Step()
    {
        if (Halted) throw new LmcException("machine is halted");
        if (Cycles >= StepLimit) throw new LmcException($"step limit of {StepLimit} reached (endless loop?)");

        // Fetch: read the mailbox the PC points at, then move the PC on.
        int at = Pc;
        Ir = Mailboxes[at];
        Pc = (Pc + 1) % 100;
        Cycles++;

        // Decode: hundreds digit is the opcode, the last two digits are the address.
        string op = OpName(Ir);
        int addr = Ir % 100;
        int m = Mailboxes[addr];
        string action;

        // Execute.
        switch (op)
        {
            case "ADD":
                action = $"ACC = {Acc} + mailbox {addr:D2} ({m}) = {(Acc + m) % 1000}";
                Acc = (Acc + m) % 1000;
                Negative = false;
                break;
            case "SUB":
                int r = Acc - m;
                action = $"ACC = {Acc} - mailbox {addr:D2} ({m}) = {r}";
                Negative = r < 0;
                Acc = (r % 1000 + 1000) % 1000;
                break;
            case "STA":
                Mailboxes[addr] = Acc;
                action = $"mailbox {addr:D2} = {Acc}";
                break;
            case "LDA":
                Acc = m;
                Negative = false;
                action = $"ACC = mailbox {addr:D2} ({m})";
                break;
            case "BRA":
                Pc = addr;
                action = $"jump to {addr:D2}";
                break;
            case "BRZ":
                bool zero = Acc == 0 && !Negative;
                if (zero) Pc = addr;
                action = zero ? $"ACC is zero, jump to {addr:D2}" : "ACC not zero, no jump";
                break;
            case "BRP":
                if (!Negative) Pc = addr;
                action = Negative ? "flag set, no jump" : $"flag clear, jump to {addr:D2}";
                break;
            case "INP":
                if (Input.Count == 0) throw new LmcException($"out of input at mailbox {at:D2}");
                Acc = Input.Dequeue();
                Negative = false;
                action = $"ACC = input {Acc}";
                break;
            case "OUT":
                Output.Add(Acc);
                action = $"output {Acc}";
                break;
            case "HLT":
                Halted = true;
                action = "halt";
                break;
            default:
                Halted = true;
                throw new LmcException($"unknown instruction {Ir:D3} at mailbox {at:D2}");
        }
        return new Cycle(Cycles, at, Ir, op, Acc, Negative, action);
    }

    /// <summary>Steps until HLT. Returns the outputs.</summary>
    public List<int> Run()
    {
        while (!Halted) Step();
        return Output;
    }
}
