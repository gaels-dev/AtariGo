using AtariGo.Server.Infrastructure.Diagnostics;

namespace AtariGo.Server.Tests.Infrastructure.Diagnostics;

[TestClass]
[TestCategory("Integration")]
public sealed class ServerLogFileWriterTests
{
    [TestMethod]
    public async Task DisposeAsync_UnavailableDirectory_DoesNotFailApplicationShutdownAsync()
    {
        // Arrange
        string path = Path.GetTempFileName();
        const string originalContents = "Existing file";
        try
        {
            await File.WriteAllTextAsync(path, originalContents);

            // Act
            await using (var writer = new ServerLogFileWriter(path))
            {
                writer.Enqueue("Test log entry");
            }

            // Assert
            Assert.AreEqual(originalContents, await File.ReadAllTextAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
