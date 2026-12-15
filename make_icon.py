"""Ve icon Screen Time (vong mau + kim dong ho) -> icon.ico va icon.png. Khong can thu vien ngoai."""
import math
import os
import struct
import sys
import zlib

STOPS = [(0.0, (255, 93, 115)), (0.2, (255, 181, 71)), (0.4, (52, 211, 153)),
         (0.6, (77, 163, 255)), (0.8, (167, 139, 250)), (1.0, (255, 93, 115))]
BG = (18, 22, 31)


def ring_color(f):
    for (a, ca), (b, cb) in zip(STOPS, STOPS[1:]):
        if a <= f <= b:
            t = (f - a) / (b - a)
            return tuple(ca[i] + (cb[i] - ca[i]) * t for i in range(3))
    return STOPS[0][1]


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))


# Icon trang: khoi "squircle" trang, vong 4 cung mau tach roi (dau bo tron) + kim dong ho xam dam
ARCS = [(17, 117, (18, 163, 127)),    # xanh la - hoc / lam viec
        (151, 216, (47, 134, 235)),   # xanh duong - web
        (250, 290, (245, 165, 36)),   # cam - giai tri
        (324, 343, (229, 72, 77))]    # do - game
RING_R, RING_T = 0.27, 0.058
INK = (31, 41, 55)


def squircle(u, v, n=5.0):
    return abs(u) ** n + abs(v) ** n


def in_arc(cx, cy, a0, a1):
    d = math.hypot(cx, cy)
    ang = math.degrees(math.atan2(cx, -cy)) % 360   # 0 o dinh, theo chieu kim dong ho
    if a0 <= ang <= a1 and abs(d - RING_R) <= RING_T:
        return True
    for a in (a0, a1):                               # dau cung bo tron
        ex, ey = RING_R * math.sin(math.radians(a)), -RING_R * math.cos(math.radians(a))
        if math.hypot(cx - ex, cy - ey) <= RING_T:
            return True
    return False


def shade(x, y):
    """Mau (r,g,b,a) tai toa do chuan hoa x,y trong [0,1]."""
    u, v = (x - 0.5) / 0.47, (y - 0.5) / 0.47
    s = squircle(u, v)
    if s > 1.0:
        return (0, 0, 0, 0)
    if s > 0.90:                                     # vien xam rat nhat de noi tren nen trang
        return (214, 218, 224, 255)
    cx, cy = x - 0.5, y - 0.5
    d = math.hypot(cx, cy)
    if seg_dist(x, y, 0.5, 0.5, 0.5, 0.36) < 0.026 or seg_dist(x, y, 0.5, 0.5, 0.6, 0.56) < 0.026 or d < 0.042:
        return (*INK, 255)
    for a0, a1, c in ARCS:
        if in_arc(cx, cy, a0, a1):
            return (*c, 255)
    g = int(255 - 10 * max(0.0, y - 0.15))           # trang, hoi xam dan xuong duoi
    return (g, g, min(255, g + 2), 255)


def render_rgba(size, ss=4):
    """Tra ve list cac hang, moi hang la bytes RGBA."""
    rows = []
    for py in range(size):
        row = bytearray()
        for px in range(size):
            acc = [0.0, 0.0, 0.0, 0.0]
            for sy in range(ss):
                for sx in range(ss):
                    c = shade((px + (sx + 0.5) / ss) / size, (py + (sy + 0.5) / ss) / size)
                    a = c[3] / 255
                    acc[0] += c[0] * a; acc[1] += c[1] * a; acc[2] += c[2] * a; acc[3] += a
            n = ss * ss
            alpha = acc[3] / n
            if alpha > 0:
                row += bytes([int(acc[0] / acc[3]), int(acc[1] / acc[3]), int(acc[2] / acc[3]), int(alpha * 255)])
            else:
                row += b"\0\0\0\0"
        rows.append(bytes(row))
    return rows


def to_png(size, rows):
    raw = b"".join(b"\0" + r for r in rows)

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def to_dib(size, rows):
    """Anh BMP 32-bit (BGRA, tu duoi len) + mat na AND, dang chuan trong file .ico."""
    hdr = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    px = bytearray()
    for r in reversed(rows):
        for i in range(0, len(r), 4):
            px += bytes((r[i + 2], r[i + 1], r[i], r[i + 3]))
    mask_row = ((size + 31) // 32) * 4
    return hdr + bytes(px) + b"\0" * (mask_row * size)


def main(out_dir):
    # Tat ca cac co deu luu dang BMP (DIB) 32-bit: Explorer doc on dinh nhat (PNG trong .ico co may hien trang)
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    images = []
    for s in sizes:
        rows = render_rgba(s, 4 if s <= 64 else 2)
        images.append(to_dib(s, rows))
        if s == 256:
            with open(os.path.join(out_dir, "icon.png"), "wb") as f:
                f.write(to_png(s, rows))
    header = struct.pack("<HHH", 0, 1, len(sizes))
    offset = 6 + 16 * len(sizes)
    entries, data = b"", b""
    for s, p in zip(sizes, images):
        entries += struct.pack("<BBBBHHII", s % 256, s % 256, 0, 0, 1, 32, len(p), offset + len(data))
        data += p
    with open(os.path.join(out_dir, "icon.ico"), "wb") as f:
        f.write(header + entries + data)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__)))
