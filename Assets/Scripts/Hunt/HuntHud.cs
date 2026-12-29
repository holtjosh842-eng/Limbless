using UnityEngine;

/// <summary>What the player is told: a small display on the left wrist with an arrow to the nearest core, and big messages that hang in the air.</summary>
public class HuntHud : MonoBehaviour
{
    public ArmLocomotion body;
    public MonsterPicker picker;
    public TextMesh wrist, banner;
    public Transform wristPlate, arrow, bannerPlate;

    float bannerUntil;
    readonly Walker walker = new Walker();
    string shown = "", signShown;

    void Start()
    {
        banner.gameObject.SetActive(false);
        wristPlate.gameObject.SetActive(false);
        Wallet.Earned += Pop;
        pop = new GameObject("Coins Earned").AddComponent<TextMesh>();
        pop.font = wrist.font;
        pop.GetComponent<Renderer>().sharedMaterial = wrist.GetComponent<Renderer>().sharedMaterial;
        pop.anchor = TextAnchor.LowerCenter;
        pop.alignment = TextAlignment.Center;
        pop.characterSize = 0.012f;
        pop.color = new Color(1f, 0.82f, 0.25f);
        pop.gameObject.SetActive(false);
    }

    void OnDestroy() => Wallet.Earned -= Pop;

    TextMesh pop;
    float popUntil;
    int popSum;

