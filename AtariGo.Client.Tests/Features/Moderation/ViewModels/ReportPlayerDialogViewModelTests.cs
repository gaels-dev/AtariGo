using System.Globalization;

using AtariGo.Client.Features.Moderation.Models;
using AtariGo.Client.Features.Moderation.ViewModels;
using AtariGo.Client.Tests.Features.Moderation.Services;
using AtariGo.Client.Tests.Shared.Commands;

namespace AtariGo.Client.Tests.Features.Moderation.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class ReportPlayerDialogViewModelTests
{
    [TestMethod]
    public void MaximumDetailsLength_NewDialog_IsTwoHundred()
    {
        using ReportPlayerDialogViewModel model = CreateModel(new StubReportClient());

        Assert.AreEqual(200, model.MaximumDetailsLength);
    }

    [TestMethod]
    [DataRow(199)]
    [DataRow(200)]
    public async Task SubmitCommand_AllowedLength_SendsOnceAsync(int length)
    {
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual(1, client.Calls);
    }

    [TestMethod]
    [DataRow(199)]
    [DataRow(200)]
    public async Task SubmitCommand_AllowedLength_SendsDescriptionAsync(int length)
    {
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual(model.Details, client.ReceivedDraft?.Description);
    }

    [TestMethod]
    [DataRow(201)]
    [DataRow(2000)]
    public async Task SubmitCommand_ExcessiveLength_DoesNotSendAsync(int length)
    {
        StubReportClient client = new StubReportClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual(0, client.Calls);
    }

    [TestMethod]
    [DataRow(201)]
    [DataRow(2000)]
    public async Task SubmitCommand_ExcessiveLength_ShowsLimitAsync(int length)
    {
        using ReportPlayerDialogViewModel model = CreateModel(new StubReportClient());
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        StringAssert.Contains(model.StatusMessage, "200");
    }

    [TestMethod]
    [DataRow(199, false)]
    [DataRow(200, false)]
    [DataRow(201, true)]
    [DataRow(2000, true)]
    public async Task SubmitCommand_DescriptionBoundary_SetsAvailabilityAsync(
        int length,
        bool expectedCanSubmit)
    {
        using ReportPlayerDialogViewModel model = CreateModel(new StubReportClient());
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual(expectedCanSubmit, model.CanSubmit);
    }

    [TestMethod]
    [DataRow(199)]
    [DataRow(200)]
    [DataRow(201)]
    [DataRow(2000)]
    public async Task SubmitCommand_DescriptionBoundary_PreservesTextLengthAsync(int length)
    {
        using ReportPlayerDialogViewModel model = CreateModel(new StubReportClient());
        model.Details = new string('ñ', length);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual(length, model.Details.Length);
    }

    [TestMethod]
    public async Task SubmitCommand_ServerRejectsLength_ShowsLimitAsync()
    {
        StubReportClient client = CreateRejectingClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = "Report details";

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        StringAssert.Contains(model.StatusMessage, "200");
    }

    [TestMethod]
    public async Task SubmitCommand_ServerRejectsLength_PreservesTextAsync()
    {
        StubReportClient client = CreateRejectingClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = "Report details";

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.AreEqual("Report details", model.Details);
    }

    [TestMethod]
    public async Task SubmitCommand_ServerRejectsLength_AllowsRetryAsync()
    {
        StubReportClient client = CreateRejectingClient();
        using ReportPlayerDialogViewModel model = CreateModel(client);
        model.Details = "Report details";

        await CommandExecution.ExecuteAsync(model.SubmitCommand, null);

        Assert.IsTrue(model.CanSubmit);
    }

    [TestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public void DetailsLengthLabel_SupportedCulture_ShowsCharacterCount(string culture)
    {
        string label = ReadLocalizedLabel(culture);

        StringAssert.Contains(label, "5/200");
    }

    [TestMethod]
    [DataRow("en", "characters")]
    [DataRow("es", "caracteres")]
    [DataRow("de", "Zeichen")]
    public void DetailsLengthLabel_SupportedCulture_ShowsLocalizedWord(
        string culture,
        string expectedWord)
    {
        string label = ReadLocalizedLabel(culture);

        StringAssert.Contains(label, expectedWord);
    }

    private static ReportPlayerDialogViewModel CreateModel(StubReportClient client)
    {
        return new ReportPlayerDialogViewModel("Target", 1, client);
    }

    private static StubReportClient CreateRejectingClient()
    {
        return new StubReportClient { ResponseStatus = PlayerReportStatus.DescriptionTooLong };
    }

    private static string ReadLocalizedLabel(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using ReportPlayerDialogViewModel model = CreateModel(new StubReportClient());
            model.Details = "á\r\n😀";
            return model.DetailsLengthLabel;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
