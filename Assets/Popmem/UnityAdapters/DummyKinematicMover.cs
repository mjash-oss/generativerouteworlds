using System;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;

namespace Popmem.UnityAdapters
{
    // DUMMY KINEMATIC TEST MOVER; no powertrain, tyre model, wheel feel, NWH or FSD.
    // Native CharacterController supplies contacts. Only the command-to-speed law is a fixture default.
    [RequireComponent(typeof(CharacterController))]
    public sealed class DummyKinematicMover : MonoBehaviour,IVehicleController
    {
        CharacterController controller; double commandedSpeed,measuredSpeed; DriverRequest last=new DriverRequest();
        public void Initialize(PoseRecord pose)
        {
            controller=GetComponent<CharacterController>(); controller.height=1.5f; controller.radius=.55f;
            controller.center=new Vector3(0,.8f,0); controller.stepOffset=.15f; controller.skinWidth=.02f;
            RestoreSafePose(pose);
        }
        public VehicleSample Measure() { return new VehicleSample { pose=NativePose.Read(transform),speed_mps=measuredSpeed,requested=JsonRecords.Copy(last),applied_assist="none;DUMMY-kinematic-contact-mover" }; }
        public void Step(DriverRequest requested,double dtSeconds)
        {
            Guard.Range(dtSeconds,0,.25,"native dt"); Guard.Range(requested.throttle,0,1,"throttle"); Guard.Range(requested.brake,0,1,"brake");Guard.Range(requested.steer,-1,1,"steer");
            if(controller==null) throw new ContractException("mover-not-ready","Initialize before Step");
            last=JsonRecords.Copy(requested); if(dtSeconds==0)return;
            commandedSpeed=Math.Max(0,Math.Min(8,commandedSpeed+(4*requested.throttle-12*requested.brake-1*(1-requested.throttle))*dtSeconds));
            transform.Rotate(0,(float)(requested.steer*75*dtSeconds),0,Space.World);
            Vector3 old=transform.position;
            controller.Move(transform.forward*(float)(commandedSpeed*dtSeconds)+Vector3.down*(float)(2*dtSeconds));
            Vector3 displacement=transform.position-old; displacement.y=0; measuredSpeed=displacement.magnitude/dtSeconds;
            if(measuredSpeed<commandedSpeed*.5) commandedSpeed=measuredSpeed;
        }
        public void RestoreSafePose(PoseRecord pose)
        {
            Guard.Pose(pose); if(controller==null)controller=GetComponent<CharacterController>();
            controller.enabled=false; transform.SetPositionAndRotation(NativePose.Position(pose),Quaternion.Euler(0,(float)pose.yaw_deg,0));
            commandedSpeed=0; measuredSpeed=0;last=new DriverRequest();controller.enabled=true;
        }
        public void Hold() { commandedSpeed=0; measuredSpeed=0; last=new DriverRequest(); }
    }
}
