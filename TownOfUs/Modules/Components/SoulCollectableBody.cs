using HarmonyLib;
using MiraAPI.Modifiers;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Attributes;
using TownOfUs.Modifiers.Neutral;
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
    public override void SetUpSoul(PlayerControl victim)
    {
        base.SetUpSoul(victim);
        SoulObject = Instantiate(GetSoulPrefab(victim.PlayerId), transform);
        SoulObject.transform.localPosition = new Vector3(-0.4f, 0.5f);
        SoulObject.transform.localScale = new Vector3(0.4f / transform.localScale.x, 0.4f / transform.localScale.y, 1);
        SoulSprite = SoulObject.transform.GetChild(0).GetComponent<SpriteRenderer>();
        SoulSprite.color = SoulSprite.color.SetAlpha(0);
        if (PlayerControl.LocalPlayer.Data.Role is SoulCollectorRole)
        {
            Coroutines.Start(MiscUtils.FadeInToTarget(SoulSprite, 0.65f));
        }
    }

    public override void Collect()
    {
        base.Collect();
        if (PlayerControl.LocalPlayer.Data.Role is SoulCollectorRole)
        {
            Coroutines.Start(MiscUtils.FadeOutToTarget(SoulSprite, 0.35f));
        }
    }

    public override void PostClear(bool fullClear)
    {
        if (WasCollected && !fullClear)
        {
            SoulCollectibleLoose.CreateLooseSoul(transform.position + new Vector3(0, 0.2f), Player);
        }
        base.PostClear(fullClear);
    }
}

[RegisterInIl2Cpp]
public sealed class SoulCollectibleLoose(nint cppPtr) : SoulCollectibleObject(cppPtr)
{
    public static void CreateLooseSoul(Vector3 position, PlayerControl victim)
    {
        Warning($"Created loose soul for {victim.Data.PlayerName}");
        var soul = Instantiate(GetSoulPrefab(victim.PlayerId));
        var comp = soul.AddComponent<SoulCollectibleLoose>();
        comp.SoulObject = soul;
        comp.SetUpSoul(victim);
        soul.transform.position = position;
    }
    public void Awake()
    {
        base.Awake();
        MainObject = gameObject;
        SoulSprite = transform.GetChild(0).GetComponent<SpriteRenderer>();
    }
}

public abstract class SoulCollectibleObject(nint cppPtr) : MonoBehaviour(cppPtr)
{
    public static readonly List<SoulCollectibleObject> _collectableSouls = [];
    public static readonly List<SoulCollectibleObject> _soulsToRemove = [];
    public PlayerControl Player { get; set; }
    public bool WasCollected { get; set; }
    public GameObject MainObject;
    public GameObject SoulObject;
    public SpriteRenderer SoulSprite;

    public static GameObject GetSoulPrefab(int playerId)
    {
        switch (playerId % 2)
        {
            case 1:
                return TouAssets.LooseSoul2;
            default:
                return TouAssets.LooseSoul1;
        }
    }
    public void Awake()
    {
        _collectableSouls.Add(this);
    }

    public void OnDestroy()
    {
        _collectableSouls.Remove(this);
    }

    [MethodRpc((uint)TownOfUsRpc.CollectSoul)]
    public static void RpcCollectSoul(PlayerControl collector, int id)
    {
        if (collector.Data.Role is SoulCollectorRole scRole)
        {
            scRole.NumberOfSouls++;
            if (scRole.ShowOutfit)
            {
                scRole.PlayCollectAnimation();
            }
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
        if (Player.TryGetModifier<ReapedModifier>(out var mod))
        {
            mod.WasCollected = true;
        }
    }

    public virtual void SetUpSoul(PlayerControl victim)
    {
        Player = victim;
        if (victim.TryGetModifier<ReapedModifier>(out var mod))
        {
            WasCollected = mod.WasCollected;
        }
    }
    public virtual void Clear(bool fullClear)
    {
        if (!fullClear)
        {
            _soulsToRemove.Add(this);
        }
    }
    public virtual void PostClear(bool fullClear)
    {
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
        _soulsToRemove.Do(x =>
        {
            x.PostClear(fullClear);
        });
        _soulsToRemove.Clear();
        if (fullClear)
        {
            _collectableSouls.Clear();
        }
    }
}
