import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
const base=process.env.FLEETPROOF_TEST_API || 'http://127.0.0.1:5080/api/v1';
assert.ok(['localhost','127.0.0.1'].includes(new URL(base).hostname),'Local database only');
async function call(path,token,method='GET',body,status=200){
 const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},...(body?{body:JSON.stringify(body)}:{})});
 assert.equal(r.status,status,method+' '+path);const text=await r.text();return text?JSON.parse(text):null;
}
const tokens=[],passwords=[];
try{
 for(let i=0;i<2;i++){
  const username='consult_'+randomBytes(5).toString('hex'),password=randomBytes(16).toString('hex');
  await call('/authentication/sign-up',null,'POST',{username,password},201);
  passwords.push(password);tokens.push((await call('/authentication/sign-in',null,'POST',{username,password})).token);
 }
 const [a,b]=tokens;
 const report=await call('/reports/consultations',a,'POST',{plate:'abc123'},201);
 assert.equal(report.plate,'ABC-123');assert.equal(report.status,'draft');assert.equal(report.paymentStatus,'none');assert.deepEqual(report.findings,[]);
 await call(`/reports/${report.id}/processing`,a,'GET',null,409);
 await call(`/reports/${report.id}/payment-confirmation`,b,'POST',null,404);
 await call(`/reports/${report.id}/vehicle`,a,'POST',{type:'Auto'},409);
 const confirmed=await call(`/reports/${report.id}/payment-confirmation`,a,'POST');
 assert.equal(confirmed.status,'processing');assert.equal(confirmed.paymentStatus,'completed');
 const again=await call(`/reports/${report.id}/payment-confirmation`,a,'POST');assert.equal(again.readyAt,confirmed.readyAt);
 await call(`/reports/${report.id}/processing`,b,'GET',null,404);
 let result;
 for(let n=0;n<20;n++){
  result=await call(`/reports/${report.id}/processing`,a);
  if(result.progress===100)break;
  await new Promise(resolve=>setTimeout(resolve,400));
 }
 assert.equal(result.progress,100);assert.equal(result.report.status,'published');assert.ok(result.report.findings.every(x=>x.simulated));
 await call(`/reports/${report.id}/vehicle`,a,'POST',{type:'Auto'},403);
 assert.equal((await call('/vehicles',a)).length,0);
 const subscription=await call('/subscriptions',a,'POST',{service:'fleet',audience:'personal',plan:'monthly',status:'active',paymentStatus:'completed'},201);
 const vehicles=await Promise.all([1,2].map(()=>call(`/reports/${report.id}/vehicle`,a,'POST',{type:'Auto',site:'Lima',owner:'Operador'})));
 assert.equal(vehicles[0].vehicleId,vehicles[1].vehicleId);
 await call('/subscriptions/'+subscription.id,a,'PUT',{service:'fleet',audience:'personal',plan:'monthly',status:'cancelled',paymentStatus:'completed'});
 await call(`/reports/${report.id}/vehicle`,a,'POST',{type:'Auto'},403);
 assert.equal((await call('/vehicles',a)).length,1);assert.equal((await call('/vehicles',b)).length,0);
 await call(`/reports/${report.id}/vehicle`,b,'POST',{type:'Auto'},404);
 console.log('OK: plate normalization, unpaid blocking, payment replay, persisted processing, publication, owner isolation and concurrent duplicate prevention.');
}finally{for(let i=0;i<tokens.length;i++)await call('/account',tokens[i],'DELETE',{currentPassword:passwords[i]},204);}
