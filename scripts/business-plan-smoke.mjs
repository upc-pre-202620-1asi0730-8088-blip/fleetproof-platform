import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
const base=process.env.FLEETPROOF_TEST_API||'http://127.0.0.1:5080/api/v1';
assert.ok(['localhost','127.0.0.1'].includes(new URL(base).hostname));
const username='business_'+randomBytes(4).toString('hex'),password=randomBytes(16).toString('hex');let token;
async function call(path,method='GET',body,status=200){const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},...(body?{body:JSON.stringify(body)}:{})});assert.equal(r.status,status,method+' '+path);const text=await r.text();return text?JSON.parse(text):null;}
try{
 await call('/authentication/sign-up','POST',{username,password},201);token=(await call('/authentication/sign-in','POST',{username,password})).token;
 const plan={service:'fleet',audience:'business',plan:'weekly',status:'active',paymentStatus:'completed'};
 for(let i=0;i<4;i++)await call('/vehicles','POST',{plate:'EMP-10'+i,type:'Auto',site:'Lima',owner:'Empresa',risk:'low',monitored:false},201);
 await call('/subscriptions','POST',plan,400);assert.deepEqual(await call('/subscriptions'),[]);
 await call('/fleets','POST',{name:'Empresa'},403);
 await call('/vehicles','POST',{plate:'EMP-104',type:'Auto',site:'Lima',owner:'Empresa',risk:'low',monitored:false},201);
 await call('/subscriptions','POST',plan,201);await call('/fleets','POST',{name:'Empresa'},201);
 console.log('OK: 4 vehicles cannot activate a business plan; 5 owned vehicles qualify; fleet access requires paid coverage.');
}finally{if(token)await call('/account','DELETE',{currentPassword:password},204);}
