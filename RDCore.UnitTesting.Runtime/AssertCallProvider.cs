using RDCore.SDK.Extensibility.Libraries;
using RDCore.SDK.Model.Symbols;
using RDCore.SDK.Model.Symbols.Abstract;
using RDCore.SDK.Model.Symbols.VBProject;
using RDCore.SDK.Model.Types.Abstract;
using RDCore.SDK.Model.Values;
using RDCore.SDK.Model.Values.Abstract;
using RDCore.SDK.Model.Values.Bindings;
using RDCore.SDK.Model.Values.Intrinsic;
using RDCore.SDK.Model.Values.Runtime;
using RDCore.SDK.Runtime.Abstract.Execution;
using RDCore.SDK.Runtime.Shared;
using System.Collections.Immutable;

namespace RDCore.UnitTesting.Runtime;

// the calls of RDTest's Assert module (Symbols/RDTest.json): each check reports what it found to the runner of the test (IExtensionRuntime.Report), and
// returns. A check never raises an error: a failed check does not end the test, whose first failed check is its outcome, and values that do not compare
// are a failed check, as they are in legacy Rubberduck.
//  - AreEqual and AreNotEqual compare as `=` does in the calling module, with its Option Compare (IExtensionComparison.Equal): the parameters are Variants,
//    so it is the comparison of two Variants. Null compares neither equal nor not equal, so both checks fail on it.
//  - AreSame and AreNotSame compare as `Is` does; IsNothing and IsNotNothing fail on a value that is not an object.
//  - SequenceEquals and NotSequenceEquals compare two arrays of the same bounds, element by element, as AreEqual compares two values.
//  - Fail, Inconclusive and Succeed report their outcome alone.
internal sealed class AssertCallProvider(IExtensionRuntime runtime) : IExternalCallProvider
{
    // the key the library reader stamps on a procedure of the module: RDTest.Assert.<procedure>/method.
    private const string Prefix = "RDTest.Assert.";
    private const string Suffix = "/method";

    private const string Passed = "Passed";
    private const string Failed = "Failed";
    private const string Inconclusive = "Inconclusive";

    private static readonly ImmutableHashSet<string> Procedures = ImmutableHashSet.Create(StringComparer.OrdinalIgnoreCase,
        "IsTrue", "IsFalse", "IsNothing", "IsNotNothing", "AreEqual", "AreNotEqual", "AreSame", "AreNotSame", "SequenceEquals", "NotSequenceEquals", "Fail",
        "Inconclusive", "Succeed");

    public bool CanDispatch(ExternalCallRequest request) => ProcedureOf(request) is not null;

    public RuntimeSemanticsEvaluationResult Dispatch(ExternalCallRequest request, IRuntimeSymbolResolver resolver)
    {
        var procedure = ProcedureOf(request)!;
        var call = Call.Of(request, resolver);
        var outcome = procedure.ToUpperInvariant() switch
        {
            "ISTRUE" => Check(call.Condition, AssertResources.Detail_ConditionFalse),
            "ISFALSE" => Check(!call.Condition, AssertResources.Detail_ConditionTrue),
            "ISNOTHING" => IsNothing(call.Value(0), expected: true),
            "ISNOTNOTHING" => IsNothing(call.Value(0), expected: false),
            "AREEQUAL" => AreEqual(call.Value(0), call.Value(1), expected: true),
            "ARENOTEQUAL" => AreEqual(call.Value(0), call.Value(1), expected: false),
            "ARESAME" => AreSame(call.Value(0), call.Value(1), expected: true),
            "ARENOTSAME" => AreSame(call.Value(0), call.Value(1), expected: false),
            "SEQUENCEEQUALS" => SequenceEquals(call.Value(0), call.Value(1), expected: true),
            "NOTSEQUENCEEQUALS" => SequenceEquals(call.Value(0), call.Value(1), expected: false),
            "FAIL" => new Outcome(Failed, null),
            "INCONCLUSIVE" => new Outcome(Inconclusive, null),
            _ => new Outcome(Passed, null),
        };

        if (outcome is { Kind: var kind, Detail: var detail })
        {
            runtime.Report(kind, MessageOf(procedure, detail, call.Message), request.CallSite);
        }

        return RuntimeSemanticsEvaluationResult.Success(VBVoidValue.Void);
    }

