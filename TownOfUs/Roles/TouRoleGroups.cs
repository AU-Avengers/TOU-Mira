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

    public static RoleOptionsGroup CrewGhost { get; } = new("TouRoleGroupCrewGhost", TownOfUsColors.Crewmate, -36);
    public static RoleOptionsGroup CrewAfterlife { get; } = new("TouRoleGroupCrewAfterlife", TownOfUsColors.Crewmate, -35);
    public static RoleOptionsGroup CrewInvest { get; } = new("TouRoleGroupCrewInvestigative", TownOfUsColors.Crewmate, -34);
    public static RoleOptionsGroup CrewKiller { get; } = new("TouRoleGroupCrewKilling", TownOfUsColors.Crewmate, -33);
    public static RoleOptionsGroup CrewProc { get; } = new("TouRoleGroupCrewProtective", TownOfUsColors.Crewmate, -32);
    public static RoleOptionsGroup CrewPower { get; } = new("TouRoleGroupCrewPower", TownOfUsColors.Crewmate, -31);
    public static RoleOptionsGroup CrewSup { get; } = new("TouRoleGroupCrewSupport", TownOfUsColors.Crewmate, -30);

    public static RoleOptionsGroup NeutralGhost { get; } = new("TouRoleGroupNeutralGhost", Color.gray, -15);
    public static RoleOptionsGroup NeutralAfterlife { get; } = new("TouRoleGroupNeutralAfterlife", Color.gray, -14);
    public static RoleOptionsGroup NeutralBenign { get; } = new("TouRoleGroupNeutralBenign", Color.gray, -13);
    public static RoleOptionsGroup NeutralEvil { get; } = new("TouRoleGroupNeutralEvil", Color.gray, -12);
    public static RoleOptionsGroup NeutralKiller { get; } = new("TouRoleGroupNeutralKilling", Color.gray, -11);
    public static RoleOptionsGroup NeutralOutlier { get; } = new("TouRoleGroupNeutralOutlier", Color.gray, -10);

    public static RoleOptionsGroup ImpGhost { get; } = new("TouRoleGroupImpGhost", TownOfUsColors.ImpSoft, -25);
    public static RoleOptionsGroup ImpAfterlife { get; } = new("TouRoleGroupImpAfterlife", TownOfUsColors.ImpSoft, -24);
    public static RoleOptionsGroup ImpConceal { get; } = new("TouRoleGroupImpConcealing", TownOfUsColors.ImpSoft, -23);
    public static RoleOptionsGroup ImpKiller { get; } = new("TouRoleGroupImpKilling", TownOfUsColors.ImpSoft, -22);
    public static RoleOptionsGroup ImpPower { get; } = new("TouRoleGroupImpPower", TownOfUsColors.ImpSoft, -21);
    public static RoleOptionsGroup ImpSup { get; } = new("TouRoleGroupImpSupport", TownOfUsColors.ImpSoft, -20);

    public static RoleOptionsGroup Other { get; } = new("TouRoleGroupOther", TownOfUsColors.Other, 0);

    public static RoleOptionsGroup TownOfPolusCrewmate { get; } = new("TouRoleGroupCrewmate", TownOfUsColors.Crewmate, -3);
    public static RoleOptionsGroup TownOfPolusNeutral { get; } = new("TouRoleGroupNeutral", Color.gray, -1);
    public static RoleOptionsGroup TownOfPolusImpostor { get; } = new("TouRoleGroupImpostor", TownOfUsColors.ImpSoft, -2);
}