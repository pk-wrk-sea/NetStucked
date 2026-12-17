'use strict';
// Flows use the client-to-server orientation, including on return packets.
function reverseTuple([s, sp, d, dp]) {
  return [d, dp, s, sp]
}

function formatTuple([s, sp, d, dp]) {
  return s + ':' + sp + ' → ' + d + ':' + dp
}

function sameTuple(a, b) {
  return a.every((x, i) => x === b[i])
}

function signature(e) {
  return [e.seq, e.ack, e.flags, e.length].join('/')
}

function original(q, sport) {
  return [q.src, sport, q.dst, q.port]
}

function tupleChange(a, b) {
  let changes = [];
  if (a[0] !== b[0]) changes.push('SNAT');
  if (a[2] !== b[2]) changes.push('DNAT');
  if (a[1] !== b[1] || a[3] !== b[3]) changes.push('PAT');
  return changes.join(' + ') || 'Original'
}

function parseMapping(text, logged = false) {
  const header = 'src,sport,dst,dport,newsrc,newsport,newdst,newdport' + (logged ? ',start_ms,end_ms' : '');
  let lines = text.trim().split(/\r?\n/);
  if (lines[0].toLowerCase() === header) lines.shift();
  if (!lines.length || lines.length > 256) throw Error('ต้องมี 1–256 แถวต่อจุด');
  return lines.map((line, index) => {
    let f = line.split(',').map(v => v.trim());
    const validIP = s => /^(0|[1-9]\d{0,2})(\.(0|[1-9]\d{0,2})){3}$/.test(s) && s.split('.').every(x => +x < 256);
    const validPort = s => /^\d{1,5}$/.test(s) && +s > 0 && +s <= 65535;
    if (f.length !== (logged ? 10 : 8) || !f.slice(0, 8).every((v, i) => i % 2 ? validPort(v) : validIP(v)) ||
      logged && (!f.slice(8).every(v => /^\d{13}$/.test(v)) || +f[8] > +f[9])) throw Error('รูปแบบ NAT ไม่ถูกต้องที่แถว ' + (
      index + 1));
    return {
      from: [f[0], +f[1], f[2], +f[3]],
      to: [f[4], +f[5], f[6], +f[7]],
      lo: logged ? +f[8] : 0,
      hi: logged ? +f[9] : Infinity
    }
  })
}
// Only consider signatures observed on the original tuple. Repeated ACKs never
// count as independent evidence. Competing tuples remain review-only.
function inferNat(anchors, packets, q) {
  const lookup = new Map(),
    choices = new Map(),
    out = new Map(),
    owners = new Map();
  const starts = new Map();
  const reused = new Set();
  for (const a of anchors) {
    if ((a.flags & 18) === 2) {
      if (starts.has(a.sport) && starts.get(a.sport) !== a.seq) reused.add(a.sport);
      starts.set(a.sport,a.seq);
    }
    const key = signature(a);
    if (!lookup.has(key)) lookup.set(key, a);
    else {
      const prev = lookup.get(key);
      if (!prev || prev.sport !== a.sport || prev.r !== a.r || prev.t !== a.t) lookup.set(key, null)
    }
  }
  for (const e of packets) {
    const key = signature(e),
      a = lookup.get(key);
    if (!a || Math.abs(e.t - a.t) > q.window) continue;
    const tuple = a.r ? reverseTuple(e.tuple) : e.tuple;
    if (sameTuple(tuple, original(q, a.sport))) continue;
    if (!choices.has(a.sport)) choices.set(a.sport, new Map());
    const bucket = choices.get(a.sport),
      id = tuple.join('/');
    if (!bucket.has(id)) bucket.set(id, {
      tuple,
      forward: 0,
      reverse: 0,
      payload: 0,
      conflict: false,
      seen: new Set(),
      examples: []
    });
    const v = bucket.get(id);
    if (a.hash && e.hash && a.hash !== e.hash) {
      v.conflict = true;
      continue
    }
    if (v.seen.has(key)) continue;
    v.seen.add(key);
    if (v.examples.length < 5) v.examples.push([a.f, e.f]);
    if (a.r) v.reverse++;
    else v.forward++;
    if (a.hash && a.hash === e.hash && e.length >= 16) v.payload++;
  }
  for (const [sport, bucket] of choices) {
    const options = [...bucket.values()].filter(v => !v.conflict && v.seen.size);
    if (!options.length) continue;
    const v = options[0],
      strength = (v.forward && v.reverse) || (v.payload && v.seen.size >= 2);
    const status = options.length > 1 || reused.has(sport) ? 'Multiple candidates' : strength ? 'High confidence' : 'Possible match';
    out.set(sport, {
      status,
      tuple: status === 'High confidence' ? v.tuple : null,
      options
    });
    for (const candidate of options) {
      const key = candidate.tuple.join('/');
      if (!owners.has(key)) owners.set(key, new Set());
      owners.get(key).add(sport)
    }
  }
  for (const ports of owners.values())
    if (ports.size > 1)
      for (const sport of ports) {
        const m = out.get(sport);
        m.status = 'Multiple candidates';
        m.tuple = null
      }
  return out
}

