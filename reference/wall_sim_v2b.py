#!/usr/bin/env python3
"""Gatewright Variante B: Aera Meilensteine, Stufen Wellen, Casual Hebel. ALLE WERTE ENTWURF, keine Marktdaten."""
import math, itertools, sys, random
from multiprocessing import Pool

BIZ = [(4, 1.07, 2, 1, 200), (60, 1.09, 6, 30, 3e3), (720, 1.11, 12, 400, 4e4),
       (8640, 1.13, 24, 6000, 6e5), (103680, 1.15, 48, 1e5, 1e7)]
MILES = [25, 50, 100, 200, 300]

# Aera Stufen Parametersaetze: stufe = Faktor pro Aera, slope = Anstieg innerhalb Aera, Z0 Basis
ERA_SETS = {
 'A': dict(stufe=1.9, slope=0.05, Z0=1.0, boss_hp=3.0),
 'B': dict(stufe=2.0, slope=0.04, Z0=1.0, boss_hp=3.0),
 'C': dict(stufe=2.1, slope=0.03, Z0=1.0, boss_hp=3.0),
}
P0 = dict(offline_eff=0.4, prestige_S=1.0, meta_bonus=0.05, E0=1e7, wave_int=60, era_len=10,
          off_cap_h=4, ad_cap_h=8, off_weight=0.25,
          e0=6, estep=1, lmin=(40, 30, 25, 18, 10), lmin_step=0.08,
          risk=0.75, wave_off_rate=1.0,
          siege_daily=2.0, siege_meta_frac=0.01, extras_cap=0.35, active_hours_per_day=2.0,
          mercy=0.12, rep_cap=0.5, off_safe=0.85, off_safe_boss=0.75, off_cap_mult=1.0, def_scale=30.0, def_g=1.15, off_wave_cap=25, ref_E0=3.5e8, ref_g=1.5, cap_k=2.0, seed=17, var_w=(0.9, 1.0, 1.0, 1.1, 1.2, 1.35))

def mult(n): return 2 ** sum(1 for m in MILES if n >= m)

class G:
    def __init__(s, P, E):
        s.P = P; s.E = E; s.meta = 0.0; s.nprest = 0; s.reset()
    def reset(s):
        s.gold = 0.0; s.earn_a = 0.0; s.earn_o = 0.0
        s.own = [1, 0, 0, 0, 0]; s.mgr = [False] * 5
        s.lw = s.lt = s.lg = 0
        s.wave = 0; s.wt = 0.0; s.fall_t = 0.0; s.falls = 0; s.attempts = 0
        s.row = 0; s.t = 0.0; s.stall = 0.0; s.max_stall = 0.0; s.cur_stall = 0.0
        s.max_row = 0; s.retreats = 0; s.boss_done = -1  # hoechste besiegte Aera
        s.era_t = {}
    def gm(s): return 1 + s.P['meta_bonus'] * s.meta
    def rate(s, i, mo=False):
        if mo and not s.mgr[i]: return 0.0
        b = BIZ[i]; return s.own[i] * b[3] * mult(s.own[i]) / b[2]
    def income(s, mo=False):
        r = sum(s.rate(i, mo) for i in range(5)) * s.gm()
        if s.fall_t > 0 and not mo: r *= 0.25
        return r
    def cb(s, i): return BIZ[i][0] * BIZ[i][1] ** s.own[i]
    def cd(s, k):
        q = s.P['def_scale']; g = s.P['def_g']
        return q * [40 * g ** s.lw, 60 * g ** s.lt, 80 * g ** s.lg][k]
    def wallhp(s): return 150 * 1.13 ** s.lw
    def dps(s): return 6 * 1.13 ** s.lt * (1 + 0.02 * s.lg)
    def strength(s, w, row=0):
        E = s.E; era = w // s.P['era_len']; k = w % s.P['era_len']
        v = E['Z0'] * E['stufe'] ** era * (1 + E['slope'] * k)
        return v * (1 - s.P['mercy'] * min(row, 3))
    def boss(s, w): return w % s.P['era_len'] == s.P['era_len'] - 1
    def wvar(s, w):
        return random.Random((s.nprest * 1000003 + w) * 7919 + s.P['seed']).choice(s.P['var_w'])
    def danger(s, w, row=0, var=1.0):
        v = s.strength(w, row) * var; era = w // s.P['era_len']
        n = 4 + era; hp = 20 * v; dmg = 1.2 * v
        if s.boss(w): hp *= n * s.E['boss_hp']; dmg *= n * 1.2; n = 1
        D = s.dps(); tot = n * hp
        rem = max(0.0, tot - 8 * D)
        if rem <= 0: return 0.0
        tk = min(rem / D, 120)
        return n * dmg / (1 + 0.04 * s.lg) * tk / 2 / s.wallhp()
    def pending(s):
        off = min(s.P['off_weight'] * s.earn_o, s.P['off_cap_mult'] * s.earn_a)
        eff = s.earn_a + off
        ref = s.P['cap_k'] * s.P['ref_E0'] * s.P['ref_g'] ** (s.target_era() - s.P['e0']) * s.gm()
        eff = min(eff, ref)
        return math.floor(s.P['prestige_S'] * math.sqrt(eff / s.P['E0']))
    def target_era(s): return s.P['e0'] + int(s.P['estep'] * s.nprest)
    def lmin(s, i): return int(s.P['lmin'][i] * (1 + s.P['lmin_step'] * s.nprest))
    def biz_ok(s): return all(s.own[i] >= s.lmin(i) for i in range(5))

