#!/usr/bin/env python3
"""Independent oracle, not a C# implementation test and not a golden updater.
Running prints deterministic data; committed golden files are read-only inputs.
Encoding is specified here before the implementation: big-endian u32 UTF-8 lengths.
"""
import hashlib, struct, json, math
SEED_SCHEMA = 'popmem.seed.v1'
def h(*parts):
    return hashlib.sha256(b''.join(struct.pack('>I',len(x.encode('utf-8')))+x.encode('utf-8')
                           for x in (SEED_SCHEMA,)+parts)).hexdigest()
def uniform(key):
    return (int(key[:16],16) >> 11) / 9007199254740992.0

def select(probabilities, draw):
    if not 0 <= draw < 1 or not probabilities or any(not math.isfinite(x) or x<0 for x in probabilities):
        raise ValueError('invalid draw/prior')
    if abs(sum(probabilities)-1)>1e-12: raise ValueError('not normalized')
    total=0.
    for i,p in enumerate(probabilities):
        total+=p
        if p>0 and draw<total: return i
    return max(i for i,p in enumerate(probabilities) if p>0)

def seed_vectors():
    cases=[[],['a'],['a','bc'],['ab','c'],['é','水'],['QA-001','dummy-profile']]
    return [{'parts':p,'sha256':h(*p),'uniform':uniform(h(*p))} for p in cases]

def ledger(profile='QA-001',day='day-001',session='session-001',slot='slot-001'):
    root=h(profile,'dummy-profile'); dayroot=h(root,'compact-world-v1',day,'day')
    base=h(dayroot,session,slot,'drive')
    entries=[]
    priors=[[.7,.2,.1],[.7,.2,.1],[.15,.7,.15],[.15,.7,.15],[.1,.2,.7],[.1,.2,.7]]
    classes=['industrial','commercial','residential']
    for i,p in enumerate(priors):
        call=f'object-{i:02d}'; ck=h(base,call,'class'); cl=classes[select(p,uniform(ck))]
        identity=f'persistent-{cl}' if i==0 else 'anon-'+h(base,call,'identity')
        ir=h(root,'compact-world-v1',identity)
        uk=h(ir,'appearance/u'); vk=h(ir,'appearance/v'); bk=h(base,call,'behaviour')
        entries.append(dict(call_id=call,class_id=cl,identity_id=identity,class_key=ck,
                            identity_root=ir,u_key=uk,v_key=vk,behaviour_key=bk,
                            appearance_u=uniform(uk),appearance_v=uniform(vk),
                            behaviour_draw=uniform(bk)))
    return dict(seed_schema=SEED_SCHEMA,participant_root=root,day_root=dayroot,
                base_drive=base,objects=entries,signal_key=h(base,'control-00','signal'),
                event_key=h(base,'pulse-00','event'))

def statistics():
    answer=[]; n=8192; epsilon=math.sqrt(math.log(6/1e-6)/(2*n))
    for name,p in [('degenerate',[1.,0.,0.]),('balanced',[1/3]*3),('skewed',[.90,.09,.01])]:
        counts=[0,0,0]
        for i in range(n): counts[select(p,uniform(h(f'battery-{i:05d}','class')))]+=1
        answer.append(dict(prior=name,n=n,counts=counts,epsilon=epsilon,
                           frequencies=[c/n for c in counts],
                           within_bound=all(abs(c/n-q)<=epsilon for c,q in zip(counts,p))))
    return answer
if __name__=='__main__':
    print(json.dumps(dict(seed_vectors=seed_vectors(),ledger=ledger(),statistics=statistics()),indent=2,ensure_ascii=False))
