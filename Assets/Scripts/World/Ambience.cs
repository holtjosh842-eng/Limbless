using UnityEngine;

/// <summary>The sound of the place: moving air, water drips, and now and then something groaning far up the shaft.</summary>
public class Ambience : MonoBehaviour
{
    public float volume = 0.22f;
    AudioSource air, far;
    AudioClip drip, groan;
    float nextDrip = 3f, nextGroan = 25f;

    void Start()
    {
        air = gameObject.AddComponent<AudioSource>();
        air.clip = Air();
        air.loop = true;
        air.volume = volume;
        air.Play();
        far = new GameObject("Far Sound").AddComponent<AudioSource>();
        far.transform.SetParent(transform, false);
        far.spatialBlend = 1f;
        far.minDistance = 4f;
        far.maxDistance = 60f;
        drip = Synth.Make("Drip", 0.25f, t => Mathf.Sin(2f * Mathf.PI * (900f * t + 2600f * t * t)) * Mathf.Exp(-t * 22f) * 0.5f);
        groan = Synth.Make("Groan", 3f, t => (Mathf.Sin(2f * Mathf.PI * (62f * t + 1.2f * Mathf.Sin(t * 2.4f))) * 0.5f + Mathf.Sin(2f * Mathf.PI * (187f * t + 2f * Mathf.Sin(t * 1.7f))) * 0.12f) * Mathf.Sin(Mathf.PI * t / 3f));
    }

    // Every wave fits a whole number of times into the clip, so the loop has no join.
    static AudioClip Air()
    {
        const int rate = 22050, seconds = 8, waves = 48;
        var data = new float[rate * seconds];
        var random = new System.Random(7);
        for (int w = 0; w < waves; w++)
        {
            float hertz = Mathf.Round((40f + 420f * Mathf.Pow((float)random.NextDouble(), 2f)) * seconds) / seconds;
            float phase = (float)random.NextDouble() * 6.283f, loud = 0.07f * 60f / (60f + hertz);
            double step = 2.0 * System.Math.PI * hertz / rate;
            // A rolling pair of numbers makes a sine without the slow sine function.
            double s = System.Math.Sin(phase), c = System.Math.Cos(phase), ds = System.Math.Sin(step), dc = System.Math.Cos(step);
            for (int i = 0; i < data.Length; i++)
            {
                data[i] += (float)s * loud;
                double n = s * dc + c * ds;
                c = c * dc - s * ds;
                s = n;
            }
        }
        var clip = AudioClip.Create("Air", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void Update()
    {
        nextDrip -= Time.deltaTime;
        nextGroan -= Time.deltaTime;
        if (nextDrip <= 0f)
        {
            nextDrip = Random.Range(2.5f, 9f);
            Vector2 at = Random.insideUnitCircle * 16f;
            Say(drip, new Vector3(at.x, 0.2f, at.y), Random.Range(0.8f, 1.3f), 0.5f);
        }
        if (nextGroan <= 0f)
        {
            nextGroan = Random.Range(35f, 80f);
            Say(groan, new Vector3(0, 22f, 0), Random.Range(0.8f, 1.1f), 0.7f);
        }
    }

    void Say(AudioClip clip, Vector3 at, float pitch, float loud)
    {
        if (far.isPlaying) return;
        far.transform.position = at;
        far.pitch = pitch;
        far.PlayOneShot(clip, loud);
    }
}