    // the procedure of the module a call is made to; null for a call of anything else.
    private static string? ProcedureOf(ExternalCallRequest request)
        => request.Member.GetProperty(SymbolProperties.ExternalTarget) is { } target
            && target.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && target.EndsWith(Suffix, StringComparison.Ordinal)
            && target[Prefix.Length..^Suffix.Length] is var name && Procedures.Contains(name)
            ? name
            : null;

    // what the runner is told: what the test's author wrote, and what the check found when it found something.
    private static string? MessageOf(string procedure, string? detail, string? message)
        => (detail, string.IsNullOrEmpty(message) ? null : message) switch
        {
            (null, var written) => written,
            (_, null) => string.Format(AssertResources.Culture, AssertResources.Assert_Failed, procedure, detail),
            (_, var written) => string.Format(AssertResources.Culture, AssertResources.Assert_FailedWithMessage, written, procedure, detail),
        };

    // what a call reports: a check that passed reports nothing, since it found nothing to say; Succeed reports Passed.
    private readonly record struct Outcome(string Kind, string? Detail);

    private static Outcome? Check(bool passed, string detail) => passed ? null : new Outcome(Failed, detail);

    private static Outcome? IsNothing(VBTypedValue value, bool expected)
        => Unwrapped(value) switch
        {
            VBObjectValue held when held.IsNothing() == expected => null,
            VBObjectValue held when expected => new Outcome(Failed, string.Format(AssertResources.Culture, AssertResources.Detail_NotNothing, Describe(held))),
            VBObjectValue => new Outcome(Failed, AssertResources.Detail_IsNothing),
            var other => new Outcome(Failed, string.Format(AssertResources.Culture, AssertResources.Detail_NotAnObject, Describe(other))),
        };

    private Outcome? AreEqual(VBTypedValue expectedValue, VBTypedValue actualValue, bool expected)
        => Compared(runtime.Compare.Equal(expectedValue, actualValue), expectedValue, actualValue) switch
        {
            { Detail: { } detail } => new Outcome(Failed, detail),
            { Answer: var answer } when answer == expected => null,
            { Answer: true } => new Outcome(Failed, string.Format(AssertResources.Culture, AssertResources.Detail_Equal, Describe(actualValue))),
            _ => new Outcome(Failed,
                string.Format(AssertResources.Culture, AssertResources.Detail_NotEqual, Describe(expectedValue), Describe(actualValue))),
        };

    private Outcome? AreSame(VBTypedValue expectedValue, VBTypedValue actualValue, bool expected)
        => Compared(runtime.Compare.Is(expectedValue, actualValue), expectedValue, actualValue) switch
        {
            { Detail: { } detail } => new Outcome(Failed, detail),
            { Answer: var answer } when answer == expected => null,
            { Answer: true } => new Outcome(Failed, AssertResources.Detail_Same),
            _ => new Outcome(Failed, AssertResources.Detail_NotSame),
        };

    private Outcome? SequenceEquals(VBTypedValue expectedValue, VBTypedValue actualValue, bool expected)
    {
        if (Unwrapped(expectedValue) is not VBArrayValue expectedArray || Unwrapped(actualValue) is not VBArrayValue actualArray)
        {
            return new Outcome(Failed,
                string.Format(AssertResources.Culture, AssertResources.Detail_NotArrays, Describe(expectedValue), Describe(actualValue)));
        }

        var difference = Difference(expectedArray, actualArray, out var notComparable);
        return notComparable ? new Outcome(Failed, difference)
            : (difference is null) == expected ? null
            : new Outcome(Failed, expected ? difference : AssertResources.Detail_SequencesEqual);
    }

    // the first difference between two arrays: their bounds, or the first element that is not equal, the dimensions read from the first; null when there is
    // none. A pair of elements that do not compare is a difference, and the arrays are then neither equal nor not equal.
    private string? Difference(VBArrayValue expected, VBArrayValue actual, out bool notComparable)
    {
        notComparable = false;
        if (!expected.Dimensions.SequenceEqual(actual.Dimensions))
        {
            return string.Format(AssertResources.Culture, AssertResources.Detail_BoundsDiffer, Bounds(expected), Bounds(actual));
        }

        foreach (var subscripts in Subscripts(expected.Dimensions))
        {
            var left = expected[subscripts] ?? expected.ItemType.DefaultValue;
            var right = actual[subscripts] ?? actual.ItemType.DefaultValue;
            var compared = Compared(runtime.Compare.Equal(left, right), left, right);
            if (compared.Answer is true)
            {
                continue;
            }

            notComparable = compared.Detail is not null;
            var element = $"({string.Join(", ", subscripts)})";
            return string.Format(AssertResources.Culture, AssertResources.Detail_Element, element,
                compared.Detail ?? string.Format(AssertResources.Culture, AssertResources.Detail_NotEqual, Describe(left), Describe(right)));
        }

        return null;
    }

