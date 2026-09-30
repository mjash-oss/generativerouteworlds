using System;
using System.Linq;
namespace Popmem.Domain
{
    public static class FixtureWorld
    {
        public static WorldManifest Create(string sceneHash)
        {
            var w=new WorldManifest { scene_sha256=sceneHash };
            w.nodes=new[] { Node("a",0,0),Node("j",0,40),Node("k",20,40),Node("b",20,100),Node("wrong",-20,40) };
            w.edges=new[] { Edge("e0","a","j",0,40,40,true),Edge("e1","j","k",40,60,20,true),Edge("e2","k","b",60,120,60,true),
                Edge("e0r","j","a",40,0,40,true),Edge("e1r","k","j",60,40,20,true),Edge("e2r","b","k",120,60,60,true),
                Edge("branch","j","wrong",40,40,20,false),Edge("branch-r","wrong","j",40,40,20,false) };
            w.prescribed_edges=new[]{"e0","e1","e2"};
            w.priors=new[] { Prior("industrial-prior",.7,.2,.1),Prior("commercial-prior",.15,.7,.15),Prior("residential-prior",.1,.2,.7) };
            w.zones=new[] {
                new ZoneRecord { id="zone-industrial",class_id="industrial",prior_id="industrial-prior",start_s_m=0,end_s_m=40,passage_ids=new[]{"passage-1"}},
                new ZoneRecord { id="zone-commercial",class_id="commercial",prior_id="commercial-prior",start_s_m=40,end_s_m=80,passage_ids=new[]{"passage-1","passage-2"}},
                new ZoneRecord { id="zone-residential",class_id="residential",prior_id="residential-prior",start_s_m=80,end_s_m=120,passage_ids=new[]{"passage-2"}} };
            w.passages=new[] {
                new ContextDefinition { id="passage-1",a_zone="zone-industrial",b_zone="zone-commercial",midpoint=40,width=10 },
                new ContextDefinition { id="passage-2",a_zone="zone-commercial",b_zone="zone-residential",midpoint=80,width=10 } };
            double[] locations={15,35,55,75,95,110};
            w.object_sites=locations.Select((s,i)=>new SiteRecord { id="site-"+i,s_m=s,pose=At(s,-5) }).ToArray();
            w.event_sites=new[]{new SiteRecord { id="event-site",s_m=90,pose=At(90,5) }};
            w.checkpoints=new[]{0d,30d,70d,115d,120d}.Select((s,i)=>new SiteRecord { id="safe-"+i,s_m=s,pose=At(s) }).ToArray();
            w.controls=new[]{"control-00"}; Validate.World(w); return w;
        }
        static RouteNode Node(string id,double x,double z) { return new RouteNode { id=id,pose=new PoseRecord(x,0,z) }; }
        static RouteEdge Edge(string id,string from,string to,double s0,double s1,double length,bool prescribed)
        { return new RouteEdge { id=id,from=from,to=to,canonical_start_s_m=s0,canonical_end_s_m=s1,length_m=length,prescribed=prescribed }; }
        static PriorRecord Prior(string id,double a,double b,double c)
        { return new PriorRecord { id=id,class_ids=new[]{"industrial","commercial","residential"},probabilities=new[]{a,b,c} }; }
        // Authored, piecewise fixture geometry only. Not a road or navigation generator.
        public static PoseRecord At(double s,double lateral=0)
        {
            Guard.Range(s,0,120,"fixture s_m");
            if(s<=40) return new PoseRecord(lateral,0,s,0);
            if(s<=60) return new PoseRecord(s-40,0,40-lateral,90);
            return new PoseRecord(20+lateral,0,s-20,0);
        }
    }
    public static class ContextMath
    {
        public static void Validate(ContextDefinition c)
        {
            Guard.Require(c!=null,"context","missing context"); Guard.Id(c.id,"context id"); Guard.Finite(c.midpoint,"midpoint"); Guard.Finite(c.width,"width"); Guard.Finite(c.a,"endpoint a"); Guard.Finite(c.b,"endpoint b");
            Guard.EnumValue(c.clock,"context clock");
            Guard.Require(c.function!=ContextFunction.Unsupported && Enum.IsDefined(typeof(ContextFunction),c.function),"unsupported-capability","context function");
            Guard.Require(c.function==ContextFunction.Step?c.width==0:c.width>0,"context-width","step requires width=0; continuous transition requires positive width");
            Guard.Require(c.width_units==(c.clock==ClockDomain.RouteMetres?"m":"s"),"context-units","clock/width units disagree");
            string definition=c.function==ContextFunction.Step?"declared-step":c.function==ContextFunction.Linear?"full-linear-ramp":"10-90-percent";
            Guard.Require(c.width_definition==definition,"width-definition","width convention must match the implemented function");
        }
        public static double Blend(ContextDefinition c,double coordinate)
        {
            Validate(c); Guard.Finite(coordinate,"context coordinate"); double g;
            if(c.function==ContextFunction.Step) g=coordinate<c.midpoint?0:1;
            else if(c.function==ContextFunction.Linear) g=Math.Max(0,Math.Min(1,(coordinate-c.midpoint)/c.width+.5));
            else {
                double x=2*Math.Log(9)*(coordinate-c.midpoint)/c.width;
                if(x>=0) g=1/(1+Math.Exp(-x)); else { double exp=Math.Exp(x); g=exp/(1+exp); }
            }
            return c.a+(c.b-c.a)*g;
        }
        public static double[] Weights(WorldManifest w,double s)
        {
            Guard.Range(s,0,w.route_length_m,"context s_m");
            double g1=Blend(w.passages[0],s),g2=Blend(w.passages[1],s);
            return new[]{(1-g1)*(1-g2),g1*(1-g2),g2}; // Explicit convex hierarchical mixture; no last-component wins.
        }
        public static double[] PriorAt(WorldManifest w,double s)
        {
            double[] weights=Weights(w,s), result=new double[w.priors[0].probabilities.Length];
            for(int z=0;z<3;z++)
            {
                PriorRecord p=w.priors.Single(x=>x.id==w.zones[z].prior_id); Popmem.Domain.Validate.Prior(p);
                Guard.Require(p.class_ids.SequenceEqual(w.priors[0].class_ids),"prior-order","mixture requires explicitly matching class order");
                for(int i=0;i<result.Length;i++) result[i]+=weights[z]*p.probabilities[i];
            }
            Categorical.Check(result); return result;
        }
    }
    public sealed class FixtureRoute
    {
        readonly WorldManifest world;
        public FixtureRoute(WorldManifest world) { Validate.World(world); this.world=world; }
        public RoutePosition Query(PoseRecord pose,string previousEdge,TravelDirection direction)
        {
            Guard.Pose(pose); Guard.EnumValue(direction,"route direction");
            string[] ids=direction==TravelDirection.AtoB?new[]{"e0","e1","e2","branch"}:new[]{"e2r","e1r","e0r","branch"};
            var all=world.edges.Where(e=>ids.Contains(e.id)).ToArray();
            RouteEdge previous=all.SingleOrDefault(e=>e.id==previousEdge);
            var candidates=all;
            if(previous!=null)
            {
                // Continuity gate: unrelated edges cannot win until a junction is reached.
                var from=world.nodes.Single(n=>n.id==previous.from).pose;
                var to=world.nodes.Single(n=>n.id==previous.to).pose;
                bool nearFrom=Distance(pose,from)<6,nearTo=Distance(pose,to)<6;
                candidates=all.Where(e=>e.id==previous.id || (nearTo&&(e.from==previous.to||e.to==previous.to)) || (nearFrom&&(e.from==previous.from||e.to==previous.from))).ToArray();
            }
            RoutePosition best=null;
            foreach(var e in candidates)
            {
                var a=world.nodes.Single(n=>n.id==e.from).pose; var b=world.nodes.Single(n=>n.id==e.to).pose;
                double dx=b.x_m-a.x_m,dz=b.z_m-a.z_m;
                double t=Math.Max(0,Math.Min(1,((pose.x_m-a.x_m)*dx+(pose.z_m-a.z_m)*dz)/(dx*dx+dz*dz)));
                var projected=new PoseRecord(a.x_m+t*dx,0,a.z_m+t*dz,Math.Atan2(dx,dz)*180/Math.PI);
                double lateral=Distance(pose,projected),s=e.canonical_start_s_m+t*(e.canonical_end_s_m-e.canonical_start_s_m);
                // Ties retain the current directed edge; otherwise use stable authored order.
                if(best==null || lateral<best.lateral_m-1e-9 || (Math.Abs(lateral-best.lateral_m)<=1e-9&&e.id==previousEdge))
                    best=new RoutePosition { edge_id=e.id,s_m=s,u=s/world.route_length_m,lateral_m=lateral,
                        travel_progress=direction==TravelDirection.AtoB?s/world.route_length_m:1-s/world.route_length_m,
                        on_route=e.prescribed&&lateral<=3,recovery=!e.prescribed||lateral>3,projected_pose=projected };
            }
            Guard.Require(best!=null,"route-query","no directed fixture candidate"); return best;
        }
        public SiteRecord SafePoint(double s,TravelDirection direction)
        {
            return direction==TravelDirection.AtoB?world.checkpoints.Where(x=>x.s_m<=s).OrderByDescending(x=>x.s_m).First()
                :world.checkpoints.Where(x=>x.s_m>=s).OrderBy(x=>x.s_m).First();
        }
        static double Distance(PoseRecord a,PoseRecord b) { return Math.Sqrt(Math.Pow(a.x_m-b.x_m,2)+Math.Pow(a.z_m-b.z_m,2)); }
    }
}
