"""Bundle the same three files for the dedicated server and client. No signing key required."""
from pathlib import Path
import hashlib, io, json, zipfile, sys

kiln, previous, out = map(Path, sys.argv[1:])
sha = lambda b: hashlib.sha256(b).hexdigest()
def require(value):
    if not value:
        raise ValueError('Package verification failed')
def archive(files):
    buf = io.BytesIO()
    with zipfile.ZipFile(buf, 'w') as z:
        for path, data in files.items():
            z.writestr(zipfile.ZipInfo(path), data, zipfile.ZIP_DEFLATED)
    return buf.getvalue()
def rows(files, sep=' '):
    return ''.join(sha(b)+sep+k+'\n' for k,b in files.items()).encode()

require(sha(kiln.read_bytes()) == 'ebec6ae397182ed4d6d22845c4d90318a70776228009bf63851e11043b49cf75')
require(sha(previous.read_bytes()) == '0eb2216d4f22bbb031cc7337de9e6039a9713ab2e3009caf09939f22fd6d5194')
base = 'kiln/mods/ashborne/'
mod = {base+n:(out/'mod'/n).read_bytes() for n in ('Ashborne.dll','kiln.mod.json','mod-icon.png')}
require(json.loads(mod[base+'kiln.mod.json'])['version']=='0.5.0-alpha.1')
with zipfile.ZipFile(kiln) as z:
    core = {i['path']:z.read(i['path']) for i in json.loads(z.read('kiln-runtime.json'))['files']
            if i['component'] in ('core','sigdb-client') and not i['path'].startswith(('kiln/plugins/','kiln/mods/','kiln/tools/'))}
require(rows(core)==(out/'runtime').read_bytes())
with zipfile.ZipFile(previous) as z:
    with zipfile.ZipFile(io.BytesIO(z.read('Server.zip'))) as inner:
        server = {n:inner.read(n) for n in inner.namelist()}
    old = {n:server[n] for n in mod}
    require(rows(dict(sorted(server.items())), '  ')==z.read('Files.sha256'))
    script = z.read('install-amp.py').decode()
    guide = z.read('START-HIER.txt').decode()

helper = (out/'PMC-Update.exe').read_bytes()
update = {'PMC-Update.exe':helper, **mod}
(out/'R4-files.sha256').write_bytes(rows(core)+rows(old))
(out/'previous.bin').write_bytes(archive(old))
(out/'update.bin').write_bytes(archive(update))
(out/'client.bin').write_bytes(archive({**core,**update}))
(out/'files.sha256').write_bytes(rows(core)+rows(update))
payload = archive(mod)
(out/'PMC-R5-Mod.zip').write_bytes(payload)
(out/'signing-input.txt').write_text('PMC-Mod-v1\n'+sha(helper)+'\n'+sha(payload)+'\n',encoding='ascii')
manifest = rows(dict(sorted({**server, **mod}.items())), '  ')
script = script.replace('R4','R5').replace('R3','R4').replace('R5 is getest met','R5 vereist')
for path,data in old.items():
    line = next(row for row in Path('legacy/H3-files.sha256').read_text().splitlines() if row.endswith(' '+path))
    script = script.replace(line[:64],sha(data))
script = script.replace('316d07167376f9249a7871eb0a5bd6349178091da7ac42e4fd1cba3dc05072b8',sha(manifest))
require(all(sha(b) in script for b in old.values()) and sha(manifest) in script)
require(old[base+'mod-icon.png']==mod[base+'mod-icon.png'])
guide = 'R5 TESTVERSIE · Gebruik een kopie. Stap handmatig over vanaf R4.\n\n'+guide.replace('R4','R5').replace(' r4',' r5')
(out/'Private-Magic-Chests-R5-Server.zip').write_bytes(archive({
    'START-HIER.txt': guide.encode(), 'install-amp.py':script.encode(), 'Files.sha256':manifest,
    'Mod-only.zip':payload, 'Server.zip':archive({**server,**mod})}))
