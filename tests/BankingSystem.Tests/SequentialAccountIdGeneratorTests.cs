using BankingSystem.Domain;
using BankingSystem.Repository;

namespace BankingSystem.Tests;

public sealed class SequentialAccountIdGeneratorTests
{
    [Fact]
    [Trait("TC", "TC-16")]
    public void Next_OnANewGenerator_IssuesIdentitiesFromOne()
    {
        var generator = new SequentialAccountIdGenerator();

        string[] issued = [generator.Next().Value, generator.Next().Value, generator.Next().Value];

        Assert.Equal(["00000001", "00000002", "00000003"], issued);
    }

    [Fact]
    [Trait("TC", "TC-16")]
    public void Next_CalledRepeatedly_IssuesStrictlyIncreasingIdentities()
    {
        var generator = new SequentialAccountIdGenerator();

        var issued = Enumerable.Range(0, 1_000).Select(_ => generator.Next().Value).ToArray();

        Assert.All(issued.Zip(issued.Skip(1)), pair =>
            Assert.True(string.CompareOrdinal(pair.First, pair.Second) < 0, $"{pair.First} before {pair.Second}"));
    }

    [Theory]
    [Trait("TC", "TC-16")]
    [InlineData("00000001", "00000002")]
    [InlineData("00000009", "00000010")]
    [InlineData("09999999", "10000000")]
    public void Next_PrimedWithAnIdentity_IssuesItAndThenItsSuccessor(string first, string successor)
    {
        var generator = new SequentialAccountIdGenerator(new AccountId(first));

        string[] issued = [generator.Next().Value, generator.Next().Value];

        Assert.Equal([first, successor], issued);
    }

    [Fact]
    [Trait("TC", "TC-17")]
    public void Next_PrimedAtTheLastIdentity_IssuesIt()
    {
        var generator = new SequentialAccountIdGenerator(new AccountId("99999999"));

        Assert.Equal("99999999", generator.Next().Value);
    }

    [Fact]
    [Trait("TC", "TC-17")]
    public void Next_AfterTheLastIdentity_IsRejected()
    {
        var generator = new SequentialAccountIdGenerator(new AccountId("99999999"));
        generator.Next();

        Assert.Throws<AccountIdSpaceExhaustedException>(() => generator.Next());
    }

    [Fact]
    [Trait("TC", "TC-17")]
    public void Next_OnceExhausted_KeepsRejecting()
    {
        var generator = new SequentialAccountIdGenerator(new AccountId("99999999"));
        generator.Next();
        Assert.Throws<AccountIdSpaceExhaustedException>(() => generator.Next());

        Assert.Throws<AccountIdSpaceExhaustedException>(() => generator.Next());
    }
}
