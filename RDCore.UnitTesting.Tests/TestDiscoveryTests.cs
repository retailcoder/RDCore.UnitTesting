using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting.Tests;

/// <summary>
/// Discovery reads a module's tests from its annotations, binding each as the extension's own annotations say it is legal: '@TestModule annotates a module and
/// the rest annotate members, wherever they are written.
/// </summary>
[TestClass]
public sealed class TestDiscoveryTests
{
    // '@TestModule written right above the first procedure, with the member annotations: no blank line sets the module's apart from the procedure's. The
    // annotation can only annotate a module, so that is whose it is; a reader that does not know it would give it to the procedure.
    [TestMethod]
    public void TheTestModuleAnnotation_RightAboveTheFirstProcedure_IsTheModules_AndTheMemberAnnotationsAreTheProcedures()
    {
        var module = new TestModules()
            .Annotate(TestAnnotations.TestModule)
            .Annotate(TestAnnotations.TestMethod)
            .Annotate(TestAnnotations.IgnoreTest)
            .Procedure("Skipped");

        var discovered = TestDiscovery.Read(TestModules.File, "MathTests", module.Parse);

        Assert.IsNotNull(discovered);
        Assert.IsTrue(discovered.IsTestModule, "'@TestModule is the module's");
        var procedure = discovered.Procedures.Single();
        CollectionAssert.AreEqual(new[] { TestAnnotations.TestMethod, TestAnnotations.IgnoreTest }, procedure.Annotations.Select(annotation => annotation.Name).ToArray());
        Assert.IsTrue(procedure.IsTest);
        Assert.IsNotNull(procedure.Annotation(TestAnnotations.IgnoreTest), "an ignored test is discovered, as ignored");
    }
}
