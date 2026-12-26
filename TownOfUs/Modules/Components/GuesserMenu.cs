using Il2CppInterop.Runtime.Attributes;
using AmongUs.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Interfaces;
using TownOfUs.Roles;
using UnityEngine;

namespace TownOfUs.Modules.Components;

public sealed class GuesserMenu : CustomPaginableMenu
{
    private sealed record GuessMenuEntry(RoleBehaviour? Role, RoleAlignment? Alignment);

    protected override string Name => "Guesser";
    protected override TextBoxTMP? PrefabTextbox => TouAssets.WikiPrefab.LoadAsset().GetComponentInChildren<TextBoxTMP>(true);

    public static GuesserMenu Create()
    {
        return Create<GuesserMenu>();
    }

    [HideFromIl2Cpp]
    public void BeginWithExtra(bool hasNoneChoice, Func<RoleAlignment, bool> alignmentMatch, Func<RoleBehaviour, bool> roleMatch, Action<RoleBehaviour> onRoleClick,
        Func<BaseModifier, bool>? modifierMatch = null, Action<BaseModifier>? onModifierClick = null, Action<int>? noneMatch = null, Action<RoleAlignment>? onAlignmentClick = null)
    {
        Begin(() =>
        {
            var roles = MiscUtils.GetPotentialRoles().Where(roleMatch);

            var guessableRoles = MiscUtils.AllRoles.Where(roleMatch)
                .Where(x => x is IGuessable { CanBeGuessed: true } && !roles.Contains(x));

            var sortByAlignment =
                LocalSettingsTabSingleton<TouLocalTabPreferences>.Instance.SortGuessingByAlignmentToggle.Value;
            var newRoleList = roles.Concat(guessableRoles).OrderBy(x =>
                sortByAlignment
                    ? MiscUtils.GetParsedRoleAlignment(x) + x.GetRoleName()
                    : x.GetRoleName());

            if (hasNoneChoice && noneMatch != null)
            {
                IEnumerable<int> fakedEntry = [0];
                RegisterPanels(
                    fakedEntry,
                    noneMatch,
                    Utilities.Extensions.SetNone,
                    (shapeshifterPanel, _) => new MenuEntry(shapeshifterPanel, "0")
                );
            }

            if (sortByAlignment && onAlignmentClick != null)
            {
                var guessEntries = newRoleList
                    .Select(role => new GuessMenuEntry(role, null))
                    .Concat(Enum.GetValues<RoleAlignment>()
                        .Where(alignmentMatch)
                        .Select(alignment => new GuessMenuEntry(null, alignment)))
                        .OrderBy(GetAlignmentGuessSortGroup)
                        .ThenBy(entry => entry.Alignment is { } alignment
                            ? MiscUtils.GetParsedRoleAlignment(alignment)
                            : MiscUtils.GetParsedRoleAlignment(entry.Role!))
                    .ThenBy(entry => entry.Alignment.HasValue ? 0 : 1)
                    .ThenBy(entry => entry.Role?.GetRoleName(), StringComparer.Ordinal);

                RegisterPanels(
                    guessEntries,
                    entry =>
                    {
                        if (entry?.Role is { } role)
                        {
                            onRoleClick(role);
                        }
                        else if (entry?.Alignment is { } alignment)
                        {
                            onAlignmentClick(alignment);
                        }
                    },
                    (shapeshifterPanel, index, entry, onClick) =>
                    {
                        if (entry.Role is { } role)
                        {
                            Utilities.Extensions.SetRole(shapeshifterPanel, index, role, onClick);
                            return;
                        }

                        SetAlignmentPanel(shapeshifterPanel, index, entry.Alignment!.Value, onClick);
                    },
                    (shapeshifterPanel, entry) => new MenuEntry(
                        shapeshifterPanel,
                        entry.Alignment is { } alignment
                            ? MiscUtils.GetParsedRoleAlignment(alignment)
                            : entry.Role!.GetRoleName()));
            }
            else
            {
                RegisterPanels(
                    newRoleList,
                    onRoleClick!,
                    Utilities.Extensions.SetRole,
                    (shapeshifterPanel, role) => new MenuEntry(shapeshifterPanel, role.GetRoleName())
                );

                if (onAlignmentClick != null)
                {
                    RegisterPanels(
                        Enum.GetValues<RoleAlignment>().Where(alignmentMatch),
                        onAlignmentClick,
                        SetAlignmentPanel,
                        (shapeshifterPanel, alignment) => new MenuEntry(
                            shapeshifterPanel, MiscUtils.GetParsedRoleAlignment(alignment)));
                }
            }

            if (modifierMatch != null && onModifierClick != null)
            {
                RegisterPanels(
                    MiscUtils.AllModifiers.Where(modifierMatch).OrderBy(x => x.ModifierName),
                    onModifierClick!,
                    Utilities.Extensions.SetModifier,
                    (shapeshifterPanel, modifier) => new MenuEntry(shapeshifterPanel, modifier.ModifierName)
                );
            }

            foreach (var shapeshifterPanel in EntryPanels)
            {
                var highlight = shapeshifterPanel.gameObject.transform.FindChild("Nameplate").FindChild("Highlight");
                highlight.FindChild("ShapeshifterIcon").gameObject.SetActive(false);
                highlight.GetComponent<SpriteRenderer>().transform.GetChild(0).gameObject.SetActive(false);
            }
        });
    }