function normalizeHop(packets, anchors, q, records) {
  const bounds = new Map();
  for (const x of anchors) {
    const span = bounds.get(x.sport) || {lo: Infinity, hi: -Infinity};
    span.lo = Math.min(span.lo,x.t-q.window);
    span.hi = Math.max(span.hi,x.t+q.window);
    bounds.set(x.sport,span);
  }
  const results = [],
    decisions = new Map(),
    byTuple = new Map(),
    direct = new Set();
  for (const e of packets)
    if (e.sport) direct.add(e.sport);
  if (q.mode === 'auto') {
    for (const [sport, d] of inferNat(anchors, packets, q))
      if (!direct.has(sport)) {
        decisions.set(sport, d);
        if (d.tuple) byTuple.set(d.tuple.join('/'), {
          sport,
          d
        })
      }
  }
  if (q.mode === 'manual' || q.mode === 'log') {
    for (const m of records) {
      if (!sameTuple(m.from, original(q, m.from[1])) || q.sport && q.sport !== m.from[1]) continue;
      const id = m.to.join('/'),
        sport = m.from[1];
      if (byTuple.has(id) || decisions.has(sport) || direct.has(sport)) throw Error(
        'NAT Mapping ซ้ำหรือทับกับข้อมูลเดิม กรุณาเลือกหนึ่ง Session ต่อคู่');
      const d = {
        status: q.mode === 'log' ? 'Confirmed by log' : 'Manual mapping',
        tuple: m.to,
        options: []
      };
      byTuple.set(id, {
        sport,
        d,
        m
      });
      decisions.set(sport, d)
    }
  }
  for (const e of packets) {
    if (e.sport) {
      results.push(e);
      continue
    }
    const f = byTuple.get(e.tuple.join('/')),
      b = byTuple.get(reverseTuple(e.tuple).join('/'));
    if (f && b) throw Error('NAT มีทิศทางซ้ำซ้อน');
    const found = f || b;
    if (!found) continue;
    const {
      m,
      sport,
      d
    } = found;
    const span = m || bounds.get(sport);
    if (!span || e.t < span.lo || e.t > span.hi) continue;
    results.push({
      ...e,
      sport,
      r: !!b,
      nat: d.status
    })
  }
  const matched = new Set(results.map(r=>r.sport));
  for (const [sport,d] of decisions) {
    if (d.tuple && !matched.has(sport)) {
      d.status = 'Unmatched';
      d.tuple = null;
    }
  }
  return {
    results,
    decisions
  }
}
if (typeof module !== 'undefined') module.exports = {
  inferNat,
  normalizeHop,
  tupleChange,
  parseMapping,
  reverseTuple,
  signature
};
