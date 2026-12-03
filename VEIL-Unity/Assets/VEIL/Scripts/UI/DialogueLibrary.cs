using System.Collections.Generic;
using UnityEngine;

namespace VEIL.UI
{
    /// <summary>
    /// Loads region dialogue from Resources/dialogue.json and hands localized,
    /// RTL-aware lines to the DialogueUI. Line selection is per region id.
    /// </summary>
    public static class DialogueLibrary
    {
        public static List<DialogueLine> Load(string regionId)
        {
            var lines = new List<DialogueLine>();
            var text = Resources.Load<TextAsset>("dialogue");
            if (text == null || string.IsNullOrEmpty(regionId))
            {
                if (text == null) Debug.LogError("DialogueLibrary: Resources/dialogue.json missing.");
                return lines;
            }

            var root = VEIL.Localization.MiniJson.Parse(text.text) as Dictionary<string, object>;
            if (root == null || !root.TryGetValue(regionId, out var rawRegion)) return lines;
            if (!(rawRegion is List<object> entries)) return lines;

            bool arabic = VEIL.Localization.LocalizationManager.Instance.IsRtl;
            foreach (var entry in entries)
            {
                if (!(entry is Dictionary<string, object> map)) continue;
                string speaker = map.TryGetValue("speaker", out var s) ? s as string : "";
                string body = null;
                if (arabic && map.TryGetValue("ar", out var ar)) body = ar as string;
                if (string.IsNullOrEmpty(body) && map.TryGetValue("en", out var en)) body = en as string;
                if (!string.IsNullOrEmpty(body)) lines.Add(new DialogueLine(speaker, body));
            }
            return lines;
        }
    }
}
