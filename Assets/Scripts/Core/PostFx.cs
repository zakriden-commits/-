using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Пост-обработка в стиле современных игр: bloom, цветокоррекция, виньетка,
    /// лёгкая хроматическая аберрация. Всё на своём шейдере, без доп. пакетов.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        public float Threshold = 0.72f;
        public float BloomStrength = 0.55f;
        public float Saturation = 1.12f;
        public float Contrast = 1.08f;
        public float Vignette = 0.34f;
        public float Aberration = 0.006f;
        public Color GradeTint = new Color(1.02f, 0.99f, 0.96f);

        Material mat;

        void OnEnable()
        {
            var sh = Shader.Find("Ataginsk/PostFX");
            if (sh != null && sh.isSupported)
            {
                mat = new Material(sh);
                mat.hideFlags = HideFlags.HideAndDontSave;
                mat.SetFloat("_Threshold", Threshold);
                mat.SetFloat("_BloomStrength", BloomStrength);
                mat.SetFloat("_Saturation", Saturation);
                mat.SetFloat("_Contrast", Contrast);
                mat.SetFloat("_Vignette", Vignette);
                mat.SetFloat("_Aberration", Aberration);
                mat.SetVector("_GradeTint", new Vector4(GradeTint.r, GradeTint.g, GradeTint.b, 1f));
            }
        }

        void OnDisable()
        {
            if (mat != null) DestroyImmediate(mat);
            mat = null;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null)
            {
                Graphics.Blit(src, dst);
                return;
            }

            int w = Mathf.Max(2, src.width / 2);
            int h = Mathf.Max(2, src.height / 2);
            var format = RenderTextureFormat.Default;

            var bright = RenderTexture.GetTemporary(w, h, 0, format);
            Graphics.Blit(src, bright, mat, 0);

            var tmp = RenderTexture.GetTemporary(w, h, 0, format);
            for (int i = 0; i < 2; i++)
            {
                mat.SetVector("_Dir", new Vector4(1.4f / w, 0f, 0f, 0f));
                Graphics.Blit(bright, tmp, mat, 1);

                mat.SetVector("_Dir", new Vector4(0f, 1.4f / h, 0f, 0f));
                Graphics.Blit(tmp, bright, mat, 1);
            }

            mat.SetTexture("_BloomTex", bright);
            Graphics.Blit(src, dst, mat, 2);

            RenderTexture.ReleaseTemporary(tmp);
            RenderTexture.ReleaseTemporary(bright);
        }
    }
}
