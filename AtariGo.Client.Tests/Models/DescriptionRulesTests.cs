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
    [DataRow("AcceptsDescriptionRulesIsValidNull")]
    [DataRow("AcceptsDescriptionRulesIsValidEmpty")]
    [DataRow("AcceptsDescriptionRulesIsValidNew")]
    public void IsValid_OptionalAndWhitespaceDescriptions_AcceptsExpectedConditions(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        observations["AcceptsDescriptionRulesIsValidNull"] = DescriptionRules.IsValid(null);
        observations["AcceptsDescriptionRulesIsValidEmpty"] = DescriptionRules.IsValid(
            string.Empty);
        observations["AcceptsDescriptionRulesIsValidNew"] = DescriptionRules.IsValid(
            new string (' ', 200));
        _ = DescriptionRules.IsValid(new string (' ', 201));
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public void IsValid_OptionalAndWhitespaceDescriptions_RejectsDescriptionRulesIsValidNew()
    {
        _ = DescriptionRules.IsValid(null);
        _ = DescriptionRules.IsValid(string.Empty);
        _ = DescriptionRules.IsValid(new string (' ', 200));
        Assert.IsFalse(DescriptionRules.IsValid(new string (' ', 201)));
    }
}