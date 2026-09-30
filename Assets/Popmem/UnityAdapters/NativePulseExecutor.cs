using System;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;

namespace Popmem.UnityAdapters
{
    public sealed class NativePulseExecutor : IEventExecutor
    {
        readonly Transform root; readonly Material shared; Transform visual; Renderer renderer; EventCall running; double onset;
        public string InstanceId { get; set; } = "";
        public bool IsExecuting { get { return running!=null; } }
        public Bounds VisualBounds { get { return renderer.bounds; } }
        public NativePulseExecutor(Transform root,Material shared) { this.root=root;this.shared=shared; }
        public CapabilityStatus Capability(EventCall call) { return Calls.PulseCapability(call); }
        public CapabilityStatus Start(EventCall call,PoseRecord site)
        {
            Validate.Event(call,120);if(Capability(call)!=CapabilityStatus.Available)return CapabilityStatus.Unsupported;
            Guard.Require(running==null,"event-already-started","one reference event per executor");
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Reference roadside pulse (visual only)";go.transform.SetParent(root,false);
            var col=go.GetComponent<Collider>();col.enabled=false;UnityEngine.Object.Destroy(col);
            go.transform.position=NativePose.Position(site)+Vector3.up;renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=shared;
            var block=new MaterialPropertyBlock();block.SetColor("_Color",Color.magenta);go.GetComponent<Renderer>().SetPropertyBlock(block);
            running=call;visual=go.transform;onset=double.NaN;return CapabilityStatus.Available;
        }
        public void Tick(double simulationSeconds)
        {
            if(running==null)return;if(double.IsNaN(onset))onset=simulationSeconds;
            double elapsed=Math.Max(0,simulationSeconds-onset);
            visual.localScale=Vector3.one*(float)(1+running.amplitude*Math.Sin(2*Math.PI*elapsed/running.period_s));
            if(elapsed>=running.expected_duration_s) { visual.localScale=Vector3.one;running=null; }
        }
        public void Cancel(string callId,string reason)
        { if(running!=null&&running.call_id==callId) { running=null;if(visual!=null)UnityEngine.Object.Destroy(visual.gameObject); } }
        public void Dispose() { running=null;if(visual!=null)UnityEngine.Object.Destroy(visual.gameObject); }
    }
}
