using System;
using System.Collections.Generic;
using UnityEngine;

namespace SweetSpot.View
{
    /// <summary>Kalıcı ayar deposu (yalnız açık/kapalı bayraklar). Oyun PlayerPrefs kullanır; testler bellek içi depoyu kullanır.</summary>
    public interface IPreferenceStore
    {
        bool GetBool(string key, bool fallback);

        void SetBool(string key, bool value);
    }

    /// <summary>
    /// PlayerPrefs üstünde depo. Erişim hatası (izin, bozuk kayıt, platform kısıtı) oyunu durdurmaz: okuma varsayılanı döner, yazma sessizce
    /// atlanır; bu durumda ayar yalnız bu oturumda geçerli kalır.
    /// </summary>
    public sealed class PlayerPrefsStore : IPreferenceStore
    {
        public bool GetBool(string key, bool fallback)
        {
            try
            {
                return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) != 0 : fallback;
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        public void SetBool(string key, bool value)
        {
            try
            {
                PlayerPrefs.SetInt(key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Kaydedilemedi: ayar bu oturumda geçerli kalır.
            }
        }
    }

    /// <summary>Bellek içi depo: testler ve PlayerPrefs'e dokunmaması gereken her kurulum (GameConfig varsayılanı).</summary>
    public sealed class MemoryPreferenceStore : IPreferenceStore
    {
        private readonly Dictionary<string, bool> values = new Dictionary<string, bool>(StringComparer.Ordinal);

        public bool GetBool(string key, bool fallback)
        {
            bool value;
            return values.TryGetValue(key, out value) ? value : fallback;
        }

        public void SetBool(string key, bool value)
        {
            values[key] = value;
        }

        public bool Has(string key)
        {
            return values.ContainsKey(key);
        }
    }

    /// <summary>Oyunun kalıcı ayarları: anahtar adları tek yerde.</summary>
    public static class PreferenceKeys
    {
        public const string ReducedMotion = "SweetSpot.ReducedMotion";
        public const string DarkTheme = "SweetSpot.DarkTheme";
        public const string TutorialSeen = "SweetSpot.TutorialSeen";
    }
}
