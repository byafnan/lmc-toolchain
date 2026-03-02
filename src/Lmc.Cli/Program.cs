using Lmc.Core;

if (args.Length < 2 || args[0] is not ("assemble" or "run" or "trace"))
{
    Console.Error.WriteLine("usage: lmc assemble|run|trace <file.lmc> [inputs...]");
    return 2;
}

try
{
    int[] program = Assembler.Assemble(File.ReadAllText(args[1]));
    if (args[0] == "assemble")
    {
        for (int i = 0; i < program.Length; i++) Console.WriteLine($"{i:D2}  {program[i]:D3}");
        return 0;
    }

    var inputs = args[2..].Select(a => int.TryParse(a, out int v) ? v : throw new LmcException($"input '{a}' is not a number"));
    var machine = new Machine(program, inputs);
    if (args[0] == "run")
    {
        foreach (int v in machine.Run()) Console.WriteLine(v);
        return 0;
    }

    Console.WriteLine("cycle  PC  IR   op   ACC  neg  action");
    while (!machine.Halted)
    {
        var c = machine.Step();
        Console.WriteLine($"{c.Number,5}  {c.Pc:D2}  {c.Ir:D3}  {c.Op}  {c.Acc:D3}  {(c.Negative ? 1 : 0),3}  {c.Action}");
    }
    Console.WriteLine("output: " + string.Join(", ", machine.Output));
    return 0;
}
catch (Exception e) when (e is LmcException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("error: " + e.Message);
    return 1;
}