def spend(g):
    P = g.P
    while True:
        did = False
        for i in range(5):
            if g.own[i] > 0 and not g.mgr[i] and g.gold >= BIZ[i][4]:
                g.gold -= BIZ[i][4]; g.mgr[i] = True; did = True
        if did: continue
        # Verteidigung nur fuer die aktuelle Welle (kein Vorausschauen ueber Aera Sprung)
        d = g.danger(g.wave, g.row, g.wvar(g.wave) if g.row > 0 else 1.0)
        if d > P['risk']:
            k = 1 if g.lt <= g.lw else 0
            if d > 0.9 and g.lg * 2 < g.lt: k = 2
            c = g.cd(k)
            if g.gold >= c:
                g.gold -= c
                if k == 0: g.lw += 1
                elif k == 1: g.lt += 1
                else: g.lg += 1
                continue
        best = None; bp = 1e30
        for i in range(5):
            c = g.cb(i)
            if g.gold < c: continue
            n1 = g.own[i] + 1
            gain = BIZ[i][3] * (n1 * mult(n1) - g.own[i] * mult(g.own[i])) / BIZ[i][2]
            # Betriebe unter Mindestlevel bevorzugen (Aera Ziel)
            pb = c / gain * (0.6 if g.own[i] < g.lmin(i) else 1.0)
            if pb < bp: bp = pb; best = i
        if best is None: return
        g.gold -= g.cb(best); g.own[best] += 1

def resolve_wave(g, online=True):
    d = g.danger(g.wave, g.row, g.wvar(g.wave))
    if online: g.attempts += 1
    if d >= 1.0:
        g.falls += 1; g.row += 1; g.max_row = max(getattr(g, 'max_row', 0), g.row)
        rep = 1.2 * g.cd(0); pay = min(g.gold * g.P['rep_cap'], rep)   # nie mehr als 50% Gold
        g.gold -= pay
        g.fall_t = 30
        if g.row >= 3:   # Rueckzug: nach 3 Faellen in Folge 3 Wellen zurueck, Strafe endet (keine Todesspirale)
            g.wave = max(0, g.wave - 3); g.row = 0; g.retreats += 1
        if g.cur_stall == 0: g.cur_stall = 1e-9
        return False
    g.row = 0
    if g.boss(g.wave):
        era = g.wave // g.P['era_len']; g.boss_done = era; g.era_t[era] = g.t
    g.wave += 1
    return True

