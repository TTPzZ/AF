using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Enums;
using AF.Shared.Localization;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone2LocalizationAndFontTests
    {
        [SetUp]
        public void SetUp()
        {
            LocalizationManager.ResetToDefault();
            AudioSettingsManager.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            LocalizationManager.ResetToDefault();
            AudioSettingsManager.ResetToDefaults();
        }

        [Test]
        public void LocalizationManager_DefaultsToVietnamese_AndSwitchesRuntimeWithEvent()
        {
            LocalizationManager.ResetToDefault();
            Assert.AreEqual(GameLanguage.Vietnamese, LocalizationManager.CurrentLanguage);
            Assert.AreEqual(GameLanguage.Vietnamese, BackendRestClient.DefaultLanguage);

            var events = new List<GameLanguage>();
            void Handler(GameLanguage lang) => events.Add(lang);
            LocalizationManager.LanguageChanged += Handler;

            try
            {
                LocalizationManager.SetLanguage(GameLanguage.English);
                Assert.AreEqual(GameLanguage.English, LocalizationManager.CurrentLanguage);
                Assert.AreEqual(GameLanguage.English, BackendRestClient.DefaultLanguage);
                Assert.AreEqual(1, events.Count);
                Assert.AreEqual(GameLanguage.English, events[0]);

                // Setting the same language again should not emit duplicate events
                LocalizationManager.SetLanguage(GameLanguage.English);
                Assert.AreEqual(1, events.Count);

                LocalizationManager.SetLanguage(GameLanguage.Vietnamese);
                Assert.AreEqual(GameLanguage.Vietnamese, LocalizationManager.CurrentLanguage);
                Assert.AreEqual(GameLanguage.Vietnamese, BackendRestClient.DefaultLanguage);
                Assert.AreEqual(2, events.Count);
                Assert.AreEqual(GameLanguage.Vietnamese, events[1]);
            }
            finally
            {
                LocalizationManager.LanguageChanged -= Handler;
            }
        }

        [Test]
        public void LocalizationTable_HasFullViAndEnKeyParity_AndVietnameseDiacritics()
        {
            var viKeys = LocalizationTable.GetAllKeys(GameLanguage.Vietnamese);
            var enKeys = LocalizationTable.GetAllKeys(GameLanguage.English);

            Assert.IsNotNull(viKeys);
            Assert.IsNotNull(enKeys);
            Assert.Greater(viKeys.Count, 80, "LocalizationTable must define comprehensive UI/catalog/error keys.");
            Assert.AreEqual(viKeys.Count, enKeys.Count, "VI and EN dictionaries must have identical key count.");

            var viSet = new HashSet<string>(viKeys, StringComparer.Ordinal);
            var enSet = new HashSet<string>(enKeys, StringComparer.Ordinal);
            Assert.IsTrue(viSet.SetEquals(enSet), "VI and EN dictionaries must contain the exact same key set.");

            foreach (var key in viKeys)
            {
                string viVal = LocalizationTable.Get(key, GameLanguage.Vietnamese);
                string enVal = LocalizationTable.Get(key, GameLanguage.English);
                Assert.IsFalse(string.IsNullOrWhiteSpace(viVal), $"Missing VI translation for key '{key}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(enVal), $"Missing EN translation for key '{key}'.");
            }

            // Verify authentic Vietnamese diacritics on key domain strings
            string viFishing = LocalizationTable.GetProfessionName(ProfessionType.Fishing, GameLanguage.Vietnamese);
            string viMining = LocalizationTable.GetProfessionName(ProfessionType.Mining, GameLanguage.Vietnamese);
            string viFarmPlot = LocalizationTable.GetStructureName(HomesteadStructureType.FarmPlot, GameLanguage.Vietnamese);
            string viForge = LocalizationTable.GetStructureName(HomesteadStructureType.Forge, GameLanguage.Vietnamese);
            string viVisitErr = LocalizationTable.GetErrorMessage("VISIT_DISABLED", GameLanguage.Vietnamese);

            Assert.AreEqual("Câu cá", viFishing);
            Assert.AreEqual("Khai khoáng", viMining);
            Assert.AreEqual("Ô đất trồng cây", viFarmPlot);
            Assert.AreEqual("Lò rèn", viForge);
            Assert.IsTrue(viVisitErr.Any(c => c > 127), "Vietnamese error message should contain Vietnamese diacritics.");
        }

        [Test]
        public void BeVietnamProOflFontsAndTmpSettings_SupportAllVietnameseDiacritics()
        {
            Assert.IsTrue(File.Exists(Path.GetFullPath("Assets/_Project/Fonts/OFL.txt")), "OFL license file must exist.");
            Assert.IsTrue(File.Exists(Path.GetFullPath("Assets/_Project/Fonts/BeVietnamPro-Regular.ttf")), "Regular TTF must exist.");
            Assert.IsTrue(File.Exists(Path.GetFullPath("Assets/_Project/Fonts/BeVietnamPro-Bold.ttf")), "Bold TTF must exist.");

            const string regularPath = "Assets/_Project/Fonts/BeVietnamPro-Regular SDF.asset";
            const string boldPath = "Assets/_Project/Fonts/BeVietnamPro-Bold SDF.asset";

            var regularSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(regularPath);
            var boldSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(boldPath);

            Assert.IsNotNull(regularSdf, "BeVietnamPro-Regular SDF.asset must exist.");
            Assert.IsNotNull(boldSdf, "BeVietnamPro-Bold SDF.asset must exist.");
            Assert.IsNotNull(regularSdf.material, "BeVietnamPro-Regular SDF must have persisted sub-asset material.");
            Assert.IsNotNull(boldSdf.material, "BeVietnamPro-Bold SDF must have persisted sub-asset material.");
            Assert.IsTrue(AssetDatabase.LoadAllAssetsAtPath(regularPath).Length >= 3,
                "Regular SDF asset must persist Material and Atlas Texture sub-assets.");
            Assert.IsTrue(AssetDatabase.LoadAllAssetsAtPath(boldPath).Length >= 3,
                "Bold SDF asset must persist Material and Atlas Texture sub-assets.");

            var settings = TMP_Settings.LoadDefaultSettings();
            Assert.IsNotNull(settings, "TMP Settings.asset must exist.");
            Assert.AreSame(regularSdf, TMP_Settings.defaultFontAsset,
                "TMP_Settings.defaultFontAsset must be BeVietnamPro-Regular SDF.");

            const string sample = "ĂăÂâĐđÊêÔôƠơƯư ỆệỰựỬử";
            Assert.IsTrue(
                regularSdf.HasCharacters(sample, out uint[] missingRegular, searchFallbacks: false, tryAddCharacter: false),
                $"Regular SDF missing Vietnamese characters: {(missingRegular == null ? 0 : missingRegular.Length)}");
            Assert.IsTrue(
                boldSdf.HasCharacters(sample, out uint[] missingBold, searchFallbacks: false, tryAddCharacter: false),
                $"Bold SDF missing Vietnamese characters: {(missingBold == null ? 0 : missingBold.Length)}");
        }

        [Test]
        public void AudioSettingsManager_DefaultsClampAndPersist()
        {
            AudioSettingsManager.ResetToDefaults();
            Assert.AreEqual(0.8f, AudioSettingsManager.MasterVolume, 0.001f);
            Assert.AreEqual(0.8f, AudioSettingsManager.SfxVolume, 0.001f);

            AudioSettingsManager.SetMasterVolume(1.5f);
            AudioSettingsManager.SetSfxVolume(-0.25f);
            Assert.AreEqual(1.0f, AudioSettingsManager.MasterVolume, 0.001f);
            Assert.AreEqual(0.0f, AudioSettingsManager.SfxVolume, 0.001f);

            AudioSettingsManager.SetMasterVolume(0.45f);
            AudioSettingsManager.SetSfxVolume(0.65f);
            Assert.AreEqual(0.45f, PlayerPrefs.GetFloat("af_master_volume"), 0.001f);
            Assert.AreEqual(0.65f, PlayerPrefs.GetFloat("af_sfx_volume"), 0.001f);
        }
    }
}
