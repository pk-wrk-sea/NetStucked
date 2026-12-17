'use strict';

const $ = id => document.getElementById(id);
const paths = {
  logo: 'M3 19V5l6 9 5-8 7 13M3 19h4m10 0h4',
  help: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M9 9a3 3 0 1 1 4 3c-1 .5-1 1-1 2m0 3h.01',
  client: 'M4 3h16q1 0 1 1v12H3V4q0-1 1-1ZM1 19h22l-2 2H3Z',
  firewall: 'M12 2 3 5v6q0 7 9 11 9-4 9-11V5ZM4 9h16M4 14h16M9 5v4m6 0v5m-5 0v6',
  server: 'M4 3h16q1 0 1 1v6H3V4q0-1 1-1ZM3 14h18v6q0 1-1 1H4q-1 0-1-1ZM6 6.5h1m3 0h1M6 17.5h1m3 0h1',
  router: 'M3 5h18v14H3ZM6 9h12l-3-2M18 15H6l3 2',
  cloud: 'M6 18a4.5 4.5 0 0 1-1-9 7 7 0 0 1 13-1 5 5 0 1 1 0 10Z',
  file: 'M5 2h9l5 5v15H5ZM14 2v6h5M8 13h2l1-2 2 5 1-3h2',
  right: 'M3 12h18m-6-6 6 6-6 6',
  left: 'M21 12H3m6-6-6 6 6 6',
  both: 'M3 7h18l-4-4M21 17H3l4 4',
  ok: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M7 12l3 3 7-7',
  x: 'm6 6 12 12M6 18 18 6',
  no: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M8 12h8',
  plus: 'M12 5v14M5 12h14',
  clock: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M12 6v6l4 2',
  copy: 'M8 8h13v13H8ZM4 16H3V3h13v1',
  edit: 'm4 16 13-13 4 4L8 20l-5 1ZM14 6l4 4',
  up: 'M3 15v5h18v-5M12 3v13M6 9l6-6 6 6',
  map: 'M2 4h7v6H2ZM15 14h7v6h-7ZM9 7h9v7M6 10v7h9',
  play: 'M6 3v18l14-9Z',
  filter: 'M2 4h20l-8 9v6l-4 2v-8Z',
  alert: 'M12 3 1 21h22ZM12 9v5m0 3h.01',
  lock: 'M5 10h14v11H5ZM8 10V7a4 4 0 1 1 8 0v3m-4 5v2',
  next: 'M9 5l7 7-7 7',
  back: 'M15 5l-7 7 7 7',
  reset: 'M3 4v6h6M3 10a9 9 0 1 1 2 8'
};
const ic = k => '<svg class="icon" aria-hidden="true" viewBox="0 0 24 24"><path d="' + paths[k] + '"/></svg>';
const esc = v => String(v).replace(/[&<>"']/g, c => ({
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  '"': '&quot;',
  "'": '&#39;'
} [c]));
const btn = (action, text, icon, cls = '', title = '') => '<button type="button" data-act="' + action + '" class="' + cls + '" ' +
  (title ? 'aria-label="' + esc(title) + '" title="' + esc(title) + '"' : '') + '>' + (icon ? ic(icon) : '') + text + '</button>';
$('logo').innerHTML = ic('logo');
$('help').innerHTML = ic('help') + ' วิธีใช้';
const tag = (t, c = '', i = '') => '<span class="tag ' + c + '">' + (i ? ic(i) : '') + t + '</span>';
let timer, drag = -1,
  attachId;
const baseSamples = [
  ['Client', 'client', '10.20.4.18', 'client.pcap'],
  ['FW · LAN', 'firewall', 'Inside · Gi0/1', 'fw-lan.pcap'],
  ['FW · WAN', 'firewall', 'Outside · Gi0/2', 'fw-wan.pcap'],
  ['App Server', 'server', '203.0.113.9', 'server.pcap']
];
const fresh = () => baseSamples.map(([name, type, sub]) => ({
  name,
  type,
  sub: type === 'firewall' ? sub : '',
  offset: 0
}));
let cards = fresh();

function line(k, label = '', rev = false) {
  return '<div class="link ' + k + (rev ? ' reverse' : '') + '"><label>' + label + '</label><div class="wire"></div>' + (k ===
    'gap' ? '<span class="break">' + ic('x') + '</span>' : '') + '</div>'
}

function nodeTitle(name, type, sub, i) {
  return '<div class="nodeTitle"><div class="glyph">' + ic(type) + '</div><div class="clip"><b title="' + esc(name) + '">' + esc(
      name) + '</b><small class="clip" title="' + esc(sub) + '">' + esc(sub) + '</small></div><span class="num">' + String(i + 1)
    .padStart(2, '0') + '</span></div>'
}
paths.pause = 'M7 4v16h3V4ZM14 4v16h3V4Z';
paths.box = 'M3 5h18v14H3ZM3 6l9 7 9-7';

function overlap() {
  let all = cards.filter(c => c.meta && Number.isFinite(c.meta.start)),
    A = all.map(c => c.meta.start + c.offset),
    B = all.map(c => c.meta.end + c.offset);
  return {
    n: all.length,
    min: Math.min(...A),
    max: Math.max(...B),
    from: Math.max(...A),
    to: Math.min(...B)
  }
}

function stamp(ms) {
  return new Date(ms + 25200000).toISOString().slice(0, 23).replace('T', ' ')
}

