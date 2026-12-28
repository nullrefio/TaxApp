const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4305);
const id='r1';
const state={ taxReturnId:id, taxYear:2025, status:'Draft', filingStatus:'Single', eligibility:{}, charitableCashGifts:0, estimatedPayments:0, studentLoanInterest:0, shortTermCapitalLossCarryover:0, longTermCapitalLossCarryover:0, state:'OH', hasDirectDeposit:false, dependents:[], incomeDocuments:[], w2s:[{w2Id:'w1',filerRole:'Primary',employerName:'X',box1Wages:1000,box2FederalTaxWithheld:0,box12Entries:[{code:'W',amount:1200}]}],
 filers:[{filerId:'f1',role:'Primary',firstName:'Sam',lastName:'Lee',dateOfBirth:'1990-01-01',isBlind:false,canBeClaimedAsDependent:false,isEligibleEducator:false,educatorExpenses:0,isFullTimeStudent:false,hasWorkValidSsn:true,traditionalIraContribution:0,rothIraContribution:0,retirementDistributionsTestingPeriod:0,educationExpenses:0,educationTaxFreeAssistance:0,educationClaimsAotc:false}]};
let saved=null;
(async()=>{
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('response',r=>{ if(r.status()===404) console.log('404',r.url()); }); p.on('pageerror',e=>errors.push(String(e))); p.on('console',m=>{ if(m.type()==='error') errors.push(m.text()); });
 const shot=n=>p.screenshot({path:`/tmp/${n}.png`,fullPage:true});
 await p.addInitScript(()=>sessionStorage.setItem('taxapp.session',JSON.stringify({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'s@x.io'}})));
 await p.route('**/api/v1/**', async route=>{ const pa=new URL(route.request().url()).pathname.replace('/api/v1',''); const json=o=>route.fulfill({status:200,contentType:'application/json',body:JSON.stringify(o)});
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000});
  if(pa===`/tax-return/${id}/filer` && route.request().method()==='PUT'){ saved=route.request().postDataJSON().filers; return json({items:saved}); }
  if(pa===`/tax-return/${id}`) return json(state); return route.fulfill({status:404,body:'{}'}); });

 const btn=t=>p.locator(`button:has-text("${t}")`).first(); const nextOff=async()=>(await p.locator('button.primary:has-text("Next"), button.primary:has-text("Save and go on")').first().isDisabled());
 await p.goto(`http://localhost:4305/return/${id}/hsa`); await p.waitForSelector('text=Which health plan');
 await shot('hsa-1'); console.log('plan Next disabled before choice:', await nextOff());
 await p.click('button:has-text("Just me")'); await p.waitForTimeout(200); console.log('after choice:', await nextOff()); await p.click('button.primary:has-text("Next")');
 await p.waitForSelector('text=your own deposits'); await shot('hsa-2'); console.log('own Next disabled:', await nextOff());
 await p.locator('app-yes-no button:has-text("No")').click(); await p.waitForTimeout(200); await p.click('button.primary:has-text("Next")');
 await p.waitForSelector('text=money taken out'); await shot('hsa-3');
 await p.locator('app-yes-no button:has-text("Yes")').click(); await p.fill('#dist0','500'); await p.fill('#exp0','300'); await p.waitForTimeout(200);
 console.log('disabled box shown when not all used:', await p.locator('text=I am disabled').count()); await shot('hsa-4');
 console.log('last button text:', (await p.locator('.actions button.primary').innerText()).trim());
 await p.click('.actions button.primary'); await p.waitForTimeout(500);
 const h=saved&&saved[0]&&saved[0].hsa; console.log('saved hsa:', JSON.stringify(h));
 console.log('wide:', await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth));
 console.log('errors:',JSON.stringify(errors.filter(e=>!e.includes('404')))); await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