def tick(g):
    g.t += 1.0
    a = g.income() ; g.gold += a; g.earn_a += a
    if g.fall_t > 0: g.fall_t = max(0.0, g.fall_t - 1)
    if g.cur_stall > 0: g.cur_stall += 1
    g.wt += 1
    if g.wt >= g.P['wave_int']:
        g.wt = 0
        if resolve_wave(g):
            if g.cur_stall > 0: g.max_stall = max(g.max_stall, g.cur_stall); g.cur_stall = 0
    spend(g)

def can_prestige(g):
    return g.boss_done >= g.target_era() and g.biz_ok() and g.pending() >= max(3, 0.3 * g.meta)

def extras(g, days, base):
    P = g.P
    amt = days * P['siege_daily'] * (1 + P['siege_meta_frac'] * g.meta)
    return min(amt, P['extras_cap'] * base)

def gain(g, days):
    b = g.pending(); return b + int(extras(g, days, b))

def end_run(g, days):
    gn = gain(g, days); g.meta += gn; g.nprest += 1; g.reset(); return gn

def rec(g, act, real_d, gn, days):
    return dict(act=act, day=real_d, era=g.boss_done, falls=g.falls, att=g.attempts,
                fr=g.falls / max(1, g.attempts), stall=max(g.max_stall, g.cur_stall) / 60, maxrow=g.max_row, retr=g.retreats, extras=gn - g.pending(), gain=gn,
                offshare=g.earn_o / max(1, g.earn_a + g.earn_o))

def sim_active(P, E, nruns=6, max_h=40):
    g = G(P, E); out = []
    while len(out) < nruns and g.t < max_h * 3600:
        tick(g)
        if int(g.t) % 5 == 0 and can_prestige(g):
            days = g.t / 3600 / P['active_hours_per_day']
            gn_b = gain(g, days); r = rec(g, g.t / 60, 0, gn_b, days)
            end_run(g, days); out.append(r)
    return out

def offline(g, hours, ad):
    """Offline: effektive Zeit = eff*h; Einnahmen nur Betriebe mit Manager; Auto Ausbau der Verteidigung;
    Wellen schreiten nur voran, wenn sicher (Boss strenger). Keine Mauerfaelle offline."""
    P = g.P; h = min(hours, P['ad_cap_h'] if ad else P['off_cap_h'])
    te = P['offline_eff'] * h * 3600
    nw = 0
    while te > 0:
        dt = min(te, P['wave_int']); te -= dt
        inc = g.income(True) * dt; g.gold += inc; g.earn_o += inc
        spend(g)
        if dt < P['wave_int']: break
        bs = g.boss(g.wave)
        if nw < P['off_wave_cap'] and g.danger(g.wave, 0) <= (P['off_safe_boss'] if bs else P['off_safe']):
            if bs: g.boss_done = g.wave // P['era_len']
            g.row = 0; g.wave += 1; nw += 1; spend(g)

def sim_casual(P, E, nruns=6, max_days=60):
    g = G(P, E); out = []; day = 0; act = 0.0; ad = 0; start_day = 0.0
    while len(out) < nruns and day < max_days:
        for s_i in range(2):
            if day > 0 or s_i > 0:
                ad ^= 1; offline(g, 12.0, bool(ad))
            for _ in range(300):
                tick(g); act += 1 / 60
                if can_prestige(g): break
            if can_prestige(g):
                real = day + s_i * 0.5 + 5 / 1440
                days = real - start_day
                gn = gain(g, days); r = rec(g, act, real, gn, days)
                end_run(g, days); out.append(r); act = 0.0; start_day = real
                if len(out) >= nruns: break
        day += 1
    return out

def run_all(args):
    P, E = args
    return sim_active(P, E), sim_casual(P, E)

