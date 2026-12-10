using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace AF.Client.Editor
{
    public static class FontAndTmpSetup
    {
        private const string FontsDir = "Assets/_Project/Fonts";
        private const string RegularTtfPath = FontsDir + "/BeVietnamPro-Regular.ttf";
        private const string BoldTtfPath = FontsDir + "/BeVietnamPro-Bold.ttf";
        private const string RegularSdfPath = FontsDir + "/BeVietnamPro-Regular SDF.asset";
        private const string BoldSdfPath = FontsDir + "/BeVietnamPro-Bold SDF.asset";
        private const string TmpSettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("AF/Setup Fonts & TMP")]
        public static void EnsureReadyMenu()
        {
            EnsureReady();
        }

        public static void EnsureReady()
        {
            try
            {
                EnsureDirectory(FontsDir);
                EnsureTmpEssentialResourcesImported();

                var regularFont = AssetDatabase.LoadAssetAtPath<Font>(RegularTtfPath);
                var boldFont = AssetDatabase.LoadAssetAtPath<Font>(BoldTtfPath);
                if (regularFont == null || boldFont == null)
                {
                    throw new FileNotFoundException(
                        $"Missing OFL Be Vietnam Pro TTF files in '{FontsDir}'. Expected '{RegularTtfPath}' and '{BoldTtfPath}'.");
                }

                string vietnameseCharset = BuildVietnameseCharset();
                string coreVietnameseLetters = BuildCoreVietnameseVerificationChars();

                var regularSdf = CreateOrUpdateSdfFontAsset(regularFont, RegularSdfPath, vietnameseCharset, coreVietnameseLetters);
                var boldSdf = CreateOrUpdateSdfFontAsset(boldFont, BoldSdfPath, vietnameseCharset, coreVietnameseLetters);

                AssignTmpSettings(regularSdf, boldSdf);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Debug.Log("[FontAndTmpSetup] TMP Essential Resources & Be Vietnam Pro SDF assets are ready.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FontAndTmpSetup] Failed: {ex}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                else
                {
                    throw;
                }
            }
        }

        private static void EnsureTmpEssentialResourcesImported()
        {
            if (File.Exists(Path.GetFullPath(TmpSettingsAssetPath)) &&
                AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsAssetPath) != null)
            {
                return;
            }

            string packagePath = FindTmpEssentialResourcesPackagePath();
            if (string.IsNullOrEmpty(packagePath) || !File.Exists(packagePath))
            {
                throw new FileNotFoundException(
                    "Could not locate 'TMP Essential Resources.unitypackage' inside Library/PackageCache/com.unity.ugui@* or Packages/com.unity.ugui.");
            }

            Debug.Log($"[FontAndTmpSetup] Extracting TMP Essential Resources from '{packagePath}'...");
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ExtractUnityPackageSynchronously(packagePath, projectRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var settings = TMP_Settings.LoadDefaultSettings() ??
                           AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsAssetPath);
            if (settings == null)
            {
                throw new InvalidOperationException(
                    $"Extracted '{packagePath}' but '{TmpSettingsAssetPath}' could not be loaded.");
            }
        }

        private static void ExtractUnityPackageSynchronously(string unityPackagePath, string projectRoot)
        {
            var entries = new Dictionary<string, (string Pathname, byte[] AssetBytes, byte[] MetaBytes)>(StringComparer.OrdinalIgnoreCase);

            using (var fs = File.OpenRead(unityPackagePath))
            using (var gz = new GZipStream(fs, CompressionMode.Decompress))
            {
                var header = new byte[512];
                while (ReadExact(gz, header, 512) == 512)
                {
                    if (IsAllZero(header))
                    {
                        break;
                    }

                    string rawName = ReadNullTerminatedAscii(header, 0, 100);
                    string prefix = ReadNullTerminatedAscii(header, 345, 155);
                    string fullEntryName = string.IsNullOrEmpty(prefix) ? rawName : $"{prefix}/{rawName}";
                    fullEntryName = fullEntryName.Replace('\\', '/').TrimStart('.', '/');

                    string sizeStr = ReadNullTerminatedAscii(header, 124, 12).Trim();
                    long size = 0;
                    if (!string.IsNullOrEmpty(sizeStr))
                    {
                        size = Convert.ToInt64(sizeStr, 8);
                    }

                    byte typeFlag = header[156];
                    byte[] payload = size > 0 ? new byte[size] : Array.Empty<byte>();
                    if (size > 0)
                    {
                        int read = ReadExact(gz, payload, (int)size);
                        if (read != size)
                        {
                            throw new EndOfStreamException($"Unexpected EOF reading TAR entry '{fullEntryName}'.");
                        }
                    }

                    int remainder = (int)(size % 512);
                    if (remainder > 0)
                    {
                        var pad = new byte[512 - remainder];
                        ReadExact(gz, pad, pad.Length);
                    }

                    // Only process regular files ('0' or '\0')
                    if (typeFlag != 0 && typeFlag != (byte)'0')
                    {
                        continue;
                    }

                    int slashIdx = fullEntryName.IndexOf('/');
                    if (slashIdx <= 0 || slashIdx >= fullEntryName.Length - 1)
                    {
                        continue;
                    }

                    string guidKey = fullEntryName.Substring(0, slashIdx);
                    string leaf = fullEntryName.Substring(slashIdx + 1);
                    entries.TryGetValue(guidKey, out var record);

                    if (string.Equals(leaf, "pathname", StringComparison.OrdinalIgnoreCase))
                    {
                        string text = Encoding.UTF8.GetString(payload);
                        int nl = text.IndexOfAny(new[] { '\r', '\n' });
                        record.Pathname = (nl >= 0 ? text.Substring(0, nl) : text).Trim();
                    }
                    else if (string.Equals(leaf, "asset", StringComparison.OrdinalIgnoreCase))
                    {
                        record.AssetBytes = payload;
                    }
                    else if (string.Equals(leaf, "asset.meta", StringComparison.OrdinalIgnoreCase))
                    {
                        record.MetaBytes = payload;
                    }

                    entries[guidKey] = record;
                }
            }

            foreach (var kvp in entries)
            {
                var rec = kvp.Value;
                if (string.IsNullOrEmpty(rec.Pathname))
                {
                    continue;
                }

                string normalizedRel = rec.Pathname.Replace('/', Path.DirectorySeparatorChar);
                string targetPath = Path.GetFullPath(Path.Combine(projectRoot, normalizedRel));
                if (!targetPath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Unsafe unitypackage path '{rec.Pathname}'.");
                }

                if (rec.AssetBytes != null)
                {
                    string parent = Path.GetDirectoryName(targetPath);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    File.WriteAllBytes(targetPath, rec.AssetBytes);
                }
                else
                {
                    Directory.CreateDirectory(targetPath);
                }

                if (rec.MetaBytes != null)
                {
                    string metaPath = targetPath + ".meta";
                    string parent = Path.GetDirectoryName(metaPath);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    File.WriteAllBytes(metaPath, rec.MetaBytes);
                }
            }
        }

        private static int ReadExact(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0) break;
                offset += read;
            }
            return offset;
        }

        private static bool IsAllZero(byte[] block)
        {
            for (int i = 0; i < block.Length; i++)
            {
                if (block[i] != 0) return false;
            }
            return true;
        }

        private static string ReadNullTerminatedAscii(byte[] buffer, int offset, int maxLen)
        {
            int end = offset;
            int limit = Math.Min(buffer.Length, offset + maxLen);
            while (end < limit && buffer[end] != 0)
            {
                end++;
            }
            return Encoding.ASCII.GetString(buffer, offset, end - offset);
        }

        private static string FindTmpEssentialResourcesPackagePath()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string packageCacheDir = Path.Combine(projectRoot, "Library", "PackageCache");
            if (Directory.Exists(packageCacheDir))
            {
                string[] uguiDirs = Directory.GetDirectories(packageCacheDir, "com.unity.ugui@*");
                for (int i = 0; i < uguiDirs.Length; i++)
                {
                    string candidate = Path.Combine(uguiDirs[i], "Package Resources", "TMP Essential Resources.unitypackage");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }

            string directPackageCandidate = Path.Combine(projectRoot, "Packages", "com.unity.ugui", "Package Resources", "TMP Essential Resources.unitypackage");
            if (File.Exists(directPackageCandidate))
            {
                return directPackageCandidate;
            }

            return null;
        }

        private static TMP_FontAsset CreateOrUpdateSdfFontAsset(
            Font sourceFont,
            string sdfAssetPath,
            string charset,
            string verificationCore)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfAssetPath);
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    samplingPointSize: 54,
                    atlasPadding: 5,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 1024,
                    atlasHeight: 1024,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (fontAsset == null)
                {
                    throw new InvalidOperationException($"TMP_FontAsset.CreateFontAsset returned null for '{sourceFont.name}'.");
                }

                fontAsset.name = Path.GetFileNameWithoutExtension(sdfAssetPath);
                AssetDatabase.CreateAsset(fontAsset, sdfAssetPath);
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            using (var so = new SerializedObject(fontAsset))
            {
                var clearProp = so.FindProperty("m_ClearDynamicDataOnBuild");
                if (clearProp != null)
                {
                    clearProp.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (fontAsset.material == null)
            {
                Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field") ?? Shader.Find("TextMeshPro/Distance Field");
                var mat = new Material(shader);
                mat.name = fontAsset.name + " Material";
                fontAsset.material = mat;
            }

            if (fontAsset.atlasTextures == null || fontAsset.atlasTextures.Length == 0 || fontAsset.atlasTextures[0] == null)
            {
                var tex = new Texture2D(1, 1, TextureFormat.Alpha8, false);
                tex.name = fontAsset.name + " Atlas";
                fontAsset.atlasTextures = new[] { tex };
            }

            fontAsset.material.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.atlasTextures[0]);
            fontAsset.ReadFontAssetDefinition();

            // Persist sub-assets BEFORE populating / saving so AssetDatabase tracks them under fontAsset
            EnsureSubAssetsPersisted(fontAsset, sdfAssetPath);

            // Pre-populate full ASCII + Latin-1 + Vietnamese diacritics & common symbols
            fontAsset.TryAddCharacters(charset, out string missingChars, includeFontFeatures: false);

            // Re-check sub-assets in case multi-atlas added an additional texture
            EnsureSubAssetsPersisted(fontAsset, sdfAssetPath);

            if (!fontAsset.HasCharacters(verificationCore, out uint[] missingCore, searchFallbacks: false, tryAddCharacter: false))
            {
                var missingCharsBuilder = new StringBuilder();
                if (missingCore != null)
                {
                    for (int i = 0; i < missingCore.Length; i++)
                    {
                        missingCharsBuilder.Append((char)missingCore[i]);
                    }
                }
                throw new InvalidOperationException(
                    $"Font asset '{sdfAssetPath}' is missing required Vietnamese characters: '{missingCharsBuilder}'.");
            }

            if (!string.IsNullOrEmpty(missingChars))
            {
                Debug.Log($"[FontAndTmpSetup] Optional glyphs skipped for '{fontAsset.name}' (not in TTF): '{missingChars}'.");
            }

            EditorUtility.SetDirty(fontAsset);
            if (fontAsset.material != null)
            {
                EditorUtility.SetDirty(fontAsset.material);
            }
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        EditorUtility.SetDirty(fontAsset.atlasTextures[i]);
                    }
                }
            }

            return fontAsset;
        }

        private static void EnsureSubAssetsPersisted(TMP_FontAsset fontAsset, string sdfAssetPath)
        {
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    var tex = fontAsset.atlasTextures[i];
                    if (tex == null) continue;
                    if (string.IsNullOrEmpty(tex.name))
                    {
                        tex.name = i == 0 ? $"{fontAsset.name} Atlas" : $"{fontAsset.name} Atlas {i}";
                    }
                    if (!AssetDatabase.IsSubAsset(tex) && AssetDatabase.GetAssetPath(tex) != sdfAssetPath)
                    {
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
            }

            if (fontAsset.material != null)
            {
                if (string.IsNullOrEmpty(fontAsset.material.name))
                {
                    fontAsset.material.name = $"{fontAsset.name} Material";
                }
                if (!AssetDatabase.IsSubAsset(fontAsset.material) && AssetDatabase.GetAssetPath(fontAsset.material) != sdfAssetPath)
                {
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
            }
        }

        private static void AssignTmpSettings(TMP_FontAsset regularSdf, TMP_FontAsset boldSdf)
        {
            var settings = TMP_Settings.LoadDefaultSettings() ??
                           AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsAssetPath);
            if (settings == null)
            {
                throw new InvalidOperationException($"Unable to load '{TmpSettingsAssetPath}'.");
            }

            TMP_Settings.defaultFontAsset = regularSdf;

            var fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks == null)
            {
                fallbacks = new List<TMP_FontAsset>();
                TMP_Settings.fallbackFontAssets = fallbacks;
            }

            if (boldSdf != null && !fallbacks.Contains(boldSdf))
            {
                fallbacks.Add(boldSdf);
            }

            EditorUtility.SetDirty(settings);
        }

        private static string BuildVietnameseCharset()
        {
            var sb = new StringBuilder(512);
            var seen = new HashSet<char>();

            void AppendChar(char c)
            {
                if (seen.Add(c))
                {
                    sb.Append(c);
                }
            }

            void AppendString(string s)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    AppendChar(s[i]);
                }
            }

            // ASCII 32..126
            for (int code = 32; code <= 126; code++)
            {
                AppendChar((char)code);
            }

            // Latin-1 Supplement (includes ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý + common symbols)
            for (int code = 0x00A0; code <= 0x00FF; code++)
            {
                AppendChar((char)code);
            }

            // Vietnamese extended base vowels & đ/Đ + ĨĩŨũ + ƠơƯư
            AppendString("ĂăĐđĨĩŨũƠơƯư");

            // Latin Extended Additional Vietnamese precomposed block (Ạ..ỹ)
            for (int code = 0x1EA0; code <= 0x1EF9; code++)
            {
                AppendChar((char)code);
            }

            // Common UI punctuation, currency, and arrows
            AppendString("–—…•·₫→←↑↓↔≤≥≠≈✓✕★");

            return sb.ToString();
        }

        private static string BuildCoreVietnameseVerificationChars()
        {
            return "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                   "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
                   "ĂăĐđĨĩŨũƠơƯư" +
                   "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
                   "ẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
                   "ỈỉỊị" +
                   "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
                   "ỤụỦủỨứỪừỬửỮữỰự" +
                   "ỲỳỴỵỶỷỸỹ";
        }

        private static void EnsureDirectory(string assetFolderPath)
        {
            string fullPath = Path.GetFullPath(assetFolderPath);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
                AssetDatabase.Refresh();
            }
        }
    }
}
