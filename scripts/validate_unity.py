#!/usr/bin/env python3
"""Gate 3: Validierung des Unity Projekts ohne Unity zu starten.
Prueft: (1) jede Datei und jeder Ordner in Assets hat eine .meta und umgekehrt,
(2) doppelte GUIDs, (3) GUID Verweise in Szenen, Prefabs, Assets und Materialien, die nirgends definiert sind.
Nutzung: scripts/validate_unity.py [Unity Projektordner] [--write-baseline]   (Standard: unity)
Verweise auf Pakete, die Unity im Editor selbst mitbringt (z.B. URP Shader), stehen nicht im Projekt.
Sie liegen in scripts/validate_baseline.txt und werden nicht als Fehler gemeldet. Neue unbekannte Verweise schon.
Exit Code 1 bei Fehlern."""
import os, re, sys

args = [a for a in sys.argv[1:] if not a.startswith('--')]
WRITE_BASE = '--write-baseline' in sys.argv
BASE_FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'validate_baseline.txt')
proj = args[0] if args else os.path.join(os.path.dirname(__file__), '..', 'unity')
proj = os.path.abspath(proj)
assets = os.path.join(proj, 'Assets')
if not os.path.isdir(assets):
    print('Kein Assets Ordner in', proj); sys.exit(1)

GUID_DEF = re.compile(r'^guid:\s*([0-9a-f]{32})\s*$', re.M)
GUID_REF = re.compile(r'guid:\s*([0-9a-f]{32})')
BUILTIN = {'0000000000000000e000000000000000', '0000000000000000f000000000000000', '0000000000000000d000000000000000'}
REF_EXT = ('.unity', '.prefab', '.asset', '.mat', '.controller', '.anim', '.overrideController')
errors, warns = [], []

def ignored(name):  # Unity ignoriert diese Namen und legt dafuer keine .meta an
    return name.startswith('.') or name.endswith('~') or name.endswith('.tmp') or name == 'cvs'

files, dirs, metas = set(), set(), set()
for dp, dn, fn in os.walk(assets):
    dn[:] = [d for d in dn if not ignored(d)]
    for d in dn: dirs.add(os.path.join(dp, d))
    for f in fn:
        if ignored(f): continue
        p = os.path.join(dp, f)
        (metas if f.endswith('.meta') else files).add(p)

for p in sorted(files | dirs):
    if p + '.meta' not in metas:
        errors.append('Keine .meta: ' + os.path.relpath(p, proj))
for m in sorted(metas):
    if m[:-5] not in files and m[:-5] not in dirs:
        errors.append('Verwaiste .meta (Datei fehlt): ' + os.path.relpath(m, proj))

defined = {}
for m in metas:
    try: txt = open(m, encoding='utf-8', errors='replace').read()
    except OSError: continue
    g = GUID_DEF.search(txt)
    if not g: errors.append('Keine GUID in ' + os.path.relpath(m, proj)); continue
    if g.group(1) in defined:
        errors.append('Doppelte GUID %s: %s und %s' % (g.group(1), os.path.relpath(defined[g.group(1)], proj), os.path.relpath(m, proj)))
    defined[g.group(1)] = m

# Pakete: GUIDs aus Library/PackageCache und Packages mitlesen, sonst Fehlalarm bei Paket Verweisen
pkg_ok = False
for root in (os.path.join(proj, 'Library', 'PackageCache'), os.path.join(proj, 'Packages')):
    if os.path.isdir(root):
        pkg_ok = pkg_ok or 'PackageCache' in root
        for dp, _, fn in os.walk(root):
            for f in fn:
                if f.endswith('.meta'):
                    try: g = GUID_DEF.search(open(os.path.join(dp, f), encoding='utf-8', errors='replace').read())
                    except OSError: continue
                    if g: defined.setdefault(g.group(1), os.path.join(dp, f))
if not pkg_ok:
    warns.append('Library/PackageCache fehlt (Projekt noch nie geoeffnet?): Verweise auf Paket Assets koennen nicht geprueft werden.')

missing = {}
for f in files:
    if not f.endswith(REF_EXT): continue
    try: txt = open(f, encoding='utf-8', errors='replace').read()
    except OSError: continue
    for g in set(GUID_REF.findall(txt)):
        if g in BUILTIN or g == '0' * 32 or g in defined: continue
        missing.setdefault(g, []).append(os.path.relpath(f, proj))
baseline = set()
if os.path.isfile(BASE_FILE):
    baseline = {l.split('#')[0].strip() for l in open(BASE_FILE) if l.split('#')[0].strip()}
if WRITE_BASE:
    with open(BASE_FILE, 'w') as fh:
        fh.write('# GUIDs, die Unity aus dem Editor mitbringt und die im Projekt nicht definiert sind. Erzeugt mit --write-baseline.\n')
        for g in sorted(missing): fh.write('%s  # %s\n' % (g, sorted(missing[g])[0]))
    print('Baseline geschrieben: %d GUIDs' % len(missing)); sys.exit(0)
known = [g for g in missing if g in baseline]
for g in known: del missing[g]
if known: warns.append('%d bekannte Editor Verweise aus der Baseline ignoriert.' % len(known))
for g, where in sorted(missing.items()):
    msg = 'Fehlender Verweis %s in %s' % (g, ', '.join(sorted(where)[:3]))
    (warns if not pkg_ok else errors).append(msg)

for w in warns: print('WARNUNG', w)
for e in errors: print('FEHLER ', e)
print('Geprueft: %d Dateien, %d Ordner, %d GUIDs. Fehler: %d, Warnungen: %d' % (len(files), len(dirs), len(defined), len(errors), len(warns)))
sys.exit(1 if errors else 0)
