using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Journal overlay: story/memory records, room discovery and shard status.
    /// Canvas and layout are created entirely in code so it works from any scene;
    /// opened with the J button or the pause-menu JOURNAL entry.
    /// </summary>
    public class JournalScreen : MonoBehaviour
    {
        private static JournalScreen _instance;
        private Text _body;
        private GameObject _panel;

        public static JournalScreen EnsureExists()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("JournalScreen");
            return go.AddComponent<JournalScreen>();
        }

        public static void Toggle()
        {
            var screen = EnsureExists();
            if (screen._panel == null) screen.Build();
            bool show = !screen._panel.activeSelf;
            screen._panel.SetActive(show);
            if (show) screen.Refresh();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
            _panel.SetActive(false);
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.J)) Toggle();
        }

        private void Build()
        {
            var canvasGo = new GameObject("JournalCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            canvasGo.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);

            _panel = new GameObject("JournalPanel", typeof(Image));
            _panel.transform.SetParent(canvasGo.transform, false);
            var panelRect = _panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            _panel.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.05f, 0.96f);

            var titleGo = new GameObject("Title", typeof(Text));
            titleGo.transform.SetParent(_panel.transform, false);
            var title = titleGo.GetComponent<Text>();
            title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontSize = 42;
            title.alignment = TextAnchor.UpperCenter;
            title.color = new Color(0.95f, 0.92f, 0.8f);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1600, 70));
            title.text = "THE VEIL \u2014 JOURNAL";

            var bodyGo = new GameObject("Body", typeof(Text));
            bodyGo.transform.SetParent(_panel.transform, false);
            _body = bodyGo.GetComponent<Text>();
            _body.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _body.fontSize = 24;
            _body.alignment = TextAnchor.UpperLeft;
            _body.color = new Color(0.75f, 0.85f, 0.95f);
            SetRect(_body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(1500, 780));
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        public void Refresh()
        {
            if (_body == null) return;
            var sb = new System.Text.StringBuilder();
            var gm = Core.GameManager.Instance;

            sb.AppendLine("MEMORIES");
            sb.AppendLine();
            var records = Core.VeilJournal.All;
            if (records.Count == 0) sb.AppendLine("(the veil keeps its silence \u2014 nothing recorded yet)");
            else
                foreach (var entry in records)
                {
                    int sep = entry.IndexOf('|');
                    sb.AppendLine(sep > 0 ? entry.Substring(sep + 1) : entry);
                }

            sb.AppendLine();
            sb.AppendLine("QUESTS");
            sb.AppendLine();
            var quests = Progression.VeilQuestLog.ActiveQuests;
            var doneQuests = Progression.VeilQuestLog.CompletedQuests;
            if (quests.Count == 0 && doneQuests.Count == 0)
                sb.AppendLine("(the path ahead is unspoken)");
            else
            {
                foreach (var id in quests)
                {
                    var def = Progression.VeilQuestLog.Get(id);
                    if (def == null) continue;
                    sb.AppendLine($"\u25b8 {def.Title}" + (def.IsMain ? "" : " (optional)"));
                    sb.AppendLine("   " + def.Description);
                }
                foreach (var id in doneQuests)
                {
                    var def = Progression.VeilQuestLog.Get(id);
                    if (def == null) continue;
                    sb.AppendLine($"\u2713 {def.Title} \u2014 completed");
                }
            }

            sb.AppendLine();
            sb.AppendLine("DISCOVERED REGIONS");
            sb.AppendLine();
            sb.AppendLine(Core.GameManager.DiscoveredRegions.Count == 0
                ? "(none)"
                : string.Join(", ", new System.Collections.Generic.List<string>(Core.GameManager.DiscoveredRegions).ToArray()));

            if (gm != null)
            {
                sb.AppendLine();
                sb.AppendLine($"ECHO SHARDS: {gm.EchoShards} / 3");
            }

            _body.text = sb.ToString();
        }
    }
}
