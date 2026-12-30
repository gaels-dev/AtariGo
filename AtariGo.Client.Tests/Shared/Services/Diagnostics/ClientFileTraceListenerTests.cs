using System.Diagnostics;
using System.IO;

using AtariGo.Client.Shared.Services.Diagnostics;

namespace AtariGo.Client.Tests.Shared.Services.Diagnostics;

[TestClass]
[TestCategory("Integration")]
public sealed class ClientFileTraceListenerTests
{
    [TestMethod]
    [DataRow("-06:00")]
    [DataRow("[Warning] AtariGo.Client")]
    [DataRow("  Friend request failed: Unavailable.")]
    public void TraceEvent_FormattedFailure_PersistsExpectedDetail(string expectedDetail)
    {
        string path = Path.GetTempFileName();
        try
        {
            using (ClientFileTraceListener listener = new ClientFileTraceListener(path))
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

            StringAssert.Contains(content, expectedDetail);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
