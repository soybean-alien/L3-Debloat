# L3 Debloat by soybean_alien
# GPL-3.0 License
# python pack.py <work folder>[;<second work folder>...] <themes folder> <drawing numbers...>
# Turns what compile.mjs photographed into a theme folder the app reads, then checks it against true renders.
# A drawing is taken from the last work folder that has it.
import io, json, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image

works, out_root, nums = sys.argv[1].split(';'), sys.argv[2], sys.argv[3:]
BUDGET = int(os.environ.get('PACK_BUDGET_KB', '1500')) * 1024  # the most a theme's meter pictures may take
STEPS = [1, 2, 4, 5, 10]  # a meter that is too heavy keeps every 2nd, 4th, 5th or 10th of its 101 states
names = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'names.json'), encoding='utf-8'))
W, H = 1920, 480
GLYPHS = '0123456789.-'

def fmt(value, how):
    if how == 'raw': return str(value)
    if how == 'int': return str(round(float(value)))
    return str(value).zfill(int(how[3:]))

def over(canvas, img, x, y):  # img RGBA uint8 over canvas RGB float, clipped
    h, w = img.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    if x1 <= x0 or y1 <= y0: return
    part = img[y0 - y:y1 - y, x0 - x:x1 - x].astype(np.float32)
    a = part[..., 3:4] / 255
    canvas[y0:y1, x0:x1] = canvas[y0:y1, x0:x1] * (1 - a) + part[..., :3] * a

def layout(line, values):
    """Where each sprite of a line goes: (sprite index, x, y) in screen pixels. The app does the same sums."""
    runs = []
    for p in line['parts']:
        if 'lit' in p:
            runs.append((p['gap'], p['w'], [(p['sprite'], 0)] if p['sprite'] >= 0 else []))
        else:
            x, items, text = 0, [], values(p)
            for i, ch in enumerate(text):
                a, sprite = p['g'][ch]
                if sprite >= 0: items.append((sprite, x))
                x += p['k'][GLYPHS.index(ch) * 12 + GLYPHS.index(text[i + 1])] if i < len(text) - 1 else a
            runs.append((p['gap'], x, items))
    total = sum(g + w for g, w, _ in runs)
    x = line['s'] if line['anchor'] == 'start' else line['e'] - total if line['anchor'] == 'end' else (line['s'] + line['e'] - total) / 2
    placed = []
    for gap, w, items in runs:
        x += gap
        placed += [(s, x + dx) for s, dx in items]
        x += w
    return [(s, line['ux'] * tx + line['bx'], line['uy'] * tx + line['by']) for s, tx in placed]

