using Games.Rebuilt.Robots;
using MoSimLib;
using RobotFramework.Components;
using RobotFramework.Controllers.PidSystems;
using UnityEngine;

public class SteelHawks : RebuiltTurretRobot
{
    [Header("Turret")]
    [SerializeField] private GenericTurret turret;
    [SerializeField] private PidConstants turretPid;

    protected override void Init()
    {
        base.Init();

        turret.Initialize(this);
        turret.SetPid(turretPid);

        Scheduler.AddProtectedSystem(UpdateJoints);
        Scheduler.AddLateRecursive(UpdatePids);
    }

    private void UpdatePids()
    {
        turret.UpdatePid(turretPid);
    }

    private void UpdateJoints()
    {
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
        turret.SetDefaultMap(GenericTurret.DefaultMap.Hub);
    }

    protected override void NeutralZone()
    {
        turret.SetPassMapClosest();
    }

    protected override bool Aligned()
    {
        return Mathf.Abs(turret.GetError()) < 5f;
    }
}