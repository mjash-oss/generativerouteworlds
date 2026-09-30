using System;
using Popmem.Domain;
using UnityEngine;

namespace Popmem.UnityAdapters
{
    public sealed class PrimitiveObjectView : MonoBehaviour
    {
        Transform visual; Renderer visualRenderer; MaterialPropertyBlock properties; BoxCollider safety;
        Vector3 baseScale; string classId;
        public string InstanceId { get; set; } = "";
        public Bounds VisualBounds { get { return visualRenderer.bounds; } }
        public Vector3 SafetySize { get { return safety.size; } }
        public Vector3 AppliedScale { get { return visual.localScale; } }
        public Color AppliedColour { get; private set; }
        public static PrimitiveObjectView Create(string classId,Material shared,Transform parent)
        {
            AppearanceEnvelope.For(classId); // unknown classes fail, not silently substituted.
            var root=new GameObject("QA "+classId+" object");root.transform.SetParent(parent,false);
            var view=root.AddComponent<PrimitiveObjectView>();view.classId=classId;
            view.safety=root.AddComponent<BoxCollider>();view.safety.center=new Vector3(0,.8f,0);view.safety.size=new Vector3(1.8f,1.7f,2.4f);
            PrimitiveType type=classId=="industrial"?PrimitiveType.Cube:classId=="commercial"?PrimitiveType.Capsule:PrimitiveType.Cylinder;
            var child=GameObject.CreatePrimitive(type);child.name="Appearance only (u scale, v brightness)";child.transform.SetParent(root.transform,false);
            var primitiveCollider=child.GetComponent<Collider>();primitiveCollider.enabled=false;Destroy(primitiveCollider);
            view.visual=child.transform;view.visual.localPosition=new Vector3(0,.8f,0);
            view.baseScale=classId=="industrial"?new Vector3(1.4f,1.2f,1.8f):new Vector3(1.2f,.65f,1.5f);
            view.visualRenderer=child.GetComponent<Renderer>();view.visualRenderer.sharedMaterial=shared;view.properties=new MaterialPropertyBlock();
            view.Apply(0.5,0.5);return view;
        }
        public void Apply(double u,double v)
        {
            var envelope=AppearanceEnvelope.For(classId);var rgb=envelope.Colour(v);
            visual.localScale=baseScale*(float)envelope.Scale(u);AppliedColour=new Color((float)rgb[0],(float)rgb[1],(float)rgb[2],1);
            properties.Clear();properties.SetColor("_Color",AppliedColour);visualRenderer.SetPropertyBlock(properties);
        }
        public void ResetForReuse()
        { InstanceId="";transform.localPosition=Vector3.zero;transform.localRotation=Quaternion.identity;Apply(.5,.5);gameObject.SetActive(false); }
        public void Realize(ObjectCall call)
        {
            Guard.Require(call.class_id==classId,"pool-class","a pooled primitive cannot silently change logical class");
            transform.SetPositionAndRotation(NativePose.Position(call.pose),Quaternion.Euler(0,(float)call.pose.yaw_deg,0));Apply(call.appearance_u,call.appearance_v);gameObject.SetActive(true);
        }
    }
}
