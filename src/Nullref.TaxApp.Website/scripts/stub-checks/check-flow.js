const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4306);
const id='r9';
const ret={ taxReturnId:id, taxYear:2025, status:'Draft', filingStatus:'Unknown', eligibility:{}, charitableCashGifts:0, estimatedPayments:0, studentLoanInterest:0, shortTermCapitalLossCarryover:0, longTermCapitalLossCarryover:0, state:'Unknown', hasDirectDeposit:false, dependents:[], incomeDocuments:[], w2s:[], filers:[] };
let eligibilitySent=null, apiCallsBeforeSignup=0, signedUp=false, created=0;
(async()=>{
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('pageerror',e=>errors.push(String(e)));
 await p.route('**/api/v1/**', async route=>{
  const u=new URL(route.request().url()); const m=route.request().method(); const pa=u.pathname.replace('/api/v1','');
  const json=(o,s=200)=>route.fulfill({status:s,contentType:'application/json',body:JSON.stringify(o)});
  if(!signedUp && pa!=='/tax-year/2025') apiCallsBeforeSignup++;
  if(pa==='/account' && m==='POST'){ signedUp=true; return json({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'new@x.io',isEmailVerified:false}}); }
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000});
  if(pa==='/tax-return' && m==='GET') return json({items:[]});
  if(pa==='/tax-return' && m==='POST'){ created++; return json(ret,201); }
  if(pa===`/tax-return/${id}/eligibility` && m==='PUT'){ eligibilitySent=route.request().postDataJSON(); return json({isEligible:true,stops:[]}); }
  if(pa===`/tax-return/${id}` && m==='GET') return json(ret);
  return json({},404);
 });
 const shot=n=>p.screenshot({path:`/tmp/${n}.png`,fullPage:true});
 const url=()=>new URL(p.url()).pathname;
 const yes=()=>p.click('button:has-text("Yes")'), no=()=>p.click('button:has-text("No")');
 await p.goto('http://localhost:4306/'); await p.click('text=Start my 2025 return'); await p.waitForSelector('text=Did you get a W-2'); console.log('1', url()); await shot('q-1');
 await yes(); await p.waitForSelector('text=How many W-2s'); console.log('2', url()); await shot('q-2');
 await p.click('button:has-text("3")'); await p.waitForSelector('text=work for yourself'); console.log('3', url());
 // skip ahead is blocked
 await p.goto('http://localhost:4306/check/printOk'); await p.waitForSelector('text=work for yourself'); console.log('skip-ahead goes back to', url());
 // stop path
 await yes(); await p.waitForSelector('text=We can\'t do your return yet'); console.log('stop page', url()); await shot('q-stop');
 console.log('stop text ok:', await p.locator('text=You worked for yourself').count());
 // refresh keeps the stop
 await p.reload(); await p.waitForSelector('text=We can\'t do your return yet'); console.log('stop survives reload');
 await p.click('text=Change my answer'); await p.waitForSelector('text=work for yourself');
 console.log('selected after change page: Yes highlighted =', await p.locator('button.primary:has-text("Yes")').count());
 await no();
 // answer the rest with the simple answer
 const stopOnNo=['isNotResidentAllYear'];
 while(true){
   await p.waitForTimeout(150);
   const path_=url(); if(path_==='/check/done') break;
   const h=await p.locator('h1').innerText();
   const needsYes = /citizen or resident|printing your return/.test(h);
   await (needsYes? yes(): no());
 }
 console.log('done page', url()); await shot('q-done');
 console.log('no API calls before sign-up:', apiCallsBeforeSignup===0);
 console.log('localStorage session:', await p.evaluate(()=>{const s=JSON.parse(localStorage.getItem('taxapp.quiz')); return Object.keys(s.answers).length+' answers, id '+(s.sessionId?'set':'missing');}));
 // back on done goes to last question
 await p.goBack(); await p.waitForSelector('text=printing your return'); console.log('Back from done:', url()); await yes(); await p.waitForSelector('text=Good news');
 await p.click('text=Make my free account'); await p.waitForSelector('text=Make your account');
 await p.fill('input[type=email]','new@x.io'); await p.fill('input[type=password]','a long phrase of words'); await p.click('button.primary'); 
 await p.waitForSelector('text=Add your W-2'); console.log('after sign-up:', url()); await shot('q-start');
 await p.click('text=I will type it in'); await p.waitForTimeout(800);
 console.log('created returns:', created, 'now at', url());
 console.log('eligibility sent:', JSON.stringify(eligibilitySent));
 console.log('quiz cleared after claim:', await p.evaluate(()=>{const s=localStorage.getItem('taxapp.quiz'); return !s || Object.keys(JSON.parse(s).answers).length===0;}));
 console.log('wide:', await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth));
 console.log('errors:',JSON.stringify(errors)); await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
