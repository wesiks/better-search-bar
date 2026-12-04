using System.Runtime.Versioning;
using Microsoft.Win32;

namespace BetterSearchBar.Core;

public interface IRegistryProvider
{
    int? GetDword(RegistryHive hive, string subKeyPath, string valueName);
    bool SetDword(RegistryHive hive, string subKeyPath, string valueName, int value);
    bool DeleteValue(RegistryHive hive, string subKeyPath, string valueName);
    bool ClearSubKeyValues(RegistryHive hive, string subKeyPath);
}

[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryProvider : IRegistryProvider
{
    public static WindowsRegistryProvider Instance { get; } = new();

    private static RegistryView TargetView =>
        Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32;

    public int? GetDword(RegistryHive hive, string subKeyPath, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, TargetView);
            using var subKey = baseKey.OpenSubKey(subKeyPath, writable: false);
            if (subKey == null) return null;

            var val = subKey.GetValue(valueName);
            if (val is int intVal) return intVal;
            if (val != null && int.TryParse(val.ToString(), out int parsed)) return parsed;
            return null;
        }
        catch
        {
            return null;
        }
    }

    public bool SetDword(RegistryHive hive, string subKeyPath, string valueName, int value)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, TargetView);
            using var subKey = baseKey.CreateSubKey(subKeyPath, writable: true);
            if (subKey == null) return false;

            subKey.SetValue(valueName, value, RegistryValueKind.DWord);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    public bool DeleteValue(RegistryHive hive, string subKeyPath, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, TargetView);
            using var subKey = baseKey.OpenSubKey(subKeyPath, writable: true);
            if (subKey == null) return true;

            if (subKey.GetValue(valueName) != null)
            {
                subKey.DeleteValue(valueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    public bool ClearSubKeyValues(RegistryHive hive, string subKeyPath)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, TargetView);
            using var subKey = baseKey.OpenSubKey(subKeyPath, writable: true);
            if (subKey == null) return true;

            foreach (var valName in subKey.GetValueNames())
            {
                subKey.DeleteValue(valName, throwOnMissingValue: false);
            }
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }
}
