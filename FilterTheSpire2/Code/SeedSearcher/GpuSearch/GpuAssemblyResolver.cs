using System.Reflection;
using System.Runtime.Loader;
using Godot;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// Lets the runtime find FilterTheSpire2.Gpu.dll and ILGPU*.dll in the mod's own folder.
///
/// The game loads the mod's dll itself, and the runtime would otherwise look for dependencies next
/// to the game executable, not next to the mod. Nothing here loads anything up front: the
/// assemblies are only requested when a GPU search actually starts.
/// </summary>
internal static class GpuAssemblyResolver
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;

        var self = typeof(MainFile).Assembly;
        var context = AssemblyLoadContext.GetLoadContext(self) ?? AssemblyLoadContext.Default;

        context.Resolving += (ctx, name) => TryLoad(ctx, name);

        if (context != AssemblyLoadContext.Default)
        {
            AssemblyLoadContext.Default.Resolving += (_, name) => TryLoad(context, name);
        }
    }

    private static bool IsOurs(string? name) =>
        name != null &&
        (name == "FilterTheSpire2.Gpu" || name == "ILGPU" || name.StartsWith("ILGPU.", StringComparison.Ordinal));

    private static Assembly? TryLoad(AssemblyLoadContext context, AssemblyName name)
    {
        if (!IsOurs(name.Name))
        {
            return null;
        }

        var loaded = context.Assemblies.FirstOrDefault(a => a.GetName().Name == name.Name);
        if (loaded != null)
        {
            return loaded;
        }

        foreach (var directory in CandidateDirectories())
        {
            var path = Path.Combine(directory, name.Name + ".dll");
            if (File.Exists(path))
            {
                return context.LoadFromAssemblyPath(path);
            }
        }

        return null;
    }

    private static IEnumerable<string> CandidateDirectories()
    {
        var location = typeof(MainFile).Assembly.Location;
        if (!string.IsNullOrEmpty(location))
        {
            var directory = Path.GetDirectoryName(location);
            if (!string.IsNullOrEmpty(directory))
            {
                yield return directory;
            }
        }

        var executableDirectory = Path.GetDirectoryName(OS.GetExecutablePath());
        if (!string.IsNullOrEmpty(executableDirectory))
        {
            yield return Path.Combine(executableDirectory, "mods", MainFile.ModId);
        }
    }
}
