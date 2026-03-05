using Lmc.Core;

namespace Lmc.Tests;

/// <summary>Golden runs: each sample program with known inputs and expected outputs.</summary>
public class SampleTests
{
    static List<int> Run(string name, params int[] input)
    {
        string src = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name));
        return new Machine(Assembler.Assemble(src), input).Run();
    }

    [Theory]
    [InlineData(14, 23, 37)]
    [InlineData(0, 0, 0)]
    [InlineData(600, 450, 50)] // 1050 wraps to 50
    public void Add(int a, int b, int sum) => Assert.Equal([sum], Run("add.lmc", a, b));

    [Theory]
    [InlineData(81, 26, 55)]
    [InlineData(40, 40, 0)]
    [InlineData(3, 9, 994)] // -6 shows as 994
    public void Subtract(int a, int b, int diff) => Assert.Equal([diff], Run("subtract.lmc", a, b));

    [Theory]
    [InlineData(12, 5, 8, 12)]
    [InlineData(5, 12, 8, 12)]
    [InlineData(5, 8, 12, 12)]
    [InlineData(7, 7, 3, 7)]
    [InlineData(2, 9, 9, 9)]
    [InlineData(0, 0, 0, 0)]
    public void Max3(int a, int b, int c, int max) => Assert.Equal([max], Run("max3.lmc", a, b, c));

    [Theory]
    [InlineData(4, 17, 9)]
    [InlineData(17, 9, 4)]
    [InlineData(9, 4, 17)]
    [InlineData(6, 6, 2)]
    [InlineData(2, 6, 6)]
    [InlineData(0, 0, 0)]
    [InlineData(0, 999, 0)]
    public void Sort3(int a, int b, int c)
    {
        int[] expected = new[] { a, b, c }.OrderDescending().ToArray();
        Assert.Equal(expected, Run("sort3.lmc", a, b, c));
    }

    [Fact]
    public void Odds()
    {
        var expected = Enumerable.Range(0, 50).Select(k => 2 * k + 1);
        Assert.Equal(expected, Run("odds.lmc"));
    }

    [Fact]
    public void Squares()
    {
        var expected = Enumerable.Range(1, 20).Select(k => k * k); // 1, 4, ..., 400
        var output = Run("squares.lmc");
        Assert.Equal(expected, output);
        Assert.Equal(400, output[^1]);
    }
}