function custom() {
  let o = overlap(),
    count = cards.filter(c => c.filename).length,
    ok = o.n > 1 && o.to >= o.from;
  let path = cards.map((c, i) => '<div class="node" tabindex="0" draggable="true" data-card="' + i +
    '"><div class="nodeTop"><div class="row space" style="flex-wrap:nowrap">' + nodeTitle(c.name, c.type, c.sub ||
      'จุดจับ Packet', i) + btn('edit' + i, '', 'edit', 'bare', 'แก้ไขจุด ' + (i + 1)) + '</div>' + btn('file' + i,
      '<span class="clip">' + esc(c.filename || 'แนบ PCAP') + '</span>', 'up', 'upload', c.filename || 'แนบไฟล์ที่ ' + c.name) +
    (['manual', 'log'].includes(mode) ? btn('mapHop' + i, c[mode + 'Text'] ? 'Mapping ✓' : mode === 'manual' ? 'NAT mapping' :
      'NAT CSV', 'both', 'mapAction') : '') + '</div><div class="nodeStatus quiet"><div class="clip">' + esc(c.state ||
      'รอไฟล์') + '</div><div class="edit">' + (c.filename ? btn('unset' + i, '', 'x', 'bare', 'นำไฟล์ออก') : '') + (i ? btn(
      'moveL' + i, '', 'back', 'bare', 'เลื่อนซ้าย') : '') + (i < cards.length - 1 ? btn('moveR' + i, '', 'next', 'bare',
      'เลื่อนขวา') : '') + '</div></div></div>' + (i < cards.length - 1 ? '<div class="link unknown"><div class="wire"></div>' +
      btn('insert' + (i + 1), '', 'plus', 'insert', 'แทรกจุดจับที่ ' + (i + 2)) + '</div>' : '')).join('');
  return '<div class="custom"><div class="panel"><div class="section"><div class="row"><h2>Capture path</h2>' + tag(count +
      ' / ' + cards.length + ' files', 'quiet') + '</div><div class="row">' + btn('reset', 'เริ่มใหม่', 'reset', 'bare') + btn(
      'add', 'เพิ่มจุดจับ', 'plus') + '</div></div><div class="grid"><div class="path" style="min-width:' + Math.max(600, cards
      .length * 245) + 'px">' + path + '</div></div><div class="legend"><span>' + ic('map') +
    'ลากการ์ดเพื่อเรียงเส้นทาง</span><span>' + ic('up') + 'วางไฟล์บนการ์ด หรือคลิกแนบ PCAP</span><span>' + ic('edit') +
    'แก้ชื่อ Interface และเวลาคลาดเคลื่อน</span></div></div>' +
    '<div class="lower"><div class="panel"><div class="section"><h2>Capture windows</h2>' + tag('UTC+7 · หลังปรับเวลา', 'quiet',
      'clock') +
    '</div><div class="scroll"><table><thead><tr><th>Capture point</th><th>เริ่ม – สิ้นสุด</th><th>Offset</th><th>ช่วงที่บันทึก</th></tr></thead><tbody>' +
    cards.map((c, i) => {
      let m = c.meta,
        start = m?.start + c.offset,
        end = m?.end + c.offset,
        span = Math.max(1, o.max - o.min);
      return '<tr><td>' + esc(c.name) + '</td><td>' + (m ? stamp(start) + '<br>' + stamp(end) : esc(c.state || '—')) +
        '</td><td>' + c.offset + ' ms</td><td>' + (m ? '<div class="chart"><i style="left:' + ((start - o.min) / span * 100) +
          '%;width:' + Math.max(.8, (end - start) / span * 100) + '%"></i></div>' : '—') + '</td></tr>'
    }).join('') + '</tbody></table></div></div><div class="panel"><div class="section"><h2>Time overlap</h2>' + tag(o.n + ' / ' +
      cards.length + ' readable', ok ? 'good' : 'quiet') + '</div><div class="insight"><h3 style="margin-top:0">' + (o.n < 2 ?
      'รอช่วงเวลาจากอย่างน้อย 2 ไฟล์' : ok ? 'ช่วงเวลาร่วม ' + ((o.to - o.from) / 1000).toFixed(3) + ' วินาที' :
      'ช่วงเวลาไม่ทับซ้อนกัน') + '</h3><p>' + (ok ? stamp(o.from) + '<br>ถึง ' + stamp(o.to) + '<br>เฉพาะ ' + o.n +
      ' จุดที่อ่านเวลาได้' : o.n < 2 ? 'ลองแนบ PCAP จาก Client และ Firewall เพื่อดูว่าบันทึกเหตุการณ์ในช่วงเวลาเดียวกันหรือไม่' :
      'ตรวจเวลาแต่ละเครื่อง หากทราบค่าคลาดเคลื่อน กดดินสอเพื่อปรับ Offset') +
    '</p><div class="note"><b>วิธีเทียบ TCP</b><p>กด Play เพื่อจับคู่ TCP ทั้งสองทิศทางด้วย IP, Port, Seq, ACK, Flags, ความยาว และเวลา รองรับ PCAP และ PCAPNG ที่มีเวลา สูงสุด 128 MiB ต่อไฟล์ Auto detect จะจับคู่เฉพาะเมื่อหลักฐานเพียงพอ ตรวจสอบผลได้ใน NAT evidence</p></div></div></div></div></div>'
}

function modal(title, content) {
  $('dlg').innerHTML = '<div class="section"><h2>' + title + '</h2>' + btn('close', '', 'x', 'bare', 'ปิด') +
    '</div><div class="body">' + content + '</div>';
  if (!$('dlg').open) $('dlg').showModal()
}

function toast(t) {
  clearTimeout(timer);
  $('toast').textContent = t;
  timer = setTimeout(() => $('toast').textContent = '', 2800)
}
async function copy(t) {
  try {
    await navigator.clipboard.writeText(t);
    toast('คัดลอกแล้ว')
  } catch {
    modal('เลือกข้อความเพื่อคัดลอก', '<pre>' + esc(t) + '</pre>')
  }
}

function edit(i, insert = false) {
  const c = (!insert && cards[i]) || {
    name: '',
    type: 'router',
    sub: '',
    offset: 0
  };
  modal(insert || i === cards.length ? 'เพิ่มจุดจับ Packet' : 'แก้ไขจุดจับ Packet',
    '<form id="form"><label>ชื่อการ์ด<input name="name" required maxlength="36" value="' + esc(c.name) +
    '" placeholder="เช่น Branch router"></label><div class="row"><label>ประเภท<select name="type">' + ['client', 'router',
      'firewall', 'server', 'cloud'
    ].map(k => '<option ' + (c.type === k ? 'selected' : '') + '>' + k + '</option>').join('') +
    '</select></label><label>Offset (ms)<input type="number" name="offset" required min="-86400000" max="86400000" value="' + c
    .offset + '"></label></div><label>IP หรือ Interface<input name="sub" maxlength="50" value="' + esc(c.sub) +
    '" placeholder="เช่น Gi0/0 หรือ 192.0.2.1"></label><p class="muted">เวลาแสดงผล = เวลาในไฟล์ + Offset<br>ถ้านาฬิกาเครื่องนี้เร็ว 2 วินาที ให้ใส่ -2000 ms</p><div class="action">' +
    (!insert && cards[i] && cards.length > 1 ? btn('remove' + i, 'ลบจุดนี้', 'x', 'bare') : '') +
    '<button class="primary">บันทึก</button></div></form>');
  $('form').onsubmit = e => {
    e.preventDefault();
    let f = new FormData(e.target);
    if (!f.get('name').trim()) return;
    Object.assign(c, {
      name: f.get('name').trim(),
      type: f.get('type'),
      offset: Number(f.get('offset')),
      sub: f.get('sub')
    });
    if (insert) cards.splice(i, 0, c);
    else cards[i] = c;
    $('dlg').close();
    draw();
    document.querySelector('[data-card="' + i + '"]').scrollIntoView({
      block: 'nearest',
      inline: 'nearest'
    })
  }
}

let mode = 'auto';

function natControls() {
  return '<div class="legend"><b>NAT matching</b><select aria-label="NAT matching" id="natMode">' + Object.entries({
      auto: 'Auto detect',
      manual: 'Manual mapping',
      log: 'Import Firewall NAT log',
      off: 'Disabled'
    }).map(([id, label]) => '<option value="' + id + '" ' + (id === mode ? 'selected' : '') + '>' + label + '</option>').join(
    '') + '</select><span>' + ({
      auto: 'เทียบ Seq, ACK, Flags, ความยาว เวลา และ SHA-256 เมื่ออ่านข้อมูลได้',
      manual: 'ระบุคู่ IP และ Port ที่เปลี่ยนบนการ์ดหลัง NAT',
      log: 'นำเข้า CSV บนแต่ละการ์ดหลัง NAT · ใช้เวลา Unix ms',
      off: 'จับคู่เฉพาะ IP และ Port ที่กรอก'
    })[mode] + '</span></div>'
}

