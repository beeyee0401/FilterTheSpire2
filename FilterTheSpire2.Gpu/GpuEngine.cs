using ILGPU;
using ILGPU.Runtime;

namespace FilterTheSpire2.Gpu;

/// <summary>What device probing found, for logging and the search overlay.</summary>
public sealed record GpuStatus(bool Available, string Backend, string DeviceName, string Detail)
{
    public static GpuStatus None(string detail) => new(false, "none", "-", detail);

    public override string ToString() =>
        Available ? $"{Backend}: {DeviceName} ({Detail})" : $"GPU unavailable: {Detail}";
}

/// <summary>
/// Owns the ILGPU context and the chosen device.
///
/// Optional by construction: <see cref="TryCreate"/> returns null (never throws) for every reason a
/// machine might not have a usable GPU, and the caller then runs the normal CPU search.
///
/// Adapted from StS2-Multiplayer-Seed-Finder (GpuEngine.cs),
/// Copyright (c) 2026 Alejandro Gonzalez-Anleo Alonso, MIT License.
/// </summary>
public sealed class GpuEngine : IDisposable
{
    private readonly Context _context;

    public Accelerator Accelerator { get; }
    public GpuStatus Status { get; }

    private GpuEngine(Context context, Accelerator accelerator, GpuStatus status)
    {
        _context = context;
        Accelerator = accelerator;
        Status = status;
    }

    /// <summary>
    /// Pick a device. <paramref name="preference"/> is <c>auto</c> (CUDA, then OpenCL),
    /// <c>cuda</c>, <c>opencl</c>, or <c>cpu</c>. <c>cpu</c> is ILGPU's CPU emulator: it exists for
    /// testing kernels on machines without a GPU and is slower than the mod's normal CPU search, so
    /// <c>auto</c> never picks it.
    /// </summary>
    public static GpuEngine? TryCreate(out GpuStatus status, string preference = "auto")
    {
        var pref = (preference ?? "auto").Trim().ToLowerInvariant();
        if (pref == "off")
        {
            status = GpuStatus.None("disabled");
            return null;
        }

        Context? context = null;
        try
        {
            context = Context.Create(b => b.AllAccelerators().Optimize(OptimizationLevel.O2));

            // CUDA before OpenCL: on a machine with both, NVIDIA's own path is the faster one.
            var order = new[] { AcceleratorType.Cuda, AcceleratorType.OpenCL, AcceleratorType.CPU };
            var tried = new List<string>();

            foreach (var type in order)
            {
                if (type == AcceleratorType.CPU && pref != "cpu") continue;
                if (pref is "cuda" or "opencl" or "cpu" &&
                    !pref.Equals(type.ToString(), StringComparison.OrdinalIgnoreCase))
                    continue;

                // A plain check, not a lambda: a lambda capturing `type` (an ILGPU enum) would give
                // the mod's dll a type with an ILGPU value-type field, which the game can't load
                // before ILGPU.dll is resolvable (see the note in the mod's GpuPlanBuilder.cs).
                foreach (var device in context.Devices)
                {
                    if (device.AcceleratorType != type) continue;

                    Accelerator? acc = null;
                    try
                    {
                        acc = device.CreateAccelerator(context);
                        if (!Fp64IsExact(acc))
                        {
                            tried.Add($"{type}/{device.Name}: no exact FP64");
                            acc.Dispose();
                            continue;
                        }

                        status = new GpuStatus(true, type.ToString(), device.Name,
                            $"{device.MemorySize / (1024 * 1024)} MB");
                        return new GpuEngine(context, acc, status);
                    }
                    catch (Exception ex)
                    {
                        tried.Add($"{type}/{device.Name}: {ex.GetType().Name}");
                        acc?.Dispose();
                    }
                }
            }

            context.Dispose();
            status = GpuStatus.None(tried.Count == 0
                ? "no CUDA or OpenCL device found"
                : "no usable device: " + string.Join("; ", tried));
            return null;
        }
        catch (Exception ex)
        {
            context?.Dispose();
            status = GpuStatus.None($"ILGPU could not start: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
            return null;
        }
    }

    /// <summary>
    /// Every bounded draw the game makes goes through a double, so a device that lacks double
    /// precision (or emulates it inexactly) cannot reproduce seeds. Rather than trust a capability
    /// flag, run the real arithmetic and compare bits against the host.
    /// </summary>
    private static bool Fp64IsExact(Accelerator acc)
    {
        const int n = 256;
        using var buf = acc.Allocate1D<double>(n);
        var kernel = acc.LoadAutoGroupedStreamKernel<Index1D, ArrayView<double>>(Fp64Kernel);
        kernel(n, buf.View);
        acc.Synchronize();

        var got = buf.GetAsArray1D();
        for (int i = 0; i < n; i++)
        {
            var expected = Fp64Sample(i);
            if (BitConverter.DoubleToInt64Bits(expected) != BitConverter.DoubleToInt64Bits(got[i]))
                return false;
        }

        return true;
    }

    private static void Fp64Kernel(Index1D i, ArrayView<double> v) => v[i] = Fp64Sample(i.X);

    private static double Fp64Sample(int i)
    {
        var rng = new GpuRandom(unchecked((ulong)(i + 1) * 0x9E3779B97F4A7C15UL));
        rng.Burn(i & 7);
        return rng.NextDouble();
    }

    public void Dispose()
    {
        Accelerator.Dispose();
        _context.Dispose();
    }
}
