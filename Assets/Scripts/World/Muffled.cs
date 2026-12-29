using UnityEngine;

/// <summary>Dulls everything this source plays while there is a wall between it and you.</summary>
[RequireComponent(typeof(AudioSource))]
public class Muffled : MonoBehaviour
{
    AudioLowPassFilter filter;
    float next;
    bool wall;

    void Awake()
    {
        filter = gameObject.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 20000f;
        next = Time.time + Random.value * 0.15f;
    }

    void Update()
    {
        if (Time.time > next && Camera.main)
        {
            next = Time.time + 0.15f;
            Vector3 ears = Camera.main.transform.position;
            wall = (ears - transform.position).sqrMagnitude < 2500f && Physics.Linecast(ears, transform.position, 1, QueryTriggerInteraction.Ignore);
        }
        filter.cutoffFrequency = Mathf.Lerp(filter.cutoffFrequency, wall ? 1300f : 20000f, 1f - Mathf.Exp(-Time.deltaTime * 9f));
    }
}
