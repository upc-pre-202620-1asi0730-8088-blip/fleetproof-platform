import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
const base=process.env.FLEETPROOF_TEST_API||'http://127.0.0.1:5080/api/v1';
assert.ok(['127.0.0.1','localhost'].includes(new URL(base).hostname));
const username='coverage_'+randomBytes(5).toString('hex'),password=randomBytes(16).toString('hex');let token;
async function call(path,method='GET',body,status=200){const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},...(body?{body:JSON.stringify(body)}:{})});assert.equal(r.status,status,method+' '+path);const t=await r.text();return t?JSON.parse(t):null;}
try{
 await call('/authentication/sign-up','POST',{username,password},201);token=(await call('/authentication/sign-in','POST',{username,password})).token;
 const q=await call('/subscriptions/quote?plan=weekly&audience=personal');assert.equal(q.total,9);assert.equal(q.quantity,1);
 const b=await call('/subscriptions/quote?plan=weekly&audience=business');assert.equal(b.eligible,false);assert.equal(b.total,38.25);
 await call('/subscriptions/quote?plan=invalid&audience=personal','GET',undefined,400);
 const vs=[];for(let n=0;n<2;n++)vs.push(await call('/vehicles','POST',{plate:'QAC-10'+n,type:'Auto',risk:'low'},201));
 const watch=id=>({vehicleId:id,status:'active',intervalMinutes:60});
 await call('/monitorings','POST',watch(vs[0].id),403);
 const input={service:'fleet',plan:'weekly',audience:'personal',status:'active',paymentStatus:'completed',totalAmount:0,vehicleLimit:999};
 const plan=await call('/subscriptions','POST',input,201);assert.equal(plan.vehicleLimit,1);assert.equal(plan.totalAmount,9);
 assert.equal(new Date(plan.expiresAt)-new Date(plan.startsAt),7*86400000);
 const replay=await call('/subscriptions/'+plan.id,'PUT',input);assert.equal(replay.expiresAt,plan.expiresAt);
 const w=await call('/monitorings','POST',watch(vs[0].id),201);
 await call('/monitorings','POST',watch(vs[1].id),403);
 await call('/subscriptions/'+plan.id,'PUT',{...input,status:'cancelled'});
 await call('/monitorings/'+w.id,'PUT',{...w,lastCheckedAt:new Date().toISOString()},403);
 console.log('OK: server prices, ignored tampering, expiry, payment replay, paid capacity, cancelled-plan blocking.');
}finally{if(token)await call('/account','DELETE',{currentPassword:password},204);}
