// Beyond The Blight: Russian localization as a BepInEx 5 plugin.
// Adds a "Русский" column to the game's LocalizationManager at load time (from ru.csv next to this
// DLL) and a pixel Cyrillic TMP fallback font (BTBPixelCyrillic.ttf). Game files are not modified,
// so Steam updates do not remove it. Keys missing from ru.csv fall back to English.
// If a game update ships its own "Русский" column, the plugin steps aside.
// fixes.csv localizes labels the game itself left without a LocalizedText component.
// With [Updates] AutoUpdate=true (default) the plugin downloads newer ru.csv/fixes.csv (text only,
// never code) from the GitHub repository at startup, keeps them in cache/ and uses whichever copy,
// cached or shipped, has the higher "#version" line. AutoUpdate=false uses only the shipped files.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace BtbRussian
{
    [BepInPlugin(Guid, "Beyond The Blight - Russian", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "btb.russian";
        public const string Version = "1.2.0";
        public const string LanguageName = "Русский";
        public const string DefaultUpdateUrl = "https://raw.githubusercontent.com/vladislav-pavlikov/beyond-the-blight-ru/main/data/";
        private const string RuFile = "ru.csv", FixesFile = "fixes.csv";
        private const int MinRuKeys = 500; // a downloaded ru.csv with fewer keys is treated as broken

        private ConfigEntry<bool> autoUpdate;
        private ConfigEntry<string> updateUrl;
        private static string pluginDir, cacheDir;
        private static int ruVersion, fixesVersion;

        internal static ManualLogSource Log;
        private static Dictionary<string, string> ru = new Dictionary<string, string>(StringComparer.Ordinal);

        private static FieldInfo fLanguageNames, fEntries, fCurrentLanguage;
        private static MethodInfo mResolveStartupLanguage;

        private void Awake()
        {
            Log = Logger;
            string dir = Path.GetDirectoryName(Info.Location);
            pluginDir = dir;
            cacheDir = Path.Combine(dir, "cache");
            autoUpdate = Config.Bind("Updates", "AutoUpdate", true,
                "Download fresh translation text (ru.csv, fixes.csv) from the mod's GitHub repository at startup. " +
                "Only text tables are downloaded, never code. false = use only the files shipped in the plugin folder.");
            updateUrl = Config.Bind("Updates", "BaseUrl", DefaultUpdateUrl,
                "Where AutoUpdate downloads ru.csv and fixes.csv from.");
            try
            {
                string ruPath = PickDataFile(RuFile, out ruVersion);
                ru = DictFromRows(ReadCsvRows(ruPath));
                Log.LogInfo($"Loaded {ru.Count} Russian strings (data version {ruVersion}, {Describe(ruPath)})");

                Type lm = typeof(LocalizationManager);
                const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic;
                fLanguageNames = lm.GetField("languageNames", S);
                fEntries = lm.GetField("entries", S);
                fCurrentLanguage = lm.GetField("currentLanguage", S);
                mResolveStartupLanguage = lm.GetMethod("ResolveStartupLanguage", S);
                if (fLanguageNames == null || fEntries == null || fCurrentLanguage == null || mResolveStartupLanguage == null)
                {
                    Log.LogError("LocalizationManager changed in a game update: Russian text disabled");
                    return;
                }

                new Harmony(Guid).Patch(lm.GetMethod("Load", S), postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterLoad)));
                // The game may have loaded its table before plugins started: load it again through the patch.
                LocalizationManager.Reload();
                int wanted = (int)mResolveStartupLanguage.Invoke(null, null);
                if (wanted != LocalizationManager.CurrentLanguageIndex)
                    LocalizationManager.SetLanguage(wanted);
            }
            catch (Exception e)
            {
                Log.LogError("Russian text disabled: " + e);
            }

            try
            {
                MethodInfo display = typeof(GameInput).GetMethod("DisplayString", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(InputAction) }, null);
                if (display != null)
                    new Harmony(Guid + ".keys").Patch(display, postfix: new HarmonyMethod(typeof(Plugin), nameof(LatinKeyName)));
                else
                    Log.LogWarning("GameInput.DisplayString not found: key names follow the system keyboard layout");
            }
            catch (Exception e)
            {
                Log.LogError("Key name fix disabled: " + e);
            }

            try
            {
                MethodInfo show = typeof(UISaveSlotRow).GetMethod("Show", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int), typeof(SaveSlotInfo), typeof(SOWeaponDatabase) }, null);
                fSaveSlotDate = typeof(UISaveSlotRow).GetField("dateText", BindingFlags.Instance | BindingFlags.NonPublic);
                if (show != null && fSaveSlotDate != null)
                    new Harmony(Guid + ".date").Patch(show, postfix: new HarmonyMethod(typeof(Plugin), nameof(RussianSaveDate)));
                else
                    Log.LogWarning("UISaveSlotRow changed: save dates stay yyyy-MM-dd");
            }
            catch (Exception e)
            {
                Log.LogError("Save date fix disabled: " + e);
            }

            try
            {
                AddFallbackFont(Path.Combine(dir, "BTBPixelCyrillic.ttf"));
            }
            catch (Exception e)
            {
                Log.LogError("Cyrillic font not added: " + e);
            }

            try
            {
                string fixesPath = PickDataFile(FixesFile, out fixesVersion);
                if (File.Exists(fixesPath))
                    SetLabelFixes(ReadCsvRows(fixesPath));
                Log.LogInfo($"Loaded {labelFixes.Count} label fixes (data version {fixesVersion}, {Describe(fixesPath)})");
                SceneManager.sceneLoaded += (scene, mode) => StartCoroutine(FixLabelsSoon());
                StartCoroutine(FixLabelsSoon()); // the first scene may already be loaded
            }
            catch (Exception e)
            {
                Log.LogError("Label fixes disabled: " + e);
            }

            if (autoUpdate.Value)
                StartCoroutine(UpdateData());
            else
                Log.LogInfo("AutoUpdate is off: using the shipped ru.csv and fixes.csv");
        }

        // --- Auto-update of the text tables ---

        // The shipped file, or the cached download when AutoUpdate is on and its version is higher.
        private string PickDataFile(string name, out int version)
        {
            string shipped = Path.Combine(pluginDir, name);
            version = File.Exists(shipped) ? VersionOf(ReadCsvRows(shipped)) : 0;
            if (!autoUpdate.Value)
                return shipped;
            string cached = Path.Combine(cacheDir, name);
            try
            {
                if (File.Exists(cached))
                {
                    List<List<string>> rows = ReadCsvRows(cached);
                    int v = VersionOf(rows);
                    if (v > version && IsValid(name, rows))
                    {
                        version = v;
                        return cached;
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogWarning($"Ignoring cached {name}: {e.Message}");
            }
            return shipped;
        }

        private static string Describe(string path) =>
            path.StartsWith(cacheDir, StringComparison.Ordinal) ? "downloaded update" : "shipped with the mod";

        private IEnumerator UpdateData()
        {
            string baseUrl = updateUrl.Value.Trim();
            if (!baseUrl.EndsWith("/"))
                baseUrl += "/";
            foreach (string name in new[] { RuFile, FixesFile })
            {
                using (UnityWebRequest req = UnityWebRequest.Get(baseUrl + name))
                {
                    req.timeout = 15;
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        Log.LogWarning($"Update check for {name} failed ({req.error}): keeping data version {(name == RuFile ? ruVersion : fixesVersion)}");
                        continue;
                    }
                    try
                    {
                        ApplyDownload(name, req.downloadHandler.text);
                    }
                    catch (Exception e)
                    {
                        Log.LogWarning($"Downloaded {name} not used: {e.Message}");
                    }
                }
            }
        }

        private static void ApplyDownload(string name, string text)
        {
            List<List<string>> rows = ParseCsv(text);
            int version = VersionOf(rows);
            int current = name == RuFile ? ruVersion : fixesVersion;
            if (version <= 0 || !IsValid(name, rows))
            {
                Log.LogWarning($"Downloaded {name} looks broken: ignored");
                return;
            }
            if (version <= current)
            {
                Log.LogInfo($"{name} is up to date (data version {current})");
                return;
            }
            Directory.CreateDirectory(cacheDir);
            string target = Path.Combine(cacheDir, name), tmp = target + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(target))
                File.Delete(target);
            File.Move(tmp, target);

            if (name == RuFile)
            {
                ru = DictFromRows(rows);
                ruVersion = version;
                LocalizationManager.Reload(); // rebuilds the Russian column through AfterLoad and refreshes the UI
            }
            else
            {
                SetLabelFixes(rows);
                fixesVersion = version;
                FixLabels();
            }
            Log.LogInfo($"Updated {name} to data version {version}");
        }

        private static bool IsValid(string name, List<List<string>> rows)
        {
            if (rows.Count == 0)
                return false;
            if (name == RuFile)
                return rows[0].Count >= 2 && rows[0][0].Trim() == "key" && DictFromRows(rows).Count >= MinRuKeys;
            return rows[0].Count >= 3 && rows[0][0].Trim() == "path";
        }

        // "#version,2026121201" anywhere in the file; 0 when missing.
        private static int VersionOf(List<List<string>> rows)
        {
            foreach (List<string> row in rows)
                if (row.Count >= 2 && row[0].Trim() == "#version" && int.TryParse(row[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int v))
                    return v;
            return 0;
        }

        // Labels the game ships without a LocalizedText component (so they stay English in every
        // language). fixes.csv rows: path suffix of the text's GameObject, its English text, key.
        private struct LabelFix { public string PathSuffix, English, Key; }
        private static readonly List<LabelFix> labelFixes = new List<LabelFix>();

        private static void SetLabelFixes(List<List<string>> rows)
        {
            labelFixes.Clear();
            foreach (List<string> row in rows)
            {
                if (row.Count < 3 || row[0].Length == 0 || row[0].StartsWith("#") || row[0] == "path")
                    continue;
                labelFixes.Add(new LabelFix { PathSuffix = row[0], English = row[1].Trim(), Key = row[2].Trim() });
            }
        }

        // UI may be built or instantiated a little after the scene loads: look a few times.
        private IEnumerator FixLabelsSoon()
        {
            FixLabels();
            yield return new WaitForSecondsRealtime(1f);
            FixLabels();
            yield return new WaitForSecondsRealtime(5f);
            FixLabels();
            LogKeyNamesOnce();
        }

        private static void FixLabels()
        {
            if (labelFixes.Count == 0)
                return;
            int fixedCount = 0;
            foreach (TMP_Text label in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (label == null || !label.gameObject.scene.IsValid() || label.GetComponent<LocalizedText>() != null)
                    continue;
                string text = label.text == null ? string.Empty : label.text.Trim();
                string path = null;
                foreach (LabelFix fix in labelFixes)
                {
                    if (text != fix.English || !LocalizationManager.HasKey(fix.Key))
                        continue;
                    path = path ?? PathOf(label.transform);
                    if (!path.EndsWith(fix.PathSuffix, StringComparison.Ordinal))
                        continue;
                    label.gameObject.AddComponent<LocalizedText>().SetKey(fix.Key);
                    fixedCount++;
                    break;
                }
            }
            if (fixedCount > 0)
                Log.LogInfo($"Localized {fixedCount} labels the game left in English");
        }

        private static bool keyNamesLogged;

        // Hints that name keys show once per save: log what they would show, to check without them.
        // Only once the game has built its own input actions, so the mod never builds them first.
        private static void LogKeyNamesOnce()
        {
            if (keyNamesLogged)
                return;
            FieldInfo built = typeof(GameInput).GetField("asset", BindingFlags.Static | BindingFlags.NonPublic);
            if (built == null || built.GetValue(null) == null)
                return;
            keyNamesLogged = true;
            try
            {
                Log.LogInfo($"Key names in hints: map {GameInput.DisplayString(GameInput.Map)}, inventory {GameInput.DisplayString(GameInput.Inventory)}, skill 1 {GameInput.DisplayString(GameInput.Skill(0))}");
            }
            catch (Exception e)
            {
                Log.LogWarning("Key names not checked: " + e);
            }
        }

        private static FieldInfo fSaveSlotDate;

        // The save list prints dates as yyyy-MM-dd in every language; in Russian use dd.MM.yyyy.
        private static void RussianSaveDate(UISaveSlotRow __instance, SaveSlotInfo info)
        {
            if (!info.Used || !info.Readable || LocalizationManager.CurrentLanguageName != LanguageName)
                return;
            if (fSaveSlotDate.GetValue(__instance) is TMP_Text date && date != null)
                date.text = info.LastPlayed.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }

        // Unity names letter keys by the OS keyboard layout, so with a Russian layout the M key
        // reads "Ь". Show the key's Latin letter, as printed on every keyboard and used in guides.
        private static void LatinKeyName(InputAction action, ref string __result)
        {
            if (action == null || action.bindings.Count == 0)
                return;
            string path = action.bindings[0].effectivePath;
            const string prefix = "<Keyboard>/";
            if (path == null || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || path.Length != prefix.Length + 1)
                return;
            char key = path[prefix.Length];
            if (key >= 'a' && key <= 'z' || key >= 'A' && key <= 'Z')
                __result = char.ToUpperInvariant(key).ToString();
        }

        private static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null; p = p.parent)
                sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        // Runs after LocalizationManager.Load(): append the Russian column to every entry.
        private static void AfterLoad()
        {
            try
            {
                var names = (string[])fLanguageNames.GetValue(null);
                if (names.Length == 0 || Array.IndexOf(names, LanguageName) >= 0)
                    return; // table missing, or the game now ships Russian itself
                var newNames = new string[names.Length + 1];
                Array.Copy(names, newNames, names.Length);
                newNames[names.Length] = LanguageName;
                fLanguageNames.SetValue(null, newNames);

                var entries = (Dictionary<string, string[]>)fEntries.GetValue(null);
                int translated = 0;
                foreach (string key in new List<string>(entries.Keys))
                {
                    string[] old = entries[key];
                    var row = new string[newNames.Length];
                    Array.Copy(old, row, Math.Min(old.Length, names.Length));
                    if (ru.TryGetValue(key, out string text) && text.Length > 0)
                    {
                        row[names.Length] = text.Replace("\\n", "\n").Replace("\\t", "\t");
                        translated++;
                    }
                    else
                    {
                        row[names.Length] = string.Empty; // game falls back to English
                    }
                    entries[key] = row;
                }
                fCurrentLanguage.SetValue(null, (int)mResolveStartupLanguage.Invoke(null, null));
                Log.LogInfo($"Russian added: {translated}/{entries.Count} keys translated");
            }
            catch (Exception e)
            {
                Log.LogError("Could not add Russian: " + e);
            }
        }

        private static void AddFallbackFont(string path)
        {
            if (!File.Exists(path))
            {
                Log.LogError("Font not found: " + path);
                return;
            }
            const int pointSize = 88, padding = 9, atlas = 1024; // 8 atlas pixels per font pixel
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(path, 0, pointSize, padding, GlyphRenderMode.SDFAA, atlas, atlas);
            if (font == null)
            {
                Log.LogError("TMP could not load " + path);
                return;
            }
            font.name = "BTB Pixel Cyrillic";
            // Use the shader of the game's own font, which the build is sure to include.
            TMP_FontAsset template = TMP_Settings.defaultFontAsset;
            if (template != null && template.material != null && font.material != null)
            {
                var mat = new Material(template.material) { name = "BTB Pixel Cyrillic Material" };
                mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
                mat.SetFloat(ShaderUtilities.ID_TextureWidth, atlas);
                mat.SetFloat(ShaderUtilities.ID_TextureHeight, atlas);
                mat.SetFloat(ShaderUtilities.ID_GradientScale, padding + 1);
                font.material = mat;
            }
            List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks == null)
            {
                fallbacks = new List<TMP_FontAsset>();
                TMP_Settings.fallbackFontAssets = fallbacks;
            }
            fallbacks.Add(font);
            Log.LogInfo("Cyrillic fallback font added");
        }

        // ru.csv: key,text[,English]; '#' lines and the header line "key,..." are skipped.
        private static Dictionary<string, string> DictFromRows(List<List<string>> rows)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (List<string> row in rows)
            {
                if (row.Count < 2)
                    continue;
                string key = row[0].Trim();
                if (key.Length > 0 && !key.StartsWith("#") && key != "key")
                    result[key] = row[1];
            }
            return result;
        }

        // RFC 4180 CSV (quotes, doubled quotes, newlines inside quotes), UTF-8 with or without BOM.
        private static List<List<string>> ReadCsvRows(string path) => ParseCsv(File.ReadAllText(path, Encoding.UTF8));

        private static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            text = text.TrimStart('\uFEFF');
            var field = new StringBuilder();
            var row = new List<string>();
            bool quoted = false;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i < text.Length ? text[i] : '\n';
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else field.Append(c);
                    continue;
                }
                if (c == '"') quoted = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n')
                {
                    row.Add(field.ToString()); field.Length = 0;
                    if (row.Count > 1 || row[0].Length > 0)
                        rows.Add(row);
                    row = new List<string>();
                }
                else field.Append(c);
            }
            return rows;
        }
    }
}