function configNat(i) {
  const c = cards[i],
    log = mode === 'log',
    key = mode + 'Text';
  const head = 'src,sport,dst,dport,newsrc,newsport,newdst,newdport' + (log ? ',start_ms,end_ms' : '');
  modal('NAT · ' + label(i), '<p>ระบุคู่ TCP เดิมและค่าที่เห็นในไฟล์นี้ตามทิศ Client ไป Server หนึ่งบรรทัดต่อ Session ' + (log ?
      'ใช้ CSV ที่แปลงเป็นคอลัมน์นี้แล้ว เวลาเป็น Unix milliseconds' : 'เว้นว่างถ้าไม่แปลง') + '</p><pre>' + head +
    '</pre><p class="muted">ตัวอย่าง</p><pre>192.0.2.5,52433,203.0.113.9,443,198.51.100.5,60000,203.0.113.9,443' + (log ?
      ',1797494400000,1797494499000' : '') + '</pre>' + (log ? '<input id="logFile" type="file" accept=".csv">' : '') +
    '<textarea id="mapping" rows="6" aria-label="Mapping CSV" style="width:100%;margin-top:12px">' + esc(c[key] || '') +
    '</textarea><div role="alert" id="mapIssue"></div><div class="action">' + btn('saveMap', 'Save mapping', 'ok', 'primary') +
    '</div>');
  if (log) $('logFile').onchange = async ev => {
    const f = ev.target.files[0],
      box = $('mapping'),
      err = $('mapIssue');
    if (!f) return;
    if (f.size > 131072) {
      err.textContent = 'CSV ต้องไม่เกิน 128 KiB';
      return
    }
    try {
      box.value = await f.text()
    } catch {
      err.textContent = 'อ่าน CSV ไม่ได้'
    }
  };
  $('dlg').querySelector('[data-act=saveMap]').onclick = ev => {
    ev.stopPropagation();
    let s = $('mapping').value.trim();
    try {
      if (s) parseMapping(s, log);
      c[key] = s;
      $('dlg').close();
      draw()
    } catch (e) {
      $('mapIssue').textContent = e.message
    }
  }
}

function flowAt(i, r) {
  const v = r.cells[i];
  return v ? (r.r ? reverseTuple(v.tuple) : v.tuple) : current.maps[i]?.get(r.e.sport)?.tuple
}

function flowStatus(i, r) {
  const d = current.maps[i]?.get(r.e.sport);
  return d?.status || (flowAt(i, r) ? 'Original' : cards[i].meta ? 'Unmatched' : 'ไม่มีไฟล์')
}

function observed(i, r) {
  let tuple = flowAt(i, r);
  return tuple ? formatTuple(r.r ? reverseTuple(tuple) : tuple) : flowStatus(i, r)
}

function evidence() {
  const r = row(),
    q = current.q;
  modal('NAT · ' + esc(formatTuple(original(q, r.e.sport))), cards.map((c, i) => {
      let v = current.maps[i]?.get(r.e.sport),
        pairs = v?.options || [],
        tuple = flowAt(i, r);
      return '<h3>' + label(i) + ' · ' + flowStatus(i, r) + '</h3><pre>' + (tuple ? tupleChange(original(q, r.e.sport),
          tuple) + ' · ' + observed(i, r) : '—') + (r.cells[i]?.hash ? '\nSHA-256 ' + r.cells[i].hash : '') + '</pre>' + pairs
        .slice(0, 5).map(p => '<p>' + formatTuple(p.tuple) + '<br>' + p.forward + ' ขาไป · ' + p.reverse + ' ขากลับ · ' + p
          .payload + ' payload hashes<br>Frame ต้นฉบับ / จุดนี้ · ' + p.examples.map(x => x.join(' / ')).join(', ') + '</p>')
        .join('') + (pairs.length > 5 ? 'อีก ' + (pairs.length - 5) + ' คู่' : '')
    }).join('') +
    '<small>High confidence เป็นการอนุมานจากแพ็กเก็ตเท่านั้น ตรวจ NAT log ก่อนยืนยัน ไม่รองรับ Full proxy หรือการเปลี่ยน TCP sequence</small>'
    )
}

function traceAddress(i) {
  let el = $('translation');
  if (el) el.textContent = observed(i, row()) + ' · ' + flowStatus(i, row())
}

function displayFilter(r) {
  const seen = new Set([original(current.q, r.e.sport).join('/')]);
  cards.forEach((c, i) => {
    const t = flowAt(i, r);
    if (t) seen.add(t.join('/'))
  });
  return [...seen].flatMap(key => {
    let tuple = key.split('/');
    return [tuple, reverseTuple(tuple)].map(([s, sp, d, dp]) => '(ip.src == ' + s + ' && tcp.srcport == ' + sp +
      ' && ip.dst == ' + d + ' && tcp.dstport == ' + dp + ')')
  }).join(' || ')
}
let pending = [],
  active = 0;

function read(c, q = null) {
  return new Promise((resolve, reject) => {
    const file = c.file,
      job = {
        go() {
          active++;
          const url = URL.createObjectURL(new Blob(['(' + captureWorker.toString() + ')()'], {
            type: 'text/javascript'
          }));
          const w = new Worker(url);
          URL.revokeObjectURL(url);
          let done = false;

          function end(d) {
            if (done) return;
            done = true;
            active--;
            w.terminate();
            if (c.job === job) delete c.job;
            d.error ? reject(Error(d.error)) : resolve(d);
            pump()
          }
          w.onmessage = e => end(e.data);
          w.onerror = () => end({
            error: 'เบราว์เซอร์อ่านไม่ได้'
          });
          job.cancel = () => end({
            error: 'ยกเลิก'
          });
          w.postMessage({
            file,
            q
          })
        },
        cancel() {
          pending = pending.filter(x => x !== job);
          reject(Error('ยกเลิก'))
        }
      };
    c.job = job;
    pending.push(job);
    pump()
  })
}

function pump() {
  while (pending.length && active < 2) pending.shift().go()
}

function clearFile(c) {
  c.job?.cancel();
  for (const k of ['job', 'file', 'filename', 'state', 'meta', 'manualText', 'logText']) delete c[k]
}
async function attach(c, file) {
  if (!c || !file) return;
  if (!/\.(pcap|pcapng|cap)$/i.test(file.name)) return toast('เลือกไฟล์ .pcap, .cap หรือ .pcapng');
  clearFile(c);
  c.filename = file.name;
  c.file = file;
  if (file.size > 128 * 1024 * 1024) {
    c.state = 'เกิน 128 MiB';
    draw();
    return
  }
  c.state = 'กำลังอ่านไฟล์…';
  draw();
  try {
    const d = await read(c);
    if (c.file !== file) return;
    c.meta = d.meta;
    c.state = d.state
  } catch (e) {
    if (c.file !== file) return;
    c.state = e.message
  }
  draw()
}

