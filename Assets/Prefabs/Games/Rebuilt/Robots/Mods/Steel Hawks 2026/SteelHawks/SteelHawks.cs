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

    [Header("Hood")]
    [SerializeField] private GenericJoint hood;
    [SerializeField] private PidConstants hoodPid;
    [SerializeField] private RebuiltInterpolation hubHoodInterpolation;
    [SerializeField] private RebuiltInterpolation passHoodInterpolation;
    [Tooltip("Real robot hood angle (deg) the CAD model is posed at")]
    [SerializeField] private float hoodCadAngle = 80f;
    [SerializeField] private float hoodStowAngle = 80f;
    [SerializeField] private float manualShotHoodAngle = 65f;
    [SerializeField] private Vector2 hoodLimits = new Vector2(40f, 80f);
    [SerializeField] private bool flipHood;
    [SerializeField] private float hoodTolerance = 1f;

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

    [Header("Real Robot LUT")]
    [Tooltip("Overwrite the hub hood + flywheel tables with loadLUTSolved()")]
    [SerializeField] private bool useRobotLut = true;
    [Tooltip("Wheel m/s to RPM: 60 / (2 * pi * 0.0508 m)")]
    [SerializeField] private float rpmPerMps = 187.97f;
    [Tooltip("Sim fudge factor on the converted RPM")]
    [SerializeField] private float flywheelLutScale = 1.4f;

    private static readonly float[] LutDistance = { 1.743f, 2.380f, 3.016f, 3.653f, 4.290f, 4.927f, 5.563f, 6.200f };
    private static readonly float[] LutFlywheelMps = { 11.97f, 10.49f, 11.07f, 11.75f, 12.40f, 13.02f, 13.70f, 14.32f };
    private static readonly float[] LutHoodDeg = { 78f, 65f, 61f, 58f, 56f, 53f, 53f, 51f };

    private bool _mapBuilt;
    private Alliance _mapAlliance;
    private bool _inAllianceZone;
    private bool _intakeDeployed;
    private float _intakeTarget;
    private float _hoodTarget;

    protected override void Init()
    {
        base.Init();
        turret.SetPid(turretPid);
        hood.SetPid(hoodPid);
        intakeSlider.SetPid(intakePid);
        if (useRobotLut)
        {
            LoadRobotLut();
        }
        InitializeTargets();
        _intakeDeployed = false;
        _intakeTarget = 0f;
        _hoodTarget = hoodStowAngle;
        Scheduler.AddProtectedSystem(UpdateJoints);
        Scheduler.AddLateRecursive(UpdatePids);
    }

    private void LoadRobotLut()
    {
        var flywheel = new DistanceValue[LutDistance.Length];
        var hoodMap = new DistanceValue[LutDistance.Length];
        for (int i = 0; i < LutDistance.Length; i++)
        {
            flywheel[i] = new DistanceValue { distance = LutDistance[i], value = LutFlywheelMps[i] * rpmPerMps * flywheelLutScale };
            hoodMap[i] = new DistanceValue { distance = LutDistance[i], value = LutHoodDeg[i] };
        }
        hubFlywheelInterpolation.interpolationMap = flywheel;
        hubHoodInterpolation.interpolationMap = hoodMap;
    }

    private void InitializeTargets()
    {
        turret.Initialize(this);
        hubFlywheelInterpolation.Initialize(this);
        passFlywheelInterpolation.Initialize(this);
        hubHoodInterpolation.Initialize(this);
        passHoodInterpolation.Initialize(this);
        _mapAlliance = Alliance;
        _mapBuilt = true;
    }

    private void UpdatePids()
    {
        turret.UpdatePid(turretPid);
        hood.UpdatePid(hoodPid);
        intakeSlider.UpdatePid(intakePid);
    }

    private void UpdateJoints()
    {
        if (!_mapBuilt || Alliance != _mapAlliance)
        {
            InitializeTargets();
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

        hood.SetTargetAngle(HoodJointAngle(_hoodTarget)).withAxis(JointAxis.Z);
    }

    private float HoodJointAngle(float realAngle)
    {
        float clamped = Mathf.Clamp(realAngle, hoodLimits.x, hoodLimits.y);
        float delta = clamped - hoodCadAngle;
        return flipHood ? -delta : delta;
    }

    private bool HoodAtAngle()
    {
        return Mathf.Abs(Mathf.DeltaAngle(hood.GetAngle(), HoodJointAngle(_hoodTarget))) <= hoodTolerance;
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
            passHoodInterpolation.SetPassMapClosest();
        }
        else
        {
            turret.SetDefaultMap(GenericTurret.DefaultMap.Hub);
            hubFlywheelInterpolation.SetDefaultMap(DefaultMap.Hub);
            hubHoodInterpolation.SetDefaultMap(DefaultMap.Hub);
        }
    }

    protected override void NeutralZone()
    {
        _inAllianceZone = false;
        turret.SetPassMapClosest();
        passFlywheelInterpolation.SetPassMapClosest();
        passHoodInterpolation.SetPassMapClosest();
    }

    protected override void Intaking()
    {
        _hoodTarget = hoodStowAngle;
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
            _hoodTarget = manualShotHoodAngle;
        }
        else if (AutoPass || !_inAllianceZone)
        {
            rpm = passFlywheelInterpolation.Interpolate();
            _hoodTarget = passHoodInterpolation.Interpolate();
        }
        else
        {
            rpm = hubFlywheelInterpolation.Interpolate();
            _hoodTarget = hubHoodInterpolation.Interpolate();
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
        _hoodTarget = hoodStowAngle;
        intakeRollers?.Stop();
        spindexerRollers?.Stop();
        kickerRollers?.Stop();
        shooterRollers?.Stop();
    }

    protected override bool Aligned()
    {
        return Mathf.Abs(turret.GetError()) < turretTolerance
            && HoodAtAngle()
            && shooterRollers != null
            && shooterRollers.AtSpeed();
    }
}
