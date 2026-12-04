using System.Runtime.Versioning;
using Microsoft.Win32;

namespace BetterSearchBar.Core;

[SupportedOSPlatform("windows")]
public static class RegistryHelper
{
    public static int? GetDword(RegistryHive hive, string subKeyPath, string valueName) =>
        WindowsRegistryProvider.Instance.GetDword(hive, subKeyPath, valueName);

    public static bool SetDword(RegistryHive hive, string subKeyPath, string valueName, int value) =>
        WindowsRegistryProvider.Instance.SetDword(hive, subKeyPath, valueName, value);

    public static bool DeleteValue(RegistryHive hive, string subKeyPath, string valueName) =>
        WindowsRegistryProvider.Instance.DeleteValue(hive, subKeyPath, valueName);

    public static bool ClearSubKeyValues(RegistryHive hive, string subKeyPath) =>
        WindowsRegistryProvider.Instance.ClearSubKeyValues(hive, subKeyPath);
}

public sealed class RegistryWriteBatch(IRegistryProvider registry)
{
    private bool _hkcuUnauthorized;
    private bool _hkcuFailed;
    private bool _hklmUnauthorized;
    private bool _hklmFailed;

    public void SetDword(RegistryHive hive, string subKeyPath, string valueName, int value) =>
        Execute(hive, () => registry.SetDword(hive, subKeyPath, valueName, value));

    public void DeleteValue(RegistryHive hive, string subKeyPath, string valueName) =>
        Execute(hive, () => registry.DeleteValue(hive, subKeyPath, valueName));

    public void ClearSubKeyValues(RegistryHive hive, string subKeyPath) =>
        Execute(hive, () => registry.ClearSubKeyValues(hive, subKeyPath));

    private void Execute(RegistryHive hive, Func<bool> action)
    {
        try
        {
            if (!action())
            {
                if (hive == RegistryHive.LocalMachine) _hklmFailed = true;
                else _hkcuFailed = true;
            }
        }
        catch (UnauthorizedAccessException)
        {
            if (hive == RegistryHive.LocalMachine) _hklmUnauthorized = true;
            else _hkcuUnauthorized = true;
        }
    }

    public TweakResult ToResult()
    {
        if (_hkcuUnauthorized)
        {
            return TweakResult.NeedsAdmin("Недостаточно прав для изменения политик текущего пользователя (HKCU).");
        }

        if (_hkcuFailed)
        {
            return TweakResult.Fail("Не удалось записать параметры в реестр (HKCU).");
        }

        if (_hklmUnauthorized)
        {
            return TweakResult.Partial("Применено для текущего пользователя; системные политики (HKLM) требуют прав Администратора.");
        }

        if (_hklmFailed)
        {
            return TweakResult.Partial("Применено для текущего пользователя; не удалось обновить системные политики (HKLM).");
        }

        return TweakResult.Ok();
    }
}
