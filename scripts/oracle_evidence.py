#!/usr/bin/env python3
"""Execute independent Python stochastic and record-fault checks. NOT C#/Unity evidence."""
from __future__ import annotations
import argparse,copy,csv,datetime,hashlib,json,math,pathlib,sys,tempfile
ROOT=pathlib.Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'oracles'))
from golden_reference import h,uniform,select
from record_checks import load_envelope,require_complete,check_ack

def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--out',type=pathlib.Path,required=True);a=p.parse_args();out=a.out.resolve()
 if out.exists():p.error('Choose new evidence directory; no overwrite or seed reroll')
 out.mkdir(parents=True);n=8192;eps=math.sqrt(math.log(6/1e-6)/(2*n));priors=[[1,0,0],[1/3,1/3,1/3],[.9,.09,.01]];counts=[[0,0,0] for _ in priors]
 with (out/'fixed-seed-battery.csv').open('w',newline='') as f:
  writer=csv.writer(f);writer.writerow(['index','seed_name','class_key','uniform_draw','degenerate_bin','balanced_bin','skewed_bin'])
  for i in range(n):
   seed=f'battery-{i:05d}';key=h(seed,'class');draw=uniform(key);bins=[select(prior,draw) for prior in priors]
   for count,bin in zip(counts,bins):count[bin]+=1
   writer.writerow([i,seed,key,repr(draw),*bins])
 results=[{'prior':p,'counts':c,'frequencies':[x/n for x in c],'max_absolute_error':max(abs(x/n-y) for x,y in zip(c,p)),'passed':all(abs(x/n-y)<=eps for x,y in zip(c,p))} for p,c in zip(priors,counts)]
 stats={'scope':'Independent Python reference selector and hashlib ONLY; C# stochastic test NOT_RUN','N':n,'K':3,'alpha_per_prior':1e-6,'epsilon':eps,'precommitted_protocol':'verification/TEST_PLAN.md at first oracle commit','results':results,'seed_battery_sha256':hashlib.sha256((out/'fixed-seed-battery.csv').read_bytes()).hexdigest()};(out/'stochastic.json').write_text(json.dumps(stats,indent=2)+'\n')
 journal,_=load_envelope(ROOT/'examples/synthetic-v1/authored-store/profile.json');require_complete(journal);check_ack(journal['outbox'][0]);baseline=json.loads((ROOT/'golden/seed-ledger-qa-001.json').read_text())
 faults=[]
 def detection(name,expected,action):
  try:action();faults.append({'fault':name,'expected':expected,'status':'NOT_DETECTED'})
  except ValueError as e:faults.append({'fault':name,'expected':expected,'observed':str(e),'status':'DETECTED' if str(e)==expected else 'WRONG_FAILURE'})
 def coupled():
  altered=copy.deepcopy(baseline);altered['objects'][0]['class_key']=h(baseline['base_drive'],'object-00','class','appearance-only-change')
  # Scientific contract says changing appearance cannot alter class keys. This is a record oracle, not execution of a C# mutation.
  if [x['class_key'] for x in altered['objects']]!=[x['class_key'] for x in baseline['objects']]:raise ValueError('class-appearance-coupling')
 detection('class/appearance stream coupling','class-appearance-coupling',coupled)
 changed=copy.deepcopy(journal);changed['checkpoint']['responses'][3]['submitted']=False;detection('missing fourth submission','missing-response',lambda:require_complete(changed))
 changed=copy.deepcopy(journal);changed['participant']['earnings'].append(copy.deepcopy(changed['participant']['earnings'][0]));detection('duplicate fare row','duplicate-fare',lambda:require_complete(changed))
 with tempfile.TemporaryDirectory(prefix='popmem-oracle-fault-') as temp:
  outer=json.loads((ROOT/'examples/synthetic-v1/authored-store/profile.json').read_text());inner=json.loads(outer['payload_json']);inner['checkpoint']['responses'][0]['draft_text']='DUMMY INJECTED CORRUPTION';outer['payload_json']=json.dumps(inner,ensure_ascii=True,separators=(',',':'));path=pathlib.Path(temp)/'profile.json';path.write_text(json.dumps(outer))
  detection('corrupt checkpoint envelope','corrupt-record',lambda:load_envelope(path))
 changed=copy.deepcopy(journal['outbox'][0]);changed['receipt']['payload_sha256']='0'*64;detection('mismatched acknowledgement hash','ack-mismatch',lambda:check_ack(changed))
 report={'scope':'INDEPENDENT PYTHON RECORD/ORACLE FAULT INJECTION ONLY; NOT C# mutation kills or Unity fault-test passes','executed_utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'baseline':'synthetic authored example + pre-code seed ledger validated first','faults':faults,'csharp_mutations_status':'NOT_RUN (separate campaign log)','all_detected':all(x['status']=='DETECTED' for x in faults)};(out/'fault-detection.json').write_text(json.dumps(report,indent=2)+'\n')
 print(json.dumps({'statistics':stats,'fault_evidence':report},indent=2));return 0 if report['all_detected'] and all(x['passed'] for x in results) else 1
if __name__=='__main__':sys.exit(main())
