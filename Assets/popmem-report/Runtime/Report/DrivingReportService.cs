using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Popmem.Domain;

namespace Popmem.Runtime.Report
{
    /// <summary>Measured driving facts supplied by the host; no planner or scene references.</summary>
    [Serializable]
    public sealed class DrivingReportRequest
    {
        public string run_id = "";
        public RunMode mode = RunMode.Normal;
        public bool successful;
        public IncidentRecord[] incidents = Array.Empty<IncidentRecord>();
        public ScorePolicy policy = new ScorePolicy();
    }

    /// <summary>A copied incident and its nominal policy deduction, in integer cents.</summary>
    public sealed class IncidentDeduction
    {
        public string IncidentId { get; }
        public string Category { get; }
        public string Source { get; }
        public string Reason { get; }
        public double ElapsedSeconds { get; }
        public int DeductionCents { get; }

        internal IncidentDeduction(IncidentRecord incident, int deductionCents)
        {
            IncidentId = incident.incident_id;
            Category = incident.category;
            Source = incident.source ?? "";
            Reason = incident.reason ?? "";
            ElapsedSeconds = incident.elapsed_s;
            DeductionCents = deductionCents;
        }
    }

    /// <summary>Immutable presentation snapshot. Reading Score cannot mutate this report.</summary>
    public sealed class DrivingReport
    {
        readonly ScoreReport score;
        public ScoreReport Score { get { return Copy(score); } }
        public IReadOnlyList<IncidentDeduction> Incidents { get; }
        public long NominalDeductionCents { get; }
        public int AppliedTipDeductionCents { get; }
        public int InitialTipCents { get; }
        public bool TipEligible { get; }

        internal DrivingReport(ScoreReport score, IncidentDeduction[] incidents,
            long nominalDeductionCents, int initialTipCents, bool tipEligible)
        {
            this.score = Copy(score);
            Incidents = new ReadOnlyCollection<IncidentDeduction>(incidents);
            NominalDeductionCents = nominalDeductionCents;
            InitialTipCents = initialTipCents;
            TipEligible = tipEligible;
            AppliedTipDeductionCents = tipEligible ? initialTipCents - score.tip_cents : 0;
        }

        static ScoreReport Copy(ScoreReport value)
        {
            return new ScoreReport { run_id = value.run_id, policy_id = value.policy_id,
                mode = value.mode, successful = value.successful, fare_cents = value.fare_cents,
                tip_cents = value.tip_cents, total_cents = value.total_cents };
        }
    }

    /// <summary>F04 report calculation. It does not grant earnings or complete a study session.</summary>
    public static class DrivingReportService
    {
        public static DrivingReport Build(DrivingReportRequest request)
        {
            Guard.Require(request != null, "missing-report-request", "supply measured driving facts");
            return Build(request.run_id, request.mode, request.successful, request.incidents, request.policy);
        }

        public static DrivingReport Build(string runId, RunMode mode, bool successful,
            IEnumerable<IncidentRecord> incidents, ScorePolicy policy)
        {
            Guard.Id(runId, "score run");
            Guard.EnumValue(mode, "score mode");
            ValidatePolicy(policy);
            Guard.Require(incidents != null, "missing-incidents", "an empty incident list must be explicit");
            var entries = incidents.ToArray();
            Guard.Require(entries.All(x => x != null), "missing-incident", "incident entries cannot be null");
            Guard.Unique(entries.Select(x => x.incident_id), "incident");
            var deductions = new IncidentDeduction[entries.Length];
            long nominalDeduction = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                Guard.Range(entries[i].elapsed_s, 0, double.MaxValue, "incident elapsed_s");
                int deduction = Deduction(entries[i].category, policy);
                deductions[i] = new IncidentDeduction(entries[i], deduction);
                checked { nominalDeduction += deduction; }
            }

            bool paid = successful && mode != RunMode.DrivingSchool && mode != RunMode.Passive;
            bool tipped = paid && mode != RunMode.Fsd;
            int fare = paid ? policy.fare_cents : 0;
            int tip = tipped ? (int)Math.Max(0L, (long)policy.initial_tip_cents - nominalDeduction) : 0;
            var score = new ScoreReport { run_id = runId, mode = mode, successful = successful,
                policy_id = policy.id, fare_cents = fare, tip_cents = tip, total_cents = fare + tip };
            return new DrivingReport(score, deductions, nominalDeduction, policy.initial_tip_cents, tipped);
        }

        static void ValidatePolicy(ScorePolicy policy)
        {
            Guard.Require(policy != null && policy.id == "fare-tip-qa-v1" &&
                policy.fare_cents == 5000 && policy.maximum_tip_cents == 10000,
                "scoring-policy", "fixed fare/max tip or unsupported version");
            Guard.Require(policy.initial_tip_cents >= 0 && policy.initial_tip_cents <= 10000,
                "initial-tip", "must be bounded");
            Guard.Require(policy.stop_violation_cents >= 0 && policy.speeding_cents >= 0 &&
                policy.collision_cents >= 0 && policy.requested_gps_cents >= 0,
                "negative-deduction", "deductions must be nonnegative");
        }

        static int Deduction(string category, ScorePolicy policy)
        {
            switch (category)
            {
                case "stop-violation": return policy.stop_violation_cents;
                case "speeding": return policy.speeding_cents;
                case "collision": return policy.collision_cents;
                case "user-gps": return policy.requested_gps_cents;
                case "mandatory-rescue": return 0;
                default: throw new ContractException("unknown-incident", category ?? "null");
            }
        }
    }
}
