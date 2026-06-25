// Marker for tests that target Program via WebApplicationFactory<Program>.
// Program in src/Api is internal; this partial declaration exposes it to the test assembly.
namespace Wallet.Organization.Tests.Common;

public partial class Program;

/// <summary>
///     Base class for pure unit tests. No I/O, no DB, no HTTP.
///     Convention reminder (per AGENTS.md):
///     - AAA pattern with blank lines between Arrange / Act / Assert.
///     - Use Moq for dependencies, FluentAssertions for readable assertions.
/// </summary>
public abstract class UnitTestBase
{
    protected const string TestConventionReminder =
        "Arrange / Act / Assert — separated by blank lines. One behavior per test.";
}
