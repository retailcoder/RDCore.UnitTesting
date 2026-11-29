using System.Globalization;
using System.Resources;

namespace RDCore.UnitTesting.Runtime;

// the strings of AssertResources.resx, in the language of the user interface (AssertResources.fr.resx for French).
internal static class AssertResources
{
    private static readonly ResourceManager Strings = new("RDCore.UnitTesting.Runtime.AssertResources", typeof(AssertResources).Assembly);

    private static string Get(string name) => Strings.GetString(name, Culture) ?? name;

    // the culture a check's message is formatted in: the user interface's, as its text is.
    public static CultureInfo Culture => CultureInfo.CurrentUICulture;

    public static string Assert_Failed => Get(nameof(Assert_Failed));
    public static string Assert_FailedWithMessage => Get(nameof(Assert_FailedWithMessage));
    public static string Detail_ConditionFalse => Get(nameof(Detail_ConditionFalse));
    public static string Detail_ConditionTrue => Get(nameof(Detail_ConditionTrue));
    public static string Detail_NotNothing => Get(nameof(Detail_NotNothing));
    public static string Detail_IsNothing => Get(nameof(Detail_IsNothing));
    public static string Detail_NotAnObject => Get(nameof(Detail_NotAnObject));
    public static string Detail_NotEqual => Get(nameof(Detail_NotEqual));
    public static string Detail_Equal => Get(nameof(Detail_Equal));
    public static string Detail_NotComparable => Get(nameof(Detail_NotComparable));
    public static string Detail_NotSame => Get(nameof(Detail_NotSame));
    public static string Detail_Same => Get(nameof(Detail_Same));
    public static string Detail_NotArrays => Get(nameof(Detail_NotArrays));
    public static string Detail_BoundsDiffer => Get(nameof(Detail_BoundsDiffer));
    public static string Detail_Element => Get(nameof(Detail_Element));
    public static string Detail_SequencesEqual => Get(nameof(Detail_SequencesEqual));
}
