using UnityEngine;

namespace Olam.Nature
{
    /// <summary>
    /// Мини-голограмма вида рядом с карточкой визора (клон мешей, cyan Unlit, лёгкое вращение).
    /// </summary>
    public class HologramPreview : MonoBehaviour
    {
        [SerializeField] float spinDegPerSec = 28f;
        [SerializeField] float fitSize = 0.38f;
        [SerializeField] Color holoColor = new(0.35f, 0.95f, 1f, 0.72f);

        Transform modelRoot;
        Material holoMat;

        public void ShowFrom(ScannableOrganism organism)
        {
            Clear();
            if (organism == null) return;

            EnsureMaterial();
            modelRoot = new GameObject("HoloModel").transform;
            modelRoot.SetParent(transform, false);

            var sourceRenderers = organism.GetComponentsInChildren<Renderer>(true);
            if (sourceRenderers == null || sourceRenderers.Length == 0) return;

            var srcRoot = organism.transform;
            foreach (var src in sourceRenderers)
            {
                if (src == null || !src.enabled) continue;
                if (src is ParticleSystemRenderer) continue;
                var n = src.gameObject.name;
                if (n.Contains("Beacon") || n.Contains("Reticle")) continue;

                var mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                var go = new GameObject(src.gameObject.name + "_holo");
                go.transform.SetParent(modelRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = holoMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                // локаль относительно корня организма → сохраняем пропорции сборки
                go.transform.localPosition = srcRoot.InverseTransformPoint(src.transform.position);
                go.transform.localRotation = Quaternion.Inverse(srcRoot.rotation) * src.transform.rotation;
                var ls = src.transform.lossyScale;
                var rs = srcRoot.lossyScale;
                go.transform.localScale = new Vector3(
                    SafeDiv(ls.x, rs.x), SafeDiv(ls.y, rs.y), SafeDiv(ls.z, rs.z));
            }

            FitToSize();
        }

        public void Clear()
        {
            if (modelRoot != null)
            {
                Destroy(modelRoot.gameObject);
                modelRoot = null;
            }
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        void Update()
        {
            if (modelRoot != null)
                modelRoot.Rotate(0f, spinDegPerSec * Time.unscaledDeltaTime, 0f, Space.Self);
        }

        void OnDestroy()
        {
            if (holoMat != null) Destroy(holoMat);
        }

        void FitToSize()
        {
            if (modelRoot == null) return;
            var rends = modelRoot.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;

            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float maxAxis = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (maxAxis < 1e-4f) return;

            float scale = fitSize / maxAxis;
            modelRoot.localScale = Vector3.one * scale;
            // после scale центр снова в ноль
            b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            var localCenter = transform.InverseTransformPoint(b.center);
            modelRoot.localPosition -= localCenter;
        }

        void EnsureMaterial()
        {
            if (holoMat != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Unlit/Color")
                     ?? Shader.Find("Sprites/Default");
            holoMat = new Material(sh);
            if (holoMat.HasProperty("_BaseColor"))
                holoMat.SetColor("_BaseColor", holoColor);
            else if (holoMat.HasProperty("_Color"))
                holoMat.SetColor("_Color", holoColor);
            holoMat.renderQueue = 3000;
        }

        static float SafeDiv(float a, float b) => Mathf.Abs(b) < 1e-5f ? a : a / b;
    }
}