def encode(rgba):
    """A meter picture as a PNG: 256 colours when that is as good as invisible, full colour otherwise."""
    full = io.BytesIO(); Image.fromarray(rgba).save(full, 'PNG', optimize=True)
    small = Image.fromarray(rgba).quantize(256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
    back = np.array(small.convert('RGBA')); ink = rgba[..., 3] > 0
    if (back[..., 3] == rgba[..., 3]).all() and ink.any():
        err = back[..., :3][ink].astype(np.int16) - rgba[..., :3][ink]
        if np.abs(err).max() <= 24 and (err.astype(np.float32) ** 2).mean() <= 6.5:  # 40 dB
            buf = io.BytesIO(); small.save(buf, 'PNG', optimize=True)
            if len(buf.getvalue()) < len(full.getvalue()): return buf.getvalue(), back
    return full.getvalue(), rgba

def pack_one(num):
    work = [w for w in works if os.path.exists(os.path.join(w, num + '.json'))][-1]
    meta = json.load(open(os.path.join(work, num + '.json'), encoding='utf-8'))
    blob = open(os.path.join(work, num + '.bin'), 'rb').read()
    img = lambda r, mode: np.array(Image.open(io.BytesIO(blob[r[0]:r[0] + r[1]])).convert(mode))
    name = meta['name']
    if meta.get('error'):
        return (num, name, 'FAILED: ' + meta['error'], 1)
    folder = os.path.join(out_root, name); os.makedirs(folder, exist_ok=True)
    bg = img(meta['bg'], 'RGB')
    Image.fromarray(bg).save(os.path.join(folder, 'background.png'), optimize=True)

    # Glyph sprites: trimmed to their ink, packed into one sheet.
    sprites, cells, by_key = [], [], {}
    for s in meta['sprites']:
        a = img(s['blob'], 'RGBA'); ys, xs = np.nonzero(a[..., 3])
        if len(xs) == 0: by_key[(s['li'], s['vi'], s['pi'], s['ch'])] = -1; continue
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        by_key[(s['li'], s['vi'], s['pi'], s['ch'])] = len(cells)
        cells.append((a[y0:y1, x0:x1], s['ox'] + int(x0), s['oy'] + int(y0)))
    sheet_w, x, y, row = 2048, 0, 0, 0
    for a, ox, oy in cells:
        h, w = a.shape[:2]
        if x + w > sheet_w: x, y, row = 0, y + row + 1, 0
        sprites.append([x, y, w, h, round(ox, 3), round(oy, 3)]); x += w + 1; row = max(row, h)
    sheet = np.zeros((max(1, y + row), sheet_w, 4), np.uint8)
    for (a, _, _), (x, y, w, h, _, _) in zip(cells, sprites): sheet[y:y + h, x:x + w] = a
    Image.fromarray(sheet).save(os.path.join(folder, 'glyphs.png'), optimize=True)

    lines = []  # each line has one or more looks; "pick" names the reading that picks the look, "map" the look for each of its values 0-100
    for li, l in enumerate(meta['lines']):
        looks = []
        for vi, V in enumerate(l['vars']):
            parts = []
            for pi, p in enumerate(V['parts']):
                if 'lit' in p: parts.append({'lit': p['lit'], 'gap': round(p['gap'], 3), 'w': round(p['w'], 3), 'sprite': by_key.get((li, vi, pi, None), -1)})
                else: parts.append({'v': p['v'], 'fmt': p['fmt'], 'gap': round(p['gap'], 3), 'g': {ch: [round(g['a'], 3), by_key.get((li, vi, pi, ch), -1)] for ch, g in p['g'].items()}, 'k': [round(k, 3) for k in p['k']]})
            looks.append({'anchor': V['anchor'], 's': round(V['s'], 3), 'e': round(V['e'], 3), 'bx': round(V['bx'], 3), 'by': round(V['by'], 3), 'ux': round(V['ux'], 5), 'uy': round(V['uy'], 5), 'parts': parts})
        lines.append({'pick': l['by'], 'map': l['map'], 'looks': looks})

    # Meters: each state keeps only the pixels that differ from the background.
    pictures, picture_of, drawn = [], {}, []  # pictures: (x, y, png bytes, pixels as the app will see them)
    for st in meta['strips']:
        base = bg[st['y']:st['y'] + st['h'], st['x']:st['x'] + st['w']]
        states = []
        for r in st['states']:
            a = img(r, 'RGB'); diff = (a != base).any(axis=2); ys, xs = np.nonzero(diff)
            if len(xs) == 0: states.append(-1); continue
            x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
            rgba = np.dstack([a[y0:y1, x0:x1], (diff[y0:y1, x0:x1] * 255).astype(np.uint8)])
            rgba[rgba[..., 3] == 0] = 0
            key = (st['x'] + int(x0), st['y'] + int(y0), rgba.tobytes())
            if key not in picture_of:
                png, seen = encode(rgba)
                picture_of[key] = len(pictures); pictures.append((key[0], key[1], png, seen))
            states.append(picture_of[key])
        drawn.append(states)
    # A theme whose meters are too heavy keeps fewer states of its heaviest meter, again and again, until it fits.
    step = [0] * len(drawn)
    kept = lambda mi: [drawn[mi][min(100, int(k / STEPS[step[mi]] + .5) * STEPS[step[mi]])] for k in range(101)]
    weigh = lambda used: sum(len(pictures[f][2]) for f in used if f >= 0)
    # Not when a meter picture has a reading written in it: fewer states would show a rounded number.
    while not meta['un'] and weigh({f for mi in range(len(drawn)) for f in kept(mi)}) > BUDGET:
        open_ = [mi for mi in range(len(drawn)) if step[mi] < len(STEPS) - 1]
        if not open_: break
        step[max(open_, key=lambda mi: weigh(set(kept(mi))))] += 1
    frames, frame_of, meters, packed, decoded = [], {}, [], io.BytesIO(), []
    for mi, st in enumerate(meta['strips']):
        states = []
        for f in kept(mi):
            if f >= 0 and f not in frame_of:
                x, y, png, seen = pictures[f]
                frame_of[f] = len(frames); frames.append([packed.tell(), len(png), x, y]); packed.write(png); decoded.append(seen)
            states.append(frame_of[f] if f >= 0 else -1)
        meters.append({'v': st['v'], 'states': states})
    open(os.path.join(folder, 'meters.bin'), 'wb').write(packed.getvalue())
    theme = {'name': name, 'number': int(num), 'animated': bool(names[int(num) - 1][2]), 'lines': lines, 'sprites': sprites, 'meters': meters, 'frames': frames}
    json.dump(theme, open(os.path.join(folder, 'theme.json'), 'w', encoding='utf-8'), separators=(',', ':'))

    # Check: put a frame together the way the app will and compare it with Chrome's own render of the same readings.
    worst = 0
    for ti, t in enumerate(meta['truth']):
        v = t['v']; canvas = bg.astype(np.float32).copy()
        index = lambda key: max(0, min(100, round(v[key[2:]][int(key[0])] * 100) if key[2:] == 'pf' else round(v[key[2:]][int(key[0])])))
        for m in meters:
            f = m['states'][index(m['v'])]
            if f >= 0: over(canvas, decoded[f], frames[f][2], frames[f][3])
        for l in lines:
            for s, x, y in layout(l['looks'][l['map'][index(l['pick'])] if l['pick'] else 0], lambda p: fmt(v[p['v'][2:]][int(p['v'][0])], p['fmt'])):
                sx, sy, w, h, ox, oy = sprites[s]
                over(canvas, sheet[sy:sy + h, sx:sx + w], round(x + ox), round(y + oy))
        true = img(t['blob'], 'RGB').astype(np.float32)
        # A pixel counts as wrong only if nothing within one pixel of it matches: digits land on whole pixels, Chrome's on fractions.
        pad = np.pad(true, ((1, 1), (1, 1), (0, 0)), mode='edge')
        bad = np.min([np.abs(canvas - pad[dy:dy + H, dx:dx + W]).max(axis=2) for dy in range(3) for dx in range(3)], axis=0) > 48
        share = bad.mean() * 100; worst = max(worst, share)
        if share > 0.3 or '--save' in os.environ.get('PACK_FLAGS', ''):
            os.makedirs(os.path.join(work, 'check'), exist_ok=True)
            Image.fromarray(np.vstack([canvas.clip(0, 255).astype(np.uint8), true.astype(np.uint8), np.dstack([bad * 255] * 3).astype(np.uint8)])).save(os.path.join(work, 'check', f'{num}-{ti}.png'))
    size = sum(os.path.getsize(os.path.join(folder, f)) for f in os.listdir(folder))
    coarse = ', '.join(f"{m['v']} every {STEPS[s]}" for m, s in zip(meters, step) if s)
    return (num, name, f'{len(lines)} lines ({sum(len(l["looks"]) for l in lines)} looks), {len(meters)} meters, {len(frames)} meter pictures, {size / 1024:.0f} KB, differs from true render: {worst:.2f}% of pixels' + (f', left in the picture: {len(meta["un"])}' if meta['un'] else '') + (f', coarse meters: {coarse}' if coarse else ''), worst)

if __name__ == '__main__':
    with ProcessPoolExecutor(max_workers=int(os.environ.get('PACK_WORKERS', '12'))) as pool:
        for num, name, text, worst in pool.map(pack_one, nums): print(('!! ' if worst > 0.3 else '   ') + f'{num} {name}: {text}', flush=True)