    // every subscript of an array's elements, the last dimension's fastest, as an array is written row by row.
    private static IEnumerable<int[]> Subscripts(ImmutableArray<VBArrayValue.VBArrayDimension> dimensions)
    {
        if (dimensions.Any(dimension => dimension.Length == 0))
        {
            yield break;
        }

        var subscripts = dimensions.Select(dimension => dimension.LowerBound).ToArray();
        while (true)
        {
            yield return [.. subscripts];
            var at = subscripts.Length - 1;
            while (at >= 0 && subscripts[at] == dimensions[at].UpperBound)
            {
                subscripts[at] = dimensions[at].LowerBound;
                at--;
            }

            if (at < 0)
            {
                yield break;
            }

            subscripts[at]++;
        }
    }

    // a comparison's answer: True or False, null for Null; or, for a comparison that raised an error, what the check says of it.
    private static (bool? Answer, string? Detail) Compared(RuntimeSemanticsEvaluationResult result, VBTypedValue left, VBTypedValue right)
        => result switch
        {
            { ErrorInfo: { } error } => (null, string.Format(AssertResources.Culture, AssertResources.Detail_NotComparable, Describe(left), Describe(right),
                error.ErrorId, error.Description)),
            { Result: var answer } => (Unwrapped(answer) is VBBooleanValue boolean ? (bool)boolean.Value : null, null),
        };

    // a value as a failed check names it: a String quoted, any other value with its type, in the invariant culture.
    private static string Describe(VBTypedValue? value)
        => Unwrapped(value) switch
        {
            null or VBEmptyValue => "Empty",
            VBNullValue => "Null",
            VBObjectValue held => held.IsNothing() ? "Nothing" : "Object",
            VBArrayValue array => $"{array.ItemType.Name}{Bounds(array)}",
            VBStringValue text => $"\"{text.Value}\"",
            var other => other.ToRunValue() is { } run ? $"{run.Value} ({run.TypeName})" : other.TypeInfo.Name,
        };

    private static string Bounds(VBArrayValue array)
        => $"({string.Join(", ", array.Dimensions.Select(dimension => $"{dimension.LowerBound} To {dimension.UpperBound}"))})";

    // the value a Variant holds, out of any Variant that holds it.
    private static VBTypedValue? Unwrapped(VBTypedValue? value)
    {
        while (value is VBVariantValue variant)
        {
            value = variant.TypedValue;
        }

        return value;
    }

    // a call's arguments, each as the type its parameter declares, which the caller Let-coerced it to: Condition a Boolean, Message a String, the values
    // Variants. A Message that was omitted is null.
    private sealed class Call(ImmutableArray<VBParameterSymbol> parameters, VBTypedValue?[] arguments)
    {
        public static Call Of(ExternalCallRequest request, IRuntimeSymbolResolver resolver)
        {
            var parameters = request.Member switch
            {
                VBProcedureMemberSymbol procedure => procedure.Parameters,
                VBReturningMemberSymbol returning => returning.Parameters,
                _ => [],
            };

            var arguments = request.Arguments
                .Select((argument, index) => index < parameters.Length ? Read(argument, parameters[index].ResolvedType, resolver) : null)
                .ToArray();
            return new Call(parameters, arguments);
        }

        public bool Condition => Value(0) is VBBooleanValue condition && (bool)condition.Value;

        public VBTypedValue Value(int index) => index < arguments.Length && arguments[index] is { } value ? value : VBEmptyValue.Empty;

        public string? Message
            => parameters.Select((parameter, index) => (parameter, index))
                .FirstOrDefault(each => each.parameter.Name.Equals("Message", StringComparison.OrdinalIgnoreCase)) is { parameter: not null } message
                && Value(message.index) is VBStringValue text
                    ? text.Value
                    : null;

        // MS-VBAL §5.3.1.11: an argument passed by reference is the variable; a Missing argument is an omitted one.
        private static VBTypedValue? Read(IRuntimeValue argument, VBType declared, IRuntimeSymbolResolver resolver)
        {
            while (argument is VBRuntimeReference reference && resolver.TryRead(reference, declared, out var cell))
            {
                argument = cell.Value;
            }

            var value = declared.CreateValue(new ValueBindingHandle(argument));
            return Unwrapped(value) is VBMissingValue ? null : value;
        }
    }
}
