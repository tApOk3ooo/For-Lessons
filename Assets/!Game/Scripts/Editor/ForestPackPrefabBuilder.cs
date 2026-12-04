using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Builds Unity prefabs with configured LODGroup components from the Forest Pack FBX models.
    /// </summary>
    public class ForestPackPrefabBuilder : EditorWindow
    {
        private const string DefaultSourceFolder = "Assets/!Game/Art/Models/Forest Pack/Trees";
        private const string DefaultOutputFolder = "Assets/!Game/Prefab/Forest Pack";

        private static readonly Regex LodSuffixRegex = new Regex(@"_LOD(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private string _sourceFolder = DefaultSourceFolder;
        private string _outputFolder = DefaultOutputFolder;

        private float _lod0ScreenHeight = 0.50f;
        private float _lod1ScreenHeight = 0.25f;
        private float _lod2ScreenHeight = 0.12f;
        private float _lod3ScreenHeight = 0.02f;

        private LODFadeMode _fadeMode = LODFadeMode.CrossFade;
        private bool _animateCrossFading = true;

        private bool _addTrunkCollider = true;
        private float _trunkColliderRadius = 0.35f;

        private bool _overwriteExisting = true;
        private bool _normalizeFolderNames = true;

        [MenuItem("Tools/Forest Pack/Prefab Builder Window")]
        public static void ShowWindow()
        {
            var window = GetWindow<ForestPackPrefabBuilder>("Forest Pack Prefab Builder");
            window.minSize = new Vector2(440f, 380f);
        }

        [MenuItem("Tools/Forest Pack/Build All LOD Prefabs")]
        public static void BuildAllWithDefaults()
        {
            var settings = new BuildSettings
            {
                SourceFolder = DefaultSourceFolder,
                OutputFolder = DefaultOutputFolder,
                Thresholds = new[] { 0.50f, 0.25f, 0.12f, 0.02f },
                FadeMode = LODFadeMode.CrossFade,
                AnimateCrossFading = true,
                AddTrunkCollider = true,
                TrunkColliderRadius = 0.35f,
                OverwriteExisting = true,
                NormalizeFolderNames = true
            };

            BuildPrefabs(settings);
        }

        [MenuItem("Tools/Forest Pack/Upgrade Materials To URP")]
        public static void UpgradeMaterialsMenu()
        {
            UpgradeMaterialsToUrp(DefaultSourceFolder);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Paths", EditorStyles.boldLabel);
            _sourceFolder = EditorGUILayout.TextField("Source FBX Folder", _sourceFolder);
            _outputFolder = EditorGUILayout.TextField("Output Prefab Folder", _outputFolder);
            _normalizeFolderNames = EditorGUILayout.Toggle("Normalize Folder Names (10K pol -> 10K poly)", _normalizeFolderNames);
            _overwriteExisting = EditorGUILayout.Toggle("Overwrite Existing Prefabs", _overwriteExisting);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("LODGroup Screen Relative Transition Heights", EditorStyles.boldLabel);
            _lod0ScreenHeight = EditorGUILayout.Slider("LOD 0", _lod0ScreenHeight, 0.05f, 0.99f);
            _lod1ScreenHeight = EditorGUILayout.Slider("LOD 1", _lod1ScreenHeight, 0.02f, _lod0ScreenHeight - 0.01f);
            _lod2ScreenHeight = EditorGUILayout.Slider("LOD 2", _lod2ScreenHeight, 0.01f, _lod1ScreenHeight - 0.01f);
            _lod3ScreenHeight = EditorGUILayout.Slider("LOD 3 (Cull Below)", _lod3ScreenHeight, 0.001f, _lod2ScreenHeight - 0.005f);

            _fadeMode = (LODFadeMode)EditorGUILayout.EnumPopup("LOD Fade Mode", _fadeMode);
            using (new EditorGUI.DisabledScope(_fadeMode != LODFadeMode.CrossFade))
            {
                _animateCrossFading = EditorGUILayout.Toggle("Animate Cross-Fading", _animateCrossFading);
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Collider", EditorStyles.boldLabel);
            _addTrunkCollider = EditorGUILayout.Toggle("Add Trunk CapsuleCollider", _addTrunkCollider);
            using (new EditorGUI.DisabledScope(!_addTrunkCollider))
            {
                _trunkColliderRadius = EditorGUILayout.Slider("Trunk Collider Radius", _trunkColliderRadius, 0.1f, 1.5f);
            }

            EditorGUILayout.Space(12f);

            if (GUILayout.Button("Build LOD Prefabs", GUILayout.Height(34f)))
            {
                var settings = new BuildSettings
                {
                    SourceFolder = _sourceFolder,
                    OutputFolder = _outputFolder,
                    Thresholds = new[] { _lod0ScreenHeight, _lod1ScreenHeight, _lod2ScreenHeight, _lod3ScreenHeight },
                    FadeMode = _fadeMode,
                    AnimateCrossFading = _animateCrossFading,
                    AddTrunkCollider = _addTrunkCollider,
                    TrunkColliderRadius = _trunkColliderRadius,
                    OverwriteExisting = _overwriteExisting,
                    NormalizeFolderNames = _normalizeFolderNames
                };

                BuildPrefabs(settings);
            }

            EditorGUILayout.Space(6f);

            if (GUILayout.Button("Upgrade Built-in Materials to URP", GUILayout.Height(26f)))
            {
                UpgradeMaterialsToUrp(_sourceFolder);
            }
        }

        private struct BuildSettings
        {
            public string SourceFolder;
            public string OutputFolder;
            public float[] Thresholds;
            public LODFadeMode FadeMode;
            public bool AnimateCrossFading;
            public bool AddTrunkCollider;
            public float TrunkColliderRadius;
            public bool OverwriteExisting;
            public bool NormalizeFolderNames;
        }

        private static void BuildPrefabs(BuildSettings settings)
        {
            if (!AssetDatabase.IsValidFolder(settings.SourceFolder))
            {
                Debug.LogError($"[ForestPackPrefabBuilder] Source folder not found: {settings.SourceFolder}");
                return;
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { settings.SourceFolder });
            var fbxPaths = new List<string>(modelGuids.Length);

            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                {
                    fbxPaths.Add(path);
                }
            }

            if (fbxPaths.Count == 0)
            {
                Debug.LogWarning($"[ForestPackPrefabBuilder] No FBX files found in {settings.SourceFolder}");
                return;
            }

            fbxPaths.Sort(StringComparer.OrdinalIgnoreCase);

            int createdCount = 0;
            int skippedCount = 0;
            int warningCount = 0;

            EnsureFolderExists(settings.OutputFolder);

            try
            {
                AssetDatabase.StartAssetEditing();

                for (int i = 0; i < fbxPaths.Count; i++)
                {
                    string fbxPath = fbxPaths[i];
                    EditorUtility.DisplayProgressBar(
                        "Building Forest Pack LOD Prefabs",
                        $"Processing ({i + 1}/{fbxPaths.Count}): {Path.GetFileName(fbxPath)}",
                        (float)i / fbxPaths.Count);

                    string targetPrefabPath = ResolveTargetPrefabPath(fbxPath, settings.SourceFolder, settings.OutputFolder, settings.NormalizeFolderNames);

                    if (!settings.OverwriteExisting && File.Exists(targetPrefabPath))
                    {
                        skippedCount++;
                        continue;
                    }

                    EnsureFolderExists(Path.GetDirectoryName(targetPrefabPath)?.Replace('\\', '/'));

                    GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                    if (fbxAsset == null)
                    {
                        Debug.LogWarning($"[ForestPackPrefabBuilder] Failed to load FBX asset: {fbxPath}");
                        warningCount++;
                        continue;
                    }

                    GameObject instance = null;
                    try
                    {
                        instance = PrefabUtility.InstantiatePrefab(fbxAsset) as GameObject;
                        if (instance == null)
                        {
                            Debug.LogWarning($"[ForestPackPrefabBuilder] Failed to instantiate FBX: {fbxPath}");
                            warningCount++;
                            continue;
                        }

                        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        instance.transform.localScale = Vector3.one;

                        if (!ConfigureLodGroup(instance, settings))
                        {
                            Debug.LogWarning($"[ForestPackPrefabBuilder] No _LOD renderers found in {fbxPath}; saved without rebuilt LODs.");
                            warningCount++;
                        }

                        if (settings.AddTrunkCollider)
                        {
                            ConfigureTrunkCollider(instance, settings.TrunkColliderRadius);
                        }

                        PrefabUtility.SaveAsPrefabAsset(instance, targetPrefabPath);
                        createdCount++;
                    }
                    finally
                    {
                        if (instance != null)
                        {
                            DestroyImmediate(instance);
                        }
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[ForestPackPrefabBuilder] Done. Built/Updated: {createdCount}, Skipped: {skippedCount}, Warnings: {warningCount}. Output: {settings.OutputFolder}");
        }

        private static bool ConfigureLodGroup(GameObject root, BuildSettings settings)
        {
            var lodRenderers = new SortedDictionary<int, List<Renderer>>();
            Renderer[] allRenderers = root.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in allRenderers)
            {
                Match match = LodSuffixRegex.Match(renderer.gameObject.name);
                if (!match.Success)
                {
                    continue;
                }

                if (!int.TryParse(match.Groups[1].Value, out int lodIndex))
                {
                    continue;
                }

                if (!lodRenderers.TryGetValue(lodIndex, out List<Renderer> list))
                {
                    list = new List<Renderer>(2);
                    lodRenderers[lodIndex] = list;
                }

                list.Add(renderer);
            }

            if (lodRenderers.Count == 0)
            {
                return false;
            }

            LODGroup lodGroup = root.GetComponent<LODGroup>();
            if (lodGroup == null)
            {
                lodGroup = root.AddComponent<LODGroup>();
            }

            var lods = new List<LOD>(lodRenderers.Count);
            int slot = 0;

            foreach (KeyValuePair<int, List<Renderer>> kvp in lodRenderers)
            {
                float threshold = slot < settings.Thresholds.Length
                    ? settings.Thresholds[slot]
                    : Mathf.Max(0.005f, 0.02f / (slot - settings.Thresholds.Length + 2));

                lods.Add(new LOD(threshold, kvp.Value.ToArray()));
                slot++;
            }

            lodGroup.fadeMode = settings.FadeMode;
            lodGroup.animateCrossFading = settings.FadeMode == LODFadeMode.CrossFade && settings.AnimateCrossFading;
            lodGroup.SetLODs(lods.ToArray());
            lodGroup.RecalculateBounds();

            return true;
        }

        private static void ConfigureTrunkCollider(GameObject root, float radius)
        {
            if (root.GetComponent<Collider>() != null)
            {
                return;
            }

            Renderer trunkRenderer = null;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject.name.Equals("tree_LOD0", StringComparison.OrdinalIgnoreCase))
                {
                    trunkRenderer = renderer;
                    break;
                }
            }

            if (trunkRenderer == null)
            {
                trunkRenderer = root.GetComponentInChildren<Renderer>(true);
            }

            if (trunkRenderer == null)
            {
                return;
            }

            Bounds bounds = trunkRenderer.bounds;
            if (bounds.size == Vector3.zero && trunkRenderer.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
            {
                bounds = mf.sharedMesh.bounds;
            }

            float height = Mathf.Max(bounds.size.y, radius * 2f);

            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.direction = 1; // Y-axis
            collider.radius = Mathf.Min(radius, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.5f + 0.05f);
            collider.height = height;
            collider.center = root.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y + height * 0.5f, bounds.center.z));
        }

        private static string ResolveTargetPrefabPath(string fbxPath, string sourceFolder, string outputFolder, bool normalizeFolders)
        {
            string normalizedSource = sourceFolder.Replace('\\', '/').TrimEnd('/') + "/";
            string normalizedFbx = fbxPath.Replace('\\', '/');

            string relative = normalizedFbx.StartsWith(normalizedSource, StringComparison.OrdinalIgnoreCase)
                ? normalizedFbx.Substring(normalizedSource.Length)
                : Path.GetFileName(normalizedFbx);

            string relDir = Path.GetDirectoryName(relative)?.Replace('\\', '/') ?? string.Empty;
            if (normalizeFolders && !string.IsNullOrEmpty(relDir))
            {
                relDir = relDir.Replace("/10K pol", "/10K poly");
                if (relDir.EndsWith("10K pol", StringComparison.OrdinalIgnoreCase))
                {
                    relDir = relDir.Substring(0, relDir.Length - "10K pol".Length) + "10K poly";
                }
            }

            string prefabFileName = Path.GetFileNameWithoutExtension(normalizedFbx) + ".prefab";
            string combined = string.IsNullOrEmpty(relDir)
                ? $"{outputFolder.TrimEnd('/')}/{prefabFileName}"
                : $"{outputFolder.TrimEnd('/')}/{relDir}/{prefabFileName}";

            return combined.Replace('\\', '/');
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath))
            {
                return;
            }

            string normalized = assetFolderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void UpgradeMaterialsToUrp(string sourceFolder)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[ForestPackPrefabBuilder] Shader 'Universal Render Pipeline/Lit' not found.");
                return;
            }

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { sourceFolder });
            int upgraded = 0;

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (string guid in matGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null || mat.shader == null)
                    {
                        continue;
                    }

                    string shaderName = mat.shader.name;
                    if (!shaderName.Contains("SpeedTree") && shaderName != "Standard")
                    {
                        continue;
                    }

                    Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    Vector2 scale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
                    Vector2 offset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero;
                    Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                    Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f;
                    bool isLeaves = path.IndexOf("leaves", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    mat.IsKeywordEnabled("_ALPHABLEND_ON") ||
                                    mat.IsKeywordEnabled("_ALPHATEST_ON");

                    Undo.RecordObject(mat, "Upgrade Forest Pack Material to URP");
                    mat.shader = urpLit;

                    if (mainTex != null)
                    {
                        mat.SetTexture("_BaseMap", mainTex);
                        mat.SetTextureScale("_BaseMap", scale);
                        mat.SetTextureOffset("_BaseMap", offset);
                    }

                    mat.SetColor("_BaseColor", color);
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_Smoothness", 0f);
                    mat.SetFloat("_Metallic", 0f);

                    if (bumpMap != null)
                    {
                        mat.SetTexture("_BumpMap", bumpMap);
                        mat.EnableKeyword("_NORMALMAP");
                    }

                    if (isLeaves)
                    {
                        mat.SetFloat("_AlphaClip", 1f);
                        mat.SetFloat("_Cutoff", cutoff);
                        mat.SetFloat("_Cull", 0f); // Double-sided foliage
                        mat.EnableKeyword("_ALPHATEST_ON");
                        mat.SetOverrideTag("RenderType", "TransparentCutout");
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                    }
                    else
                    {
                        mat.SetFloat("_AlphaClip", 0f);
                        mat.SetFloat("_Cull", 2f); // Backface cull for bark
                        mat.DisableKeyword("_ALPHATEST_ON");
                        mat.SetOverrideTag("RenderType", "Opaque");
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
                    }

                    EditorUtility.SetDirty(mat);
                    upgraded++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[ForestPackPrefabBuilder] Upgraded {upgraded} material(s) to URP Lit.");
        }
    }
}
