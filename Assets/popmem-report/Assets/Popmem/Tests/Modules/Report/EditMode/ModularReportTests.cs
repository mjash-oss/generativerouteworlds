using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Popmem.Domain;
using Popmem.Runtime.Report;

namespace Popmem.Tests
{
    // These tests require only Runtime/Core and Runtime/Report, never a world or planner.
    [TestFixture]
    public sealed class ModularReportTests
    {
        static IncidentRecord Incident(string id, string category)
        {
            return new IncidentRecord { incident_id = id, category = category, elapsed_s = 12.5,
                source = "golden-world-measured", reason = "measured incident" };
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void StandaloneMeasuredFactsProduceHandCalculatedBreakdown()
        {
            var incidents = new[] {
                Incident("stop", "stop-violation"), Incident("speed", "speeding"),
                Incident("collision", "collision"), Incident("gps", "user-gps"),
                Incident("rescue", "mandatory-rescue") };
            var report = DrivingReportService.Build("golden-run-1", RunMode.Normal, true,
                incidents, new ScorePolicy());
            Assert.That(report.Score.fare_cents, Is.EqualTo(5000));
            Assert.That(report.Score.tip_cents, Is.EqualTo(4000));
            Assert.That(report.Score.total_cents, Is.EqualTo(9000));
            Assert.That(report.NominalDeductionCents, Is.EqualTo(6000));
            Assert.That(report.AppliedTipDeductionCents, Is.EqualTo(6000));
            Assert.That(report.Incidents.Select(x => x.DeductionCents), Is.EqualTo(new[] { 1000, 1500, 2500, 1000, 0 }));
        }

        [TestCase(RunMode.Normal, 5000, 9000)]
        [TestCase(RunMode.Challenge, 5000, 9000)]
        [TestCase(RunMode.Fsd, 5000, 0)]
        [TestCase(RunMode.DrivingSchool, 0, 0)]
        [TestCase(RunMode.Passive, 0, 0)]
        [Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Normal/Challenge fare5000 tip9000; FSD fare5000 tip0; School/Passive zero")]
        public void ModePolicyIsIndependentOfExperimentPlanning(RunMode mode, int fare, int tip)
        {
            var report = DrivingReportService.Build("golden-run-2", mode, true,
                new[] { Incident("stop", "stop-violation") }, new ScorePolicy());
            Assert.That(report.Score.fare_cents, Is.EqualTo(fare));
            Assert.That(report.Score.tip_cents, Is.EqualTo(tip));
            Assert.That(report.AppliedTipDeductionCents, Is.EqualTo(tip > 0 ? 1000 : 0));
            Assert.That(report.Incidents.Count, Is.EqualTo(1));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void UnsuccessfulDriveRetainsIncidentsWithoutAwardingMoney()
        {
            var report = DrivingReportService.Build("golden-run-3", RunMode.Normal, false,
                new[] { Incident("stop", "stop-violation") }, new ScorePolicy());
            Assert.That(report.Score.total_cents, Is.Zero);
            Assert.That(report.AppliedTipDeductionCents, Is.Zero);
            Assert.That(report.NominalDeductionCents, Is.EqualTo(1000));
            Assert.That(report.Incidents.Count, Is.EqualTo(1));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void DeductionsUseWideArithmeticAndDoNotReduceFare()
        {
            var policy = new ScorePolicy { collision_cents = int.MaxValue };
            var report = DrivingReportService.Build("golden-run-4", RunMode.Normal, true,
                new[] { Incident("hit-1", "collision"), Incident("hit-2", "collision") }, policy);
            Assert.That(report.NominalDeductionCents, Is.EqualTo(4294967294L));
            Assert.That(report.AppliedTipDeductionCents, Is.EqualTo(10000));
            Assert.That(report.Score.tip_cents, Is.Zero);
            Assert.That(report.Score.total_cents, Is.EqualTo(5000));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void ReportSnapshotsCannotBeChangedByTheCaller()
        {
            var incident = Incident("hit", "collision");
            var policy = new ScorePolicy();
            var report = DrivingReportService.Build("golden-run-5", RunMode.Normal, true,
                new[] { incident }, policy);
            incident.category = "mandatory-rescue";
            incident.reason = "changed";
            policy.initial_tip_cents = 0;
            report.Score.total_cents = -1;
            Assert.That(report.Score.total_cents, Is.EqualTo(12500));
            Assert.That(report.Incidents[0].Category, Is.EqualTo("collision"));
            Assert.That(report.Incidents[0].Reason, Is.EqualTo("measured incident"));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void InvalidFactsFailBeforeReturningAnyReport()
        {
            Assert.Throws<ContractException>(() => DrivingReportService.Build((DrivingReportRequest)null));
            Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true, null, new ScorePolicy()));
            Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true, new IncidentRecord[] { null }, new ScorePolicy()));
            var incident = Incident("stop", "stop-violation");
            Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true, new[] { incident, incident }, new ScorePolicy()));
            incident.category = "unknown";
            Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true, new[] { incident }, new ScorePolicy()));
            incident.category = "stop-violation";
            incident.elapsed_s = double.NaN;
            Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true, new[] { incident }, new ScorePolicy()));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void InvalidPolicyCannotSilentlyChangeTheVersionedContract()
        {
            foreach (var policy in new[] {
                new ScorePolicy { id = "unapproved" }, new ScorePolicy { fare_cents = 1 },
                new ScorePolicy { maximum_tip_cents = 20000 }, new ScorePolicy { initial_tip_cents = 10001 },
                new ScorePolicy { initial_tip_cents = -1 }, new ScorePolicy { requested_gps_cents = -1 } })
                Assert.Throws<ContractException>(() => DrivingReportService.Build("golden-run", RunMode.Normal, true,
                    Array.Empty<IncidentRecord>(), policy));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void CompatibilityEntryPointUsesTheSameCalculation()
        {
            var incidents = new[] { Incident("speed", "speeding") };
            var service = DrivingReportService.Build("golden-run", RunMode.Normal, true, incidents, new ScorePolicy());
            var compatibility = Scoring.Report("golden-run", RunMode.Normal, true, incidents, new ScorePolicy());
            Assert.That(compatibility.total_cents, Is.EqualTo(service.Score.total_cents));
            Assert.That(compatibility.tip_cents, Is.EqualTo(service.Score.tip_cents));
        }
    }
}
