using Games.Rebuilt.Components;
using Games.Rebuilt.Robots;
using MoSimCore.Enums;
using MoSimLib;
using RobotFramework.Components;
using RobotFramework.Controllers.PidSystems;
using UnityEngine;

public class SteelHawks : RebuiltTurretRobot
{
    [Header("Turret")]
    [SerializeField] private GenericTurret turret;
    [SerializeField] private PidConstants turretPid;

    [Header("Rollers")]
    [SerializeField] private RollerGroup intakeRollers;
    [SerializeField] private RollerGroup spindexerRollers;
    [SerializeField] private RollerGroup kickerRollers;
    [SerializeField] private RollerGroup shooterRollers;

    [Header("Shooter")]
    [SerializeField] private RebuiltInterpolation hubFlywheelInterpolation;
    [SerializeField] private RebuiltInterpolation passFlywheelInterpolation;
    [SerializeField] private float intakeRpm = 2000f;
    [SerializeField] private float spindexerRpm = 600f;
    [SerializeField] private float kickerRpm = 1500f;
    [SerializeField] private float turretTolerance = 5f;

    private bool _mapBuilt;
    private Alliance _mapAlliance;
    private bool _inAllianceZone;

    protected override void Init()
    {
        base.Init();

        turret.SetPid(turretPid);
        hubFlywheelInterpolation.Initialize(this);
        passFlywheelInterpolation.Initialize(this);

        Scheduler.AddProtectedSystem(UpdateJoints);
        Scheduler.AddLateRecursive(UpdatePids);
    }

    private void UpdatePids()
    {
        turret.UpdatePid(turretPid);
    }

    private void UpdateJoints()
    {
        if (!_mapBuilt || Alliance != _mapAlliance)
        {
            turret.Initialize(this);
            _mapAlliance = Alliance;
            _mapBuilt = true;
        }

        turret.Align(RotateAction.ReadValue<float>());
    }

    protected override void HandleSwm()
    {
        if (rb != null && swmRef != null && swmRef.parent != null)
        {
            base.HandleSwm();
        }
    }

    protected override void AllianceZone()
    {
        _inAllianceZone = true;
        turret.SetDefaultMap(GenericTurret.DefaultMap.Hub);
        hubFlywheelInterpolation.SetDefaultMap(DefaultMap.Hub);
    }

    protected override void NeutralZone()
    {
        _inAllianceZone = false;
        turret.SetPassMapClosest();
        passFlywheelInterpolation.SetPassMapClosest();
    }

    protected override void Intaking()
    {
        intakeRollers?.SetRpm(intakeRpm);
        spindexerRollers?.SetRpm(spindexerRpm);
        kickerRollers?.Stop();
        shooterRollers?.Stop();
    }

    protected override void IntakingAndShooting()
    {
        intakeRollers?.SetRpm(intakeRpm);
        SpinUp();
    }

    protected override void Shooting()
    {
        intakeRollers?.Stop();
        SpinUp();
    }

    private void SpinUp()
    {
        float rpm = _inAllianceZone
            ? hubFlywheelInterpolation.Interpolate()
            : passFlywheelInterpolation.Interpolate();

        shooterRollers?.SetRpm(rpm);
        kickerRollers?.Stop();
        spindexerRollers?.Stop();
    }

    protected override void Feed()
    {
        kickerRollers?.SetRpm(kickerRpm);
        spindexerRollers?.SetRpm(spindexerRpm);
    }

    protected override void Idling()
    {
        intakeRollers?.Stop();
        spindexerRollers?.Stop();
        kickerRollers?.Stop();
        shooterRollers?.Stop();
    }

    protected override bool Aligned()
    {
        return Mathf.Abs(turret.GetError()) < turretTolerance && shooterRollers != null && shooterRollers.AtSpeed();
    }
}