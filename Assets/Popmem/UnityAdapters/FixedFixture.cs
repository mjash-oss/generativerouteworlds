using System;
using System.Collections.Generic;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;

namespace Popmem.UnityAdapters
{
    // Fixed authored scene realization, NOT a procedural environment/road generator.
    // Exactly the manifest's short polyline, wrong branch, three cores, two marked passages and QA grid.
    public sealed class FixedFixture : MonoBehaviour
    {
        Material shared; bool built; WorldManifest world;
        readonly Dictionary<string,PrimitiveObjectView> objects=new Dictionary<string,PrimitiveObjectView>(StringComparer.Ordinal);
        public DummyKinematicMover Mover { get; private set; }
        public Camera ViewCamera { get; private set; }
        public CubeSignalView Signal { get; private set; }
        public NativePulseExecutor Events { get; private set; }
        public bool GridView { get; set; }
        public int RealizedCount { get { return objects.Count; } }
        public void Build(WorldManifest manifest,DriveManifest plan,CheckpointState checkpoint)
        {
            Guard.Require(!built,"fixture-already-built","one Build per scene instance");Validate.World(manifest);world=manifest;built=true;
            var shader=Shader.Find("Unlit/Color");Guard.Require(shader!=null,"missing-native-shader","include Unlit/Color using Editor setup before player build");
            shared=new Material(shader) { name="Single QA shared material" };
            Box("Ground",new Vector3(0,-.35f,45),new Vector3(160,.3f,190),new Color(.20f,.23f,.23f));
            foreach(var edgeId in manifest.prescribed_edges.Concat(new[]{"branch"})) {
                var edge=manifest.edges.Single(x=>x.id==edgeId);Vector3 a=NativePose.Position(manifest.nodes.Single(x=>x.id==edge.from).pose),b=NativePose.Position(manifest.nodes.Single(x=>x.id==edge.to).pose);
                var road=Box("Authored road "+edgeId,(a+b)/2-Vector3.up*.1f,new Vector3(6,.2f,(b-a).magnitude),edgeId=="branch"?new Color(.4f,.22f,.2f):new Color(.4f,.4f,.42f));road.transform.rotation=Quaternion.LookRotation(b-a);
            }
            var names=new[]{"Industrial zone","Commercial zone","Residential zone"};var colours=new[]{Color.yellow,Color.blue,Color.green};
            for(int i=0;i<3;i++) {
                double s=20+40*i;var pose=FixtureWorld.At(s,5);Box(names[i]+" / speed limit 8 m/s",NativePose.Position(pose)+Vector3.up*1.5f,new Vector3(.2f,3,.2f),colours[i]);
            }
            foreach(var passage in manifest.passages) {
                var p=FixtureWorld.At(passage.midpoint);var marker=Box("Transition passage "+passage.id,NativePose.Position(p)+Vector3.up*.01f,new Vector3(6,.02f,.5f),Color.white);marker.transform.rotation=Quaternion.Euler(0,(float)p.yaw_deg,0);
            }
            Box("A - start",new Vector3(-4,1,0),new Vector3(.5f,2,.5f),Color.white);
            Box("B - destination",new Vector3(24,1,100),new Vector3(.5f,2,.5f),Color.white);
            var vehicle=new GameObject("DUMMY native kinematic mover");vehicle.transform.SetParent(transform,false);Mover=vehicle.AddComponent<DummyKinematicMover>();Mover.Initialize(checkpoint.safe_pose);
            var body=Box("Vehicle visual",Vector3.zero,new Vector3(1.1f,.6f,1.8f),Color.white);body.GetComponent<Collider>().enabled=false;body.transform.SetParent(vehicle.transform,false);body.transform.localPosition=new Vector3(0,.8f,0);
            var cameraObject=new GameObject("Fixture camera");cameraObject.transform.SetParent(transform,false);ViewCamera=cameraObject.AddComponent<Camera>();ViewCamera.nearClipPlane=.1f;ViewCamera.farClipPlane=250;ViewCamera.fieldOfView=65;ViewCamera.clearFlags=CameraClearFlags.SolidColor;ViewCamera.backgroundColor=new Color(.4f,.55f,.7f);
            var signalObject=new GameObject("Shared authoritative right of way");signalObject.transform.SetParent(transform,false);signalObject.transform.position=NativePose.Position(FixtureWorld.At(plan.content.signals[0].s_m));
            Signal=signalObject.AddComponent<CubeSignalView>();Signal.Initialize(plan.content.signals[0],shared);Signal.Render(checkpoint.clock.simulation_s);
            Events=new NativePulseExecutor(transform,shared);
            // 3 classes x 9 (corners, edge midpoints, centre). Manual appearance review only, not scientific encounters.
            string[] classes={"industrial","commercial","residential"};double[] values={0,.5,1};
            for(int c=0;c<3;c++) for(int u=0;u<3;u++) for(int v=0;v<3;v++) {
                var item=PrimitiveObjectView.Create(classes[c],shared,transform);item.name="MANUAL GRID "+classes[c]+" u="+u+"/2 v="+v+"/2";
                item.transform.position=new Vector3(-40+(u*3+v)*3,0,10+c*6);item.Apply(values[u],values[v]);
            }
            UpdateView(1);
        }
        GameObject Box(string name,Vector3 position,Vector3 scale,Color colour)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform,false);go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=shared;
            var block=new MaterialPropertyBlock();block.SetColor("_Color",colour);go.GetComponent<Renderer>().SetPropertyBlock(block);return go;
        }
        public PrimitiveObjectView InstantiateCall(ObjectCall call)
        {
            Guard.Require(!objects.ContainsKey(call.call_id),"duplicate-native-call",call.call_id);
            var view=PrimitiveObjectView.Create(call.class_id,shared,transform);view.Realize(call);objects.Add(call.call_id,view);return view;
        }
        public void Observe(SessionApplication app,double dt)
        {
            var planes=GeometryUtility.CalculateFrustumPlanes(ViewCamera);
            if(Events.IsExecuting&&Events.InstanceId.Length>0) {
                var bounds=Events.VisualBounds;app.Observe(Events.InstanceId,dt,Vector3.Distance(ViewCamera.transform.position,bounds.center),GeometryUtility.TestPlanesAABB(planes,bounds));
            }
            foreach(var item in objects.Values) if(item.InstanceId.Length>0) {
                double distance=Vector3.Distance(ViewCamera.transform.position,item.VisualBounds.center);
                app.Observe(item.InstanceId,dt,distance,GeometryUtility.TestPlanesAABB(planes,item.VisualBounds));
            }
        }
        public void UpdateView(float smoothing)
        {
            if(ViewCamera==null||Mover==null)return;
            Vector3 target=GridView?new Vector3(-28,30,17):Mover.transform.position+Vector3.up*7-Mover.transform.forward*9;
            ViewCamera.transform.position=Vector3.Lerp(ViewCamera.transform.position,target,Mathf.Clamp01(smoothing));
            ViewCamera.transform.LookAt(GridView?new Vector3(-28,0,17):Mover.transform.position+Vector3.up+Mover.transform.forward*7);
        }
        void OnDestroy() { if(Events!=null)Events.Dispose();if(shared!=null)Destroy(shared);objects.Clear(); }
    }
}
