using System;
using System.Collections.Generic;
using System.Linq;

namespace Popmem.Domain
{
    // The original public namespace is retained for source compatibility.
    // This module has no dependency on a world, planner, scene or application lifecycle.
    public static class Assay
    {
        public const string PromptVersion="assay-1-v1";
        public const int MaximumTextLength=20000;
        public static string[] Prompts() { return new[] {
            "Summarize the route.",
            "Describe the different zones you remember along the route.",
            "Describe key moments you remember from your drives.",
            "Describe turn-by-turn directions to help a relief driver fill in for you." }; }
        public static ProbeManifest Probe() { return new ProbeManifest { prompts=Prompts() }; }
        public static void ValidateProbe(ProbeManifest p)
        {
            Guard.Require(p!=null,"missing-probe","probe"); Guard.Version(p.schema_version,"ProbeManifest");
            Guard.Require(p.assay_id=="assay-1"&&p.prompt_version==PromptVersion&&p.prompts!=null&&p.prompts.SequenceEqual(Prompts()),"probe-wording","exact Assay 1 wording/order/version required");
        }
        public static void Draft(ResponseRecord r,string text,string utc,double elapsed,string segment)
        {
            Guard.Require(r!=null&&r.displayed&&!r.submitted,"response-phase","response must be displayed and unsubmitted");
            Guard.Require(text!=null&&text.Length<=MaximumTextLength,"response-length","maximum 20000 UTF-16 code units; no truncation");
            Guard.Range(elapsed,r.onset_elapsed_s,double.MaxValue,"response input elapsed");
            if(!r.has_first_input && text!=r.draft_text) { r.has_first_input=true; r.first_input_utc=utc; r.first_input_elapsed_s=elapsed; r.first_input_segment=segment; }
            r.draft_text=text;
        }
        public static bool Submit(ResponseRecord r,string text,bool confirmedBlank,string utc,double elapsed,string segment)
        {
            Guard.Require(r!=null,"missing-response","response");
            if(r.submitted) { Guard.Require(text==r.final_text,"submission-conflict","duplicate text differs from committed submission"); return false; }
            Guard.Require(!string.IsNullOrWhiteSpace(text)||confirmedBlank,"blank-confirmation","blank/whitespace requires explicit confirmation");
            Draft(r,text,utc,elapsed,segment); r.final_text=text; r.blank_confirmed=confirmedBlank; r.submitted=true;
            r.submitted_utc=utc; r.submitted_elapsed_s=elapsed; r.submission_segment=segment; return true;
        }
        public static void RequireComplete(IList<ResponseRecord> responses,string run)
        {
            Guard.Require(responses!=null&&responses.Count==4,"missing-response","exactly four submitted responses required");
            for(int i=0;i<4;i++)
            {
                var r=responses[i]; Guard.Require(r!=null&&r.run_id==run&&r.prompt_index==i&&r.prompt_version==PromptVersion&&r.capture_type=="text","response-identity","run/index/version/capture mismatch");
                Guard.Require(r.displayed&&r.submitted&&r.final_text!=null&&r.final_text.Length<=MaximumTextLength,"missing-response","response "+i+" not submitted or invalid");
                Guard.Require(!string.IsNullOrWhiteSpace(r.final_text)||r.blank_confirmed,"blank-confirmation","unconfirmed blank");
                Guard.Range(r.onset_elapsed_s,0,double.MaxValue,"response onset");
                Guard.Range(r.submitted_elapsed_s,r.onset_elapsed_s,double.MaxValue,"response submission");
                if(r.has_first_input)Guard.Range(r.first_input_elapsed_s,r.onset_elapsed_s,r.submitted_elapsed_s,"response first input");
            }
        }
    }
}
