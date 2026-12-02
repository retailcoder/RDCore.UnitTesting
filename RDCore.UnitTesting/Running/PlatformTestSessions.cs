using RDCore.SDK.Extensibility;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;

namespace RDCore.UnitTesting.Running;

// a test module's run sessions, over the platform's RunProcedures service: each one a session of its project.
internal sealed class PlatformTestSessions(IPlatformRequests requests) : ITestRunSessions
{
    private readonly RunProcedureSessions sessions = new(requests);

    public async Task<ITestRunSession> OpenAsync(Uri project, CancellationToken token) => new Session(await sessions.OpenAsync(project, token));

    private sealed class Session(RunProcedureSession session) : ITestRunSession
    {
        public Task<HostRunSessionExecuteResult> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token)
            => session.ExecuteAsync(module, procedure, arguments, token);

        public ValueTask DisposeAsync() => session.DisposeAsync();
    }
}
