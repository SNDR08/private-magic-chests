"""Reproduce the Windows client subset using a verified Kiln release and the compiled mod."""
import hashlib,sys,zipfile,json,pathlib
from pathlib import Path
src,mod,out=map(Path,sys.argv[1:4])
assert hashlib.sha256(src.read_bytes()).hexdigest()=="ebec6ae397182ed4d6d22845c4d90318a70776228009bf63851e11043b49cf75"
out.mkdir(exist_ok=True,parents=True)
index=[]
def add(name,b):
    if '..' in name or name.startswith('/') or ':' in name or '\\' in name:raise ValueError(name)
    z.writestr(name,b)
    index.append(hashlib.sha256(b).hexdigest()+" "+name)
with zipfile.ZipFile(src) as orig,zipfile.ZipFile(out/"client.bin",'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    m=json.loads(orig.read("kiln-runtime.json"))
    for entry in m['files']:
        name=entry['path']
        if entry['component'] not in ['core','sigdb-client'] or name.startswith(('kiln/plugins/','kiln/mods/','kiln/tools/')):continue
        assert 'enshwick' not in name.lower()
        b=orig.read(name)
        assert hashlib.sha256(b).hexdigest()==entry['sha256']
        add(name,b)
    for name in ['Ashborne.dll','kiln.mod.json','mod-icon.png']:add('kiln/mods/ashborne/'+name,(mod/name).read_bytes())
(out/"files.sha256").write_text("\n".join(index)+"\n",encoding="ascii")
print(len(index),"verified members", (out/"client.bin").stat().st_size,"bytes")
legacy=Path(__file__).resolve().parents[1]/"legacy"
before=(legacy/"files.sha256").read_text(encoding="ascii").splitlines()
assert before[:-2]==index[:-3] and len(before)==727
first=(legacy/"H3-files.sha256").read_text(encoding="ascii").splitlines()
assert first[:-3]==index[:-3] and len(first)==728
with zipfile.ZipFile(out/"previous.bin","w",compression=8) as v4:
    for row in first[-3:]:
        data=(legacy/("H3-"+Path(row[65:]).name)).read_bytes()
        assert hashlib.sha256(data).hexdigest()==row[:64]
        v4.writestr(row[65:],data)
with zipfile.ZipFile(out/"update.bin","w",compression=8) as small:
    for row in index[-3:]:
        small.writestr(row[65:],(mod/Path(row[65:]).name).read_bytes())
