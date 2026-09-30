using System;
using System.Collections.Generic;
using System.Globalization;
using Popmem.Domain;

namespace Popmem.Application
{
    [Serializable] public sealed class LaunchSettings
    {
        public int schema_version=1, study_day_ordinal=1;
        public string dummy_profile="QA-001", day_id="day-001", session_id="session-001", content_slot="slot-001";
        public TravelDirection direction=TravelDirection.AtoB;
        public RunMode mode=RunMode.Normal;
        public bool resume, test_driver, smoke;
        public string qa_rerun_reason="", operator_override_reason="", resolved_precedence="configured-local-defaults < JSON < explicit --qa-* CLI";
        public string[] applied_overrides=Array.Empty<string>();
    }
    public static class LaunchResolver
    {
        public static LaunchSettings Resolve(LaunchSettings configured,string optionalJson,string[] commandLine)
        {
            var s=optionalJson==null?JsonRecords.Copy(configured):JsonRecords.Read<LaunchSettings>(optionalJson);
            var changed=new List<string>();if(optionalJson!=null)changed.Add("full-json-document");
            for(int i=0;i<commandLine.Length;i++) {
                string arg=commandLine[i]; if(!arg.StartsWith("--qa-",StringComparison.Ordinal)) continue;
                Guard.Require(i+1<commandLine.Length,"launch-argument","missing value for "+arg);
                string value=commandLine[++i];
                switch(arg) {
                    case "--qa-profile": s.dummy_profile=value; break;
                    case "--qa-day": s.day_id=value; break;
                    case "--qa-day-ordinal": s.study_day_ordinal=int.Parse(value,CultureInfo.InvariantCulture); break;
                    case "--qa-session": s.session_id=value; break;
                    case "--qa-slot": s.content_slot=value; break;
                    case "--qa-direction": s.direction=(TravelDirection)Enum.Parse(typeof(TravelDirection),value,false); break;
                    case "--qa-mode": s.mode=(RunMode)Enum.Parse(typeof(RunMode),value,false); break;
                    case "--qa-resume": s.resume=bool.Parse(value); break;
                    case "--qa-test-driver": s.test_driver=bool.Parse(value); break;
                    case "--qa-smoke": s.smoke=bool.Parse(value); break;
                    case "--qa-rerun-reason": s.qa_rerun_reason=value; break;
                    case "--qa-override-reason": s.operator_override_reason=value; break;
                    // config path is handled by the native launcher before this pure resolver.
                    case "--qa-config": break;
                    default: throw new ContractException("launch-argument","unknown QA argument "+arg);
                }
                if(arg!="--qa-config") changed.Add(arg);
            }
            s.applied_overrides=changed.ToArray();
            s.resolved_precedence="configured-local-defaults < full JSON document < explicit --qa-* CLI";
            Validate(s); return s;
        }
        public static void Validate(LaunchSettings s)
        {
            Guard.Version(s.schema_version,"LaunchSettings"); DummyIdentity.Resolve(s.dummy_profile);
            Guard.Id(s.day_id,"day_id"); Guard.Id(s.session_id,"session_id"); Guard.Id(s.content_slot,"content_slot");
            Guard.Require(s.study_day_ordinal>=1,"day-ordinal","explicit day ordinal"); Guard.EnumValue(s.direction,"direction"); Guard.EnumValue(s.mode,"mode");
            Guard.Require(!s.smoke||s.test_driver,"smoke-input","smoke requires explicitly labelled test driver");
            Guard.Require(s.qa_rerun_reason!=null&&s.operator_override_reason!=null,"override-reason","must be strings");
            Guard.Require(s.qa_rerun_reason.Length<=200&&s.operator_override_reason.Length<=200,"override-reason","reason max 200 characters");
        }
    }
}
