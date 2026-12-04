using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Running;
using RDCore.UnitTesting.Runtime;

namespace RDCore.UnitTesting.Tests.Running;

// run sessions that answer each procedure as a test scripts it, and record what ran: each call as "Procedure" or "Procedure(argument values)", in order,
// and each session they opened. A procedure with no script completes.
internal sealed class ScriptedSessions : ITestRunSessions
{
    private readonly Dictionary<string, Func<IReadOnlyList<RunValue>, HostRunSessionExecuteResult>> _scripts = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Calls { get; } = [];

    public List<IReadOnlyList<RunValue>> Arguments { get; } = [];

    public int Opened { get; private set; }

    public int Closed { get; private set; }

    public ScriptedSessions Answer(string procedure, HostRunSessionExecuteResult execution) => Answer(procedure, _ => execution);

    public ScriptedSessions Answer(string procedure, Func<IReadOnlyList<RunValue>, HostRunSessionExecuteResult> script)
    {
        _scripts[procedure] = script;
        return this;
    }

    public Task<ITestRunSession> OpenAsync(Uri project, CancellationToken token)
    {
        Opened++;
        return Task.FromResult<ITestRunSession>(new Session(this));
    }

    public static HostRunSessionExecuteResult Completed(params RunReport[] reports) => new() { Outcome = ExecutionOutcome.Completed, Reports = [.. reports] };

    // an error raised at a line of module, the test module unless given: one raised in a procedure the test calls is located in that procedure's module.
    public static HostRunSessionExecuteResult Error(int number, int line = 3, string module = "MathTests", params RunReport[] reports) => new()
    {
        Outcome = ExecutionOutcome.RuntimeError, ErrorNumber = number, ErrorMessage = $"error {number}", ErrorLine = line, ErrorModule = module,
        Reports = [.. reports],
    };

    // an End statement: the program ends and the session's module-level state goes.
    public static HostRunSessionExecuteResult Ended() => new() { Outcome = ExecutionOutcome.Halted, SessionReset = true };

    // what RDTest's Assert reported at a line of the test module.
    public static RunReport Report(string kind, string? message = null, int line = 7)
        => new() { Library = AssertReports.Library, Kind = kind, Message = message, ModuleName = "MathTests", Line = line };

    private sealed class Session(ScriptedSessions sessions) : ITestRunSession
    {
        public Task<HostRunSessionExecuteResult> ExecuteAsync(string module, string procedure, IReadOnlyList<RunValue> arguments, CancellationToken token)
        {
            sessions.Calls.Add(arguments.Count == 0 ? procedure : $"{procedure}({string.Join(", ", arguments.Select(argument => argument.Value))})");
            sessions.Arguments.Add(arguments);
            return Task.FromResult(sessions._scripts.TryGetValue(procedure, out var script) ? script(arguments) : Completed());
        }

        public ValueTask DisposeAsync()
        {
            sessions.Closed++;
            return ValueTask.CompletedTask;
        }
    }
}
