using System.Runtime.InteropServices;

namespace AutoDiag.J2534;

// Windows Sandbox observation, 2026-12-14 (docs/CODEX-STATUS.md).
// The pin identifies one reviewed image. It cannot certify the J2534 ABI.
internal static class Gd101LoaderReview
{
    internal const string Evidence = "gd101-v2.3-x86-sandbox";
    private const string Sha256 = "962412642248AF65BF8AE8182C6D9A1C26D7173474FB114807D5C8D2D703E2CF";
    private static readonly (string Name, int Rva)[] Targets =
    [
        ("PassThruOpen", 0x26010),
        ("PassThruClose", 0x25F70),
        ("PassThruReadVersion", 0x26050),
        ("PassThruIoctl", 0x25FF0)
    ];

    internal static bool Matches(DriverInspectionResult report)
    {
        if (report is not
            {
                Source: "offline-driver-inspection", DriverId: "Registry32:04.04:GODIAG - J2534",
                Api: "04.04", DiscoveredArchitecture: "x86", PeArchitecture: "x86",
                IsDll: true, MatchesProcess: true, Candidate: true, MatchesExpectedSha256: not false,
                ProbeExports: { State: "read", Entries: { Count: 4 } entries }
            } || !ProbeDriverBinding.MatchesHash(report.Sha256, Sha256))
            return false;

        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (!Path.IsPathFullyQualified(programFiles)) return false;
        string installedPath = Path.Combine(programFiles, "GODIAG", "GODIAG J2534 Driver", "GODIAG_PT32.dll");
        if (!string.Equals(report.RegisteredLibraryPath, installedPath, StringComparison.OrdinalIgnoreCase))
            return false;

        return Targets.All(target => entries.Any(entry =>
            entry.Name == target.Name && entry.Required == (target.Name != "PassThruIoctl") &&
            entry.State == "virtual-executable-target"));
    }

    // Called only inside the confirmed x86 probe, before the first adapter operation.
    internal static void VerifyLoadedImage(nint image)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X86)
            throw new PlatformNotSupportedException("Die GD101-Ladeprüfung benötigt den Windows-x86-Worker.");

        foreach (var (name, rva) in Targets)
        {
            if (!NativeLibrary.TryGetExport(image, name, out var address) ||
                address != image + rva || !HasInitializedTarget(image, address))
                throw new InvalidOperationException($"GD101 V2.3 · {name} weicht beim Laden vom Sandbox-Befund ab. Adapterprobe gestoppt.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion32
    {
        public nint BaseAddress, AllocationBase;
        public uint AllocationProtect, RegionSize, State, Protect, Type;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nuint VirtualQuery(nint address, out MemoryRegion32 region, nuint length);

    private static bool HasInitializedTarget(nint image, nint address)
    {
        const uint memCommit = 0x1000, memImage = 0x1000000, pageGuard = 0x100;
        const uint executeRead = 0x20, executeReadWrite = 0x40, executeWriteCopy = 0x80;
        const int sampleLength = 6;
        nuint size = (nuint)Marshal.SizeOf<MemoryRegion32>();
        if (VirtualQuery(address, out var region, size) != size ||
            region.AllocationBase != image || region.State != memCommit || region.Type != memImage ||
            (region.Protect & pageGuard) != 0 ||
            (region.Protect & 0xFF) is not (executeRead or executeReadWrite or executeWriteCopy))
            return false;

        ulong offset = unchecked((uint)(address - region.BaseAddress));
        if (offset + sampleLength > region.RegionSize) return false;
        var sample = new byte[sampleLength];
        Marshal.Copy(address, sample, 0, sample.Length);
        return Array.Exists(sample, value => value != 0);
    }
}
