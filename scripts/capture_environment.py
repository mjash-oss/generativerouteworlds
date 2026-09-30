#!/usr/bin/env python3
"""Allowlisted tool/environment provenance; never dumps environment variables or secrets."""
import datetime, hashlib, json, os, pathlib, platform, shutil, subprocess, sys
ROOT=pathlib.Path(__file__).resolve().parents[1]
out=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'provenance/environment.json'
if out.exists():raise SystemExit('Refusing to overwrite environment evidence; choose a new path')
commands=[['uname','-a'],['git','--version'],['python3','--version'],['node','--version'],['dotnet','--info'],['mono','--version'],['mcs','--version'],['csc','-version'],['Unity','-version']]
data={'schema_version':1,'captured_utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'platform':platform.platform(),'machine':platform.machine(),'python':sys.version,'display_present':bool(os.environ.get('DISPLAY') or os.environ.get('WAYLAND_DISPLAY')),'commands':[],'environment_policy':'Allowlist only. No credentials, private data, full prompts or complete environment dump.'}
if pathlib.Path('/etc/os-release').exists():data['os_release']=pathlib.Path('/etc/os-release').read_text()
for cmd in commands:
    resolved=shutil.which(cmd[0]);entry={'requested':cmd,'resolved':resolved}
    if not resolved:entry.update(status='NOT_FOUND',exit_code=None,output='No process started')
    else:
        try:
            p=subprocess.run(cmd,capture_output=True,text=True,timeout=15);entry.update(status='EXECUTED',exit_code=p.returncode,output=p.stdout+p.stderr)
        except (OSError,subprocess.TimeoutExpired) as e:entry.update(status='FAILED',output=str(e))
    data['commands'].append(entry)
data['unity_locations_checked']={str(p):p.exists() for p in map(pathlib.Path,['/opt/Unity/Editor/Unity','/opt/unity/Editor/Unity','/Applications/Unity/Hub/Editor/6000.0.62f1/Unity.app/Contents/MacOS/Unity','/usr/bin/Unity'])}
data['resource_limits']={'cpu_count':os.cpu_count()}
if pathlib.Path('/proc/meminfo').exists():data['resource_limits']['mem_total']=pathlib.Path('/proc/meminfo').read_text().splitlines()[0]
out.parent.mkdir(parents=True,exist_ok=True);out.write_text(json.dumps(data,indent=2)+'\n');print(json.dumps(data,indent=2))
