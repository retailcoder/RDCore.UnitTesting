using RDCore.SDK.Extensibility;
using RDCore.SDK.Platform.Protocol;

namespace RDCore.UnitTesting.Running;

// a test module's run sessions, over the platform's RunProcedures service: each one a session of its project, whose outcome is what RDTest reported.
internal sealed class PlatformTestSessions(IPlatformRequests requests) : ITestRunSessions
{
    // the library whose reports are a test's outcome: RDTest's Assert. Another extension's library reports to that extension.
    private const string Library = "RDTest";

    private readonly RunProcedureSessions sessions = new(requests);

    public async Task<ITestRunSession> OpenAsync(Uri project, CancellationToken token) => new Session(await sessions.OpenAsync(project, token));

    private sealed class Session(RunProcedureSession session) : ITestRunSession
    {
        public async Task<TestExecution> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token)
        {
            var result = await session.ExecuteAsync(module, procedure, arguments, token);
            var reports = result.ReportsOf(Library).Select(report => new TestReport(report.Kind, report.Message, report.ModuleName, report.Line)).ToArray();
            return new TestExecution(result, reports, result.SessionReset);
        }

        public ValueTask DisposeAsync() => session.DisposeAsync();
    }
}
