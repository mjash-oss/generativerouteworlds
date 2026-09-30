"""Independent Python inspection of dummy output records, not a Unity/C# test runner.
No third-party serializer replacement is shipped to the player. This uses stdlib JSON
and a small documented scientific-hash oracle; it never repairs or regenerates files.
"""
from __future__ import annotations
import hashlib, json, math, pathlib, re
from golden_reference import h as seed_hash

def canonical(value):
    """Reference encoding for the candidate's limited JSON scientific payload types."""
    if value is None:return 'null'
    if value is True:return 'true'
    if value is False:return 'false'
    if isinstance(value,str):return json.dumps(value,ensure_ascii=True)
    if isinstance(value,int):return str(value)
    if isinstance(value,float):
        if not math.isfinite(value):raise ValueError('nonfinite')
        return '0' if value==0 else format(value,'.17g').replace('E','e')
    if isinstance(value,list):return '['+','.join(map(canonical,value))+']'
    if isinstance(value,dict):return '{'+','.join(canonical(k)+':'+canonical(value[k]) for k in sorted(value))+ '}'
    raise TypeError(type(value).__name__)
def digest(value):return hashlib.sha256(canonical(value).encode('utf-8')).hexdigest()
def pairs(items):
    result={}
    for k,v in items:
        if k in result:raise ValueError('duplicate JSON key: '+k)
        result[k]=v
    return result
def parse(text):return json.loads(text,object_pairs_hook=pairs,parse_constant=lambda v: (_ for _ in ()).throw(ValueError('nonfinite '+v)))
def load_envelope(path):
    outer=parse(pathlib.Path(path).read_text(encoding='utf-8'))
    if set(outer)!={'schema_version','record_type','payload_sha256','payload_json'}:raise ValueError('envelope shape')
    if outer['schema_version']!=1:raise ValueError('unsupported envelope schema')
    actual=hashlib.sha256(outer['payload_json'].encode('utf-8')).hexdigest()
    if actual!=outer['payload_sha256']:raise ValueError('corrupt-record')
    return parse(outer['payload_json']),outer

def require_complete(journal):
    p=journal['participant'];c=journal['checkpoint'];responses=c['responses']
    if len(responses)!=4:raise ValueError('missing-response')
    if len({r['response_id'] for r in responses})!=4:raise ValueError('duplicate-response')
    for i,r in enumerate(responses):
        if not r['submitted'] or not r['displayed'] or r['prompt_index']!=i or r['run_id']!=c['run_id']:raise ValueError('missing-response')
        if not r['final_text'].strip() and not r['blank_confirmed']:raise ValueError('blank-confirmation')
        if r['onset_elapsed_s']>r['submitted_elapsed_s']:raise ValueError('response-clock')
        if r['capture_type']!='text' or r['prompt_version']!='assay-1-v1':raise ValueError('response-version')
    runs=[r['run_id'] for r in p['earnings']];sessions=[r['study_session_key'] for r in p['earnings']]
    if len(runs)!=len(set(runs)) or len(sessions)!=len(set(sessions)):raise ValueError('duplicate-fare')
    if any(not 0<=r['amount_cents']<=15000 for r in p['earnings']):raise ValueError('earnings-range')
    if c['phase']!=7 or c['run_id'] not in p['completed_run_ids']:raise ValueError('completion-transaction')

def check_ack(item):
    r=item['receipt']
    if not r or not r['simulated']:raise ValueError('not-simulated')
    if r['payload_id']!=item['payload_id'] or r['payload_sha256']!=item['payload_sha256']:raise ValueError('ack-mismatch')
    if r['status'] not in ('accepted','duplicate'):raise ValueError('ack-status')
    if r['receipt_id']!=seed_hash(item['payload_id'],item['payload_sha256'],'dummy-receipt-v1'):raise ValueError('receipt-id')

def resolve(root,reference):
    if reference['kind'] not in ('world','day','drive','probe','payload','telemetry'):raise ValueError('unknown reference kind')
    if not re.fullmatch('[a-f0-9]{64}',reference['sha256']):raise ValueError('reference hash')
    obj,envelope=load_envelope(root/(reference['kind']+'_'+reference['sha256']+'.json'))
    if envelope['payload_sha256']!=reference['sha256']:raise ValueError('manifest-mismatch')
    return obj

def inspect_player_output(root):
    root=pathlib.Path(root);journal,envelope=load_envelope(root/'profile.json');smoke,_=load_envelope(root/'smoke.json')
    if smoke['scope']!='native-scripted-fixture-not-human-input-not-vehicle-physics' or not smoke['simulated_ack']:raise ValueError('wrong evidence scope')
    if smoke['journal_hash']!=envelope['payload_sha256']:raise ValueError('smoke/profile hash mismatch')
    if smoke['run_id']!=journal['checkpoint']['run_id'] or smoke['submissions']!=4:raise ValueError('smoke identity/count mismatch')
    require_complete(journal);c=journal['checkpoint'];world=resolve(root,c['world']);day=resolve(root,c['day']);drive=resolve(root,c['drive']);probe=resolve(root,c['probe'])
    if digest(drive['content'])!=drive['content_id']:raise ValueError('drive scientific content hash')
    if world['world_id']!=c['world']['id'] or day['day_id']!=c['day']['id'] or drive['run_id']!=c['run_id']:raise ValueError('parent identity mismatch')
    expected=['Summarize the route.','Describe the different zones you remember along the route.','Describe key moments you remember from your drives.','Describe turn-by-turn directions to help a relief driver fill in for you.']
    if probe['prompts']!=expected:raise ValueError('exact assay wording/order')
    if len({i['planned']['call_id'] for i in c['instances']})!=6 or not c['event_instances']:raise ValueError('missing actual realizations')
    for item in journal['outbox']:
        resolve(root,item['payload'])
        if item['state']!=2:raise ValueError('pending outbox at claimed successful smoke')
        check_ack(item)
    for ref in c['telemetry_chunks']:resolve(root,ref)
    return {'scope':'independent byte/hash/record inspection of supplied output; no rendering certification','run_id':c['run_id'],'submissions':4,'distinct_object_calls':6,'event_instances':len(c['event_instances']),'segments':c['segment_number'],'journal_sha256':envelope['payload_sha256'],'acknowledgements':len(journal['outbox']),'simulated':True}
