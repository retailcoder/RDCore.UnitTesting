namespace RDCore.UnitTesting.Reporting;

// the arguments of `rdc test <workspace> [--report junit <path>]`: the workspace whose tests run, and the JUnit file to write, if any.
internal sealed record class TestArguments(string Workspace, string? JUnitPath)
{
    public const string ReportOption = "--report";
    public const string JUnitFormat = "junit";

    // the arguments, or what is wrong with them: the verb then exits with TestSummary.BadArguments.
    public static TestArguments? Parse(IReadOnlyList<string> args, out string? error)
    {
        string? workspace = null;
        string? junit = null;
        error = null;
        for (var index = 0; index < args.Count; index++)
        {
            var arg = args[index];
            if (string.Equals(arg, ReportOption, StringComparison.OrdinalIgnoreCase))
            {
                // the format and the path follow the option.
                if (index + 2 >= args.Count)
                {
                    error = string.Format(UnitTestingResources.Culture, UnitTestingResources.Args_ReportNeedsFormatAndPath, ReportOption);
                    return null;
                }

                var format = args[++index];
                if (!string.Equals(format, JUnitFormat, StringComparison.OrdinalIgnoreCase))
                {
                    error = string.Format(UnitTestingResources.Culture, UnitTestingResources.Args_UnknownReport, format, JUnitFormat);
                    return null;
                }

                junit = args[++index];
                continue;
            }

            if (arg.StartsWith('-') || workspace is not null)
            {
                error = string.Format(UnitTestingResources.Culture, UnitTestingResources.Args_Unexpected, arg);
                return null;
            }

            workspace = arg;
        }

        if (workspace is null)
        {
            error = UnitTestingResources.Args_NoWorkspace;
            return null;
        }

        return new TestArguments(workspace, junit);
    }
}
