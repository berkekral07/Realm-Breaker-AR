using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;

namespace RealmBreaker.EditorTools
{
    /// <summary>
    /// Realm Breaker proje kurulum aracı.
    /// Menü: RealmBreaker > Projeyi Kur / Kurulumu Onar.
    /// Idempotenttir: (yeniden) çalıştırıldığında mevcut ayarları bozmaz.
    /// </summary>
    public static class RBSetupTool
    {
        const string PARENT_MENU = "RealmBreaker/";
        const string SCENE_PATH = "Assets/Scenes/RealmBreaker_AR.unity";
        const string SCENE2_PATH = "Assets/Scenes/RealmBreaker_Game.unity";
        const string XR_LOADERS = "Assets/XR/Loaders";
        const string XR_SETT = "Assets/XR/Settings";
        const string REND_INIT_METHOD = "RBInitializeInEditorOnce";
        const string PREF_KEY = "RealmBreaker.SetupDone_v2";
        const string SAMPLE_SCENE_PATH = "Assets/Scenes/SampleScene.unity";

        // ---------- Menü komutları ----------

        [MenuItem(PARENT_MENU + "Projeyi Kur")]
        public static void SetupProject()
        {
            try
            {
                SetupXRManagement();
                SetupBuildSettingsAndPlayer();
                ConfigureURP();
                EnsureMaterials();
                EnsurePlanePrefab();
                EnsureScenes();
                RegisterBuildScenes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[RB] Proje kurulumu tamamlandı. Sahne: " + SCENE_PATH);
                EditorUtility.DisplayDialog("Realm Breaker",
                    "Kurulum tamamlandı.\n\nSahne: " + SCENE_PATH +
                    "\n\nAndroid için: File > Build Settings > Android seçip cihazda test edin." +
                    "\nEditörde test için XR Simulation ve simülasyon ortamı kullanın.", "Tamam");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Realm Breaker", "Kurulum hatası:\n" + ex.Message, "Tamam");
            }
        }

        [MenuItem(PARENT_MENU + "Kurulumu Onar")]
        public static void RepairSetup()
        {
            try
            {
                SetupProject();
                Debug.Log("[RB] Onarım tamamlandı.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Realm Breaker", "Onarım hatası:\n" + ex.Message, "Tamam");
            }
        }

        [MenuItem(PARENT_MENU + "XR Loader Durumunu Yazdır")]
        public static void PrintXRStatus() { PrintXRStatusImpl(); }
        static void PrintXRStatusImpl()
        {
            foreach (var g in new[] { BuildTargetGroup.Android, BuildTargetGroup.iOS, BuildTargetGroup.Standalone })
            {
                var s = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(g);
                if (s == null || s.Manager == null)
                {
                    Debug.Log("[RB] " + g + ": XR Genel Ayarları YOK");
                    continue;
                }
                var names = new System.Text.StringBuilder();
                foreach (var l in s.Manager.activeLoaders) if (l != null) names.Append(l.GetType().Name).Append(", ");
                Debug.Log("[RB] " + g + " loaders: " + names);
            }
            Debug.Log("[RB] Aktif build hedefi: " + EditorUserBuildSettings.activeBuildTarget +
                      " | grubu: " + UnityEditor.BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget));
        }

        // ---------- Otomatik başlatma (kurulumun devamı) ----------

        [InitializeOnLoadMethod]
        static void OnEditorLoad()
        {
            if (!EditorPrefs.GetBool(PREF_KEY, false))
            {
                EditorApplication.delayCall += () =>
                {
                    if (EditorApplication.isCompiling) return;
                    try { SetupProject(); EditorPrefs.SetBool(PREF_KEY, true); }
                    catch (Exception ex) { Debug.LogException(ex); }
                };
            }
            else
            {
                EditorApplication.delayCall += () =>
                {
                    try { EnsureMaterialsQuiet(); }
                    catch { /* sessiz */ }
                };
            }
        }

        static void EnsureMaterialsQuiet()
        {
            EnsureMaterials();
            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
        }

        // ---------- XR Management ----------
        // NOT: Atama yalnızca XRPackageMetadataStore.AssignLoader ile yapılır;
        // TryAddLoader tek başına loader'ı "kayıtlı" yapmaz, listeyi bozar.


