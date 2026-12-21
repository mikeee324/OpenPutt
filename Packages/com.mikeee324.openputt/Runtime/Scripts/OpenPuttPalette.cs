using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    /// <summary>
    /// Every colour the scoreboards and HUD use, named by role. Static graphics are tagged with a OpenPuttPaletteRole and recoloured in the editor; score cells and tabs read these at runtime.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OpenPuttPalette : UdonSharpBehaviour
    {
        #region Public Settings

        [OpenPuttDescription("The colour palette for the scoreboards and the desktop/mobile HUD. Changes are not applied straight away. Press Apply Palette To Scene to see them; they are also applied automatically when the world is built.")]
        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Base background of the whole board, scroll areas and slider tracks")]
        public Color surface = new Color(0.18039216f, 0.20392157f, 0.2509804f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Scoreboard header row (hole numbers)")]
        public Color surfaceContainerLow = new Color(0.23137255f, 0.25882354f, 0.32156864f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Scoreboard par row")]
        public Color surfaceContainer = new Color(0.2627451f, 0.29803923f, 0.36862746f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Panels, settings sections, tab bar and unselected sub tabs")]
        public Color surfaceContainerHigh = new Color(0.29803923f, 0.3372549f, 0.41568628f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Player rows (even)")]
        public Color surfaceContainerHighest = new Color(0.33333334f, 0.3764706f, 0.4627451f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Player rows (odd)")]
        public Color surfaceBright = new Color(0.3647059f, 0.41568628f, 0.50980395f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Text and icons on any surface")]
        public Color onSurface = Color.white;

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Desktop/mobile HUD buttons and panels")]
        public Color surfaceVariant = new Color(0.2627451f, 0.29803923f, 0.36862746f, 1f);

        [OpenPuttFoldoutGroup("Surfaces"), Tooltip("Text and icons on the desktop/mobile HUD")]
        public Color onSurfaceVariant = Color.white;

        [OpenPuttFoldoutGroup("Accents"), Tooltip("Selected tabs and the hole a player is currently playing")]
        public Color primary = new Color(0.36862746f, 0.5058824f, 0.6745098f, 1f);

        [OpenPuttFoldoutGroup("Accents")]
        public Color onPrimary = Color.white;

        [OpenPuttFoldoutGroup("Accents"), Tooltip("Slider fills")]
        public Color secondary = new Color(0.5058824f, 0.6313726f, 0.75686276f, 1f);

        [OpenPuttFoldoutGroup("Accents")]
        public Color onSecondary = new Color(0.18039216f, 0.20392157f, 0.2509804f, 1f);

        [OpenPuttFoldoutGroup("Accents"), Tooltip("Header title text")]
        public Color tertiary = new Color(0.53333336f, 0.7529412f, 0.8156863f, 1f);

        [OpenPuttFoldoutGroup("Accents")]
        public Color onTertiary = new Color(0.18039216f, 0.20392157f, 0.2509804f, 1f);

        [OpenPuttFoldoutGroup("Status"), Tooltip("Under par scores and confirm-safe buttons")]
        public Color success = new Color(0.6392157f, 0.74509805f, 0.54901963f, 1f);

        [OpenPuttFoldoutGroup("Status")]
        public Color onSuccess = Color.white;

        [OpenPuttFoldoutGroup("Status"), Tooltip("Softer success, used for on par scores")]
        public Color successContainer = new Color(0.6392157f, 0.74509805f, 0.54901963f, 1f);

        [OpenPuttFoldoutGroup("Status")]
        public Color onSuccessContainer = Color.white;

        [OpenPuttFoldoutGroup("Status"), Tooltip("Reset button and update notices")]
        public Color warning = new Color(0.8156863f, 0.5294118f, 0.4392157f, 1f);

        [OpenPuttFoldoutGroup("Status")]
        public Color onWarning = Color.white;

        [OpenPuttFoldoutGroup("Status"), Tooltip("Over par scores and destructive buttons")]
        public Color error = new Color(0.7490196f, 0.38039216f, 0.41568628f, 1f);

        [OpenPuttFoldoutGroup("Status")]
        public Color onError = Color.white;

        [OpenPuttFoldoutGroup("Frames"), Tooltip("3D frame around the scoreboards and portable menu")]
        public Color frame = new Color(0.09411766f, 0.1137255f, 0.15294118f, 1f);

        [OpenPuttFoldoutGroup("Frames"), Range(0f, 1f), Tooltip("How much the frame glows in the dark (1 = glows at its full colour)")]
        public float frameGlow = 1f;

        [OpenPuttFoldoutGroup("Frames"), Tooltip("Materials coloured with frame")]
        public Material[] frameMaterials;

        [OpenPuttFoldoutGroup("Borders"), Tooltip("Borders on scoreboard panels, tabs, buttons and sliders")]
        public Color outline = new Color(0.23137255f, 0.25882354f, 0.32156864f, 1f);

        [OpenPuttFoldoutGroup("Borders"), Tooltip("Borders on the desktop/mobile HUD and notifications")]
        public Color outlineVariant = new Color(0.18039216f, 0.20392157f, 0.2509804f, 1f);

        [OpenPuttFoldoutGroup("Borders"), Tooltip("Rounded-rect UI materials whose border uses outline")]
        public Material[] outlineMaterials;

        [OpenPuttFoldoutGroup("Borders"), Tooltip("Rounded-rect UI materials whose border uses outlineVariant")]
        public Material[] outlineVariantMaterials;

        [OpenPuttFoldoutGroup("Shape"), Range(0f, 2f), Tooltip("Multiplies the corner radius of every rounded-rect UI material (0 = square corners)")]
        public float cornerRadiusScale = 1f;

        [OpenPuttFoldoutGroup("Shape"), Range(0f, 3f), Tooltip("Multiplies the border thickness of every rounded-rect UI material (0 = no borders)")]
        public float borderWidthScale = 1f;

        [OpenPuttFoldoutGroup("Shape"), Tooltip("Materials that keep their corner radius, like round slider handles and the score circle")]
        public Material[] fixedShapeMaterials;

        /// <summary>
        /// Package materials and the palette's themed copies of them, filled in the editor
        /// </summary>
        [HideInInspector] public Material[] themedMaterialSources;
        [HideInInspector] public Material[] themedMaterials;

        [OpenPuttFoldoutGroup("Inverse"), Tooltip("Light-on-dark inverted elements like input fields")]
        public Color inverseSurface = Color.white;

        [OpenPuttFoldoutGroup("Inverse")]
        public Color inverseOnSurface = new Color(0.19607843f, 0.19607843f, 0.19607843f, 1f);

        #endregion

        #region Public API

        /// <summary>
        /// The palette's themed copy of a package material, or the material itself if it has none. For UI spawned at runtime.
        /// </summary>
        public Material GetThemedMaterial(Material source)
        {
            if (!Utilities.IsValid(source) || !Utilities.IsValid(themedMaterialSources) || !Utilities.IsValid(themedMaterials))
                return source;

            var count = Mathf.Min(themedMaterialSources.Length, themedMaterials.Length);
            for (var i = 0; i < count; i++)
            {
                if (themedMaterialSources[i] == source && Utilities.IsValid(themedMaterials[i]))
                    return themedMaterials[i];
            }
            return source;
        }

        #endregion

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        #region Helpers

        public Color GetColour(OpenPuttPaletteColour role)
        {
            switch (role)
            {
                case OpenPuttPaletteColour.Surface: return surface;
                case OpenPuttPaletteColour.SurfaceContainerLow: return surfaceContainerLow;
                case OpenPuttPaletteColour.SurfaceContainer: return surfaceContainer;
                case OpenPuttPaletteColour.SurfaceContainerHigh: return surfaceContainerHigh;
                case OpenPuttPaletteColour.SurfaceContainerHighest: return surfaceContainerHighest;
                case OpenPuttPaletteColour.SurfaceBright: return surfaceBright;
                case OpenPuttPaletteColour.OnSurface: return onSurface;
                case OpenPuttPaletteColour.Primary: return primary;
                case OpenPuttPaletteColour.OnPrimary: return onPrimary;
                case OpenPuttPaletteColour.Secondary: return secondary;
                case OpenPuttPaletteColour.OnSecondary: return onSecondary;
                case OpenPuttPaletteColour.Tertiary: return tertiary;
                case OpenPuttPaletteColour.OnTertiary: return onTertiary;
                case OpenPuttPaletteColour.Success: return success;
                case OpenPuttPaletteColour.OnSuccess: return onSuccess;
                case OpenPuttPaletteColour.Warning: return warning;
                case OpenPuttPaletteColour.OnWarning: return onWarning;
                case OpenPuttPaletteColour.Error: return error;
                case OpenPuttPaletteColour.OnError: return onError;
                case OpenPuttPaletteColour.InverseSurface: return inverseSurface;
                case OpenPuttPaletteColour.InverseOnSurface: return inverseOnSurface;
                case OpenPuttPaletteColour.SuccessContainer: return successContainer;
                case OpenPuttPaletteColour.OnSuccessContainer: return onSuccessContainer;
                case OpenPuttPaletteColour.Outline: return outline;
                case OpenPuttPaletteColour.OutlineVariant: return outlineVariant;
                case OpenPuttPaletteColour.Frame: return frame;
                case OpenPuttPaletteColour.SurfaceVariant: return surfaceVariant;
                case OpenPuttPaletteColour.OnSurfaceVariant: return onSurfaceVariant;
                default: return Color.magenta;
            }
        }

        #endregion
#endif
    }
}
