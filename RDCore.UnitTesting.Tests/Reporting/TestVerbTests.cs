using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Commands;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.SDK.Workspace;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Tests.Running;

namespace RDCore.UnitTesting.Tests.Reporting;

/// <summary>
/// `rdc test` as rdc runs it through the language server: the workspace's modules read from the language server, over the payloads the wire carries, the
/// tests found in them, and each project's tests run in sessions of that project.
/// </summary>
[TestClass]
public sealed class TestVerbTests
{
    private static readonly Uri ProjectFile = new("file:///c:/tests/Tests.rdproj");

    // a workspace of one project, whose test module MathTests has Adds, which passes, and Divides, whose Assert fails.
    private static RecordingPlatform Platform()
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds")
            .Annotate(TestAnnotations.TestMethod).Procedure("Divides");
        var document = new DiagnoseDocumentPayload(TestModules.File, 1, module.Parse) { ModuleName = "MathTests", ModuleKind = ModuleType.StdModule };
        return new RecordingPlatform
        {
            Workspace = new WorkspaceModulesPayload([new DiagnoseProjectModulesPayload(ProjectFile, new RDCoreProject { Name = "Tests" }, [document])]),
            Execute = (execute, _) => new HostRunSessionExecuteResult
            {
                Outcome = ExecutionOutcome.Completed,
                Reports = execute.EntryPoint == "Divides"
                    ? [new RunReport { Library = "RDTest", Kind = "Failed", Message = "expected 3, actual 4", ModuleName = "MathTests", Line = 9 }]
                    : [],
            },
        };
    }

    [TestMethod]
    public async Task TheWorkspacesTests_RunInSessionsOfTheirProject_AndTheReportIsWrittenWhereRdcRan()
    {
        var platform = Platform();
        var folder = Path.Combine(Path.GetTempPath(), $"rdtest-{Guid.NewGuid():N}");
        using var output = new StringWriter();
        try
        {
            var run = new CliVerbRun(["c:/tests", "--report", "junit", Path.Combine("out", "tests.xml")], output, TextWriter.Null)
            {
                Workspace = "c:/tests", WorkingFolder = folder,
            };

            var exit = await new TestVerb(platform).ExecuteAsync(run, CancellationToken.None);

            Assert.AreEqual(TestSummary.TestsFailed, exit);
            Assert.IsInstanceOfType<WorkspaceModulesParams>(platform.Sent[0], "the modules come from the language server, first");
            Assert.AreEqual(ProjectFile, platform.Sent.OfType<RunOpenParams>().Single().ProjectUri);
            CollectionAssert.AreEqual(new[] { "Adds", "Divides" }, platform.Sent.OfType<RunExecuteParams>().Select(execute => execute.EntryPoint).ToArray());
            Assert.AreEqual("Passed: 1, Failed: 1, Skipped: 0", output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[^1]);
            Assert.IsTrue(File.Exists(Path.Combine(folder, "out", "tests.xml")), "a relative report path is the working folder's");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [TestMethod]
    public async Task ArgumentsItDoesNotTake_ExitWithTwo_SayingWhy_AndRunNothing()
    {
        var platform = Platform();
        using var error = new StringWriter();

        var exit = await new TestVerb(platform).ExecuteAsync(new CliVerbRun(["c:/tests", "--report", "html", "out.html"], TextWriter.Null, error),
            CancellationToken.None);

        Assert.AreEqual(TestSummary.BadArguments, exit);
        StringAssert.Contains(error.ToString(), "html");
        Assert.IsEmpty(platform.Sent);
    }

    [TestMethod]
    public void TheExtension_DeclaresTheVerb_WithItsSummaryInEachLanguage_AndTheServicesItUses()
    {
        var extension = typeof(UnitTestingExtensionApp).Assembly;

        var verb = ProvidedCliVerbs.Reflect(extension).Single();

        Assert.AreEqual(("test", CliVerbWorkspace.FirstArgument), (verb.Name, verb.Workspace));
        CollectionAssert.IsSubsetOf(new[] { "en", "fr" }, verb.Summaries.Keys.ToArray());
        CollectionAssert.IsSubsetOf(new[] { PlatformService.NameOf<WorkspaceModules>(), PlatformService.NameOf<RunProcedures>() },
            UsedPlatformServices.Reflect(extension).ToArray());
    }
}
