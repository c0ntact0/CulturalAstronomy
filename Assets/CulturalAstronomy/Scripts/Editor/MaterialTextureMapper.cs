
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class MaterialTextureMapper : EditorWindow
{
    private DefaultAsset materialsFolder;
    private DefaultAsset texturesFolder;

    private bool setMatteProperties = false;

    private Vector2 scrollPosition;

    private readonly List<MaterialMapping> mappings =
        new List<MaterialMapping>();

    private class MaterialMapping
    {
        public Material material;
        public Texture2D texture;
        public string status;
    }

    [MenuItem("CulturalAstronomy/Tools/Material Texture Mapper")]
    public static void OpenWindow()
    {
        MaterialTextureMapper window =
            GetWindow<MaterialTextureMapper>();

        window.titleContent =
            new GUIContent("Material Texture Mapper");

        window.minSize = new Vector2(500, 400);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Material Texture Mapper",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();

        materialsFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Materials Folder",
            materialsFolder,
            typeof(DefaultAsset),
            false
        );

        texturesFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Textures Folder",
            texturesFolder,
            typeof(DefaultAsset),
            false
        );

        if (EditorGUI.EndChangeCheck())
            mappings.Clear();

        EditorGUILayout.Space();

        string materialsPath =
            AssetDatabase.GetAssetPath(materialsFolder);

        string texturesPath =
            AssetDatabase.GetAssetPath(texturesFolder);

        bool validFolders =
            AssetDatabase.IsValidFolder(materialsPath) &&
            AssetDatabase.IsValidFolder(texturesPath);

        using (new EditorGUI.DisabledScope(!validFolders))
        {
            if (GUILayout.Button("Find Matches"))
                FindMatches(materialsPath, texturesPath);
        }

        if (mappings.Count == 0)
            return;

        int matched = mappings.Count(m => m.texture != null);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            $"Materials: {mappings.Count} | " +
            $"Mapped: {matched} | " +
            $"Unmapped: {mappings.Count - matched}"
        );

        scrollPosition =
            EditorGUILayout.BeginScrollView(scrollPosition);

        foreach (MaterialMapping mapping in mappings)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.LabelField(
                mapping.material.name,
                EditorStyles.boldLabel
            );

            EditorGUI.BeginChangeCheck();

            mapping.texture =
                (Texture2D)EditorGUILayout.ObjectField(
                    "Texture",
                    mapping.texture,
                    typeof(Texture2D),
                    false
                );

            if (EditorGUI.EndChangeCheck())
            {
                mapping.status = mapping.texture != null
                    ? "Manual match"
                    : "Unmapped";
            }

            EditorGUILayout.LabelField(
                mapping.status,
                EditorStyles.miniLabel
            );

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();

        setMatteProperties = EditorGUILayout.ToggleLeft(
            "Set matte surface properties",
            setMatteProperties
        );

        if (setMatteProperties)
        {
            EditorGUILayout.HelpBox(
                "Sets base color to white, metallic and " +
                "smoothness to zero, and disables emission.",
                MessageType.Info
            );
        }

        using (new EditorGUI.DisabledScope(matched == 0))
        {
            if (GUILayout.Button("Apply Texture Mappings"))
                ApplyMappings();
        }
    }

    private void FindMatches(
        string materialsPath,
        string texturesPath)
    {
        mappings.Clear();

        List<Texture2D> textures = AssetDatabase
            .FindAssets("t:Texture2D", new[] { texturesPath })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path =>
                AssetDatabase.LoadAssetAtPath<Texture2D>(path))
            .Where(texture => texture != null)
            .ToList();

        List<Material> materials = AssetDatabase
            .FindAssets("t:Material", new[] { materialsPath })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path =>
                AssetDatabase.LoadAssetAtPath<Material>(path))
            .Where(material => material != null)
            .OrderBy(material => material.name)
            .ToList();

        foreach (Material material in materials)
        {
            string normalizedMaterialName =
                NormalizeName(material.name);

            List<Texture2D> candidates = textures
                .Where(texture =>
                    NormalizeName(
                        Path.GetFileNameWithoutExtension(
                            AssetDatabase.GetAssetPath(texture)
                        )
                    ) == normalizedMaterialName)
                .ToList();

            MaterialMapping mapping = new MaterialMapping
            {
                material = material,
                texture = null,
                status = "No matching texture"
            };

            if (candidates.Count == 1)
            {
                mapping.texture = candidates[0];
                mapping.status = "Automatic match";
            }
            else if (candidates.Count > 1)
            {
                mapping.status =
                    "Multiple matches - select manually";
            }
            else
            {
                string property = GetTextureProperty(material);

                if (property != null)
                {
                    Texture2D existing =
                        material.GetTexture(property) as Texture2D;

                    if (existing != null)
                    {
                        mapping.texture = existing;
                        mapping.status = "Existing texture";
                    }
                }
            }

            mappings.Add(mapping);
        }

        Repaint();
    }

    private static string NormalizeName(string name)
    {
        name = name.Trim().ToLowerInvariant();

        // Remove Blender duplicate suffixes:
        // Material.001 -> Material
        name = Regex.Replace(name, @"\.\d{3}$", "");

        // Remove common baking and color-map suffixes.
        name = Regex.Replace(
            name,
            @"[_\-\s]+(baked|basecolor|base_color|albedo|diffuse)$",
            ""
        );

        // Normalize separators.
        name = Regex.Replace(name, @"[\s\-]+", "_");

        return name;
    }

    private static string GetTextureProperty(Material material)
    {
        // URP
        if (material.HasProperty("_BaseMap"))
            return "_BaseMap";

        // HDRP
        if (material.HasProperty("_BaseColorMap"))
            return "_BaseColorMap";

        // Built-in Render Pipeline
        if (material.HasProperty("_MainTex"))
            return "_MainTex";

        return null;
    }

    private void ApplyMappings()
    {
        int updated = 0;
        int skipped = 0;
        int failed = 0;

        foreach (MaterialMapping mapping in mappings)
        {
            if (mapping.texture == null)
            {
                skipped++;
                continue;
            }

            Material material = mapping.material;

            string textureProperty =
                GetTextureProperty(material);

            if (textureProperty == null)
            {
                Debug.LogWarning(
                    $"Unsupported shader: {material.name}"
                );

                failed++;
                continue;
            }

            Undo.RecordObject(
                material,
                "Map Material Texture"
            );

            material.SetTexture(
                textureProperty,
                mapping.texture
            );

            if (setMatteProperties)
                ApplyMatteProperties(material);

            EditorUtility.SetDirty(material);

            Debug.Log(
                $"OK: {material.name} -> " +
                $"{mapping.texture.name}"
            );

            updated++;
        }

        AssetDatabase.SaveAssets();

        Debug.Log(
            $"Material Texture Mapper: " +
            $"{updated} updated, " +
            $"{skipped} skipped, " +
            $"{failed} failed."
        );

        EditorUtility.DisplayDialog(
            "Material Texture Mapper",
            $"Updated: {updated}\n" +
            $"Skipped: {skipped}\n" +
            $"Failed: {failed}",
            "OK"
        );
    }

    private static void ApplyMatteProperties(Material material)
    {
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);

        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0f);

        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0f);

        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", Color.black);

        material.DisableKeyword("_EMISSION");
    }
}