function move(i, j) {
  if (i === j || i < 0 || j < 0 || j >= cards.length) return;
  cards.splice(j, 0, cards.splice(i, 1)[0]);
  draw();
  document.querySelector('[data-card="' + j + '"]').scrollIntoView({
    block: 'nearest',
    inline: 'nearest'
  })
}
$('picker').onchange = e => attach(attachId, e.target.files[0]);
let params = {
    src: '',
    dst: '',
    port: '443',
    sport: '',
    window: '250'
  },
  busy = false,
  current = null,
  rows = [],
  index = 0,
  only = false,
  geometry = [],
  runState = 'idle',
  speed = 1,
  notice = '';
const row = () => rows[index],
  rowNow = () => [row().name, row().r, 0, row().cells];
const known = () => cards.map((c, i) => c.meta ? i : -1).filter(i => i >= 0);
const label = i => esc(cards[i].name);

function flags(e) {
  let s = ['FIN', 'SYN', 'RST', 'PSH', 'ACK', 'URG', 'ECE', 'CWR'].filter((_, i) => e.flags & (1 << i)).join(', ');
  return s || 'TCP'
}

function match(results, q) {
  let groups = new Map(),
    a = [],
    w = q.window;
  for (let i = 0; i < results.length; i++) {
    let list = results[i];
    for (const x of list) {
      const key = [x.r, x.sport, x.seq, x.ack, x.flags, x.length].join('/');
      if (!groups.has(key)) groups.set(key, []);
      x.i = i;
      groups.get(key).push(x)
    }
  }
  const used = known();
  for (const list of groups.values()) {
    list.sort((a, b) => a.t - b.t);
    for (let j = 0; j < list.length;) {
      let e = list[j],
        cells = cards.map(c => c.meta ? 0 : null),
        ambiguous = false,
        last = j;
      while (last < list.length && list[last].t - e.t <= w) {
        let v = list[last++];
        if (cells[v.i]) ambiguous = true;
        else cells[v.i] = v
      }
      const tail = list[last - 1].t;
      if (j && e.t - list[j - 1].t <= w || last < list.length && list[last].t - tail <= w) ambiguous = true;
      const path = e.r ? [...used].reverse() : used;
      const seen = path.filter(i => cells[i]),
        first = seen[0],
        end = seen.at(-1),
        next = path[path.indexOf(end) + 1];
      const gap = next !== undefined,
        inner = path.slice(0, path.indexOf(end)).some(i => !cells[i]),
        missing = path.filter(i => !cells[i]);
      const edge = missing.some(i => {
        let c = cards[i];
        return e.t - w < c.meta.start + c.offset || tail + w > c.meta.end + c.offset
      });
      let type = ambiguous ? 'repeat' : used.length === 1 ? 'one' : edge ? 'time' : missing.length && list.length > last - j ?
        'repeat' : inner ? 'middle' : gap ? 'gap' : used.length === cards.length ? 'all' : 'partial';

      // Do not label missing translations or conflicting payload evidence as loss.
      if (new Set(cells.filter(v => v && v.hash).map(v => v.hash)).size > 1) type = 'conflict';
      else if ((type === 'gap' || type === 'middle') && missing.some(i => !current.ports[i].has(e.sport))) type = 'unknown';
      const count = last - j;
      a.push({
        e,
        r: e.r,
        t: e.t,
        name: flags(e),
        cells,
        path,
        seen,
        first,
        end,
        next,
        type,
        count
      });
      j = last
    }
  }
  return a.sort((a, b) => a.t - b.t || a.e.f - b.e.f)
}
const types = {
  unknown: 'Unmatched',
  conflict: 'Payload mismatch',
  all: 'พบครบทุกจุด',
  one: 'มีไฟล์จุดเดียว',
  partial: 'พบครบเฉพาะจุดที่มีไฟล์',
  gap: 'ไม่พบที่จุดถัดไป',
  repeat: 'ลายเซ็นซ้ำ',
  time: 'ช่วงเวลาไม่พอ',
  middle: 'หลักฐานขาดบางจุด'
};

function detail(r) {
  let t = r.type,
    h = types[t],
    msg = '',
    title = label(r.first) + (r.first === r.end ? '' : ' → ' + label(r.end)),
    a = r.cells;
  if (t === 'unknown') {
    msg = 'ยังหา Session ที่ตรงกันไม่ได้ที่ ' + r.path.filter(i => !a[i]).map(label).join(', ') +
      ' ตรวจ NAT evidence, เวลา และ Interface ก่อนระบุว่า Packet หาย'
  } else if (t === 'conflict') msg = 'ส่วนหัวตรงกันแต่ SHA-256 ของข้อมูลต่างกัน ไม่ยืนยันว่าเป็น Packet เดียวกัน';
  else if (t === 'gap') {
    title = label(r.end) + ' → ' + label(r.next);
    msg = 'พบ ' + esc(r.name) + ' ล่าสุดที่ ' + label(r.end) + ' (#' + a[r.end].f + ') ไม่พบที่ ' + label(r.next) +
      ' ในช่วงเวลาที่กำหนด';
    if (Math.abs(r.end - r.next) > 1) msg += ' และไม่มีไฟล์บางจุดระหว่างสองฝั่ง';
    if (!current.counts[r.next]) msg += ' · จุดถัดไปไม่พบ Traffic ตามตัวกรองเลย ตรวจ NAT หรือ Interface ก่อน';
  } else if (t === 'middle') msg = 'พบที่ ' + label(r.end) + ' แต่ไม่พบที่ ' + r.path.slice(0, r.path.indexOf(r.end)).filter(i =>
    !a[i]).map(label).join(', ') + ' จึงระบุตำแหน่งที่สูญหายไม่ได้';
  else if (t === 'repeat') msg =
    'พบ Seq / ACK และข้อมูลส่วนหัวซ้ำ อาจเป็นการส่งซ้ำหรือจับได้หลายครั้ง ตัวเลขแสดงเฟรมแรกของแต่ละจุดในกลุ่มนี้';
  else if (t === 'time') msg = 'มีจุดที่บันทึกไม่ครอบคลุมช่วงจับคู่ทั้งหมด ตรวจ Offset หรือใช้ไฟล์ที่เก็บนานขึ้น';
  else if (t === 'one') msg = 'ตรวจสอบเลขเฟรมและทิศทางได้ ต้องมีอย่างน้อย 2 จุดที่เวลาเหลื่อมกันเพื่อหาช่วงที่ไม่พบ Packet';
  else msg = 'พบส่วนหัว TCP ที่ตรงกัน ' + r.seen.length + ' จุดจาก ' + cards.length + ' จุด' + (t === 'partial' ?
    ' · จุดที่ไม่มีไฟล์ยังประเมินไม่ได้' : '');
  return {
    h,
    msg,
    title,
    t
  }
}
const headerFields = () => '<form id="player">' + [
    ['src', 'IP Src', '10.20.4.18'],
    ['dst', 'IP Dst', '203.0.113.9'],
    ['port', 'Port (Dst)', '443'],
    ['sport', 'Src Port · ถ้ามี', 'Any'],
    ['window', 'จับคู่ ± ms', '250']
  ].map(([k, l, p], i) => '<label class="' + (i < 2 ? 'ip' : 'port') + '">' + l + '<input id="' + k + '" value="' + esc(params[
    k]) + '" placeholder="' + p + '" ' + (k === 'sport' ? '' : 'required') +
    ' spellcheck="false" autocomplete="off" maxlength="' + (i < 2 ? 15 : 5) + '"></label>').join('') +
  '<label class="rate">ความเร็ว<select id="rate">' + [.5, 1, 2, 4].map(n => '<option value="' + n + '" ' + (speed === n ?
    'selected' : '') + '>' + n + '×</option>').join('') +
  '</select></label><div class="buttons"><button class="primary" type="submit" id="run">' + ic('play') +
  ' Play</button></div></form>';

