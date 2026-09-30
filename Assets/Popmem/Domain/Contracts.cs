using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Popmem.Domain
{
    public sealed class ContractException : Exception
    {
        public readonly string Code;
        public ContractException(string code, string message) : base(code + ": " + message) { Code=code; }
    }
    public static class Guard
    {
        public static void Require(bool ok, string code, string message) { if (!ok) throw new ContractException(code,message); }
        public static double Finite(double value, string name)
        { Require(!double.IsNaN(value) && !double.IsInfinity(value),"nonfinite",name); return value; }
        public static double Range(double value, double min, double max, string name)
        { Finite(value,name); Require(value>=min && value<=max,"range",name); return value; }
        public static void Id(string value, string name)
        { Require(value!=null && Regex.IsMatch(value,@"^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$") && !value.Contains(".."),"invalid-id",name); }
        public static void Hash(string value, string name)
        { Require(value!=null && Regex.IsMatch(value,@"^[a-f0-9]{64}$"),"invalid-hash",name); }
        public static void Version(int schema, string type) { Require(schema==1,"unsupported-schema",type+" needs schema 1; original data preserved"); }
        public static void Pose(PoseRecord pose)
        { Require(pose!=null,"missing-pose","pose"); Finite(pose.x_m,"x_m"); Finite(pose.y_m,"y_m"); Finite(pose.z_m,"z_m"); Finite(pose.yaw_deg,"yaw_deg"); }
        public static void Reference(ManifestRef reference, string kind)
        { Require(reference!=null,"missing-reference",kind); Id(reference.id,"reference.id"); Hash(reference.sha256,"reference.sha256"); Require(reference.kind==kind,"reference-kind",kind); }
        public static void Unique(IEnumerable<string> values, string name)
        { var set=new HashSet<string>(StringComparer.Ordinal); foreach(var value in values) { Id(value,name); Require(set.Add(value),"duplicate-id",name+":"+value); } }
        public static void EnumValue<T>(T value, string name) where T:struct
        { Require(Enum.IsDefined(typeof(T),value),"invalid-enum",name); }
    }
    public static class Validate
    {
        public static void Prior(PriorRecord p)
        {
            Guard.Require(p!=null && p.class_ids!=null && p.probabilities!=null,"missing-prior","prior");
            Guard.Id(p.id,"prior.id"); Guard.Unique(p.class_ids,"class_ids");
            Guard.Require(p.class_ids.Length==p.probabilities.Length,"prior-length","class/probability lengths differ");
            Categorical.Check(p.probabilities);
            Guard.Require(p.encounter_model=="fixed-candidates-v1" && p.encounter_units=="candidates-per-drive" && p.candidate_count==6,"unsupported-encounter-model","fixed six QA candidates only");
        }
        public static void World(WorldManifest w)
        {
            Guard.Require(w!=null,"missing-world","world"); Guard.Version(w.schema_version,"WorldManifest");
            Guard.Id(w.world_id,"world_id"); Guard.Hash(w.scene_sha256,"scene_sha256"); Guard.Range(w.route_length_m,0.01,100000,"route_length_m");
            Guard.Require(w.nodes!=null && w.edges!=null && w.prescribed_edges!=null && w.zones!=null && w.passages!=null && w.priors!=null && w.object_sites!=null && w.event_sites!=null && w.checkpoints!=null && w.controls!=null,"missing-array","world arrays");
            Guard.Unique(w.nodes.Select(n=>n.id),"node"); Guard.Unique(w.edges.Select(e=>e.id),"edge");
            Guard.Unique(w.priors.Select(p=>p.id),"prior"); Guard.Unique(w.zones.Select(z=>z.id),"zone");
            Guard.Require(w.zones.Length==3 && w.passages.Length==2,"fixture-shape","bootstrap has three zones/two passages");
            foreach(var n in w.nodes) Guard.Pose(n.pose);
            var ids=new HashSet<string>(w.nodes.Select(n=>n.id));
            foreach(var e in w.edges)
            {
                Guard.Require(ids.Contains(e.from)&&ids.Contains(e.to)&&e.from!=e.to,"edge-reference",e.id);
                Guard.Range(e.length_m,0.01,100000,"edge length"); Guard.Range(e.speed_limit_mps,0.1,100,"speed limit");
                Guard.Range(e.canonical_start_s_m,0,w.route_length_m,"edge start"); Guard.Range(e.canonical_end_s_m,0,w.route_length_m,"edge end");
            }
            foreach(var p in w.priors) Prior(p);
            foreach(var z in w.zones)
            {
                Guard.Range(z.start_s_m,0,w.route_length_m,"zone start"); Guard.Range(z.end_s_m,z.start_s_m,w.route_length_m,"zone end");
                Guard.Require(w.priors.Any(p=>p.id==z.prior_id),"zone-prior",z.id);
            }
            var ordered=w.zones.OrderBy(z=>z.start_s_m).ToArray();
            for(int i=1;i<ordered.Length;i++) Guard.Require(ordered[i].start_s_m>=ordered[i-1].end_s_m,"ambiguous-overlap","zone cores overlap; passages are the only mixing policy");
            foreach(var c in w.passages) ContextMath.Validate(c);
            var passages=w.passages.OrderBy(p=>p.midpoint).ToArray();
            Guard.Require(passages[0].midpoint+passages[0].width/2<=passages[1].midpoint-passages[1].width/2,"ambiguous-overlap","transition intervals overlap");
            string last=null; double length=0;
            foreach(var id in w.prescribed_edges)
            {
                var e=w.edges.SingleOrDefault(x=>x.id==id); Guard.Require(e!=null && e.prescribed,"route-edge",id);
                Guard.Require(last==null||last==e.from,"route-continuity",id); last=e.to; length+=e.length_m;
            }
            Guard.Require(Math.Abs(length-w.route_length_m)<1e-9,"route-length","sum of canonical edges");
            Guard.Unique(w.object_sites.Select(s=>s.id).Concat(w.event_sites.Select(s=>s.id)),"site");
            foreach(var s in w.object_sites.Concat(w.event_sites).Concat(w.checkpoints)) { Guard.Id(s.id,"site id"); Guard.Range(s.s_m,0,w.route_length_m,"site s_m"); Guard.Pose(s.pose); }
            Guard.Require(w.object_sites.Length==6 && w.checkpoints.Length>0,"fixture-sites","six candidates and safe points required");
        }
        public static void Day(DayManifest d, WorldManifest w)
        {
            Guard.Require(d!=null,"missing-day","day"); Guard.Version(d.schema_version,"DayManifest");
            Guard.Id(d.day_id,"day_id"); Guard.Hash(d.day_root,"day_root"); Guard.Require(d.world_id==w.world_id,"world-mismatch","day.world_id");
            Guard.Require(d.study_day_ordinal>=1,"day-ordinal","explicit study day ordinal >=1");
            Guard.Range(d.global_traffic_factor,0,4,"global traffic"); Guard.Range(d.global_activity_factor,0,4,"global activity");
            Guard.Require(d.zone_factors!=null && d.zone_factors.Length==w.zones.Length,"zone-factor","all zones required");
            Guard.Unique(d.zone_factors.Select(z=>z.zone_id),"zone factor");
            foreach(var z in d.zone_factors) { Guard.Require(w.zones.Any(a=>a.id==z.zone_id),"zone-factor",z.zone_id); Guard.Range(z.traffic,0,4,"traffic"); Guard.Range(z.activity,0,4,"activity"); }
            Guard.Require(d.distribution_ids!=null && d.distribution_ids.All(id=>w.priors.Any(p=>p.id==id)),"distribution-reference","day distributions");
        }
        public static void Object(ObjectCall o, double length)
        {
            Guard.Require(o!=null,"missing-object","object"); Guard.Id(o.call_id,"call_id"); Guard.Id(o.identity_id,"identity_id");
            AppearanceEnvelope.For(o.class_id); Guard.Range(o.appearance_u,0,1,"appearance_u"); Guard.Range(o.appearance_v,0,1,"appearance_v");
            Guard.Range(o.behaviour_draw,0,1,"behaviour_draw"); Guard.Pose(o.pose);
            Guard.Range(o.trigger_min_s_m,0,length,"trigger min"); Guard.Range(o.trigger_max_s_m,o.trigger_min_s_m,length,"trigger max");
            Guard.Hash(o.class_key,"class_key"); Guard.Hash(o.identity_root,"identity_root"); Guard.Hash(o.u_key,"u_key"); Guard.Hash(o.v_key,"v_key"); Guard.Hash(o.behaviour_key,"behaviour_key");
            Guard.Require(o.prior_class_ids!=null && o.realized_prior!=null && o.prior_class_ids.Length==o.realized_prior.Length,"prior-length","object prior");
            Categorical.Check(o.realized_prior);
            Guard.Require(o.source_prior=="route-mixture-v1"&&o.source_prior_ids!=null&&o.source_prior_ids.Length==3&&o.source_zone_weights!=null&&o.source_zone_weights.Length==3,"object-prior-source","exact source distribution references and zone weights required");
            Guard.Range(o.source_coordinate_s_m,0,length,"source coordinate");Categorical.Check(o.source_zone_weights);
            Guard.Require(o.prior_class_ids.Contains(o.class_id),"class-reference",o.class_id);
            Guard.Require(o.catalogue_version=="placeholder-catalogue-v1" && o.envelope_version=="appearance-envelope-qa-v1","catalogue-version","unsupported catalogue/envelope; preserve original manifest");
        }
        public static void Event(EventCall e, double length)
        {
            Guard.Require(e!=null,"missing-event","event"); Guard.Id(e.call_id,"event call"); Guard.Id(e.actor_identity_id,"actor identity"); Guard.Id(e.site_id,"event site");
            var variants=new Dictionary<string,string[]>(StringComparer.Ordinal) {
                {"roadside",new[]{"pulse","bounce"}}, {"crossing",new[]{"slow","fast"}},
                {"obstruction",new[]{"roll","launch"}}, {"construction",new[]{"growth","resolved-hover"}} };
            Guard.Require(variants.ContainsKey(e.event_class)&&variants[e.event_class].Contains(e.variant),"event-descriptor","unknown class/variant");
            Guard.Range(e.min_s_m,0,length,"event min"); Guard.Range(e.max_s_m,e.min_s_m,length,"event max");
            Guard.Range(e.expected_duration_s,0.001,3600,"event duration"); Guard.Range(e.period_s,0.01,60,"pulse period"); Guard.Range(e.amplitude,0,0.2,"pulse amplitude");
            Guard.Require(e.preconditions!=null && e.preconditions.SequenceEqual(new[]{"on-prescribed-route"}),"precondition","only on-prescribed-route implemented");
            Guard.Require(e.safety_policy=="visual-child-only-v1" && e.exposure_policy=="potential-exposure-qa-v1","event-policy","unsupported safety/exposure policy"); Guard.Hash(e.event_key,"event_key");
        }
        public static void Signal(SignalPlan s, double length)
        {
            Guard.Require(s!=null,"missing-signal","signal"); Guard.Id(s.signal_id,"signal_id"); Guard.Hash(s.signal_key,"signal_key");
            Guard.Require(s.clock==ClockDomain.SimulationSeconds && s.phase_policy=="fixed-mutual-exclusion-qa-v1","signal-policy","unsupported clock/policy");
            Guard.Range(s.s_m,0,length,"signal coordinate"); Guard.Range(s.actor_go_s,.01,600,"actor go"); Guard.Range(s.player_go_s,.01,600,"player go"); Guard.Range(s.clearance_s,.01,600,"clearance"); Guard.Range(s.phase_offset_s,0,3600,"phase offset");
        }
        public static void Drive(DriveManifest d, WorldManifest w, DayManifest day)
        {
            Guard.Require(d!=null&&d.content!=null&&d.overlay!=null,"missing-drive","drive/content/overlay"); Guard.Version(d.schema_version,"DriveManifest"); Guard.Version(d.content.schema_version,"DriveContent");
            Guard.Id(d.run_id,"run_id"); Guard.Hash(d.content_id,"content_id"); Guard.Hash(d.content.base_drive,"base_drive");
            Guard.Reference(d.content.world,"world"); Guard.Reference(d.content.day,"day"); Guard.EnumValue(d.content.direction,"direction"); Guard.EnumValue(d.overlay.mode,"mode");
            Guard.Require(d.content.day_id==day.day_id && d.content.day.id==day.day_id && d.content.world.id==w.world_id,"parent-mismatch","drive parent IDs");
            Guard.Require(d.content.seed_schema==SeedDerivation.Version,"seed-version","seed migration not implemented");
            Guard.Require(d.content.objects!=null && d.content.events!=null && d.content.signals!=null && d.content.seed_ledger!=null,"missing-array","drive calls");
            Guard.Unique(d.content.objects.Select(o=>o.call_id).Concat(d.content.events.Select(e=>e.call_id)),"call");
            foreach(var o in d.content.objects) {
                Object(o,w.route_length_m);Guard.Require(o.source_prior_ids.All(id=>w.priors.Any(p=>p.id==id)),"object-prior-reference","missing source prior");
            }
            foreach(var e in d.content.events) { Event(e,w.route_length_m); Guard.Require(w.event_sites.Any(x=>x.id==e.site_id),"event-site",e.site_id); }
            foreach(var s in d.content.signals) Signal(s,w.route_length_m);
            Guard.Require(d.overlay.scoring_policy=="fare-tip-qa-v1","scoring-version","unsupported policy");
        }
        public static void Probe(ProbeManifest p)
        {
            Guard.Require(p!=null,"missing-probe","probe"); Guard.Version(p.schema_version,"ProbeManifest");
            Guard.Require(p.assay_id=="assay-1" && p.prompt_version==Assay.PromptVersion && p.prompts!=null && p.prompts.SequenceEqual(Assay.Prompts()),"probe-wording","exact Assay 1 wording/order/version required");
        }
    }
}
