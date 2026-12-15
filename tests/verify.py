"""Check four Unity logs, including the leader's save readback."""
import re
import sys
from pathlib import Path
from statistics import median
from math import ceil

run = Path(sys.argv[1] if len(sys.argv)>1 else Path('.build/current').read_text().strip())
leader = (run / '1/run.log').read_text(errors='replace')
assert 'saved True victory=True quests=4' in leader, 'Missing save readback'
slots = set()
for directory in ('1','2','3','4'):
    log = (run / directory / 'run.log').read_text(errors='replace')
    assert not re.search(r'^\w*Exception:|^SilkLAN: ',log,re.M), directory
    match = re.search(r'TRIAL [\d.]+ (\d) start hp=7',log)
    assert match, directory
    slot = int(match[1])
    slots.add(slot)
    assert 'after hp=5 quests=4' in log
    assert 'victory quests=4' in log
    assert re.search(r'Tut_03 \d+ ready=True count=4 avatars=3',log)
    assert re.search(r'boss \d+ .* avatars=3', log)
    assert re.findall(r'SilkLAN duel (\d) to (\d) hp (\d+) -> (\d+)',log)==[
        (str((slot-2)%4+1),str(slot),'7','6'),
        (str((slot-2)%4+1),str(slot),'6','5')]
    print('PASS slot',slot,'progress, PvP, travel, boss encounter and victory')
assert slots=={1,2,3,4}
hits = (run / '1/BepInEx/LogOutput.log').read_text()
hp = re.findall(r'\[Hit\].*Mossbone Mother#\d+ hp=(\d+)',hits)
assert hp==['100','80','60','40','20','0'],hp
print('PASS leader boss HP',hp,'and save readback')
start = float(re.search(r'TRIAL ([\d.]+) 1 Tut_03 8',leader)[1])
end = float(re.search(r'TRIAL ([\d.]+) 1 victory',leader)[1])
for slot in '234':
    values = sorted(float(v) for t,v in re.findall(r'TRIAL ([\d.]+) 1 echo '+slot+r' ([\d.]+)',leader) if start<=float(t)<=end)
    assert len(values)>10
    print(f'Guest {slot} enemy-frame echo, n={len(values)}, median {median(values):.1f} ms, p95 {values[ceil(.95*len(values))-1]:.1f} ms')
