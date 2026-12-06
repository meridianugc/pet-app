using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Every "first" in the pet's life. Each one takes a photo the moment it happens
    /// and is saved with the date into the scrapbook.
    [Serializable]
    public class FirstEntry
    {
        public string id;
        public string title;
        public string date;
        public string photo;
    }

    [Serializable]
    public class Scrapbook
    {
        public List<FirstEntry> entries = new List<FirstEntry>();
        public bool Has(string id) => entries.Exists(e => e.id == id);
    }

    public static class FirstsCatalog
    {
        public const string Smile = "first_smile";
        public const string Giggle = "first_giggle";
        public const string Sleep = "first_night";

        public static string Title(string id)
        {
            switch (id)
            {
                case Smile: return "First smile";
                case Giggle: return "First giggle";
                case Sleep: return "First full night of sleep";
                default: return id;
            }
        }
    }

    public class Firsts : MonoBehaviour
    {
        public Scrapbook Book { get; private set; } = new Scrapbook();
        public event Action<FirstEntry> Celebrated;

        string Folder => Path.Combine(Application.persistentDataPath, "Scrapbook");
        string BookPath => Path.Combine(Folder, "scrapbook.json");

        public static Firsts Build(Transform parent)
        {
            var go = new GameObject("Firsts");
            go.transform.SetParent(parent, false);
            var firsts = go.AddComponent<Firsts>();
            firsts.Load();
            return firsts;
        }

        void Load()
        {
            try
            {
                if (File.Exists(BookPath)) Book = JsonUtility.FromJson<Scrapbook>(File.ReadAllText(BookPath)) ?? new Scrapbook();
            }
            catch (Exception error)
            {
                Debug.LogWarning("Scrapbook could not be read: " + error.Message);
                Book = new Scrapbook();
            }
        }

        /// Marks a first as reached. Does nothing if it already happened.
        public bool Reach(string id)
        {
            if (Book.Has(id)) return false;
            var entry = new FirstEntry
            {
                id = id,
                title = FirstsCatalog.Title(id),
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                photo = id + ".png"
            };
            Book.entries.Add(entry);
            StartCoroutine(Snap(entry));
            return true;
        }

        IEnumerator Snap(FirstEntry entry)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                Directory.CreateDirectory(Folder);
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(Folder, entry.photo), shot.EncodeToPNG());
                Destroy(shot);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Scrapbook photo failed: " + error.Message);
            }
            Save();
            Celebrated?.Invoke(entry);
            NativeBridge.Send("first", JsonUtility.ToJson(entry));
        }

        void Save()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(BookPath, JsonUtility.ToJson(Book, true));
        }
    }
}
