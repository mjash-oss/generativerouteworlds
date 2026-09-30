#!/usr/bin/env python3
"""Five focused C# mutations in temporary detached Git worktrees, using real Unity tests.
Requires a passing baseline. Compile failures are NOT killed mutants. No fixture updates.
"""
from __future__ import annotations
import argparse, datetime, json, pathlib, shutil, subprocess, sys, tempfile, xml.etree.ElementTree as ET
ROOT=pathlib.Path(__file__).resolve().parents[1]
MUTATIONS=[
 {'id':'class-appearance-coupling','file':'Assets/Popmem/Domain/Determinism.cs','test':'Popmem.Tests.DeterminismTests.AppearanceChangesDoNotMoveOtherStreams',
  'edits':[['string ck=SeedDerivation.Hash(root,call,"class");','string ck=SeedDerivation.Hash(root,call,"class",appearanceSalt);']]},
 {'id':'missing-response-submission','file':'Assets/Popmem/Domain/Reducers.cs','test':'Popmem.Tests.ApplicationAndAssayTests.MissingFourthSubmissionPreventsCompletion',
  'edits':[['r.displayed&&r.submitted&&r.final_text!=null','r.displayed&&r.final_text!=null'],['!string.IsNullOrWhiteSpace(r.final_text)||r.blank_confirmed','!r.submitted||!string.IsNullOrWhiteSpace(r.final_text)||r.blank_confirmed'],['r.submitted_elapsed_s>=r.onset_elapsed_s&&','!r.submitted||r.submitted_elapsed_s>=r.onset_elapsed_s&&']]},
 {'id':'duplicate-fare','file':'Assets/Popmem/Domain/Reducers.cs','test':'Popmem.Tests.ApplicationAndAssayTests.CompletionReducerRejectsDuplicateFare',
  'edits':[['if(p.completed_run_ids.Contains(drive.run_id)) return false;','if(false) return false; // INJECTED duplicate-fare fault'],['Guard.Require(!count||!p.completed_study_sessions.Contains(session),','Guard.Require(true,']]},
 {'id':'accept-corrupt-checkpoint','file':'Assets/Popmem/Application/FileStateStore.cs','test':'Popmem.Tests.StorageAndOutboxTests.CorruptCheckpointCannotBeAccepted',
  'edits':[['Guard.Require(JsonRecords.HashText(e.payload_json)==e.payload_sha256,','Guard.Require(true,']]},
 {'id':'acknowledge-wrong-hash','file':'Assets/Popmem/Application/OutboxAndTelemetry.cs','test':'Popmem.Tests.StorageAndOutboxTests.MismatchedAcknowledgementRemainsPending',
  'edits':[['receipt.payload_id==item.payload_id && receipt.payload_sha256==item.payload_sha256','receipt.payload_id==item.payload_id']]}
]
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--unity',default='Unity');p.add_argument('--project',type=pathlib.Path,default=ROOT);p.add_argument('--out',type=pathlib.Path,required=True);a=p.parse_args()
    root=a.project.resolve();out=a.out.resolve()
    if out.exists():p.error('Refusing to overwrite mutation evidence')
    out.mkdir(parents=True)
    result={'scope':'real C# mutation campaign, not source-pattern inspection','utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'status':'NOT_RUN','mutants':[dict(id=m['id'],test=m['test'],status='NOT_RUN') for m in MUTATIONS]}
    def finish(code,reason):result['reason']=reason;(out/'campaign.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2));return code
    exe=str(pathlib.Path(a.unity).resolve()) if pathlib.Path(a.unity).is_file() else shutil.which(a.unity)
    if not exe:return finish(77,'Unity executable absent; zero baseline or mutant tests executed, zero kill claims')
    if not (root/'.git').exists():return finish(77,'Git worktree/history required; clone the supplied bundle before running')
    if subprocess.check_output(['git','status','--porcelain'],cwd=root,text=True).strip():return finish(1,'Source checkout must be clean; commit approved changes before starting campaign')
    baseline=out/'baseline';cmd=[sys.executable,str(root/'scripts/verify.py'),'edit','--unity',exe,'--project',str(root),'--out',str(baseline),'--filter',';'.join(m['test'] for m in MUTATIONS)]
    with (out/'baseline-wrapper.log').open('w') as log:rc=subprocess.run(cmd,stdout=log,stderr=subprocess.STDOUT).returncode
    if rc:return finish(rc,'Baseline did not pass; mutants were not run')
    for mutation,status in zip(MUTATIONS,result['mutants']):
        with tempfile.TemporaryDirectory(prefix='popmem-mutation-') as temp:
            tree=pathlib.Path(temp)/'worktree';directory=out/mutation['id'];directory.mkdir()
            subprocess.run(['git','worktree','add','--detach',str(tree),'HEAD'],cwd=root,check=True,stdout=subprocess.DEVNULL)
            try:
                file=tree/mutation['file'];text=file.read_text()
                for before,after in mutation['edits']:
                    if text.count(before)!=1:raise ValueError('Mutation anchor must match exactly once: '+mutation['id'])
                    text=text.replace(before,after)
                file.write_text(text);patch=subprocess.check_output(['git','diff','--',mutation['file']],cwd=tree,text=True);(directory/'injected.patch').write_text(patch)
                run=[sys.executable,str(root/'scripts/verify.py'),'edit','--unity',exe,'--project',str(tree),'--out',str(directory/'run'),'--filter',mutation['test']]
                with (directory/'wrapper.log').open('w') as log:subprocess.run(run,stdout=log,stderr=subprocess.STDOUT,check=False)
                xml=directory/'run/tests.xml'
                if not xml.exists():status['status']='INVALID_NO_EXECUTED_TEST'
                else:
                    cases=[x for x in ET.parse(xml).getroot().findall('.//test-case') if mutation['test'] in x.get('fullname',x.get('name',''))]
                    if len(cases)!=1:status['status']='INVALID_TEST_SELECTION'
                    else:status['status']='KILLED' if cases[0].get('result')=='Failed' else 'SURVIVED' if cases[0].get('result')=='Passed' else 'NOT_RUN'
            finally:
                subprocess.run(['git','worktree','remove','--force',str(tree)],cwd=root,check=True)
    result['status']='PASSED' if all(m['status']=='KILLED' for m in result['mutants']) else 'FAILED_OR_PARTIAL'
    return finish(0 if result['status']=='PASSED' else 1,'Exact fixture files were never edited. Inspect individual failure XML and injected patches before claiming meaningful kills.')
if __name__=='__main__':sys.exit(main())
