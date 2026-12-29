using UnityEngine;

/// <summary>
/// The sound of the place you are in. Every area has its own background, which fades over as you walk, and its own echo:
/// long in the baths, hardly any between carpets. Now and then something drips nearby or groans far away.
/// </summary>
public class Ambience : MonoBehaviour
{
    public float level = 0.9f;

    struct Room { public string loop; public float loud, echo, wet, bright, drips; }

    // loop, how loud, echo in seconds, how much echo (in hundredths of a decibel), how bright the echo is, drips per minute
    static Room R(string loop, float loud, float echo, float wet, float bright, float drips) => new Room { loop = loop, loud = loud, echo = echo, wet = wet, bright = bright, drips = drips };
    static Room For(string area) => area switch
    {
        "The Pit" => R("Pit", 1f, 2.3f, -1300f, -700f, 5f),
        "Cold Store" => R("Cold", 1f, 1.7f, -1500f, -400f, 1f),
        "Snow Lounge" => R("Lights", 0.7f, 0.8f, -2200f, -1500f, 1f),
        "Chair Room" => R("Lights", 0.8f, 1.1f, -1700f, -1300f, 0f),
        "Long Hall" => R("Air", 1f, 3.2f, -1000f, -600f, 2f),
        "Yellow Rooms" => R("Lights", 1f, 0.6f, -2300f, -1700f, 0f),
        "The Garden" => R("Garden", 1f, 1.4f, -2000f, -1200f, 6f),
        "Night Street" => R("Street", 1f, 1.2f, -2300f, -1500f, 0f),
        "The Offices" => R("Lights", 0.9f, 0.5f, -2500f, -1700f, 0f),
        "Car Park" => R("Air", 1f, 3f, -1200f, -800f, 4f),
        "The Baths" => R("Baths", 1f, 3.5f, -800f, -300f, 9f),
        "Freight Hall" => R("Freight", 1f, 3.3f, -1200f, -700f, 1f),
        "Boiler Works" => R("Boilers", 1f, 2.4f, -1300f, -800f, 3f),
        "The Diggings" => R("Cave", 1f, 2.1f, -1000f, -1500f, 9f),
        _ => R("Air", 0.9f, 1.6f, -1200f, -700f, 2f)
    };

    Mood mood;
    Transform ears;
    AudioReverbFilter echo;
    readonly AudioSource[] beds = new AudioSource[2];
    int front;
    Room now;
    string area = "";
    float nextDrip = 3f, nextGroan = 25f, look;
    AudioClip drip, groan;

    /// <summary>For tests.</summary>
    public string Playing => area + ": " + (beds[front] && beds[front].clip ? beds[front].clip.name : "nothing") + " at " + (beds[front] ? beds[front].volume.ToString("F2") : "0") + ", echo " + (echo ? echo.decayTime.ToString("F1") + " s" : "none");

    void Start()
    {
        mood = FindAnyObjectByType<Mood>();
        ears = Camera.main.transform;
        for (int i = 0; i < 2; i++)
        {
            beds[i] = gameObject.AddComponent<AudioSource>();
            beds[i].loop = true;
            beds[i].playOnAwake = false;
            beds[i].spatialBlend = 0f;
            beds[i].volume = 0f;
            beds[i].bypassListenerEffects = true; // it has its own echo already
        }
        echo = ears.gameObject.AddComponent<AudioReverbFilter>();
        echo.reverbPreset = AudioReverbPreset.User;
        echo.dryLevel = 0f;
        echo.density = echo.diffusion = 100f;
        now = For("");
        Tune(1f);
        drip = Sounds.Get("Drip");
        groan = Sounds.Get("Groan");
    }

    void Update()
    {
        float dt = Time.deltaTime;
        look -= dt;
        if (look <= 0f)
        {
            look = 0.25f;
            string at = mood ? mood.At(ears.position).name : "";
            if (at != area) Enter(at);
        }
        Tune(1f - Mathf.Exp(-dt * 2.5f));
        for (int i = 0; i < 2; i++)
        {
            beds[i].volume = Mathf.MoveTowards(beds[i].volume, i == front ? now.loud * level : 0f, dt * 0.5f);
            if (i != front && beds[i].volume == 0f && beds[i].isPlaying) beds[i].Stop();
        }

        nextDrip -= dt;
        nextGroan -= dt;
        if (nextDrip <= 0f)
        {
            nextDrip = now.drips > 0f ? 60f / now.drips * Random.Range(0.4f, 1.6f) : 5f;
            Vector2 side = Random.insideUnitCircle * 9f;
            if (now.drips > 0f) Sounds.At(drip, ears.position + new Vector3(side.x, -0.3f, side.y), Random.Range(0.25f, 0.6f), 20f, Random.Range(0.8f, 1.3f));
        }
        if (nextGroan > 0f) return;
        nextGroan = Random.Range(35f, 80f);
        Vector2 way = Random.insideUnitCircle.normalized * 22f;
        Sounds.At(groan, ears.position + new Vector3(way.x, 3f, way.y), 1f, 45f, Random.Range(0.8f, 1.1f));
    }

    void Enter(string name)
    {
        area = name;
        Room to = For(name);
        AudioClip clip = Sounds.Get(to.loop);
        if (beds[front].clip != clip)
        {
            front = 1 - front;
            beds[front].clip = clip;
            beds[front].time = clip ? Random.Range(0f, clip.length * 0.9f) : 0f;
            if (clip) beds[front].Play();
        }
        now = to;
    }

    void Tune(float by)
    {
        echo.decayTime = Mathf.Lerp(echo.decayTime, now.echo, by);
        echo.room = Mathf.Lerp(echo.room, now.wet, by);
        echo.roomHF = Mathf.Lerp(echo.roomHF, now.bright, by);
        echo.decayHFRatio = 0.6f;
        echo.reflectionsLevel = -1500f;
        echo.reverbLevel = 200f;
    }
}
