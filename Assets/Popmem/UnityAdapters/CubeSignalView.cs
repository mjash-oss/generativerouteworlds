using System;
using Popmem.Domain;
using UnityEngine;

namespace Popmem.UnityAdapters
{
    public sealed class CubeSignalView : MonoBehaviour
    {
        Transform cube,actor; Renderer renderer; MaterialPropertyBlock properties; SignalPlan plan;
        public RightOfWay AuthoritativeState { get; private set; }
        public void Initialize(SignalPlan value,Material shared)
        {
            plan=value;cube=Make("STOP / GO cube",PrimitiveType.Cube,shared,transform);renderer=cube.GetComponent<Renderer>();properties=new MaterialPropertyBlock();
            actor=Make("DUMMY waypoint actor; shared right-of-way",PrimitiveType.Capsule,shared,transform);actor.localScale=new Vector3(.5f,.7f,.5f);
        }
        static Transform Make(string name,PrimitiveType type,Material shared,Transform parent)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);var col=go.GetComponent<Collider>();col.enabled=false;Destroy(col);go.GetComponent<Renderer>().sharedMaterial=shared;return go.transform;
        }
        public void Render(double simulationSeconds)
        {
            AuthoritativeState=Signals.State(plan,simulationSeconds);bool go=AuthoritativeState==RightOfWay.Player;
            cube.localPosition=go?new Vector3(0,4,0):new Vector3(0,2,0);cube.localScale=Vector3.one*(go?.55f:1.5f);
            cube.localRotation=go?Quaternion.identity:Quaternion.Euler(0,(float)((simulationSeconds*90)%360),0);
            properties.Clear();properties.SetColor("_Color",go?Color.green:Color.red);renderer.SetPropertyBlock(properties);
            // Shared permission, not cube geometry, gates the dummy actor. Pure visual actor has no collision authority.
            double cycle=plan.actor_go_s+plan.player_go_s+2*plan.clearance_s;
            double phase=(simulationSeconds+plan.phase_offset_s)%cycle;
            float x=AuthoritativeState==RightOfWay.Actor?Mathf.Lerp(-4,4,(float)(phase/plan.actor_go_s)):-4;
            actor.localPosition=new Vector3(x,.8f,0);
        }
    }
}
