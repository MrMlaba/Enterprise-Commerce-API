using System.Globalization;
using System.Runtime.CompilerServices;

namespace EnterpriseCommerce.Tests;

internal static class AssemblySetup
{
    // Microsoft.Data.Sqlite registers a custom collation for ordering decimal columns that parses
    // values with the *current* culture — on a non-invariant host culture this throws FormatException
    // for values .NET itself just formatted (e.g. "10.0"). Forcing invariant culture for the whole
    // test run avoids that and, more generally, keeps test behavior independent of the host's locale.
    [ModuleInitializer]
    public static void Initialize()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
    }
}
