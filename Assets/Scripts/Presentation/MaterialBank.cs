using System.Collections.Generic;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Runtime materyal bankası: Resources/RealmBreaker altındaki asset'leri yükler,
    /// yoksa prosedürel olarak üretir. Tüm görseller bunu kullanır.
    /// </summary>
    public sealed class MaterialBank
    {
        static MaterialBank _shared;
        public static MaterialBank Shared => _shared ?? (_shared = new MaterialBank());

        readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        public Material Purple => Get("M_PurpleEnergy", Palette.Purple, transparent: true, particles: true);
        public Material Magenta => Get("M_MagentaGlow", Palette.Magenta, transparent: true, particles: true);
        public Material Cyan => Get("M_CyanEnergy", Palette.Cyan, transparent: true, particles: true);
        public Material Red => Get("M_RedEnergy", Palette.Red, transparent: true, particles: true);
        public Material Portal => Get("M_PortalViolet", Palette.Violet, transparent: true);
        public Material PortalCore => Get("M_MagentaGlow", Palette.Magenta, transparent: true);
        public Material MonsterBody => Get("M_MonsterBody", Palette.MonsterBody);
        public Material MonsterBelly => Get("M_MonsterBelly", Palette.MonsterBelly);
        public Material MonsterSpike => Get("M_MonsterSpike", Palette.MonsterSpike);
        public Material Eye => Get("M_EyeGlow", Palette.Eye, transparent: true);
        public Material Crystal => Get("M_Crystal", Palette.Crystal);
        public Material Ice => Get("M_Ice", new Color(0.55f, 0.85f, 1f, 0.75f), transparent: true);
        public Material Dark => Get("M_Dark", new Color(0.06f, 0.04f, 0.10f, 1f));

        public Material Get(string name, Color color, bool transparent = false, bool particles = false)
        {
            if (_cache.TryGetValue(name, out var m) && m != null) return m;
            var loaded = Resources.Load<Material>("RealmBreaker/" + name);
            if (loaded != null)
            {
                // Asset varsa rengi yine de tanımlanan renkle eşitle (şablonla uyum)
                Apply(loaded, color, transparent);
                _cache[name] = loaded;
                return loaded;
            }
            var shaderName = particles ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit";
            var sh = Shader.Find(shaderName);
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh) { name = name };
            Apply(m, color, transparent);
            _cache[name] = m;
            return m;
        }

        static void Apply(Material mat, Color color, bool transparent)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", transparent ? 1f : 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : (float)UnityEngine.Rendering.BlendMode.Zero);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", 1f);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", transparent ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (transparent)
            {
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.renderQueue = 2000;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
        }
    }
}
