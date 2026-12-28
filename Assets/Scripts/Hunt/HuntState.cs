using System;
using Unity.Netcode;
using UnityEngine;

public enum Role : byte { None, Survivor, Monster, Caught, Scrap, Escaped, Held }
public enum HuntPhase : byte { Off, Ready, Play, Lift, Over }
public enum HuntResult : byte { None, Escaped, AllCaught, TimeUp, LiftEmpty, MonsterLeft, Lasted, AllTurned }
public enum HuntMode : byte { Cores, Infection }

/// <summary>One power core: lying about, in someone's hand, or in its socket.</summary>
public struct CoreState : INetworkSerializeByMemcpy, IEquatable<CoreState>
{
    public const byte Loose = 0, Held = 1, Placed = 2;
    public byte state, left;
    public int holder;
    public Vector3 at;
    public bool Equals(CoreState o) => state == o.state && left == o.left && holder == o.holder && at == o.at;
}

/// <summary>Everything about a round that all players must agree on. The host changes it and the rest read it.</summary>
public struct HuntState : INetworkSerializeByMemcpy, IEquatable<HuntState>
{
    public HuntPhase phase;
    public HuntResult result;
    public HuntMode mode;
    public byte needed, choiceA, choiceB, escaped;
    public int round, monster;
    public double ends;
    public CoreState a, b, c;

    public CoreState this[int i]
    {
        get => i == 0 ? a : i == 1 ? b : c;
        set { if (i == 0) a = value; else if (i == 1) b = value; else c = value; }
    }

    public int Placed => (a.state == CoreState.Placed ? 1 : 0) + (b.state == CoreState.Placed ? 1 : 0) + (c.state == CoreState.Placed ? 1 : 0);

    public bool Equals(HuntState o) => phase == o.phase && result == o.result && mode == o.mode && needed == o.needed && choiceA == o.choiceA && choiceB == o.choiceB
        && escaped == o.escaped && round == o.round && monster == o.monster && ends == o.ends && a.Equals(o.a) && b.Equals(o.b) && c.Equals(o.c);
}
