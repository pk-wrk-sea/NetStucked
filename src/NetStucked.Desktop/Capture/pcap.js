function captureWorker() {
  'use strict';
  self.onmessage = async ({
    data: {
      file,
      q
    }
  }) => {
    try {
      const v = new DataView(await file.arrayBuffer()),
        n = v.byteLength,
        byte = i => v.getUint8(i),
        u16 = (i, l = false) => v.getUint16(i, l),
        u32 = (i, l = false) => v.getUint32(i, l);
      let start = Infinity,
        end = -Infinity,
        frames = 0,
        tcp = 0,
        skips = 0,
        hits = [];
      const dotted = x => [x >>> 24, x >>> 16 & 255, x >>> 8 & 255, x & 255].join('.');
      const fail = m => {
          throw Error(m)
        },
        ip = s => s.split('.').reduce((a, b) => a * 256 + Number(b), 0);
      let src = q && ip(q.src),
        dst = q && ip(q.dst);

      function packet(p, len, time, dlt) {
        if (!Number.isFinite(time) || time < 0 || time > 8e15) fail('เวลาในไฟล์ไม่ถูกต้อง');
        frames++;
        start = Math.min(start, time);
        end = Math.max(end, time);
        let z = p + len,
          eth = 2048;
        if (dlt === 1 || dlt === 113 || dlt === 276) {
          let h = dlt === 1 ? 14 : dlt === 113 ? 16 : 20;
          if (p + h > z) {
            skips++;
            return
          }
          eth = u16(p + (dlt === 276 ? 0 : h - 2));
          p += h
        } else if ([105, 119, 127].includes(dlt)) {
          if (dlt !== 105) {
            if (p + 8 > z) {
              skips++;
              return
            }
            let size = dlt === 119 ? u32(p + 4, true) : u16(p + 2, true);
            if (size < 8 || p + size > z) {
              skips++;
              return
            }
            p += size
          }
          if (p + 24 > z || (byte(p) & 12) !== 8) return;
          let f = byte(p),
            b = byte(p + 1);
          if ((b & 64) || (f & 64)) return;
          p += 24 + ((b & 3) === 3 ? 6 : 0) + (f & 128 ? 2 + (b & 128 ? 4 : 0) : 0);
          if (p + 8 > z || u16(p) !== 0xaaaa || byte(p + 2) !== 3) return;
          eth = u16(p + 6);
          p += 8
        } else if (dlt === 0 || dlt === 108) {
          if (p + 4 > z || u32(p) !== 2 && u32(p, true) !== 2) return;
          p += 4
        } else if (![101, 228, 12].includes(dlt)) fail('ไม่รองรับ Link type ' + dlt);
        while (eth === 0x8100 || eth === 0x88a8 || eth === 0x9100) {
          if (p + 4 > z) {
            skips++;
            return
          }
          eth = u16(p + 2);
          p += 4
        }
        if (eth !== 2048) return;
        if (p + 20 > z) {
          skips++;
          return
        }
        if ((byte(p) >> 4) !== 4 || byte(p + 9) !== 6) return;
        let ih = (byte(p) & 15) * 4,
          b = p + ih,
          L = u16(p + 2);
        if (ih < 20 || b + 20 > z || (u16(p + 6) & 0x3fff)) {
          skips++;
          return
        }
        let th = (byte(b + 12) >> 4) * 4;
        if (th < 20 || L < ih + th || b + th > z) {
          skips++;
          return
        }
        tcp++;
        if (!q) return;
        let sa = u32(p + 12),
          da = u32(p + 16),
          sp = u16(b),
          dp = u16(b + 2);
        let r = sa === dst && da === src && sp === q.port;
        const direct = (r || sa === src && da === dst && dp === q.port) && (!q.sport || q.sport === (r ? dp : sp));
        if (!direct && q.mode === 'off') return;
        if (hits.length >= 120000) fail('เกิน 120,000 TCP frames ต่อไฟล์ กรุณาแบ่งไฟล์หรือปิด NAT');
        let seq = u32(b + 4),
          ack = u32(b + 8),
          flags = byte(b + 13),
          length = L - ih - th;
        hits.push({
          r,
          sport: direct ? (r ? dp : sp) : 0,
          seq,
          ack,
          flags,
          length,
          t: time + q.offset,
          f: frames,
          tuple: [dotted(sa), sp, dotted(da), dp],
          payload: length && p + L <= z ? b + th : 0
        });
      }
      let m = u32(0);
      if (m !== 0x0a0d0d0a) {
        if (![0xd4c3b2a1, 0xa1b2c3d4, 0x4d3cb2a1, 0xa1b23c4d].includes(m)) fail('ไม่รู้จักรูปแบบไฟล์');
        let le = m === 0xd4c3b2a1 || m === 0x4d3cb2a1,
          scale = (m === 0x4d3cb2a1 || m === 0xa1b23c4d) ? 1e6 : 1000,
          dlt = u32(20, le) & 65535;
        if (u16(4, le) !== 2 || u16(6, le) !== 4) fail('รองรับ PCAP 2.4');
        for (let p = 24; p < n;) {
          let cap = u32(p + 8, le),
            frac = u32(p + 4, le);
          if (cap > u32(p + 12, le) || frac >= 1000 * scale || p + 16 + cap > n) fail('PCAP ไม่ครบ');
          packet(p + 16, cap, u32(p, le) * 1000 + frac / scale, dlt);
          p += 16 + cap
        }
      } else {
        let le = false,
          ifaces = [];
        for (let p = 0; p < n;) {
          if (u32(p) === 0x0a0d0d0a) {
            le = u32(p + 8) === 0x4d3c2b1a;
            if (u32(p + 8, le) !== 0x1a2b3c4d) fail('PCAPNG byte order');
            ifaces = []
          }
          let kind = u32(p, le),
            size = u32(p + 4, le),
            z = p + size - 4;
          if (size < 12 || size % 4 || p + size > n || u32(z, le) !== size) fail('PCAPNG block ไม่ครบ');
          if (kind === 1) {
            if (size < 20) fail('Interface ไม่ครบ');
            let intf = {
              link: u16(p + 8, le),
              unit: .001,
              off: 0
            };
            for (let k = p + 16; k + 4 <= z;) {
              let op = u16(k, le),
                l = u16(k + 2, le);
              k += 4;
              if (!op) break;
              if (k + l > z) fail('Interface option ไม่ครบ');
              if (op === 9 && l === 1) {
                let t = byte(k);
                intf.unit = 1000 / Math.pow(t & 128 ? 2 : 10, t & 127)
              }
              if (op === 14 && l === 8) intf.off = Number(v.getBigInt64(k, le)) * 1000;
              k += Math.ceil(l / 4) * 4
            }
            ifaces.push(intf)
          } else if (kind === 6 || kind === 2) {
            if (size < 32) fail('Packet block ไม่ครบ');
            let id = kind === 6 ? u32(p + 8, le) : u16(p + 8, le),
              intf = ifaces[id],
              cap = u32(p + 20, le);
            if (!intf || p + 28 + cap > z || cap > u32(p + 24, le)) fail('ข้อมูล Interface หรือ Packet ไม่ครบ');
            packet(p + 28, cap, (u32(p + 12, le) * 4294967296 + u32(p + 16, le)) * intf.unit + intf.off, intf.link)
          } else if (kind === 3) fail('PCAPNG มี Simple Packet Block ที่ไม่มีเวลา');
          p += size
        }
      }
      if (!frames) fail('ไม่มีเฟรม');
      // Compute evidence inside the worker. Never return the payload itself.
      for (let i = 0; i < hits.length; i += 128) {
        await Promise.all(hits.slice(i, i + 128).map(async e => {
          if (e.payload && self.crypto?.subtle) {
            const h = await crypto.subtle.digest('SHA-256', new Uint8Array(v.buffer, e.payload, e.length));
            e.hash = Array.from(new Uint8Array(h), n => n.toString(16).padStart(2, '0')).join('')
          }
          delete e.payload
        }))
      }
      postMessage({
        meta: {
          start,
          end,
          tcp,
          frames,
          skips
        },
        hits,
        state: frames.toLocaleString('en-US') + ' frames'
      })
    } catch (e) {
      postMessage({
        error: e instanceof RangeError ? 'ไฟล์ไม่ครบ' : e.message || 'อ่านไฟล์ไม่ได้'
      })
    }
  }
}

if (typeof module !== 'undefined') module.exports = captureWorker;
