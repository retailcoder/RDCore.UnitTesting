using RDCore.SDK.Platform.Protocol;

namespace RDCore.UnitTesting.Running;

// opens the run session of one test module: a session of its own, composed from the project as the environment host has it (U7, a fresh session per
// module). The platform's run requests are behind it.
internal interface ITestRunSessions
{
    Task<ITestRunSession> OpenAsync(Uri project, CancellationToken token);
}

// a run session: the module's procedures run in it one at a time, and its module-level state lasts from one to the next until an End statement or a
// cancel resets it. Disposing it closes it.
internal interface ITestRunSession : IAsyncDisposable
{
    Task<TestExecution> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token);
}

// what a procedure's run answered: how it ended, what RDTest reported as it ran, in call order, and whether the run reset the session.
internal sealed record class TestExecution(ExecuteResult Result, IReadOnlyList<TestReport> Reports, bool SessionReset);

// what an Assert call said as the test ran: its kind (TestReportKinds), its message, and the line of the call (zero-based) in ModuleName.
internal sealed record class TestReport(string Kind, string? Message, string ModuleName, int Line);

// the kinds of report RDTest's Assert makes, as its provider names them.
internal static class TestReportKinds
{
    public const string Passed = "Passed";
    public const string Failed = "Failed";
    public const string Inconclusive = "Inconclusive";
}
