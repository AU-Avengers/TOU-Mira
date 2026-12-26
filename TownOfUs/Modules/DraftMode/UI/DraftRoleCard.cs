using UnityEngine;

namespace TownOfUs.Modules.DraftMode
{
    public sealed class DraftRoleCard
    {
        public string RoleName { get; }
        public string TeamName { get; }
        public Sprite Icon { get; }
        public Color Color { get; }
        public Color TeamColor { get; }
        public int Index { get; }
        public string Description { get; }

        public DraftRoleCard(string roleName, string teamName, Sprite icon, Color color, Color teamColor, int index, string description = "")
        {
            RoleName = roleName;
            TeamName = teamName;
            Icon = icon;
            Color = color;
            TeamColor = teamColor;
            Index = index;
            Description = description;
        }
    }
}

