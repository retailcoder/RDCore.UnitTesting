using System.Collections.Immutable;

namespace RDCore.UnitTesting.Running;

// a test run's outcome. Failed is a failed Assert, or a test that did not run as it should: an unhandled error, an expected error that was not raised, a
// setup that failed. Inconclusive is what Assert.Inconclusive says; Ignored is a test that '@IgnoreTest keeps from running.
internal enum TestOutcome
{
    Passed,
    Failed,
    Inconclusive,
    Ignored,
}

// why a failed test failed: an Assert said so, or the run raised an error the test did not expect (an error of the test, of its setup or of its cleanup).
internal enum FailureKind
{
    None,
    Assert,
    Error,
}

// one run of a test: a row of a test that has rows. ErrorNumber is the error that failed it, 0 for a failed Assert; Line is where it failed, zero-based,
// in the source of LineModule, which is the module the error was raised in or the Assert called from, not always the test's; -1 when nothing located it.
internal sealed record class TestRunResult(string Module, string Test, int? Row, string DisplayName, string? Category, TestOutcome Outcome)
{
    public FailureKind Failure { get; init; }

    public string? Message { get; init; }

    public int ErrorNumber { get; init; }

    public int Line { get; init; } = -1;

    public string LineModule { get; init; } = string.Empty;

    public long DurationMilliseconds { get; init; }

    public ImmutableArray<string> Output { get; init; } = [];
}

// the results of a module's run, in the order its tests ran.
internal sealed record class ModuleResult(string Module, Uri Uri, ImmutableArray<TestRunResult> Tests);
