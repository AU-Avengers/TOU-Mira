using MiraAPI.Roles;
using UnityEngine;

namespace TownOfUs.Roles;

public static class TouRoleGroups
{
    public static RoleOptionsGroup CrewHider { get; } = new("TouRoleGroupCrewHider", TownOfUsColors.Crewmate, -10);
    public static RoleOptionsGroup ImpSeeker { get; } = new("TouRoleGroupImpSeeker", TownOfUsColors.ImpSoft, -9);
    public static RoleOptionsGroup CrewBeliever { get; } = new("TouRoleGroupCrewBeliever", TownOfUsColors.Crewmate, -8);
    public static RoleOptionsGroup CrewObstinate { get; } = new("TouRoleGroupCrewObstinate", TownOfUsColors.Crewmate, -7);
    public static RoleOptionsGroup NeutralObstinate { get; } = new("TouRoleGroupNeutralObstinate", Color.gray, -6);
    public static RoleOptionsGroup ImpCultist { get; } = new("TouRoleGroupImpCultist", TownOfUsColors.ImpSoft, -5);
    public static RoleOptionsGroup ImpFollower { get; } = new("TouRoleGroupImpFollower", TownOfUsColors.ImpSoft, -4);

    public static RoleOptionsGroup FrenzyKiller { get; } = new("TouRoleGroupFrenzyKiller", Color.gray);

    public static RoleOptionsGroup CrewInvest { get; } = new("TouRoleGroupCrewInvestigative", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewKiller { get; } = new("TouRoleGroupCrewKilling", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewProc { get; } = new("TouRoleGroupCrewProtective", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewPower { get; } = new("TouRoleGroupCrewPower", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewSup { get; } = new("TouRoleGroupCrewSupport", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewGhost { get; } = new("TouRoleGroupCrewGhost", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup CrewAfterlife { get; } = new("TouRoleGroupCrewAfterlife", TownOfUsColors.Crewmate);

    public static RoleOptionsGroup NeutralBenign { get; } = new("TouRoleGroupNeutralBenign", Color.gray);
    public static RoleOptionsGroup NeutralEvil { get; } = new("TouRoleGroupNeutralEvil", Color.gray);
    public static RoleOptionsGroup NeutralOutlier { get; } = new("TouRoleGroupNeutralOutlier", Color.gray);
    public static RoleOptionsGroup NeutralKiller { get; } = new("TouRoleGroupNeutralKilling", Color.gray);
    public static RoleOptionsGroup NeutralGhost { get; } = new("TouRoleGroupNeutralGhost", Color.gray);
    public static RoleOptionsGroup NeutralAfterlife { get; } = new("TouRoleGroupNeutralAfterlife", Color.gray);

    public static RoleOptionsGroup ImpConceal { get; } = new("TouRoleGroupImpConcealing", TownOfUsColors.ImpSoft);
    public static RoleOptionsGroup ImpKiller { get; } = new("TouRoleGroupImpKilling", TownOfUsColors.ImpSoft);
    public static RoleOptionsGroup ImpPower { get; } = new("TouRoleGroupImpPower", TownOfUsColors.ImpSoft);
    public static RoleOptionsGroup ImpSup { get; } = new("TouRoleGroupImpSupport", TownOfUsColors.ImpSoft);
    public static RoleOptionsGroup ImpGhost { get; } = new("TouRoleGroupImpGhost", TownOfUsColors.ImpSoft);
    public static RoleOptionsGroup ImpAfterlife { get; } = new("TouRoleGroupImpAfterlife", TownOfUsColors.ImpSoft);

    public static RoleOptionsGroup Other { get; } = new("TouRoleGroupOther", TownOfUsColors.Other);

    public static RoleOptionsGroup TownOfPolusCrewmate { get; } = new("TouRoleGroupCrewmate", TownOfUsColors.Crewmate);
    public static RoleOptionsGroup TownOfPolusNeutral { get; } = new("TouRoleGroupNeutral", Color.gray);
    public static RoleOptionsGroup TownOfPolusImpostor { get; } = new("TouRoleGroupImpostor", TownOfUsColors.ImpSoft);
}