    // Rises off your left hand. Several quick ones add up.
    void Pop(int many, string why)
    {
        popSum = Time.time < popUntil ? popSum + many : many;
        popUntil = Time.time + 1.8f;
        pop.text = "+" + popSum + (popSum == 1 ? " COIN" : " COINS") + (why != "" ? "\n" + why : "");
        pop.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (!pop || !pop.gameObject.activeSelf) return;
        float left = popUntil - Time.time;
        if (left <= 0f) { pop.gameObject.SetActive(false); return; }
        Vector3 at = body.left.visual.position + Vector3.up * (0.16f + (1.8f - left) * 0.05f), to = at - body.head.position;
        pop.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to.sqrMagnitude > 0.001f ? to : Vector3.forward));
        pop.transform.localScale = Vector3.one * Mathf.Min(1f, left * 4f);
    }

    /// <summary>Shows a message in front of the player. It stays where it appears, because text stuck to your face feels awful.</summary>
    public void Say(string text, float seconds, string top = "#FFE9B8")
    {
        int cut = text.IndexOf('\n');
        if (cut < 0) cut = text.Length;
        banner.text = "<color=" + top + ">" + text.Substring(0, cut) + "</color>" + text.Substring(cut);
        float widest = 0f;
        int lines = 0;
        foreach (string line in text.Split('\n'))
        {
            widest = Mathf.Max(widest, line.Length * 0.037f);
            lines++;
        }
        bannerPlate.localScale = new Vector3(widest + 0.12f, lines * 0.068f + 0.08f, 0.02f);
        bannerUntil = Time.time + seconds;
        banner.gameObject.SetActive(true);
        place = 2; // wait for any teleport to finish
    }

    int place;
    readonly System.Collections.Generic.List<int> found = new System.Collections.Generic.List<int>();
    public const string Red = "#FF3A2E", Blue = "#4FA8FF";
    int called;

    // Everyone hears how long is left: every minute, then at 30 and 10 seconds
    void CallTime(HuntState s, int left, string clock)
    {
        bool mark = s.phase == HuntPhase.Play && (left % 60 == 0 || left == 30 || left == 10) && left > 0;
        if (!mark) { called = 0; return; }
        if (called == left || banner.gameObject.activeSelf) return;
        called = left;
        Say(clock + "\nLEFT IN THE HUNT", 2.6f, left <= 30 ? Red : "#FFFFFF");
    }

    public void Show(Hunt hunt, HuntState s, Role role)
    {
        if (banner.gameObject.activeSelf)
        {
            Vector3 ahead = Vector3.ProjectOnPlane(body.head.forward, Vector3.up).normalized;
            Vector3 gap = banner.transform.position - body.head.position;
            // Turned well away from it, or walked off: bring it back round
            if (place > 0 || gap.magnitude > 3.2f || Vector3.Angle(gap, ahead) > 65f)
            {
                place = Mathf.Max(0, place - 1);
                Vector3 at = body.head.position + ahead * 1.7f ;
                if (Physics.Raycast(body.head.position, ahead, out RaycastHit wall, 1.9f, 1, QueryTriggerInteraction.Ignore)) at -= ahead * Mathf.Min(1.2f, 1.9f - wall.distance);
                if (hunt.Riding) at = body.head.position + ahead * 0.75f + Vector3.up * 0.36f; // over the monster's head
                banner.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
            }
            if (Time.time > bannerUntil) banner.gameObject.SetActive(false);
        }

        bool on = s.phase != HuntPhase.Off;
        if (wristPlate.gameObject.activeSelf != on) wristPlate.gameObject.SetActive(on);
        int left = Mathf.CeilToInt(hunt.TimeLeft);
        string clock = left / 60 + ":" + (left % 60).ToString("00");
        if (on) CallTime(s, left, clock);
        string now = !on ? "" : s.phase switch
        {
            HuntPhase.Ready => "STARTS IN " + left,
            HuntPhase.Play when s.mode == HuntMode.Infection => clock + "\n" + s.escaped + " LEFT",
            HuntPhase.Play => clock + "\nCORES " + s.Placed + "/" + s.needed,
            HuntPhase.Lift => "LIFT LEAVES\n" + left,
            _ => "NEXT ROUND\n" + left
        };
        if (now != shown) wrist.text = shown = now;

        string sign = !on ? null : s.phase switch
        {
            HuntPhase.Play when s.mode == HuntMode.Infection => clock + "    " + s.escaped + " LEFT",
            HuntPhase.Ready => (s.mode == HuntMode.Infection ? "INFECTION" : "HUNT") + "  round " + s.round + "\nstarts in " + left,
            HuntPhase.Play => clock + "    CORES " + s.Placed + " / " + s.needed,
            HuntPhase.Lift => "GET ON THE LIFT\n" + left,
            _ => Hunt.Result(s)
        };
        if (sign != signShown)
        {
            signShown = picker.headline = sign;
            picker.WriteSign();
        }

        bool point = role == (s.mode == HuntMode.Infection ? Role.Monster : Role.Survivor) && hunt.Playing && Target(hunt, s, out Vector3 goal);
        if (arrow.gameObject.activeSelf != point) arrow.gameObject.SetActive(point);
        if (!point) return;
        Target(hunt, s, out goal);
        // Round corners and through doors, not through walls
        Vector3 feet = body.head.position + Vector3.down * 0.7f, way = Walker.HasGround && (goal - feet).magnitude > 3f ? walker.Direction(feet, goal) : Vector3.zero;
        if (way != Vector3.zero) goal = arrow.position + way;
        arrow.rotation = Quaternion.Slerp(arrow.rotation, Quaternion.LookRotation(goal - arrow.position), 1f - Mathf.Exp(-Time.deltaTime * 12f));
    }

    // To the lift when carrying or when it has power, otherwise to the nearest core lying about.
    bool Target(Hunt hunt, HuntState s, out Vector3 goal)
    {
        goal = new Vector3(0, 0.5f, 0);
        if (s.phase == HuntPhase.Lift) return true;
        float best = float.MaxValue;
        if (s.mode == HuntMode.Infection)
        {
            // Monsters are shown the way to whoever is nearest
            found.Clear();
            hunt.Survivors(found);
            foreach (int id in found)
            {
                float away = (hunt.HeadOf(id) - body.head.position).magnitude;
                if (away < best) { best = away; goal = hunt.HeadOf(id); }
            }
            return best < float.MaxValue;
        }
        for (int i = 0; i < 3; i++)
        {
            if (s[i].state == CoreState.Held && s[i].holder == hunt.MyId)
            {
                foreach (Transform socket in hunt.sockets)
                {
                    float gap = (socket.position - body.head.position).magnitude;
                    if (gap < best && !hunt.SocketFilled(socket)) { best = gap; goal = socket.position; }
                }
                return true;
            }
        }
        for (int i = 0; i < 3; i++)
        {
            float far = (s[i].at - body.head.position).magnitude;
            if (s[i].state != CoreState.Loose || far >= best) continue;
            best = far;
            goal = s[i].at;
        }
        return best < float.MaxValue;
    }
}
