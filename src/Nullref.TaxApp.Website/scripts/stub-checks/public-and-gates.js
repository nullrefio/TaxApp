const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4303);
const id='r1';
const state={ taxReturnId:id, taxYear:2025, status:'Draft', filingStatus:'Single', eligibility:{}, charitableCashGifts:0, estimatedPayments:0, studentLoanInterest:0, shortTermCapitalLossCarryover:0, longTermCapitalLossCarryover:0, state:'OH', hasDirectDeposit:false, dependents:[], incomeDocuments:[], w2s:[{w2Id:'w1',filerRole:'Primary',employerName:'X',box1Wages:1000,box2FederalTaxWithheld:0,box12Entries:[]}],
 filers:[{filerId:'f1',role:'Primary',firstName:'Sam',lastName:'Lee',dateOfBirth:'1990-01-01',isBlind:false,canBeClaimedAsDependent:false,isEligibleEducator:false,educatorExpenses:0,isFullTimeStudent:false,hasWorkValidSsn:true,traditionalIraContribution:0,rothIraContribution:0,retirementDistributionsTestingPeriod:0,educationExpenses:0,educationTaxFreeAssistance:0,educationClaimsAotc:false}]};
(async()=>{
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('response',r=>{ if(r.status()===404) console.log('404',r.url()); }); p.on('pageerror',e=>errors.push(String(e))); p.on('console',m=>{ if(m.type()==='error') errors.push(m.text()); });
 const shot=n=>p.screenshot({path:`/tmp/${n}.png`,fullPage:true});
 for (const [u,n,t] of [['/','home','File your W'],['/how-it-works','how','Get these ready'],['/sign-up','signup','Make your account']]) {
  await p.goto('http://localhost:4303'+u); await p.waitForSelector(`text=${t}`); await shot(n);
  const wide = await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth); console.log(n,'horizontal scroll:',wide);
 }
 await p.goto('http://localhost:4303/instructions'); await p.waitForSelector('text=Get these ready'); console.log('instructions alias ok');
 await p.addInitScript(()=>sessionStorage.setItem('taxapp.session',JSON.stringify({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'s@x.io'}})));
 await p.route('**/api/v1/**', async route=>{ const pa=new URL(route.request().url()).pathname.replace('/api/v1',''); const json=o=>route.fulfill({status:200,contentType:'application/json',body:JSON.stringify(o)});
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000});
  if(pa===`/tax-return/${id}`) return json(state); return route.fulfill({status:404,body:'{}'}); });
 for (const s of ['savings','credits','extras','income']) {
  await p.goto(`http://localhost:4303/return/${id}/${s}`); await p.waitForSelector('app-yes-no'); await shot('gate-'+s);
  const next = p.locator('app-step-actions button.primary'); console.log(s,'Next disabled before answering:', await next.isDisabled());
  const nos = p.locator('app-yes-no button:not(.primary)'); const c = await p.locator('app-yes-no').count();
  for (let i=0;i<c;i++) await p.locator('app-yes-no').nth(i).locator('button',{hasText:'No'}).click();
  await p.waitForTimeout(300); console.log(s,'Next disabled after No to all:', await next.isDisabled());
 }
 console.log('errors:',JSON.stringify(errors)); await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
