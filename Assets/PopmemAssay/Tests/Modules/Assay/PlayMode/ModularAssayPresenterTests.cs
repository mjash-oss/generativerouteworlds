using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;
using Popmem.Runtime.Assay;
using Popmem.Runtime.Assay.Unity;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Property = NUnit.Framework.PropertyAttribute; 

namespace Popmem.Tests
{
    [TestFixture] public sealed class ModularAssayPresenterTests
    {
        string directory;
        FileStateStore store;
        GameObject host;
        PanelSettings panel;
        [SetUp] public void SetUp()
        {
            directory=Path.Combine(Directory.Exists("/private/tmp")?"/private/tmp":Path.GetTempPath(),"popmem-assay-ui-test-"+Guid.NewGuid().ToString("N"));
            store=new FileStateStore(directory);host=new GameObject("Independent assay host");
        }
        [TearDown] public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);if(panel!=null)UnityEngine.Object.DestroyImmediate(panel);
            store.Dispose();Directory.Delete(directory,true);
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","An FSM prompt listener may close the component synchronously without accessing disposed state or closing externally owned storage")]
        public void PromptListenerCanCloseDuringInitialize()
        {
            var component=host.AddComponent<AssayComponent>();component.promptChanged.AddListener(_=>component.CloseAssay());
            Assert.DoesNotThrow(()=>component.Initialize(store,new UiClock(),"golden-ui-run"));Assert.That(component.PromptIndex,Is.EqualTo(-1));
            Assert.DoesNotThrow(()=>store.Exists("profile"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Reentrant FSM begin commands cannot recurse prompt callbacks or publish completion twice")]
        public void CompletionListenerCanReenterWithoutDuplicateEvents()
        {
            var component=host.AddComponent<AssayComponent>();int completions=0,prompts=0;
            component.promptChanged.AddListener(_=>{prompts++;component.BeginAssay("golden-ui-run");});
            component.completed.AddListener(()=>{completions++;component.BeginAssay("golden-ui-run");});
            component.Initialize(store,new UiClock(),"golden-ui-run");
            for(int i=0;i<4;i++)component.SubmitResponse("response "+i);
            Assert.That(completions,Is.EqualTo(1));Assert.That(prompts,Is.EqualTo(5));Assert.That(component.LastError,Is.Empty);
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Reentrant prompt listeners may advance the assay; subsequent prompt and completion events are not lost")]
        public void ReentrantProgressIsPublishedAfterCurrentListenerReturns()
        {
            var component=host.AddComponent<AssayComponent>();var observed=new List<int>();int completions=0;
            component.promptChanged.AddListener(index=>{observed.Add(index);if(index<4)component.SubmitResponse("response "+index);});
            component.completed.AddListener(()=>completions++);component.Initialize(store,new UiClock(),"golden-ui-run");
            Assert.That(observed,Is.EqualTo(new[] {0,1,2,3,4}));Assert.That(completions,Is.EqualTo(1));Assert.That(component.IsComplete,Is.True);
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Blank confirmation must not discard a nonblank saved draft")]
        public void FsmBlankConfirmationRejectsChangedDraft()
        {
            var component=host.AddComponent<AssayComponent>();component.Initialize(store,new UiClock(),"golden-ui-run");
            component.SaveDraft("changed draft");component.ConfirmBlankResponse();
            Assert.That(component.LastError,Is.EqualTo("blank-changed"));Assert.That(component.PromptIndex,Is.Zero);Assert.That(component.DraftText,Is.EqualTo("changed draft"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","BeginAssay must release its owned lease when an initialization event immediately closes the component")]
        public void BeginListenerCanCloseAndReleaseOwnedStore()
        {
            string run="qa-ui-"+Guid.NewGuid().ToString("N");
            string path=Path.Combine(UnityEngine.Application.persistentDataPath,"PopmemAssay",SeedDerivation.Hash(run,"local-assay-directory"));
            var component=host.AddComponent<AssayComponent>();component.promptChanged.AddListener(_=>component.CloseAssay());
            try {
                component.BeginAssay(run);Assert.That(component.LastError,Is.Empty);Assert.That(component.PromptIndex,Is.EqualTo(-1));
                using(var reopened=new FileStateStore(path))Assert.That(reopened.Exists("profile"),Is.False);
            }finally { component.CloseAssay();if(Directory.Exists(path))Directory.Delete(path,true); }
        }
        [UnityTest,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Disabling the standalone component suspends native UI saves while preserving the field and callback reactivation")]
        public IEnumerator DisabledComponentSuspendsItsPresenter()
        {
            var document=host.AddComponent<UIDocument>();panel=ScriptableObject.CreateInstance<PanelSettings>();document.panelSettings=panel;
            var component=host.AddComponent<AssayComponent>();component.document=document;component.Initialize(store,new UiClock(),"golden-ui-run");
            yield return null;
            var field=document.rootVisualElement.Q<TextField>("response-0");Assert.That(field,Is.Not.Null);
            field.value="saved";Assert.That(component.DraftText,Is.EqualTo("saved"));
            component.enabled=false;field.value="retained while suspended";Assert.That(component.DraftText,Is.EqualTo("saved"));
            component.enabled=true;field.value="resumed";Assert.That(component.DraftText,Is.EqualTo("resumed"));
            component.CloseAssay();field.value="detached";
            using(var reopened=new AssaySession(store,new UiClock(),"golden-ui-run"))Assert.That(reopened.CurrentResponse().draft_text,Is.EqualTo("resumed"));
        }
        [UnityTest,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Widget preserves overlength input, model rejects it explicitly, and the failure diagnostic remains visible")]
        public IEnumerator PresenterRejectsRatherThanTruncatesLongText()
        {
            var document=host.AddComponent<UIDocument>();panel=ScriptableObject.CreateInstance<PanelSettings>();document.panelSettings=panel;
            using(var assay=new AssaySession(store,new UiClock(),"golden-ui-run"))
            using(var presenter=new AssayPresenter(document.rootVisualElement,document.rootVisualElement,assay)) {
                yield return null;string longText=new string('x',20001);presenter.ActiveField.value=longText;
                Assert.That(presenter.ActiveField.value,Is.EqualTo(longText));Assert.That(assay.CurrentResponse().draft_text,Is.Empty);Assert.That(presenter.LastDiagnostic,Does.Contain("failed"));
            }
        }
        sealed class UiClock : IClock
        { public double MonotonicSeconds { get { return 0; } }public DateTimeOffset UtcNow { get { return new DateTimeOffset(2026,11,11,12,0,0,TimeSpan.Zero); } } }
    }
}
