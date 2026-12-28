const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4303);
const id='r2';
const state={ taxReturnId:id, taxYear:2025, status:'Draft', filingStatus:'Unknown', eligibility:{}, charitableCashGifts:0, estimatedPayments:0, studentLoanInterest:0, shortTermCapitalLossCarryover:0, longTermCapitalLossCarryover:0, state:'Unknown', hasDirectDeposit:false, dependents:[], incomeDocuments:[], w2s:[], filers:[] };
const log=[];
(async()=>{
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('pageerror',e=>errors.push(String(e))); p.on('console',m=>{ if(m.type()==='error') errors.push(m.text()); });
 await p.addInitScript(()=>sessionStorage.setItem('taxapp.session',JSON.stringify({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'s@x.io'}})));
 await p.route('**/api/v1/**', async route=>{
  const u=new URL(route.request().url()); const m=route.request().method(); const pa=u.pathname.replace('/api/v1','');
  const json=(o,s=200)=>route.fulfill({status:s,contentType:'application/json',body:JSON.stringify(o)});
  const body=()=>route.request().postDataJSON();
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,standardDeductionSingle:15750,standardDeductionMarriedFilingJointly:31500,standardDeductionHeadOfHousehold:23625,seniorAge:65,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000,childTaxCreditPerChild:2200});
  if(pa===`/tax-return/${id}` && m==='GET') return json(state);
  if(pa===`/tax-return/${id}` && m==='PUT'){ Object.assign(state,body()); log.push('status '+state.filingStatus); return json(state); }
  if(pa===`/tax-return/${id}/eligibility`){ const a=body(); state.eligibility=a; const stops=Object.entries(a).filter(([k,v])=>v&&!['hasMultipleW2PerPerson','canBeClaimedAsDependent','hasDependentCareCosts','hasEducationCredit','hasEstimatedPaymentsOrAppliedRefund'].includes(k)).map(([k])=>({reason:k,title:'Something we cannot file ('+k+')',formsNeeded:'a different form'})); log.push('eligibility stops='+stops.length); return json({isEligible:stops.length===0,stops}); }
  if(pa===`/tax-return/${id}/filer`){ state.filers=body().filers.map((f,i)=>({...f,filerId:'f'+i})); log.push('filers '+state.filers.map(f=>f.role+':'+f.firstName).join(',')); return json({items:state.filers}); }
  if(pa===`/tax-return/${id}/dependent` && m==='POST'){ const d={...body(),dependentId:'d'+(state.dependents.length+1)}; state.dependents.push(d); log.push('dependent '+d.firstName); return json(d,201); }
  return json({},404);
 });
 const shot=(n)=>p.screenshot({path:`/tmp/${n}.png`});
 const ans=async(label)=>{ await p.locator('.choices button',{hasText:new RegExp('^'+label+'$')}).click(); await p.waitForTimeout(450); };
 await p.goto(`http://localhost:4303/return/${id}/fit`); await p.waitForSelector('h2.question'); await shot('f1');
 await ans('Yes'); await p.waitForSelector("text=We can't do your return here"); await shot('f2'); console.log('stop path ok');
 await p.click('text=Change my answer'); await p.waitForSelector('h2.question');
 await ans('No');
 for(let i=0;i<7;i++){ const t=await p.locator('h2.question').innerText(); await ans(t.includes('citizen or resident')?'Yes':'No'); }
 await p.waitForSelector('h2:has-text("Were you married")'); console.log('reached household');
 await ans('No');
 await p.waitForTimeout(300); await shot('h0');
 console.log('IDS', await p.evaluate(()=>[...document.querySelectorAll('input')].map(i=>i.id).join(',')));
 console.log('IDS2', await p.evaluate(()=>[...document.querySelectorAll('input')].map(i=>i.id).join(','))); 
 await p.fill('#primaryfirst','Sam'); await p.fill('#primarylast','Lee'); await p.fill('#primarydob','1990-05-04'); await shot('h1'); await p.getByRole('button',{name:'Continue'}).click();
 await p.waitForTimeout(300); await shot('h2'); await p.getByRole('button',{name:'Continue'}).click();
 await p.waitForTimeout(300); await ans('Yes'); await p.fill('#dfirst0','Kai'); await p.fill('#ddob0','2018-03-02'); await shot('h3'); await p.getByRole('button',{name:'Continue'}).click();
 await p.waitForTimeout(300); await shot('h4'); await p.getByRole('button',{name:'Save and continue'}).click();
 await p.waitForTimeout(600); console.log('url:',p.url()); console.log(log.join(' | ')); console.log('errors:',JSON.stringify(errors));
 await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
