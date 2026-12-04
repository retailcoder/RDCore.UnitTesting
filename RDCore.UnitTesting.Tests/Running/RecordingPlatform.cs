using MediatR;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Running;

namespace RDCore.UnitTesting.Tests.Running;

// the language server, as the extension's requests reach it: it answers rdcore/workspace/modules with the workspace the test gives, opens run session "s1",
// answers each execute as the test scripts it, and records every request, in order. A request sent with a cancelled token is never sent, as on the wire.
internal sealed class RecordingPlatform : IPlatformRequests
{
    public List<object> Sent { get; } = [];

    public WorkspaceModulesPayload Workspace { get; set; } = new([]);

    public Func<RunExecuteParams, CancellationToken, HostRunSessionExecuteResult> Execute { get; set; }
        = (_, _) => new HostRunSessionExecuteResult { Outcome = ExecutionOutcome.Completed };

    public Task<TResult> SendRequestAsync<TParams, TResult>(TParams request, CancellationToken token) where TParams : IRequest<TResult>
    {
        token.ThrowIfCancellationRequested();
        Sent.Add(request!);
        object answer = request switch
        {
            WorkspaceModulesParams => PlatformJsonEnvelope.Of(Workspace),
            RunOpenParams => new HostRunSessionOpenResult { SessionId = "s1" },
            RunExecuteParams execute => Execute(execute, token),
            RunCloseParams => new HostRunSessionCloseResult { Closed = true },
            _ => throw new AssertFailedException($"the extension sent {request}"),
        };

        return Task.FromResult((TResult)answer);
    }
}
