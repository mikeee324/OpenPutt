#if UNITY_EDITOR
using System;
using dev.mikeee324.OpenPutt;
using UnityEngine;

/// <summary>
/// Ready-made palettes the palette inspector can load
/// </summary>
public static class OpenPuttPalettePresets
{
    public static readonly string[] Names = { "Nord", "Dracula", "Gruvbox Dark", "Solarized Light", "Green", "Chalkboard", "Christmas" };

    private static readonly Action<OpenPuttPalette>[] Loaders = { Nord, Dracula, GruvboxDark, SolarizedLight, Green, Chalkboard, Christmas };

    public static void Load(OpenPuttPalette p, int index)
    {
        if (index >= 0 && index < Loaders.Length)
            Loaders[index](p);
    }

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
    }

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
        p.onError = Hex("F8F8F2");
        p.frame = Hex("191A21");
        p.frameGlow = 1f;
        p.outline = Hex("6272A4");
        p.outlineVariant = Hex("44475A");
        p.inverseSurface = Hex("F8F8F2");
        p.inverseOnSurface = Hex("282A36");
    }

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
        p.onSecondary = Hex("EBDBB2");
        p.tertiary = Hex("689D6A");
        p.onTertiary = Hex("EBDBB2");
        p.success = Hex("98971A");
        p.onSuccess = Hex("282828");
        p.successContainer = Hex("689D6A");
        p.onSuccessContainer = Hex("EBDBB2");
        p.warning = Hex("D65D0E");
        p.onWarning = Hex("EBDBB2");
        p.error = Hex("CC241D");
        p.onError = Hex("EBDBB2");
        p.frame = Hex("1D2021");
        p.frameGlow = 1f;
        p.outline = Hex("504945");
        p.outlineVariant = Hex("3C3836");
        p.inverseSurface = Hex("EBDBB2");
        p.inverseOnSurface = Hex("282828");
    }

    public static void SolarizedLight(OpenPuttPalette p)
    {
        p.surface = Hex("FDF6E3");
        p.surfaceContainerLow = Hex("E4DDC8");
        p.surfaceContainer = Hex("EEE8D5");
        p.surfaceContainerHigh = Hex("E4DDC8");
        p.surfaceContainerHighest = Hex("F7F0DD");
        p.surfaceBright = Hex("EEE8D5");
        p.onSurface = Hex("586E75");
        p.surfaceVariant = Hex("EEE8D5");
        p.onSurfaceVariant = Hex("586E75");
        p.primary = Hex("268BD2");
        p.onPrimary = Hex("FFFFFF");
        p.secondary = Hex("2AA198");
        p.onSecondary = Hex("FFFFFF");
        p.tertiary = Hex("6C71C4");
        p.onTertiary = Hex("FFFFFF");
        p.success = Hex("859900");
        p.onSuccess = Hex("FFFFFF");
        p.successContainer = Hex("2AA198");
        p.onSuccessContainer = Hex("FFFFFF");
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
    }

    public static void Christmas(OpenPuttPalette p)
    {
        p.surface = Hex("14241B");
        p.surfaceContainerLow = Hex("7A1F2B");
        p.surfaceContainer = Hex("8E2A35");
        p.surfaceContainerHigh = Hex("1A3326");
        p.surfaceContainerHighest = Hex("1F4A35");
        p.surfaceBright = Hex("285A42");
        p.onSurface = Hex("F5F1E6");
        p.surfaceVariant = Hex("8E2A35");
        p.onSurfaceVariant = Hex("F5F1E6");
        p.primary = Hex("D4A537");
        p.onPrimary = Hex("2A1B0E");
        p.secondary = Hex("D4A537");
        p.onSecondary = Hex("2A1B0E");
        p.tertiary = Hex("D4A537");
        p.onTertiary = Hex("2A1B0E");
        p.success = Hex("3E7FA3");
        p.onSuccess = Hex("F5F1E6");
        p.successContainer = Hex("6B8F66");
        p.onSuccessContainer = Hex("F5F1E6");
        p.warning = Hex("E08A3C");
        p.onWarning = Hex("F5F1E6");
        p.error = Hex("B23A48");
        p.onError = Hex("F5F1E6");
        p.frame = Hex("FFFFFF");
        p.frameGlow = 0.12f;
        p.outline = Hex("D4A537");
        p.outlineVariant = Hex("D4A537");
        p.inverseSurface = Hex("F5F1E6");
        p.inverseOnSurface = Hex("2A1B0E");
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var colour);
        return colour;
    }
}
#endif
