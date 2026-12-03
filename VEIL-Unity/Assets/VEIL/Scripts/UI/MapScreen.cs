using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// World map overlay: a visual node graph of the authored VeilRoomGraph topology
    /// (connected rooms, discovery state, current location, boss markers) plus the
    /// legacy text list. Driven by GameManager.DiscoveredRegions and SceneFlow.
    /// </summary>
    public class MapScreen : MonoBehaviour
    {
        private static readonly string[] RegionIds =
        {
            "Prologue_LastLight",
            "Ch1_DrownedNave",
            "Ch2_CityThatForgot",
            "Ch3_HollowObservatory",
            "Ch4_MemorySea",
            "Ch5_ShatteredKingdom",
            "Ch6_HeartOfVeil",
            "Epilogue_WhatRemains",
        };

        private static readonly string[] RegionNames =
        {
            "PROLOGUE \u2014 Last Light",
            "I \u2014 Drowned Nave",
            "II \u2014 City That Forgot",
            "III \u2014 Hollow Observatory",
            "IV \u2014 Memory Sea",
            "V \u2014 Shattered Kingdom",
            "VI \u2014 Heart of the Veil",
            "EPILOGUE \u2014 What Remains",
        };

        private static readonly Color KnownColor = new Color(0.35f, 0.9f, 1f, 0.95f);
        private static readonly Color CurrentColor = new Color(1f, 0.75f, 0.3f, 1f);
        private static readonly Color UnknownColor = new Color(0.35f, 0.4f, 0.5f, 0.35f);
        private static readonly Color LineColor = new Color(0.3f, 0.6f, 0.75f, 0.6f);

        [SerializeField] private Text listLabel;

        private RectTransform _graphRoot;
        private readonly List<Image> _nodes = new List<Image>();
        private readonly List<Image> _lines = new List<Image>();
        private readonly List<Text> _labels = new List<Text>();

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            RefreshText();
            RefreshGraph();
        }

        private void RefreshText()
        {
            if (listLabel == null) return;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("THE VEIL \u2014 WORLD MAP");
            sb.AppendLine();

            string current = Core.GameManager.Instance != null
                ? Core.GameManager.Instance.SceneFlow.CurrentSceneName
                : "";

            for (int i = 0; i < RegionIds.Length; i++)
            {
                bool known = Core.GameManager.DiscoveredRegions.Contains(RegionIds[i]);
                bool here = RegionIds[i] == current;
                if (known)
                {
                    sb.AppendLine(here ? $"\u25b6 {RegionNames[i]}  (you are here)" : $"\u25cf {RegionNames[i]}");
                }
                else
                {
                    sb.AppendLine("?  Undiscovered");
                }
            }

            listLabel.text = sb.ToString();
        }

        private void OnNodeClicked(string roomId)
        {
            var check = Progression.VeilFastTravel.Check(roomId);
            if (check == Progression.FastTravelCheck.Ok && Progression.VeilFastTravel.TryTravel(roomId))
            {
                Audio.VeilAudioManager.Play("ui_back");
                Refresh();
            }
            else
            {
                Audio.VeilAudioManager.Play("ui_hover");
            }
        }

        private void RefreshGraph()
        {
            if (listLabel == null) return;
            EnsureGraphBuilt();
            string current = Core.GameManager.Instance != null
                ? Core.GameManager.Instance.SceneFlow.CurrentSceneName
                : "";

            for (int i = 0; i < RegionIds.Length && i < _nodes.Count; i++)
            {
                bool known = Core.GameManager.DiscoveredRegions.Contains(RegionIds[i]);
                bool here = RegionIds[i] == current;
                _nodes[i].color = here ? CurrentColor : known ? KnownColor : UnknownColor;
                if (i < _labels.Count && _labels[i] != null)
                    _labels[i].text = known ? ShortName(RegionNames[i]) : "?";
            }
        }

        private static string ShortName(string name)
        {
            int dash = name.IndexOf('\u2014');
            return dash > 0 ? name.Substring(0, dash).Trim() : name;
        }

        private void EnsureGraphBuilt()
        {
            if (_graphRoot != null) return;

            Canvas canvas = listLabel.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var rootGo = new GameObject("RoomGraph", typeof(RectTransform));
            _graphRoot = rootGo.GetComponent<RectTransform>();
            _graphRoot.SetParent(canvas.transform, false);
            _graphRoot.anchorMin = new Vector2(0.5f, 1f);
            _graphRoot.anchorMax = new Vector2(0.5f, 1f);
            _graphRoot.pivot = new Vector2(0.5f, 1f);
            _graphRoot.anchoredPosition = new Vector2(0f, -260f);
            _graphRoot.sizeDelta = new Vector2(640f, 90f);

            int count = RegionIds.Length;
            float spacing = 620f / (count - 1);
            var nodeFont = listLabel.font;

            for (int i = 0; i < count; i++)
            {
                float x = -310f + spacing * i;

                var nodeGo = new GameObject($"Room_{RegionIds[i]}", typeof(RectTransform), typeof(Image));
                var nodeRect = nodeGo.GetComponent<RectTransform>();
                nodeRect.SetParent(_graphRoot, false);
                nodeRect.sizeDelta = new Vector2(30f, 30f);
                nodeRect.anchoredPosition = new Vector2(x, 0f);
                var nodeImage = nodeGo.GetComponent<Image>();
                _nodes.Add(nodeImage);

                var button = nodeGo.AddComponent<Button>();
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.fadeDuration = 0.1f;
                button.colors = colors;
                string roomId = RegionIds[i];
                button.onClick.AddListener(() => OnNodeClicked(roomId));

                var labelGo = new GameObject($"Label_{RegionIds[i]}", typeof(RectTransform), typeof(Text));
                var labelRect = labelGo.GetComponent<RectTransform>();
                labelRect.SetParent(nodeRect, false);
                labelRect.sizeDelta = new Vector2(70f, 22f);
                labelRect.anchoredPosition = new Vector2(0f, -24f);
                var label = labelGo.GetComponent<Text>();
                label.font = nodeFont;
                label.fontSize = 13;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = new Color(0.85f, 0.92f, 1f, 0.9f);
                label.raycastTarget = false;
                _labels.Add(label);

                if (i > 0)
                {
                    var lineGo = new GameObject($"Link_{i}", typeof(RectTransform), typeof(Image));
                    var lineRect = lineGo.GetComponent<RectTransform>();
                    lineRect.SetParent(_graphRoot, false);
                    lineRect.sizeDelta = new Vector2(spacing - 30f, 3f);
                    lineRect.anchoredPosition = new Vector2(x - spacing * 0.5f, 0f);
                    var lineImage = lineGo.GetComponent<Image>();
                    lineImage.color = LineColor;
                    lineImage.raycastTarget = false;
                    _lines.Add(lineImage);
                }
            }
        }
    }
}
