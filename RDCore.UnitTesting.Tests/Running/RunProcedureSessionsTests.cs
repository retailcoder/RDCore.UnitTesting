using MediatR;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Running;

namespace RDCore.UnitTesting.Tests.Running;

/// <summary>
/// A test module's run over the platform's RunProcedures requests: a session opened for the module, each procedure executed in it, and the session closed
/// once the module ran, whatever happened. The language server is a fake that records what it is sent.
/// </summary>
[TestClass]
public sealed class RunProcedureSessionsTests
{
    private static readonly Uri Project = new("file:///c:/tests/Tests.rdproj");

    // the language server: it opens session "s1", answers each execute as the test scripts it, and records every request.
    private sealed class RecordingServer : IPlatformRequests
    {
        public List<object> Sent { get; } = [];

        public Func<RunExecuteParams, CancellationToken, HostRunSessionExecuteResult> Execute { get; set; }
            = (_, _) => new HostRunSessionExecuteResult { Outcome = ExecutionOutcome.Completed };

        public Task<TResult> SendAsync<TParams, TResult>(TParams request, CancellationToken token) where TParams : IRequest<TResult>
        {
            // as a request sent with a cancelled token is: never sent.
            token.ThrowIfCancellationRequested();
            Sent.Add(request!);
            object answer = request switch
            {
                RunOpenParams => new HostRunSessionOpenResult { SessionId = "s1" },
                RunExecuteParams execute => Execute(execute, token),
                RunCloseParams => new HostRunSessionCloseResult { Closed = true },
                _ => throw new AssertFailedException($"the runner sent {request}"),
            };

            return Task.FromResult((TResult)answer);
        }
    }

    private static ModulePlan Module(params string[] tests)
        => new("MathTests", new Uri("file:///c:/tests/MathTests.bas"), [], [], [], [],
            [.. tests.Select(test => new TestPlan(test, null, false, [new TestRow(null, test, [new RunValue("Long", "42")])], null))]);

    private static string Describe(object request) => request switch
    {
        RunOpenParams open => $"open {open.ProjectUri}",
        RunExecuteParams execute => $"execute {execute.SessionId} {execute.ModuleName}.{execute.EntryPoint}({string.Join(", ", execute.Arguments)})",
        RunCloseParams close => $"close {close.SessionId}",
        _ => request.ToString() ?? string.Empty,
    };

    [TestMethod]
    public async Task AModule_RunsInASessionOfItsProject_WhichClosesOnceTheModuleRan()
    {
        var server = new RecordingServer();

        await new TestRunner(new RunProcedureSessions(server)).RunAsync(Project, Module("Adds"), CancellationToken.None);

        CollectionAssert.AreEqual(new[]
        {
            $"open {Project}",
            $"execute s1 MathTests.Adds({new RunValue("Long", "42")})",
            "close s1",
        }, server.Sent.Select(Describe).ToArray());
    }

    [TestMethod]
    public async Task ATestsOutcome_IsWhatRDTestReported_AndNoOtherLibrary()
    {
        var server = new RecordingServer
        {
            Execute = (_, _) => new HostRunSessionExecuteResult
            {
                Outcome = ExecutionOutcome.Completed,
                Reports =
                [
                    new RunReport { Library = "OtherLib", Kind = "Failed", Message = "not a test's", ModuleName = "MathTests", Line = 3 },
                    new RunReport { Library = "RDTest", Kind = "Failed", Message = "expected 3, actual 4", ModuleName = "MathTests", Line = 11 },
                ],
            },
        };

        var test = (await new TestRunner(new RunProcedureSessions(server)).RunAsync(Project, Module("Adds"), CancellationToken.None)).Tests.Single();

        Assert.AreEqual((TestOutcome.Failed, FailureKind.Assert, "expected 3, actual 4", 11), (test.Outcome, test.Failure, test.Message, test.Line));
    }

    [TestMethod]
    public async Task ARunThatEndedTheProgram_ResetsTheSession_AsTheHostSaid()
    {
        var server = new RecordingServer
        {
            Execute = (execute, _) => new HostRunSessionExecuteResult
            {
                Outcome = execute.EntryPoint == "Ends" ? ExecutionOutcome.Halted : ExecutionOutcome.Completed, SessionReset = execute.EntryPoint == "Ends",
            },
        };
        var module = Module("Ends", "After") with { ModuleInitialize = ["ModuleInitialize"] };

        await new TestRunner(new RunProcedureSessions(server)).RunAsync(Project, module, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "ModuleInitialize", "Ends", "ModuleInitialize", "After" },
            server.Sent.OfType<RunExecuteParams>().Select(execute => execute.EntryPoint).ToArray(), "the module is initialized again after the reset");
    }

    [TestMethod]
    public async Task ACancelledRun_StillClosesItsSession()
    {
        using var cancel = new CancellationTokenSource();
        var server = new RecordingServer
        {
            Execute = (_, token) =>
            {
                cancel.Cancel();
                token.ThrowIfCancellationRequested();
                throw new AssertFailedException("the run's token is the one cancelled");
            },
        };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new TestRunner(new RunProcedureSessions(server)).RunAsync(Project, Module("Adds"), cancel.Token));

        Assert.AreEqual("close s1", Describe(server.Sent.Last()));
    }
}
