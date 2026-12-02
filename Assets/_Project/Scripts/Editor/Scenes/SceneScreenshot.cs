#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ZombieGame.Editor.Content;
using ZombieGame.UI;
using ZombieGame.World;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Renders a scene's main camera to a PNG from batch mode, so a change can be looked at
    /// without opening the editor.
    /// </summary>
    /// <remarks>
    /// This is the project's answer to "does it actually look right?" in an automated run: nothing
    /// else in the pipeline catches a scene that renders black, a missing light, or a sprite that
    /// imported wrong. The output is a picture a human reads, not an assertion — it does not
    /// replace playing the game.
    /// Run with
    /// <c>-executeMethod ZombieGame.Editor.Scenes.SceneScreenshot.CaptureFromCommandLine</c> plus
    /// <c>-scene &lt;asset path&gt;</c>, <c>-output &lt;png path&gt;</c> and optionally
    /// <c>-width</c> / <c>-height</c>, and <c>-view x,y,size</c> to pull the camera back over a
    /// whole map.
    /// </remarks>
    public static class SceneScreenshot
    {
        /// <summary>The game's reference resolution, from the art direction in PROJECT.md.</summary>
        public const int ReferenceWidth = 480;

        /// <summary>The game's reference resolution, from the art direction in PROJECT.md.</summary>
        public const int ReferenceHeight = 270;

        /// <summary>
        /// Captures the sandbox at twice the reference resolution. Integer scaling keeps every
        /// source pixel a clean 2x2 block, so what you see is what the game renders.
        /// </summary>
        [MenuItem("ZombieGame/Scenes/Capture Sandbox Screenshot")]
        public static void CaptureSandbox()
        {
            string output = Path.Combine(
                Path.GetDirectoryName(Application.dataPath) ?? ".", "Sandbox.png");
            Capture(ProjectScenes.Sandbox, output, ReferenceWidth * 2, ReferenceHeight * 2);
        }

        /// <summary>Entry point for batch mode; reads its arguments from the command line.</summary>
        public static void CaptureFromCommandLine()
        {
            string scenePath = ArgumentOr("-scene", ProjectScenes.Sandbox);
            string output = ArgumentOr("-output", "Screenshot.png");
            int width = int.Parse(ArgumentOr("-width", (ReferenceWidth * 2).ToString()));
            int height = int.Parse(ArgumentOr("-height", (ReferenceHeight * 2).ToString()));
            string show = ArgumentOr("-show", string.Empty);
            string region = ArgumentOr("-region", string.Empty);
            string hide = ArgumentOr("-hide", string.Empty);
            string view = ArgumentOr("-view", string.Empty);

            Capture(scenePath, output, width, height, show, region, hide, view);
        }

        /// <summary>
        /// Opens <paramref name="scenePath"/>, renders its main camera and writes a PNG.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scene has no usable camera.</exception>
        /// <param name="show">
        /// An object in the scene to switch on before rendering, for a screen that starts
        /// hidden. Without it a menu's second screen could only ever be photographed by hand.
        /// </param>
        /// <param name="region">
        /// A region on the world map to open before rendering. The map.s second step is a
        /// state, not a hidden object, so it cannot be reached by switching something on; and a
        /// view that can only be photographed by playing the game is a view nobody checks.
        /// </param>
        /// <param name="hide">
        /// An object to switch off before rendering, for a screen that is normally on. With
        /// <paramref name="show"/> it is how a state the game switches between — the base by
        /// day and the same plot at night — can be photographed from a stopped editor at all.
        /// </param>
        public static void Capture(
            string scenePath,
            string outputPath,
            int width,
            int height,
            string show = "",
            string region = "",
            string hide = "",
            string view = "")
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(width), $"{width}x{height}", "A screenshot needs a positive size.");
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!string.IsNullOrEmpty(show))
            {
                Switch(scene, show, on: true);
            }

            if (!string.IsNullOrEmpty(hide))
            {
                Switch(scene, hide, on: false);
            }

            if (!string.IsNullOrEmpty(region))
            {
                OpenRegion(scene, region);
            }

            Camera? camera = FindCamera(scene);
            if (camera is null)
            {
                throw new InvalidOperationException($"'{scenePath}' has no camera to render from.");
            }

            if (!string.IsNullOrEmpty(view))
            {
                PullBack(camera, view);
            }

            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24)
            {
                sRGB = true,
            };
            RenderTexture target = RenderTexture.GetTemporary(descriptor);
            RenderTexture? previousActive = RenderTexture.active;
            RenderTexture? previousTarget = camera.targetTexture;

            var readback = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);

            try
            {
                // Anything drawing into its own texture goes first, or the HUD samples a
                // texture nothing has written to and the screenshot shows the minimap as a
                // blank square. Which is exactly how this was found.
                RenderOffscreenCameras(scene);

                camera.targetTexture = target;
                Render(camera, target);

                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                readback.Apply();

                string? directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                File.WriteAllBytes(outputPath, readback.EncodeToPNG());
                Debug.Log($"[Screenshot] {scenePath} -> {outputPath} ({width}x{height})");
            }
            finally
            {
                RenderTexture.active = previousActive;
                camera.targetTexture = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(readback);
            }
        }

        /// <summary>
        /// Moves the camera and widens it, so a whole map fits in one picture.
        /// </summary>
        /// <remarks>
        /// Written as <c>x,y,size</c>, where size is half the height in world units. The game
        /// itself never does this — the Pixel Perfect camera owns the zoom and is switched off
        /// here — so this is for looking at a map, not for seeing what a player sees.
        /// </remarks>
        private static void PullBack(Camera camera, string view)
        {
            string[] parts = view.Split(',');
            if (parts.Length != 3
                || !Number(parts[0], out float x)
                || !Number(parts[1], out float y)
                || !Number(parts[2], out float size)
                || size <= 0f)
            {
                throw new ArgumentException(
                    $"A view is written x,y,size, not '{view}'.", nameof(view));
            }

            var pixelPerfect = camera.GetComponent<PixelPerfectCamera>();
            if (pixelPerfect != null)
            {
                pixelPerfect.enabled = false;
            }

            camera.transform.position = new Vector3(x, y, camera.transform.position.z);
            camera.orthographic = true;
            camera.orthographicSize = size;
        }

        /// <summary>A number written the same way whatever the machine's language is.</summary>
        private static bool Number(string text, out float value) =>
            float.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value);

        /// <summary>
        /// Draws every camera in the scene that renders into a texture of its own.
        /// </summary>
        /// <remarks>
        /// Outside play mode nothing renders on its own, so a minimap camera is never asked to
        /// draw and the texture the HUD samples stays empty. One pass over them before the shot
        /// makes a screenshot show what a player would see rather than what a stopped editor
        /// happens to hold.
        /// </remarks>
        private static void RenderOffscreenCameras(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera other in root.GetComponentsInChildren<Camera>(includeInactive: false))
                {
                    if (other.targetTexture != null)
                    {
                        Render(other, other.targetTexture);
                    }
                }
            }
        }

        private static void Render(Camera camera, RenderTexture target)
        {
            // URP ignores Camera.Render; a render request is the supported way to drive a single
            // camera by hand. Older pipelines still need the direct call, hence the fallback.
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
                return;
            }

            camera.Render();
        }

        /// <summary>
        /// Switches on the first object of that name, wherever it hangs in the scene.
        /// </summary>
        /// <remarks>
        /// Searches the inactive objects too, which is the whole point: what is wanted is the
        /// screen that is off. Says so in the log and carries on when there is no such object,
        /// because a screenshot of the wrong thing is more useful than no screenshot at all.
        /// </remarks>
        private static void Switch(Scene scene, string wanted, bool on)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform found in
                         root.GetComponentsInChildren<Transform>(includeInactive: true))
                {
                    if (found.gameObject.name == wanted)
                    {
                        found.gameObject.SetActive(on);
                        return;
                    }
                }
            }

            Debug.LogWarning($"[Screenshot] nothing in the scene is called '{wanted}'.");
        }

        /// <summary>
        /// Opens the world map onto one region, as clicking into it would.
        /// </summary>
        /// <remarks>
        /// Runs against a stopped editor, which is the point: the presenter lays the view out
        /// from its serialized references and does not need the game to be playing, so the
        /// second step of the map can be photographed in the same batch as the first.
        /// </remarks>
        private static void OpenRegion(Scene scene, string wanted)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var presenter = root.GetComponentInChildren<WorldMapPresenter>(true);
                if (presenter == null)
                {
                    continue;
                }

                WorldAtlas? atlas = WorldLibrary.Load();
                if (atlas == null)
                {
                    break;
                }

                foreach (RegionDefinition region in atlas.Regions)
                {
                    if (region != null
                        && string.Equals(region.Id, wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        presenter.Enter(region);
                        return;
                    }
                }

                break;
            }

            Debug.LogWarning($"[Screenshot] no region called '{wanted}' on the map.");
        }

        private static Camera? FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera found in root.GetComponentsInChildren<Camera>(includeInactive: false))
                {
                    // Not a camera that is already drawing somewhere else. Since the minimap
                    // there is one of those in every zone, and it happens to come first in some
                    // scenes — a screenshot taken through it is a picture of the minimap.
                    if (found.targetTexture == null)
                    {
                        return found;
                    }
                }
            }

            return Camera.main;
        }

        /// <summary>
        /// Reads one argument, joining the words that follow it back together.
        /// </summary>
        /// <remarks>
        /// Everything up to the next flag, not just the next word. A scene object called
        /// "Night HUD" reaches this as two arguments however carefully it was quoted on the way
        /// in, and taking only the first of them looked for an object called "Night" and
        /// photographed the wrong screen without failing.
        /// </remarks>
        private static string ArgumentOr(string name, string fallback)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (!string.Equals(arguments[i], name, StringComparison.Ordinal))
                {
                    continue;
                }

                var joined = new StringBuilder(arguments[i + 1]);
                for (int next = i + 2;
                     next < arguments.Length && !arguments[next].StartsWith("-", StringComparison.Ordinal);
                     next++)
                {
                    joined.Append(' ').Append(arguments[next]);
                }

                return joined.ToString();
            }

            return fallback;
        }
    }
}
