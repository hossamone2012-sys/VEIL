using System;
using System.IO;
using UnityEngine;

namespace VEIL.Save
{
    /// <summary>
    /// Versioned JSON save system with .bak rotation, schema validation and safe recovery.
    /// Pure file logic lives in SaveCodec so it is unit-testable without a scene.
    /// </summary>
    public class SaveSystem
    {
        public const int CurrentSchema = 1;

        private readonly string _fileName;
        private readonly int _schema;
        private string FullPath => Path.Combine(Application.persistentDataPath, _fileName);
        private string BackupPath => FullPath + ".bak";

        public bool IsLoading { get; private set; }
        public event Action Saved;

        public SaveSystem(string fileName, int schema)
        {
            _fileName = fileName;
            _schema = schema;
        }

        public bool Save(SaveData data)
        {
            if (data == null) return false;
            data.schema = _schema;
            try
            {
                if (File.Exists(FullPath))
                {
                    File.Copy(FullPath, BackupPath, true);
                }
                string json = SaveCodec.Encode(data);
                File.WriteAllText(FullPath, json);
                Saved?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSystem: save failed — {e.Message}");
                return false;
            }
        }

        public SaveData Load()
        {
            IsLoading = true;
            try
            {
                var data = LoadFile(FullPath);
                if (data == null) data = LoadFile(BackupPath);
                return data;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private SaveData LoadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = SaveCodec.Decode(File.ReadAllText(path));
                if (data == null)
                {
                    Debug.LogWarning($"SaveSystem: invalid save at {path}, ignored.");
                    return null;
                }
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSystem: load failed — {e.Message}");
                return null;
            }
        }

        public bool HasSave()
        {
            return TryHasSave(FullPath) || TryHasSave(BackupPath);
        }

        private bool TryHasSave(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                return SaveCodec.Decode(File.ReadAllText(path)) != null;
            }
            catch { return false; }
        }

        public void Delete()
        {
            TryDelete(FullPath);
            TryDelete(BackupPath);
        }

        private void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception e) { Debug.LogWarning($"SaveSystem: delete failed — {e.Message}"); }
        }
    }
}
