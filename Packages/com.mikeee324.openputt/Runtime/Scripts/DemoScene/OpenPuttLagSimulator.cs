using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    /// <summary>
    /// Test tool: click it to cycle through simulated low framerates for the local player only, by stalling each frame.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OpenPuttLagSimulator : UdonSharpBehaviour
    {
        [OpenPuttDescription("Test tool. Click it to cycle through simulated low framerates (local player only) so you can check how swings feel when a headset is struggling. Leave it out of real worlds.")]
        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Optional label that shows the current mode and measured framerate")]
        public TMP_Text label;

        private int mode;
        private float lastFrameEnd;
        private float fpsSmoothed;
        private float nextLabelUpdate;

        private string[] modeNames = { "Off", "20-25 fps", "30-45 fps", "Jittery 20-60 fps", "Random hitches" };

        private void Start()
        {
            UpdateText();
        }

        public override void Interact()
        {
            mode = (mode + 1) % modeNames.Length;
            UpdateText();
            OpenPuttUtils.Log(this, $"Lag simulator: {modeNames[mode]}");
        }

        private void Update()
        {
            if (Time.deltaTime > 0f)
                fpsSmoothed = Mathf.Lerp(fpsSmoothed, 1f / Time.deltaTime, 1f - Mathf.Exp(-4f * Time.deltaTime));

            if (Time.time >= nextLabelUpdate)
            {
                nextLabelUpdate = Time.time + 0.25f;
                UpdateText();
            }

            if (mode == 0) return;

            // Stall until this frame has lasted as long as the picked frame time
            var until = lastFrameEnd + PickFrameSeconds();

            // Never stall long enough to look like a hang
            var now = Time.realtimeSinceStartup;
            if (until - now > 0.2f)
                until = now + 0.2f;

            while (Time.realtimeSinceStartup < until) { }

            lastFrameEnd = Time.realtimeSinceStartup;
        }

        private float PickFrameSeconds()
        {
            switch (mode)
            {
                case 1:
                    return Random.Range(0.040f, 0.050f);
                case 2:
                    return Random.Range(0.022f, 0.033f);
                case 3:
                    return Random.Range(0.0167f, 0.050f);
                case 4:
                    return Random.value < 0.04f ? Random.Range(0.08f, 0.15f) : 0f;
                default:
                    return 0f;
            }
        }

        private void UpdateText()
        {
            InteractionText = $"Lag: {modeNames[mode]} (click to change)";

            if (Utilities.IsValid(label))
                label.text = $"Lag: {modeNames[mode]}\n{fpsSmoothed:F0} fps";
        }
    }
}
