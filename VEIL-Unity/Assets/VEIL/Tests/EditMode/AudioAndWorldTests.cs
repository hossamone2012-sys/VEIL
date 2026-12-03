using System.Collections.Generic;
using NUnit.Framework;
using VEIL.Audio;
using VEIL.World;

namespace VEIL.Tests
{
    public class AudioAndWorldTests
    {
        // ---------- VeilAudioManager pure derivation ----------

        [TestCase("sfx_jump", "jump")]
        [TestCase("sfx_ui_hover", "ui_hover")]
        [TestCase("music_nave", "music_nave")]
        [TestCase("amb_city", "amb_city")]
        [TestCase("step_stone_1", "step_stone")]
        [TestCase("step_wet_3", "step_wet")]
        public void DeriveId_MapsClipNamesToRegistryIds(string fileName, string expected)
        {
            Assert.AreEqual(expected, VeilAudioManager.DeriveId(fileName));
        }

        [Test]
        public void DeriveId_RejectsNonEventClips()
        {
            Assert.IsNull(VeilAudioManager.DeriveId("vfx_dust_0"));
            Assert.IsNull(VeilAudioManager.DeriveId(null));
            Assert.IsNull(VeilAudioManager.DeriveId(""));
        }

        [Test]
        public void ChannelFor_RoutesRegistryIdsToCorrectChannels()
        {
            Assert.AreEqual(VeilAudioManager.VeilChannel.Music, VeilAudioManager.ChannelFor("music_heart"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Ambience, VeilAudioManager.ChannelFor("amb_depths"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Ui, VeilAudioManager.ChannelFor("ui_hover"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Ui, VeilAudioManager.ChannelFor("ui_back"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Boss, VeilAudioManager.ChannelFor("boss_roar"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Character, VeilAudioManager.ChannelFor("step_metal"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Character, VeilAudioManager.ChannelFor("dash"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Enemy, VeilAudioManager.ChannelFor("detect"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Enemy, VeilAudioManager.ChannelFor("attack"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Enemy, VeilAudioManager.ChannelFor("enemy_die"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Dialogue, VeilAudioManager.ChannelFor("dialogue"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Sfx, VeilAudioManager.ChannelFor("gate"));
            Assert.AreEqual(VeilAudioManager.VeilChannel.Sfx, VeilAudioManager.ChannelFor("secret"));
        }

        [Test]
        public void NextNoRepeatIndex_NeverRepeatsPrevious()
        {
            int last = 2;
            for (int i = 0; i < 200; i++)
            {
                int next = VeilAudioManager.NextNoRepeatIndex(last, 3);
                Assert.AreNotEqual(last, next);
                Assert.GreaterOrEqual(next, 0);
                Assert.Less(next, 3);
                last = next;
            }
        }

        [Test]
        public void NextNoRepeatIndex_SingleClip_AlwaysZero()
        {
            for (int i = 0; i < 10; i++) Assert.AreEqual(0, VeilAudioManager.NextNoRepeatIndex(0, 1));
        }

        [Test]
        public void NextSequentialIndex_CyclesWithoutRepeat()
        {
            Assert.AreEqual(0, VeilAudioManager.NextSequentialIndex("x", 3, -1));
            Assert.AreEqual(1, VeilAudioManager.NextSequentialIndex("x", 3, 0));
            Assert.AreEqual(2, VeilAudioManager.NextSequentialIndex("x", 3, 1));
            Assert.AreEqual(0, VeilAudioManager.NextSequentialIndex("x", 3, 2));
            Assert.AreEqual(0, VeilAudioManager.NextSequentialIndex("x", 1, 0));
        }

        // ---------- VeilRoomGraph topology ----------

        [Test]
        public void RoomGraph_ValidatesCleanly()
        {
            List<string> errors = VeilRoomGraph.Validate();
            CollectionAssert.IsEmpty(errors, "Room graph errors: " + string.Join("; ", errors));
        }

        [Test]
        public void RoomGraph_AllCampaignRoomsPresent()
        {
            string[] expected =
            {
                "Prologue_LastLight", "Ch1_DrownedNave", "Ch2_CityThatForgot",
                "Ch3_HollowObservatory", "Ch4_MemorySea", "Ch5_ShatteredKingdom",
                "Ch6_HeartOfVeil", "Epilogue_WhatRemains",
            };
            foreach (string id in expected)
                Assert.IsNotNull(VeilRoomGraph.Get(id), $"Missing room: {id}");
        }

        [Test]
        public void RoomGraph_CampaignChainIsFullyConnected()
        {
            for (int i = 0; i < 7; i++)
                Assert.IsTrue(VeilRoomGraph.AreConnected(RegionChain(i), RegionChain(i + 1)),
                    $"Rooms {RegionChain(i)} and {RegionChain(i + 1)} are not connected");
        }

        [Test]
        public void RoomGraph_UnknownRoomReturnsNull()
        {
            Assert.IsNull(VeilRoomGraph.Get("Not_A_Room"));
            Assert.IsFalse(VeilRoomGraph.AreConnected("Prologue_LastLight", "Not_A_Room"));
        }

        [Test]
        public void RoomGraph_BossRoomsDeclareTheirBoss()
        {
            Assert.AreEqual("ObservatoryWarden", VeilRoomGraph.Get("Ch3_HollowObservatory").Boss);
            Assert.AreEqual("MemoryTide", VeilRoomGraph.Get("Ch4_MemorySea").Boss);
            Assert.AreEqual("NamelessRegent", VeilRoomGraph.Get("Ch5_ShatteredKingdom").Boss);
            Assert.AreEqual("HeartOfVeil", VeilRoomGraph.Get("Ch6_HeartOfVeil").Boss);
        }

        [Test]
        public void RoomGraph_EveryRoomHasMusicAndAmbience()
        {
            foreach (var room in VeilRoomGraph.Rooms)
            {
                Assert.IsFalse(string.IsNullOrEmpty(room.MusicTrack), $"{room.Id} missing music");
                Assert.IsFalse(string.IsNullOrEmpty(room.AmbienceClip), $"{room.Id} missing ambience");
            }
        }

        private static string RegionChain(int index)
        {
            string[] chain =
            {
                "Prologue_LastLight", "Ch1_DrownedNave", "Ch2_CityThatForgot",
                "Ch3_HollowObservatory", "Ch4_MemorySea", "Ch5_ShatteredKingdom",
                "Ch6_HeartOfVeil", "Epilogue_WhatRemains",
            };
            return chain[index];
        }
    }
}
