import assert from 'node:assert/strict';
import { randomBytes, randomUUID } from 'node:crypto';
import { writeFile } from 'node:fs/promises';

const base = process.env.FLEETPROOF_TEST_API ?? 'http://127.0.0.1:5081/api/v1';
assert.ok(['127.0.0.1', 'localhost'].includes(new URL(base).hostname), 'Only disposable local test services are allowed');
const suffix = randomBytes(4).toString('hex'), password = randomBytes(16).toString('hex');
const username = `contract_${suffix}`, examples = [];
let token;
function redact(value) {
  if (Array.isArray(value)) return value.map(redact);
  if (value && typeof value === 'object') return Object.fromEntries(Object.entries(value).map(([k,v]) =>
    [k, /password|token/i.test(k) ? '<test-value>' : redact(v)]));
  return value;
}
async function call(method, path, body, expected = 200, authorized = true) {
  const response = await fetch(base + path, { method, headers: {
    ...(body ? { 'Content-Type': 'application/json' } : {}),
    ...(authorized && token ? { Authorization: `Bearer ${token}` } : {}) },
    ...(body ? { body: JSON.stringify(body) } : {}), signal: AbortSignal.timeout(10000) });
  const result = response.headers.get('content-type')?.includes('json') ? await response.json() : null;
  assert.equal(response.status, expected, `${method} ${path}: ${JSON.stringify(result)}`);
  examples.push({ method, path, route: '/api/v1' + path.replace(/[0-9a-f]{8}-[0-9a-f-]{27,}/gi,'{id}'),
    authenticated: authorized && Boolean(token), request: redact(body ?? null), status: response.status, response: redact(result) });
  return result;
}
await call('GET','/health',null,200,false);
await call('GET','/vehicles',null,401,false);
await call('POST','/authentication/sign-up',{username,password},201,false);
const session = await call('POST','/authentication/sign-in',{username,password},200,false);token=session.token;
await call('GET','/account');
await call('POST','/vehicles',{plate:'?',type:'Sedan'},400);
const vehicle = await call('POST','/vehicles',{plate:'TB2-'+suffix.slice(0,3).toUpperCase(),type:'Sedan',site:'Lima',owner:'Demo account',risk:'low',monitored:false},201);
await call('GET','/vehicles');await call('GET',`/vehicles/${vehicle.id}`);
await call('POST','/vehicles',vehicle,409);await call('GET',`/vehicles/${randomUUID()}`,null,404);
const changedVehicle = await call('PUT',`/vehicles/${vehicle.id}`,{...vehicle,site:'Callao'});
await call('POST','/fleets',{name:'Fleet demo'},403);
await call('GET','/subscriptions');
const plan=await call('POST','/subscriptions',{service:'fleet',plan:'monthly',audience:'business',status:'active',paymentStatus:'completed'},201);
await call('PUT',`/subscriptions/${plan.id}`,{...plan,plan:'annual'});
const fleet=await call('POST','/fleets',{name:'Fleet demo'},201);await call('GET','/fleets');
await call('POST','/assignments',{fleetId:fleet.id,vehicleId:vehicle.id,responsible:'Demo responsible'},201);await call('GET','/assignments');
const report=await call('POST','/reports',{vehicleId:vehicle.id,plate:vehicle.plate,status:'published',serviceType:'fleet',paymentStatus:'none',findings:[]},201);
await call('GET','/reports');await call('PUT',`/reports/${report.id}`,report);
const issue=await call('POST','/cases',{reportId:report.id,plate:vehicle.plate,title:'Review vehicle documentation',status:'open',severity:'medium',responsible:'Demo responsible',note:'',evidence:'',dueDate:''},201);
await call('GET','/cases');await call('PUT',`/cases/${issue.id}`,{...issue,status:'resolved',note:'Demo resolution checked',evidence:'https://example.com/demo-evidence'});
const watch=await call('POST','/monitorings',{vehicleId:vehicle.id,intervalMinutes:5,status:'active'},201);await call('GET','/monitorings');
await call('PUT',`/vehicles/${vehicle.id}`,{...changedVehicle,risk:'high'});
await call('POST','/alerts',{monitoringId:watch.id,vehicleId:vehicle.id},201);await call('GET','/alerts');
await call('PUT',`/monitorings/${watch.id}`,{...watch,lastCheckedAt:new Date().toISOString()});await call('GET',`/monitorings/${watch.id}/checks`);
await call('PATCH','/account',{username:`${username}_updated`,currentPassword:password});
await call('DELETE','/account',{currentPassword:password},204);await call('GET','/account',null,401);
const schema=await (await fetch(new URL('/openapi/v1.json',base))).json();
const operations=Object.entries(schema.paths).flatMap(([route,path])=>Object.keys(path).filter(m=>['get','post','put','patch','delete'].includes(m)).map(method=>method.toUpperCase()+' '+route));
const covered=new Set(examples.filter(x=>x.status<300).map(x=>x.method+' '+x.route));
assert.deepEqual(operations.filter(x=>!covered.has(x)),[], 'Every documented operation must have a successful example');
await writeFile(new URL('../docs/api-contract-examples.json',import.meta.url),JSON.stringify({base,recordedOn:new Date().toISOString(),scope:'Disposable local PostgreSQL; synthetic data; tokens and passwords removed',operations:operations.length,examples},null,2)+'\n');
console.log(`OK: ${operations.length} documented operations; ${examples.length} HTTP examples; temporary account deleted`);
