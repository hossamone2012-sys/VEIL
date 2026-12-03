using UnityEngine;

namespace VEIL.Progression
{
    /// <summary>Small JsonUtility wrapper with safe failure semantics for meta saves.</summary>
    public static class JsonCodec
    {
        public static string ToJson<T>(T obj) => JsonUtility.ToJson(obj);

        public static T FromJson<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch { return null; }
        }
    }
}
