using UnityEngine.Rendering.Universal;

namespace MedievalVR.Combat
{
    public sealed class DamageOverlayRendererFeature : FullScreenPassRendererFeature
    {
        public override void Create()
        {
            fetchColorBuffer = false;
            requirements = ScriptableRenderPassInput.None;
            base.Create();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (!camera.TryGetComponent(out PlayerDamageOverlay overlay)) return;

            var material = overlay.RenderMaterial;
            if (material == null) return;

            passMaterial = material;
            base.AddRenderPasses(renderer, ref renderingData);
            passMaterial = null;
        }
    }
}
