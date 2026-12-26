using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Options;
using UnityEngine;


namespace TownOfUs.Modules.DraftMode
{
    public static class DraftUiManager
    {
        public static List<DraftRoleCard> BuildCards(List<ushort> roleIds)
        {
            var cards = new List<DraftRoleCard>();
            for (int i = 0; i < roleIds.Count; i++)
            {
                ushort id = roleIds[i];
                var role = ResolveRole(id);

                string displayName;
                string team;
                Sprite icon;
                Color color;
                Color teamColor;
                string description;

                if (role)
                {
                    displayName = role.GetRoleName();
                    team = MiscUtils.GetParsedRoleAlignment(role);
                    icon = role.GetRoleIcon();
                    color = role.TeamColor;
                    teamColor = MiscUtils.GetRoleFactionColor(role, true);
                    description = GetRoleDescription(role);
                }
                else
                {
                    displayName = MiraLocaleManager.Get("TouDraftUnknownRoleLabel", "Role <id>").Replace("<id>", id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    team = MiraLocaleManager.Get("TouDraftUnknownTeamLabel", "Unknown");
                    icon = TouRoleIcons.RandomAny;
                    color = Color.white;
                    teamColor = Color.white;
                    description = string.Empty;
                }

                cards.Add(new DraftRoleCard(displayName, team, icon, color, teamColor, i, description));
            }

            var roleOpts = OptionGroupSingleton<RoleOptions>.Instance;
            if (roleOpts.ShowRandomOption)
                cards.Add(new DraftRoleCard(
                    MiraLocaleManager.Get("Random"), MiraLocaleManager.Get("Random"),
                    TouRoleIcons.RandomAny,
                    Color.white,
                    Color.white,
                    roleIds.Count,
                    MiraLocaleManager.Get("TouDraftRandomDescription", "Locks in a completely random role for you.")));
            return cards;
        }

        public static string GetRoleDescription(RoleBehaviour role)
        {
            if (!role) return string.Empty;
            if (DraftRolePool.IsVanillaRole((ushort)role.Role))
            {
                return $"Just a regular {role.GetRoleName()}";
            }

            try
            {
                string s = role.BlurbLong;
                if (string.IsNullOrWhiteSpace(s)) s = role.Blurb;
                return s ?? string.Empty;
            }
            catch { return string.Empty; }
        }

        public static RoleBehaviour ResolveRole(ushort roleId)
        {
            if (roleId == DraftRolePool.HiddenRoleId) return null!;

            try
            {
                var roleType = (RoleTypes)roleId;
                return MiscUtils.GetRegisteredRole(roleType) ??
                    (DraftRolePool.IsVanillaRole(roleId) ? RoleManager.Instance.GetRole(roleType) : null)!;
            }
            catch
            {
                return null!;
            }
        }

    }
}