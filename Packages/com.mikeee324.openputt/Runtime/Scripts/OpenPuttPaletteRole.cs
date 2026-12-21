#if !COMPILER_UDONSHARP
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    public enum OpenPuttPaletteColour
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
        SurfaceVariant,
        OnSurfaceVariant,
    }

    /// <summary>
    /// Editor-only tag that gives a UI Graphic its colour from the OpenPuttPalette. Stripped from builds.
    /// </summary>
    [RequireComponent(typeof(Graphic)), DisallowMultipleComponent]
    public class OpenPuttPaletteRole : MonoBehaviour, IEditorOnly
    {
        public OpenPuttPaletteColour colour = OpenPuttPaletteColour.OnSurface;

        [Range(0f, 1f), Tooltip("Multiplies the palette colour's alpha")]
        public float opacity = 1f;

#if UNITY_EDITOR
        /// <summary>
        /// Recolours every tagged graphic in the palette's scene (scoreboards, desktop/mobile HUD, etc.)
        /// </summary>
        public static void ApplyToScene(OpenPuttPalette palette)
        {
            if (palette == null || !palette.gameObject.scene.IsValid())
                return;

            foreach (var root in palette.gameObject.scene.GetRootGameObjects())
                foreach (var role in root.GetComponentsInChildren<OpenPuttPaletteRole>(true))
                    role.Apply(palette);

            foreach (var root in palette.gameObject.scene.GetRootGameObjects())
                foreach (var scoreboard in root.GetComponentsInChildren<Scoreboard>(true))
                    CollectTabContent(scoreboard);

            ApplyMaterials(palette);
        }

        private static readonly int ColourId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColourId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BorderColourId = Shader.PropertyToID("_BorderColor");
        private const string ThemedMaterialRoot = "Assets/OpenPuttPalette";

        /// <summary>
        /// Borders and frames live on shared package materials. Rather than edit those, the palette makes its own copies under Assets/OpenPuttPalette/&lt;scene&gt; and swaps the scene over to them.
        /// A material that already matches the palette is used as-is, so a default palette makes no copies.
        /// </summary>
        private static void ApplyMaterials(OpenPuttPalette palette)
        {
            var frameEmission = palette.frame.linear * palette.frameGlow;
            frameEmission.a = 1f;

            var sources = new System.Collections.Generic.List<Material>();
            var targets = new System.Collections.Generic.List<Material>();
            AddThemed(palette, palette.outlineMaterials, sources, targets, m =>
            {
                m.SetColor(BorderColourId, palette.outline);
                ApplyShape(palette, m);
            });
            AddThemed(palette, palette.outlineVariantMaterials, sources, targets, m =>
            {
                m.SetColor(BorderColourId, palette.outlineVariant);
                ApplyShape(palette, m);
            });
            AddThemed(palette, palette.frameMaterials, sources, targets, m =>
            {
                m.SetColor(ColourId, palette.frame);
                if (m.HasProperty(EmissionColourId))
                    m.SetColor(EmissionColourId, frameEmission);
            });

            // Swap every user of a source material (or of an older copy of it) over to the current target
            foreach (var root in palette.gameObject.scene.GetRootGameObjects())
            {
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                {
                    // TMP's material getter makes an instance, and text never uses these materials anyway
                    if (graphic is TMPro.TMP_Text)
                        continue;
                    var target = FindTarget(graphic.material, sources, targets, palette);
                    if (target == null || graphic.material == target)
                        continue;
                    UnityEditor.Undo.RecordObject(graphic, "Apply OpenPutt Palette");
                    graphic.material = target;
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
                }

                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    var changed = false;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        var target = FindTarget(materials[i], sources, targets, palette);
                        if (target == null || materials[i] == target)
                            continue;
                        materials[i] = target;
                        changed = true;
                    }
                    if (!changed)
                        continue;
                    UnityEditor.Undo.RecordObject(renderer, "Apply OpenPutt Palette");
                    renderer.sharedMaterials = materials;
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }

            // Masked UI draws with cached stencil copies of its material, which keep the old colours until rebuilt
            StencilMaterial.ClearAll();
            foreach (var root in palette.gameObject.scene.GetRootGameObjects())
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                    graphic.SetMaterialDirty();

            // Runtime-spawned UI (callouts) looks its material up through these
            var newSources = sources.ToArray();
            var newTargets = targets.ToArray();
            if (palette.themedMaterialSources != null && palette.themedMaterials != null
                && System.Linq.Enumerable.SequenceEqual(palette.themedMaterialSources, newSources)
                && System.Linq.Enumerable.SequenceEqual(palette.themedMaterials, newTargets))
                return;
            UnityEditor.Undo.RecordObject(palette, "Apply OpenPutt Palette");
            palette.themedMaterialSources = newSources;
            palette.themedMaterials = newTargets;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(palette);
        }

        private static void AddThemed(OpenPuttPalette palette, Material[] materials, System.Collections.Generic.List<Material> sources, System.Collections.Generic.List<Material> targets, System.Action<Material> theme)
        {
            if (materials == null)
                return;

            foreach (var source in materials)
            {
                if (source == null || sources.Contains(source))
                    continue;

                // Theme a scratch copy to see whether the source already matches
                var preview = new Material(source);
                preview.name = source.name;
                theme(preview);
                var path = ThemedMaterialPath(palette, source);
                var copy = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                var matches = MaterialsMatch(preview, source);

                Material target;
                if (matches && copy == null)
                {
                    target = source;
                }
                else
                {
                    if (copy == null)
                    {
                        EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                        copy = new Material(source);
                        UnityEditor.AssetDatabase.CreateAsset(copy, path);
                    }

                    if (!MaterialsMatch(preview, copy))
                    {
                        copy.shader = source.shader;
                        copy.CopyPropertiesFromMaterial(preview);
                        UnityEditor.EditorUtility.SetDirty(copy);
                    }
                    target = copy;
                }

                Object.DestroyImmediate(preview);
                sources.Add(source);
                targets.Add(target);
            }
        }

        private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
        private static readonly int BorderWidthId = Shader.PropertyToID("_BorderWidth");

        // Scales a fresh copy of the source material, so applying twice doesn't compound
        private static void ApplyShape(OpenPuttPalette palette, Material material)
        {
            if (material.HasProperty(BorderWidthId))
                material.SetFloat(BorderWidthId, material.GetFloat(BorderWidthId) * palette.borderWidthScale);

            var fixedShape = palette.fixedShapeMaterials != null && System.Array.Exists(palette.fixedShapeMaterials, m => m != null && m.name == material.name);
            if (!fixedShape && material.HasProperty(CornerRadiusId))
                material.SetVector(CornerRadiusId, material.GetVector(CornerRadiusId) * palette.cornerRadiusScale);
        }

        private static bool MaterialsMatch(Material a, Material b)
        {
            return a.shader == b.shader && ColourMatches(a, b, BorderColourId) && ColourMatches(a, b, ColourId) && ColourMatches(a, b, EmissionColourId)
                && FloatMatches(a, b, BorderWidthId) && VectorMatches(a, b, CornerRadiusId);
        }

        private static bool FloatMatches(Material a, Material b, int id)
        {
            return !a.HasProperty(id) || !b.HasProperty(id) || Mathf.Abs(a.GetFloat(id) - b.GetFloat(id)) < 0.0001f;
        }

        private static bool VectorMatches(Material a, Material b, int id)
        {
            return !a.HasProperty(id) || !b.HasProperty(id) || (a.GetVector(id) - b.GetVector(id)).sqrMagnitude < 0.0000001f;
        }

        // Loose compare so a colour that round-trips through linear space still counts as unchanged
        private static bool ColourMatches(Material a, Material b, int id)
        {
            if (!a.HasProperty(id) || !b.HasProperty(id))
                return true;
            var x = a.GetColor(id);
            var y = b.GetColor(id);
            return Mathf.Abs(x.r - y.r) < 0.002f && Mathf.Abs(x.g - y.g) < 0.002f && Mathf.Abs(x.b - y.b) < 0.002f && Mathf.Abs(x.a - y.a) < 0.002f;
        }

        private static Material FindTarget(Material material, System.Collections.Generic.List<Material> sources, System.Collections.Generic.List<Material> targets, OpenPuttPalette palette)
        {
            if (material == null)
                return null;
            for (var i = 0; i < sources.Count; i++)
            {
                if (material == sources[i] || material == targets[i])
                    return targets[i];
                // An old copy left from an earlier apply of this palette
                if (UnityEditor.AssetDatabase.GetAssetPath(material) == ThemedMaterialPath(palette, sources[i]))
                    return targets[i];
            }
            return null;
        }

        private static string ThemedMaterialPath(OpenPuttPalette palette, Material source)
        {
            return $"{ThemedMaterialRoot}/{palette.gameObject.scene.name}/{source.name}.mat";
        }

        private static void EnsureFolder(string folder)
        {
            if (UnityEditor.AssetDatabase.IsValidFolder(folder))
                return;
            var parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            UnityEditor.AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        // Text-coloured graphics sitting on a scoreboard tab, so the scoreboard can flip them to onPrimary when that tab is selected
        private static void CollectTabContent(Scoreboard scoreboard)
        {
            var tabs = new[]
            {
                scoreboard.scoreboardTabBackground, scoreboard.scoreboardTimerTabBackground, scoreboard.infoTabBackground,
                scoreboard.settingsTabBackground, scoreboard.devModeTabBackground, scoreboard.openPuttTabBackground,
                scoreboard.infoVRTabBackground, scoreboard.infoDesktopTabBackground, scoreboard.infoMobileTabBackground,
            };

            var content = new System.Collections.Generic.List<Graphic>();
            var owners = new System.Collections.Generic.List<Button>();
            foreach (var role in scoreboard.GetComponentsInChildren<OpenPuttPaletteRole>(true))
            {
                if (role.colour != OpenPuttPaletteColour.OnSurface)
                    continue;
                var graphic = role.GetComponent<Graphic>();
                var owner = role.GetComponentInParent<Button>(true);
                if (graphic == null || owner == null || owner.targetGraphic == graphic || System.Array.IndexOf(tabs, owner) < 0)
                    continue;
                content.Add(graphic);
                owners.Add(owner);
            }

            if (scoreboard.tabContent != null && scoreboard.tabContentOwner != null
                && System.Linq.Enumerable.SequenceEqual(scoreboard.tabContent, content)
                && System.Linq.Enumerable.SequenceEqual(scoreboard.tabContentOwner, owners))
                return;

            UnityEditor.Undo.RecordObject(scoreboard, "Apply OpenPutt Palette");
            scoreboard.tabContent = content.ToArray();
            scoreboard.tabContentOwner = owners.ToArray();
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(scoreboard);
        }

        public void Apply(OpenPuttPalette palette)
        {
            var graphic = GetComponent<Graphic>();
            if (graphic == null)
                return;

            var newColour = palette.GetColour(colour);
            newColour.a *= opacity;
            if (graphic.color == newColour)
                return;

            UnityEditor.Undo.RecordObject(graphic, "Apply OpenPutt Palette");
            graphic.color = newColour;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
        }
#endif
    }
}
#endif
