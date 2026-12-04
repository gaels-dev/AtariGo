using System.Globalization;
using AtariGo.Client.Models;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class ReportPlayerDialogViewModelTests
{
    [TestMethod]
    [DataRow(199, true, "MatchesModelMaximumDetailsLength")]
    [DataRow(200, true, "MatchesModelMaximumDetailsLength")]
    [DataRow(201, false, "MatchesModelMaximumDetailsLength")]
    [DataRow(2000, false, "MatchesModelMaximumDetailsLength")]
    [DataRow(199, true, "MatchesModelCanSubmit")]
    [DataRow(200, true, "MatchesModelCanSubmit")]
    [DataRow(201, false, "MatchesModelCanSubmit")]
    [DataRow(2000, false, "MatchesModelCanSubmit")]
    [DataRow(199, true, "MatchesModelDetailsLength")]
    [DataRow(200, true, "MatchesModelDetailsLength")]
    [DataRow(201, false, "MatchesModelDetailsLength")]
    [DataRow(2000, false, "MatchesModelDetailsLength")]
    public async Task SubmitCommand_DescriptionBoundary_MatchesExpectedValuesAsync(
        int length,
        bool accepted,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
            "Target",
            1,
            client);
        model.Details = new string ('ñ', length);
        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);
        observations["MatchesModelMaximumDetailsLength"] = (
            (object? )(200),
            (object? )(model.MaximumDetailsLength));
        observations["MatchesModelCanSubmit"] = (
            (object? )(!accepted),
            (object? )(model.CanSubmit));
        if (accepted)
        {
        }
        else
        {
        }

        observations["MatchesModelDetailsLength"] = (
            (object? )(length),
            (object? )(model.Details.Length));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(199, true, "MatchesClientCalls")]
    [DataRow(200, true, "MatchesClientCalls")]
    [DataRow(199, true, "MatchesClientReceivedDraftDescription")]
    [DataRow(200, true, "MatchesClientReceivedDraftDescription")]
    [DataRow(201, false, "MatchesClientCalls2")]
    [DataRow(2000, false, "MatchesClientCalls2")]
    public async Task SubmitCommand_DescriptionBoundary_MatchesExpectedValues2Async(
        int length,
        bool accepted,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesClientCalls"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesClientReceivedDraftDescription"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesClientCalls2"] = new List<(object? Value0, object? Value1)>()
        };
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
            "Target",
            1,
            client);
        model.Details = new string ('ñ', length);
        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);
        if (accepted)
        {
            observations["MatchesClientCalls"].Add(((object? )(1), (object? )(client.Calls)));
            observations["MatchesClientReceivedDraftDescription"].Add(
                ((object? )(model.Details), (object? )(client.ReceivedDraft!.Description)));
        }
        else
        {
            observations["MatchesClientCalls2"].Add(((object? )(0), (object? )(client.Calls)));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(201, false)]
    [DataRow(2000, false)]
    public async Task
        SubmitCommand_DescriptionBoundary_AcceptsModelStatusMessageContainsStringComparisonAsync(
        int length,
        bool accepted)
    {
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
            "Target",
            1,
            client);
        model.Details = new string ('ñ', length);
        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);
        if (accepted)
        {
        }
        else
        {
            Assert.IsTrue(model.StatusMessage.Contains("200", StringComparison.Ordinal));
        }
    }


    [TestMethod]
    [DataRow("AcceptsModelStatusMessageContainsStringComparison")]
    [DataRow("AcceptsModelCanSubmit")]
    public async Task SubmitCommand_ServerRejectsLength_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubReportClient client = new StubReportClient
        {
            ResponseStatus = PlayerReportStatus.DescriptionTooLong
        };
        using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
            "Target",
            1,
            client);
        model.Details = "Report details";
        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);
        bool? actualObservation = observationName switch
        {
            "AcceptsModelStatusMessageContainsStringComparison" => model.StatusMessage.Contains(
                "200",
                StringComparison.Ordinal),
            "AcceptsModelCanSubmit" => model.CanSubmit,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task SubmitCommand_ServerRejectsLength_MatchesModelDetailsAsync()
    {
        StubReportClient client = new StubReportClient
        {
            ResponseStatus = PlayerReportStatus.DescriptionTooLong
        };
        using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
            "Target",
            1,
            client);
        model.Details = "Report details";
        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);
        Assert.AreEqual("Report details", model.Details);
    }


    [TestMethod]
    [DataRow("en", "characters", "AcceptsModelDetailsLengthLabelContainsStringComparison")]
    [DataRow("es", "caracteres", "AcceptsModelDetailsLengthLabelContainsStringComparison")]
    [DataRow("de", "Zeichen", "AcceptsModelDetailsLengthLabelContainsStringComparison")]
    [DataRow("en", "characters", "AcceptsDetailsLengthLabelContainsExpectedWordStringComparison")]
    [DataRow("es", "caracteres", "AcceptsDetailsLengthLabelContainsExpectedWordStringComparison")]
    [DataRow("de", "Zeichen", "AcceptsDetailsLengthLabelContainsExpectedWordStringComparison")]
    public void DetailsLengthLabel_SupportedCulture_AcceptsExpectedConditions(
        string culture,
        string expectedWord,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using ReportPlayerDialogViewModel model = new ReportPlayerDialogViewModel(
                "Target",
                1,
                new StubReportClient());
            model.Details = "á\r\n😀";
            observations["AcceptsModelDetailsLengthLabelContainsStringComparison"] = model.DetailsLengthLabel.Contains(
                "5/200",
                StringComparison.Ordinal);
            observations["AcceptsDetailsLengthLabelContainsExpectedWordStringComparison"] = model.DetailsLengthLabel.Contains(
                expectedWord,
                StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }
}