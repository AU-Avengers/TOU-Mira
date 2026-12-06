using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Interfaces;
using TownOfUs.Roles;
using UnityEngine;

namespace TownOfUs.Modules.Components;

public sealed class GuesserMenu : CustomPaginableMenu
{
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

            var newRoleList = roles.Concat(guessableRoles).OrderBy(x =>
                LocalSettingsTabSingleton<TouLocalTabPreferences>.Instance.SortGuessingByAlignmentToggle.Value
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

            RegisterPanels(
                newRoleList,
                onRoleClick!,
                Utilities.Extensions.SetRole,
                (shapeshifterPanel, role) => new MenuEntry(shapeshifterPanel, role.GetRoleName())
            );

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

    [HideFromIl2Cpp]
    public void Begin(Func<RoleBehaviour, bool> roleMatch, Action<RoleBehaviour> onRoleClick,
        Func<BaseModifier, bool>? modifierMatch = null, Action<BaseModifier>? onModifierClick = null)
    {
        Begin(() =>
        {
            var roles = MiscUtils.GetPotentialRoles().Where(roleMatch);

            var guessableRoles = MiscUtils.AllRoles.Where(roleMatch)
                                .Where(x => x is IGuessable { CanBeGuessed: true } && !roles.Contains(x));

            var newRoleList = roles.Concat(guessableRoles).OrderBy(x =>
            LocalSettingsTabSingleton<TouLocalTabPreferences>.Instance.SortGuessingByAlignmentToggle.Value
                ? MiscUtils.GetParsedRoleAlignment(x) + x.GetRoleName()
                : x.GetRoleName());

            RegisterPanels(
                newRoleList,
                onRoleClick!,
                Utilities.Extensions.SetRole,
                (shapeshifterPanel, role) => new MenuEntry(shapeshifterPanel, role.GetRoleName())
            );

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
}
