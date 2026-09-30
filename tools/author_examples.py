#!/usr/bin/env python3
"""Author a NEW directory of synthetic explanatory records, NEVER golden expectations.
These are not C#-emitted records, player output, exposure evidence or approved study data.
The seed ledger is the pre-code independent fixture; physical/timing entries below are hand examples.
"""
import argparse,copy,json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'oracles'))
from golden_reference import h,uniform
from record_checks import canonical,digest

def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--out',type=pathlib.Path,required=True);args=p.parse_args();out=args.out.resolve()
 if out.exists():p.error('Choose a new output directory. Existing examples and golden fixtures are never overwritten.')
 if 'golden' in out.parts:p.error('Not a golden updater')
 out.mkdir(parents=True);store=out/'authored-store';store.mkdir();named={}
 def save(name,value): (out/(name+'.json')).write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n');named[name]=value
 def stored(key,typename,value):
  payload=canonical(value);envelope={'schema_version':1,'record_type':'Popmem.Domain.'+typename,'payload_sha256':digest(value),'payload_json':payload}
  (store/(key+'.json')).write_text(canonical(envelope)+'\n')
 def manifest(kind,id,typename,value):
  checksum=digest(value);stored(kind+'_'+checksum,typename,value);save(kind,value);return {'id':id,'sha256':checksum,'kind':kind}
 def pose(s,lateral=0):
  x,z,yaw=(lateral,s,0) if s<=40 else (s-40,40-lateral,90) if s<=60 else (20+lateral,s-20,0)
  return {'x_m':x,'y_m':0,'z_m':z,'yaw_deg':yaw}
 def utc(sec):return '2026-09-08T12:00:%02d.0000000+00:00'%sec
 classes=['industrial','commercial','residential'];locations=[15,35,55,75,95,110]
 stamp=json.loads((ROOT/'Assets/Popmem/Resources/FixtureStamp.json').read_text())['scene_sha256'];gold=json.loads((ROOT/'golden/seed-ledger-qa-001.json').read_text());root=gold['participant_root']
 nodes=[{'id':i,'pose':{'x_m':x,'y_m':0,'z_m':z,'yaw_deg':0}} for i,x,z in [('a',0,0),('j',0,40),('k',20,40),('b',20,100),('wrong',-20,40)]]
 edges=[{'id':i,'from':a,'to':b,'surface':'asphalt-qa','prescribed':prescribed,'canonical_start_s_m':s0,'canonical_end_s_m':s1,'length_m':length,'speed_limit_mps':8} for i,a,b,s0,s1,length,prescribed in [('e0','a','j',0,40,40,True),('e1','j','k',40,60,20,True),('e2','k','b',60,120,60,True),('e0r','j','a',40,0,40,True),('e1r','k','j',60,40,20,True),('e2r','b','k',120,60,60,True),('branch','j','wrong',40,40,20,False),('branch-r','wrong','j',40,40,20,False)]]
 probabilities=[[.7,.2,.1],[.15,.7,.15],[.1,.2,.7]]
 priors=[{'id':c+'-prior','class_ids':classes,'probabilities':probs,'encounter_model':'fixed-candidates-v1','encounter_units':'candidates-per-drive','candidate_count':6} for c,probs in zip(classes,probabilities)]
 zones=[{'id':'zone-'+c,'class_id':c,'prior_id':c+'-prior','spatial_reference':'canonical-route-metres','start_s_m':i*40,'end_s_m':(i+1)*40,'passage_ids':[['passage-1'],['passage-1','passage-2'],['passage-2']][i]} for i,c in enumerate(classes)]
 passages=[{'id':'passage-'+str(i+1),'dimension':'class-mixture','a_zone':'zone-'+classes[i],'b_zone':'zone-'+classes[i+1],'adapter_id':'fixture-context-v1','a':0,'b':1,'midpoint':40*(i+1),'width':10,'function':1,'clock':0,'width_units':'m','width_definition':'full-linear-ramp'} for i in range(2)]
 world={'schema_version':1,'world_id':'compact-world-v1','world_version':'1','scene_ref':'Assets/Popmem/Scenes/Fixture.unity','scene_sha256':stamp,'route_id':'route-ab','catalogue_version':'placeholder-catalogue-v1','envelope_version':'appearance-envelope-qa-v1','load_metadata':'fixed-authored-native-fixture;not-procedural','route_length_m':120,'canonical_direction':0,'nodes':nodes,'edges':edges,'prescribed_edges':['e0','e1','e2'],'zones':zones,'passages':passages,'priors':priors,'object_sites':[{'id':'site-'+str(i),'s_m':s,'pose':pose(s,-5)} for i,s in enumerate(locations)],'event_sites':[{'id':'event-site','s_m':90,'pose':pose(90,5)}],'checkpoints':[{'id':'safe-'+str(i),'s_m':s,'pose':pose(s)} for i,s in enumerate([0,30,70,115,120])],'controls':['control-00']}
 wr=manifest('world',world['world_id'],'WorldManifest',world)
 day={'schema_version':1,'study_day_ordinal':1,'day_id':'day-001','world_id':world['world_id'],'time_label':'daylight-qa','context_label':'clear-qa','day_root':gold['day_root'],'global_traffic_factor':1,'global_activity_factor':1,'zone_factors':[{'zone_id':z['id'],'traffic':1,'activity':1} for z in zones],'distribution_ids':[pr['id'] for pr in priors]}
 dr=manifest('day',day['day_id'],'DayManifest',day);objects=[];ledger=[]
 for i,(seed,s) in enumerate(zip(gold['objects'],locations)):
  # All six sites are outside the open transition intervals: endpoint priors are hand-selected by zone.
  zone=0 if s<=35 else 1 if s<=75 else 2;weights=[0,0,0];weights[zone]=1
  obj=dict(seed);obj.update(catalogue_version=world['catalogue_version'],envelope_version=world['envelope_version'],source_prior='route-mixture-v1',source_coordinate_s_m=s,source_prior_ids=[pr['id'] for pr in priors],source_zone_weights=weights,pose=pose(s,-5),behaviour='stationary-roadside-qa',trigger_min_s_m=s-5,trigger_max_s_m=min(120,s+5),realized_prior=probabilities[zone],prior_class_ids=classes);objects.append(obj)
  for suffix,field in [('class','class_key'),('appearance/u','u_key'),('appearance/v','v_key'),('behaviour','behaviour_key')]:ledger.append({'name':obj['call_id']+'/'+suffix,'key':seed[field],'draw':uniform(seed[field])})
 event={'call_id':'pulse-00','actor_identity_id':'roadside-pulse-qa','event_class':'roadside','variant':'pulse','site_id':'event-site','event_key':gold['event_key'],'min_s_m':85,'max_s_m':100,'expected_duration_s':3,'period_s':1,'amplitude':.1,'preconditions':['on-prescribed-route'],'persistence_ref':'','safety_policy':'visual-child-only-v1','exposure_policy':'potential-exposure-qa-v1'}
 signal={'signal_id':'control-00','phase_policy':'fixed-mutual-exclusion-qa-v1','signal_key':gold['signal_key'],'clock':1,'s_m':60,'actor_go_s':4,'player_go_s':4,'clearance_s':1,'phase_offset_s':0,'intended_arrival_condition':'none;cycle-is-not-rewritten'}
 for name,key in [('pulse-00/event',gold['event_key']),('control-00/signal',gold['signal_key'])]:ledger.append({'name':name,'key':key,'draw':uniform(key)})
 content={'schema_version':1,'seed_schema':'popmem.seed.v1','base_drive':gold['base_drive'],'day_id':day['day_id'],'session_id':'session-001','content_slot':'slot-001','world':wr,'day':dr,'direction':0,'objects':objects,'events':[event],'signals':[signal],'seed_ledger':ledger}
 run='run-example-authored-0001';segment='segment-example-authored-0001';overlay={'overlay_id':'normal-qa-v1','mode_key':h(content['base_drive'],'normal-qa-v1','overlay'),'scoring_policy':'fare-tip-qa-v1','mode':0,'authorized_changes':['scoring_policy','input_capability']}
 drive={'schema_version':1,'run_id':run,'content_id':digest(content),'content':content,'overlay':overlay};dref=manifest('drive',run,'DriveManifest',drive)
 probe={'schema_version':1,'assay_id':'assay-1','prompt_version':'assay-1-v1','response_policy':'text-sequential-confirm-blank-v1','history_version':'history-v1','prompts':json.loads((ROOT/'golden/assay-1-v1.json').read_text())['prompts'],'target_refs':[]};pref=manifest('probe','assay-1','ProbeManifest',probe)
 responses=[]
 for i in range(4):
  text='DUMMY SYNTHETIC EXAMPLE '+str(i)+' — not a participant response.\nUnicode 水 and "quotes".'
  responses.append({'response_id':h(run,str(i),'assay-1-v1','response'),'run_id':run,'prompt_version':'assay-1-v1','capture_type':'text','final_text':text,'draft_text':text,'prompt_index':i,'displayed':True,'has_first_input':True,'submitted':True,'blank_confirmed':False,'onset_utc':utc(15+i),'first_input_utc':utc(15+i),'submitted_utc':utc(16+i),'onset_segment':segment,'first_input_segment':segment,'submission_segment':segment,'onset_elapsed_s':15+i,'first_input_elapsed_s':15+i,'submitted_elapsed_s':16+i})
 instances=[{'schema_version':1,'instance_id':h(run,segment,o['call_id'],'instance'),'run_id':run,'segment_id':segment,'planned':o} for o in objects]
 ei={'schema_version':1,'instance_id':h(run,segment,'pulse-00','event-instance'),'run_id':run,'segment_id':segment,'planned':event,'pose':pose(90,5)}
 calls=[{'call_id':o['call_id'],'instance_id':instance['instance_id'],'reason':'synthetic-explanatory-record-not-runtime','started_segment':segment,'status':3,'started_simulation_s':(s-5)/8,'completed_simulation_s':(s-5)/8} for o,instance,s in zip(objects,instances,locations)]
 calls.append({'call_id':'pulse-00','instance_id':ei['instance_id'],'reason':'synthetic-explanatory-record-not-runtime','started_segment':segment,'status':3,'started_simulation_s':85/8,'completed_simulation_s':85/8+3})
 exposure=[{'call_id':c['call_id'],'instance_id':c['instance_id'],'policy':'potential-exposure-qa-v1','planned':True,'instantiated':True,'potentially_visible':False,'criterion_eligible':False,'potential_duration_s':0,'closest_distance_m':1000000,'occlusion_evidence':'not-measured','interpretation':'not-attention-or-memory'} for c in calls]
 history={'identity_id':'construction-qa','event_class':'construction','last_day_ordinal':1,'stage':1}
 report={'policy_id':'fare-tip-qa-v1','run_id':run,'fare_cents':5000,'tip_cents':10000,'total_cents':15000,'successful':True,'mode':0}
 audit=[{'kind':'synthetic-example','reason':'Authored by Python for schema review, not a captured Unity journey.','channel':'diagnostic','cue_id':'example','utc':utc(19),'run_id':run,'segment_id':segment,'sequence':0,'elapsed_s':19}]
 checkpoint={'schema_version':1,'segment_number':1,'probe_index':4,'run_id':run,'segment_id':segment,'edge_id':'e2','telemetry_segment':segment,'override_reason':'','phase':7,'resume_phase':3,'world':wr,'day':dr,'drive':dref,'probe':pref,'safe_pose':pose(120),'actual_pose':pose(120),'planned_s_m':120,'safe_s_m':120,'actual_s_m':120,'travel_progress':1,'next_sequence':1,'clock':{'run_elapsed_s':19,'simulation_s':15,'utc':utc(19),'domain':'run-monotonic-accumulated;restart-origin-reset'},'calls':calls,'instances':instances,'event_instances':[ei],'exposures':exposure,'incidents':[],'responses':responses,'audit':audit,'telemetry_chunks':[],'persistent_event_state':history,'signal':{'signal_id':'control-00','arrived':True,'stopped':False,'crossed':True,'arrival_simulation_s':6.75,'wait_s':0,'crossing_simulation_s':7.5,'crossing_right_of_way':1},'report':report,'is_qa_rerun':False}
 save('checkpoint',checkpoint)
 payloadid='result-'+run;payload={'schema_version':1,'dummy_qa':True,'payload_id':payloadid,'participant_key':root,'run_id':run,'content_id':drive['content_id'],'checkpoint':copy.deepcopy(checkpoint),'probe':pref};payloadref=manifest('payload',payloadid,'ResultPayload',payload)
 item={'payload_id':payloadid,'payload_sha256':payloadref['sha256'],'payload':payloadref,'state':2,'attempts':[{'ordinal':1,'started_utc':utc(19),'completed_utc':utc(20),'result':'acknowledged-simulated','simulated':True}],'receipt':{'payload_id':payloadid,'payload_sha256':payloadref['sha256'],'receipt_id':h(payloadid,payloadref['sha256'],'dummy-receipt-v1'),'status':'accepted','simulated':True}}
 sessionkey=h(world['world_id'],day['day_id'],'session-001','study-session')
 participant={'schema_version':1,'alias_nonce':0,'participant_key':root,'display_code':str(int(root[:16],16)%1000000000).zfill(9),'alias':'QA-Finch-'+h(root,'0','alias')[:8],'identity_kind':'DUMMY-NOT-AUTHENTICATION','earnings':[{'run_id':run,'study_session_key':sessionkey,'content_id':drive['content_id'],'amount_cents':15000}],'completed_run_ids':[run],'completed_study_sessions':[sessionkey],'history':[{'run_id':run,'day_id':day['day_id'],'session_id':'session-001','content_id':drive['content_id'],'outcome':'completed','mode':0,'counts_as_study_session':True}],'days':[{'day_id':day['day_id'],'world_id':world['world_id'],'day_sha256':dr['sha256'],'study_day_ordinal':1}],'challenge_unlocked':True,'last_checkpoint_ref':'profile-journal','construction':history}
 launch={'schema_version':1,'study_day_ordinal':1,'run_id':run,'segment_id':segment,'utc':utc(0),'day_id':'day-001','session_id':'session-001','content_slot':'slot-001','resolved_precedence':'synthetic-explanatory-example','override_reason':'not an executed launch','resolution':'authored-example','explicit_override_fields':[],'mode':0,'direction':0,'dummy_qa':True,'test_driver':True}
 checkpoint=copy.deepcopy(checkpoint);checkpoint['clock']['run_elapsed_s']=20;checkpoint['clock']['utc']=utc(20)
 journal={'schema_version':1,'revision':1,'participant':participant,'checkpoint':checkpoint,'outbox':[item],'launch_history':[launch]};save('profile-journal',journal);stored('profile','ProfileJournal',journal);save('outbox-item',item);save('participant',participant);save('probe-responses',responses);save('seed-ledger',ledger)
 config={'schema_version':1,'study_day_ordinal':1,'dummy_profile':'QA-001','day_id':'day-001','session_id':'session-001','content_slot':'slot-001','direction':0,'mode':0,'resume':False,'test_driver':False,'smoke':False,'qa_rerun_reason':'','operator_override_reason':'','resolved_precedence':'configured-local-defaults < JSON < explicit --qa-* CLI','applied_overrides':[]};save('launch',config)
 (out/'EXAMPLE_PROVENANCE.json').write_text(json.dumps({'schema_version':1,'scope':'SYNTHETIC AUTHORED EXAMPLES; NOT C# OUTPUT, NOT UNITY EXECUTION, NOT EXPOSURE EVIDENCE','authoring_source':'tools/author_examples.py','seed_source':'golden/seed-ledger-qa-001.json (pre-code independent oracle)','scene_source_stamp':stamp,'world_sha256':wr['sha256'],'drive_content_sha256':drive['content_id'],'exposure_note':'No criterion-eligible observations asserted; hypothetical realization fields illustrate schema only.'},indent=2)+'\n')
 print('Authored synthetic schema examples at',out,'content_id',drive['content_id'])
if __name__=='__main__':main()
