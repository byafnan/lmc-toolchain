using Lmc.Core;

namespace Lmc.Tests;

public class AssemblerTests
{
    // One encoding test per opcode: the mailbox code is base + address.
    [Theory]
    [InlineData("ADD 42", 142)]
    [InlineData("SUB 7", 207)]
    [InlineData("STA 99", 399)]
    [InlineData("LDA 0", 500)]
    [InlineData("BRA 13", 613)]
    [InlineData("BRZ 58", 758)]
    [InlineData("BRP 21", 821)]
    [InlineData("INP", 901)]
    [InlineData("OUT", 902)]
    [InlineData("HLT", 0)]
    [InlineData("COB", 0)]
    [InlineData("DAT", 0)]
    [InlineData("DAT 736", 736)]
    public void EncodesEachOpcode(string line, int code)
    {
        Assert.Equal([code], Assembler.Assemble(line));
    }

    [Fact]
    public void ResolvesLabelsCommentsAndCase()
    {
        string src = """
            // header comment
            start  lda  value   ; load
                   bRz  start
                   out
            value  DAT  64
            """;
        Assert.Equal([503, 700, 902, 64], Assembler.Assemble(src));
    }

    [Fact]
    public void ForwardReferenceWorks()
    {
        Assert.Equal([602, 0, 0], Assembler.Assemble("BRA end\nHLT\nend HLT"));
    }

    [Theory]
    [InlineData("INP\nFOO 5", "line 2: unknown mnemonic 'FOO'")]
    [InlineData("x MUL 3", "line 1: unknown mnemonic 'MUL'")]
    [InlineData("loop OUTT", "line 1: unknown mnemonic 'OUTT'")]
    [InlineData("10 DAT", "line 1: label '10' must not start with a digit")]
    [InlineData("LDA nowhere", "line 1: undefined label 'nowhere'")]
    [InlineData("a HLT\na HLT", "line 2: duplicate label 'a'")]
    [InlineData("ADD 100", "line 1: address 100 out of range 0-99")]
    [InlineData("DAT 1000", "line 1: value 1000 out of range 0-999")]
    [InlineData("DAT -1", "line 1: value -1 out of range 0-999")]
    [InlineData("STA", "line 1: STA needs an address")]
    [InlineData("OUT 5", "line 1: OUT takes no operand")]
    public void ReportsErrorsWithLineNumbers(string src, string message)
    {
        var e = Assert.Throws<LmcException>(() => Assembler.Assemble(src));
        Assert.Equal(message, e.Message);
    }

    [Fact]
    public void RejectsProgramOver100Mailboxes()
    {
        Assert.Equal(100, Assembler.Assemble(string.Join("\n", Enumerable.Repeat("DAT", 100))).Length);
        var e = Assert.Throws<LmcException>(() => Assembler.Assemble(string.Join("\n", Enumerable.Repeat("DAT", 101))));
        Assert.Equal("line 101: program is longer than 100 mailboxes", e.Message);
    }
}
