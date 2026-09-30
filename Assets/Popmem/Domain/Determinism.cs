using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Popmem.Domain
{
    public static class SeedDerivation
    {
        public const string Version="popmem.seed.v1";
        public static string Hash(params string[] parts)
        {
            Guard.Require(parts!=null,"seed-parts","null seed input");
            using(var stream=new MemoryStream())
            {
                foreach(var part in new[]{Version}.Concat(parts))
                {
                    Guard.Require(part!=null,"seed-part","null is not an empty seed part");
                    byte[] bytes=new UTF8Encoding(false,true).GetBytes(part);
                    uint n=(uint)bytes.Length;
                    stream.WriteByte((byte)(n>>24)); stream.WriteByte((byte)(n>>16)); stream.WriteByte((byte)(n>>8)); stream.WriteByte((byte)n);
                    stream.Write(bytes,0,bytes.Length);
                }
                return Sha256(stream.ToArray());
            }
        }
        public static string Sha256(byte[] bytes)
        { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
        public static double Uniform(string key)
        {
            Guard.Hash(key,"random key");
            ulong first=ulong.Parse(key.Substring(0,16),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return (first>>11)/9007199254740992.0; // 53 high bits, exactly [0,1).
        }
        public static string DayRoot(string participantRoot,string world,string day) { return Hash(participantRoot,world,day,"day"); }
        public static string BaseDrive(string dayRoot,string session,string slot) { return Hash(dayRoot,session,slot,"drive"); }
    }
    public static class DummyIdentity
    {
        public static ParticipantState Resolve(string fictitiousId)
        {
            Guard.Id(fictitiousId,"dummy profile");
            Guard.Require(fictitiousId.StartsWith("QA-",StringComparison.Ordinal),"dummy-only","profile must start QA-; do not enter research identity");
            string key=SeedDerivation.Hash(fictitiousId,"dummy-profile");
            var p=new ParticipantState { participant_key=key, display_code=(ulong.Parse(key.Substring(0,16),NumberStyles.HexNumber,CultureInfo.InvariantCulture)%1000000000).ToString("D9",CultureInfo.InvariantCulture) };
            p.alias=Alias(key,0); return p;
        }
        public static string Alias(string key,int nonce)
        { Guard.Hash(key,"participant key"); Guard.Require(nonce>=0,"alias-nonce","must be nonnegative"); return "QA-Finch-"+SeedDerivation.Hash(key,nonce.ToString(CultureInfo.InvariantCulture),"alias").Substring(0,8); }
        public static void Reroll(ParticipantState p)
        { checked { p.alias_nonce++; } p.alias=Alias(p.participant_key,p.alias_nonce); }
    }
    public static class Categorical
    {
        public const double NormalizationTolerance=1e-12;
        public static void Check(double[] p)
        {
            Guard.Require(p!=null&&p.Length>0,"empty-prior","categorical prior");
            double sum=0; foreach(var x in p) { Guard.Range(x,0,1,"probability"); sum+=x; }
            Guard.Require(Math.Abs(sum-1)<=NormalizationTolerance,"unnormalized-prior","sum must be 1 within 1e-12");
        }
        public static int Select(double[] p,double draw)
        {
            Check(p); Guard.Range(draw,0,1,"categorical draw"); Guard.Require(draw<1,"draw-endpoint","draw must be <1");
            double total=0; int last=-1;
            for(int i=0;i<p.Length;i++) { if(p[i]>0) last=i; total+=p[i]; if(p[i]>0&&draw<total) return i; }
            return last; // Only a <=1e-12 normalization remainder can reach here; zero-probability bins are excluded.
        }
    }
    public sealed class AppearanceEnvelope
    {
        public readonly string ClassId;
        public readonly double ScaleMin,ScaleMax,IntensityMin,IntensityMax,Red,Green,Blue;
        private AppearanceEnvelope(string id,double min,double max,double r,double g,double b)
        { ClassId=id; ScaleMin=min; ScaleMax=max; IntensityMin=.65; IntensityMax=.95; Red=r; Green=g; Blue=b; }
        public static AppearanceEnvelope For(string classId)
        {
            switch(classId) {
                case "industrial": return new AppearanceEnvelope(classId,.85,1.15,1,.85,.08);
                case "commercial": return new AppearanceEnvelope(classId,.90,1.10,.10,.30,1);
                case "residential": return new AppearanceEnvelope(classId,.90,1.10,.10,1,.20);
                default: throw new ContractException("unsupported-class",classId??"null");
            }
        }
        public double Scale(double u) { Guard.Range(u,0,1,"appearance u"); return ScaleMin+(ScaleMax-ScaleMin)*u; }
        public double[] Colour(double v)
        { Guard.Range(v,0,1,"appearance v"); double b=IntensityMin+(IntensityMax-IntensityMin)*v; return new[]{Red*b,Green*b,Blue*b}; }
    }
    public static class Planner
    {
        public static DayManifest Day(ParticipantState p,WorldManifest w,string dayId,int ordinal)
        {
            Guard.Id(dayId,"day id");
            var day=new DayManifest { day_id=dayId,study_day_ordinal=ordinal,world_id=w.world_id,
                day_root=SeedDerivation.DayRoot(p.participant_key,w.world_id,dayId),
                zone_factors=w.zones.Select(z=>new ZoneFactor { zone_id=z.id }).ToArray(),
                distribution_ids=w.priors.Select(z=>z.id).ToArray() };
            Validate.Day(day,w); return day;
        }
        public static DriveContent Content(ParticipantState p,WorldManifest w,DayManifest day,ManifestRef wr,ManifestRef dr,
            string session,string slot,TravelDirection direction,string appearanceSalt="")
        {
            Validate.World(w); Validate.Day(day,w); Guard.Id(session,"session"); Guard.Id(slot,"content slot"); Guard.EnumValue(direction,"direction");
            Guard.Reference(wr,"world"); Guard.Reference(dr,"day");
            Guard.Require(day.time_label=="daylight-qa"&&day.context_label=="clear-qa","unsupported-context-renderer","fixture renders fixed daylight/clear context only");
            Guard.Require(day.global_traffic_factor==1&&day.global_activity_factor==1&&day.zone_factors.All(x=>x.traffic==1&&x.activity==1),"unsupported-intensity-model","fixed six-candidate fixture supports neutral factors only; nonneutral intensity requires an approved count adapter");
            string root=SeedDerivation.BaseDrive(day.day_root,session,slot);
            var ledger=new List<SeedEntry>(); var objects=new List<ObjectCall>();
            for(int i=0;i<w.object_sites.Length;i++)
            {
                var site=w.object_sites[i]; string call="object-"+i.ToString("D2",CultureInfo.InvariantCulture);
                string ck=SeedDerivation.Hash(root,call,"class");
                var probabilities=ContextMath.PriorAt(w,site.s_m);
                string[] classes=w.priors[0].class_ids;
                string classId=classes[Categorical.Select(probabilities,SeedDerivation.Uniform(ck))];
                // Persistent identity is bound to a class, not reassigned a new class on subsequent days.
                string identity=i==0?"persistent-"+classId:"anon-"+SeedDerivation.Hash(root,call,"identity");
                string ir=SeedDerivation.Hash(p.participant_key,w.world_id,identity);
                string uk=appearanceSalt.Length==0?SeedDerivation.Hash(ir,"appearance/u"):SeedDerivation.Hash(ir,"appearance/u",appearanceSalt);
                string vk=appearanceSalt.Length==0?SeedDerivation.Hash(ir,"appearance/v"):SeedDerivation.Hash(ir,"appearance/v",appearanceSalt);
                string bk=SeedDerivation.Hash(root,call,"behaviour");
                objects.Add(new ObjectCall { call_id=call,class_id=classId,identity_id=identity,pose=new PoseRecord(site.pose.x_m,site.pose.y_m,site.pose.z_m,site.pose.yaw_deg),
                    catalogue_version=w.catalogue_version,envelope_version=w.envelope_version,source_prior="route-mixture-v1",source_coordinate_s_m=site.s_m,source_prior_ids=w.zones.Select(z=>z.prior_id).ToArray(),source_zone_weights=ContextMath.Weights(w,site.s_m),
                    appearance_u=SeedDerivation.Uniform(uk),appearance_v=SeedDerivation.Uniform(vk),behaviour_draw=SeedDerivation.Uniform(bk),
                    trigger_min_s_m=Math.Max(0,site.s_m-5),trigger_max_s_m=Math.Min(w.route_length_m,site.s_m+5),
                    class_key=ck,identity_root=ir,u_key=uk,v_key=vk,behaviour_key=bk,realized_prior=probabilities,prior_class_ids=(string[])classes.Clone() });
                foreach(var pair in new[]{new[]{"class",ck},new[]{"appearance/u",uk},new[]{"appearance/v",vk},new[]{"behaviour",bk}})
                    ledger.Add(new SeedEntry { name=call+"/"+pair[0],key=pair[1],draw=SeedDerivation.Uniform(pair[1]) });
            }
            string ek=SeedDerivation.Hash(root,"pulse-00","event"), sk=SeedDerivation.Hash(root,"control-00","signal");
            ledger.Add(new SeedEntry { name="pulse-00/event",key=ek,draw=SeedDerivation.Uniform(ek) });
            ledger.Add(new SeedEntry { name="control-00/signal",key=sk,draw=SeedDerivation.Uniform(sk) });
            return new DriveContent { base_drive=root,day_id=day.day_id,session_id=session,content_slot=slot,world=wr,day=dr,direction=direction,
                objects=objects.ToArray(),events=new[]{new EventCall { call_id="pulse-00",actor_identity_id="roadside-pulse-qa",site_id="event-site",event_key=ek,min_s_m=85,max_s_m=100 }},
                signals=new[]{new SignalPlan { signal_key=sk }},seed_ledger=ledger.ToArray() };
        }
        public static ModeOverlay Overlay(DriveContent content,RunMode mode)
        {
            Guard.EnumValue(mode,"mode"); string id=mode.ToString().ToLowerInvariant()+"-qa-v1";
            return new ModeOverlay { mode=mode,overlay_id=id,mode_key=SeedDerivation.Hash(content.base_drive,id,"overlay") };
        }
    }
}
