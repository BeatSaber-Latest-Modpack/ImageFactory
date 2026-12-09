using IPA.Loader;
using SiraUtil.Logging;
using SiraUtil.Zenject;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImageFactory.Managers
{
    internal class ResourceLoader : IDisposable
    {
        private Material? _cachedMaterial;
        private readonly SiraLog _siraLog;
        private readonly Assembly _pluginAssembly;
        private const string RESOURCE_PATH = "ImageFactory.Resources.imagefactory-shaders.bundle";
        private const string SHADER_ASSET = "assets/shaders/ifsprite.shader";
        private bool _isProcessing = false;

        public ResourceLoader(SiraLog siraLog, UBinder<Plugin, PluginMetadata> metadataBinder)
        {
            _siraLog = siraLog;
            _pluginAssembly = metadataBinder.Value.Assembly;
        }

        public async Task<Material> LoadSpriteMaterial()
        {
            while (_isProcessing)
                await Task.Yield();

            if (_cachedMaterial != null)
                return _cachedMaterial;

            _isProcessing = true;
            try
            {
                // The original shader was built for the old built-in pipeline (Unity 2019) and draws nothing under URP (1.47+).
                // ImageFactory/Sprite (ShaderProject/) is its URP replacement: blend from the image settings, depth write, no alpha write.
                var shader = await LoadShader();
                if (shader != null)
                {
                    _cachedMaterial = new Material(shader);
                    return _cachedMaterial;
                }

                // Fallback: UI/Default draws on a SpriteRenderer (the game's Custom/CustomUI doesn't), but it has no blend settings
                // or depth write. Beat Saber turns framebuffer alpha into bloom, so write RGB only: alpha blows the image out to white.
                _siraLog.Warn("Falling back to UI/Default for image sprites");
                _cachedMaterial = new Material(Shader.Find("UI/Default"));
                _cachedMaterial.SetFloat("_ColorMask", (float)(ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue));
                return _cachedMaterial;
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private async Task<Shader?> LoadShader()
        {
            try
            {
                using Stream stream = _pluginAssembly.GetManifestResourceStream(RESOURCE_PATH);
                using MemoryStream ms = new MemoryStream();
                await stream.CopyToAsync(ms);

                var bundleReq = AssetBundle.LoadFromMemoryAsync(ms.ToArray());
                while (!bundleReq.isDone)
                    await Task.Yield();

                var bundle = bundleReq.assetBundle;
                var shaderReq = bundle.LoadAssetAsync<Shader>(SHADER_ASSET);
                while (!shaderReq.isDone)
                    await Task.Yield();

                var shader = shaderReq.asset as Shader;
                // Keep the loaded shader, drop the bundle
                bundle.Unload(false);
                if (shader == null || !shader.isSupported)
                {
                    _siraLog.Error($"Shader {SHADER_ASSET} missing or unsupported in {RESOURCE_PATH}");
                    return null;
                }
                return shader;
            }
            catch (Exception e)
            {
                _siraLog.Error($"Failed to load {RESOURCE_PATH}: {e}");
                return null;
            }
        }

        public void Dispose()
        {
            if (_cachedMaterial != null)
                UnityEngine.Object.Destroy(_cachedMaterial);
        }
    }
}
