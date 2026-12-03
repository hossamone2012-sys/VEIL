using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VEIL.Audio;
using VEIL.World;

namespace VEIL.Tests
{
    /// <summary>
    /// Runtime integration checks for the central audio architecture and room graph.
    /// Runs in batchmode: AudioSource.Play is a silent no-op without an audio device,
    /// so these tests verify object wiring, registry contents and state transitions —
    /// NOT audible playback.
    /// </summary>
    public class AudioRuntimePlayModeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            VeilAudioManager.EnsureExists();
            VeilMusicDirector.EnsureExists();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (VeilAudioManager.Instance != null) Object.Destroy(VeilAudioManager.Instance.gameObject);
            if (VeilMusicDirector.Instance != null) Object.Destroy(VeilMusicDirector.Instance.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AudioManager_BuildsRegistryFromResources()
        {
            yield return null;
            Assert.IsNotNull(VeilAudioManager.Instance);
            Assert.IsTrue(VeilAudioManager.Instance.HasEvent("jump"), "sfx_jump.wav missing from registry");
            Assert.IsTrue(VeilAudioManager.Instance.HasEvent("step_stone"), "footstep variants missing from registry");
            Assert.IsTrue(VeilAudioManager.Instance.HasEvent("music_nave"), "region music missing from registry");
            Assert.IsTrue(VeilAudioManager.Instance.HasEvent("amb_nave"), "region ambience missing from registry");
            Assert.IsTrue(VeilAudioManager.Instance.HasEvent("boss_roar"), "boss roar missing from registry");
            Assert.IsFalse(VeilAudioManager.Instance.HasEvent("definitely_not_a_sound"));
        }

        [UnityTest]
        public IEnumerator AudioManager_PlayDoesNotThrow()
        {
            yield return null;
            Assert.DoesNotThrow(() => VeilAudioManager.Play("jump"));
            Assert.DoesNotThrow(() => VeilAudioManager.Play("step_stone", new Vector3(1f, 2f, 0f)));
            Assert.DoesNotThrow(() => VeilAudioManager.PlaySequential("step_wet"));
            Assert.DoesNotThrow(() => VeilAudioManager.PlayVariant("step_metal"));
            Assert.DoesNotThrow(() => VeilAudioManager.Play("definitely_not_a_sound"));
        }

        [UnityTest]
        public IEnumerator AudioManager_VolumeRefresh_DoesNotThrow()
        {
            yield return null;
            Assert.DoesNotThrow(() => Core.VeilSettings.SetMusicVolume(0.5f));
            yield return null;
            Core.VeilSettings.SetMusicVolume(1f);
        }

        [UnityTest]
        public IEnumerator MusicDirector_StateTransitionsDoNotThrow()
        {
            yield return null;
            var director = VeilMusicDirector.Instance;
            Assert.IsNotNull(director);
            Assert.DoesNotThrow(() => director.PlayMenu());
            yield return new WaitForSeconds(0.1f);
            Assert.DoesNotThrow(() => director.PlayMenu(), "same-track replay must no-op, not throw");
            Assert.DoesNotThrow(() => director.PlayRegion("nave"));
            yield return new WaitForSeconds(0.1f);
            Assert.DoesNotThrow(() => director.SetIntensity(0.8f));
            yield return new WaitForSeconds(0.1f);
            Assert.DoesNotThrow(() => director.SetIntensity(0f));
            Assert.DoesNotThrow(() => director.PlayBoss("DrownedChoir"));
            yield return new WaitForSeconds(0.1f);
            Assert.DoesNotThrow(() => director.ExitBossState());
            Assert.DoesNotThrow(() => director.ReturnToRegionMusic("nave"));
        }

        [UnityTest]
        public IEnumerator RoomGraph_OnRoomEntered_ReturnsNodesAndIgnoresUnknown()
        {
            var known = VeilRoomGraph.OnRoomEntered("Prologue_LastLight");
            Assert.IsNotNull(known);
            Assert.AreEqual("prologue", known.RegionKey);
            Assert.IsNull(VeilRoomGraph.OnRoomEntered("Bootstrap"));
            Assert.IsNull(VeilRoomGraph.OnRoomEntered("Not_A_Scene"));
            yield break;
        }

        [UnityTest]
        public IEnumerator VoiceQueue_DrainsWithoutThrowing()
        {
            var queue = VeilVoiceQueue.EnsureExists();
            Assert.DoesNotThrow(() => queue.Enqueue("dialogue"));
            Assert.DoesNotThrow(() => queue.Enqueue("dialogue", 1.1f));
            yield return new WaitForSeconds(0.6f);
            Object.Destroy(queue.gameObject);
        }

        [UnityTest]
        public IEnumerator SurfaceAudio_TicksAndSwitchesSurfaces()
        {
            var go = new GameObject("SurfaceProbe");
            var surface = go.AddComponent<VeilSurfaceAudio>();
            Assert.DoesNotThrow(() => surface.Tick(true, false, "nave"));
            yield return new WaitForSeconds(0.05f);
            Assert.DoesNotThrow(() => surface.Tick(true, true, "observatory"));
            Assert.DoesNotThrow(() => surface.Tick(false, false, "kingdom"));
            Object.Destroy(go);
        }
    }
}
