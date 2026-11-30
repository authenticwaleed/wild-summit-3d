import json
from pathlib import Path
p=Path(__file__).resolve().parents[1]/'Docs/WildSummit/levels.json'
d=json.loads(p.read_text()); rows=d['levels']; errors=[]
def check(ok,msg):
    if not ok: errors.append(msg)
check(d['level_count']==len(rows)==100,'Count must be 100')
check(len({r['name'] for r in rows})==100,'Duplicate names')
regions=[('Beach Camp',1),('Lost Jungle',17),('Crystal Caves',16),('Frozen Heights',16),('Ancient Ruins',16),('Burning Mountain',17),('Sky Fortress',17)]
check([r['region'] for r in rows]==[n for n,c in regions for _ in range(c)],'Region order/count')
for i,r in enumerate(rows,1):
    check(r['id']==f'WS{i:03}' and r['number']==i,f'ID/number {i}')
    check(r['predecessor']==(f'WS{i-1:03}' if i>1 else None),f'Predecessor {i}')
    check(r['successor']==(f'WS{i+1:03}' if i<100 else None),f'Successor {i}')
    for key in ['start','finish','objective','hazard','guaranteed_supply_or_prerequisite','checkpoint_ids']:
        check(bool(r.get(key)),f'{i}: missing {key}')
    check(len(set(r['checkpoint_ids']))==len(r['checkpoint_ids']),f'Duplicate checkpoints {i}')
if errors: raise SystemExit('FAIL:\n'+'\n'.join(errors))
print('PASS: static catalog count, IDs, region order, links and required fields. Not a gameplay or quest feasibility test.')
