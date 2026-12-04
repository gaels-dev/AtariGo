using System.Diagnostics;
using System.IO;

using AtariGo.Client.Services.Diagnostics;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class ClientFileTraceListenerTests
{
    [TestMethod]
    [DataRow("ContainsContent")]
    [DataRow("ContainsContent2")]
    public void TraceEvent_FormattedFailure_ContainsExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (string? Value0, string? Value1)>();
        string path = Path.GetTempFileName();
        try
        {
            using (var listener = new ClientFileTraceListener(path))
            {
                listener.TraceEvent(
                    null,
                    "test",
                    TraceEventType.Warning,
                    0,
                    "Friend request failed: {0}.",
                    "Unavailable");
            }

            string content = File.ReadAllText(path);
            observations["ContainsContent"] = (content, "-06:00");
            observations["ContainsContent2"] = (
                content,
                "Warning: Friend request failed: Unavailable.");
        }
        finally
        {
            File.Delete(path);
        }

        (string? actualObservation, string? expectedObservation) = observations[observationName];
        StringAssert.Contains(actualObservation, expectedObservation);
    }
}