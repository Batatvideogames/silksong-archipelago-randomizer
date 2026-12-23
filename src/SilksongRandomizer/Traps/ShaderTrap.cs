using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class ShaderTrap
    {
        internal const float ShaderTrapDurationSeconds = 120f;

        private static bool shaderTrapActive;

        private static float shaderTrapDeadline;

        private static Camera shaderTrapCamera;

        private static ShaderTrapEffect shaderTrapEffect;

        private static Material shaderTrapMaterial;

        private static Shader[] shaderTrapShaders;

        private const string ShaderTrapBundleResourceWindows = "SilksongRandomizer.ShaderTrapShaders.Windows";

        private const string ShaderTrapBundleResourceLinux = "SilksongRandomizer.ShaderTrapShaders.Linux";

        private const string ShaderTrapBundleResourceMac = "SilksongRandomizer.ShaderTrapShaders.Mac";

        private static string ShaderTrapBundleResourceName =>
            Application.platform == RuntimePlatform.WindowsPlayer ? ShaderTrapBundleResourceWindows
            : Application.platform == RuntimePlatform.LinuxPlayer ? ShaderTrapBundleResourceLinux
            : Application.platform == RuntimePlatform.OSXPlayer ? ShaderTrapBundleResourceMac : null;

        internal static void TriggerShaderTrap()
        {
            try
            {
                if (shaderTrapShaders == null)
                {
                    shaderTrapShaders = LoadTrapShaders();
                }

                if (shaderTrapShaders.Length == 0)
                {
                    TrapManager.Warn("Shader Trap has no shaders available.");
                    return;
                }

                float proposedDeadline =
                    Time.unscaledTime + ShaderTrapDurationSeconds;
                shaderTrapDeadline = Math.Max(shaderTrapDeadline, proposedDeadline);
                shaderTrapActive = true;
                Shader shader = shaderTrapShaders[
                    UnityEngine.Random.Range(0, shaderTrapShaders.Length)
                ];
                if (shaderTrapMaterial == null)
                {
                    shaderTrapMaterial = new Material(shader);
                }
                else
                {
                    shaderTrapMaterial.shader = shader;
                }
                ApplyShaderTrapEffect();
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Shader Trap is waiting for the camera to become ready", ex);
            }
        }

        private static void ApplyShaderTrapEffect()
        {
            try
            {
                Camera mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return;
                }

                if (shaderTrapEffect == null || shaderTrapCamera != mainCamera)
                {
                    RemoveShaderTrapEffect();
                    shaderTrapCamera = mainCamera;
                    shaderTrapEffect = mainCamera.gameObject.AddComponent<ShaderTrapEffect>();
                }
                
                shaderTrapEffect.SetMaterial(shaderTrapMaterial);
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Shader Trap could not attach to the camera", ex);
            }
        }

        internal static void RestoreShaderTrap()
        {
            try
            {
                RemoveShaderTrapEffect();
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Shader Trap could not attach to the camera", ex);
            }
            finally
            {
                shaderTrapActive = false;
                shaderTrapDeadline = 0f;
                if (shaderTrapMaterial != null)
                    UnityEngine.Object.Destroy(shaderTrapMaterial);
                shaderTrapMaterial = null;
            }
        }

        private static void RemoveShaderTrapEffect()
        {
            if (shaderTrapEffect != null)
            {
                shaderTrapEffect.SetMaterial(null);
                shaderTrapEffect.enabled = false;
                UnityEngine.Object.Destroy(shaderTrapEffect);
                shaderTrapEffect = null;
            }
            shaderTrapCamera = null;
        }

        private static Shader[] LoadTrapShaders()
        {
            string resourceName = ShaderTrapBundleResourceName;
            if (resourceName == null) return Array.Empty<Shader>();
            using (Stream stream = typeof(ShaderTrap).Assembly.GetManifestResourceStream(resourceName))
            using (MemoryStream buffer = new MemoryStream())
            {
                if (stream == null)
                {
                    return new Shader[0];
                }
                stream.CopyTo(buffer);
                AssetBundle bundle = AssetBundle.LoadFromMemory(buffer.ToArray());
                if (bundle == null)
                {
                    return new Shader[0];
                }
                try
                {
                    return bundle.LoadAllAssets<Shader>()
                        .Where(shader => shader != null && shader.isSupported).ToArray();
                }
                finally
                {
                    bundle.Unload(false);
                }
            }
        }

        private sealed class ShaderTrapEffect : MonoBehaviour
        {
            private Material effectMaterial;

            internal void SetMaterial(Material material)
            {
                effectMaterial = material;
            }

            private void OnRenderImage(
                RenderTexture source,
                RenderTexture destination
            )
            {
                if (effectMaterial == null)
                {
                    Graphics.Blit(source, destination);
                    return;
                }

                Graphics.Blit(source, destination, effectMaterial);
            }
        }

        internal static void Update()
        {
            if (shaderTrapActive)
            {
                if(Time.unscaledTime >= shaderTrapDeadline)
                {
                    RestoreShaderTrap();
                }
                else
                {
                    ApplyShaderTrapEffect();
                }
            }
        }
    }
}
