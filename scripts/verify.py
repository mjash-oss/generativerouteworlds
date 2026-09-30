#!/usr/bin/env python3
"""Thin process/log wrapper around Unity Test Framework/BuildPipeline or dotnet test.
This is NOT a replacement test runner. Missing tools -> NOT_RUN / 77. No golden writes.
Run on a disposable checkout; Unity setup/import may legitimately update native settings.
"""
from __future__ import annotations
import argparse, datetime as dt, json, os, pathlib, re, shutil, subprocess, sys, uuid
import xml.etree.ElementTree as ET

REPO = pathlib.Path(__file__).resolve().parents[1]
def utc(): return dt.datetime.now(dt.timezone.utc).isoformat()
def executable(value):
    if not value: return None
    p=pathlib.Path(value).expanduser()
    return str(p.resolve()) if p.is_file() else shutil.which(value)
def run(args=None):
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('command',choices=['setup','edit','play','build','smoke','managed'])
    p.add_argument('--unity',default=os.environ.get('UNITY_EDITOR','Unity'))
    p.add_argument('--dotnet',default='dotnet')
    p.add_argument('--project',type=pathlib.Path,default=REPO)
    p.add_argument('--out',type=pathlib.Path,required=True,help='New evidence directory; no overwrite')
    p.add_argument('--platform',choices=['windows','linux','macos'],default='linux')
    p.add_argument('--player',type=pathlib.Path)
    p.add_argument('--filter',default='')
    p.add_argument('--timeout',type=int,default=1800)
    p.add_argument('--nographics',action='store_true',help='Allowed only for EditMode; never graphics evidence')
    a=p.parse_args(args);project=a.project.resolve();out=a.out.resolve()
    if out.exists(): p.error('Evidence directory already exists; choose a new one. Logs must not be overwritten.')
    if (project/'golden') in out.parents or out==project/'golden': p.error('Output cannot be in golden fixtures')
    if a.nographics and a.command!='edit': p.error('-nographics is allowed only for EditMode, not native UI/player evidence')
    out.mkdir(parents=True);record={'schema_version':1,'command_kind':a.command,'started_utc':utc(),'project':str(project),'output':str(out),'platform_requested':a.platform,'status':'NOT_RUN','native_graphics_verified':False,'exit_code':77,'reason':'','process_started':False}
    result_file=out/'result.json';log=out/'native.log';process_log=out/'process.log';xml=out/'tests.xml'
    def finish(code,status,reason):
        record.update(exit_code=code,status=status,reason=reason,finished_utc=utc());result_file.write_text(json.dumps(record,indent=2)+'\n');print(json.dumps(record,indent=2));return code
    if a.command=='managed':
        exe=executable(a.dotnet)
        cmd=([exe,'test',str(project/'tools/ManagedTests/Popmem.ManagedTests.csproj'),'--configuration','Release','--logger','trx;LogFileName=managed.trx','--results-directory',str(out)] if exe else [])
        if a.filter and exe:cmd+=['--filter',a.filter]
    elif a.command=='smoke':
        exe=executable(str(a.player)) if a.player else None
        if exe and pathlib.Path(exe).suffix=='.app':p.error('Pass macOS .app/Contents/MacOS executable, not the application directory')
        # Explicitly new dummy identity, not an existing profile or research data. Never request credentials.
        profile='QA-SMOKE-'+uuid.uuid4().hex[:12];record['dummy_profile']=profile
        cmd=([exe,'-logFile',str(log),'--qa-profile',profile,'--qa-day','day-001','--qa-day-ordinal','1','--qa-session','session-001','--qa-slot','slot-001','--qa-test-driver','true','--qa-smoke','true'] if exe else [])
    else:
        exe=executable(a.unity);cmd=([exe,'-batchmode','-projectPath',str(project),'-logFile',str(log)] if exe else [])
        if a.nographics:cmd+=['-nographics']
        if exe and a.command in ('edit','play'):
            cmd+=['-runTests','-testPlatform','EditMode' if a.command=='edit' else 'PlayMode','-testResults',str(xml)]
            if a.filter:cmd+=['-testFilter',a.filter]
        elif exe:
            method='Popmem.Editor.CandidateBuild.Setup' if a.command=='setup' else 'Popmem.Editor.CandidateBuild.BuildPlayer'
            cmd+=['-executeMethod',method,'-quit']
            if a.command=='build':
                dest=out/('RouteMemory.exe' if a.platform=='windows' else 'RouteMemory.app' if a.platform=='macos' else 'RouteMemory')
                cmd+=['--qa-build-target',a.platform,'--qa-build-output',str(dest)];record['player_output']=str(dest)
    record['argv']=cmd;record['requested_tool']=a.dotnet if a.command=='managed' else str(a.player) if a.command=='smoke' else a.unity
    if not exe:
        process_log.write_text('NOT_RUN: requested executable was not found. No compiler/test/player process started.\n')
        return finish(77,'NOT_RUN','Required executable not found; not a failed test and not a pass')
    env=os.environ.copy();env['POPMEM_REPO']=str(project);record['process_started']=True
    try:
        with process_log.open('w') as output:
            proc=subprocess.run(cmd,cwd=project,env=env,stdout=output,stderr=subprocess.STDOUT,timeout=a.timeout,check=False)
        record['native_process_exit_code']=proc.returncode
    except subprocess.TimeoutExpired:
        return finish(1,'FAILED_TIMEOUT','Process timeout; inspect preserved output. Native acceptance not established.')
    except OSError as e:
        return finish(1,'FAILED_LAUNCH',str(e))
    native=log.read_text(errors='replace') if log.exists() else '';combined=native+process_log.read_text(errors='replace')
    record['compiler_error_lines']=[s for s in combined.splitlines() if re.search(r'error CS\d+|Scripts have compiler errors|compilation failed',s,re.I)]
    record['warning_lines']=[s for s in combined.splitlines() if re.search(r'warning CS\d+|POPMEM_COMMAND_REJECTED',s)]
    if proc.returncode or record['compiler_error_lines']:return finish(1,'FAILED','Nonzero native exit or compiler errors; see actual logs')
    if a.command in ('edit','play'):
        if not xml.exists():return finish(1,'FAILED_NO_RESULTS','Unity exited without required test XML')
        try:
            root=ET.parse(xml).getroot();cases=root.findall('.//test-case');failed=[c.attrib for c in cases if c.get('result')=='Failed'];skipped=[c.attrib for c in cases if c.get('result') not in ('Passed','Failed')]
            record.update(test_cases=len(cases),test_failed=len(failed),test_skipped=len(skipped))
            if not cases or failed or skipped or int(root.get('failed','0')):return finish(1,'FAILED_OR_PARTIAL','Missing, failing or skipped tests; no all-pass claim')
        except (ET.ParseError,ValueError) as e:return finish(1,'FAILED_RESULTS',str(e))
        return finish(0,'PASSED_UNITY_TESTS','Actual native test XML contains executed passes; inspect scope before attributing visual/manual approval')
    if a.command=='setup' and 'POPMEM_SETUP_PASS' not in native:return finish(1,'FAILED_SETUP','Required setup completion marker missing')
    if a.command=='build':
        if 'POPMEM_BUILD_RESULT Succeeded errors=0' not in native:return finish(1,'FAILED_BUILD','Required native build report marker missing')
        artifact=pathlib.Path(record['player_output'])
        if not artifact.exists() or (artifact.is_file() and artifact.stat().st_size==0):return finish(1,'FAILED_BUILD_OUTPUT','Native build reported success without its requested nonempty artifact')
        if a.platform=='macos' and not (artifact/'Contents/MacOS').is_dir():return finish(1,'FAILED_BUILD_OUTPUT','macOS application lacks its executable directory')
    if a.command=='smoke':
        if 'POPMEM_SMOKE_PASS' not in native or 'POPMEM_SMOKE_FAIL' in native:return finish(1,'FAILED_SMOKE','No successful native journey marker')
        try:
            match=re.search(r'POPMEM_DUMMY_ROOT ([^\r\n]+)',native)
            if not match:raise ValueError('Dummy output root not recorded')
            root=pathlib.Path(match.group(1).strip())
            sys.path.insert(0,str(project/'oracles'))
            from record_checks import inspect_player_output
            evidence=inspect_player_output(root);record['inspected_player_output']=evidence
            # Inspection copy is restricted to this run's explicitly generated dummy state directory.
            if root.parent.name!='PopmemDummyQA' or not re.fullmatch('[a-f0-9]{64}',root.name):raise ValueError('Unexpected output root; refusing copy')
            shutil.copytree(root,out/'inspected-dummy-output',ignore=shutil.ignore_patterns('writer.lock'))
        except Exception as e:return finish(1,'FAILED_OUTPUT_INSPECTION',str(e))
    if a.command=='managed':
        trx=out/'managed.trx'
        if not trx.exists():return finish(1,'FAILED_NO_RESULTS','dotnet returned no TRX')
        try:
            root=ET.parse(trx).getroot();ns={'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
            counters=root.find('.//t:Counters',ns);cases=root.findall('.//t:UnitTestResult',ns)
            if counters is None or not cases:raise ValueError('Missing executed test cases or TRX counters')
            total=int(counters.get('total','0'));passed=int(counters.get('passed','0'));executed=int(counters.get('executed','0'))
            record.update(test_cases=len(cases),test_passed=passed,test_executed=executed)
            if total<=0 or total!=executed or total!=passed or any(c.get('outcome')!='Passed' for c in cases):return finish(1,'FAILED_OR_PARTIAL','TRX contains missing, failing, or unexecuted tests')
        except (ET.ParseError,ValueError) as e:return finish(1,'FAILED_RESULTS',str(e))
        record['scope']='supplementary managed NUnit only; not Unity EditMode or player'
    return finish(0,'PASSED','Process/log/output checks passed within the recorded scope; manual graphics approval is separate')
if __name__=='__main__':sys.exit(run())
