using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Tests.Models;

[TestClass]
[TestCategory("Unit")]
public sealed class DescriptionRulesTests
{
    [TestMethod]
    [DataRow(99, true)]
    [DataRow(100, true)]
    [DataRow(101, false)]
    public void IsValid_EmojiDescription_RespectsUtf16StorageCapacity(int count, bool expected)
    {
        string description = string.Concat(Enumerable.Repeat("😀", count));

        Assert.AreEqual(expected, DescriptionRules.IsValid(description));
    }

    [TestMethod]
    public void IsValid_NullDescription_ReturnsTrue()
    {
        Assert.IsTrue(DescriptionRules.IsValid(null));
    }

    [TestMethod]
    public void IsValid_EmptyDescription_ReturnsTrue()
    {
        Assert.IsTrue(DescriptionRules.IsValid(string.Empty));
    }

    [TestMethod]
    [DataRow(200, true)]
    [DataRow(201, false)]
    public void IsValid_WhitespaceDescription_EnforcesRawLength(int count, bool expected)
    {
        string description = new string(' ', count);

        Assert.AreEqual(expected, DescriptionRules.IsValid(description));
    }
}