    private static int GetAlignmentGuessSortGroup(GuessMenuEntry entry)
    {
        if (entry.Alignment is { } alignment)
        {
            return alignment.ToString().StartsWith("Impostor", StringComparison.Ordinal) ? 1 : 3;
        }

        var role = entry.Role!;
        if (role.IsCrewmate())
        {
            return 0;
        }

        return role.IsImpostor() ? 2 : 4;
    }

    private static void SetAlignmentPanel(
        ShapeshifterPanel shapeshifterPanel, int index, RoleAlignment alignment, Action onClick)
    {
        var isImpostor = alignment.ToString().StartsWith("Impostor", StringComparison.Ordinal);
        var baseRole = RoleManager.Instance.GetRole(isImpostor ? RoleTypes.Impostor : RoleTypes.Crewmate);
        Utilities.Extensions.SetRole(shapeshifterPanel, index, baseRole, onClick);
        shapeshifterPanel.NameText.text = MiscUtils.GetParsedRoleAlignment(alignment);
        shapeshifterPanel.NameText.color = isImpostor ? TownOfUsColors.Impostor : TownOfUsColors.Neutral;
        shapeshifterPanel.transform.FindChild("RoleIcon").GetComponent<SpriteRenderer>().sprite =
            (isImpostor ? TouRoleIcons.Impostor : TouRoleIcons.Neutral).LoadAsset();
    }

    [HideFromIl2Cpp]
    public void Begin(Func<RoleBehaviour, bool> roleMatch, Action<RoleBehaviour> onRoleClick,
        Func<BaseModifier, bool>? modifierMatch = null, Action<BaseModifier>? onModifierClick = null)
    {
        BeginWithExtra(false, _ => false, roleMatch, onRoleClick, modifierMatch, onModifierClick);
    }

    public static bool IsCorrectAlignmentGuess(PlayerControl player, RoleAlignment alignment)
    {
        static bool Matches(RoleBehaviour role, RoleAlignment guess) => role.GetRoleAlignment() == guess;

        var activeRole = player.Data.Role;
        if (!player.TryGetModifierOfType<ICachedRole>(out var cachedMod))
        {
            return Matches(activeRole, alignment);
        }

        return cachedMod.GuessMode switch
        {
            CacheRoleGuess.ActiveRole => Matches(activeRole, alignment),
            CacheRoleGuess.CachedRole => Matches(cachedMod.CachedRole, alignment),
            _ => Matches(activeRole, alignment) || Matches(cachedMod.CachedRole, alignment)
        };
    }

}
