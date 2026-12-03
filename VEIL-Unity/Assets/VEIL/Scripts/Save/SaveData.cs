using System;

namespace VEIL.Save
{
    [Serializable]
    public class SaveData
    {
        public int schema;
        public string sceneName = "Prologue_LastLight";
        public float checkpointX;
        public float checkpointY;
        public int echoShards;
        public bool bossDefeated;
        public string[] unlockedAbilities = Array.Empty<string>();
        public string[] discoveredRooms = Array.Empty<string>();
        public string[] journalRecords = Array.Empty<string>();
        public bool ngPlus;
        public string[] puzzlesSolved = Array.Empty<string>();
        public string[] questsActive = Array.Empty<string>();
        public string[] questsDone = Array.Empty<string>();
        public long savedAtUnix;
    }
}
