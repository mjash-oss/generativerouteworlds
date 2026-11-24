using System.Collections.Generic;
using Popmem.Runtime.Report;

namespace Popmem.Domain
{
    // Compatibility entry point. The standalone report service is the single scoring authority.
    public static class Scoring
    {
        public static ScoreReport Report(string run, RunMode mode, bool successful,
            IEnumerable<IncidentRecord> incidents, ScorePolicy policy)
        {
            return DrivingReportService.Build(run, mode, successful, incidents, policy).Score;
        }
    }
}
