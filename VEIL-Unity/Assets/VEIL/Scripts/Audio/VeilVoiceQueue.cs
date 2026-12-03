using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Audio
{
    /// <summary>
    /// FIFO queue for dialogue/voice blips. Enqueued entries play one after another
    /// so rapid dialogue lines never overlap. Blip clips come from the central registry
    /// (id "dialogue"); each queue entry can pick one of its variants sequentially.
    /// </summary>
    public class VeilVoiceQueue : MonoBehaviour
    {
        private class Entry
        {
            public string Id;
            public float Pitch;
        }

        private readonly Queue<Entry> _queue = new Queue<Entry>();
        private bool _draining;

        public static VeilVoiceQueue EnsureExists()
        {
            var existing = FindObjectOfType<VeilVoiceQueue>();
            if (existing != null) return existing;
            var go = new GameObject("VeilVoiceQueue");
            return go.AddComponent<VeilVoiceQueue>();
        }

        public void Enqueue(string id, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(id)) return;
            _queue.Enqueue(new Entry { Id = id, Pitch = pitch });
            if (!_draining) StartCoroutine(Drain());
        }

        public void Clear() => _queue.Clear();

        public int Pending => _queue.Count;

        private System.Collections.IEnumerator Drain()
        {
            _draining = true;
            while (_queue.Count > 0)
            {
                var entry = _queue.Dequeue();
                if (VeilAudioManager.Instance != null && VeilAudioManager.Instance.HasEvent(entry.Id))
                    VeilAudioManager.PlaySequential(entry.Id, null);
                else
                    VeilSfx.PlayGlobal("ui");
                yield return new WaitForSeconds(0.22f);
            }
            _draining = false;
        }
    }
}
