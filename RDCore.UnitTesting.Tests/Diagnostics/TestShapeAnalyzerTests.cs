using RDCore.SDK.Model;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Protocol;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Diagnostics;

// what keeps a procedure of a test module from running as its annotations say: a test, or a setup or cleanup procedure, that is not a Sub (RDT00001); a
// test with a required parameter and no row (RDT00002); a row that does not fit the test's parameters (RDT00003); a test, or a setup or cleanup
// procedure, that is not Public (RDT00009). Each module is '@TestModule on line 0, then the procedure's annotations from line 2, then the procedure.
[TestClass]
public sealed class TestShapeAnalyzerTests
{
    private static readonly TestShapeAnalyzer Analyzer = new();

    private static readonly string NotASub = TestDiagnostics.TestIsNotASub.ToString();
    private static readonly string NoRows = TestDiagnostics.TestParametersWithoutRows.ToString();
    private static readonly string Arity = TestDiagnostics.TestCaseArity.ToString();
    private static readonly string NotPublic = TestDiagnostics.TestIsNotPublic.ToString();

    private static TestModules Module() => new TestModules().Annotate(TestAnnotations.TestModule).Blank();

    [TestMethod]
    [DataRow(MemberKind.Function, TestAnnotations.TestMethod)]
    [DataRow(MemberKind.PropertyGet, TestAnnotations.TestMethod)]
    [DataRow(MemberKind.Function, TestAnnotations.ModuleInitialize)]
    [DataRow(MemberKind.PropertyLet, TestAnnotations.TestCleanup)]
    public void AFunctionOrAProperty_AnnotatedAsATestOrASetup_IsReportedAtItsName(MemberKind kind, string annotation)
    {
        var module = Module().Annotate(annotation).Procedure("Adds", kind);

        CollectionAssert.AreEqual(new[] { (NotASub, 3) }, Findings(Analyzer, module));
    }

    [TestMethod]
    public void ASubAnnotatedAsATest_AndAFunctionWithNoTestOrSetupAnnotation_AreNotReported()
    {
        var module = Module()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds")
            .Annotate(TestAnnotations.IgnoreTest).Procedure("Helper", MemberKind.Function);

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    [TestMethod]
    public void ATestWithARequiredParameter_AndNoRow_IsReportedAtItsName()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Procedure("Adds", parameters: [Parameter("a"), Parameter("b", optional: true)]);

        CollectionAssert.AreEqual(new[] { (NoRows, 3) }, Findings(Analyzer, module));
    }

    // a test whose parameters are all Optional, or a ParamArray, runs with no argument; a test with a row has its arguments.
    [TestMethod]
    public void ATestWithNoRequiredParameter_OrWithARow_IsNotReportedForHavingNoRow()
    {
        var module = Module()
            .Annotate(TestAnnotations.TestMethod).Procedure("Optionals", parameters: [Parameter("a", optional: true), Parameter("rest", paramArray: true)])
            .Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.TestCase, Number(1)).Procedure("Rows", parameters: [Parameter("a")]);

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    // Adds(a, Optional b): a row takes one value or two. Rows on lines 3 to 6, the test on line 7.
    [TestMethod]
    public void ARowWithFewerValuesThanTheRequiredParameters_OrMoreThanTheParameters_IsReportedAtTheRow()
    {
        var module = Module()
            .Annotate(TestAnnotations.TestMethod)
            .Annotate(TestAnnotations.TestCase)
            .Annotate(TestAnnotations.TestCase, Number(1))
            .Annotate(TestAnnotations.TestCase, Number(1), Text("two"))
            .Annotate(TestAnnotations.TestCase, Number(1), Number(2), Number(3))
            .Procedure("Adds", parameters: [Parameter("a"), Parameter("b", optional: true)]);

        CollectionAssert.AreEqual(new[] { (Arity, 3), (Arity, 6) }, Findings(Analyzer, module));
    }

    [TestMethod]
    public void ARowWithAnyNumberOfValuesFromTheRequiredOnes_FitsATestWithAParamArray()
    {
        var module = Module()
            .Annotate(TestAnnotations.TestMethod)
            .Annotate(TestAnnotations.TestCase)
            .Annotate(TestAnnotations.TestCase, Number(1))
            .Annotate(TestAnnotations.TestCase, Number(1), Number(2), Number(3), Number(4))
            .Procedure("Sums", parameters: [Parameter("first"), Parameter("rest", paramArray: true)]);

        CollectionAssert.AreEqual(new[] { (Arity, 3) }, Findings(Analyzer, module));
    }

    // a row's values are not checked against the parameters' types: a value that does not fit is the row's run-time error.
    [TestMethod]
    public void ARowsValues_AreNotCheckedAgainstTheParametersTypes()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.TestCase, Text("not a number"))
            .Procedure("Adds", parameters: [Parameter("a")]);

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    // a run calls a test, or a setup or cleanup procedure, from outside its module; the fix writes Public over the keyword that starts the header.
    [TestMethod]
    [DataRow(AccessModifier.Private, TestAnnotations.TestMethod)]
    [DataRow(AccessModifier.Friend, TestAnnotations.TestMethod)]
    [DataRow(AccessModifier.Private, TestAnnotations.ModuleInitialize)]
    [DataRow(AccessModifier.Private, TestAnnotations.TestCleanup)]
    public void APrivateOrFriendTestOrSetup_IsReportedAtItsName_WithAFixThatMakesItPublic(AccessModifier access, string annotation)
    {
        var module = Module().Annotate(annotation).Declared(access).Procedure("Adds");

        var finding = Analyzer.Analyze(module.Context).Single();

        Assert.AreEqual((NotPublic, 3), (finding.Code.ToString(), finding.Range.Start.Line));
        StringAssert.Contains(finding.Message, access.ToString());
        var fix = finding.Fixes!.Edits.Single();
        StringAssert.Contains(fix.Title, "Adds");
        var edit = fix.Edits.Single();
        Assert.AreEqual(("Public", 3, 0, 3, access.ToString().Length),
            (edit.NewText, edit.Range.Start.Line, edit.Range.Start.Character, edit.Range.End.Line, edit.Range.End.Character), "the keyword, and only it");
    }

    // a procedure with no access keyword is Public (MS-VBAL 5.3.1.1); a Private procedure that is no test, setup or cleanup is not run by a test run.
    [TestMethod]
    public void APublicOrImplicitTest_AndAPrivateHelper_AreNotReportedForTheirAccess()
    {
        var module = Module()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds")
            .Annotate(TestAnnotations.TestInitialize).Declared(AccessModifier.Implicit).Procedure("Setup")
            .Blank().Declared(AccessModifier.Private).Procedure("Helper");

        Assert.IsEmpty(Findings(Analyzer, module));
    }
}
