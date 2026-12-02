using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDCore.SDK.Client;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Server;
using RDCore.SDK.Server.Configuration;
using RDCore.SDK.Server.Services;
using RDCore.SDK.Server.Services.States;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Requests;
using RDCore.UnitTesting.Running;

namespace RDCore.UnitTesting;

// the extension as the platform starts it (SdkCommandLine.IsServerLaunch), over the pipe the platform names.
internal sealed class UnitTestingExtensionHost() : RDCorePlatformServerHost<UnitTestingExtensionApp>();

// the unit testing extension: a diagnostics provider of the RDT codes, whose analyzers the SDK's extension app runs on each document the language server
// pushes down, and the test protocol's requests.
internal sealed class UnitTestingExtensionApp(
    IOptions<SdkAppOptions> options,
    IServerStateProvider serverStateProvider,
    IHealthCheckService<UnitTestingExtensionApp> healthCheckService,
    ILanguageServerProtocolTransportLayer transportLayer,
    ILogger<UnitTestingExtensionApp> logger)
    : RDCoreExtensionServerApp(options, serverStateProvider, healthCheckService, transportLayer, logger)
{
    // every analyzer of the extension.
    public static IReadOnlyList<IModuleAnalyzer> ModuleAnalyzers { get; } = [new TestShapeAnalyzer(), new TestModuleAnalyzer(), new ExpectedErrorAnalyzer()];

    protected override IReadOnlyList<IModuleAnalyzer> Analyzers => ModuleAnalyzers;

    // the test protocol's requests (rdcore/test/), which the language server relays from its client.
    protected override void ConfigureHandlers(IRDCoreLSPHandlerConfigurationBuilder builder)
    {
        base.ConfigureHandlers(builder);
        builder.WithHandler<DiscoverTestsHandler>().WithHandler<RunTestsHandler>();
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        // what `rdc test` and the test protocol's requests send the language server, over the connection's facade; a run's results go the same way.
        services.AddScoped<IPlatformRequests, LanguageServerRequests>();
        services.AddScoped<ITestResultSink, LanguageServerResults>();
    }
}
