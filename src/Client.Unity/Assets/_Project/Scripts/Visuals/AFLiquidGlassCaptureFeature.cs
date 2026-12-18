using AF.Client.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace AF.Client.Visuals
{
    /// <summary>
    /// Tracks whether at least one backdrop-blurred Liquid Glass UI window is currently active.
    /// When ActiveBackdropCount is zero, the URP blur pass performs zero work during gameplay.
    /// </summary>
    public class AFLiquidGlassSurface : MonoBehaviour
    {
        private static int _activeCount;
        private bool _registered;

        public static int ActiveBackdropCount => _activeCount;

        private void OnEnable()
        {
            if (!_registered)
            {
                _registered = true;
                _activeCount++;
            }
        }

        private void OnDisable()
        {
            if (_registered)
            {
                _registered = false;
                _activeCount = Mathf.Max(0, _activeCount - 1);
            }
        }

        private void OnDestroy()
        {
            if (_registered)
            {
                _registered = false;
                _activeCount = Mathf.Max(0, _activeCount - 1);
            }
        }
    }

    public class AFLiquidGlassCaptureFeature : ScriptableRendererFeature
    {
        private static readonly int LiquidGlassTexId = Shader.PropertyToID("_AFLiquidGlassTex");
        private static readonly int LiquidGlassEnabledId = Shader.PropertyToID("_AFLiquidGlassEnabled");

        private sealed class LiquidGlassBlurPass : ScriptableRenderPass
        {
            private Material _blurMaterial;
            private bool _ownsMaterial;
            private RTHandle _rtA;
            private RTHandle _rtB;

            public LiquidGlassBlurPass()
            {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            }

            public bool EnsureMaterial()
            {
                if (_blurMaterial != null) return true;

                _blurMaterial = Resources.Load<Material>("AFUI/Mat_LiquidGlassBlur");
                if (_blurMaterial != null)
                {
                    _ownsMaterial = false;
                    return true;
                }

                var shader = Shader.Find("AF/LiquidGlassBlur");
                if (shader != null)
                {
                    _blurMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    _ownsMaterial = true;
                    return true;
                }

                return false;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (!EnsureMaterial())
                {
                    Shader.SetGlobalFloat(LiquidGlassEnabledId, 0f);
                    return;
                }

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                if (!resourceData.activeColorTexture.IsValid() || resourceData.isActiveTargetBackBuffer)
                {
                    return;
                }

                var desc = cameraData.cameraTargetDescriptor;
                desc.width = Mathf.Max(64, desc.width / 4);
                desc.height = Mathf.Max(64, desc.height / 4);
                desc.depthBufferBits = (int)DepthBits.None;
                desc.msaaSamples = 1;
                desc.useMipMap = false;
                desc.autoGenerateMips = false;
                desc.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;

                RenderingUtils.ReAllocateHandleIfNeeded(ref _rtA, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_AFLiquidGlassA");
                RenderingUtils.ReAllocateHandleIfNeeded(ref _rtB, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_AFLiquidGlassB");

                TextureHandle dstA = renderGraph.ImportTexture(_rtA);
                TextureHandle dstB = renderGraph.ImportTexture(_rtB);

                renderGraph.AddBlitPass(
                    new RenderGraphUtils.BlitMaterialParameters(resourceData.activeColorTexture, dstA, _blurMaterial, 0),
                    "AF_LiquidGlass_Down");
                renderGraph.AddBlitPass(
                    new RenderGraphUtils.BlitMaterialParameters(dstA, dstB, _blurMaterial, 1),
                    "AF_LiquidGlass_Up");

                if (_rtB != null && _rtB.rt != null)
                {
                    Shader.SetGlobalTexture(LiquidGlassTexId, _rtB.rt);
                    Shader.SetGlobalFloat(LiquidGlassEnabledId, 1f);
                }
            }

            public void Dispose()
            {
                _rtA?.Release();
                _rtA = null;
                _rtB?.Release();
                _rtB = null;
                if (_ownsMaterial && _blurMaterial != null)
                {
                    CoreUtils.Destroy(_blurMaterial);
                    _blurMaterial = null;
                    _ownsMaterial = false;
                }
            }
        }

        private LiquidGlassBlurPass _pass;

        public override void Create()
        {
            _pass?.Dispose();
            _pass = new LiquidGlassBlurPass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_pass == null) return;

            if (AFLiquidGlassSurface.ActiveBackdropCount <= 0
                || !ClientRuntimeConfig.LoadLiquidGlassBlur()
                || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null
                || renderingData.cameraData.cameraType != CameraType.Game
                || !_pass.EnsureMaterial())
            {
                Shader.SetGlobalFloat(LiquidGlassEnabledId, 0f);
                return;
            }

            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            _pass?.Dispose();
            _pass = null;
            Shader.SetGlobalFloat(LiquidGlassEnabledId, 0f);
            base.Dispose(disposing);
        }
    }
}
