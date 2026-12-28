using UnityEngine;

/// <summary>What caught players become: a small, quick heap of junk. It can't catch anyone, but its touch makes them drop things.</summary>
public class Scrap : Monster
{
    public float height = 0.36f, speed = 1.25f;
    public override string Title => "SCRAP";
    public override string Help => "touch survivors to make them drop their core";
    public override bool Catches => false;
    public override float Loudness => 0.5f;

    float tall;
    AudioClip chirp;

    protected override void Awake()
    {
        base.Awake();
        chirp = Make("Chirp", 0.3f, t => Mathf.Sin(2f * Mathf.PI * (700f + 500f * Mathf.Sin(t * 45f)) * t) * 0.3f * Mathf.Exp(-t * 8f));
    }

    protected override void Changed(bool on)
    {
        if (on)
        {
            tall = body.bodyLength;
            body.bodyLength = height;
            body.stride = speed;
            Play(chirp, 0.8f, 1f);
        }
        else body.bodyLength = tall;
    }
}
