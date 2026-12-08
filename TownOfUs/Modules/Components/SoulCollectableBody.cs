using HarmonyLib;
using Reactor.Networking.Attributes;
using Reactor.Utilities.Attributes;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Modules.Components;

[RegisterInIl2Cpp]
public sealed class SoulCollectibleBody(nint cppPtr) : SoulCollectibleObject(cppPtr)
{
    public DeadBody Body { get; set; }
    public void Awake()
    {
        base.Awake();
        Body = gameObject.GetComponent<DeadBody>();
        MainObject = gameObject;
    }
}

[RegisterInIl2Cpp]
public sealed class SoulCollectibleLoose(nint cppPtr) : SoulCollectibleObject(cppPtr)
{
    public void Awake()
    {
        base.Awake();
        MainObject = gameObject;
        gameObject.tag = "LooseSoul";
    }
    public override void Clear(bool fullClear)
    {
        if (!fullClear)
        {
            _collectableSouls.Remove(this);
        }

        if (MainObject)
        {
            Destroy(MainObject);
        }
    }
}

public abstract class SoulCollectibleObject(nint cppPtr) : MonoBehaviour(cppPtr)
{
    public static readonly List<SoulCollectibleObject> _collectableSouls = [];
    public PlayerControl Player { get; private set; }
    public bool WasCollected { get; set; }
    public GameObject MainObject;

    public void Awake()
    {
        _collectableSouls.Add(this);
    }

    [MethodRpc((uint)TownOfUsRpc.CollectSoul)]
    public static void RpcCollectSoul(PlayerControl collector, int id)
    {
        if (collector.Data.Role is SoulCollectorRole scRole)
        {
            scRole.NumberOfSouls++;
        }
        var collectible = _collectableSouls.FirstOrDefault(x => x.Player && x.Player.PlayerId == id);
        if (collectible == null)
        {
            return;
        }
        collectible.Collect();
    }
    public virtual void Collect()
    {
        WasCollected = true;
    }

    public virtual void SetUpSoul(PlayerControl victim)
    {
        Player = victim;
    }
    public virtual void Clear(bool fullClear)
    {
        if (!fullClear)
        {
            _collectableSouls.Remove(this);
        }

        if (MainObject)
        {
            Destroy(MainObject);
        }
    }

    public static void ClearAll(bool fullClear = false)
    {
        _collectableSouls.Do(x =>
        {
            x.Clear(fullClear);
        });
        if (fullClear)
        {
            _collectableSouls.Clear();
        }
    }
}
