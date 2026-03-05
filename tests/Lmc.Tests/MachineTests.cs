using Lmc.Core;

namespace Lmc.Tests;

public class MachineTests
{
    static Machine Load(string src, params int[] input) => new(Assembler.Assemble(src), input);

    [Fact]
    public void AddWrapsPast999()
    {
        // Hand-checked: 999 + 5 = 1004, mod 1000 = 4.
        var m = Load("INP\nADD five\nOUT\nHLT\nfive DAT 5", 999);
        Assert.Equal([4], m.Run());
        Assert.False(m.Negative);
    }

    [Fact]
    public void SubNegativeSetsFlagThenBrpNotTaken()
    {
        // Hand-checked: 3 - 9 = -6, stored as 994 with the flag set.
        var m = Load("INP\nSUB nine\nBRP pos\nOUT\nHLT\npos HLT\nnine DAT 9", 3);
        m.Step(); m.Step();
        Assert.Equal(994, m.Acc);
        Assert.True(m.Negative);
        var c = m.Step();
        Assert.Equal(3, m.Pc); // fell through to OUT
        Assert.Equal("flag set, no jump", c.Action);
        Assert.Equal([994], m.Run());
    }

    [Fact]
    public void BrzWithFlagSetNotTaken()
    {
        // 0 - 1 = -1: flag set, ACC 999. BRZ must not jump.
        var neg = Load("SUB one\nBRZ z\nOUT\nHLT\nz HLT\none DAT 1");
        neg.Step();
        Assert.True(neg.Negative);
        neg.Step();
        Assert.Equal(2, neg.Pc);

        // 0 - 0 = 0: flag clear, ACC 0. BRZ jumps to z (mailbox 4).
        var zero = Load("SUB zero\nBRZ z\nOUT\nHLT\nz HLT\nzero DAT 0");
        zero.Step(); zero.Step();
        Assert.Equal(4, zero.Pc);
    }

    [Fact]
    public void OutOfInputIsAnError()
    {
        var m = Load("INP\nINP\nHLT", 7);
        var e = Assert.Throws<LmcException>(() => m.Run());
        Assert.Equal("out of input at mailbox 01", e.Message);
    }

    [Theory]
    [InlineData(403)]
    [InlineData(903)]
    public void UnknownInstructionIsAnError(int code)
    {
        var m = new Machine([code]);
        var e = Assert.Throws<LmcException>(() => m.Run());
        Assert.Equal($"unknown instruction {code} at mailbox 00", e.Message);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(1000)]
    public void ProgramValueOutOfRangeIsRejected(int value)
    {
        var e = Assert.Throws<LmcException>(() => new Machine([value]));
        Assert.Equal($"mailbox value {value} out of range 0-999", e.Message);
    }

    [Fact]
    public void StepLimitStopsEndlessLoop()
    {
        var m = Load("loop BRA loop");
        var e = Assert.Throws<LmcException>(() => m.Run());
        Assert.Equal("step limit of 10000 reached (endless loop?)", e.Message);
        Assert.Equal(10000, m.Cycles);

        var small = Load("loop BRA loop");
        small.StepLimit = 5;
        Assert.Throws<LmcException>(() => small.Run());
        Assert.Equal(5, small.Cycles);
    }

    [Fact]
    public void StaAndLdaMoveValues()
    {
        var m = Load("INP\nSTA x\nLDA zero\nLDA x\nOUT\nHLT\nzero DAT\nx DAT", 321);
        Assert.Equal([321], m.Run());
        Assert.Equal(321, m.Mailboxes[7]);
    }

    [Fact]
    public void StepReportsCycle()
    {
        var m = Load("INP\nHLT", 42);
        var c = m.Step();
        Assert.Equal(new Cycle(1, 0, 901, "INP", 42, false, "ACC = input 42"), c);
    }
}
