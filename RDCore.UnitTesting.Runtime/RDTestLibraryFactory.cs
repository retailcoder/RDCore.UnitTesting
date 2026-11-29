using RDCore.SDK.Extensibility.Libraries;
using RDCore.SDK.Runtime.Abstract.Execution;

namespace RDCore.UnitTesting.Runtime;

/// <summary>
/// Makes the provider of RDTest's calls in a runtime session: its <c>Assert</c> module, whose checks report what they find to the test runner.
/// </summary>
public sealed class RDTestLibraryFactory : IExtensionLibraryFactory
{
    /// <inheritdoc/>
    public IExternalCallProvider Create(IRuntimeSession session, IExtensionRuntime runtime) => new AssertCallProvider(runtime);
}
