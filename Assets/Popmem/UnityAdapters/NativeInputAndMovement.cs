using System;
using System.Collections.Generic;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Popmem.UnityAdapters
{
    public sealed class UnityClock : IClock
    { public double MonotonicSeconds { get { return Time.realtimeSinceStartupAsDouble; } } public DateTimeOffset UtcNow { get { return DateTimeOffset.UtcNow; } } }
    public static class NativePose
    {
        public static Vector3 Position(PoseRecord pose) { return new Vector3((float)pose.x_m,(float)pose.y_m,(float)pose.z_m); }
        public static PoseRecord Read(Transform transform) { var p=transform.position; return new PoseRecord(p.x,p.y,p.z,transform.eulerAngles.y); }
    }
    // Owns only driving actions. UI Toolkit keeps its native project-wide UI input and text events.
    public sealed class KeyboardDriverInput : IDriverInput
    {
        readonly InputAction throttle=new InputAction("Accelerate",InputActionType.Value,"<Keyboard>/w");
        readonly InputAction brake=new InputAction("Brake",InputActionType.Value,"<Keyboard>/s");
        readonly InputAction handbrake=new InputAction("BrakeSpace",InputActionType.Value,"<Keyboard>/space");
        readonly InputAction steer=new InputAction("Steer",InputActionType.Value);
        bool enabled,disposed;
        public KeyboardDriverInput()
        { steer.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/a").With("Positive","<Keyboard>/d"); }
        public void SetEnabled(bool value)
        {
            if(disposed||value==enabled) return; enabled=value;
            foreach(var action in new[]{throttle,brake,handbrake,steer}) { if(value) action.Enable(); else action.Disable(); }
        }
        public DriverRequest Read()
        {
            if(!enabled||disposed) return new DriverRequest();
            return new DriverRequest { throttle=throttle.ReadValue<float>(),brake=Math.Max(brake.ReadValue<float>(),handbrake.ReadValue<float>()),steer=steer.ReadValue<float>() };
        }
        public void Dispose() { if(disposed)return; SetEnabled(false); disposed=true; throttle.Dispose();brake.Dispose();handbrake.Dispose();steer.Dispose(); }
    }
    // DUMMY SCRIPTED TEST DRIVER. Commands the SAME input/mover boundary, never teleports on the nominal route.
    // The small fixed waypoint list is not a route solver or realistic FSD.
    public sealed class ScriptedFixtureDriver : IDriverInput
    {
        readonly Func<VehicleSample> measure; readonly Func<CheckpointState> state; readonly SignalPlan signal;
        readonly List<PoseRecord> targets=new List<PoseRecord>(); int target; bool enabled;
        public ScriptedFixtureDriver(Func<VehicleSample> measure,Func<CheckpointState> state,DriveManifest plan)
        {
            this.measure=measure;this.state=state;signal=plan.content.signals[0];
            double[] coordinates=plan.content.direction==TravelDirection.AtoB?new[]{40d,57d,60d,120d}:new[]{63d,60d,40d,0d};
            foreach(double s in coordinates) targets.Add(FixtureWorld.At(s));
            // Restore begins at the last safe point; discard already passed targets by explicit travel direction.
            double current=state().safe_s_m;
            while(target<targets.Count-1 && (plan.content.direction==TravelDirection.AtoB?coordinates[target]<current-.1:coordinates[target]>current+.1)) target++;
        }
        public void SetEnabled(bool value) { enabled=value; }
        public DriverRequest Read()
        {
            if(!enabled) return new DriverRequest();
            var m=measure();var c=state();var pos=NativePose.Position(m.pose);var goal=NativePose.Position(targets[target]);
            Vector3 delta=goal-pos;delta.y=0;
            if(delta.magnitude<.7f&&m.speed_mps<.8&&target<targets.Count-1) { target++;goal=NativePose.Position(targets[target]);delta=goal-pos;delta.y=0; }
            double angle=Mathf.DeltaAngle((float)m.pose.yaw_deg,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
            bool nearSignal=Math.Abs(c.actual_s_m-signal.s_m)<5 && !c.signal.crossed;
            bool stopForSignal=nearSignal&&!Signals.PlayerAllowed(signal,c.clock.simulation_s);
            bool brake=stopForSignal||Math.Abs(angle)>15||delta.magnitude<Math.Max(.5,m.speed_mps*m.speed_mps/20+.3);
            return new DriverRequest { steer=Math.Max(-1,Math.Min(1,angle/15)),throttle=brake?0:1,brake=brake?1:0 };
        }
        public void Dispose() { enabled=false; }
    }
}
