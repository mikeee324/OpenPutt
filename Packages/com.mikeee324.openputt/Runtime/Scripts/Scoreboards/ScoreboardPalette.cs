using UdonSharp;
using UnityEngine;

namespace dev.mikeee324.OpenPutt
{
    /// <summary>
    /// Every colour the scoreboards and HUD use, named by role. Static graphics are tagged with a ScoreboardPaletteRole and recoloured in the editor; score cells and tabs read these at runtime.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ScoreboardPalette : UdonSharpBehaviour
    {
        #region Public Settings

        [OpenPuttDescription("The colour palette for the scoreboards and the desktop/mobile HUD. Changes are pushed to every tagged graphic in the scene straight away, and again on build.")]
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

        [OpenPuttFoldoutGroup("Inverse"), Tooltip("Light-on-dark inverted elements like input fields")]
        public Color inverseSurface = Color.white;

        [OpenPuttFoldoutGroup("Inverse")]
        public Color inverseOnSurface = new Color(0.19607843f, 0.19607843f, 0.19607843f, 1f);

        #endregion

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        #region Unity Events

        private void OnValidate()
        {
            // Graphics can't be touched during OnValidate
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null)
                    ScoreboardPaletteRole.ApplyToScene(this);
            };
        }

        #endregion

        #region Helpers

        public Color GetColour(ScoreboardPaletteColour role)
        {
            switch (role)
            {
                case ScoreboardPaletteColour.Surface: return surface;
                case ScoreboardPaletteColour.SurfaceContainerLow: return surfaceContainerLow;
                case ScoreboardPaletteColour.SurfaceContainer: return surfaceContainer;
                case ScoreboardPaletteColour.SurfaceContainerHigh: return surfaceContainerHigh;
                case ScoreboardPaletteColour.SurfaceContainerHighest: return surfaceContainerHighest;
                case ScoreboardPaletteColour.SurfaceBright: return surfaceBright;
                case ScoreboardPaletteColour.OnSurface: return onSurface;
                case ScoreboardPaletteColour.Primary: return primary;
                case ScoreboardPaletteColour.OnPrimary: return onPrimary;
                case ScoreboardPaletteColour.Secondary: return secondary;
                case ScoreboardPaletteColour.OnSecondary: return onSecondary;
                case ScoreboardPaletteColour.Tertiary: return tertiary;
                case ScoreboardPaletteColour.OnTertiary: return onTertiary;
                case ScoreboardPaletteColour.Success: return success;
                case ScoreboardPaletteColour.OnSuccess: return onSuccess;
                case ScoreboardPaletteColour.Warning: return warning;
                case ScoreboardPaletteColour.OnWarning: return onWarning;
                case ScoreboardPaletteColour.Error: return error;
                case ScoreboardPaletteColour.OnError: return onError;
                case ScoreboardPaletteColour.InverseSurface: return inverseSurface;
                case ScoreboardPaletteColour.InverseOnSurface: return inverseOnSurface;
                case ScoreboardPaletteColour.SuccessContainer: return successContainer;
                case ScoreboardPaletteColour.OnSuccessContainer: return onSuccessContainer;
                case ScoreboardPaletteColour.Outline: return outline;
                case ScoreboardPaletteColour.OutlineVariant: return outlineVariant;
                case ScoreboardPaletteColour.Frame: return frame;
                default: return Color.magenta;
            }
        }

        #endregion
#endif
    }
}
