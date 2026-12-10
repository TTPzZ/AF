using System;
using AF.Client.Network;
using AF.Shared.Enums;
using AF.Shared.Localization;
using UnityEngine;

namespace AF.Client.Core
{
    public static class LocalizationManager
    {
        private const string LanguagePrefKey = "af_language";
        private static bool _initialized;
        private static GameLanguage _currentLanguage = GameLanguage.Vietnamese;

        public static event Action<GameLanguage> LanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            int saved = PlayerPrefs.GetInt(LanguagePrefKey, (int)GameLanguage.Vietnamese);
            _currentLanguage = Enum.IsDefined(typeof(GameLanguage), saved)
                ? (GameLanguage)saved
                : GameLanguage.Vietnamese;
            BackendRestClient.DefaultLanguage = _currentLanguage;
        }

        public static void SetLanguage(GameLanguage lang)
        {
            EnsureInitialized();
            if (!Enum.IsDefined(typeof(GameLanguage), lang))
            {
                lang = GameLanguage.Vietnamese;
            }

            bool changed = _currentLanguage != lang;
            _currentLanguage = lang;
            BackendRestClient.DefaultLanguage = lang;

            PlayerPrefs.SetInt(LanguagePrefKey, (int)lang);
            PlayerPrefs.Save();

            if (changed)
            {
                LanguageChanged?.Invoke(lang);
            }
        }

        public static void ResetToDefault()
        {
            _initialized = true;
            bool changed = _currentLanguage != GameLanguage.Vietnamese;
            _currentLanguage = GameLanguage.Vietnamese;
            BackendRestClient.DefaultLanguage = GameLanguage.Vietnamese;

            PlayerPrefs.DeleteKey(LanguagePrefKey);
            PlayerPrefs.Save();

            if (changed)
            {
                LanguageChanged?.Invoke(GameLanguage.Vietnamese);
            }
        }

        public static string Get(string key)
        {
            return LocalizationTable.Get(key, CurrentLanguage);
        }

        public static string Format(string key, params object[] args)
        {
            return LocalizationTable.Format(key, CurrentLanguage, args);
        }

        public static string GetItemName(string itemId)
        {
            return LocalizationTable.GetItemName(itemId, CurrentLanguage);
        }

        public static string GetRecipeName(string recipeId)
        {
            return LocalizationTable.GetRecipeName(recipeId, CurrentLanguage);
        }

        public static string GetProfessionName(ProfessionType profession)
        {
            return LocalizationTable.GetProfessionName(profession, CurrentLanguage);
        }

        public static string GetQualityName(QualityTier quality)
        {
            return LocalizationTable.GetQualityName(quality, CurrentLanguage);
        }

        public static string GetStructureName(HomesteadStructureType structureType)
        {
            return LocalizationTable.GetStructureName(structureType, CurrentLanguage);
        }

        public static string GetSkinName(string skinId)
        {
            return LocalizationTable.GetSkinName(skinId, CurrentLanguage);
        }

        public static string GetSkinDescription(string skinId)
        {
            return LocalizationTable.GetSkinDescription(skinId, CurrentLanguage);
        }

        public static string FormatMutationLabel(CropMutationFlags flags)
        {
            return LocalizationTable.FormatMutationLabel(flags, CurrentLanguage);
        }

        public static string GetWeaponArchetypeName(WeaponArchetype archetype)
        {
            return LocalizationTable.GetWeaponArchetypeName(archetype, CurrentLanguage);
        }

        public static string GetErrorMessage(string code, string fallback = "")
        {
            return LocalizationTable.GetErrorMessage(code, CurrentLanguage, fallback);
        }
    }
}
