namespace RDCore.UnitTesting.Runtime;

// what RDTest's Assert reports to the test runner as a test runs: the library its reports carry, and their kinds.
internal static class AssertReports
{
    public const string Library = "RDTest";

    public const string Passed = "Passed";
    public const string Failed = "Failed";
    public const string Inconclusive = "Inconclusive";
}
