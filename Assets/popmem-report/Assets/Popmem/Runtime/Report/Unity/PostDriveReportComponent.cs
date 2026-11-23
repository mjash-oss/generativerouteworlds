using System;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Popmem.Runtime.Report.Unity
{
    [Serializable] public sealed class ReportErrorEvent : UnityEvent<string> { }

    /// <summary>Optional Playmaker bridge. Bind a UIDocument and invoke ShowReport/ContinueReport.</summary>
    [DisallowMultipleComponent]
    public sealed class PostDriveReportComponent : MonoBehaviour
    {
        [SerializeField] UIDocument document;
        public DrivingReportRequest request = new DrivingReportRequest();
        public UnityEvent reportShown = new UnityEvent();
        public UnityEvent continued = new UnityEvent();
        public ReportErrorEvent failed = new ReportErrorEvent();
        PostDriveReportPresenter presenter;
        bool ready;

        public DrivingReport CurrentReport { get; private set; }
        public bool IsReady { get { return ready; } }
        public string LastError { get; private set; } = "";

        // Explicit reference binding for hosts that construct UI in code.
        public void Bind(UIDocument target)
        {
            HideReport();
            document = target;
        }

        public void ShowReport()
        {
            ShowReport(request);
        }

        public void ShowReport(DrivingReportRequest facts)
        {
            try
            {
                Guard.Require(isActiveAndEnabled, "report-disabled", "enable the report component first");
                Guard.Require(document != null, "report-document", "bind a UIDocument explicitly");
                var report = DrivingReportService.Build(facts);
                HideReport();
                presenter = new PostDriveReportPresenter(document.rootVisualElement, ContinueReport);
                presenter.Show(report);
                CurrentReport = report;
                ready = true;
                LastError = "";
            }
            catch (Exception error) when (error is ContractException || error is ArgumentException)
            {
                HideReport();
                LastError = error is ContractException contract ? contract.Code : "report-input";
                failed.Invoke(LastError);
                return;
            }
            reportShown.Invoke();
        }

        public void ContinueReport()
        {
            if (!ready) return;
            ready = false;
            continued.Invoke();
        }

        public void HideReport()
        {
            ready = false;
            CurrentReport = null;
            if (presenter != null) presenter.Dispose();
            presenter = null;
        }

        void OnDisable() { HideReport(); }
        void OnDestroy() { HideReport(); }
    }
}
