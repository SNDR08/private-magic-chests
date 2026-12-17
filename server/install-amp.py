#!/usr/bin/env python3
"""Private Magic Chests R4. Offline install for an existing Linux AMP instance."""
import argparse, hashlib, json, os, re, shutil, sys, tempfile, time, zipfile
from pathlib import Path
from contextlib import ExitStack
from uuid import uuid4

HERE = Path(__file__).resolve().parent
SERVER = "8fbc801bcbe6645cf0a37f8f98a7d9352e475506bb7118640f55e9037814a427"
MANIFEST = "316d07167376f9249a7871eb0a5bd6349178091da7ac42e4fd1cba3dc05072b8"
MOD = "kiln/mods/ashborne/"
R3 = {MOD+"Ashborne.dll":"9d433afda859a31760cd2d17b3ee742c4fbed35bf149d767fade8e4cb103edf8",
      MOD+"kiln.mod.json":"2f25f665b5c412550384827d57deac63521d1693a4738a86dfff391116928f1b",
      MOD+"mod-icon.png":"6d5659816455d40c6a2ace2364f578760c410508295eadba0b81a087c9af3b2e"}

def need(ok,message):
    if not ok: raise ValueError(message)

def sha(b): return hashlib.sha256(b).hexdigest()

def checksum(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for part in iter(lambda:f.read(1024*1024),b''): h.update(part)
    return h.hexdigest()

def plain(p):
    for f in [p,*p.parents]: need(not f.is_symlink(),"Gekoppeld pad overgeslagen: "+str(f))
    return p

def stopped(instance):
    for pid in Path('/proc').iterdir():
        if not pid.name.isdigit(): continue
        try:
            if pid.stat().st_uid!=os.getuid(): continue
            proc=(pid/'comm').read_text(errors='replace').lower()
            if not proc.startswith(('amp_linux','enshrouded_serv')): continue
            cwd=(pid/'cwd').resolve(strict=True)
            need(instance!=cwd and instance not in cwd.parents,
                 "Stop de volledige AMP-instantie voor deze server, inclusief het spel.")
        except (FileNotFoundError,ProcessLookupError): pass

def wine(data):
    lines=data.decode('utf-8-sig').splitlines(keepends=True)
    key='App.EnvironmentVariables='
    hits=[i for i,line in enumerate(lines) if line.startswith(key)]
    need(len(hits)==1,"App.EnvironmentVariables ontbreekt of komt meermaals voor.")
    idx=hits[0]
    line=lines[idx]
    env=json.loads(line[len(key):])
    need(isinstance(env,dict) and 'WINEPREFIX' in env,'Onbekende AMP/Wine-inrichting. Gebruik de handmatige route.')
    value=env.get('WINEDLLOVERRIDES','')
    need(isinstance(value,str),'Onverwachte Wine-instelling.')
    opts=[s.strip().lower().replace(' ','') for s in value.split(';') if 'dinput8' in s.lower()]
    if opts:
        need(opts==['dinput8=n,b'],'Bestaande afwijkende dinput8-instelling. Controleer de andere loader.')
        return data
    env['WINEDLLOVERRIDES']=value.rstrip(';')+(';' if value.rstrip(';') else '')+'dinput8=n,b'
    lines[idx]=key+json.dumps(env,ensure_ascii=False,separators=(',',':'))+line[len(line.rstrip('\r\n')):]
    return ''.join(lines).encode('utf-8-sig' if data.startswith(b'\xef\xbb\xbf') else 'utf8')

def check_tree(folder):
    plain(folder)
    if folder.exists():
        need(folder.is_dir(),"Map verwacht: "+str(folder))
        for p in folder.rglob('*'):
            need(not p.is_symlink() and (p.is_dir() or p.is_file()),"Onbekend bestandstype: "+str(p))

def prepare(game,want):
    for conflict in ('powrprof.dll','mods/enshwick','winhttp.dll','version.dll','dxgi.dll','d3d11.dll'):
        need(not plain(game/conflict).exists(),"Andere mogelijke loader gevonden: "+conflict)
    for path in want: plain(game/path)
    kiln=game/'kiln'
    if not kiln.exists() and not (game/'dinput8.dll').exists(): return 'Nieuw',list(want)
    for folder in ('kiln/mods','kiln/plugins'):
        p=plain(game/folder)
        if p.exists():
            need(all(a.name=='ashborne' and folder=='kiln/mods' for a in p.iterdir()),"Andere mods of plug-ins gevonden. Controleer compatibiliteit handmatig.")
    for name,h in want.items():
        if not name.startswith(MOD):
            need((game/name).is_file() and checksum(game/name)==h,
                 "Andere of onvolledige Kiln-installatie. Controleer "+name)
    moddir=game/MOD
    if not moddir.exists(): return 'Kiln aanwezig',list(R3)
    need({MOD+p.name for p in moddir.iterdir()}==set(R3),'Onverwachte bestanden in de modmap.')
    found={f:checksum(game/f) for f in R3}
    if all(found[f]==want[f] for f in found): return 'R4 aanwezig',[]
    need(found==R3,"Onbekende modversie. Niets vervangen.")
    return 'Update vanaf R3',[MOD+'Ashborne.dll',MOD+'kiln.mod.json']

def backup(inst,game,config,save):
    dest=Path.home()/'PMC-backups'/inst.name/(time.strftime('%Y%m%d-%H%M%S')+'-'+uuid4().hex[:6])
    plain(dest).mkdir(parents=True,mode=0o700)
    def copy(src,dst):
        shutil.copy2(src,dst)
        need(checksum(Path(src))==checksum(Path(dst)),'Back-upcontrole mislukt.')
        return dst
    for src in (config,game/'enshrouded_server.json',save,game/'kiln/data',game/'kiln/config',game/'kiln/state',game/MOD):
        if not src.exists(): continue
        plain(src)
        dst=dest/src.relative_to(inst)
        dst.parent.mkdir(parents=True,exist_ok=True)
        if src.is_dir():
            check_tree(src)
            shutil.copytree(src,dst,copy_function=copy)
        else: copy(src,dst)
    print("Geverifieerde back-up:",dest,flush=True)
    return dest

def main():
    parser=argparse.ArgumentParser(description='Controleer een AMP-server. Alleen --install wijzigt bestanden.')
    parser.add_argument('instance',help='Naam onder ~/.ampdata/instances of absoluut pad naar de instantiemap')
    parser.add_argument('--install',action='store_true')
    args=parser.parse_args()
    need(sys.platform.startswith('linux') and os.getuid()!=0,'Gebruik Linux met de AMP-gebruiker, zonder sudo.')
    os.umask(0o077)
    raw=Path(args.instance).expanduser()
    if not raw.is_absolute():
        need(raw.name==args.instance and raw.name not in ('','.','..'),'Geef de instantienaam of een absoluut pad.')
        raw=Path.home()/'.ampdata'/'instances'/raw
    inst=plain(raw).resolve(strict=True)
    game=plain(inst/'enshrouded/2278520')
    config=plain(inst/'GenericModule.kvp')
    settings=plain(game/'enshrouded_server.json')
    need(config.stat().st_uid==os.getuid() and game.stat().st_uid==os.getuid(),'Gebruik de eigenaar van deze AMP-instantie.')
    need(checksum(plain(game/'enshrouded_server.exe'))==SERVER,'Andere serverbuild. R4 is getest met Steam-serverbuild 27410843.')
    savepath=json.loads(settings.read_text(encoding="utf-8-sig")).get('saveDirectory','./savegame')
    need(isinstance(savepath,str) and savepath.replace(chr(92),'/').rstrip('/') in ('savegame','./savegame'),
         'Aangepaste opslagmap. Maak handmatig een back-up en gebruik de handmatige route.')
    save=plain(game/'savegame')
    old=config.read_bytes()
    new=wine(old)
    manifest=(HERE/'Files.sha256').read_bytes()
    need(sha(manifest)==MANIFEST,'Ongeldige bestandenlijst. Pak het originele pakket opnieuw uit.')
    want={line[66:]:line[:64] for line in manifest.decode().splitlines()}
    mode,delta=prepare(game,want)
    print('Doel:',game)
    print(mode,'|',len(delta),'bestanden te plaatsen | Wine:', 'aanpassen' if old!=new else 'correct')
    with zipfile.ZipFile(HERE/'Server.zip') as archive:
        need(len(archive.namelist())==len(want) and set(archive.namelist())==set(want),'Onvolledige Server.zip.')
        for name,h in want.items(): need(sha(archive.read(name))==h,'Pakketcontrole mislukt: '+name)
        print('Pakket gecontroleerd:',len(want),'bestanden.')
        if not delta and old==new:
            print('R4 en de Wine-instelling zijn al aanwezig. Niets gewijzigd.')
            return
        if not args.install:
            print('Controle geslaagd. Niets gewijzigd. Stop de AMP-instantie voor installatie met --install.')
            return
        stopped(inst)
        dest=backup(inst,game,config,save)
        (dest/'installatie.txt').write_text(mode+'\n'+str(game)+'\nWine aangepast: '+str(new!=old)+'\n')
        with tempfile.TemporaryDirectory(prefix='.pmc-stage-',dir=game) as scratch, ExitStack() as undo:
            stage=Path(scratch)
            for name in delta:
                p=stage/name
                p.parent.mkdir(parents=True,exist_ok=True)
                p.write_bytes(archive.read(name))
                need(checksum(p)==want[name],'Schrijffout in tijdelijke bestanden.')
            stopped(inst)
            need(config.read_bytes()==old and prepare(game,want)==(mode,delta),'Doel is gewijzigd tijdens de installatie.')
            if mode=='Nieuw':
                for name in ('kiln','dinput8.dll'):
                    os.rename(stage/name,game/name)
                    undo.callback(os.rename,game/name,stage/name)
            elif mode=='Kiln aanwezig':
                (game/'kiln/mods').mkdir(exist_ok=True)
                os.rename(stage/MOD,game/MOD)
                undo.callback(os.rename,game/MOD,stage/MOD)
            else:
                for name in delta:
                    previous=stage/('previous-'+Path(name).name)
                    os.rename(game/name,previous)
                    undo.callback(os.replace,previous,game/name)
                    os.rename(stage/name,game/name)
            if new!=old:
                need(config.read_bytes()==old,"AMP-instellingen gewijzigd.")
                saved=stage/'config-old'
                shutil.copy2(config,saved)
                modified=stage/'config-new'
                modified.write_bytes(new)
                shutil.copymode(config,modified)
                os.replace(modified,config)
                undo.callback(os.replace,saved,config)
            need(config.read_bytes()==new and all(checksum(game/k)==v for k,v in want.items()),'Eindcontrole mislukt.')
            undo.pop_all()
    print('R4 is geïnstalleerd. Start de instantie en het spel via AMP. Controleer de logs volgens START-HIER.txt.')

if __name__=='__main__':
    try: main()
    except Exception as exc:
        print("Gestopt:",exc,file=sys.stderr)
        sys.exit(1)
