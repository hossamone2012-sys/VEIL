using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// World map overlay: lists every campaign region, revealing discovered ones.
    /// Driven by GameManager.DiscoveredRegions.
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
            "PROLOGUE — Last Light",
            "I — Drowned Nave",
            "II — City That Forgot",
            "III — Hollow Observatory",
            "IV — Memory Sea",
            "V — Shattered Kingdom",
            "VI — Heart of the Veil",
            "EPILOGUE — What Remains",
        };

        [SerializeField] private Text listLabel;

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            if (listLabel == null) return;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("THE VEIL — WORLD MAP");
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
    }
}
