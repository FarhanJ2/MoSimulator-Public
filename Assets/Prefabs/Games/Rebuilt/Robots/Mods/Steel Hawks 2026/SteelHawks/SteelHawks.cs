using Games.Rebuilt.Components;
using Games.Rebuilt.Robots;
using MoSimCore.Enums;
using MoSimLib;
using RobotFramework.Components;
using RobotFramework.Controllers.PidSystems;
using RobotFramework.Enums;
using UnityEngine;

public class SteelHawks : RebuiltTurretRobot
{
    [Header("Turret")]
    [SerializeField] private GenericTurret turret;
    [SerializeField] private PidConstants turretPid;

    [Header("Intake Slider")]
    [SerializeField] private GenericJoint intakeSlider;
    [SerializeField] private PidConstants intakePid;
    [SerializeField] private float intakeExtensionInches = 13f;
    [SerializeField] private bool stayDeployed = true;

    [Header("Rollers")]
    [SerializeField] private RollerGroup intakeRollers;
    [SerializeField] private RollerGroup spindexerRollers;
    [SerializeField] private RollerGroup kickerRollers;
    [SerializeField] private RollerGroup shooterRollers;

    [Header("Shooter")]
    [SerializeField] private RebuiltInterpolation hubFlywheelInterpolation;
    [SerializeField] private RebuiltInterpolation passFlywheelInterpolation;
    [SerializeField] private float manualShotRpm = 3000f;
    [SerializeField] private float intakeRpm = 2000f;
    [SerializeField] private float spindexerRpm = 600f;
    [SerializeField] private float kickerRpm = 1500f;
    [SerializeField] private float turretTolerance = 10f;

    private bool _mapBuilt;
    private Alliance _mapAlliance;
    private bool _inAllianceZone;
    private bool _intakeDeployed;
    private float _intakeTarget;

    protected override void Init()
    {
        base.Init();

        turret.SetPid(turretPid);
        intakeSlider.SetPid(intakePid);
        hubFlywheelInterpolation.Initialize(this);
        passFlywheelInterpolation.Initialize(this);

        _intakeDeployed = false;
        _intakeTarget = 0f;

        Scheduler.AddProtectedSystem(UpdateJoints);
        Scheduler.AddLateRecursive(UpdatePids);
    }

    private void UpdatePids()
    {
        turret.UpdatePid(turretPid);
        intakeSlider.UpdatePid(intakePid);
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

        if (IntakeAction || RobotSpecial)
        {
            _intakeDeployed = true;
        }
        else if (!stayDeployed)
        {
            _intakeDeployed = false;
        }

        _intakeTarget = _intakeDeployed ? intakeExtensionInches : 0f;
        intakeSlider.SetLinearTarget(_intakeTarget).withAxis(JointAxis.Z);
    }

    protected override void ShooterHandler()
    {
        bool manual = ManualShoot;
        bool pass = AutoPass;
        bool intakeAndShoot = RobotSpecial;
        bool shoot = OuttakeAction || manual || pass || intakeAndShoot;
        bool intake = IntakeAction || intakeAndShoot;

        if (shoot)
        {
            if (intake)
            {
                IntakingAndShooting();
            }
            else
            {
                Shooting();
            }

            if (manual || Aligned())
            {
                Feed();
            }
            else
            {
                HoldFeed(intake);
            }
        }
        else if (intake)
        {
            Intaking();
        }
        else
        {
            Idling();
        }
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

        if (AutoPass)
        {
            turret.SetPassMapClosest();
            passFlywheelInterpolation.SetPassMapClosest();
        }
        else
        {
            turret.SetDefaultMap(GenericTurret.DefaultMap.Hub);
            hubFlywheelInterpolation.SetDefaultMap(DefaultMap.Hub);
        }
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
        float rpm;
        if (ManualShoot)
        {
            rpm = manualShotRpm;
        }
        else if (AutoPass || !_inAllianceZone)
        {
            rpm = passFlywheelInterpolation.Interpolate();
        }
        else
        {
            rpm = hubFlywheelInterpolation.Interpolate();
        }

        shooterRollers?.SetRpm(rpm);
    }

    protected override void Feed()
    {
        kickerRollers?.SetRpm(kickerRpm);
        spindexerRollers?.SetRpm(spindexerRpm);
    }

    private void HoldFeed(bool intaking)
    {
        kickerRollers?.Stop();

        if (intaking)
        {
            spindexerRollers?.SetRpm(spindexerRpm);
        }
        else
        {
            spindexerRollers?.Stop();
        }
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
