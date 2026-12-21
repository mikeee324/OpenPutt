#if UNITY_EDITOR
using System;
using dev.mikeee324.OpenPutt;
using UnityEngine;

/// <summary>
/// Ready-made palettes the palette inspector can load
/// </summary>
public static class OpenPuttPalettePresets
{
    public static readonly string[] Names = { "Nord", "Dracula", "Gruvbox Dark", "Solarized Light", "Arctic", "Candy", "Green", "Chalkboard", "Ocean", "Cyber", "Synthwave", "Terminal", "Halloween", "Christmas" };

    private static readonly Action<OpenPuttPalette>[] Loaders = { Nord, Dracula, GruvboxDark, SolarizedLight, Arctic, Candy, Green, Chalkboard, Ocean, Cyber, Synthwave, Terminal, Halloween, Christmas };

    public static void Load(OpenPuttPalette p, int index)
    {
        if (index >= 0 && index < Loaders.Length)
            Loaders[index](p);
    }

    // Cool arctic blue-greys (the default)
    public static void Nord(OpenPuttPalette p)
    {
        p.surface = Hex("2E3440");
        p.surfaceContainerLow = Hex("3B4252");
        p.surfaceContainer = Hex("434C5E");
        p.surfaceContainerHigh = Hex("4C566A");
        p.surfaceContainerHighest = Hex("556076");
        p.surfaceBright = Hex("5D6A82");
        p.onSurface = Hex("FFFFFF");
        p.surfaceVariant = Hex("434C5E");
        p.onSurfaceVariant = Hex("FFFFFF");
        p.primary = Hex("5E81AC");
        p.onPrimary = Hex("FFFFFF");
        p.secondary = Hex("81A1C1");
        p.onSecondary = Hex("2E3440");
        p.tertiary = Hex("88C0D0");
        p.onTertiary = Hex("2E3440");
        p.success = Hex("A3BE8C");
        p.onSuccess = Hex("FFFFFF");
        p.successContainer = Hex("A3BE8C");
        p.onSuccessContainer = Hex("FFFFFF");
        p.warning = Hex("D08770");
        p.onWarning = Hex("FFFFFF");
        p.error = Hex("BF616A");
        p.onError = Hex("FFFFFF");
        p.frame = Hex("181D27");
        p.frameGlow = 1f;
        p.outline = Hex("3B4252");
        p.outlineVariant = Hex("2E3440");
        p.inverseSurface = Hex("FFFFFF");
        p.inverseOnSurface = Hex("323232");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Purple-grey with bright pastel accents
    public static void Dracula(OpenPuttPalette p)
    {
        p.surface = Hex("282A36");
        p.surfaceContainerLow = Hex("21222C");
        p.surfaceContainer = Hex("343746");
        p.surfaceContainerHigh = Hex("3B3E50");
        p.surfaceContainerHighest = Hex("44475A");
        p.surfaceBright = Hex("4D5066");
        p.onSurface = Hex("F8F8F2");
        p.surfaceVariant = Hex("343746");
        p.onSurfaceVariant = Hex("F8F8F2");
        p.primary = Hex("BD93F9");
        p.onPrimary = Hex("282A36");
        p.secondary = Hex("FF79C6");
        p.onSecondary = Hex("282A36");
        p.tertiary = Hex("8BE9FD");
        p.onTertiary = Hex("282A36");
        p.success = Hex("50FA7B");
        p.onSuccess = Hex("282A36");
        p.successContainer = Hex("8BE9FD");
        p.onSuccessContainer = Hex("282A36");
        p.warning = Hex("FFB86C");
        p.onWarning = Hex("282A36");
        p.error = Hex("FF5555");
        p.onError = Hex("282A36");
        p.frame = Hex("191A21");
        p.frameGlow = 1f;
        p.outline = Hex("6272A4");
        p.outlineVariant = Hex("44475A");
        p.inverseSurface = Hex("F8F8F2");
        p.inverseOnSurface = Hex("282A36");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Warm retro browns with amber highlights
    public static void GruvboxDark(OpenPuttPalette p)
    {
        p.surface = Hex("282828");
        p.surfaceContainerLow = Hex("1D2021");
        p.surfaceContainer = Hex("32302F");
        p.surfaceContainerHigh = Hex("3C3836");
        p.surfaceContainerHighest = Hex("504945");
        p.surfaceBright = Hex("5A524C");
        p.onSurface = Hex("EBDBB2");
        p.surfaceVariant = Hex("3C3836");
        p.onSurfaceVariant = Hex("EBDBB2");
        p.primary = Hex("D79921");
        p.onPrimary = Hex("282828");
        p.secondary = Hex("458588");
        p.onSecondary = Hex("1D2021");
        p.tertiary = Hex("689D6A");
        p.onTertiary = Hex("1D2021");
        p.success = Hex("98971A");
        p.onSuccess = Hex("282828");
        p.successContainer = Hex("689D6A");
        p.onSuccessContainer = Hex("1D2021");
        p.warning = Hex("D65D0E");
        p.onWarning = Hex("1D2021");
        p.error = Hex("CC241D");
        p.onError = Hex("EBDBB2");
        p.frame = Hex("1D2021");
        p.frameGlow = 1f;
        p.outline = Hex("504945");
        p.outlineVariant = Hex("3C3836");
        p.inverseSurface = Hex("EBDBB2");
        p.inverseOnSurface = Hex("282828");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Light cream with blue highlights
    public static void SolarizedLight(OpenPuttPalette p)
    {
        p.surface = Hex("FDF6E3");
        p.surfaceContainerLow = Hex("E4DDC8");
        p.surfaceContainer = Hex("EEE8D5");
        p.surfaceContainerHigh = Hex("E4DDC8");
        p.surfaceContainerHighest = Hex("FFF9EA");
        p.surfaceBright = Hex("EEE8D5");
        p.onSurface = Hex("073642");
        p.surfaceVariant = Hex("EEE8D5");
        p.onSurfaceVariant = Hex("073642");
        p.primary = Hex("1E6FA8");
        p.onPrimary = Hex("FFFFFF");
        p.secondary = Hex("2AA198");
        p.onSecondary = Hex("073642");
        p.tertiary = Hex("6C71C4");
        p.onTertiary = Hex("FFFFFF");
        p.success = Hex("859900");
        p.onSuccess = Hex("073642");
        p.successContainer = Hex("2AA198");
        p.onSuccessContainer = Hex("073642");
        p.warning = Hex("CB4B16");
        p.onWarning = Hex("FFFFFF");
        p.error = Hex("DC322F");
        p.onError = Hex("FFFFFF");
        p.frame = Hex("93A1A1");
        p.frameGlow = 0.3f;
        p.outline = Hex("93A1A1");
        p.outlineVariant = Hex("D9D2BC");
        p.inverseSurface = Hex("073642");
        p.inverseOnSurface = Hex("FDF6E3");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Light icy blues
    public static void Arctic(OpenPuttPalette p)
    {
        p.surface = Hex("EEF4F8");
        p.surfaceContainerLow = Hex("D3E2EC");
        p.surfaceContainer = Hex("E1ECF3");
        p.surfaceContainerHigh = Hex("D3E2EC");
        p.surfaceContainerHighest = Hex("F8FBFD");
        p.surfaceBright = Hex("E4EEF4");
        p.onSurface = Hex("1F3440");
        p.surfaceVariant = Hex("E1ECF3");
        p.onSurfaceVariant = Hex("1F3440");
        p.primary = Hex("2B6FA8");
        p.onPrimary = Hex("FFFFFF");
        p.secondary = Hex("5AB0E0");
        p.onSecondary = Hex("1F3440");
        p.tertiary = Hex("2B6FA8");
        p.onTertiary = Hex("FFFFFF");
        p.success = Hex("1F8A7A");
        p.onSuccess = Hex("FFFFFF");
        p.successContainer = Hex("A9D8EE");
        p.onSuccessContainer = Hex("1F3440");
        p.warning = Hex("E08A3C");
        p.onWarning = Hex("1F3440");
        p.error = Hex("C23A45");
        p.onError = Hex("FFFFFF");
        p.frame = Hex("C3D6E2");
        p.frameGlow = 0.3f;
        p.outline = Hex("A9C3D3");
        p.outlineVariant = Hex("D3E2EC");
        p.inverseSurface = Hex("1F3440");
        p.inverseOnSurface = Hex("EEF4F8");
        p.cornerRadiusScale = 1.3f;
        p.borderWidthScale = 1f;
    }

    // Light pastel pinks and mint
    public static void Candy(OpenPuttPalette p)
    {
        p.surface = Hex("FFF0F6");
        p.surfaceContainerLow = Hex("FFD3E6");
        p.surfaceContainer = Hex("FFE2EF");
        p.surfaceContainerHigh = Hex("FFD3E6");
        p.surfaceContainerHighest = Hex("FFF9FC");
        p.surfaceBright = Hex("FFE4F0");
        p.onSurface = Hex("4A2340");
        p.surfaceVariant = Hex("FFE2EF");
        p.onSurfaceVariant = Hex("4A2340");
        p.primary = Hex("C93573");
        p.onPrimary = Hex("FFFFFF");
        p.secondary = Hex("7FC8F8");
        p.onSecondary = Hex("4A2340");
        p.tertiary = Hex("9B3FD1");
        p.onTertiary = Hex("FFFFFF");
        p.success = Hex("1A7DBA");
        p.onSuccess = Hex("FFFFFF");
        p.successContainer = Hex("B8E8D6");
        p.onSuccessContainer = Hex("4A2340");
        p.warning = Hex("F59E0B");
        p.onWarning = Hex("4A2340");
        p.error = Hex("D63445");
        p.onError = Hex("FFFFFF");
        p.frame = Hex("FFB3D1");
        p.frameGlow = 0.3f;
        p.outline = Hex("F4A3C4");
        p.outlineVariant = Hex("FFD3E6");
        p.inverseSurface = Hex("4A2340");
        p.inverseOnSurface = Hex("FFF0F6");
        p.cornerRadiusScale = 1.6f;
        p.borderWidthScale = 1f;
    }

    // Deep forest greens, cream text and a brass highlight
    public static void Green(OpenPuttPalette p)
    {
        p.surface = Hex("1E3A2F");
        p.surfaceContainerLow = Hex("15291F");
        p.surfaceContainer = Hex("254536");
        p.surfaceContainerHigh = Hex("2B4D3D");
        p.surfaceContainerHighest = Hex("2C5242");
        p.surfaceBright = Hex("33604C");
        p.onSurface = Hex("F4F1E8");
        p.surfaceVariant = Hex("254536");
        p.onSurfaceVariant = Hex("F4F1E8");
        p.primary = Hex("C9A94F");
        p.onPrimary = Hex("1E3A2F");
        p.secondary = Hex("8FB59A");
        p.onSecondary = Hex("1E3A2F");
        p.tertiary = Hex("B7CDB0");
        p.onTertiary = Hex("1E3A2F");
        p.success = Hex("6FA8DC");
        p.onSuccess = Hex("1E3A2F");
        p.successContainer = Hex("A3C9A8");
        p.onSuccessContainer = Hex("1E3A2F");
        p.warning = Hex("D9925B");
        p.onWarning = Hex("1E3A2F");
        p.error = Hex("C0504D");
        p.onError = Hex("F4F1E8");
        p.frame = Hex("12241C");
        p.frameGlow = 1f;
        p.outline = Hex("3F6B55");
        p.outlineVariant = Hex("15291F");
        p.inverseSurface = Hex("F4F1E8");
        p.inverseOnSurface = Hex("1E3A2F");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Grey slate, chalk-white text, coloured chalk accents and a light oak frame
    public static void Chalkboard(OpenPuttPalette p)
    {
        p.surface = Hex("2B2E2E");
        p.surfaceContainerLow = Hex("232626");
        p.surfaceContainer = Hex("313535");
        p.surfaceContainerHigh = Hex("363A3A");
        p.surfaceContainerHighest = Hex("343838");
        p.surfaceBright = Hex("3C4141");
        p.onSurface = Hex("EDEDE6");
        p.surfaceVariant = Hex("313535");
        p.onSurfaceVariant = Hex("EDEDE6");
        p.primary = Hex("F3E5A0");
        p.onPrimary = Hex("2B2E2E");
        p.secondary = Hex("A9CBE0");
        p.onSecondary = Hex("2B2E2E");
        p.tertiary = Hex("EFB8C8");
        p.onTertiary = Hex("2B2E2E");
        p.success = Hex("A9CBE0");
        p.onSuccess = Hex("2B2E2E");
        p.successContainer = Hex("B9DCB0");
        p.onSuccessContainer = Hex("2B2E2E");
        p.warning = Hex("F2C38F");
        p.onWarning = Hex("2B2E2E");
        p.error = Hex("EE9A96");
        p.onError = Hex("2B2E2E");
        p.frame = Hex("B08A5A");
        p.frameGlow = 0.12f;
        p.outline = Hex("5A6060");
        p.outlineVariant = Hex("232626");
        p.inverseSurface = Hex("EDEDE6");
        p.inverseOnSurface = Hex("2B2E2E");
        p.cornerRadiusScale = 0.5f;
        p.borderWidthScale = 1f;
    }

    // Deep teal water with coral highlights
    public static void Ocean(OpenPuttPalette p)
    {
        p.surface = Hex("0B2433");
        p.surfaceContainerLow = Hex("071A26");
        p.surfaceContainer = Hex("0F3042");
        p.surfaceContainerHigh = Hex("12384C");
        p.surfaceContainerHighest = Hex("113A4F");
        p.surfaceBright = Hex("16465E");
        p.onSurface = Hex("EAF6FA");
        p.surfaceVariant = Hex("0F3042");
        p.onSurfaceVariant = Hex("EAF6FA");
        p.primary = Hex("FF7F6B");
        p.onPrimary = Hex("0B2433");
        p.secondary = Hex("4FD1C5");
        p.onSecondary = Hex("0B2433");
        p.tertiary = Hex("4FD1C5");
        p.onTertiary = Hex("0B2433");
        p.success = Hex("4FD1C5");
        p.onSuccess = Hex("0B2433");
        p.successContainer = Hex("8FB8DE");
        p.onSuccessContainer = Hex("0B2433");
        p.warning = Hex("F2C14E");
        p.onWarning = Hex("0B2433");
        p.error = Hex("E5484D");
        p.onError = Hex("0B2433");
        p.frame = Hex("071A26");
        p.frameGlow = 1f;
        p.outline = Hex("2A6F8A");
        p.outlineVariant = Hex("071A26");
        p.inverseSurface = Hex("EAF6FA");
        p.inverseOnSurface = Hex("0B2433");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Near-black with neon cyan and magenta, and a glowing frame
    public static void Cyber(OpenPuttPalette p)
    {
        p.surface = Hex("0A0E1A");
        p.surfaceContainerLow = Hex("05070F");
        p.surfaceContainer = Hex("111827");
        p.surfaceContainerHigh = Hex("141C2E");
        p.surfaceContainerHighest = Hex("0E1525");
        p.surfaceBright = Hex("18223B");
        p.onSurface = Hex("E6F7FF");
        p.surfaceVariant = Hex("0F1626");
        p.onSurfaceVariant = Hex("E6F7FF");
        p.primary = Hex("00E5FF");
        p.onPrimary = Hex("05070F");
        p.secondary = Hex("FF2BD6");
        p.onSecondary = Hex("05070F");
        p.tertiary = Hex("FF2BD6");
        p.onTertiary = Hex("05070F");
        p.success = Hex("39FF88");
        p.onSuccess = Hex("05070F");
        p.successContainer = Hex("5B8CFF");
        p.onSuccessContainer = Hex("05070F");
        p.warning = Hex("FFB000");
        p.onWarning = Hex("05070F");
        p.error = Hex("FF3864");
        p.onError = Hex("05070F");
        p.frame = Hex("00E5FF");
        p.frameGlow = 1.5f;
        p.outline = Hex("00E5FF");
        p.outlineVariant = Hex("FF2BD6");
        p.inverseSurface = Hex("E6F7FF");
        p.inverseOnSurface = Hex("0A0E1A");
        p.cornerRadiusScale = 0.25f;
        p.borderWidthScale = 1.5f;
    }

    // Purple sunset with hot pink, orange and cyan
    public static void Synthwave(OpenPuttPalette p)
    {
        p.surface = Hex("1A1033");
        p.surfaceContainerLow = Hex("120A26");
        p.surfaceContainer = Hex("241546");
        p.surfaceContainerHigh = Hex("2A1A52");
        p.surfaceContainerHighest = Hex("21144A");
        p.surfaceBright = Hex("2E1D63");
        p.onSurface = Hex("F9F0FF");
        p.surfaceVariant = Hex("241546");
        p.onSurfaceVariant = Hex("F9F0FF");
        p.primary = Hex("FF6AD5");
        p.onPrimary = Hex("1A1033");
        p.secondary = Hex("FF9E3D");
        p.onSecondary = Hex("1A1033");
        p.tertiary = Hex("FFD166");
        p.onTertiary = Hex("1A1033");
        p.success = Hex("2DE2E6");
        p.onSuccess = Hex("1A1033");
        p.successContainer = Hex("A99BFF");
        p.onSuccessContainer = Hex("1A1033");
        p.warning = Hex("FF9E3D");
        p.onWarning = Hex("1A1033");
        p.error = Hex("FF3F6C");
        p.onError = Hex("1A1033");
        p.frame = Hex("FF6AD5");
        p.frameGlow = 1.2f;
        p.outline = Hex("7B4DFF");
        p.outlineVariant = Hex("2DE2E6");
        p.inverseSurface = Hex("F9F0FF");
        p.inverseOnSurface = Hex("1A1033");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Green phosphor on black
    public static void Terminal(OpenPuttPalette p)
    {
        p.surface = Hex("050A05");
        p.surfaceContainerLow = Hex("020502");
        p.surfaceContainer = Hex("0A140A");
        p.surfaceContainerHigh = Hex("0D1A0D");
        p.surfaceContainerHighest = Hex("081008");
        p.surfaceBright = Hex("102010");
        p.onSurface = Hex("5CFF85");
        p.surfaceVariant = Hex("0A140A");
        p.onSurfaceVariant = Hex("5CFF85");
        p.primary = Hex("33FF66");
        p.onPrimary = Hex("020502");
        p.secondary = Hex("1FAA44");
        p.onSecondary = Hex("020502");
        p.tertiary = Hex("B6FFC8");
        p.onTertiary = Hex("020502");
        p.success = Hex("B6FFC8");
        p.onSuccess = Hex("020502");
        p.successContainer = Hex("1F7A3A");
        p.onSuccessContainer = Hex("D8FFE2");
        p.warning = Hex("FFB000");
        p.onWarning = Hex("020502");
        p.error = Hex("FF5F56");
        p.onError = Hex("020502");
        p.frame = Hex("0D1A0D");
        p.frameGlow = 1f;
        p.outline = Hex("1FAA44");
        p.outlineVariant = Hex("0D1A0D");
        p.inverseSurface = Hex("5CFF85");
        p.inverseOnSurface = Hex("020502");
        p.cornerRadiusScale = 0f;
        p.borderWidthScale = 1.5f;
    }

    // Midnight purple with pumpkin orange and slime green
    public static void Halloween(OpenPuttPalette p)
    {
        p.surface = Hex("17111C");
        p.surfaceContainerLow = Hex("0E0A12");
        p.surfaceContainer = Hex("221A29");
        p.surfaceContainerHigh = Hex("2A2032");
        p.surfaceContainerHighest = Hex("1F1726");
        p.surfaceBright = Hex("2C2136");
        p.onSurface = Hex("F4EDE4");
        p.surfaceVariant = Hex("221A29");
        p.onSurfaceVariant = Hex("F4EDE4");
        p.primary = Hex("FF7A1A");
        p.onPrimary = Hex("17111C");
        p.secondary = Hex("9B5DE5");
        p.onSecondary = Hex("FFFFFF");
        p.tertiary = Hex("FF7A1A");
        p.onTertiary = Hex("17111C");
        p.success = Hex("7BD389");
        p.onSuccess = Hex("17111C");
        p.successContainer = Hex("B79CED");
        p.onSuccessContainer = Hex("17111C");
        p.warning = Hex("FFC145");
        p.onWarning = Hex("17111C");
        p.error = Hex("E23D3D");
        p.onError = Hex("FFFFFF");
        p.frame = Hex("FF7A1A");
        p.frameGlow = 0.6f;
        p.outline = Hex("FF7A1A");
        p.outlineVariant = Hex("9B5DE5");
        p.inverseSurface = Hex("F4EDE4");
        p.inverseOnSurface = Hex("17111C");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    // Evergreen panels, gold highlights and borders, cranberry accents
    public static void Christmas(OpenPuttPalette p)
    {
        p.surface = Hex("14241B");
        p.surfaceContainerLow = Hex("0F1C15");
        p.surfaceContainer = Hex("1A3326");
        p.surfaceContainerHigh = Hex("1A3326");
        p.surfaceContainerHighest = Hex("1F4A35");
        p.surfaceBright = Hex("285A42");
        p.onSurface = Hex("F5F1E6");
        p.surfaceVariant = Hex("1A3326");
        p.onSurfaceVariant = Hex("F5F1E6");
        p.primary = Hex("D4A537");
        p.onPrimary = Hex("2A1B0E");
        p.secondary = Hex("C23B4B");
        p.onSecondary = Hex("F5F1E6");
        p.tertiary = Hex("D4A537");
        p.onTertiary = Hex("2A1B0E");
        p.success = Hex("4C93BE");
        p.onSuccess = Hex("14241B");
        p.successContainer = Hex("A8C49A");
        p.onSuccessContainer = Hex("14241B");
        p.warning = Hex("E08A3C");
        p.onWarning = Hex("2A1B0E");
        p.error = Hex("B23A48");
        p.onError = Hex("F5F1E6");
        p.frame = Hex("FFFFFF");
        p.frameGlow = 0.12f;
        p.outline = Hex("D4A537");
        p.outlineVariant = Hex("D4A537");
        p.inverseSurface = Hex("F5F1E6");
        p.inverseOnSurface = Hex("2A1B0E");
        p.cornerRadiusScale = 1f;
        p.borderWidthScale = 1f;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var colour);
        return colour;
    }
}
#endif
