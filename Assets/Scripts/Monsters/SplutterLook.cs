using UnityEngine;

/// <summary>Splutter: a pale ape behind a rusty welding mask with a smile painted on, in a butcher's apron, with a chainsaw for a right hand.</summary>
public class SplutterLook : LopeLook
{
    public Mesh sawMesh, chainMesh;
    /// <summary>The left hand has the cord. Only your own copy shows it.</summary>
    [System.NonSerialized] public bool pulling;

    Transform saw, chainTop, chainLow;
    AudioSource motor;
    static AudioClip loop;
    float spin;

    protected override void Extra(float k)
    {
        if (!saw)
        {
            saw = Part(sawMesh);
            chainTop = Part(chainMesh);
            chainLow = Part(chainMesh);
            if (Application.isPlaying)
            {
                // Whole numbers of turns in one second, so the loop has no join
                if (!loop) loop = Synth.Make("Saw Runs", 1f, t => Splutter.Engine(t, 104f) * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 7f * t)));
                motor = saw.gameObject.AddComponent<AudioSource>();
                motor.clip = loop;
                motor.loop = true;
                motor.playOnAwake = false;
                motor.spatialBlend = ownView ? 0f : 1f;
                motor.volume = ownView ? 0.35f : 0.9f;
                motor.minDistance = 2.5f;
                motor.maxDistance = 45f;
                motor.rolloffMode = AudioRolloffMode.Linear;
            }
        }
        bool on = power > 0.5f;
        if (motor && motor.isPlaying != on) { if (on) motor.Play(); else motor.Stop(); }
        // The engine shakes it, and the teeth run round the blade
        Vector3 shake = on ? Random.insideUnitSphere * 0.004f : Vector3.zero;
        spin = on ? (spin + Time.deltaTime * 2.6f) % 0.06f : spin;
        saw.SetPositionAndRotation(right.position + shake * k, right.rotation);
        chainTop.SetPositionAndRotation(saw.TransformPoint(new Vector3(0f, 0f, spin)), saw.rotation);
        chainLow.SetPositionAndRotation(saw.TransformPoint(new Vector3(0f, 0.02f, 0.06f - spin)), saw.rotation * Quaternion.Euler(0f, 0f, 180f));
        if (pulling) Rod(saw.TransformPoint(Splutter.Handle), left.position, 0.006f);
    }
}
