using System.Runtime.CompilerServices;
using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>
/// Keeps every test away from the real %LOCALAPPDATA%\Groupa: before any test runs, the app's data folder
/// is pointed at a throwaway folder under the temp directory. The same for the "Start with Windows"
/// entry: it is read and written under a throwaway registry key, never in the real Run key.
/// </summary>
internal static class TestData
{
    public static readonly string Root =
        Path.Combine(Path.GetTempPath(), "Groupa.Tests-" + Guid.NewGuid().ToString("N"));

    /// <summary>Under HKEY_CURRENT_USER; removed when the tests end.</summary>
    public static readonly string RegistryRoot = @"Software\Groupa.Tests\" + Guid.NewGuid().ToString("N");

#pragma warning disable CA2255 // a module initializer is what makes this hold for every test
    [ModuleInitializer]
    internal static void Init()
#pragma warning restore CA2255
    {
        Directory.CreateDirectory(Root);
        AppPaths.DirectoryOverride = Root;
        Autostart.KeyRootOverride = RegistryRoot;
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { Directory.Delete(Root, recursive: true); } catch { }
            try
            {
                var user = Microsoft.Win32.Registry.CurrentUser;
                user.DeleteSubKeyTree(RegistryRoot, throwOnMissingSubKey: false);
                user.DeleteSubKey(@"Software\Groupa.Tests", throwOnMissingSubKey: false); // only if another run isn't using it
            }
            catch { }
        };
    }
}

/// <summary>Tests that use the data folder or other process-wide state run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SharedStateCollection
{
    public const string Name = "Shared state";
}

/// <summary>An empty data folder of its own for each test, with nothing cached from the one before.</summary>
public abstract class TempDataTestBase : IDisposable
{
    protected string DataDir { get; }

    protected TempDataTestBase()
    {
        DataDir = Path.Combine(TestData.Root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDir);
        AppPaths.DirectoryOverride = DataDir;
        PreferencesHelper.ResetCache();
    }

    public void Dispose()
    {
        AppPaths.DirectoryOverride = TestData.Root;
        PreferencesHelper.ResetCache();
        try { Directory.Delete(DataDir, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }
}
