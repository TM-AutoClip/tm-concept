using TMConcept.Core.Hardware;

namespace TMConcept.Engines.Hardware;

/// <summary>The maker of a graphics card from its PCI vendor id.</summary>
public interface IPciVendors
{
    /// <summary>The maker of a PCI vendor id (0x10DE NVIDIA, 0x1002 / 0x1022 AMD, 0x8086 Intel).</summary>
    GpuVendor Vendor(uint id);

    /// <summary>The maker of a hexadecimal vendor id as sysfs writes it (<c>0x1002</c>) or a registry device id carries it (<c>1002</c>).</summary>
    GpuVendor Vendor(string hex);

    /// <summary>The maker's name for a card whose own name is not known.</summary>
    string Label(GpuVendor vendor);
}
