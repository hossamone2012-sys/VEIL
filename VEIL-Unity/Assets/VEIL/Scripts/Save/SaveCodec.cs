using System;
using UnityEngine;

namespace VEIL.Save
{
    /// <summary>Pure JSON encode/decode + validation. Unit-testable without Unity runtime.</summary>
    public static class SaveCodec
    {
        public static string Encode(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return JsonUtility.ToJson(data, prettyPrint: false);
        }

        public static SaveData Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                return Validate(data) ? data : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static bool Validate(SaveData data)
        {
            if (data == null) return false;
            if (data.schema < 1 || data.schema > SaveSystem.CurrentSchema) return false;
            if (string.IsNullOrEmpty(data.sceneName)) return false;
            if (float.IsNaN(data.checkpointX) || float.IsNaN(data.checkpointY)) return false;
            if (data.echoShards < 0 || data.echoShards > 999) return false;
            return true;
        }
    }
}
