using NUnit.Framework;
using VEIL.Save;

namespace VEIL.Tests
{
    public class SaveCodecTests
    {
        [Test]
        public void EncodeDecode_RoundTrip_PreservesData()
        {
            var data = new SaveData
            {
                schema = SaveSystem.CurrentSchema,
                sceneName = "Prologue_LastLight",
                checkpointX = 12.5f,
                checkpointY = -3.25f,
                echoShards = 2,
                bossDefeated = false,
                savedAtUnix = 1700000000
            };
            var decoded = SaveCodec.Decode(SaveCodec.Encode(data));
            Assert.IsNotNull(decoded);
            Assert.AreEqual("Prologue_LastLight", decoded.sceneName);
            Assert.AreEqual(12.5f, decoded.checkpointX, 0.0001f);
            Assert.AreEqual(-3.25f, decoded.checkpointY, 0.0001f);
            Assert.AreEqual(2, decoded.echoShards);
            Assert.IsFalse(decoded.bossDefeated);
        }

        [Test]
        public void Decode_RejectsInvalidSchema()
        {
            var data = new SaveData { schema = 999, sceneName = "X" };
            Assert.IsNull(SaveCodec.Decode(SaveCodec.Encode(data)));
        }

        [Test]
        public void Decode_RejectsNanCheckpoint()
        {
            var data = new SaveData { schema = 1, sceneName = "X", checkpointX = float.NaN };
            Assert.IsNull(SaveCodec.Decode(SaveCodec.Encode(data)));
        }

        [Test]
        public void Decode_RejectsGarbageAndEmpty()
        {
            Assert.IsNull(SaveCodec.Decode("not json at all {{{"));
            Assert.IsNull(SaveCodec.Decode(""));
            Assert.IsNull(SaveCodec.Decode(null));
        }

        [Test]
        public void Decode_RejectsNegativeShards()
        {
            var data = new SaveData { schema = 1, sceneName = "X", echoShards = -5 };
            Assert.IsNull(SaveCodec.Decode(SaveCodec.Encode(data)));
        }
    }
}
