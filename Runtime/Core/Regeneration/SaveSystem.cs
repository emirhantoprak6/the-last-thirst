using System;
using System.IO;
using UnityEngine;

namespace Velum.Core
{
    [Serializable]
    public class SaveData
    {
        public int version;
        public int checkpointId;
        public bool glideUnlocked;
        public int[] flags = new int[0];
        public int[] kinds = new int[0];

        public int sparks = -1;

        public string[] passedBrains = new string[0];

        public string[] burnedBrains = new string[0];

        public int takilmaKureVerilen;

        public bool takilmaNotuGosterildi;
        public int ipucuMaskesi;
    }

    public static class SaveSystem
    {
        public const int Version = 2;
        public const string FileName = "velum_save.json";

        private const string EditorFileName = "velum_save_editor.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, Application.isEditor ? EditorFileName : FileName);

        public static bool HasValidSave => TryRead(DefaultPath, out SaveData d) && d.checkpointId != 0;

        public static bool TryWrite(SaveData data, string path)
        {
            if (data == null || string.IsNullOrEmpty(path)) return false;
            string tmp = path + ".tmp";
            try
            {
                data.version = Version;
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tmp, path, null);
                    }
                    catch (Exception)
                    {
                        File.Copy(tmp, path, true);
                        File.Delete(tmp);
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Kayıt yazılamadı ({path}): {e.Message}");
                return false;
            }
        }

        public static bool TryRead(string path, out SaveData data)
        {
            data = null;
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;
                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.version != Version) return false;
                if (parsed.flags == null) parsed.flags = new int[0];
                if (parsed.kinds == null) parsed.kinds = new int[0];
                if (parsed.passedBrains == null) parsed.passedBrains = new string[0];
                if (parsed.burnedBrains == null) parsed.burnedBrains = new string[0];
                data = parsed;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Kayıt okunamadı, yeni oyun başlıyor ({path}): {e.Message}");
                return false;
            }
        }

        public static void Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Kayıt silinemedi ({path}): {e.Message}");
            }
        }
    }
}
