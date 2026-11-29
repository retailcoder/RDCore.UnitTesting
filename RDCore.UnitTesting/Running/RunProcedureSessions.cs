using MediatR;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;

namespace RDCore.UnitTesting.Running;

// the requests the extension sends the language server (RDCoreServerApp.SendRequestAsync).
internal interface IPlatformRequests
{
    Task<TResult> SendAsync<TParams, TResult>(TParams request, CancellationToken token) where TParams : IRequest<TResult>;
}

// run sessions of the platform's RunProcedures service: rdcore/run/open, execute and close, which the language server relays to the environment host.
internal sealed class RunProcedureSessions(IPlatformRequests requests) : ITestRunSessions
{
    // the library whose reports are a test's outcome: RDTest's Assert. Another extension's library reports to that extension.
    private const string Library = "RDTest";

    public async Task<ITestRunSession> OpenAsync(Uri project, CancellationToken token)
    {
        var opened = await requests.SendAsync<RunOpenParams, HostRunSessionOpenResult>(new RunOpenParams { ProjectUri = project }, token);
        return new Session(requests, opened.SessionId);
    }

    private sealed class Session(IPlatformRequests requests, string id) : ITestRunSession
    {
        public async Task<TestExecution> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token)
        {
            var run = new RunExecuteParams { SessionId = id, ModuleName = module, EntryPoint = procedure, Arguments = arguments };
            var result = await requests.SendAsync<RunExecuteParams, HostRunSessionExecuteResult>(run, token);
            var reports = result.Reports
                .Where(report => string.Equals(report.Library, Library, StringComparison.OrdinalIgnoreCase))
                .Select(report => new TestReport(report.Kind, report.Message, report.ModuleName, report.Line))
                .ToArray();
            return new TestExecution(result, reports, result.SessionReset);
        }

        // the session closes once its module ran, whatever the run's outcome: a cancelled run included, so the close is not cancelled with it.
        public async ValueTask DisposeAsync()
            => await requests.SendAsync<RunCloseParams, HostRunSessionCloseResult>(new RunCloseParams { SessionId = id }, CancellationToken.None);
    }
}
