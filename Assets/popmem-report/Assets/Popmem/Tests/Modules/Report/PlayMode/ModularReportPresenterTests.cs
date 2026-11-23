using System;
using System.Globalization;
using NUnit.Framework;
using Popmem.Domain;
using Popmem.Runtime.Report;
using Popmem.Runtime.Report.Unity;
using UnityEngine.UIElements;

namespace Popmem.NativeTests
{
    // Native UI Toolkit execution is required. This fixture has no Launch scene dependency.
    public sealed class ModularReportPresenterTests
    {
        static DrivingReport Report()
        {
            return DrivingReportService.Build("golden-run", RunMode.Normal, true,
                new[] { new IncidentRecord { incident_id = "stop-1", category = "stop-violation",
                    reason = "<b>literal measured text</b>" } }, new ScorePolicy());
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void MountAndDisposePreserveHostUiAndDetachOwnedContent()
        {
            var parent = new VisualElement();
            var sibling = new Label("Golden World end screen");
            parent.Add(sibling);
            var presenter = new PostDriveReportPresenter(parent);
            presenter.Show(Report());
            Assert.That(parent.Q<Label>("report-total").text, Is.EqualTo("Total: $140.00"));
            Assert.That(parent.Q<Label>("report-incident").enableRichText, Is.False);
            presenter.Dispose();
            presenter.Dispose();
            Assert.That(parent.childCount, Is.EqualTo(1));
            Assert.That(parent[0], Is.SameAs(sibling));
            Assert.Throws<ObjectDisposedException>(() => presenter.Show(Report()));
        }

        [Test,Category("AstraAdded"),Property("Requirement","F04-ModularReport"),Property("Oracle","Explicit report inputs and hand-calculated cents; no fixture or planner dependency")]
        public void RepeatedPresentationReplacesOnlyItsOwnContentAndFormatsCentsInvariantly()
        {
            var previous = CultureInfo.CurrentCulture;
            var parent = new VisualElement();
            using (var presenter = new PostDriveReportPresenter(parent))
            {
                try
                {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                    presenter.Show(Report());
                    presenter.Show(Report());
                    Assert.That(parent.childCount, Is.EqualTo(1));
                    Assert.That(parent.Q<Label>("report-tip").text, Is.EqualTo("Tip: $90.00"));
                }
                finally { CultureInfo.CurrentCulture = previous; }
            }
        }
    }
}