def check(a, c):
    """Zielcheck, liefert dict ziel->bool"""
    R = {}
    if len(a) < 6 or len(c) < 6: return {k: False for k in ('A1','A2','A3','C1','C2','C3','V','M')}, 0
    R['A1'] = 60 <= a[0]['act'] <= 120
    L = [x['act'] for x in a]
    R['A2'] = all(L[i] >= L[i-1] * 0.97 for i in range(1, 6)) and L[5] >= L[0] * 1.3     # Run Laengen wachsen
    R['A3'] = max(x['stall'] for x in a) <= 120
    R['C1'] = 1 <= c[0]['day'] <= 3
    R['C2'] = c[1]['day'] <= 5
    R['C3'] = c[5]['day'] <= 21
    R['V'] = all(c[i]['gain'] / max(1, a[i]['gain']) <= 2 for i in range(6))
    fa = sum(x['falls'] for x in a) / max(1, sum(x['att'] for x in a))
    fc = sum(x['falls'] for x in c) / max(1, sum(x['att'] for x in c))
    R['M'] = 0.10 <= fa <= 0.30 and 0.10 <= fc <= 0.30
    return R, sum(R.values())

def show(a, c, title):
    print('\n' + title)
    print('Run | akt Min | Aera | Faelle/Vers | max Falle in Folge | Stall Min | Gain (davon Extras) | Offline Anteil | Tage')
    for nm, k in (('Aktiv', a), ('Casual', c)):
        for i, x in enumerate(k):
            print('%s %d | %.0f | %d | %d/%d (%.0f%%) | %d | %.0f | %d (%d) | %.0f%% | %s' % (nm, i+1, x['act'], x['era'], x['falls'], x['att'],
                  100*x['fr'], x['maxrow'], x['stall'], x['gain'], x['extras'], 100*x['offshare'], ('%.1f' % x['day']) if nm == 'Casual' else '-'))

def sweep():
    jobs = []; keys = []
    for en, E in ERA_SETS.items():
        for oe in (0.3, 0.4, 0.5):
            for ps in (0.7, 1.0, 1.4):
                keys.append((en, oe, ps)); jobs.append((dict(P0, offline_eff=oe, prestige_S=ps), E))
    with Pool() as p: res = p.map(run_all, jobs)
    return keys, res

if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'sweep':
        keys, res = sweep(); ok_sets = 0
        print('Set oe S | A1 A2 A3 C1 C2 C3 V M | Treffer | Run1 akt/Tage | Run2 Tage | Run6 Tage')
        for k, (a, c) in zip(keys, res):
            R, n = check(a, c)
            if n == 8: ok_sets += 1
            f = ' '.join('Y' if R[x] else '-' for x in ('A1','A2','A3','C1','C2','C3','V','M'))
            print(k, f, n, ('%.0f/%.1f' % (a[0]['act'], c[0]['day'])) if a and c else '-',
                  ('%.1f' % c[1]['day']) if len(c) > 1 else '-', ('%.1f' % c[5]['day']) if len(c) > 5 else '-')
        print('Saetze mit allen 8 Zielen:', ok_sets)
    else:
        en = sys.argv[1] if len(sys.argv) > 1 else 'B'
        oe = float(sys.argv[2]) if len(sys.argv) > 2 else P0['offline_eff']
        ps = float(sys.argv[3]) if len(sys.argv) > 3 else P0['prestige_S']
        P = dict(P0, offline_eff=oe, prestige_S=ps)
        a, c = run_all((P, ERA_SETS[en])); show(a, c, 'Set %s oe %s S %s' % (en, oe, ps)); print(check(a, c))
        if len(sys.argv) > 4:   # Robustheit ueber Seeds
            ok = 0
            for sd in range(20):
                a, c = run_all((dict(P, seed=sd), ERA_SETS[en])); R, n = check(a, c); ok += (n == 8)
                print('seed', sd, n, [k for k, v in R.items() if not v])
            print('Seeds mit 8/8:', ok, '/ 20')
