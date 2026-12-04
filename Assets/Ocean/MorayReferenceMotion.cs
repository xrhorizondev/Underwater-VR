using System.Linq;
using UnityEngine;

namespace Underwater {
// Rotation-only reference playback; navigation remains with the encounter controller.
public sealed class MorayReferenceMotion : MonoBehaviour {
    public bool resting;
    [Range(.25f, 1.5f)] public float speed = 1;
    public bool paused;
    public bool externallyDriven;
    public bool showControls = true;
    public const float CycleSeconds = 2f;
    Transform[] bones, spine;
    Quaternion[] rest, spineFrames;
    Vector3[] spineDirections;
    Vector3 dorsal, tailward;
    float clock;
    void Awake() { Initialize(); }
    void Initialize() {
        if (bones != null) return;
        // The Quest quality tier otherwise truncates the smooth four-weight skin
        // to one influence, separating vertices at joint and UV boundaries.
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>()) skin.quality = SkinQuality.Bone4;
        foreach (var player in GetComponentsInChildren<Animation>()) {
            player.playAutomatically = false;
            player.Stop(); player.enabled = false;
        }
        bones = GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Spine") || t.name == "Head" || t.name == "Jaw").ToArray();
        rest = bones.Select(t => t.localRotation).ToArray();
        spine = bones.Where(t => t.name.StartsWith("Spine") && int.TryParse(t.name.Substring(5), out _)).OrderBy(t => int.Parse(t.name.Substring(5))).ToArray();
        // Cache anatomical frames in model space, so FBX roll and hierarchy order
        // cannot turn lateral swimming into a vertical wave or cumulative twist.
        dorsal = transform.InverseTransformDirection(transform.parent ? transform.parent.up : Vector3.up).normalized;
        tailward = transform.InverseTransformDirection(spine.Last().position - spine.First().position).normalized;
        spineFrames = spine.Select(t => Quaternion.Inverse(transform.rotation) * t.rotation).ToArray();
        spineDirections = spine.Select((t, i) => transform.InverseTransformDirection(
            i + 1 < spine.Length ? spine[i + 1].position - t.position : t.position - spine[i - 1].position).normalized).ToArray();
    }
    void LateUpdate() { if (externallyDriven) return; if (!paused) clock += Time.deltaTime * speed; Sample(clock); }
    public void ResetPose() { Initialize(); for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i]; }
    public void Sample(float seconds) {
        Sample(seconds, resting ? 0 : 1);
    }
    public void Sample(float seconds, float swimWeight) {
        Initialize(); ResetPose();
        swimWeight = Mathf.Clamp01(swimWeight);
        float phase = seconds * Mathf.PI * 2 / CycleSeconds;
        for (int i = 0; i < spine.Length; i++) {
            float t = i / (float)(spine.Length - 1);
            // Specify the tangent of the travelling wave, not twelve additive
            // joint angles. The head stays steady while the tail sweeps wider.
            float idle = Mathf.Lerp(.8f, 4.5f, t * t) * Mathf.Sin(phase * .5f - t * Mathf.PI);
            float swimming = Mathf.Lerp(2, 24, Mathf.Pow(t, 1.35f)) * Mathf.Sin(phase - t * Mathf.PI * 2);
            float angle = Mathf.Lerp(idle, swimming, swimWeight);
            Vector3 neutral = Vector3.Slerp(spineDirections[i], tailward, swimWeight * .2f);
            Vector3 direction = Quaternion.AngleAxis(angle, dorsal) * neutral;
            spine[i].rotation = transform.rotation * Quaternion.FromToRotation(spineDirections[i], direction) * spineFrames[i];
        }
        // Apply head and jaw after their spine parents. Breathing has its own
        // slower rhythm and continues through takeoff and settling.
        foreach (var bone in bones) {
            if (bone.name == "Head") {
                float sway = Mathf.Lerp(1.1f, 1.5f, swimWeight) * Mathf.Sin(phase * .5f);
                bone.rotation = Quaternion.AngleAxis(sway, transform.TransformDirection(dorsal)) * bone.rotation;
                // A small breathing nod reads from the side while the sheltering
                // root and all authored bone lengths remain unchanged.
                var lateral=transform.TransformDirection(Vector3.Cross(dorsal,tailward).normalized);
                bone.rotation=Quaternion.AngleAxis(.35f*(1-swimWeight)*Mathf.Sin(phase*.5f+1.2f),lateral)*bone.rotation;
            } else if (bone.name == "Jaw") {
                float open = .5f - .5f * Mathf.Cos(phase * .5f);
                bone.localRotation *= Quaternion.Euler(-(1 + 5 * open), 0, 0);
            }
        }
    }
    void OnGUI() {
        if (!showControls) return;
        GUILayout.BeginArea(new Rect(20, 20, 360, 170), GUI.skin.box);
        GUILayout.Label("MORAY | Reference movement preview");
        resting = GUILayout.Toggle(resting, "Resting / breathing (off = swimming)");
        paused = GUILayout.Toggle(paused, "Pause animation");
        GUILayout.Label("Playback speed: " + speed.ToString("0.00") + "x");
        speed = GUILayout.HorizontalSlider(speed, .25f, 1.5f);
        GUILayout.EndArea();
    }
}
}



