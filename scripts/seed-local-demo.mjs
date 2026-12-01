import assert from 'node:assert/strict';
const base=process.env.FLEETPROOF_TEST_API ?? 'http://127.0.0.1:5081/api/v1';
assert.ok(['127.0.0.1','localhost'].includes(new URL(base).hostname),'Demo fixtures are for local databases only');
const password='FleetProof_Local_2026!';
for(const [username,audience,service] of [['tb2_personal_demo','personal','monitoring'],['tb2_fleet_demo','business','fleet']]) {
 let r=await fetch(base+'/authentication/sign-up',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({username,password})});
 assert.ok([201,409].includes(r.status),'Create demo account');
 r=await fetch(base+'/authentication/sign-in',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({username,password})});assert.equal(r.status,200);
 const session=await r.json(),headers={'Content-Type':'application/json',Authorization:`Bearer ${session.token}`};
 const subscriptions=await (await fetch(base+'/subscriptions',{headers})).json();
 if(!subscriptions.some(x=>x.service===service)) {
  r=await fetch(base+'/subscriptions',{method:'POST',headers,body:JSON.stringify({service,audience,plan:'monthly',status:'active',paymentStatus:'completed'})});assert.equal(r.status,201);
 }
 console.log('Local fixture ready:',username,audience);
}
