using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// A face that's alive: it blinks, its eyes flick about or rest on whoever it's looking at, and the lids go with them.
    /// Take it whenever the body's been built and is in its rest pose; Tick it last thing, once the head's where it'll be.
    /// </summary>
    public sealed class UmaFace
    {
        static readonly Quaternion Shut = new Quaternion(-0.2830611f, 0, 0, 0.9591f);
        readonly Transform[] eye = new Transform[2], lid = new Transform[2]; readonly Quaternion[] eyeAt = new Quaternion[2], lidAt = new Quaternion[2];
        Transform head; Quaternion headAt; float nextBlink = 1.5f, blink = 9, nextLook, yaw, pitch, toYaw, toPitch;
        /// <summary>0 open, 1 shut: held there (out cold, asleep) when it's above nought.</summary>
        public float held;
        /// <summary>For tests: how far shut the lids are now.</summary>
        public float Closed { get; private set; }
        public int Blinks { get; private set; }

        public void Take(IDictionary<string, Transform> b, IDictionary<string, Quaternion> rest, Quaternion root)
        {
            Transform T(string n) => b.TryGetValue(n, out var t) ? t : null;
            head = T("Head"); if (head == null) return; headAt = Quaternion.Inverse(root) * head.rotation;
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "Left" : "Right"; eye[i] = T(s + "Eye"); lid[i] = T(s + "UpperLid");
                if (eye[i] != null) eyeAt[i] = rest.TryGetValue(eye[i].name, out var q) ? q : eye[i].localRotation;
                if (lid[i] != null) lidAt[i] = rest.TryGetValue(lid[i].name, out var q) ? q : lid[i].localRotation;
            }
        }

        public void Tick(float dt, Vector3? at)
        {
            if (head == null) return;
            nextBlink -= dt; blink += dt; if (nextBlink <= 0) { blink = 0; Blinks++; nextBlink = Random.value < 0.12f ? 0.32f : Random.Range(2.2f, 6.2f); }
            // Down in a twelfth of a second, up again in a sixth.
            float shut = blink < 0.08f ? blink / 0.08f : Mathf.Clamp01(1 - (blink - 0.08f) / 0.17f); shut = Mathf.Max(shut, held); Closed = shut;
            var face = head.rotation * Quaternion.Inverse(headAt);
            bool seen = false;
            if (at.HasValue)
            {
                var d = Quaternion.Inverse(face) * (at.Value - head.position); float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, p = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                if (Mathf.Abs(y) < 60) { seen = true; toYaw = Mathf.Clamp(y, -26, 26); toPitch = Mathf.Clamp(p, -16, 16); }
            }
            nextLook -= dt;
            if (!seen && nextLook <= 0) { nextLook = Random.Range(0.7f, 2.8f); bool rested = Random.value < 0.45f; toYaw = rested ? 0 : Random.Range(-9f, 9f); toPitch = rested ? 0 : Random.Range(-3f, 4f); }
            float k = 1 - Mathf.Exp(-38 * dt); yaw = Mathf.Lerp(yaw, toYaw, k); pitch = Mathf.Lerp(pitch, toPitch, k);
            var turn = face * Quaternion.Euler(pitch, yaw, 0) * Quaternion.Inverse(face);
            for (int i = 0; i < 2; i++)
            {
                if (eye[i] != null) { eye[i].localRotation = eyeAt[i]; eye[i].rotation = turn * eye[i].rotation; }
                if (lid[i] != null) lid[i].localRotation = lidAt[i] * Quaternion.Slerp(Quaternion.identity, Shut, Mathf.Clamp01(shut + Mathf.Max(0, pitch) * 0.018f));
            }
        }
    }
}