function validate() {
  const q = {};
  for (let k in params) {
    let el = $(k),
      v = el.value.trim(),
      isIP = k === 'src' || k === 'dst';
    let ok = isIP ? /^(0|[1-9]\d{0,2})(\.(0|[1-9]\d{0,2})){3}$/.test(v) && v.split('.').every(n => +n < 256) : k === 'sport' && !
      v || /^\d+$/.test(v) && +v > 0 && +v <= (k === 'window' ? 5000 : 65535);
    el.setCustomValidity(ok ? '' : isIP ? 'ระบุ IPv4 ให้ถูกต้อง' : k === 'window' ? 'ใส่ค่า 1 ถึง 5000 ms' :
      'กรอก Port 1 ถึง 65535');
    if (!ok) {
      el.reportValidity();
      return
    }
    q[k] = isIP ? v : Number(v)
  }
  return q
}
let generation = 0;
async function analyze() {
  const q = validate();
  if (!q) return;
  q.mode = mode;
  if (cards.some(c => c.filename && !c.meta)) return toast('รออ่านไฟล์ให้เสร็จ หรือนำไฟล์ที่อ่านไม่ได้ออก');
  if (!known().length) return toast('แนบไฟล์ที่การ์ดก่อน');
  if (overlap().n > 1 && overlap().to < overlap().from) return toast('เวลาไม่ทับซ้อนกัน ตรวจช่วงเวลาหรือ Offset ก่อน');

  busy = true;
  notice = '';
  const id = ++generation;
  const list = cards.slice();
  draw();
  try {
    let hits = list.map(() => []),
      total = 0;
    for (let i = 0; i < list.length; i++) {
      if (!list[i].file) continue;
      $('busy').textContent = 'กำลังค้นหา TCP ที่ ' + list[i].name + ' …';
      let d = await read(list[i], {
        ...q,
        offset: list[i].offset
      });
      if (id !== generation) return;
      total += d.hits.length;
      if (total > 240000) throw Error('เกิน 240,000 TCP frames กรุณาแบ่งไฟล์หรือปิด NAT');
      hits[i] = d.hits;
    }

    // The first original observation of each source port anchors that session.
    const sources = new Map(),
      anchors = [];
    for (let i = 0; i < hits.length; i++)
      for (const x of hits[i])
        if (x.sport) {
          if (!sources.has(x.sport)) sources.set(x.sport, i);
          if (sources.get(x.sport) === i) anchors.push(x)
        }
    const maps = [],
      ports = [];
    total = 0;
    for (let i = 0; i < hits.length; i++) {
      const raw = cards[i][mode + 'Text'];
      const normalized = normalizeHop(hits[i], anchors, q, raw ? parseMapping(raw, mode === 'log') : []);
      hits[i] = normalized.results;
      maps.push(normalized.decisions);
      ports.push(new Set(hits[i].map(x => x.sport)));
      total += hits[i].length;
    }
    if (total > 80000) throw Error('พบเกิน 80,000 เฟรม กรุณาระบุ Src Port หรือแบ่งไฟล์');
    if (!total) throw Error('ไม่พบ TCP ที่ตรงกับ IP และ Port ทั้งสองทิศทางในไฟล์ที่แนบ');
    current = {
      q,
      maps,
      ports,
      counts: hits.map(x => x.length),
      total
    };
    rows = match(hits, q);
    const firstGap = rows.findIndex(r => r.type === 'gap');
    index = Math.max(0, firstGap);
    if (firstGap > 0 && rows[firstGap - 1].type === 'all' && rows[firstGap - 1].e.sport === rows[firstGap].e.sport) index--;
    current.noReply = rows.some(r => !r.r && (r.e.flags & 2)) && !rows.some(r => r.r);
    only = false;
    busy = false;
    showResults();
    start()
  } catch (e) {
    if (id !== generation) return;
    busy = false;
    current = null;
    notice = e.message;
    draw()
  }
}

function resetResults() {
  stop();
  current = null;
  rows = [];
  only = false;
  notice = '';
  draw()
}

function measure() {
  if (!$('viz')) return;
  const offset = document.querySelector('.route').getBoundingClientRect().left;
  geometry = Array.from(document.querySelectorAll('#viz .node'), n => {
    const b = n.getBoundingClientRect();
    return b.left - offset + b.width / 2
  });
  const track = document.querySelector('.track');
  track.style.left = geometry[0] + 'px';
  track.style.width = geometry.at(-1) - geometry[0] + 'px';
  document.querySelectorAll('.waypoint').forEach((d, i) => d.style.left = geometry[i] + 'px')
}

function place(x, follow) {
  let r = rowNow()[1],
    p = $('packet'),
    travel = document.querySelector('.travel'),
    g = $('viz');
  let origin = geometry[row().first];
  p.style.transform = 'translate(calc(' + x + 'px - 50%),-50%)';
  travel.style.left = Math.min(origin, x) + 'px';
  travel.style.width = Math.abs(origin - x) + 'px';
  document.querySelectorAll('.waypoint').forEach((el, i) => el.classList.toggle('passed', row().cells[i] && (r ? geometry[i] >=
    x - 0.01 : geometry[i] <= x + 0.01)));
  if (follow && g.scrollWidth > g.clientWidth) {
    let margin = Math.min(115, g.clientWidth / 3);
    if (x - g.scrollLeft < margin || x - g.scrollLeft > g.clientWidth - margin) g.scrollLeft = x - g.clientWidth / 2
  }
}

function mark(i, j = -1) {
  document.querySelectorAll('#viz .node').forEach((el, k) => {
    el.classList.toggle('current', j < 0 && k === i);
    el.classList.toggle('returning', !!rowNow()[1]);
    el.classList.toggle('check', j >= 0 && (i === k || j === k))
  })
}

