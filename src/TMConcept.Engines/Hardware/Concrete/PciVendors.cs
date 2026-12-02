using System.Globalization;
using TMConcept.Core.Hardware;

namespace TMConcept.Engines.Hardware;

/// <summary>
/// PCI vendor ids of graphics card makers (the same numbers on Windows and Linux). 0.1.84 (code layout): a service with two tables instead of
/// static switches on the id and the maker; the same answers.
/// </summary>
public sealed class PciVendors : IPciVendors
{
    /// <summary>The makers by PCI vendor id (0x10DE NVIDIA, 0x1002 / 0x1022 AMD, 0x8086 Intel); any other id is <see cref="GpuVendor.Other"/>.</summary>
    private static readonly IReadOnlyDictionary<uint, GpuVendor> Makers = new Dictionary<uint, GpuVendor>
    {
        [0x10DE] = GpuVendor.Nvidia,
        [0x1002] = GpuVendor.Amd,
        [0x1022] = GpuVendor.Amd,
        [0x8086] = GpuVendor.Intel,
    };

    /// <summary>The makers' names; a maker not here is shown as "Graphics card".</summary>
    private static readonly IReadOnlyDictionary<GpuVendor, string> Labels = new Dictionary<GpuVendor, string>
    {
        [GpuVendor.Nvidia] = "NVIDIA",
        [GpuVendor.Amd] = "AMD",
        [GpuVendor.Intel] = "Intel",
    };

    /// <inheritdoc />
    public GpuVendor Vendor(uint id) => Makers.TryGetValue(id, out var maker) ? maker : GpuVendor.Other;

    /// <inheritdoc />
    public GpuVendor Vendor(string hex)
    {
        var text = (hex ?? string.Empty).Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        return uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id) ? Vendor(id) : GpuVendor.Other;
    }

    /// <inheritdoc />
    public string Label(GpuVendor vendor) => Labels.TryGetValue(vendor, out var label) ? label : "Graphics card";
}
