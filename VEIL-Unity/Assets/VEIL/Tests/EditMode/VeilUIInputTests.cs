using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VEIL.Tests
{
    /// <summary>
    /// UI input-chain regression tests: after the v5 incident where Bootstrap
    /// shipped without an EventSystem (all Android buttons were dead while the
    /// menu rendered fine), these tests pin the whole input chain:
    /// Bootstrap must contain an active EventSystem with StandaloneInputModule,
    /// every Canvas in every built scene must have a GraphicRaycaster, and the
    /// TitleScreen's serialized button references must all be assigned.
    /// </summary>
    public class VeilUIInputTests
    {
        private const string SceneDir = "Assets/VEIL/Scenes";

        private static readonly string[] SceneNames =
        {
            "Bootstrap",
            "Prologue_LastLight",
            "Ch1_DrownedNave",
            "Ch2_CityThatForgot",
            "Ch3_HollowObservatory",
            "Ch4_MemorySea",
            "Ch5_ShatteredKingdom",
            "Ch6_HeartOfVeil",
            "Epilogue_WhatRemains",
        };

        [Test]
        public void Bootstrap_ContainsActiveEventSystemWithStandaloneInputModule()
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/Bootstrap.unity", OpenSceneMode.Single);
            var systems = Object.FindObjectsOfType<EventSystem>(true);
            Assert.IsTrue(systems.Length > 0, "Bootstrap scene has NO EventSystem — every UI button in the game would be dead on device");

            var active = systems.FirstOrDefault(s => s.gameObject.activeInHierarchy && s.enabled);
            Assert.IsNotNull(active, "Bootstrap EventSystem exists but is inactive or disabled");

            var module = active.GetComponent<StandaloneInputModule>();
            Assert.IsNotNull(module, "Bootstrap EventSystem has no StandaloneInputModule (project uses the legacy Input Manager)");
            Assert.IsTrue(module.enabled, "StandaloneInputModule is disabled");
        }

        [Test]
        public void EverySceneCanvas_HasGraphicRaycaster()
        {
            foreach (var name in SceneNames)
            {
                var path = $"{SceneDir}/{name}.unity";
                if (!System.IO.File.Exists(path))
                    continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var canvases = Object.FindObjectsOfType<Canvas>(true);
                foreach (var canvas in canvases)
                {
                    if (!canvas.gameObject.activeInHierarchy)
                        continue;
                    var raycaster = canvas.GetComponent<GraphicRaycaster>();
                    Assert.IsNotNull(raycaster,
                        $"[{name}] Canvas '{canvas.name}' has no GraphicRaycaster — its buttons can never receive clicks");
                }
            }
        }

        [Test]
        public void TitleScreen_SerializedButtonReferences_AllAssigned()
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/Bootstrap.unity", OpenSceneMode.Single);
            var title = Object.FindObjectsOfType<VEIL.UI.TitleScreen>(true).FirstOrDefault();
            Assert.IsNotNull(title, "Bootstrap scene has no TitleScreen component");

            var so = new SerializedObject(title);
            foreach (var field in new[] { "newGameButton", "continueButton", "ngPlusButton", "hostButton", "joinButton", "languageButton", "quitButton" })
            {
                var prop = so.FindProperty(field);
                Assert.IsNotNull(prop, $"TitleScreen is missing serialized field {field}");
                Assert.IsTrue(prop.objectReferenceValue != null,
                    $"TitleScreen.{field} is unassigned in Bootstrap — its OnClick wiring silently no-ops and the button looks dead");
            }
        }

        [Test]
        public void BootstrapButtons_AreInteractable_OrDeliberatelyDisabled()
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/Bootstrap.unity", OpenSceneMode.Single);
            var buttons = Object.FindObjectsOfType<Button>(true);
            Assert.IsTrue(buttons.Length >= 8, $"Bootstrap expected at least 8 menu buttons, found {buttons.Length}");
            foreach (var button in buttons)
            {
                if (!button.gameObject.activeInHierarchy)
                    continue;
                Assert.IsTrue(button.enabled || button.interactable == false,
                    $"[{button.name}] Button component is disabled while object is active — dead button");
            }
        }
    }
}
