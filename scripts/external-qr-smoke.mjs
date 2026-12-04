import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import fs from 'node:fs/promises';
const base='http://127.0.0.1:5080/api/v1';
const username='qr_'+randomBytes(6).toString('hex'),password=randomBytes(18).toString('hex');
let token;
async function call(path,method='GET',body,expected=200,authenticated=true){
 const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(authenticated&&token?{Authorization:'Bearer '+token}:{})},...(body?{body:JSON.stringify(body)}:{})});
 const text=await r.text();assert.equal(r.status,expected,path+' '+text.slice(0,160));return text?JSON.parse(text):null;
}
try{
 await call('/authentication/sign-up','POST',{username,password},201);
 token=(await call('/authentication/sign-in','POST',{username,password})).token;
 await call('/payments/simulation-qr?purpose=consultation','GET',null,401,false);
 await call('/payments/simulation-qr?purpose=plateABC123','GET',null,400);
 for(const purpose of ['consultation','subscription']){
  const start=Date.now();const data=await call('/payments/simulation-qr?purpose='+purpose);
  assert.equal(data.provider,'QuickChart');assert.equal(data.payable,false);
  const png=Buffer.from(data.imageDataUrl.split(',')[1],'base64');assert.equal(png.subarray(0,8).toString('hex'),'89504e470d0a1a0a');
  assert.equal(png.readUInt32BE(16),240);assert.equal(png.readUInt32BE(20),240);
  const repeat=await call('/payments/simulation-qr?purpose='+purpose);assert.equal(data.imageDataUrl,repeat.imageDataUrl);
  const output=new URL('../../../../outputs/cierre-final-2026-12-03/',import.meta.url);
  await fs.writeFile(new URL('quickchart-'+purpose+'.png',output),png);
  console.log(JSON.stringify({purpose,status:200,provider:data.provider,payable:data.payable,size:png.length,width:240,height:240,elapsedMs:Date.now()-start,cacheVerified:true}));
 }
}finally{if(token)await call('/account','DELETE',{currentPassword:password},204);}