function menu() {
  return '<div class="tools"><div class="row wrap"><h1>Multi-Point Capture</h1>' + tag('TCP / IPv4', 'good', 'lock') +
    '</div><div class="row wrap">' + (current ? btn('backFiles', 'ไฟล์และตัวกรอง', 'back') + btn('report', 'Copy evidence',
      'copy') : tag('PCAP / PCAPNG', 'quiet', 'file')) + '</div></div>'
}

function draw() {
  if (current) {
    showResults();
    return
  }
  const x = document.querySelector('.grid')?.scrollLeft || 0;
  $('app').innerHTML = menu() + (busy ? '<div class="panel section"><b id="busy">กำลังค้นหา…</b>' + btn('cancel', 'ยกเลิก', 'x') +
    '</div>' : '<div class="panel" style="margin-bottom:14px">' + headerFields() + natControls() + (notice ?
      '<div class="fine warn">' + esc(notice) + '</div>' : '') + '</div>' + custom() +
    '<footer>อ่านไฟล์ในเบราว์เซอร์ · ปิดหน้านี้เพื่อล้างข้อมูล · ค่าที่กรอกไม่ส่ง Traffic ออกไป</footer>');
  if (!busy) document.querySelector('.grid').scrollLeft = x
}

function renderPath() {
  const r = row(),
    a = r.cells;
  return '<div id="viz" class="grid"><div class="route" style="min-width:' + Math.max(330, cards.length * 247) +
    'px"><div class="rail ' + (r.r ? 'ret' : '') + '"><div class="track"></div><div class="travel"></div>' + cards.map(() =>
      '<i class="waypoint"></i>').join('') + '<div id="packet"></div></div><div class="path">' + cards.map((c, i) => {
      const v = a[i],
        x = a[i + 1],
        unk = v === null,
        bad = !unk && !v && r.type === 'gap',
        seg = r.type === 'gap' && i === Math.min(r.end, r.next) && Math.abs(r.next - r.end) === 1;
      return '<div class="node ' + (v ? 'hit' : bad ? 'miss' : '') + '"><div class="nodeTop">' + nodeTitle(c.name, c.type,
          flowStatus(i, r), i) + '<div class="file" title="' + esc(c.filename || '') + '">' + ic('file') +
        '<span class="clip">' + esc(c.filename || 'ไม่มีไฟล์') + '</span></div></div><div class="nodeStatus ' + (v ? 'good' :
          bad ? 'warn' : 'quiet') + '"><div class="row">' + ic(v ? 'ok' : unk ? 'help' : 'no') + (v ? '#' + v.f : unk ?
          'ไม่มีไฟล์' : 'ไม่พบ') + '</div><small>' + (v ? stamp(v.t).slice(11) : '—') + '</small></div></div>' + (i === a
          .length - 1 ? '' : line(seg ? 'gap' : x && v ? '' : 'unknown', seg ? 'Gap' : v && x && !sameTuple(v.tuple, x.tuple) ?
            'NAT' : '', r.r))
    }).join('') + '</div></div></div>'
}

function listIds() {
  return only ? current.gaps : current.ids
}

function showResults() {
  const r = row(),
    f = detail(r),
    {
      q
    } = current;
  if (!current.ids) {
    current.ids = rows.map((v, i) => i);
    current.gaps = current.ids.filter(i => rows[i].type === 'gap');
    current.sports = new Set(rows.map(x => x.e.sport)).size
  }
  let ids = listIds(),
    p = only ? ids.indexOf(index) : index,
    begin = Math.floor(p / 40) * 40;
  const warn = cards.some(c => c.meta?.skips),
    oldX = document.querySelector('.grid')?.scrollLeft || 0,
    tableX = document.querySelector('.scroll')?.scrollLeft || 0,
    tableY = document.querySelector('.scroll')?.scrollTop || 0;
  $('app').innerHTML = menu() + '<div class="panel"><div class="section"><div class="row flow wrap">' + esc(q.src) + ':' + r.e
    .sport + ic('right') + esc(q.dst) + ':' + q.port + ' ' + tag('TCP') + tag('±' + q.window + ' ms', 'quiet') +
    '</div><div class="row"><select id="rate" aria-label="ความเร็ว">' + [.5, 1, 2, 4].map(v => '<option value="' + v + '" ' + (
      speed === v ? 'selected' : '') + '>' + v + '×</option>').join('') + '</select>' + btn('playNext', 'Play', 'play',
    'primary') + btn('first', '', 'reset', '', 'เริ่มจากแถวแรก') + '</div></div>' + renderPath() +
    '<div class="legend"><span id="translation"></span>' + btn('natEvidence', 'NAT evidence', 'both', 'bare') +
    '</div><div id="statusline"><span id="playing" role="status"></span><span class="tail">' + current.total + ' เฟรม · ' +
    current.sports + ' Src Port · เวลา UTC+7 หลังปรับ Offset</span></div></div>' +
    '<div class="lower"><div class="panel"><div class="section"><div class="row"><h2>Packet comparison</h2>' + tag(rows.length +
      ' กลุ่ม', 'quiet') + (current.gaps.length ? btn('gaps', only ? 'แสดงทั้งหมด' : 'ดูช่วงที่ไม่พบ (' + current.gaps.length +
      ')', 'filter', 'compact') : '') + '</div><div class="row">' + btn('prev', '', 'back', 'compact', 'ก่อนหน้า') +
    '<b class="muted">' + (p + 1) + ' / ' + ids.length + '</b>' + btn('next', '', 'next', 'compact', 'ถัดไป') +
    '</div></div><div class="scroll" style="max-height:350px"><table><thead style="position:sticky;top:0"><tr><th>Packet</th><th>Src Port</th>' +
    cards.map((c, i) => '<th>' + label(i) + '</th>').join('') + '</tr></thead><tbody>' +
    ids.slice(begin, begin + 40).map(i => {
      let v = rows[i];
      return '<tr data-index="' + i + '" tabindex="0" class="' + (i === index ? 'selected' : '') +
        '"><td><span class="packet">' + ic(v.r ? 'left' : 'right') + esc(v.name) + '</span><br><small>' + types[v.type] +
        '</small></td><td>' + v.e.sport + '</td>' + v.cells.map(cell => '<td>' + (cell ? '<span class="seen">#' + cell.f +
          '</span>' : cell === null ? '—' : 'ไม่พบ') + '</td>').join('') + '</tr>'
    }).join('') + '</tbody></table></div><div class="fine"># เลขเฟรมในแต่ละไฟล์ · — ไม่มีไฟล์ · แสดงกลุ่ม ' + (begin + 1) + '–' +
    Math.min(begin + 40, ids.length) + ' จาก ' + ids.length + '</div>' +
    (ids.length > 40 ? '<div class="row fine">' + btn('pageL', 'ก่อนหน้า 40', 'back') + btn('pageR', 'ถัดไป 40', 'next') +
      '</div>' : '') + '</div>' +
    '<div class="panel"><div class="section"><h2>Packet insight</h2>' + tag(f.h, f.t === 'gap' ? 'warn' : f.t === 'all' ? 'good' :
      'quiet') + '</div><div class="insight"><h3>' + f.title + '</h3><p>' + f.msg + '</p><div class="note"><b>' + r.name + ' · ' +
    r.e.length + ' bytes</b><p>Seq ' + r.e.seq + ' · ACK ' + r.e.ack + '</p><small>พบตามตัวกรองแต่ละจุด ' + cards.map((c, i) => c
      .meta ? current.counts[i] : '—').join(' / ') + ' เฟรม</small></div><div class="action">' + btn('filter', 'Wireshark filter',
      'filter') + btn('jump', current.gaps.length ? 'ไปจุดที่ไม่พบ' : 'กลับแถวแรก', 'next') + '</div></div></div></div>' +
    (current.noReply ?
      '<div class="fine warn">พบ SYN ขาไป แต่ไม่พบ TCP ขากลับในไฟล์ที่แนบ จึงยังระบุไม่ได้ว่า Server ตอบกลับหรือไม่</div>' : '') +
    '<div class="fine">' + (warn ? 'บางเฟรมแยกส่วนหรืออ่านส่วนหัวไม่ได้ · ' : '') +
    'แสดงสิ่งที่พบในไฟล์เท่านั้น การไม่พบอาจเกิดจากเวลา, NAT, เส้นทางคนละขา, TCP offload หรือ Capture ไม่ครบ · ความเร็วภาพจำลองตามลำดับจุดที่กำหนด</div>';
  document.querySelector('.grid').scrollLeft = oldX;
  let table = document.querySelector('.scroll');
  table.scrollLeft = tableX;
  table.scrollTop = tableY;
  const tr = table.querySelector('.selected');
  if (tr.offsetTop < table.scrollTop + 36 || tr.offsetTop + tr.offsetHeight > table.scrollTop + table.clientHeight) table
    .scrollTop = tr.offsetTop - 42;
  measure();
  snapshot()
}

