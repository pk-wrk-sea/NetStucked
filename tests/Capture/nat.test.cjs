const {test} = require('node:test');
const assert = require('node:assert/strict');
const {normalizeHop, reverseTuple, parseMapping, tupleChange} = require('../../src/NetStucked.Desktop/Capture/nat.js');
const worker = require('../../src/NetStucked.Desktop/Capture/pcap.js');
const q = {src:'192.0.2.4',dst:'203.0.113.1',port:443,sport:43000,window:250,mode:'auto'};
const before = [q.src,q.sport,q.dst,q.port];
const after = ['198.51.100.1',52000,q.dst,443];
const both = [after[0],52000,'192.0.2.9',8443];
const base = 1797494400000;
function flow(tuple, original=false){
  return [[2,11,0],[18,22,12],[16,12,23]].map(([flags,seq,ack],i)=>({
    tuple:i===1?reverseTuple(tuple):tuple,sport:original?q.sport:0,
    r:i===1,flags,seq,ack,length:0,t:base+i*50+(original?0:2),f:i+1
  }));
}
const anchors=flow(before,true);
for(const [name,tuple] of [['SNAT + PAT',after],['DNAT',[q.src,q.sport,both[2],443]],['SNAT + DNAT + PAT',both]]){
  test(name+' supports the reply direction',()=>{
    const {results,decisions}=normalizeHop(flow(tuple),anchors,q,[]);
    assert.equal(tupleChange(before,tuple),name);
    assert.deepEqual(results.map(x=>[x.sport,x.r]),anchors.map(x=>[x.sport,x.r]));
    assert.equal(decisions.get(q.sport).status,'High confidence');
  });
}
test('Single, conflicting, out of time and repeated signatures cannot authorize mapping',()=>{
  const one=flow(after)[0];
  for(const set of [[one],[one,one],flow(after).concat(flow(both)),flow(after).map(x=>({...x,t:x.t+5000}))]){
    assert.equal(normalizeHop(set,anchors,q,[]).results.length,0);
  }
  assert.equal(normalizeHop(flow(after),[...anchors,{...anchors[0],seq:100}],q,[]).results.length,0);
  assert.equal(normalizeHop(flow(after).map(x=>({...x,hash:'b'})),anchors.map(x=>({...x,hash:'a'})),q,[]).results.length,0);
});
test('Payload hash and another unique packet permit a unidirectional match',()=>{
  const data=set=>[{...set[0],flags:24,length:40,hash:'abc'},set[2]];
  assert.equal(normalizeHop(data(flow(after)),data(anchors),q,[]).results.length,2);
});
test('Manual and timestamped log mapping enforce scope and expiry',()=>{
  const line=[...before,...after].join(',');
  const config=parseMapping(line);
  assert.equal(normalizeHop(flow(after),anchors,{...q,mode:'manual'},config).results.length,3);
  assert.equal(normalizeHop(flow(after),anchors,{...q,mode:'off'},config).results.length,0);
  const logged=parseMapping(line+','+base+','+(base+60),true);
  assert.equal(normalizeHop(flow(after),anchors,{...q,mode:'log'},logged).results.length,2);
  assert.throws(()=>parseMapping(line,true));
  assert.throws(()=>parseMapping('1,2,3,4,5,6,7,8'));
  assert.throws(()=>normalizeHop(flow(after),anchors,{...q,mode:'manual'},config.concat(config)));
});
async function parse(file){
  let result;
  global.self={postMessage:d=>{result=d},crypto:global.crypto};
  global.postMessage=self.postMessage;
  worker();
  await self.onmessage({data:{file:new Blob([file]),q:{...q,offset:0}}});
  return result;
}
test('Read Ethernet PCAP and reject an incomplete frame',async()=>{
  const b=Buffer.alloc(24+16+54);
  b.writeUInt32LE(0xa1b2c3d4);b.writeUInt16LE(2,4);b.writeUInt16LE(4,6);
  b.writeUInt32LE(65535,16);b.writeUInt32LE(1,20);
  b.writeUInt32LE(54,32);b.writeUInt32LE(54,36);
  b.writeUInt16BE(2048,52);b[54]=69;b.writeUInt16BE(40,56);b[63]=6;
  b.set([192,0,2,4,203,0,113,1],66);
  b.writeUInt16BE(q.sport,74);b.writeUInt16BE(q.port,76);b[86]=80;b[87]=2;
  const d=await parse(b);
  assert.deepEqual(d.hits[0].tuple,before);
  assert.equal(d.hits[0].sport,q.sport);
  assert.ok((await parse(b.subarray(0,-1))).error);
});
