#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
يفصل شيتات inspection-inventory-full.txt إلى حاجتين:

  Data/csv/*.csv      — كل صف وكل عمود زي الأصل (تواريخ منظّمة yyyy-mm-dd)
  Data/compact/*.txt  — نفس البيانات بالكامل لكن مختصرة (سطر لكل مركبة/صف)

التشغيل: python VehicleInspection/Data/tools/parse_inventory.py
"""
import csv
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.dirname(HERE)
SRC = os.path.join(DATA, 'inspection-inventory-full.txt')
CSVDIR = os.path.join(DATA, 'csv')
CMPDIR = os.path.join(DATA, 'compact')

MONTHS = {m: i for i, m in enumerate(
    ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'], 1)}

LONG_DATE = re.compile(
    r'^[A-Z][a-z]{2} ([A-Z][a-z]{2}) (\d{2}) (\d{4}) 00:00:00 GMT\+0000 \(Coordinated Universal Time\)$')
DMY = re.compile(r'(\d{1,2})/(\d{1,2})/(\d{4})')
DMY_DASH = re.compile(r'(\d{1,2})-(\d{1,2})-(\d{4})')


def iso(y, m, d):
    return '%s-%02d-%02d' % (y, int(m), int(d))


def norm_date(s):
    s = s.strip()
    m = LONG_DATE.match(s)
    if m:
        return iso(m.group(3), MONTHS[m.group(1)], m.group(2))
    m = DMY_DASH.match(s)
    if m:
        return iso(m.group(3), m.group(2), m.group(1))
    # تواريخ جوه كلام حر مثل: استعمال 8/8/2026
    s = DMY.sub(lambda mm: iso(mm.group(3), mm.group(2), mm.group(1)), s)
    # سطر زي 15-3-2026
    s = re.sub(r'\b(\d{1,2})-(\d{1,2})-(\d{4})\b',
               lambda mm: iso(mm.group(3), mm.group(2), mm.group(1)), s)
    return s


def split_row(line):
    s = line.strip()
    if s.startswith('|'):
        s = s[1:]
    if s.endswith('|'):
        s = s[:-1]
    return [c.strip() for c in s.split('|')]


def is_sep(cells):
    filled = [c for c in cells if c]
    return bool(filled) and all(re.fullmatch(r'-{3,}', c) for c in filled)


def pad(cells, n):
    return cells + [''] * (n - len(cells))


def code_of(asset):
    return re.sub(r'\s+', '', asset)


def pos_code(ar, en=''):
    t = (ar or '') + ' ' + (en or '')
    t = t.replace('لاسية', 'لاسيه').replace('دفرنس', 'دفرنس')
    if 'استبن' in t or 'spare' in t.lower():
        return 'SPARE'
    side = 'R' if 'يمين' in t else ('L' if 'شمال' in t else '?')
    if 'لاسيه' in t or 'steer' in t.lower():
        return 'S' + side
    if 'خارجي' in t:
        return side + '-O'
    if 'داخلي' in t:
        return side + '-I'
    m = re.search(r'(\d)', t.split('دفرنس')[-1]) if 'دفرنس' in t else None
    if m:
        return 'D' + side + m.group(1)
    return side


def read_sections():
    with open(SRC, encoding='utf-8') as f:
        lines = f.read().splitlines()
    out, cur = [], None
    for ln in lines:
        if ln.startswith('## '):
            cur = {'title': ln[3:].strip(), 'rows': []}
            out.append(cur)
        elif cur is not None and ln.strip().startswith('|'):
            cells = [norm_date(c) for c in split_row(ln)]
            if is_sep(cells):
                continue
            cur['rows'].append(cells)
    return out


def write_csv(name, header, rows):
    path = os.path.join(CSVDIR, name)
    with open(path, 'w', newline='', encoding='utf-8-sig') as f:
        w = csv.writer(f)
        w.writerow(header)
        w.writerows(rows)
    return path


def write_txt(name, lines):
    path = os.path.join(CMPDIR, name)
    with open(path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines) + '\n')
    return path


def tr_tires(rows):
    data = []
    for cs in rows:
        cs = pad(cs, 7)
        if not re.match(r'^TR\s?\d', cs[0]):
            continue
        data.append({
            'asset': code_of(cs[0]), 'pos_ar': cs[1], 'pos_en': cs[2],
            'serial': cs[3], 'brand': cs[4], 'mileage': cs[5], 'update': cs[6],
        })
    return data


def ch_tires(rows):
    data = []
    for cs in rows:
        cs = pad(cs, 8)
        if not re.match(r'^CH\s?\d', cs[0]):
            continue
        data.append({
            'ch': code_of(cs[0]), 'axle': cs[1], 'pos_ar': cs[2], 'serial': cs[3],
            'brand': cs[4], 'size': cs[5], 'mileage': cs[6], 'update': cs[7],
        })
    return data


def matrix(rows, key_col=0):
    """يرجع (dates, [(key, values)]) من جدول فيه تواريخ في أول صف، مع تقليم الأعمدة الفاضية."""
    if not rows:
        return [], []
    dates = rows[0][key_col + 1:]
    body = []
    for cs in rows[1:]:
        cs = pad(cs, len(dates) + key_col + 1)
        key = re.sub(r'\s+', ' ', cs[key_col]).strip()
        if not key:
            continue
        vals = cs[key_col + 1:len(dates) + key_col + 1]
        while vals and not vals[-1]:
            vals.pop()
        body.append((key, vals))
    used = max((len(v) for _, v in body), default=0)
    dates = dates[:used]
    return dates, body


def compact_matrix(word, dates, body):
    lines = ['# %s — dates: %s' % (word, ', '.join(dates))]
    for k, v in body:
        lines.append(k + '|' + '|'.join(v))
    return lines


def single_reading(rows, key_col=3):
    """Sheet38 / Sheet39: كود + قراءة واحدة."""
    out = []
    for cs in rows[1:]:
        cs = pad(cs, key_col + 2)
        key = re.sub(r'\s+', ' ', cs[key_col]).strip()
        if key:
            out.append((key, cs[key_col + 1]))
    return out


def main():
    os.makedirs(CSVDIR, exist_ok=True)
    os.makedirs(CMPDIR, exist_ok=True)
    sections = read_sections()
    print('sections:', [s['title'] for s in sections])

    for sec in sections:
        t, rows = sec['title'], sec['rows']

        if t == 'TIRE (TR)':
            d = tr_tires(rows)
            write_csv('10-tr-tires.csv',
                      ['asset', 'position_ar', 'position_en', 'serial', 'brand', 'start_mileage', 'update'],
                      [[x['asset'], x['pos_ar'], x['pos_en'], x['serial'], x['brand'], x['mileage'], x['update']] for x in d])
            lines = ['# TR tires: asset|POS:serial brand mileage date  (S=steer D=drive R/L side, 1/2 axle)']
            by = {}
            for x in d:
                by.setdefault(x['asset'], []).append(x)
            for a, items in by.items():
                parts = []
                for x in items:
                    parts.append('%s:%s %s %s %s' % (pos_code(x['pos_ar'], x['pos_en']),
                                                    x['serial'] or '-', x['brand'] or '-',
                                                    x['mileage'] or '-', x['update'] or '-'))
                lines.append('%s|%s' % (a, '|'.join(parts)))
            write_txt('10-tr-tires.txt', lines)
            print('TIRE (TR): rows=%d vehicles=%d' % (len(d), len(by)))

        elif t == 'TIRE (CH)':
            d = ch_tires(rows)
            write_csv('11-ch-tires.csv',
                      ['ch', 'axle', 'position_ar', 'serial', 'brand', 'size', 'start_mileage', 'update'],
                      [[x['ch'], x['axle'], x['pos_ar'], x['serial'], x['brand'], x['size'], x['mileage'], x['update']] for x in d])
            lines = ['# CH tires: CH|AXPOS:serial brand size mileage date  (O=outer I=inner, SPARE=استبن)']
            by = {}
            for x in d:
                by.setdefault(x['ch'], []).append(x)
            for a, items in by.items():
                parts = []
                for x in items:
                    ax = x['axle'].replace('AX', '') if x['axle'] else ''
                    p = pos_code(x['pos_ar'])
                    tag = ('A%s%s' % (ax, p)) if ax and p not in ('SPARE',) else p
                    parts.append('%s:%s %s %s %s %s' % (tag, x['serial'] or '-', x['brand'] or '-',
                                                       x['size'] or '-', x['mileage'] or '-', x['update'] or '-'))
                lines.append('%s|%s' % (a, '|'.join(parts)))
            write_txt('11-ch-tires.txt', lines)
            print('TIRE (CH): rows=%d trailers=%d' % (len(d), len(by)))

        elif t == 'العدادات':
            dates, body = matrix(rows)
            write_csv('20-odometers.csv', ['vehicle'] + dates, [[k] + pad(v, len(dates)) for k, v in body])
            write_txt('20-odometers.txt', compact_matrix('odometers (km)', dates, body))
            print('odometers: rows=%d dates=%d' % (len(body), len(dates)))

        elif t == 'Sheet38':
            d = single_reading(rows)
            write_csv('21-sheet38.csv', ['vehicle', 'reading', 'date'], [[k, v, rows[0][-1]] for k, v in d])
            write_txt('21-sheet38.txt', [k + '|' + v for k, v in d])
            print('Sheet38: rows=%d date=%s' % (len(d), rows[0][-1]))

        elif t == 'Sheet39':
            d = single_reading(rows)
            write_csv('22-sheet39.csv', ['vehicle', 'reading', 'date'], [[k, v, rows[0][-1]] for k, v in d])
            write_txt('22-sheet39.txt', [k + '|' + v for k, v in d])
            print('Sheet39: rows=%d date=%s' % (len(d), rows[0][-1]))

        elif t == 'Engine Hour Meter':
            dates, body = matrix(rows)
            write_csv('30-engine-hours.csv', ['vehicle'] + dates, [[k] + pad(v, len(dates)) for k, v in body])
            write_txt('30-engine-hours.txt', compact_matrix('engine hour meter', dates, body))
            print('engine hours: rows=%d dates=%d' % (len(body), len(dates)))

        elif t == 'GS HOURS':
            dates, body = matrix(rows)
            write_csv('31-gs-hours.csv', ['gs'] + dates, [[k] + pad(v, len(dates)) for k, v in body])
            write_txt('31-gs-hours.txt', compact_matrix('GS hours', dates, body))
            print('GS hours: rows=%d dates=%d' % (len(body), len(dates)))

        elif t == 'كاوتش خردة جديد':
            d = []
            for cs in rows[1:]:
                cs = pad(cs, 4)
                if not cs[0]:
                    continue
                d.append([cs[0], cs[1], cs[2], cs[3]])
            write_csv('40-scrap-tires.csv', ['vehicle', 'date', 'serial', 'valid'], d)
            write_txt('40-scrap-tires.txt', ['|'.join(r) for r in d])
            print('scrap tires: rows=%d' % len(d))

        elif t == 'تغيير مرايات الديول':
            d = []
            for cs in rows[1:]:
                cs = pad(cs, 6)
                if not cs[1]:
                    continue
                d.append([cs[1], code_of(cs[2]), cs[3], cs[4], cs[5]])
            write_csv('50-mirrors.csv', ['no', 'ch', 'mirror_changed', 'paint_lights_mudflaps', 'cost'], d)
            write_txt('50-mirrors.txt', ['|'.join(r) for r in d])
            print('mirrors: rows=%d' % len(d))

        elif t == 'الغاء سراين':
            d = []
            for cs in rows[1:]:
                cs = pad(cs, 7)
                if cs[0]:
                    d.append([code_of(cs[0]), cs[1], cs[2], 'الغاء'])
                if cs[4]:
                    d.append([code_of(cs[4]), cs[5], cs[6], 'تركيب'])
            write_csv('51-siren.csv', ['vehicle', 'date', 'note', 'action'], d)
            write_txt('51-siren.txt', ['|'.join(r) for r in d])
            print('siren: rows=%d' % len(d))

        elif t == 'ستائر':
            d = []
            for cs in rows[1:]:
                cs = pad(cs, 2)
                if cs[0]:
                    d.append([code_of(cs[0]), cs[1] if len(cs) > 1 else ''])
            write_csv('52-curtains.csv', ['vehicle', 'note'], d)
            write_txt('52-curtains.txt', ['|'.join(r) for r in d])
            print('curtains: rows=%d' % len(d))

        else:
            print('!! section not handled:', t)


if __name__ == '__main__':
    main()