function snapshot() {
  const r = row(),
    gap = r.type === 'gap';
  const packet = $('packet');
  packet.innerHTML = ic(gap ? 'no' : 'box') + esc(r.name) + ic(r.r ? 'left' : 'right');
  packet.className = gap ? 'stop' : '';
  place(gap ? (geometry[r.end] + geometry[r.next]) / 2 : geometry[r.end], true);
  mark(r.end, gap ? r.next : -1);
  traceAddress(r.end);
  $('playing').innerHTML = tag(r.name, r.r ? 'retpill' : '', r.r ? 'left' : 'right') + ' ' + detail(r).h + ' · ' + detail(r)
  .title;
}
let legs = [],
  leg = 0,
  progress = 0,
  last = 0,
  raf = 0,
  played = 0;

function stop() {
  cancelAnimationFrame(raf);
  runState = 'idle';
  last = 0
}

function setPlay(text, k) {
  let b = document.querySelector('[data-act=playNext]');
  if (b) b.innerHTML = ic(k || 'play') + text
}

function initLegs() {
  const r = row();
  legs = [];
  leg = 0;
  progress = 0;
  last = 0;
  r.seen.forEach((i, j) => {
    if (j) legs.push({
      i: r.seen[j - 1],
      to: i,
      ms: 650
    });
    legs.push({
      i,
      to: i,
      ms: 360
    })
  });
  if (r.type === 'gap') legs.push({
    i: r.end,
    to: r.next,
    ms: 540,
    gap: true
  });
  $('packet').className = '';
  $('packet').innerHTML = ic('box') + esc(r.name) + ic(r.r ? 'left' : 'right');
  setPlay('Pause', 'pause');
  phase()
}

function phase() {
  let {
    i,
    to
  } = legs[leg], r = row();
  mark(i);
  traceAddress(i);
  $('playing').innerHTML = tag(r.name, r.r ? 'retpill' : '', r.r ? 'left' : 'right') + ' ' + (r.r ? 'ขากลับ' : 'ขาไป') + ' · ' +
    label(i) + (i === to ? ' #' + r.cells[i].f : ' → ' + label(to)) + (Math.abs(i - to) > 1 ? ' (หลักฐานระหว่างจุดไม่ครบ)' : '');
}

function tick(t) {
  if (runState !== 'play') return;
  let s = legs[leg];
  if (last) progress += Math.min(100, t - last) * speed;
  last = t;
  const z = Math.min(1, progress / s.ms),
    u = z * z * (3 - 2 * z);
  place(geometry[s.i] + (geometry[s.to] - geometry[s.i]) * u * (s.gap ? 0.5 : 1), true);
  if (z >= 1) {
    progress = 0;
    leg++;
    if (leg < legs.length) phase();
    else {
      const ids = listIds(),
        p = only ? ids.indexOf(index) : index;
      played++;
      if (row().type === 'gap' || p === ids.length - 1 || played >= 12 || row().type === 'repeat') {
        stop();
        snapshot();
        setPlay('Replay');
        if (played >= 12 && p < ids.length - 1) $('playing').innerHTML += ' · พักทุก 12 กลุ่ม เลือกแถวถัดไปเพื่อเล่นต่อ';
        return
      }
      index = ids[p + 1];
      showResults();
      initLegs()
    }
  }
  raf = requestAnimationFrame(tick)
}

function start() {
  if (runState === 'play') {
    cancelAnimationFrame(raf);
    runState = 'pause';
    last = 0;
    setPlay('Resume');
    return
  }
  if (runState !== 'pause') {
    played = 0;
    initLegs()
  }
  runState = 'play';
  setPlay('Pause', 'pause');
  raf = requestAnimationFrame(tick)
}

function choose(i) {
  stop();
  index = i;
  showResults()
}
window.addEventListener('resize', () => {
  if (!current) return;
  measure();
  if (runState === 'idle') snapshot()
});
document.addEventListener('visibilitychange', () => {
  if (document.hidden && runState === 'play') start()
});
$('help').onclick = () => modal('วิธีใช้งาน',
  '<h3>1 · เรียงการ์ดจากต้นทางไปปลายทาง</h3><p>แนบไฟล์จากแต่ละจุดที่จับได้ ลากการ์ดเพื่อเรียงลำดับ หรือกดดินสอเพื่อตั้ง Offset เมื่อทราบว่าเวลาคลาดเคลื่อน</p><h3>2 · กรอก IPv4, IP ปลายทาง และ TCP Port</h3><p>กด Play เพื่อค้นหาขาไปและกลับ ถ้ารู้ Src Port ให้ระบุเพื่อแยก Session แคบลง กำหนดช่วงจับคู่ 1–5000 ms ตามเวลาเดินทางและนาฬิกา</p><h3>3 · ตรวจหลักฐาน</h3><p>เทียบ Flow, Seq, ACK, Flags และขนาดข้อมูล TCP ภายในช่วงเวลาเดียวกัน เมื่อพบช่วงน่าสงสัยจะเริ่มใกล้จุดแรกที่ไม่พบ Packet จากนั้นหยุดเมื่อไม่พบที่จุดถัดไปหรือมีลายเซ็นซ้ำ เลือกแถวเพื่อดูหมายเลขเฟรม</p><p>รองรับ IPv4 TCP แบบไม่แยกชิ้น, PCAP 2.4 และ PCAPNG ที่มีเวลา, Ethernet, VLAN, Linux cooked, Raw IP และ 802.11 แบบอ่าน LLC ได้บางรูปแบบ ไม่ถอดรหัส Wi-Fi หรือเทียบข้าม Full proxy · Auto detect ต้องพบคู่เดิมในไฟล์อย่างน้อยหนึ่งจุดและมีข้อมูลหลาย Packet ยืนยันคู่ใหม่</p><small>128 MiB ต่อไฟล์ · 120,000 TCP frames ต่อไฟล์ · 240,000 รวม · ไม่เกิน 80,000 เฟรมที่ตรง · ข้อมูลอยู่ในเครื่องและหายเมื่อปิดหน้า</small>'
  );
