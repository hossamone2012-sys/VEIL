using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace VEIL.Tests
{
    /// <summary>Validates the dialogue table and the input touch-injection contract.</summary>
    public class DialogueAndInputTests
    {
        private const string DialoguePath = "Assets/VEIL/Data/Resources/dialogue.json";
        private const string I18nPath = "Assets/VEIL/Data/Resources/i18n/strings.json";

        private static readonly string[] Regions =
        {
            "Prologue_LastLight", "Ch1_DrownedNave", "Ch2_CityThatForgot",
            "Ch3_HollowObservatory", "Ch4_MemorySea", "Ch5_ShatteredKingdom",
            "Ch6_HeartOfVeil", "Epilogue_WhatRemains"
        };

        [Test]
        public void DialogueTable_CoversEveryRegion_WithBilingualLines()
        {
            var text = System.IO.File.ReadAllText(DialoguePath);
            var root = MiniJsonParse(text) as Dictionary<string, object>;
            Assert.IsNotNull(root, "dialogue.json must parse to an object");

            foreach (var region in Regions)
            {
                Assert.IsTrue(root.ContainsKey(region), $"dialogue.json missing region {region}");
                Assert.IsTrue(root[region] is List<object> { Count: >= 4 }, $"{region} needs >= 4 lines");
                foreach (var entry in (List<object>)root[region])
                {
                    var map = entry as Dictionary<string, object>;
                    Assert.IsNotNull(map);
                    Assert.IsTrue(map.ContainsKey("speaker"), "line needs a speaker");
                    Assert.IsFalse(string.IsNullOrEmpty(map["speaker"] as string));
                    Assert.IsTrue(map.ContainsKey("en") && !string.IsNullOrEmpty(map["en"] as string),
                        "line needs English text");
                    Assert.IsTrue(map.ContainsKey("ar") && !string.IsNullOrEmpty(map["ar"] as string),
                        "line needs Arabic text");
                }
            }
        }

        [Test]
        public void I18nTable_ParsesAndHasMenuKeys()
        {
            var text = System.IO.File.ReadAllText(I18nPath);
            var root = MiniJsonParse(text) as Dictionary<string, object>;
            Assert.IsNotNull(root);
            Assert.IsTrue(root.ContainsKey("menu.title"));
            Assert.IsTrue(root.ContainsKey("menu.newgame"));
        }

        [Test]
        public void TouchInjection_DoesNotThrowBeforeInitialize()
        {
            Assert.DoesNotThrow(() =>
            {
                VEIL.Input.VeilInput.EnableTouchInjection();
                VEIL.Input.VeilInput.PushTouchPress("jump");
                VEIL.Input.VeilInput.PushTouchFrame(new Vector2(1f, 0f), true);
            });
        }

        private static object MiniJsonParse(string json)
        {
            var method = typeof(VEIL.Localization.LocalizationManager).Assembly
                .GetType("VEIL.Localization.MiniJson")
                .GetMethod("Parse");
            Assert.IsNotNull(method, "MiniJson.Parse must exist");
            return method.Invoke(null, new object[] { json });
        }
    }
}