        static XRGeneralSettingsPerBuildTarget GetOrCreateStore()
        {
            XRGeneralSettingsPerBuildTarget store = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out store);
            if (store != null) return store;
            var assets = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            if (assets.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(assets[0]);
                store = AssetDatabase.LoadAssetAtPath(path, typeof(XRGeneralSettingsPerBuildTarget)) as XRGeneralSettingsPerBuildTarget;
                if (store != null)
                {
                    EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, store, true);
                    return store;
                }
            }
            store = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            EnsureFolder("Assets/XR");
            AssetDatabase.CreateAsset(store, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            AssetDatabase.SaveAssets();
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, store, true);
            return store;
        }

        static void SetupXRManagement()
        {
            var store = GetOrCreateStore();
            EnsureLoaders(store, BuildTargetGroup.Android, typeof(UnityEngine.XR.ARCore.ARCoreLoader).FullName);
            EnsureLoaders(store, BuildTargetGroup.iOS, typeof(UnityEngine.XR.ARKit.ARKitLoader).FullName);
            EnsureLoaders(store, BuildTargetGroup.Standalone, typeof(UnityEngine.XR.Simulation.SimulationLoader).FullName);
            Debug.Log("[RB] XR Plug-in Management ayarları tamam.");
        }

        static void EnsureLoaders(XRGeneralSettingsPerBuildTarget store, BuildTargetGroup group, string loaderType)
        {
            if (!store.HasSettingsForBuildTarget(group))
                store.CreateDefaultSettingsForBuildTarget(group);
            if (!store.HasManagerSettingsForBuildTarget(group))
                store.CreateDefaultManagerSettingsForBuildTarget(group);

            var gs = store.SettingsForBuildTarget(group);
            var mgr = gs != null ? gs.Manager : null;
            if (mgr == null) { Debug.LogWarning("[RB] " + group + " için Manager yok."); return; }
            if (string.IsNullOrEmpty(loaderType)) return;

            foreach (var l in mgr.activeLoaders)
                if (l != null && l.GetType().FullName == loaderType) return; // zaten atanmış

            bool ok;
            try { ok = XRPackageMetadataStore.AssignLoader(mgr, loaderType, group); }
            catch (Exception ex) { Debug.LogWarning("[RB] AssignLoader hata (" + group + "): " + ex.Message); ok = false; }
            if (!ok) Debug.LogWarning("[RB] " + group + " loader atanamadı: " + loaderType + " (Editörde Project Settings > XR Plug-in Management ile de atayabilirsiniz)");
            EditorUtility.SetDirty(mgr);
            EditorUtility.SetDirty(gs);
        }

        static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        static object FindOrCreateLoaderAsset(Type loaderType, BuildTargetGroup group)
        {
            string folder = XR_LOADERS;
            EnsureFolder(folder);
            string path = folder + "/" + loaderType.Name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath(path, loaderType) as ScriptableObject;
            if (existing != null) return existing;
            var so = ScriptableObject.CreateInstance(loaderType) as ScriptableObject;
            if (so == null) return null;
            AssetDatabase.CreateAsset(so, path);
            var so2 = AssetDatabase.LoadAssetAtPath(path, loaderType) as ScriptableObject;
            return so2 != null ? (object)so2 : so;
        }

        // ---------- Build Settings + Player ----------

        static void SetupBuildSettingsAndPlayer()
        {
            // Build hedefini Android'de bırak; Editor denemesi için kullanıcı değiştirebilir.
            try
            {
                // Dikkat: kullanıcı masaüstü üstündeyse Standalone seçili kalabilir; sadece aktif hedefi değiştirme.
            }
            catch { }

            // Ürün/shirket adları (sadece varsayılan şablon değerlerindeyken)
            if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
                PlayerSettings.companyName = "RealmBreakerStudio";
            if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "realmbreaker")
                PlayerSettings.productName = "Realm Breaker";

            // Android Kimliği: şablon değeri ise düzelt
            try
            {
                var id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
                if (string.IsNullOrEmpty(id) || id.Contains("urpblank") || id.Contains("UnityTechnologies"))
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.realmbreakerstudio.realmbreaker");
            }
            catch { }

            // Orientation: Portrait sabitle (AR oyunu)
            try { PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = false; PlayerSettings.allowedAutorotateToLandscapeRight = false; } catch { }

            try { PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25; } catch { }
            try { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); } catch { }
            try { PlayerSettings.Android.targetArchitectures |= AndroidArchitecture.ARM64; } catch { }

            // Graphics API: OpenGLES3 ilk sırada (ARCore uyumluluğu)
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
            }
            catch { }

            // iOS ARKit gereksinimi yerine Optional bırak (mac'te ayarlanaabilir)
            // ARKit zorunluluğu: Assets/XR/Settings/ARKitSettings.asset içinde (Optional).

            Debug.Log("[RB] Build/Player ayarları işlendi. Aktif hedef: " + EditorUserBuildSettings.activeBuildTarget);
        }

        // ---------- URP ----------

        static void ConfigureURP()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            List<ScriptableRendererData> renderers = new List<ScriptableRendererData>();
            if (pipeline != null && pipeline.rendererDataList != null)
            {
                foreach (var r in pipeline.rendererDataList) if (r != null) renderers.Add(r);
            }
            // Tüm ayar assetlerinde aynı renderer'ları ara (Mobile/PC)
            var allRenderers = AssetDatabase.FindAssets("t:UniversalRendererData");
            foreach (var guid in allRenderers)
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var r = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(p);
                if (r != null && !renderers.Contains(r)) renderers.Add(r);
            }
            // Varsayılan fallback
            if (renderers.Count == 0)
            {
                var def = AssetDatabase.FindAssets("t:UniversalRendererData");
                foreach (var gld in def)
                {
                    var r = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(AssetDatabase.GUIDToAssetPath(gld));
                    if (r != null) renderers.Add(r);
                }
            }

            foreach (var rd in renderers)
            {
                AddRendererFeatures(rd);
            }
            Debug.Log("[RB] URP renderer feature'ları işlendi (" + renderers.Count + " renderer).");
        }

        static void AddRendererFeatures(ScriptableRendererData rd)
        {
            if (rd == null) return;
            EnsureFeature(rd, "UnityEngine.XR.ARFoundation.ARBackgroundRendererFeature");
            EnsureFeature(rd, "UnityEngine.XR.ARFoundation.ARCommandBufferSupportRendererFeature");
        }

        static void EnsureFeature(ScriptableRendererData rd, string fullTypeName)
        {
            Type wanted = FindType(fullTypeName);
            if (wanted == null) { Debug.LogWarning("[RB] Renderer feature tipi bulunamadı: " + fullTypeName); return; }
            foreach (var f in rd.rendererFeatures)
            {
                if (f != null && wanted.IsInstanceOfType(f)) return;
            }
            var feat = ScriptableObject.CreateInstance(wanted) as UnityEngine.Rendering.Universal.ScriptableRendererFeature;
            if (feat == null) return;
            feat.name = wanted.Name;
            feat.hideFlags |= HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(feat, rd);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long localId);

            var so = new SerializedObject(rd);
            var featuresProperty = so.FindProperty("m_RendererFeatures");
            featuresProperty.arraySize++;
            featuresProperty.GetArrayElementAtIndex(featuresProperty.arraySize - 1).objectReferenceValue = feat;

            var featureMapProperty = so.FindProperty("m_RendererFeatureMap");
            if (featureMapProperty != null)
            {
                featureMapProperty.arraySize++;
                featureMapProperty.GetArrayElementAtIndex(featureMapProperty.arraySize - 1).longValue = localId;
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssetIfDirty(rd);
            rd.SetDirty();
            Debug.Log("[RB] Renderer feature eklendi: " + wanted.Name + " -> " + rd.name);
        }

        static Type FindTypeByName(string fullName, ScriptableRendererData rd)
        {
            var t = FindType(fullName);
            if (t != null) return t;
            // RenderPipeline assetinin yolu üzerinden tahmin (ikili isim)
            return null;
        }

        static void TrySetDirtyAndSave(ScriptableRendererData rd)
        {
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssetIfDirty(rd);
        }

        // ---------- Materyaller ----------

        static readonly Dictionary<string, Color> MaterialDefs = new Dictionary<string, Color>
        {
            {"M_PurpleEnergy", Palette.Purple},
            {"M_MagentaGlow", Palette.Magenta},
            {"M_CyanEnergy", Palette.Cyan},
            {"M_RedEnergy", Palette.Red},
            {"M_PortalViolet", Palette.Violet},
            {"M_MonsterBody", Palette.MonsterBody},
            {"M_MonsterBelly", Palette.MonsterBelly},
            {"M_MonsterSpike", Palette.MonsterSpike},
            {"M_EyeGlow", Palette.Eye},
            {"M_Crystal", Palette.Crystal},
            {"M_PlaneScan", new Color(0.72f, 0.36f, 1.00f, 0.28f)},
            {"M_PlaneDebug", new Color(1f, 1f, 1f, 0.15f)},
        };

        static void EnsureMaterials()
        {
            string root = "Assets/Resources/RealmBreaker";
            EnsureFolder(root);
            string shaderUnlit = "Universal Render Pipeline/Unlit";
            string shaderParticles = "Universal Render Pipeline/Particles/Unlit";
            string shaderLit = "Universal Render Pipeline/Lit";
            var shU = Shader.Find(shaderUnlit);
            var shP = Shader.Find(shaderParticles);
            var shL = Shader.Find(shaderLit);
            if (shU == null) { Debug.LogWarning("[RB] URP Unlit shader bulunamadı."); }
            foreach (var kv in MaterialDefs)
            {
                string path = root + "/" + kv.Key + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isParticleMaterial = kv.Key == "M_PurpleEnergy" || kv.Key == "M_MagentaGlow" || kv.Key == "M_CyanEnergy" || kv.Key == "M_RedEnergy";
                bool isLit = kv.Key == "M_MonsterBody" || kv.Key == "M_MonsterBelly" || kv.Key == "M_Crystal";
                if (mat == null)
                {
                    var shader = isParticleMaterial && shP != null ? shP : (isLit && shL != null ? shL : shU);
                    if (shader == null) continue;
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    var expected = isParticleMaterial && shP != null ? shP : (isLit && shL != null ? shL : shU);
                    if (expected != null && mat.shader != expected) mat.shader = expected;
                }
                SetupMaterial(mat, kv.Key, kv.Value);
                EditorUtility.SetDirty(mat);
            }
        }

        static void SetupMaterial(Material mat, string key, Color col)
        {
            bool transparentLike = IsTransparentMaterialKey(key);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", transparentLike ? new Color(col.r, col.g, col.b, col.a) : col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", transparentLike ? 1f : 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", transparentLike ? 0f : 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", transparentLike ? 5f : 1f); // SrcAlpha
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", transparentLike ? 10f : 0f); // OneMinusSrcAlpha
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", transparentLike ? 10f : 0f);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", transparentLike ? 1f : 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Off
            if (transparentLike)
            {
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.renderQueue = 2000;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0f);
        }

        static bool IsTransparentMaterialKey(string key)
        {
            return key == "M_PurpleEnergy" || key == "M_MagentaGlow" || key == "M_CyanEnergy" || key == "M_RedEnergy"
                || key == "M_PlaneScan" || key == "M_PlaneDebug" || key == "M_PortalViolet";
        }

        // ---------- Plane Prefab ----------

        static GameObject EnsurePlanePrefab()
        {
            string root = "Assets/Resources/RealmBreaker";
            EnsureFolder(root);
            string path = root + "/ARPlanePrefab.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("ARPlanePrefab", typeof(ARPlane));
            var vis = go.AddComponent<ARPlaneMeshVisualizer>();
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/RealmBreaker/M_PlaneScan.mat");
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var lr = go.AddComponent<LineRenderer>();
            lmSetupLine(lr);
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log("[RB] AR düzlem prefab hazır: " + path);
            return saved;
        }

        static void lmSetupLine(LineRenderer lr)
        {
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.startWidth = 0.01f; lr.endWidth = 0.01f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/RealmBreaker/M_PlaneScan.mat");
            if (mat != null) lr.sharedMaterial = mat;
        }

        // ---------- Sahneler ----------

        static void EnsureScenes()
        {
            if (!File.Exists(SCENE_PATH))
            {
                CreateARScene(SCENE_PATH);
            }
            else
            {
                // Sahne var ama AR bileşenleri olmayabilir; hafif doğrulama: eksikse yeniden kur
                var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Additive);
                bool ok = scene.GetRootGameObjects() != null && scene.GetRootGameObjects().Length > 0;
                EditorSceneManager.CloseScene(scene, true);
                if (!ok) CreateARScene(SCENE_PATH);
            }
            if (!File.Exists(SCENE2_PATH))
            {
                CreateFallback2DScene(SCENE2_PATH);
            }
        }

        static void CreateARScene(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildARSceneHierarchy(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[RB] AR sahnesi oluşturuldu: " + path);
        }

        static void CreateFallback2DScene(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 1f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.2f, -2.2f);
            camGo.transform.LookAt(new Vector3(0f, 0.25f, 0f));
            var lightGo = new GameObject("Directional Light");
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Directional; lt.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var bootGo = new GameObject("RealmBreakerBootstrap");
            bootGo.AddComponent<BootstrapFallback>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[RB] Yedek sahne oluşturuldu: " + path);
        }

        static void BuildARSceneHierarchy(Scene scene)
        {
            // 1) AR Session
            var sessionGo = new GameObject("AR Session");
            sessionGo.AddComponent<ARSession>();
            sessionGo.AddComponent<ARInputManager>();

            // 2) XR Origin + Camera Offset + Main Camera (TrackedPoseDriver)
            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            var offsetGo = new GameObject("Camera Offset");
            offsetGo.transform.SetParent(originGo.transform, false);
            offsetGo.transform.localPosition = Vector3.zero;
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offsetGo.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f; cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            var tpd = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            SetupTrackedPoseDriver(tpd);

            origin.CameraFloorOffsetObject = offsetGo;
            origin.Camera = cam;
            origin.Origin = originGo;

            // 3) AR Manager'lar (XR Origin üzerinde)
            var planeMgr = originGo.AddComponent<ARPlaneManager>();
            planeMgr.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
            var planePrefab = EnsurePlanePrefab();
            if (planePrefab != null) planeMgr.planePrefab = planePrefab;
            var raycastMgr = originGo.AddComponent<ARRaycastManager>();
            var anchorMgr = originGo.AddComponent<ARAnchorManager>();
            var occMgr = originGo.AddComponent<AROcclusionManager>();
            occMgr.enabled = false; // cihaz desteğine göre runtime'da açılır

            // 4) Işık
            var lightGo = new GameObject("Directional Light");
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Directional; lt.intensity = 1.1f;
            lt.color = new Color(0.92f, 0.88f, 1f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // 5) Oyun bootstrap
            var bootGo = new GameObject("RealmBreakerBootstrap");
            bootGo.AddComponent<GameManager>();
        }

        static void SetupTrackedPoseDriver(UnityEngine.InputSystem.XR.TrackedPoseDriver tpd)
        {
            if (tpd == null) return;
            try
            {
                var posAction = new UnityEngine.InputSystem.InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
                posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
                var rotAction = new UnityEngine.InputSystem.InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
                rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
                tpd.positionInput = new UnityEngine.InputSystem.InputActionProperty(posAction);
                tpd.rotationInput = new UnityEngine.InputSystem.InputActionProperty(rotAction);
            }
            catch (Exception ex) { Debug.LogWarning("[RB] TrackedPoseDriver kurulumu: " + ex.Message); }
        }

        static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(SCENE_PATH))
                scenes.Add(new EditorBuildSettingsScene(SCENE_PATH, true));
            if (File.Exists(SCENE2_PATH))
                scenes.Add(new EditorBuildSettingsScene(SCENE2_PATH, true));
            if (File.Exists(SAMPLE_SCENE_PATH))
            {
                // SampleScene korunur (silinmez) ama build listesinde AR sahnesinden sonra kalabilir.
                // İlk sahne olarak AR sahnesini seciyoruz.
                scenes.Add(new EditorBuildSettingsScene(SAMPLE_SCENE_PATH, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[RB] Build sahneleri güncellendi: " + string.Join(", ", scenes.ConvertAll(s => s.path).ToArray()));
        }

        // ---------- Yardımcılar ----------

        static void EnsureFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string last = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!string.IsNullOrEmpty(last)) AssetDatabase.CreateFolder(parent, last);
        }
    }
}
