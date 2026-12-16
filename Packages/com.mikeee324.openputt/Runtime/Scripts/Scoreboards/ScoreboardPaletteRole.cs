#if !COMPILER_UDONSHARP
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    public enum ScoreboardPaletteColour
    {
        Surface,
        SurfaceContainerLow,
        SurfaceContainer,
        SurfaceContainerHigh,
        SurfaceContainerHighest,
        SurfaceBright,
        OnSurface,
        Primary,
        OnPrimary,
        Secondary,
        OnSecondary,
        Tertiary,
        OnTertiary,
        Success,
        OnSuccess,
        Warning,
        OnWarning,
        Error,
        OnError,
        InverseSurface,
        InverseOnSurface,
        SuccessContainer,
        OnSuccessContainer,
        Outline,
        OutlineVariant,
        Frame,
    }

    /// <summary>
    /// Editor-only tag that gives a UI Graphic its colour from the ScoreboardPalette. Stripped from builds.
    /// </summary>
    [RequireComponent(typeof(Graphic)), DisallowMultipleComponent]
    public class ScoreboardPaletteRole : MonoBehaviour, IEditorOnly
    {
        public ScoreboardPaletteColour colour = ScoreboardPaletteColour.OnSurface;

        [Range(0f, 1f), Tooltip("Multiplies the palette colour's alpha")]
        public float opacity = 1f;

#if UNITY_EDITOR
        /// <summary>
        /// Recolours every tagged graphic in the palette's scene (scoreboards, desktop/mobile HUD, etc.)
        /// </summary>
        public static void ApplyToScene(ScoreboardPalette palette)
        {
            if (palette == null || !palette.gameObject.scene.IsValid())
                return;

            foreach (var root in palette.gameObject.scene.GetRootGameObjects())
                foreach (var role in root.GetComponentsInChildren<ScoreboardPaletteRole>(true))
                    role.Apply(palette);

            SetBorderColour(palette.outlineMaterials, palette.outline);
            SetBorderColour(palette.outlineVariantMaterials, palette.outlineVariant);
            SetFrameColour(palette.frameMaterials, palette.frame, palette.frameGlow);
        }

        private static readonly int ColourId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColourId = Shader.PropertyToID("_EmissionColor");

        private static void SetFrameColour(Material[] materials, Color colour, float glow)
        {
            if (materials == null)
                return;

            var emission = colour.linear * glow;
            emission.a = 1f;
            foreach (var material in materials)
            {
                if (material == null || !material.HasProperty(ColourId))
                    continue;
                if (material.GetColor(ColourId) == colour && (!material.HasProperty(EmissionColourId) || material.GetColor(EmissionColourId) == emission))
                    continue;

                UnityEditor.Undo.RecordObject(material, "Apply Scoreboard Palette");
                material.SetColor(ColourId, colour);
                if (material.HasProperty(EmissionColourId))
                    material.SetColor(EmissionColourId, emission);
                UnityEditor.EditorUtility.SetDirty(material);
            }
        }

        private static readonly int BorderColourId = Shader.PropertyToID("_BorderColor");

        // Borders live on shared materials, so this edits the material assets themselves
        private static void SetBorderColour(Material[] materials, Color colour)
        {
            if (materials == null)
                return;

            foreach (var material in materials)
            {
                if (material == null || !material.HasProperty(BorderColourId) || material.GetColor(BorderColourId) == colour)
                    continue;

                UnityEditor.Undo.RecordObject(material, "Apply Scoreboard Palette");
                material.SetColor(BorderColourId, colour);
                UnityEditor.EditorUtility.SetDirty(material);
            }
        }

        public void Apply(ScoreboardPalette palette)
        {
            var graphic = GetComponent<Graphic>();
            if (graphic == null)
                return;

            var newColour = palette.GetColour(colour);
            newColour.a *= opacity;
            if (graphic.color == newColour)
                return;

            UnityEditor.Undo.RecordObject(graphic, "Apply Scoreboard Palette");
            graphic.color = newColour;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
        }

        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                var manager = FindObjectOfType<ScoreboardManager>();
                if (manager != null && manager.palette != null)
                    Apply(manager.palette);
            };
        }
#endif
    }
}
#endif
