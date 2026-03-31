using System;
using System.Collections.Generic;
using UnityEngine;

namespace AR.TattooPreview
{
    [Serializable]
    public class TattooData
    {
        public string id;
        public string texturePath;
        public float colorR;
        public float colorG;
        public float colorB;
        public float colorA;
        public long timestamp;

        public TattooData(Texture2D texture, Color color)
        {
            id = Guid.NewGuid().ToString();
            colorR = color.r;
            colorG = color.g;
            colorB = color.b;
            colorA = color.a;
            timestamp = DateTime.Now.Ticks;
        }

        public Color GetColor()
        {
            return new Color(colorR, colorG, colorB, colorA);
        }
    }

    public static class TattooDataManager
    {
        private const int MAX_RECENT_TATTOOS = 10;
        private const string FAVORITES_KEY = "Ephery_FavoriteTattoos";

        public static Texture2D SelectedTattooTexture { get; set; }
        public static Color SelectedTattooColor { get; set; } = Color.white;
        public static List<TattooData> RecentTattoos { get; private set; } = new List<TattooData>();
        public static List<string> FavoriteTattooPaths { get; private set; } = new List<string>();

        public static event Action OnDataChanged;

        static TattooDataManager()
        {
            LoadFavorites();
            LoadRecentTattoos();
        }

        public static void SetSelectedTattoo(Texture2D texture, Color color)
        {
            SelectedTattooTexture = texture;
            SelectedTattooColor = color;
            OnDataChanged?.Invoke();
        }

        public static void AddToRecent(Texture2D texture, Color color)
        {
            if (texture == null) return;

            TattooData newData = new TattooData(texture, color);
            RecentTattoos.Insert(0, newData);

            while (RecentTattoos.Count > MAX_RECENT_TATTOOS)
            {
                RecentTattoos.RemoveAt(RecentTattoos.Count - 1);
            }

            SaveRecentTattoos();
        }

        public static void AddToFavorites(string path)
        {
            if (string.IsNullOrEmpty(path) || FavoriteTattooPaths.Contains(path))
                return;

            FavoriteTattooPaths.Add(path);
            SaveFavorites();
        }

        public static void RemoveFromFavorites(string path)
        {
            if (FavoriteTattooPaths.Remove(path))
            {
                SaveFavorites();
            }
        }

        public static bool IsFavorite(string path)
        {
            return FavoriteTattooPaths.Contains(path);
        }

        public static void SaveFavorites()
        {
            string json = JsonUtility.ToJson(new StringListWrapper { items = FavoriteTattooPaths });
            PlayerPrefs.SetString(FAVORITES_KEY, json);
            PlayerPrefs.Save();
        }

        private static void LoadFavorites()
        {
            if (PlayerPrefs.HasKey(FAVORITES_KEY))
            {
                string json = PlayerPrefs.GetString(FAVORITES_KEY);
                StringListWrapper wrapper = JsonUtility.FromJson<StringListWrapper>(json);
                FavoriteTattooPaths = wrapper?.items ?? new List<string>();
            }
        }

        private static void SaveRecentTattoos()
        {
            string json = JsonUtility.ToJson(new TattooDataListWrapper { tattoos = RecentTattoos });
            PlayerPrefs.SetString("Ephery_RecentTattoos", json);
            PlayerPrefs.Save();
        }

        private static void LoadRecentTattoos()
        {
            if (PlayerPrefs.HasKey("Ephery_RecentTattoos"))
            {
                string json = PlayerPrefs.GetString("Ephery_RecentTattoos");
                TattooDataListWrapper wrapper = JsonUtility.FromJson<TattooDataListWrapper>(json);
                RecentTattoos = wrapper?.tattoos ?? new List<TattooData>();
            }
        }

        public static void ClearSelection()
        {
            SelectedTattooTexture = null;
            SelectedTattooColor = Color.white;
            OnDataChanged?.Invoke();
        }

        public static void ClearAll()
        {
            ClearSelection();
            RecentTattoos.Clear();
            SaveRecentTattoos();
        }

        [Serializable]
        private class StringListWrapper
        {
            public List<string> items;
        }

        [Serializable]
        private class TattooDataListWrapper
        {
            public List<TattooData> tattoos;
        }
    }
}