document.oninput = e => {
  let k = e.target.id;
  if (Object.hasOwn(params, k)) {
    params[k] = e.target.value;
    e.target.setCustomValidity('')
  }
};
document.onchange = e => {
  if (e.target.id === 'rate') speed = +e.target.value;
  if (e.target.id === 'natMode') {
    mode = e.target.value;
    draw()
  }
};
document.addEventListener('submit', e => {
  if (e.target.id === 'player') {
    e.preventDefault();
    analyze()
  }
});
document.onkeydown = e => {
  if (e.target.matches('[data-index]') && ['Enter', ' '].includes(e.key)) {
    e.preventDefault();
    choose(+e.target.dataset.index)
  }
};
document.onclick = e => {
  const tr = e.target.closest('[data-index]');
  if (tr) return choose(+tr.dataset.index);
  const k = e.target.closest('[data-act]')?.dataset.act;
  if (!k) return;
  let i = +k.replace(/\D/g, ''),
    c = cards[i];
  if (k === 'close') return $('dlg').close();
  if (k === 'cancel') {
    generation++;
    cards.forEach(c => c.job?.cancel());
    busy = false;
    draw();
    return
  }
  if (busy) return;
  if (k.startsWith('mapHop')) return configNat(i);
  if (k === 'natEvidence') return evidence();
  if (current) {
    const r = row(),
      q = current.q,
      ids = listIds(),
      p = only ? ids.indexOf(index) : index;
    if (k === 'backFiles') return resetResults();
    if (k === 'playNext') return start();
    if (k === 'first') return choose(ids[0]);
    if (k === 'gaps') {
      only = !only;
      return choose(listIds()[0])
    }
    if (k === 'jump') return choose(current.gaps.find(i => i > index) ?? current.gaps[0] ?? 0);
    if (['pageL', 'pageR', 'next', 'prev'].includes(k)) return choose(ids[Math.max(0, Math.min(ids.length - 1, p + ({
      pageL: -40,
      pageR: 40,
      next: 1,
      prev: -1
    })[k]))]);
    const filter = displayFilter(r);
    if (k === 'copyfilter') return copy(filter);
    if (k === 'filter') return modal('Wireshark · ทั้งสองทิศทาง', '<pre>' + esc(filter) + '</pre>' + btn('copyfilter',
      'Copy filter', 'copy', 'primary'));
    if (k === 'report') return copy(['[PCAP]', q.src + ':' + r.e.sport + ' → ' + q.dst + ':' + q.port + ' TCP ±' + q.window +
      ' ms', r.name + ' Seq ' + r.e.seq + ' ACK ' + r.e.ack + ' Len ' + r.e.length, types[r.type], ...cards.map((c, i) =>
        c.name + ' · ' + observed(i, r) + ' · ' + flowStatus(i, r) + ' · ' + (c.filename || 'ไม่มีไฟล์') + ' · ' + (r
          .cells[i] ? '#' + r.cells[i].f + ' ' + stamp(r.cells[i].t) + ' UTC+7 (offset ' + c.offset + ' ms)' : c.meta ?
          'ไม่พบ' : '—')), 'การไม่พบในไฟล์ยังไม่ยืนยันการสูญหายของ Packet'
    ].join('\n'));
    return
  }
  notice = '';
  if ((k === 'add' || k.startsWith('insert')) && cards.length >= 16) return toast('รองรับสูงสุด 16 จุด');
  if (k === 'add') return edit(cards.length);
  if (k.startsWith('insert')) return edit(i, true);
  if (k.startsWith('edit')) return edit(i);
  if (k.startsWith('file')) {
    attachId = c;
    $('picker').value = '';
    $('picker').click();
    return
  }
  if (k.startsWith('unset')) clearFile(c);
  if (k.startsWith('move')) return move(i, i + (k.startsWith('moveL') ? -1 : 1));
  if (k.startsWith('remove')) {
    clearFile(c);
    cards.splice(i, 1);
    $('dlg').close()
  }
  if (k === 'reset') return modal('เริ่มแผนผังใหม่',
    '<p>เอาการ์ดและไฟล์แนบออกจากหน้านี้เท่านั้น ไฟล์ต้นฉบับยังอยู่ในเครื่อง</p><div class="action">' + btn('close',
      'ยกเลิก') + btn('simple', 'Client + Server', 'map') + btn('four', 'คืนค่า 4 จุด', 'reset', 'primary') + '</div>');
  if (k === 'four' || k === 'simple') {
    params = {
      src: '',
      dst: '',
      sport: '',
      port: '443',
      window: '250'
    };
    cards.forEach(clearFile);
    cards = fresh();
    if (k === 'simple') cards.splice(1, 2);
    $('dlg').close()
  }
  draw()
};
document.ondragstart = e => {
  let a = e.target.closest('[data-card]');
  if (a) {
    drag = +a.dataset.card;
    e.dataTransfer.setData('text/plain', 'capture-point');
    e.dataTransfer.effectAllowed = 'move'
  }
};
document.ondragover = e => {
  e.preventDefault();
  const a = e.target.closest('[data-card]');
  document.querySelectorAll('.over').forEach(el => el.classList.remove('over'));
  if (a) a.classList.add('over')
};
document.ondragleave = e => e.target.closest('[data-card]')?.classList.remove('over');
document.ondragend = () => {
  drag = -1;
  document.querySelectorAll('.over').forEach(el => el.classList.remove('over'))
};
document.ondrop = e => {
  e.preventDefault();
  if (busy || current) return;
  let a = e.target.closest('[data-card]');
  if (!a) {
    toast('วางไฟล์ลงบนการ์ดที่ต้องการ');
    return
  }
  a.classList.remove('over');
  let i = +a.dataset.card;
  if (e.dataTransfer.files.length > 1) return toast('วางไฟล์ครั้งละ 1 ไฟล์ต่อการ์ด');
  if (e.dataTransfer.files.length) attach(cards[i], e.dataTransfer.files[0]);
  else move(drag, i);
  drag = -1
};

draw();
