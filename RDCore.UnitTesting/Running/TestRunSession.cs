using RDCore.SDK.Platform.Components;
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
    Task<HostRunSessionExecuteResult> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token);
}
