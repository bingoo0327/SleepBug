import os, struct, collections

ROOT = 'Assets'
SIG = bytes([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
SKIP = ('WX-WASM-SDK', 'WebGLTemplates', 'WX-OpenData')

tot = 0
ppi_c = collections.Counter()
sizes = collections.Counter()
big = []
size_groups = collections.defaultdict(list)

for dp, dn, fn in os.walk(ROOT):
    if any(s in dp for s in SKIP):
        continue
    for n in fn:
        if not n.lower().endswith('.png'):
            continue
        p = os.path.join(dp, n)
        with open(p, 'rb') as f:
            d = f.read()
        if d[:8] != SIG:
            continue
        w, h = struct.unpack('>II', d[16:24])
        ppi = None
        i = 8
        while i < len(d) - 8:
            ln = struct.unpack('>I', d[i:i+4])[0]
            typ = d[i+4:i+8].decode('latin1', 'ignore')
            if typ == 'pHYs':
                x, y, unit = struct.unpack('>IIB', d[i+8:i+17])
                if unit == 1:
                    ppi = round(x * 0.0254)
            i += 12 + ln
            if typ == 'IEND':
                break
        tot += 1
        ppi_c[ppi] += 1
        sizes[(w, h)] += 1
        if w * h >= 512 * 512:
            big.append((w, h, os.path.getsize(p), p))
        size_groups[os.path.getsize(p)].append(p)

print('PNG总数:', tot)
print('--- PPI元数据分布 ---')
for k, v in ppi_c.most_common():
    print('  %s ppi : %d 张' % (k if k else '无pHYs', v))
print('--- 像素尺寸分布(前15) ---')
for k, v in sizes.most_common(15):
    print('  %dx%d  x%d' % (k[0], k[1], v))
print('--- 大图(>=512x512) 张数:', len(big))
for w, h, sz, p in sorted(big, key=lambda x: -x[0]*x[1])[:8]:
    print('  %dx%d  %.0fKB  %s' % (w, h, sz/1024, p))
dup_groups = [v for v in size_groups.values() if len(v) > 1]
print('--- 体积相同的文件组数(需进一步比md5确认是否真重复):', len(dup_groups))
for g in dup_groups[:5]:
    print('  size=%d : %d files e.g. %s' % (os.path.getsize(g[0]), len(g), g[0]))
