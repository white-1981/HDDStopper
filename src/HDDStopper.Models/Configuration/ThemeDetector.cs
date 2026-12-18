using Microsoft.Win32;

namespace HDDStopper.Models.Configuration;

public static class ThemeDetector
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightTheme = "AppsUseLightTheme";

    // Тёмная ли тема приложений в Windows; нет ключа (Windows 7/8) или ошибка чтения — светлая
    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue(AppsUseLightTheme) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
