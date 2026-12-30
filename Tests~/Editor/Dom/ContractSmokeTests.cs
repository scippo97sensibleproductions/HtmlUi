using NUnit.Framework;

namespace HtmlUi.Tests.Dom;

/// <summary>Proves the runner works before the real contract tests land.</summary>
[TestFixture]
internal class ContractSmokeTests
{
    /// <summary>Runner works.</summary>
    [Test]
    public void RunnerWorks()
    {
        Assert.Pass();
    }

    /// <summary>Addition works.</summary>
    [TestCase(1, 1, 2)]
    [TestCase(2, 3, 5)]
    public void AdditionWorks(int a, int b, int expected)
    {
        Assert.AreEqual(expected, a + b);
    }
}
