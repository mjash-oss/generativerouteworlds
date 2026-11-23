using System;
using System.Globalization;
using Popmem.Domain;
using UnityEngine.UIElements;

namespace Popmem.Runtime.Report.Unity
{
    /// <summary>Mounts into any UI Toolkit container; owns only its child and callbacks.</summary>
    public sealed class PostDriveReportPresenter : IDisposable
    {
        readonly VisualElement root;
        readonly Action continueAction;
        Button continueButton;
        Action continueCallback;
        bool disposed;
        bool continued;

        public PostDriveReportPresenter(VisualElement parent, Action continueAction = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            this.continueAction = continueAction;
            root = new VisualElement { name = "popmem-driving-report" };
            root.AddToClassList("popmem-driving-report");
            parent.Add(root);
        }

        public void Show(DrivingReport report)
        {
            if (disposed) throw new ObjectDisposedException(nameof(PostDriveReportPresenter));
            if (report == null) throw new ArgumentNullException(nameof(report));
            Clear();
            continued = false;
            ScoreReport score = report.Score;
            Add("Driving report", "report-heading");
            Add(score.successful ? "Drive completed" : "Drive not completed", "report-outcome");
            Add("Fare: " + Money(score.fare_cents), "report-fare");
            Add("Tip: " + Money(score.tip_cents), "report-tip");
            Add("Total: " + Money(score.total_cents), "report-total");
            Add("Incidents: " + report.Incidents.Count.ToString(CultureInfo.InvariantCulture), "report-incident-count");
            foreach (var incident in report.Incidents)
            {
                Add(incident.Category + " — policy deduction " + Money(incident.DeductionCents) +
                    (string.IsNullOrEmpty(incident.Reason) ? "" : ": " + incident.Reason), "report-incident");
            }
            if (report.TipEligible)
                Add("Applied tip deductions: " + Money(report.AppliedTipDeductionCents) +
                    ". The tip cannot fall below $0.00.", "report-deductions");
            else
                Add("This drive outcome or mode earns no tip. Incident records are retained.", "report-deductions");
            if (continueAction != null)
            {
                continueCallback = () =>
                {
                    if (disposed || continued) return;
                    continued = true; // Gate reentrant callbacks before notifying the host.
                    var button = continueButton;
                    if (button != null) button.SetEnabled(false);
                    try { continueAction(); }
                    catch
                    {
                        if (!disposed)
                        {
                            continued = false;
                            if (button != null) button.SetEnabled(true);
                        }
                        throw;
                    }
                };
                continueButton = new Button(continueCallback) { text = "Continue", name = "report-continue" };
                root.Add(continueButton);
            }
        }

        static string Money(long cents)
        {
            return "$" + (cents / 100m).ToString("F2", CultureInfo.InvariantCulture);
        }

        void Add(string text, string name)
        {
            var label = new Label(text) { name = name, enableRichText = false };
            label.style.whiteSpace = WhiteSpace.Normal;
            root.Add(label);
        }

        void Clear()
        {
            if (continueButton != null) continueButton.clicked -= continueCallback;
            continueButton = null;
            continueCallback = null;
            root.Clear();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Clear();
            root.RemoveFromHierarchy();
        }
    }
}
